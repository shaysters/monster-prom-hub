using MonsterPromHub;
using UnityEngine;

namespace RoadtripAccessibilityProbe
{
    // Monster Prom 3: Monster Roadtrip, as a Monster Prom Hub module. Repeat replays only
    // dialogue lines (those tagged "dialog:"), as this game's mod always has.
    public sealed class RoadtripModule : IHubModule
    {
        public void Initialize(GameObject host)
        {
            host.AddComponent<Plugin>();
        }

        public void Tick()
        {
#if !ROADTRIP_DEMO
            StickerStudio.Tick();
#endif
        }

        public void Repeat()
        {
            GameplayTtsController.RepeatLast();
        }

        public void SpeakStats()
        {
            GameplayTtsController.SpeakStats();
        }

        public void SpeakOnlineCode()
        {
            OnlineCodeAnnouncer.SpeakCurrentCode();
        }

        public bool IsPressed(HubAction action)
        {
            return GameplayTtsController.IsPressed(action);
        }

        public void Shutdown()
        {
        }
    }
}
