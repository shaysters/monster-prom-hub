using System;
using BepInEx.Logging;
using MonsterPromHub;

namespace MonsterConAccessibilityMod
{
    // Sends speech to Monster Prom Hub, which speaks through Prism (a running screen reader,
    // or Windows speech). Keeps Monster Con's own rule of dropping a line said twice in a row
    // within a quarter of a second.
    internal sealed class SpeechBridge : IDisposable
    {
        private readonly ManualLogSource _log;
        private string _lastText;
        private float _lastSpeechTime;

        internal SpeechBridge(ManualLogSource log)
        {
            _log = log;
        }

        internal void Initialize()
        {
            _log.LogInfo("Speech: Monster Prom Hub, through " + Hub.OutputName);
        }

        internal void Speak(string text, bool interrupt)
        {
            text = UiTextReader.Clean(text);
            if (string.IsNullOrEmpty(text))
            {
                return;
            }

            float now = UnityEngine.Time.realtimeSinceStartup;
            if (text == _lastText && now - _lastSpeechTime < 0.25f)
            {
                return;
            }

            _lastText = text;
            _lastSpeechTime = now;
            Hub.Speak(text, interrupt);
        }

        internal void Silence()
        {
            Hub.Stop();
        }

        public void Dispose()
        {
        }
    }
}
