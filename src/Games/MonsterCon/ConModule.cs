using MonsterPromHub;
using UnityEngine;

namespace MonsterConAccessibilityMod
{
    // Monster Prom 4: Monster Con, as a Monster Prom Hub module.
    public sealed class ConModule : IHubModule
    {
        public void Initialize(GameObject host)
        {
            host.AddComponent<Plugin>();
        }

        public void Tick()
        {
            if (Plugin.IsGameWindowFocused())
            {
                OnlineCodeAccessibility.Tick();
            }
        }

        public void Repeat()
        {
            Plugin.RepeatLastSpoken();
        }

        public void SpeakStats()
        {
            Plugin.SpeakCurrentStats();
        }

        public void SpeakOnlineCode()
        {
            OnlineCodeAccessibility.SpeakCurrentCode();
        }

        public bool IsPressed(HubAction action)
        {
            return HotkeyAccessibility.IsPressed(action);
        }

        public void Shutdown()
        {
        }
    }
}
