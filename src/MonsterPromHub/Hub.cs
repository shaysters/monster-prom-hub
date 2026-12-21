using System;
using BepInEx.Logging;
using MonsterPromHub.Input;
using MonsterPromHub.Speech;
using UnityEngine;

namespace MonsterPromHub
{
    // What the game modules use from the hub: speech, where their files are, and the log.
    public static class Hub
    {
        public const string Name = "Monster Prom Hub";
        public const string Version = "2.2.0";

        public static ManualLogSource Log { get; internal set; }

        // BepInEx\plugins\MonsterPromHub
        public static string Folder { get; internal set; }

        // BepInEx\plugins\MonsterPromHub\Games\<Game>: the module's own text files.
        public static string GameFolder { get; internal set; }

        // MonsterProm, MonsterCamp, MonsterRoadtrip or MonsterCon.
        public static string GameId { get; internal set; }

        // The game's name as spoken, e.g. "Monster Con".
        public static string GameName { get; internal set; }

        // True while the hub's settings list is open (the game's own input is paused then).
        public static bool SettingsOpen { get { return SettingsMenu.IsOpen; } }

        // Every line spoken since the game started, and when the last one was.
        public static int SpeakCount { get; private set; }
        public static float LastSpeakTime { get; private set; } = -1000f;
        public static string LastSpoken { get; private set; } = string.Empty;

        internal static PrismOutput Prism;
        internal static IHubModule Module;

        public static void Speak(string text, bool interrupt)
        {
            if (string.IsNullOrEmpty(text) || text.Trim().Length == 0)
            {
                return;
            }

            LastSpoken = text;
            LastSpeakTime = Time.realtimeSinceStartup;
            SpeakCount++;

            // Shown only when BepInEx's Debug log level is turned on, for bug reports.
            if (Log != null)
            {
                Log.LogDebug("Speak" + (interrupt ? "!" : "") + ": " + text);
            }
            if (Prism != null)
            {
                Prism.Speak(text, interrupt);
            }

            if (interrupt && _scene != null)
            {
                string cutOff = Time.realtimeSinceStartup - _sceneAt < CutOffWithin && !NewPress() ? _scene : null;
                _scene = null;
                SpeakAfter(cutOff, false);
            }
        }

        private static bool _keyHeld;

        private static bool NewPress()
        {
            return !_keyHeld && RawInput.PlayKeyHeld();
        }

        // Once per frame: whoever plays on doesn't want the last description again.
        internal static void WatchKeys()
        {
            if (NewPress())
            {
                _scene = null;
            }

            _keyHeld = RawInput.PlayKeyHeld();
        }

        // A scene's description that the game's next line cuts off right away is said again after it.
        private const float CutOffWithin = 1.5f;
        private static string _scene;
        private static float _sceneAt;

        // False when the player has turned off the descriptions that come without pressing i.
        public static bool PicturesWhilePlaying
        {
            get { return Settings.HubSettings.Pictures != Settings.PictureSpeech.Off; }
        }

        // A picture's description, after whatever is being said. It isn't "the last line", so
        // repeating gives the game's own words.
        internal static void SpeakAfter(string text, bool isScene)
        {
            if (string.IsNullOrEmpty(text))
            {
                return;
            }

            LastSpeakTime = Time.realtimeSinceStartup;
            if (isScene)
            {
                _scene = text;
                _sceneAt = LastSpeakTime;
            }

            if (Log != null)
            {
                Log.LogDebug("Speak picture: " + text);
            }

            if (Prism != null)
            {
                Prism.Speak(text, false);
            }
        }

        public static void Stop()
        {
            if (Prism != null)
            {
                Prism.Stop();
            }
        }

        // The speech output in use, e.g. "NVDA" or "SAPI".
        public static string OutputName
        {
            get { return Prism != null ? Prism.BackendName : "none"; }
        }

        public static bool GameWindowInFront()
        {
            return Application.isFocused && RawInput.GameWindowInFront();
        }

        // Runs the hub's keys, the module and the update check once a frame. The hub calls it from
        // its own object; a module may call it too from a game patch that is sure to run every
        // frame (Monster Con's SceneController.Update), and the second call in a frame does nothing.
        // True while a text field (a name, pronouns, a room name) is taking typing. The hub
        // ignores its letter keys then; modules should too.
        public static bool TextEntryActive()
        {
            return MonsterPromHub.Input.GameState.TextEntryActive();
        }

        // A stick click this frame on any pad Rewired sees (Monster Roadtrip and Monster Con),
        // found by the button's name so it works the same on Xbox and PlayStation pads.
        public static bool RewiredStickClick(bool right)
        {
            return MonsterPromHub.Input.GameState.RewiredStickClick(right);
        }

        public static void Tick()
        {
            HubDriver.Tick();
        }

        internal static void LogException(string where, Exception e)
        {
            if (Log != null)
            {
                Log.LogWarning(where + " failed: " + e);
            }
        }
    }
}
