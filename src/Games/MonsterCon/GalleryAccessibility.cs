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

namespace MonsterConAccessibilityMod
{
    // The gallery: tabs, pages, each picture with its description and variations, items,
    // achievements, special goals, the event checklist and the statistics page. The game has no
    // words for its pictures; the descriptions are in Pictures.txt.
    internal static class GalleryAccessibility
    {
        private static readonly PictureReader Reader = new PictureReader();
        private static GalleryUiManager _manager;
        private static GalleryImage _lastThumbnail;
        private static GalleryImage _closeUpOf;

        internal static void Initialize()
        {
            Pictures.ScreenSource = DescribeOpenPicture;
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
                return TabName(tab) + (CurrentTab() == tab ? " tab, selected. " + PageText() : " tab" + NewNote(tab.newSprite));
            }

            FakeGalleryTab group = go.GetComponent<FakeGalleryTab>();
            if (group != null)
            {
                var children = Traverse.Create(group).Field("mChildTabs").GetValue<List<GalleryTab>>();
                return (children != null && children.Count > 0 ? Title(children[0]) + " tabs" : "Tabs") + NewNote(group.newSprite);
            }

            if (_manager.galleryCreditsWidget != null && go == _manager.galleryCreditsWidget.gameObject)
            {
                return "Play the credits";
            }

            if (Is(_manager.pageNavigation.pageDownButton, go)) return "Next page";
            if (Is(_manager.pageNavigation.pageUpButton, go)) return "Previous page";

            FocusPanel panel = _manager.focusPanel;
            if (Is(panel.rightButton, go)) return "Next picture";
            if (Is(panel.leftButton, go)) return "Previous picture";
            if (Is(panel.fullscreenButton, go)) return "Full screen";
            if (Is(panel.closeButton, go)) return "Close picture";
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

        private static bool Is(ButtonHandler button, GameObject go)
        {
            return button != null && button.gameObject == go;
        }

        private static string NewNote(UI2DSprite sprite)
        {
            return sprite != null && sprite.gameObject.activeSelf ? ", has new pictures" : string.Empty;
        }

        private static string VariationName(UILabel label)
        {
            string name = Text(label);
            return name.Length > 0 ? name : "Variation";
        }

        private static string Text(UILabel label)
        {
            return label == null ? string.Empty : UiTextReader.Clean(label.text) ?? string.Empty;
        }

        private static GalleryTab CurrentTab()
        {
            return Traverse.Create(_manager).Field("mCurrentTab").GetValue<GalleryTab>();
        }

        private static GalleryImagesLayout Layout()
        {
            return Traverse.Create(_manager).Field("mCurrentLayout").GetValue<GalleryImagesLayout>();
        }

        // Items, character icons and the like show a close-up beside the thumbnails.
        private static GalleryImagesLayout_CustomFocus CloseUp()
        {
            return Layout() as GalleryImagesLayout_CustomFocus;
        }

        private static string Title(GalleryTab tab)
        {
            string title = UiTextReader.Clean(Traverse.Create(tab).Method("GetTitle").GetValue<string>());
            return string.IsNullOrEmpty(title) ? tab.tabType.ToString() : title;
        }

        // The game gives the tabs of one group the same title and different icons.
        private static string TabName(GalleryTab tab)
        {
            string kind;
            switch (tab.tabType)
            {
                case GalleryTabType.EndingFailure: kind = "failure"; break;
                case GalleryTabType.EndingSuccess: kind = "success"; break;
                case GalleryTabType.EndingSecret: kind = "secret"; break;
                case GalleryTabType.BackgroundsWide: kind = "wide"; break;
                case GalleryTabType.BackgroundsNoFrame: kind = "without a frame"; break;
                case GalleryTabType.BackgroundsEventLocation: kind = "event places"; break;
                case GalleryTabType.BackgroundsStandard: kind = "places"; break;
                case GalleryTabType.BackgroundsDates: kind = "dates"; break;
                case GalleryTabType.BackgroundsFull: kind = "full scenes"; break;
                default: return Title(tab);
            }

            return Title(tab) + ", " + kind;
        }

        private static GalleryImageData Data(GalleryImage image)
        {
            return Traverse.Create(image).Field("mCurrentGalleryImageData").GetValue<GalleryImageData>();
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
            var special = image as GalleryImage_SpecialStuff;
            var achievement = image as GalleryImage_Achievement;
            if (achievement != null)
            {
                bool done = achievement.thumbnailSprites.Count > 0 && achievement.thumbnailSprites[0].sprite2D != null;
                Add(parts, Text(achievement.itemNameLabel) + (done ? ", unlocked" : ", locked"));
                Add(parts, Text(achievement.itemDescriptionLabel));
                return string.Join(" ", parts.Select(Ended).ToArray());
            }

            if (special != null)
            {
                Add(parts, Text(special.itemNameLabel) + (special.lockedSprite.enabled ? ", done" : ", not done yet"));
            }
            else if (image.lockedSprite != null && image.lockedSprite.enabled)
            {
                return "Locked picture";
            }

            GalleryImagesLayout_CustomFocus closeUp = CloseUp();
            if (closeUp != null && _closeUpOf == image)
            {
                if (special == null) Add(parts, Text(closeUp.nameLabel));
                Add(parts, Text(closeUp.descriptionLabel));
            }

            if (special == null)
            {
                List<string> names = Traverse.Create(data).Method("GetPaths").GetValue<List<string>>() ?? new List<string>();
                if (closeUp != null && _closeUpOf == image)
                {
                    Add(parts, ItemStats(names));
                    names = CloseUpNames(closeUp);
                    Add(parts, Reader.All(names));
                    if (closeUp.variationButtons.Any(v => v.buttonGameObject.activeInHierarchy)) Add(parts, "Has variations");
                }
                else
                {
                    Add(parts, Pictures.Describe(names));
                }
            }

            if (parts.Count == 0)
            {
                parts.Add("Picture");
            }

            bool isNew = image.newTagSprite != null && image.newTagSprite.enabled;
            return (isNew ? "New. " : string.Empty) + string.Join(" ", parts.Select(Ended).ToArray());
        }

        private static string Ended(string text)
        {
            return text.EndsWith(".") || text.EndsWith("!") || text.EndsWith("?") ? text : text + ".";
        }

        private static void Add(List<string> parts, string text)
        {
            if (!string.IsNullOrEmpty(text) && text.Trim().Length > 0 && !parts.Contains(text))
            {
                parts.Add(text.Trim());
            }
        }

        private static string ItemStats(List<string> names)
        {
            if (names.Count == 0 || CurrentTab().tabType != GalleryTabType.Items)
            {
                return string.Empty;
            }

            object database = Traverse.Create(_manager).Field("mDatabase").GetValue();
            var item = Traverse.Create(database).Field("items").Method("GetItemFromSpriteName", names[0]).GetValue<ItemProfile>();
            if (item == null || item.statValues == null || item.statValues.Count == 0)
            {
                return string.Empty;
            }

            var stats = new List<string>();
            foreach (StatChangeWithFeedback change in item.statValues)
            {
                object stat = Traverse.Create(change.statChange).Field("statToModify").GetValue();
                if (stat != null && !stats.Contains(stat.ToString())) stats.Add(stat.ToString());
            }

            return stats.Count == 0 ? string.Empty : "Stats: " + string.Join(", ", stats.ToArray());
        }

        private static string Checklist(GalleryImage_EventChecklist item)
        {
            var outcomes = new List<string>();
            AddOutcomes(outcomes, item.outcomeContainers, item.outcomeLabels, item.outcomeChecks);
            AddOutcomes(outcomes, item.outcomeBContainers, item.outcomeBLabels, item.outcomeBChecks);
            string name = Text(item.itemNameLabel);
            return (name.Length > 0 ? name : "Unknown event")
                + (outcomes.Count > 0 ? ": " + string.Join(", ", outcomes.ToArray()) : string.Empty) + ".";
        }

        private static void AddOutcomes(List<string> outcomes, List<GameObject> boxes, List<UILabel> labels, List<UI2DSprite> checks)
        {
            for (int i = 0; i < boxes.Count && i < labels.Count && i < checks.Count; i++)
            {
                if (boxes[i] != null && boxes[i].activeSelf)
                {
                    outcomes.Add(Text(labels[i]) + (checks[i].enabled ? " seen" : " not seen"));
                }
            }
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
                return Statistics();
            }

            GalleryImagesLayout layout = Layout();
            var images = layout == null ? null : Traverse.Create(layout).Field("mImagesList").GetValue<List<GalleryImage>>();
            var data = Traverse.Create(tab).Field("mImageDatas").GetValue<List<GalleryImageData>>();
            if (images == null || images.Count == 0 || data == null || data.Count == 0)
            {
                return "Nothing here yet.";
            }

            Traverse pages = Traverse.Create(_manager.pageNavigation);
            int page = pages.Field("mCurrentPage").GetValue<int>();
            int max = Mathf.Max(1, pages.Field("mNumOfPages").GetValue<int>());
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

        private static string Statistics()
        {
            GalleryStats s = _manager.galleryStats;
            if (s == null)
            {
                return string.Empty;
            }

            var lines = new[]
            {
                Stat("Runs completed", s.runsCompletedLabel), Stat("Success endings", s.successEndingsLabel),
                Stat("Secret endings", s.secretEndingsLabel), Stat("Events", s.eventsLabel), Stat("Outcomes", s.outcomesLabel),
                Stat("Special stuff", s.specialStuffLabel), Stat("Items", s.itemsLabel),
                Stat("Favourite character", s.favouritePcLabel), Stat("Dates", s.chibiDatesLabel),
                Stat("Comics", s.galleryComicImagesLabel), Stat("Ending pictures", s.galleryEndingImagesLabel),
                Stat("Ending variations", s.galleryEndingVariationsLabel), Stat("Backgrounds", s.galleryBackgroundImagesLabel),
                Stat("Background variations", s.galleryBackgroundVariationsLabel), Stat("Character pictures", s.galleryCharacterImagesLabel),
                Stat("Character variations", s.galleryCharacterVariationsLabel), Stat("Sketches", s.gallerySketchImagesLabel),
                Stat("Fan art", s.galleryFanartImagesLabel), Stat("Bench pictures", s.galleryBenchesImagesLabel),
                Stat("Stickers", s.galleryStickersLabel),
            };
            return string.Join(" ", lines.Where(l => l.Length > 0).ToArray());
        }

        private static string Stat(string name, UILabel value)
        {
            string text = value != null && value.gameObject.activeInHierarchy ? Text(value) : string.Empty;
            return text.Length > 0 ? name + ": " + text + "." : string.Empty;
        }

        private static List<string> Names(IEnumerable<UI2DSprite> layers)
        {
            return layers.Where(l => l != null && l.sprite2D != null).Select(l => l.sprite2D.name).ToList();
        }

        // The picture open in the gallery; its layers from the back to the front.
        private static List<string> OpenNames()
        {
            return Names(_manager.focusPanel.sprites.Concat(_manager.focusPanel.spriteVariations));
        }

        private static List<string> CloseUpNames(GalleryImagesLayout_CustomFocus closeUp)
        {
            return Names(closeUp.closeUpSprites.Concat(closeUp.spriteVariations));
        }

        private static bool PictureOpen()
        {
            return _manager.focusPanel.container.activeInHierarchy
                || _manager.fullscreenPanel != null && _manager.fullscreenPanel.container.activeInHierarchy;
        }

        private static string DescribeOpenPicture()
        {
            if (_manager == null)
            {
                return string.Empty;
            }

            if (PictureOpen())
            {
                return Pictures.Describe(OpenNames());
            }

            return _lastThumbnail != null && _lastThumbnail.gameObject.activeInHierarchy ? Thumbnail(_lastThumbnail) : PageText();
        }

        private static void Guard(string where, Action action)
        {
            try
            {
                action();
            }
            catch (Exception e)
            {
                Plugin.Log.LogWarning("Gallery, " + where + ": " + e);
            }
        }

        [HarmonyPatch(typeof(GalleryUiManager), "ShowTab")]
        private static class TabPatch
        {
            private static void Prefix(GalleryUiManager __instance, out GalleryTab __state)
            {
                _manager = __instance;
                __state = CurrentTab();
            }

            private static void Postfix(GalleryTab __state)
            {
                Guard("tab", () =>
                {
                    GalleryTab tab = CurrentTab();
                    if (tab != null && tab != __state)
                    {
                        _lastThumbnail = null;
                        _closeUpOf = null;
                        Plugin.Speak(Describe(tab.gameObject), true);
                    }
                });
            }
        }

        [HarmonyPatch(typeof(GalleryUiManager), "CoChangePageTransition")]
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
                    Guard("page", () => Plugin.Speak(PageText(), false));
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
                    Guard("thumbnail", () => Plugin.SpeakFocus(__instance.gameObject));
                }
            }
        }

        // A picture opens, or the next one: the game's own text for it, then what it shows.
        [HarmonyPatch(typeof(GalleryUiManager), "SetFocusImage")]
        private static class OpenPatch
        {
            private static void Postfix(GalleryUiManager __instance)
            {
                _manager = __instance;
                Guard("picture", () =>
                {
                    FocusPanel panel = _manager.focusPanel;
                    if (!panel.container.activeInHierarchy)
                    {
                        return;
                    }

                    var parts = new List<string>();
                    if (panel.textBox.activeSelf) Add(parts, Text(panel.textLabel));
                    Add(parts, Reader.All(OpenNames()));
                    if (parts.Count == 0) parts.Add("Picture without a description");

                    string[] variations = panel.variationButtons.Where(b => b.buttonGameObject.activeInHierarchy)
                        .Select(b => VariationName(b.variationNameLabel)).ToArray();
                    if (variations.Length > 0) parts.Add("Variations: " + string.Join(", ", variations));
                    Plugin.Speak(string.Join(" ", parts.Select(Ended).ToArray()), true);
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

        [HarmonyPatch(typeof(GalleryUiManager), "AdvanceBenchPcFocusVariation")]
        private static class NextPlayerPatch
        {
            private static void Postfix() { SpeakVariation(false); }
        }

        [HarmonyPatch(typeof(GalleryUiManager), "GoBackBenchPcFocusVariation")]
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
                Guard("variation", () =>
                {
                    string text = Reader.Changed(closeUp ? CloseUpNames(CloseUp()) : OpenNames());
                    if (text.Length > 0) Plugin.Speak(text, true);
                });
            }
        }

        [HarmonyPatch(typeof(GalleryUiManager), "ShowFullscreenImageOnFocus")]
        private static class FullscreenPatch
        {
            private static void Postfix()
            {
                // Moving to the next picture in full screen comes through here too and has just spoken.
                if (_manager != null && _manager.fullscreenPanel != null && _manager.fullscreenPanel.container.activeInHierarchy
                    && Time.realtimeSinceStartup - Hub.LastSpeakTime > 0.5f)
                {
                    Plugin.Speak("Full screen", true);
                }
            }
        }
    }
}
