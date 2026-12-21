using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Runtime.InteropServices;

namespace MonsterPromHub.Input
{
    // Keyboard and controller state straight from Windows (GetAsyncKeyState) and XInput, so the
    // same code works in Unity 2017 to 2022 and doesn't depend on which input library a game
    // uses. Only reacts while the game's own window is in front.
    internal static class RawInput
    {
        internal const int VK_LBUTTON = 0x01;
        internal const int VK_RETURN = 0x0D;
        internal const int VK_SHIFT = 0x10;
        internal const int VK_CONTROL = 0x11;
        internal const int VK_MENU = 0x12;
        internal const int VK_ESCAPE = 0x1B;
        internal const int VK_SPACE = 0x20;
        internal const int VK_END = 0x23;
        internal const int VK_HOME = 0x24;
        internal const int VK_LEFT = 0x25;
        internal const int VK_UP = 0x26;
        internal const int VK_RIGHT = 0x27;
        internal const int VK_DOWN = 0x28;
        internal const int VK_C = 0x43;
        internal const int VK_G = 0x47;
        internal const int VK_I = 0x49;
        internal const int VK_M = 0x4D;
        internal const int VK_O = 0x4F;
        internal const int VK_R = 0x52;
        internal const int VK_T = 0x54;

        internal const ushort PAD_DPAD_UP = 0x0001;
        internal const ushort PAD_DPAD_DOWN = 0x0002;
        internal const ushort PAD_DPAD_LEFT = 0x0004;
        internal const ushort PAD_DPAD_RIGHT = 0x0008;
        internal const ushort PAD_LEFT_THUMB = 0x0040;
        internal const ushort PAD_RIGHT_THUMB = 0x0080;
        internal const ushort PAD_A = 0x1000;
        internal const ushort PAD_B = 0x2000;

        private static readonly int ProcessId = Process.GetCurrentProcess().Id;
        private static readonly Dictionary<int, bool> KeyWasDown = new Dictionary<int, bool>();
        private static readonly Dictionary<ushort, bool> PadWasDown = new Dictionary<ushort, bool>();
        private static ushort _padButtons;
        private static bool _xinputMissing;

        // Call once per frame before asking about presses.
        internal static void Poll()
        {
            _padButtons = ReadPadButtons();
        }

        internal static bool GameWindowInFront()
        {
            try
            {
                IntPtr window = GetForegroundWindow();
                if (window == IntPtr.Zero)
                {
                    return false;
                }

                uint pid;
                GetWindowThreadProcessId(window, out pid);
                return pid == (uint)ProcessId;
            }
            catch
            {
                return true;
            }
        }

        internal static bool KeyHeld(int vk)
        {
            try
            {
                return (GetAsyncKeyState(vk) & 0x8000) != 0;
            }
            catch
            {
                return false;
            }
        }

        // The keys and buttons that move a game on.
        internal static bool PlayKeyHeld()
        {
            return _padButtons != 0 || KeyHeld(VK_LBUTTON) || KeyHeld(VK_RETURN) || KeyHeld(VK_SPACE) || KeyHeld(VK_ESCAPE)
                || KeyHeld(VK_LEFT) || KeyHeld(VK_UP) || KeyHeld(VK_RIGHT) || KeyHeld(VK_DOWN);
        }

        // True on the first frame a key is down.
        internal static bool KeyPressed(int vk)
        {
            bool down = KeyHeld(vk);
            bool was;
            KeyWasDown.TryGetValue(vk, out was);
            KeyWasDown[vk] = down;
            return down && !was;
        }

        // True on the first frame a controller button is down, on any connected pad.
        internal static bool PadPressed(ushort button)
        {
            bool down = (_padButtons & button) != 0;
            bool was;
            PadWasDown.TryGetValue(button, out was);
            PadWasDown[button] = down;
            return down && !was;
        }

        internal static bool ModifierHeld()
        {
            return KeyHeld(VK_CONTROL) || KeyHeld(VK_MENU);
        }

        // Forgets which keys were down, e.g. while the window is in the background.
        internal static void Reset()
        {
            KeyWasDown.Clear();
            PadWasDown.Clear();
        }

        private static ushort ReadPadButtons()
        {
            if (_xinputMissing)
            {
                return 0;
            }

            ushort buttons = 0;
            try
            {
                for (int i = 0; i < 4; i++)
                {
                    XINPUT_STATE state;
                    if (XInputGetState(i, out state) == 0)
                    {
                        buttons |= state.Gamepad.wButtons;
                    }
                }
            }
            catch (Exception)
            {
                // No XInput on this PC (it ships with Windows 8 and later).
                _xinputMissing = true;
            }

            return buttons;
        }

        [DllImport("user32.dll")]
        private static extern short GetAsyncKeyState(int vKey);

        [DllImport("user32.dll")]
        private static extern IntPtr GetForegroundWindow();

        [DllImport("user32.dll")]
        private static extern uint GetWindowThreadProcessId(IntPtr hWnd, out uint processId);

        [DllImport("xinput1_4.dll", EntryPoint = "XInputGetState")]
        private static extern uint XInputGetState(int dwUserIndex, out XINPUT_STATE pState);

        [StructLayout(LayoutKind.Sequential)]
        private struct XINPUT_STATE
        {
            public uint dwPacketNumber;
            public XINPUT_GAMEPAD Gamepad;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct XINPUT_GAMEPAD
        {
            public ushort wButtons;
            public byte bLeftTrigger;
            public byte bRightTrigger;
            public short sThumbLX;
            public short sThumbLY;
            public short sThumbRX;
            public short sThumbRY;
        }
    }
}
