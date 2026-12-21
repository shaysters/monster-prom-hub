using MonsterPromHub;

namespace GameMod.Toolkit.Speech
{
    // Speech goes to Monster Prom Hub, which speaks through Prism (a running screen reader, or
    // Windows speech).
    internal sealed class HubSpeechProvider : ISpeechProvider
    {
        public string Name => "Monster Prom Hub (" + Hub.OutputName + ")";

        public bool Initialize()
        {
            return true;
        }

        public void Speak(string text, bool interrupt)
        {
            Hub.Speak(text, interrupt);
        }

        public void Stop()
        {
            Hub.Stop();
        }

        public void Dispose()
        {
        }
    }
}
