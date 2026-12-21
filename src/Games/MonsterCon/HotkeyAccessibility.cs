using MonsterPromHub;
using UnityEngine;

namespace MonsterConAccessibilityMod
{
    // Monster Prom Hub reads g, t, o, m and XInput stick clicks itself. This adds what Monster
    // Con keeps on top:
    // - r repeats, as it always did here (the game doesn't use r).
    // - Stick clicks through Rewired, found by the button's name, so PlayStation pads work too.
    //   Unity's button 8 and 9 aren't used: on a DualSense those are Create and Options, and
    //   Options pauses the game.
    // c is not used any more: the game uses it for the next subsection.
    internal static class HotkeyAccessibility
    {
        internal static bool IsPressed(HubAction action)
        {
            switch (action)
            {
                case HubAction.Repeat:
                    return IsKeyDown(KeyCode.R) || Hub.RewiredStickClick(false);
                case HubAction.Stats:
                    return Hub.RewiredStickClick(true);
                default:
                    return false;
            }
        }

        private static bool IsKeyDown(KeyCode key)
        {
            return Input.GetKeyDown(key) || UICamera.GetKeyDown(key);
        }
    }
}
