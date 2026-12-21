using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using BepInEx.Logging;

namespace MonsterPromHub.Speech
{
    // Prism (https://github.com/ethindp/prism) speaks through a running screen reader (NVDA,
    // JAWS, ...) and falls back to Windows speech (SAPI / OneCore). Speech goes to braille too
    // when the screen reader supports it.
    //
    // The prismatoid .NET bindings need a newer runtime than these games' Mono, so this is a
    // small wrapper over Prism's C API. prism.dll (32-bit) is loaded with LoadLibrary by full
    // path and every export is bound through GetProcAddress: [DllImport("prism.dll")] throws
    // DllNotFoundException on Monster Prom's old Mono (.NET 2.0 runtime) even once the library
    // is loaded, and this way works in all four games.
    internal sealed class PrismOutput : IDisposable
    {
        private const int PRISM_OK = 0;
        private const int PRISM_ERROR_ALREADY_INITIALIZED = 15;
        private const ulong PRISM_BACKEND_SUPPORTS_OUTPUT = 1UL << 5;
        private const ulong PRISM_BACKEND_SUPPORTS_STOP = 1UL << 7;
        private const ulong PRISM_BACKEND_SUPPORTS_SET_RATE = 1UL << 12;

        [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        private static extern IntPtr LoadLibraryW(string lpFileName);

        [DllImport("kernel32.dll", CharSet = CharSet.Ansi, SetLastError = true)]
        private static extern IntPtr GetProcAddress(IntPtr hModule, string lpProcName);

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)] private delegate IntPtr CtxFromPtrFn(IntPtr ptr);
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)] private delegate void VoidFromPtrFn(IntPtr ptr);
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)] private delegate UIntPtr SizeFromPtrFn(IntPtr ptr);
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)] private delegate ulong IdAtFn(IntPtr ctx, UIntPtr index);
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)] private delegate IntPtr PtrFromIdFn(IntPtr ctx, ulong id);
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)] private delegate ulong UlongFromPtrFn(IntPtr ptr);
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)] private delegate int IntFromPtrFn(IntPtr ptr);
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)] private delegate int SpeakFn(IntPtr backend, byte[] text, [MarshalAs(UnmanagedType.I1)] bool interrupt);
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)] private delegate int SetFloatFn(IntPtr backend, float value);
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)] private delegate IntPtr ErrorStringFn(int error);

        private static CtxFromPtrFn prism_init;
        private static VoidFromPtrFn prism_shutdown;
        private static SizeFromPtrFn prism_registry_count;
        private static IdAtFn prism_registry_id_at;
        private static PtrFromIdFn prism_registry_name;
        private static PtrFromIdFn prism_registry_acquire;
        private static CtxFromPtrFn prism_registry_acquire_best;
        private static VoidFromPtrFn prism_backend_free;
        private static CtxFromPtrFn prism_backend_name;
        private static UlongFromPtrFn prism_backend_get_features;
        private static IntFromPtrFn prism_backend_initialize;
        private static SpeakFn prism_backend_speak;
        private static SpeakFn prism_backend_output;
        private static IntFromPtrFn prism_backend_stop;
        private static SetFloatFn prism_backend_set_rate;
        private static ErrorStringFn prism_error_string;

        private readonly ManualLogSource _log;
        private IntPtr _ctx = IntPtr.Zero;
        private IntPtr _backend = IntPtr.Zero;
        private ulong _features;
        private int _rate;

        internal PrismOutput(ManualLogSource log)
        {
            _log = log;
        }

        internal bool Loaded { get { return _ctx != IntPtr.Zero; } }
        internal bool Available { get { return _backend != IntPtr.Zero; } }
        internal bool SupportsRate { get { return (_features & PRISM_BACKEND_SUPPORTS_SET_RATE) != 0; } }

        // The speech output in use, e.g. "NVDA" or "SAPI".
        internal string BackendName { get; private set; } = "none";

        internal bool Load(string folder)
        {
            try
            {
                string path = Path.Combine(folder, "prism.dll");
                IntPtr module = LoadLibraryW(path);
                if (module == IntPtr.Zero)
                {
                    _log.LogWarning("Prism: LoadLibrary failed for " + path + " (error " + Marshal.GetLastWin32Error() + ")");
                    return false;
                }

                BindAll(module);
                _ctx = prism_init(IntPtr.Zero);
                if (_ctx == IntPtr.Zero)
                {
                    _log.LogWarning("Prism: prism_init failed.");
                    return false;
                }

                return true;
            }
            catch (Exception e)
            {
                _log.LogWarning("Prism: not available: " + e.GetType().Name + ": " + e.Message);
                return false;
            }
        }

        // The names of Prism's speech outputs, in Prism's order.
        internal List<string> OutputNames()
        {
            var names = new List<string>();
            if (!Loaded)
            {
                return names;
            }

            try
            {
                ulong count = prism_registry_count(_ctx).ToUInt64();
                for (ulong i = 0; i < count; i++)
                {
                    string name = PtrToUtf8(prism_registry_name(_ctx, prism_registry_id_at(_ctx, new UIntPtr(i))));
                    if (!string.IsNullOrEmpty(name) && !names.Contains(name))
                    {
                        names.Add(name);
                    }
                }
            }
            catch (Exception e)
            {
                _log.LogWarning("Prism: listing outputs failed: " + e.Message);
            }

            return names;
        }

        // Switches to the named output, or Prism's automatic choice when name is empty.
        // Returns false when the named output can't start; the automatic choice is used then.
        internal bool Select(string name)
        {
            if (!Loaded)
            {
                return false;
            }

            FreeBackend();
            bool gotPreferred = true;
            if (!string.IsNullOrEmpty(name))
            {
                _backend = AcquireByName(name);
                if (_backend == IntPtr.Zero)
                {
                    gotPreferred = false;
                    _log.LogWarning("Prism: " + name + " isn't available; using the automatic choice.");
                }
            }

            if (_backend == IntPtr.Zero)
            {
                _backend = prism_registry_acquire_best(_ctx);
            }

            if (_backend == IntPtr.Zero)
            {
                BackendName = "none";
                _features = 0;
                _log.LogWarning("Prism: no speech output available.");
                return false;
            }

            _features = prism_backend_get_features(_backend);
            BackendName = PtrToUtf8(prism_backend_name(_backend)) ?? "unknown";
            _log.LogInfo("Prism: using " + BackendName);
            if (_rate != 0 && SupportsRate)
            {
                ApplyRate();
            }

            return gotPreferred;
        }

        private IntPtr AcquireByName(string name)
        {
            ulong count = prism_registry_count(_ctx).ToUInt64();
            for (ulong i = 0; i < count; i++)
            {
                ulong id = prism_registry_id_at(_ctx, new UIntPtr(i));
                if (!string.Equals(PtrToUtf8(prism_registry_name(_ctx, id)), name, StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                IntPtr backend = prism_registry_acquire(_ctx, id);
                if (backend == IntPtr.Zero)
                {
                    return IntPtr.Zero;
                }

                int result = prism_backend_initialize(backend);
                if (result == PRISM_OK || result == PRISM_ERROR_ALREADY_INITIALIZED)
                {
                    return backend;
                }

                _log.LogWarning("Prism: " + name + " failed to start: " + ErrorString(result));
                prism_backend_free(backend);
                return IntPtr.Zero;
            }

            return IntPtr.Zero;
        }

        internal void Speak(string text, bool interrupt)
        {
            if (!Available || string.IsNullOrEmpty(text))
            {
                return;
            }

            try
            {
                byte[] utf8 = ToUtf8(text);
                // Output = speech plus braille, where the screen reader supports it.
                int result = (_features & PRISM_BACKEND_SUPPORTS_OUTPUT) != 0
                    ? prism_backend_output(_backend, utf8, interrupt)
                    : prism_backend_speak(_backend, utf8, interrupt);
                if (result != PRISM_OK)
                {
                    _log.LogWarning("Prism: speak failed: " + ErrorString(result));
                }
            }
            catch (Exception e)
            {
                _log.LogWarning("Prism: speak failed: " + e.GetType().Name + ": " + e.Message);
            }
        }

        internal void Stop()
        {
            if (!Available || (_features & PRISM_BACKEND_SUPPORTS_STOP) == 0)
            {
                return;
            }

            try
            {
                prism_backend_stop(_backend);
            }
            catch
            {
            }
        }

        // -10 (slowest) to 10 (fastest), 0 = the voice's own speed. Windows speech only.
        internal int Rate
        {
            get { return _rate; }
            set
            {
                _rate = Math.Max(-10, Math.Min(10, value));
                if (Available && SupportsRate)
                {
                    ApplyRate();
                }
            }
        }

        private void ApplyRate()
        {
            // Prism rates run from 0.0 to 1.0; map -10..10 onto that.
            int result = prism_backend_set_rate(_backend, (_rate + 10) / 20f);
            if (result != PRISM_OK)
            {
                _log.LogWarning("Prism: setting the rate failed: " + ErrorString(result));
            }
        }

        private void FreeBackend()
        {
            if (_backend != IntPtr.Zero)
            {
                try
                {
                    prism_backend_free(_backend);
                }
                catch
                {
                }

                _backend = IntPtr.Zero;
            }
        }

        public void Dispose()
        {
            FreeBackend();
            if (_ctx != IntPtr.Zero)
            {
                try
                {
                    prism_shutdown(_ctx);
                }
                catch
                {
                }

                _ctx = IntPtr.Zero;
            }
        }

        private static T Bind<T>(IntPtr module, string name) where T : class
        {
            IntPtr proc = GetProcAddress(module, name);
            if (proc == IntPtr.Zero)
            {
                throw new EntryPointNotFoundException(name);
            }

            return Marshal.GetDelegateForFunctionPointer(proc, typeof(T)) as T;
        }

        private static void BindAll(IntPtr module)
        {
            prism_init = Bind<CtxFromPtrFn>(module, "prism_init");
            prism_shutdown = Bind<VoidFromPtrFn>(module, "prism_shutdown");
            prism_registry_count = Bind<SizeFromPtrFn>(module, "prism_registry_count");
            prism_registry_id_at = Bind<IdAtFn>(module, "prism_registry_id_at");
            prism_registry_name = Bind<PtrFromIdFn>(module, "prism_registry_name");
            prism_registry_acquire = Bind<PtrFromIdFn>(module, "prism_registry_acquire");
            prism_registry_acquire_best = Bind<CtxFromPtrFn>(module, "prism_registry_acquire_best");
            prism_backend_free = Bind<VoidFromPtrFn>(module, "prism_backend_free");
            prism_backend_name = Bind<CtxFromPtrFn>(module, "prism_backend_name");
            prism_backend_get_features = Bind<UlongFromPtrFn>(module, "prism_backend_get_features");
            prism_backend_initialize = Bind<IntFromPtrFn>(module, "prism_backend_initialize");
            prism_backend_speak = Bind<SpeakFn>(module, "prism_backend_speak");
            prism_backend_output = Bind<SpeakFn>(module, "prism_backend_output");
            prism_backend_stop = Bind<IntFromPtrFn>(module, "prism_backend_stop");
            prism_backend_set_rate = Bind<SetFloatFn>(module, "prism_backend_set_rate");
            prism_error_string = Bind<ErrorStringFn>(module, "prism_error_string");
        }

        private static byte[] ToUtf8(string text)
        {
            int length = Encoding.UTF8.GetByteCount(text);
            byte[] bytes = new byte[length + 1];
            Encoding.UTF8.GetBytes(text, 0, text.Length, bytes, 0);
            return bytes;
        }

        private static string PtrToUtf8(IntPtr ptr)
        {
            if (ptr == IntPtr.Zero)
            {
                return null;
            }

            int length = 0;
            while (Marshal.ReadByte(ptr, length) != 0)
            {
                length++;
            }

            byte[] bytes = new byte[length];
            Marshal.Copy(ptr, bytes, 0, length);
            return Encoding.UTF8.GetString(bytes);
        }

        private static string ErrorString(int error)
        {
            try
            {
                return PtrToUtf8(prism_error_string(error)) ?? error.ToString();
            }
            catch
            {
                return error.ToString();
            }
        }
    }
}
