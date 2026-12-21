using System;
using System.Reflection;
using HarmonyLib;
using MonsterPromHub;

namespace RoadtripAccessibilityProbe
{
    // Installs the patch classes written inside a class one by one, so one that no longer fits
    // the game leaves the others working.
    internal static class Patching
    {
        internal static void Install(Harmony harmony, Type owner)
        {
            foreach (Type patch in owner.GetNestedTypes(BindingFlags.NonPublic))
            {
                if (patch.GetCustomAttributes(typeof(HarmonyPatch), false).Length > 0)
                {
                    Guard("Patch " + owner.Name + "." + patch.Name, () => harmony.CreateClassProcessor(patch).Patch());
                }
            }
        }

        internal static void Guard(string where, Action action)
        {
            try
            {
                action();
            }
            catch (Exception e)
            {
                Hub.Log.LogWarning(where + ": " + e);
            }
        }
    }
}
