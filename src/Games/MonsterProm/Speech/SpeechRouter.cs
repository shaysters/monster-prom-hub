using BepInEx.Logging;
using MonsterPromHub;
using UnityEngine;

namespace MonsterPromAccessibility.Speech
{
    // Sends speech to Monster Prom Hub, which speaks through Prism (a running screen reader, or
    // Windows speech). Speech output and Windows speech speed are in the hub's settings list (m).
    public class SpeechRouter
    {
        private readonly ManualLogSource _log;
        private string _lastSpoken = string.Empty;

        // Time.realtimeSinceStartup of the last thing spoken.
        public float LastSpeakTime { get; private set; }

        // How many lines have been spoken since the game started.
        public int SpeakCount { get; private set; }

        public SpeechRouter(ManualLogSource log)
        {
            _log = log;
        }

        public void Initialize()
        {
            _log.LogInfo("Speech: Monster Prom Hub, through " + Hub.OutputName);
        }

        public void Speak(string text, bool interrupt = true)
        {
            if (string.IsNullOrEmpty(text)) return;
            if (!Application.isFocused) return;
            text = text.Replace('\n', ' ').Replace('\r', ' ');
            _lastSpoken = text;
            LastSpeakTime = Time.realtimeSinceStartup;
            SpeakCount++;
            Hub.Speak(text, interrupt);
        }

        public void RepeatLast()
        {
            if (!string.IsNullOrEmpty(_lastSpoken))
                Hub.Speak(_lastSpoken, true);
        }

        public void Stop()
        {
            Hub.Stop();
        }

        public string ActiveProviderName => Hub.OutputName;

        public void Dispose()
        {
        }
    }
}
