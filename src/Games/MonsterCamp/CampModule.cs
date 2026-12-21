using MonsterPromHub;
using UnityEngine;

namespace GameMod
{
    // Monster Prom 2: Monster Camp, as a Monster Prom Hub module. This mod ran on MelonLoader
    // before; it now runs on BepInEx with the other three games.
    public sealed class CampModule : IHubModule
    {
        private Toolkit.ToolkitBootstrap _toolkit;

        public void Initialize(GameObject host)
        {
            _toolkit = new Toolkit.ToolkitBootstrap(Hub.Log);
            _toolkit.Initialize();
        }

        public void Tick()
        {
            if (_toolkit == null || !Application.isFocused)
            {
                return;
            }

            Toolkit.Hooks.OnlineCodeHooks.Tick();
        }

        public void Repeat()
        {
            _toolkit?.RepeatLast();
        }

        public void SpeakStats()
        {
            _toolkit?.SpeakCurrentStats();
        }

        public void SpeakOnlineCode()
        {
            Toolkit.Hooks.OnlineCodeHooks.SpeakCurrentCode();
        }

        // The hub reads g, t, o and m. Monster Camp keeps r for repeat, which the game doesn't
        // use. c isn't used any more: the game uses it for the next subsection.
        public bool IsPressed(HubAction action)
        {
            switch (action)
            {
                case HubAction.Repeat:
                    return Input.GetKeyDown(KeyCode.R) || PadSticks.Pressed(false);
                case HubAction.Stats:
                    return PadSticks.Pressed(true);
                default:
                    return false;
            }
        }

        public void Shutdown()
        {
            _toolkit?.Dispose();
            _toolkit = null;
        }
    }
}
