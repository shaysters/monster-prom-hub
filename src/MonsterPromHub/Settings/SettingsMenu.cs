using System;
using System.Collections.Generic;
using MonsterPromHub.Input;

namespace MonsterPromHub
{
    // The hub's settings list, opened and closed with m. Up and Down move, Left and Right
    // change, Enter or Space change forward, Home and End jump, g or r repeats, Escape or m close.
    // On a controller: d-pad to move and change, A to change, B to close.
    // The game's own input is paused while it's open.
    internal static class SettingsMenu
    {
        private sealed class Item
        {
            internal Func<string> Describe;
            internal Action<int> Change;
        }

        private static readonly List<Item> Items = new List<Item>();
        private static int _at;
        private static bool _open;
        private static bool _waitingToUnblock;
        private static string _lastLine = string.Empty;

        internal static bool IsOpen { get { return _open; } }

        internal static void Build()
        {
            Items.Clear();
            Items.Add(new Item { Describe = DescribeOutput, Change = ChangeOutput });
            Items.Add(new Item { Describe = DescribeRate, Change = ChangeRate });
            Items.Add(new Item { Describe = DescribePictures, Change = ChangePictures });
            Items.Add(new Item
            {
                Describe = () => "Announce updates: " + (Settings.HubSettings.AnnounceUpdates ? "on" : "off") + ".",
                Change = delta => Settings.HubSettings.AnnounceUpdates = !Settings.HubSettings.AnnounceUpdates,
            });
        }

        internal static void Open()
        {
            _open = true;
            _waitingToUnblock = false;
            _at = 0;
            GameInputBlocker.Block();
            Say(Hub.Name + " settings. " + Items.Count + " items. " + Items[_at].Describe());
        }

        internal static void Close()
        {
            _open = false;
            _waitingToUnblock = true;
            Settings.HubSettings.Save();
            Say("Settings closed.");
        }

        // Called every frame by the driver. Returns true while the list has the keys.
        internal static bool Tick(bool focused)
        {
            if (_waitingToUnblock)
            {
                // Give the game its input back only once the closing key is let go, so the
                // game doesn't see Escape or Enter as a fresh press.
                if (!RawInput.KeyHeld(RawInput.VK_ESCAPE) && !RawInput.KeyHeld(RawInput.VK_M)
                    && !RawInput.KeyHeld(RawInput.VK_RETURN) && !RawInput.KeyHeld(RawInput.VK_SPACE))
                {
                    _waitingToUnblock = false;
                    GameInputBlocker.Unblock();
                }
            }

            // Every key is read every frame, so a press is never counted twice.
            bool escape = RawInput.KeyPressed(RawInput.VK_ESCAPE) | RawInput.PadPressed(RawInput.PAD_B);
            bool up = RawInput.KeyPressed(RawInput.VK_UP) | RawInput.PadPressed(RawInput.PAD_DPAD_UP);
            bool down = RawInput.KeyPressed(RawInput.VK_DOWN) | RawInput.PadPressed(RawInput.PAD_DPAD_DOWN);
            bool left = RawInput.KeyPressed(RawInput.VK_LEFT) | RawInput.PadPressed(RawInput.PAD_DPAD_LEFT);
            bool right = RawInput.KeyPressed(RawInput.VK_RIGHT) | RawInput.PadPressed(RawInput.PAD_DPAD_RIGHT);
            bool enter = RawInput.KeyPressed(RawInput.VK_RETURN) | RawInput.KeyPressed(RawInput.VK_SPACE) | RawInput.PadPressed(RawInput.PAD_A);
            bool home = RawInput.KeyPressed(RawInput.VK_HOME);
            bool end = RawInput.KeyPressed(RawInput.VK_END);

            if (!_open)
            {
                return false;
            }

            if (!focused)
            {
                return true;
            }

            if (escape)
            {
                Close();
            }
            else if (up)
            {
                Move(-1);
            }
            else if (down)
            {
                Move(1);
            }
            else if (home)
            {
                _at = 0;
                Say(Items[_at].Describe());
            }
            else if (end)
            {
                _at = Items.Count - 1;
                Say(Items[_at].Describe());
            }
            else if (left)
            {
                Change(-1);
            }
            else if (right || enter)
            {
                Change(1);
            }

            return true;
        }

        internal static void RepeatLine()
        {
            Hub.Speak(_lastLine, true);
        }

        private static void Move(int delta)
        {
            _at = Math.Max(0, Math.Min(Items.Count - 1, _at + delta));
            Say(Items[_at].Describe());
        }

        private static void Change(int delta)
        {
            try
            {
                Items[_at].Change(delta);
            }
            catch (Exception e)
            {
                Hub.LogException("Changing a setting", e);
            }

            Settings.HubSettings.Save();
            Say(Items[_at].Describe());
        }

        private static void Say(string text)
        {
            _lastLine = text;
            Hub.Speak(text, true);
        }

        private static string DescribePictures()
        {
            switch (Settings.HubSettings.Pictures)
            {
                case Settings.PictureSpeech.Everything:
                    return "Picture descriptions while playing: places, characters, items and expressions.";
                case Settings.PictureSpeech.NoExpressions:
                    return "Picture descriptions while playing: places, characters and items, without expressions.";
                default:
                    return "Picture descriptions while playing: only when you press i.";
            }
        }

        private static void ChangePictures(int delta)
        {
            Settings.HubSettings.Pictures = (Settings.PictureSpeech)(((int)Settings.HubSettings.Pictures + delta + 3) % 3);
        }

        private static string DescribeOutput()
        {
            string value = string.IsNullOrEmpty(Settings.HubSettings.SpeechOutput)
                ? "Automatic, now " + Hub.OutputName
                : Settings.HubSettings.SpeechOutput;
            return "Speech output: " + value + ".";
        }

        private static void ChangeOutput(int delta)
        {
            var choices = new List<string> { string.Empty };
            choices.AddRange(Hub.Prism.OutputNames());
            int index = choices.FindIndex(c => string.Equals(c, Settings.HubSettings.SpeechOutput, StringComparison.OrdinalIgnoreCase));
            if (index < 0)
            {
                index = 0;
            }

            // Skip outputs that can't start (a screen reader that isn't running), but stop after a
            // full lap so the list never spins forever.
            for (int tries = 0; tries < choices.Count; tries++)
            {
                index = (index + delta + choices.Count) % choices.Count;
                string choice = choices[index];
                if (Hub.Prism.Select(choice) || choice.Length == 0)
                {
                    Settings.HubSettings.SpeechOutput = choice;
                    return;
                }
            }

            Settings.HubSettings.SpeechOutput = string.Empty;
            Hub.Prism.Select(string.Empty);
        }

        private static string DescribeRate()
        {
            string text = "Windows speech speed: " + Settings.HubSettings.SpeechRate + ".";
            if (!Hub.Prism.SupportsRate)
            {
                text += " This only changes Windows speech, not your screen reader.";
            }

            return text;
        }

        private static void ChangeRate(int delta)
        {
            Settings.HubSettings.SpeechRate = Math.Max(-10, Math.Min(10, Settings.HubSettings.SpeechRate + delta));
            Hub.Prism.Rate = Settings.HubSettings.SpeechRate;
        }
    }
}
