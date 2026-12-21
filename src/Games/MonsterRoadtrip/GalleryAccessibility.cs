using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using BeautifulGlitch;
using BeautifulGlitchConfig;
using Game;
using HarmonyLib;
using MonsterPromHub;
using UnityEngine;

namespace RoadtripAccessibilityProbe
{
    // The gallery: tabs, pages, each picture with its description and variations, items, places,
    // achievements, special goals, the event checklist and the statistics page. The game has no
    // words for its pictures; the descriptions are in Pictures.txt and GalleryDescriptions.txt.
    internal static class GalleryAccessibility
    {
        private static readonly PictureReader Reader = new PictureReader();
        private static GalleryUIManager _manager;
        private static GalleryImage _lastThumbnail;
        private static GalleryImage _closeUpOf;

        internal static void Install(Harmony harmony)
        {
            Patching.Install(harmony, typeof(GalleryAccessibility));
        }

        // What a button or picture of the gallery says when it gets focus: empty for anything
        // else, null when it will be said a moment later instead.
        internal static string Describe(GameObject go)
        {
            if (_manager == null || go == null)
            {
                return string.Empty; // Set when the gallery opens.
            }

            GalleryImage image = go.GetComponent<GalleryImage>();
            if (image != null)
            {
                _lastThumbnail = image;
                if (image.hoverSetsFocusImage && CloseUp() != null && _closeUpOf != image)
                {
                    return null; // Its name and close-up are filled in after this.
                }

                return Thumbnail(image);
            }

            GalleryTab tab = go.GetComponent<GalleryTab>();
            if (tab != null)
            {
                return CurrentTab() == tab ? TabName(tab) + " tab, selected. " + PageText() : TabName(tab) + " tab" + NewNote(tab.newSprite);
            }

            FakeGalleryTab group = go.GetComponent<FakeGalleryTab>();
            if (group != null)
            {
                var children = Traverse.Create(group).Field("mChildTabs").GetValue<List<GalleryTab>>();
                string name = children == null || children.Count == 0 ? string.Empty
                    : Plugin.Localization.Get(children[0].tabType == GalleryTabType.Sketches || children[0].tabType == GalleryTabType.Fanarts
                        ? "MOD_GALLERY_TAB_Sketches" : "MOD_GALLERY_TAB_Backgrounds");
                return (name + " tabs").Trim() + NewNote(group.newSprite);
            }

            if (go.GetComponent<GalleryCreditsVideoHelper>() != null)
            {
                return "Play the credits";
            }

            if (Is(_manager.pageNavigation.pageDownButton, go)) return Plugin.Localization.Get("MOD_GALLERY_NEXT_PAGE");
            if (Is(_manager.pageNavigation.pageUpButton, go)) return Plugin.Localization.Get("MOD_GALLERY_PREV_PAGE");

            FocusPanel panel = _manager.focusPanel;
            if (Is(panel.rightButton, go)) return "Next picture";
            if (Is(panel.leftButton, go)) return "Previous picture";
            if (Is(panel.fullscreenButton, go)) return "Full screen";
            if (Is(panel.closeButton, go))
            {
                // It gets focus when a picture opens; the picture's description comes first.
                return Plugin.Speech.WasRecentSource("gallery:read", 1f) ? null : "Close picture";
            }

            if (panel.benchPcVariationButton != null)
            {
                if (Is(panel.benchPcVariationButton.variationAdvanceButton, go)) return "Player: next";
                if (Is(panel.benchPcVariationButton.variationGoBackButton, go)) return "Player: previous";
            }

            foreach (GalleryVariationButton v in panel.variationButtons)
            {
                if (Is(v.variationAdvanceButton, go)) return VariationName(v.variationNameLabel) + ": next";
                if (Is(v.variationGoBackButton, go)) return VariationName(v.variationNameLabel) + ": previous";
            }

            GalleryImagesLayout_CustomFocus closeUp = CloseUp();
            if (closeUp != null)
            {
                foreach (GalleryCustomFocusVariationButton v in closeUp.variationButtons)
                {
                    if (Is(v.variationAdvanceButton, go)) return VariationName(v.variationNameLabel) + ": next";
                    if (Is(v.variationGoBackButton, go)) return VariationName(v.variationNameLabel) + ": previous";
                }
            }

            return string.Empty;
        }

        // For the i key; empty outside the gallery.
        internal static string DescribeScreen()
        {
            if (_manager == null)
            {
                return string.Empty;
            }

            if (PictureOpen())
            {
                return OpenWords(false);
            }

            return _lastThumbnail != null && _lastThumbnail.gameObject.activeInHierarchy ? Thumbnail(_lastThumbnail) : PageText();
        }

        private static bool Is(ButtonHandler button, GameObject go)
        {
            return button != null && button.gameObject == go;
        }

        private static string NewNote(UI2DSprite sprite)
        {
            return sprite != null && sprite.gameObject.activeSelf && sprite.enabled ? ", has new pictures" : string.Empty;
        }

        private static string VariationName(UILabel label)
        {
            string name = Text(label);
            return name.Length > 0 ? name : "Variation";
        }

        private static string Text(UILabel label)
        {
            return label == null ? string.Empty : UiTextUtility.NormalizeForSpeech(label.text);
        }

        private static GalleryTab CurrentTab()
        {
            return Traverse.Create(_manager).Field("mCurrentTab").GetValue<GalleryTab>();
        }

        private static GalleryImagesLayout Layout()
        {
            return Traverse.Create(_manager).Field("mCurrentLayout").GetValue<GalleryImagesLayout>();
        }

        // Items, places, character icons and the like show a close-up beside the thumbnails.
        private static GalleryImagesLayout_CustomFocus CloseUp()
        {
            return Layout() as GalleryImagesLayout_CustomFocus;
        }

        private static string TabName(GalleryTab tab)
        {
            return Plugin.Localization.Get("MOD_GALLERY_TAB_" + tab.tabType);
        }

        private static GalleryImageData Data(GalleryImage image)
        {
            return Traverse.Create(image).Method("GetCurrentGalleryImageData").GetValue<GalleryImageData>();
        }

        private static string Thumbnail(GalleryImage image)
        {
            GalleryImageData data = Data(image);
            if (data == null)
            {
                return "Empty";
            }

            var check = image as GalleryImage_EventChecklist;
            if (check != null)
            {
                return Checklist(check);
            }

            var parts = new List<string>();
            var achievement = image as GalleryImage_Achievement;
            if (achievement != null)
            {
                Add(parts, Text(achievement.itemNameLabel) + (achievement.thumbnailSprite.sprite2D != null ? ", unlocked" : ", locked"));
                Add(parts, Text(achievement.itemDescriptionLabel));
                return Joined(parts);
            }

            var special = image as GalleryImage_SpecialStuff;
            if (special != null)
            {
                Add(parts, Text(special.itemNameLabel) + (special.lockedSprite.enabled ? ", done" : ", not done yet"));
            }
            else if (image.lockedSprite != null && image.lockedSprite.enabled)
            {
                return "Locked picture";
            }

            GalleryImagesLayout_CustomFocus closeUp = CloseUp();
            bool inCloseUp = closeUp != null && _closeUpOf == image;
            if (inCloseUp)
            {
                if (special == null) Add(parts, Text(closeUp.nameLabel));
                Add(parts, Text(closeUp.descriptionLabel));
            }
            else if (special == null)
            {
                Add(parts, GameTitle(data));
            }

            if (special == null)
            {
                List<string> names = ThumbnailNames(image);
                if (inCloseUp)
                {
                    Add(parts, ItemStat(names));
                    List<string> large = CloseUpNames(closeUp);
                    string words = Reader.All(large);
                    Add(parts, words.Length > 0 ? words : Words(data, names));
                    if (closeUp.variationButtons.Any(v => v.buttonGameObject.activeInHierarchy)) Add(parts, "Has variations");
                }
                else
                {
                    Add(parts, Words(data, names));
                }
            }

            if (parts.Count == 0)
            {
                parts.Add("Picture");
            }

            bool isNew = image.newTagSprite != null && image.newTagSprite.enabled;
            return (isNew ? "New. " : string.Empty) + Joined(parts);
        }

        // The game's own title for a picture, for the few that have one.
        private static string GameTitle(GalleryImageData data)
        {
            Traverse t = Traverse.Create(data);
            Traverse texts = Traverse.Create(GeneralManager.Instance).Field("textManager");
            string id = t.Method("GetId").GetValue<string>();
            string title = t.Method("GetGalleryImageType").GetValue<GalleryImageType>() == GalleryImageType.Character
                ? texts.Method("GetGalleryCharacterImageText", t.Method("GetCharacterName").GetValue<string>()).GetValue<string>()
                : string.IsNullOrEmpty(id) ? null : texts.Method("GetGalleryImageText", id).GetValue<string>();
            return UiTextUtility.NormalizeForSpeech(title);
        }

        // What a picture shows: by its sprites, or for sketches, items and fan art by its number
        // in the gallery.
        private static string Words(GalleryImageData data, List<string> names)
        {
            string words = Pictures.Describe(names);
            if (data == null || names.Count > 0 && Pictures.Describe(names[0]).Length > 0)
            {
                return words;
            }

            // The other layers may have words of their own, but the picture itself doesn't.
            string whole = UiTextUtility.ManualGalleryDescription(Traverse.Create(data).Method("GetId").GetValue<string>(), names.Count > 0 ? names[0] : string.Empty);
            return ((whole ?? string.Empty) + " " + words).Trim();
        }

        private static string Joined(List<string> parts)
        {
            return string.Join(" ", parts.Select(t => t.EndsWith(".") || t.EndsWith("!") || t.EndsWith("?") ? t : t + ".").ToArray());
        }

        private static void Add(List<string> parts, string text)
        {
            if (!string.IsNullOrWhiteSpace(text) && !parts.Contains(text))
            {
                parts.Add(text.Trim());
            }
        }

        private static string ItemStat(List<string> names)
        {
            if (names.Count == 0 || CurrentTab().tabType != GalleryTabType.Items)
            {
                return string.Empty;
            }

            object database = Traverse.Create(_manager).Field("mDatabase").GetValue();
            object items = Traverse.Create(database).Method("GetItems").GetValue();
            var item = Traverse.Create(items).Method("GetItemFromSpriteName", names[0]).GetValue<ItemProfile>();
            if (item == null || item.statValues == null || item.statValues.Count == 0)
            {
                return string.Empty;
            }

            object stat = Traverse.Create(item.statValues[0]).Field("statChange").Field("statToModify").GetValue();
            return stat == null ? string.Empty : "Stat: " + stat;
        }

        private static string Checklist(GalleryImage_EventChecklist item)
        {
            var outcomes = new List<string>();
            Traverse t = Traverse.Create(item);
            foreach (string n in new[] { "1", "2", "3", "4", "1b", "2b", "3b", "4b", "5b", "6b" })
            {
                var box = t.Field("outcome" + n + "Container").GetValue<GameObject>();
                var mark = t.Field("checkOutcome" + n).GetValue<UI2DSprite>();
                if (box != null && box.activeSelf && mark != null)
                {
                    outcomes.Add(Text(t.Field("uiLabelOutcome" + n).GetValue<UILabel>()) + (mark.enabled ? " seen" : " not seen"));
                }
            }

            string name = Text(item.itemNameLabel);
            return (name.Length > 0 ? name : "Unknown event")
                + (outcomes.Count > 0 ? ": " + string.Join(", ", outcomes.ToArray()) : string.Empty) + ".";
        }

        // "Page 2 of 5. 7 of 12 unlocked." A tab whose entries can't be moved to is read whole.
        private static string PageText()
        {
            GalleryTab tab = CurrentTab();
            if (tab == null)
            {
                return string.Empty;
            }

            if (tab.tabType == GalleryTabType.Stats)
            {
                return AccessibilityPatcher.BuildGalleryStatsSpeech(_manager.galleryStats);
            }

            if (tab.tabType == GalleryTabType.Credits)
            {
                return string.Empty;
            }

            GalleryImagesLayout layout = Layout();
            var images = layout == null ? null : Traverse.Create(layout).Method("GetImagesList").GetValue<List<GalleryImage>>();
            var data = Traverse.Create(tab).Method("GetImagesData").GetValue<List<GalleryImageData>>();
            if (images == null || images.Count == 0 || data == null || data.Count == 0)
            {
                return "Nothing here yet.";
            }

            Traverse pages = Traverse.Create(_manager.pageNavigation);
            int page = pages.Method("GetCurrentPage").GetValue<int>();
            int max = Mathf.Max(1, pages.Method("GetNumOfPages").GetValue<int>());
            string text = max > 1 ? "Page " + (page + 1) + " of " + max + "." : string.Empty;
            List<GalleryImageData> here = data.Skip(page * images.Count).Take(images.Count).ToList();
            int open = here.Count(d => Traverse.Create(d).Method("IsAvailable").GetValue<bool>());
            if (tab.tabType == GalleryTabType.SpecialStuff) text += " " + open + " of " + here.Count + " done.";
            else if (tab.tabType != GalleryTabType.EventChecklist && tab.tabType != GalleryTabType.Achievements) text += " " + open + " of " + here.Count + " unlocked.";

            bool words = images[0] is GalleryImage_EventChecklist || images[0] is GalleryImage_SpecialStuff || images[0] is GalleryImage_Achievement;
            if (words && !images.Any(i => i.gameObject.activeInHierarchy && i.button != null && i.button.isEnabled))
            {
                foreach (GalleryImage image in images.Where(i => i.gameObject.activeSelf && Data(i) != null))
                {
                    text += " " + Thumbnail(image);
                }
            }

            return text.Trim();
        }

        private static List<string> Names(IEnumerable<UI2DSprite> layers)
        {
            return layers.Where(l => l != null && l.sprite2D != null).Select(l => l.sprite2D.name).ToList();
        }

        private static List<string> ThumbnailNames(GalleryImage i)
        {
            return Names(new[] { i.thumbnailSprite, i.thumbnailSprite2, i.thumbnailSprite3, i.thumbnailSprite4, i.thumbnailSprite5, i.thumbnailSprite6 });
        }

        // The picture open in the gallery; its layers from the back to the front.
        private static List<string> OpenNames()
        {
            FocusPanel p = _manager.focusPanel;
            return Names(new[] { p.sprite1, p.sprite2, p.sprite3, p.sprite4, p.sprite5, p.sprite6 }.Concat(p.spriteVariations));
        }

        private static List<string> CloseUpNames(GalleryImagesLayout_CustomFocus c)
        {
            return Names(new[] { c.closeUpSprite, c.closeUpSprite2, c.closeUpSprite3 }.Concat(c.spriteVariations));
        }

        private static bool PictureOpen()
        {
            return _manager.focusPanel.container.activeInHierarchy
                || _manager.fullscreenPanel != null && _manager.fullscreenPanel.container.activeInHierarchy;
        }

        private static string OpenWords(bool newPicture)
        {
            List<string> names = OpenNames();
            if (newPicture)
            {
                Reader.All(names);
            }

            var image = Traverse.Create(_manager).Method("GetCurrentFocusGalleryImage").GetValue<GalleryImage>();
            return Words(image == null ? null : Data(image), names);
        }

        private static void Speak(string text, bool interrupt)
        {
            Plugin.Speech.Speak(text, interrupt, "gallery:read");
        }

        [HarmonyPatch(typeof(GalleryUIManager), "ShowTab")]
        private static class TabPatch
        {
            private static void Prefix(GalleryUIManager __instance, out GalleryTab __state)
            {
                _manager = __instance;
                __state = CurrentTab();
            }

            private static void Postfix(GalleryTab __state)
            {
                Patching.Guard("Gallery tab", () =>
                {
                    GalleryTab tab = CurrentTab();
                    if (tab != null && tab != __state)
                    {
                        _lastThumbnail = null;
                        _closeUpOf = null;
                        Speak(Describe(tab.gameObject), true);
                    }
                });
            }
        }

        [HarmonyPatch(typeof(GalleryUIManager), "CoChangePageTransition")]
        private static class PagePatch
        {
            private static void Postfix(ref IEnumerator __result)
            {
                __result = ReadAfter(__result);
            }

            private static IEnumerator ReadAfter(IEnumerator slide)
            {
                while (slide.MoveNext())
                {
                    yield return slide.Current;
                }

                if (_manager != null && !PictureOpen())
                {
                    Patching.Guard("Gallery page", () => Speak(PageText(), false));
                }
            }
        }

        [HarmonyPatch(typeof(GalleryImage), "PlayHoverOver")]
        private static class ThumbnailPatch
        {
            private static void Postfix(GalleryImage __instance)
            {
                if (_manager != null && __instance.hoverSetsFocusImage)
                {
                    _closeUpOf = __instance;
                    Patching.Guard("Gallery thumbnail", () => Speak(Describe(__instance.gameObject), true));
                }
            }
        }

        // A picture opens, or the next one: the game's own text for it, then what it shows.
        [HarmonyPatch(typeof(GalleryUIManager), "SetFocusImage")]
        private static class OpenPatch
        {
            private static void Postfix(GalleryUIManager __instance)
            {
                _manager = __instance;
                Patching.Guard("Gallery picture", () =>
                {
                    FocusPanel panel = _manager.focusPanel;
                    if (!panel.container.activeInHierarchy)
                    {
                        return;
                    }

                    var parts = new List<string>();
                    if (panel.textBox.activeSelf) Add(parts, Text(panel.textLabel));
                    Add(parts, OpenWords(true));
                    if (parts.Count == 0) parts.Add("Picture without a description");

                    int variations = panel.variationButtons.Count(b => b.buttonGameObject.activeInHierarchy);
                    if (variations > 0) parts.Add(variations == 1 ? "Has variations" : "Has variations of " + variations + " things");
                    Speak(Joined(parts), true);
                });
            }
        }

        [HarmonyPatch(typeof(FocusPanel), "AdvanceFocusVariation")]
        private static class NextVariationPatch
        {
            private static void Postfix() { SpeakVariation(false); }
        }

        [HarmonyPatch(typeof(FocusPanel), "GoBackFocusVariation")]
        private static class PreviousVariationPatch
        {
            private static void Postfix() { SpeakVariation(false); }
        }

        [HarmonyPatch(typeof(GalleryUIManager), "AdvanceBenchPcFocusVariation")]
        private static class NextPlayerPatch
        {
            private static void Postfix() { SpeakVariation(false); }
        }

        [HarmonyPatch(typeof(GalleryUIManager), "GoBackBenchPcFocusVariation")]
        private static class PreviousPlayerPatch
        {
            private static void Postfix() { SpeakVariation(false); }
        }

        [HarmonyPatch(typeof(GalleryImagesLayout_CustomFocus), "AdvanceFocusVariation")]
        private static class NextCloseUpPatch
        {
            private static void Postfix() { SpeakVariation(true); }
        }

        [HarmonyPatch(typeof(GalleryImagesLayout_CustomFocus), "GoBackFocusVariation")]
        private static class PreviousCloseUpPatch
        {
            private static void Postfix() { SpeakVariation(true); }
        }

        private static void SpeakVariation(bool closeUp)
        {
            if (_manager != null)
            {
                Patching.Guard("Gallery variation", () => Speak(Reader.Changed(closeUp ? CloseUpNames(CloseUp()) : OpenNames()), true));
            }
        }
    }
}
