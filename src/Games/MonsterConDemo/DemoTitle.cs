using BeautifulGlitch;
using UnityEngine;

namespace MonsterConAccessibilityMod
{
    // Two buttons on the demo's title screen only show a note saying the full game has them.
    internal static class DemoTitle
    {
        internal static string Note(ButtonHandler button)
        {
            Transform container = button.transform.parent;
            Transform note = container == null ? null : container.Find("ExtraNote");
            UILabel label = note == null ? null : note.GetComponentInChildren<UILabel>(true);
            return label == null ? string.Empty : UiTextReader.Clean(label.text);
        }
    }
}
