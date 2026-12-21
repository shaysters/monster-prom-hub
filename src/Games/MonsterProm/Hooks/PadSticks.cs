using UnityEngine;

namespace MonsterPromAccessibility.Hooks
{
    // Stick clicks through Unity's own input. Unity numbers a pad's buttons by kind: Xbox pads
    // click the sticks as buttons 8 and 9, PlayStation pads as 10 and 11 (their 8 and 9 are
    // Share or Create, and Options). The game uses none of these.
    internal static class PadSticks
    {
        internal static bool Pressed(bool right)
        {
            string[] names;
            try
            {
                names = Input.GetJoystickNames();
            }
            catch
            {
                return false;
            }

            for (int i = 0; i < names.Length && i < 8; i++)
            {
                if (string.IsNullOrEmpty(names[i]))
                {
                    continue;
                }

                int button = IsPlayStation(names[i]) ? (right ? 11 : 10) : (right ? 9 : 8);
                if (Input.GetKeyDown((KeyCode)((int)KeyCode.Joystick1Button0 + i * 20 + button)))
                {
                    return true;
                }
            }

            return false;
        }

        private static bool IsPlayStation(string name)
        {
            string n = name.ToLowerInvariant();
            return n.Contains("wireless controller") || n.Contains("dualsense") || n.Contains("dualshock")
                || n.Contains("playstation") || n.Contains("ps4") || n.Contains("ps5") || n.Contains("sony");
        }
    }
}
