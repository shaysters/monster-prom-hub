using HarmonyLib;
using UnityEngine;

namespace RoadtripAccessibilityProbe
{
    // The demo's title screen has buttons the full game doesn't: two whose words are part of the
    // picture, and two that only show a note saying the full game has them.
    internal static class DemoTitle
    {
        internal static string ButtonSpeech(GameObject button, string text)
        {
            switch (button.name)
            {
                case "DiscordButton": return "Join the Discord";
                case "SteamButton": return "Wishlist the game on Steam";
            }

            Transform container = button.transform.parent;
            if (container == null || !container.name.EndsWith("ButtonContainer"))
            {
                return text;
            }

            foreach (Transform child in container)
            {
                UILabel note = child.name.StartsWith("Tooltip") ? child.GetComponentInChildren<UILabel>(true) : null;
                if (note != null)
                {
                    return UiTextUtility.JoinSpeechParts(new System.Collections.Generic.List<string>
                    {
                        text, UiTextUtility.NormalizeForSpeech(note.text)
                    });
                }
            }

            return text;
        }
    }
}
