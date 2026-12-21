using UnityEngine;

namespace MonsterPromAccessibility.Hooks
{
    // The Monster Prom demo's title screen. The full game has none of these objects.
    internal static class DemoTitle
    {
        // Online and Gallery only show a note there: "Art gallery is available in the full game!"
        internal static string Note(Transform button)
        {
            Transform menu = button.parent;
            if (menu == null || menu.name != "MenuButtons" || !button.name.EndsWith("Label")) return string.Empty;

            if (button.name == "SettingsLabel") LinkPurchaseButton(button.gameObject);

            Transform note = menu.Find(button.name.Replace("Label", "Note"));
            UILabel label = note == null ? null : note.GetComponentInChildren<UILabel>(true);
            return label == null ? string.Empty : EventHooks.StripNguiMarkup(label.text);
        }

        // "Get the game" can only be clicked with a mouse. Put it to the right of Settings.
        private static void LinkPurchaseButton(GameObject settings)
        {
            GameObject button = GameObject.Find("PurchaseGameButton");
            UIKeyNavigation from = settings.GetComponent<UIKeyNavigation>();
            UIKeyNavigation to = button == null ? null : button.GetComponent<UIKeyNavigation>();
            if (from == null || to == null || from.onRight != null) return;

            from.onRight = button;
            to.onLeft = settings;
        }
    }
}
