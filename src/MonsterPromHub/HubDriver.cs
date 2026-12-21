using System;
using MonsterPromHub.Input;
using UnityEngine;

namespace MonsterPromHub
{
    // Once a frame: the hub's keys, the settings list, the game module and the update check.
    internal sealed class HubDriver : MonoBehaviour
    {
        private const float RepeatGuardSeconds = 0.2f;

        private static int _lastFrame = -1;
        private static bool _announcedRunning;
        private static readonly float[] LastActionTime = { -10f, -10f, -10f, -10f };

        private void Update()
        {
            Tick();
        }

        internal static void Tick()
        {
            if (Time.frameCount == _lastFrame)
            {
                return;
            }

            _lastFrame = Time.frameCount;
            if (!_announcedRunning)
            {
                _announcedRunning = true;
                Hub.Log.LogInfo("Running.");
            }

            try
            {
                RunKeys();
            }
            catch (Exception e)
            {
                Hub.LogException("Hub keys", e);
            }

            if (Hub.Module != null)
            {
                try
                {
                    Hub.Module.Tick();
                }
                catch (Exception e)
                {
                    Hub.LogException(Hub.GameName + " module tick", e);
                }
            }

            try
            {
                Hub.WatchKeys();
                PictureNarrator.Tick();
            }
            catch (Exception e)
            {
                Hub.LogException("Picture descriptions", e);
            }

            try
            {
                UpdateCheck.Tick();
            }
            catch (Exception e)
            {
                Hub.LogException("Update check", e);
            }
        }

        private static void RunKeys()
        {
            RawInput.Poll();
            bool focused = Hub.GameWindowInFront();
            if (!focused)
            {
                RawInput.Reset();
            }

            // Read every key every frame, so a press is never counted twice or missed.
            // g repeats, t reads stats, o reads the online code, i describes the pictures on
            // screen, m opens the settings. None of
            // the four games uses these keys (r and c were taken in some of them).
            bool m = RawInput.KeyPressed(RawInput.VK_M);
            bool g = RawInput.KeyPressed(RawInput.VK_G);
            bool t = RawInput.KeyPressed(RawInput.VK_T);
            bool o = RawInput.KeyPressed(RawInput.VK_O);
            bool i = RawInput.KeyPressed(RawInput.VK_I);
            bool r = RawInput.KeyPressed(RawInput.VK_R); // repeats a line in the settings list only
            bool leftStick = RawInput.PadPressed(RawInput.PAD_LEFT_THUMB);
            bool rightStick = RawInput.PadPressed(RawInput.PAD_RIGHT_THUMB);
            bool typing = !SettingsMenu.IsOpen && GameState.TextEntryActive();
            if (typing)
            {
                // A letter typed into a name or other text field is just that letter.
                m = g = t = o = i = r = false;
            }

            bool menuHadKeys = SettingsMenu.Tick(focused);

            if (!focused || RawInput.ModifierHeld())
            {
                return;
            }

            if (m)
            {
                if (SettingsMenu.IsOpen)
                {
                    SettingsMenu.Close();
                }
                else
                {
                    SettingsMenu.Open();
                }

                return;
            }

            if (menuHadKeys)
            {
                if (g || r || leftStick)
                {
                    SettingsMenu.RepeatLine();
                }

                return;
            }

            IHubModule module = Hub.Module;
            if (module == null)
            {
                return;
            }

            if (Fire(HubAction.Repeat, g || leftStick || (!typing && ModulePressed(module, HubAction.Repeat))))
            {
                module.Repeat();
            }

            if (Fire(HubAction.Stats, t || rightStick || (!typing && ModulePressed(module, HubAction.Stats))))
            {
                module.SpeakStats();
            }

            if (Fire(HubAction.OnlineCode, o || (!typing && ModulePressed(module, HubAction.OnlineCode))))
            {
                module.SpeakOnlineCode();
            }

            if (Fire(HubAction.Pictures, i))
            {
                Pictures.SpeakScreen();
            }
        }

        // Windows can report a press a frame before the game's own input does; one press must
        // still act only once.
        private static bool Fire(HubAction action, bool pressed)
        {
            if (!pressed)
            {
                return false;
            }

            float now = Time.realtimeSinceStartup;
            if (now - LastActionTime[(int)action] < RepeatGuardSeconds)
            {
                return false;
            }

            LastActionTime[(int)action] = now;
            return true;
        }

        private static bool ModulePressed(IHubModule module, HubAction action)
        {
            try
            {
                return module.IsPressed(action);
            }
            catch (Exception e)
            {
                Hub.LogException("Module keys", e);
                return false;
            }
        }
    }
}
