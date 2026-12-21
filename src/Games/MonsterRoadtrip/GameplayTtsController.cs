using System;
using System.Collections;
using System.Reflection;
using HarmonyLib;
using UnityEngine;

namespace RoadtripAccessibilityProbe
{
    internal sealed class GameplayTtsController : MonoBehaviour
    {
        private bool _wasShowMissionPointsHeld;

        private void Update()
        {
            if (Plugin.Speech == null || MonsterPromHub.Hub.SettingsOpen || !Plugin.IsInteractionAllowed())
            {
                return;
            }

            // Monster Prom Hub handles g, t, o, m and the stick clicks; see IsPressed.
            OnlineCodeAnnouncer.Tick();

            if (IsMissionPointsSummaryPressed())
            {
                string missions = UiTextUtility.BuildMissionPointsSummary();
                if (!string.IsNullOrEmpty(missions))
                {
                    Plugin.Speech.Speak(missions, interrupt: true, sourceTag: "hotkey:prankdollarz");
                }
            }
        }

        internal static void RepeatLast()
        {
            Plugin.Speech?.RepeatLast("hotkey:repeat");
        }

        internal static void SpeakStats()
        {
            string stats = UiTextUtility.BuildStatsSummary();
            Plugin.Speech?.Speak(stats, interrupt: true, sourceTag: "hotkey:stats");
        }

        // The keys Roadtrip kept before Monster Prom Hub: g to repeat, and Unity's and Rewired's
        // view of the stick clicks (which also catches controllers that aren't XInput pads).
        internal static bool IsPressed(MonsterPromHub.HubAction action)
        {
            if (!Plugin.IsInteractionAllowed())
            {
                return false;
            }

            switch (action)
            {
                // g (repeat), t and the hub's other keys are read by the hub. This game uses r
                // itself (Prank Dares), so Monster Roadtrip doesn't take it.
                // Stick clicks are looked up by name in Rewired, so they work on Xbox and
                // PlayStation pads alike (button numbers differ between them).
                case MonsterPromHub.HubAction.Repeat:
                    return MonsterPromHub.Hub.RewiredStickClick(false);
                case MonsterPromHub.HubAction.Stats:
                    return MonsterPromHub.Hub.RewiredStickClick(true);
                default:
                    return false;
            }
        }

        private bool IsMissionPointsSummaryPressed()
        {
            bool isHeld = Input.GetKey(KeyCode.Q) || UiTextUtility.IsGameShowMissionPointsHeld();
            bool pressed = isHeld && !_wasShowMissionPointsHeld;
            _wasShowMissionPointsHeld = isHeld;
            return pressed;
        }
    }
}
