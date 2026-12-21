using System.Collections;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using HarmonyLib;
using MonsterPromAccessibility.Speech;
using MonsterPromHub;
using UnityEngine;

namespace MonsterPromAccessibility.Hooks
{
    // The gallery: tabs, pages, each picture's description, and the event checklist.
    // The game has no words for its pictures; the descriptions are in Pictures.txt.
    public static class GalleryHooks
    {
        private static SpeechRouter _speech;
        private static readonly PictureReader Reader = new PictureReader();
        private static readonly Regex HasAlpha = new Regex(@"[a-zA-Z0-9]", RegexOptions.Compiled);

        public static void Initialize(SpeechRouter speech)
        {
            _speech = speech;
            Pictures.ScreenSource = DescribeOpenPicture;
        }

        // What a gallery thumbnail says when it gets focus, or empty when go isn't one.
        internal static string DescribeThumbnail(GameObject go)
        {
            GalleryImage image = go.GetComponent<GalleryImage>();
            if (image == null) return string.Empty;

            var names = Names(image.GetSprite(), image.GetSprite2(), image.GetSprite3());
            if (names.Count == 0 || IsIconShown(go, "LockIcon")) return "Locked picture";

            string text = Pictures.Describe(names);
            string lead = "Picture " + (go.transform.GetSiblingIndex() + 1) + (IsIconShown(go, "IconNew") ? ", new" : "") + ".";
            return text.Length > 0 ? lead + " " + text : lead;
        }

        private static bool IsIconShown(GameObject go, string child)
        {
            Transform t = go.transform.Find(child);
            UI2DSprite icon = t == null ? null : t.GetComponent<UI2DSprite>();
            return icon != null && icon.enabled && icon.gameObject.activeInHierarchy;
        }

        private static List<string> Names(params Sprite[] sprites)
        {
            var names = new List<string>();
            foreach (Sprite s in sprites)
            {
                if (s != null) names.Add(s.name);
            }
            return names;
        }

        // The picture open in the gallery; its layers from the back to the front.
        private static List<string> OpenNames(GalleryManager g)
        {
            return g.FullscreenImagePanel.activeInHierarchy
                ? Names(g.FullscreenSprite.sprite2D, g.FullscreenSprite2.sprite2D, g.FullscreenSprite3.sprite2D, g.FullscreenSpriteVariation.sprite2D)
                : Names(g.FocusImageSprite.sprite2D, g.FocusImageSprite2.sprite2D, g.FocusImageSprite3.sprite2D, g.FocusImageSpriteVariation.sprite2D);
        }

        private static string DescribeOpenPicture()
        {
            GalleryManager g = GalleryManager.Instance;
            if (g == null || !(g.FocusImagePanel.activeInHierarchy || g.FullscreenImagePanel.activeInHierarchy)) return string.Empty;
            return Pictures.Describe(OpenNames(g));
        }

        // "Page 2 of 5. 7 of 10 pictures unlocked."
        private static string PageSummary(GalleryManager g)
        {
            Traverse t = Traverse.Create(g);
            string tab = t.Field("mCurrentTab").GetValue().ToString();
            int page = t.Field("mCurrentPage").GetValue<int>();
            string text = "Page " + (page + 1) + " of " + Mathf.Max(1, t.Field("mMaxPages").GetValue<int>()) + ".";
            var shown = t.Field("mAvailableImages_" + tab).GetValue() as List<bool>;
            var slots = t.Field("GalleryImages").GetValue() as GalleryImage[];
            if (shown == null || slots == null) return text;

            int first = page * slots.Length, count = 0, unlocked = 0;
            for (int i = first; i < shown.Count && i < first + slots.Length; i++)
            {
                count++;
                if (shown[i]) unlocked++;
            }
            return text + " " + unlocked + " of " + count + " pictures unlocked.";
        }

        // The event checklist has nothing to move to, so its whole page is read.
        private static string ChecklistPage(GalleryManager g)
        {
            var items = Traverse.Create(g).Field("GalleryEventChecklistItems").GetValue() as GalleryEventChecklistItem[];
            if (items == null) return string.Empty;

            var lines = new List<string>();
            int hidden = 0;
            foreach (GalleryEventChecklistItem item in items)
            {
                if (item == null || !item.gameObject.activeSelf) continue;
                string name = EventHooks.StripNguiMarkup(item.itemNameLabel.text);
                if (string.IsNullOrEmpty(name) || !HasAlpha.IsMatch(name))
                {
                    hidden++;
                    continue;
                }

                var outcomes = new List<string>();
                AddOutcome(outcomes, item.outcome1Container, item.uiLabelOutcome1, item.checkOutcome1);
                AddOutcome(outcomes, item.outcome2Container, item.uiLabelOutcome2, item.checkOutcome2);
                AddOutcome(outcomes, item.outcome3Container, item.uiLabelOutcome3, item.checkOutcome3);
                AddOutcome(outcomes, item.outcome4Container, item.uiLabelOutcome4, item.checkOutcome4);
                lines.Add(name + ": " + string.Join(", ", outcomes.ToArray()) + ".");
            }

            if (hidden > 0) lines.Add(hidden + (hidden == 1 ? " event" : " events") + " not seen yet.");
            return string.Join(" ", lines.ToArray());
        }

        private static void AddOutcome(List<string> outcomes, GameObject box, UILabel label, UI2DSprite check)
        {
            if (box != null && box.activeSelf)
            {
                outcomes.Add(EventHooks.StripNguiMarkup(label.text) + (check.enabled ? " seen" : " not seen"));
            }
        }

        private static void SpeakTab(GalleryManager g, string name)
        {
            if (_speech != null) _speech.Speak("Gallery tab: " + name + ". " + PageSummary(g));
        }

        [HarmonyPatch(typeof(GalleryManager), "SetTabEndings")]
        static class Patch_SetTabEndings
        {
            static void Postfix(GalleryManager __instance) { SpeakTab(__instance, "Endings"); }
        }

        [HarmonyPatch(typeof(GalleryManager), "SetTabPolaroids")]
        static class Patch_SetTabPolaroids
        {
            static void Postfix(GalleryManager __instance) { SpeakTab(__instance, "Polaroids"); }
        }

        [HarmonyPatch(typeof(GalleryManager), "SetTabFanart")]
        static class Patch_SetTabFanart
        {
            static void Postfix(GalleryManager __instance) { SpeakTab(__instance, "Fanart"); }
        }

        [HarmonyPatch(typeof(GalleryManager), "SetTabMonstersonas")]
        static class Patch_SetTabMonstersonas
        {
            static void Postfix(GalleryManager __instance) { SpeakTab(__instance, "Monstersonas"); }
        }

        [HarmonyPatch(typeof(GalleryManager), "SetTabMoreArt")]
        static class Patch_SetTabMoreArt
        {
            static void Postfix(GalleryManager __instance) { SpeakTab(__instance, "More Art"); }
        }

        [HarmonyPatch(typeof(GalleryManager), "SetTabEventChecklist")]
        static class Patch_SetTabEventChecklist
        {
            static void Postfix(GalleryManager __instance)
            {
                if (_speech == null) return;
                _speech.Speak("Gallery tab: Event checklist. " + PageSummary(__instance) + " " + ChecklistPage(__instance));
            }
        }

        // Both page buttons slide the next page in; the page is read once it is there.
        [HarmonyPatch(typeof(GalleryManager), "CoNavigatePageTransition")]
        static class Patch_Page
        {
            static void Postfix(GalleryManager __instance)
            {
                if (_speech != null) _speech.Speak(PageSummary(__instance));
            }
        }

        [HarmonyPatch(typeof(GalleryManager), "CoNavigatePageEventChecklistTransition")]
        static class Patch_ChecklistPage
        {
            static void Postfix(GalleryManager __instance, ref IEnumerator __result)
            {
                __result = ReadAfter(__instance, __result);
            }
        }

        // Kept outside the patch class: Harmony reads the attributes of every method in one, and
        // this game's old runtime doesn't know the attribute the compiler puts on a "yield" method.
        private static IEnumerator ReadAfter(GalleryManager g, IEnumerator slide)
        {
            while (slide.MoveNext()) yield return slide.Current;
            if (_speech != null) _speech.Speak(PageSummary(g) + " " + ChecklistPage(g));
        }

        // A picture opens: the game's own text for it (the artist, a note), then what it shows.
        [HarmonyPatch(typeof(GalleryManager), "ShowFocusImage")]
        static class Patch_ShowFocusImage
        {
            static void Postfix(GalleryManager __instance)
            {
                if (_speech == null || !__instance.FocusImagePanel.activeSelf) return;

                string label = __instance.FocusTextBox.activeSelf && __instance.FocusTextLabel != null
                    ? EventHooks.StripNguiMarkup(__instance.FocusTextLabel.text)
                    : string.Empty;
                if (!string.IsNullOrEmpty(label) && !HasAlpha.IsMatch(label)) label = string.Empty;

                string text = Reader.All(OpenNames(__instance));
                if (!string.IsNullOrEmpty(label)) text = (label.TrimEnd('.', ' ') + ". " + text).Trim();
                if (__instance.FocusVariationButton.gameObject.activeSelf) text += " Has variations.";
                _speech.Speak(string.IsNullOrEmpty(text.Trim()) ? "Picture without a description" : text.Trim());
            }
        }

        // The variation button swaps one layer: say only what is new.
        [HarmonyPatch(typeof(GalleryManager), "AdvanceFocusVariation")]
        static class Patch_AdvanceFocusVariation
        {
            static void Postfix(GalleryManager __instance)
            {
                if (_speech == null) return;
                string text = Reader.Changed(OpenNames(__instance));
                int number = Traverse.Create(__instance).Field("mCurrentFocusVariationNumber").GetValue<int>() + 1;
                _speech.Speak(text.Length > 0 ? text : "Variation " + number);
            }
        }
    }
}
