using HarmonyLib;

namespace MonsterPromAccessibility.Hooks
{
    // Says each letter typed or picked in a name or other text field, and each one deleted.
    [HarmonyPatch(typeof(UIInput), "Insert")]
    public static class TypingHooks
    {
        static void Prefix(UIInput __instance, out string __state)
        {
            __state = __instance.value ?? string.Empty;
        }

        static void Postfix(UIInput __instance, string __state)
        {
            string now = __instance.value ?? string.Empty;
            if (now == __state) return;

            bool added = now.Length > __state.Length;
            string longer = added ? now : __state;
            string shorter = added ? __state : now;
            string change = longer.StartsWith(shorter, System.StringComparison.Ordinal)
                ? longer.Substring(shorter.Length) : longer;
            if (change == " ") change = "Space";
            Plugin.Speech?.Speak(added ? change : change + " deleted");
        }
    }
}
