using System.Collections.Generic;
using HarmonyLib;
using UnityEngine;

namespace MonsterPromAccessibility.Hooks
{
    // What only the Monster Camp demo has.
    public static class CampDemoHooks
    {
        // The demo's scripts name some characters by what they are. Seats and speakers use the
        // same upper-case names, which otherwise only need a capital letter.
        private static readonly Dictionary<string, string> CharacterNames = new Dictionary<string, string>
        {
            { "REAPER",       "Milo" },
            { "HUNTER",       "Aaravi" },
            { "MOTHMAN",      "Moss Mann" },
            { "NARRATORBODY", "Narrator" },
        };

        internal static string CharacterName(string id)
        {
            if (string.IsNullOrEmpty(id)) return string.Empty;
            string name;
            if (CharacterNames.TryGetValue(id.ToUpper(), out name)) return name;
            return id.Substring(0, 1).ToUpper() + id.Substring(1).ToLower();
        }

        // The cafeteria is the campfire here, and its tables are the logs around the fire. The
        // front log is for players who sit together instead of with a camper: it has a heart on it.
        internal static string CampfireSpot(int table)
        {
            switch (table)
            {
                case 1: return "Right log";
                case 2: return "Left log";
                case 3: return "Back log";
                default: return "Front log, with a heart on it";
            }
        }

        // The sign in the corner of the map, said when it changes.
        private static readonly string[] Times = { "Week 1, morning. ", "Week 1, evening. ", "Week 1, night. " };
        private static int _timeSaid = -1;

        internal static string TimeOfDay()
        {
            int turn = Traverse.Create(GameManager.Instance).Field("mCurrentTurn").GetValue<int>();
            if (turn == _timeSaid || turn < 0 || turn >= Times.Length) return string.Empty;
            _timeSaid = turn;
            return Times[turn];
        }

        // The camp's places reuse Monster Prom's objects (the Lake is OutdoorsSign), so their names
        // come from the sign's label. OutdoorsTrigger, the place on the map, shares the sign's name.
        internal static string PlaceName(Transform button)
        {
            Transform places = button.parent;
            if (places == null || places.name != "LocationsContainer") return null;

            Transform sign = button;
            if (button.name.EndsWith("Trigger"))
                sign = places.Find(button.name.Substring(0, button.name.Length - "Trigger".Length) + "Sign");
            UILabel label = sign == null ? null : sign.GetComponentInChildren<UILabel>();
            return label == null ? null : EventHooks.StripNguiMarkup(label.text).Replace("Hq", "HQ");
        }

        // The first screen is a looping trailer with "Press any button to play" as a picture.
        // The demo comes back to it at the end.
        [HarmonyPatch(typeof(fadermaterial), "Update")]
        static class Patch_TrailerScreen
        {
            private static fadermaterial _said;

            static void Prefix(fadermaterial __instance)
            {
                // A second after it opens, so the hub's own welcome comes first.
                if (_said == __instance || Time.timeSinceLevelLoad < 1f || !Application.isFocused) return;
                _said = __instance;
                Plugin.Speech?.Speak("Monster Camp demo. Press any button to play.", interrupt: false);
            }
        }

        // Monster Prom's shop table is still here, off the edge of the picture, and the first arrow
        // key lands on it. Nobody can sit there, so the focus goes to the first log instead.
        [HarmonyPatch(typeof(MapNavigation), "Update")]
        static class Patch_NoShopTable
        {
            static void Postfix()
            {
                GameObject focused = UICamera.hoveredObject;
                if (focused == null || focused.name != "Table5Button") return;
                Transform log = focused.transform.parent.Find("Table1Button");
                if (log != null) UICamera.hoveredObject = log.gameObject;
            }
        }

        // The letters open with "A" focused a moment after the prompt; it waits its turn instead
        // of cutting the prompt off.
        private static bool _firstLetterWaits;

        internal static bool WaitsForPrompt()
        {
            bool waits = _firstLetterWaits;
            _firstLetterWaits = false;
            return waits;
        }

        // Moss Mann's rumor: pick a player, pick two phrases, then type one. The phrases and the
        // players are ordinary buttons; the prompt above them is what needs saying.
        [HarmonyPatch(typeof(MapNavigation), "SetNavigationMode")]
        static class Patch_RumorScreens
        {
            static void Postfix(MapNavigation __instance, MapNavigation.ENavigationMode aNavigationMode)
            {
                UILabel prompt;
                string help = string.Empty;
                switch (aNavigationMode)
                {
                    case MapNavigation.ENavigationMode.RumorPlayer:
                        prompt = __instance.RumorPlayersLabel;
                        break;
                    case MapNavigation.ENavigationMode.RumorStatsWords:
                        prompt = __instance.RumorStatWordsLabel;
                        break;
                    case MapNavigation.ENavigationMode.RumorQuantityWords:
                        prompt = __instance.RumorQuantityWordsLabel;
                        break;
                    case MapNavigation.ENavigationMode.RumorCustomWords:
                        prompt = __instance.RumorCustomWordLabel;
                        help = " Type it and press Enter, or pick letters with the arrow keys or D-pad.";
                        break;
                    default:
                        return;
                }
                if (prompt == null) return;
                string first = string.Empty;
                if (aNavigationMode == MapNavigation.ENavigationMode.RumorCustomWords)
                    _firstLetterWaits = true;
                else
                    first = " " + MenuHooks.TextOf(UICamera.hoveredObject);
                Plugin.Speech?.Speak(EventHooks.StripNguiMarkup(prompt.text).TrimEnd('.', ' ') + (help.Length > 0 ? "." : string.Empty) + help + first);
            }
        }

        [HarmonyPatch(typeof(MapNavigation), "ConfirmRumorCustomWord")]
        static class Patch_RumorWordDone
        {
            static void Prefix(UILabel aLabel)
            {
                string word = aLabel == null ? null : EventHooks.StripNguiMarkup(aLabel.text);
                Plugin.Speech?.Speak(string.IsNullOrEmpty(word) ? "Left empty." : word);
            }
        }
    }
}
