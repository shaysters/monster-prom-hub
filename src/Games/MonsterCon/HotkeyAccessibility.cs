using MonsterPromHub;
using UnityEngine;

namespace MonsterConAccessibilityMod
{
    // Monster Prom Hub reads r, t, c and the stick clicks straight from Windows and XInput.
    // This adds Unity's own view of the same keys and buttons, as the Monster Con mod always
    // did, which also catches controllers that aren't XInput pads.
    internal static class HotkeyAccessibility
    {
        internal static bool IsPressed(HubAction action)
        {
            switch (action)
            {
                case HubAction.Repeat:
                    return IsAnyKeyDown(
                        KeyCode.R,
                        KeyCode.JoystickButton8,
                        KeyCode.Joystick1Button8,
                        KeyCode.Joystick2Button8,
                        KeyCode.Joystick3Button8,
                        KeyCode.Joystick4Button8);
                case HubAction.Stats:
                    return IsAnyKeyDown(
                        KeyCode.T,
                        KeyCode.JoystickButton9,
                        KeyCode.Joystick1Button9,
                        KeyCode.Joystick2Button9,
                        KeyCode.Joystick3Button9,
                        KeyCode.Joystick4Button9);
                case HubAction.OnlineCode:
                    return IsAnyKeyDown(KeyCode.C);
                default:
                    return false;
            }
        }

        private static bool IsAnyKeyDown(params KeyCode[] keys)
        {
            for (int i = 0; i < keys.Length; i++)
            {
                KeyCode key = keys[i];
                if (Input.GetKeyDown(key) || UICamera.GetKeyDown(key))
                {
                    return true;
                }
            }

            return false;
        }
    }
}
