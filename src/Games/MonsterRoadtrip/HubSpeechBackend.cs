using MonsterPromHub;

namespace RoadtripAccessibilityProbe
{
    // Speech goes to Monster Prom Hub, which speaks through Prism (a running screen reader, or
    // Windows speech).
    internal sealed class HubSpeechBackend : ISpeechBackend
    {
        public string Name => "Monster Prom Hub (" + Hub.OutputName + ")";

        public void Speak(string text, bool interrupt)
        {
            Hub.Speak(text, interrupt);
        }

        public void Dispose()
        {
        }
    }
}
