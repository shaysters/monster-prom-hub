using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using MonsterCamp;
using MonsterPromHub;
using UnityEngine;

namespace GameMod.Toolkit.Hooks
{
    // The gallery: tabs, pages, each picture with its description and variations, items,
    // special goals, the event checklist and the statistics page. The game has no words for its
    // pictures; the descriptions are in Pictures.txt.
    internal static class GalleryHooks
    {
        private static readonly PictureReader Reader = new PictureReader();
        private static GalleryUIManager _manager;
        private static GalleryImage _lastThumbnail;

        internal static void Initialize()
        {
            Pictures.ScreenSource = DescribeOpenPicture;
        }

        private static GalleryUIManager Manager
        {
            get
            {
                if (_manager == null)
                {
                    _manager = UnityEngine.Object.FindObjectOfType<GalleryUIManager>();
                }

                return _manager;
            }
        }

        // What a button or picture of the gallery says when it gets focus; empty for the rest.
        internal static string Describe(GameObject go)
        {
            if (_manager == null)
            {
                return string.Empty; // Set when the gallery opens.
            }

            var item = go.GetComponent<GalleryItemButton>();
            var image = item != null ? item.galleryImage : go.GetComponent<GalleryImage>();
            if (image != null)
            {
                _lastThumbnail = image;
                return Thumbnail(image);
            }

            var tab = go.GetComponent<GalleryTab>();
            if (tab != null)
            {
                var name = SpeechText.Normalize(tab.TabLabel.text);
                return CurrentTab() == tab
                    ? name + " tab, selected. " + PageText()
                    : name + " tab" + (tab.TabNewSprite != null && tab.TabNewSprite.enabled ? ", has new pictures" : string.Empty);
            }

            if (go.GetComponent<Gallery_CreditsVideoHelper>() != null)
            {
                return "Play the credits";
            }

            var panel = _manager.focusPanel;
            if (panel == null || !go.transform.IsChildOf(panel.transform) && !go.transform.IsChildOf(panel.container.transform))
            {
                return string.Empty;
            }

            if (Is(panel.rightButton, go)) return "Next picture";
            if (Is(panel.leftButton, go)) return "Previous picture";
            if (Is(panel.fullscreenButton, go)) return "Full screen";
            if (Is(panel.closeButton, go)) return "Close picture";
            foreach (var variation in panel.variationButtons)
            {
                if (Is(variation.variationAdvanceButton, go)) return VariationName(variation) + ": next";
                if (Is(variation.variationGoBackButton, go)) return VariationName(variation) + ": previous";
            }

            return string.Empty;
        }

        private static bool Is(BeautifulGlitch.ButtonHandler button, GameObject go)
        {
            return button != null && button.gameObject == go;
        }

        private static string VariationName(GalleryVariationButton button)
        {
            var name = SpeechText.Normalize(button.variationNameLabel.text);
            return name.Length > 0 ? name : "Variation";
        }

        private static GalleryTab CurrentTab()
        {
            return Traverse.Create(_manager).Field("mCurrentTab").GetValue<GalleryTab>();
        }

        private static List<string> Names(params UI2DSprite[] layers)
        {
            return layers.Where(l => l != null && l.sprite2D != null).Select(l => l.sprite2D.name).ToList();
        }

        private static string Thumbnail(GalleryImage image)
        {
            var data = Traverse.Create(image).Field("mCurrentGalleryImageData").GetValue<GalleryImageData>();
            if (data == null)
            {
                return "Empty";
            }

            if (image is GalleryImage_EventChecklist check)
            {
                return Checklist(check);
            }

            var parts = new List<string>();
            var isNew = image.NewTagSprite != null && image.NewTagSprite.enabled;
            var special = image as GalleryImage_SpecialStuff;
            if (special != null)
            {
                Add(parts, SpeechText.Normalize(special.ItemNameLabel.text) + (special.LockedSprite.enabled ? ", done" : ", not done yet"));
            }
            else if (image.LockedSprite != null && image.LockedSprite.enabled)
            {
                return "Locked picture";
            }

            // Tabs with their own close-up beside the thumbnails show a name and a description.
            var closeUp = Traverse.Create(_manager).Field("mCurrentLayout").GetValue() as GalleryImagesLayout_CustomFocus;
            if (closeUp != null && image.HoverSetsFocusImage)
            {
                if (special == null) Add(parts, LabelText(closeUp.customFocusLayout_nameLabel));
                Add(parts, LabelText(closeUp.customFocusLayout_descriptionLabel));
            }

            var backpackItem = image as GalleryImage_Item;
            if (backpackItem != null)
            {
                Add(parts, SpeechText.Normalize(backpackItem.ItemNameLabel.text));
                Add(parts, ItemStats(Traverse.Create(data).Field("mId").GetValue<string>()));
            }

            if (special == null)
            {
                Add(parts, Pictures.Describe(LayersOf(image)));
            }

            if (parts.Count == 0)
            {
                parts.Add("Picture " + (image.transform.GetSiblingIndex() + 1));
            }

            return (isNew ? "New. " : string.Empty) + string.Join(" ", parts.Select(Ended));
        }

        private static List<string> LayersOf(GalleryImage image)
        {
            var t = Traverse.Create(image);
            return new[] { "sprite1", "sprite2", "sprite3" }
                .Select(f => t.Field(f).GetValue<Sprite>())
                .Where(s => s != null).Select(s => s.name).ToList();
        }

        private static string Ended(string text)
        {
            return text.EndsWith(".") || text.EndsWith("!") || text.EndsWith("?") ? text : text + ".";
        }

        private static void Add(List<string> parts, string text)
        {
            if (!string.IsNullOrWhiteSpace(text) && !parts.Contains(text))
            {
                parts.Add(text.Trim());
            }
        }

        private static string LabelText(UILabel label)
        {
            return label == null ? string.Empty : SpeechText.Normalize(label.text);
        }

        private static string ItemStats(string id)
        {
            var item = Traverse.Create(_manager).Field("backpackItems").Method("GetBackpackItem", id).GetValue<BackpackItemProfile>();
            if (item == null || item.statValues == null || item.statValues.Count == 0)
            {
                return string.Empty;
            }

            return "Raises " + string.Join(" and ", item.statValues.Select(s => s.statToModify.ToString()));
        }

        private static string Checklist(GalleryImage_EventChecklist item)
        {
            var name = SpeechText.Normalize(item.ItemNameLabel.text);
            var outcomes = new List<string>();
            AddOutcome(outcomes, item.success1Container, item.uiLabelSuccess1, item.checkSuccess1);
            AddOutcome(outcomes, item.failure1Container, item.uiLabelFailure1, item.checkFailure1);
            AddOutcome(outcomes, item.success2Container, item.uiLabelSuccess2, item.checkSuccess2);
            AddOutcome(outcomes, item.failure2Container, item.uiLabelFailure2, item.checkFailure2);
            return name + (outcomes.Count > 0 ? ": " + string.Join(", ", outcomes) : string.Empty) + ".";
        }

        private static void AddOutcome(List<string> outcomes, GameObject box, UILabel label, UI2DSprite check)
        {
            if (box != null && box.activeSelf)
            {
                outcomes.Add(LabelText(label) + (check.enabled ? " seen" : " not seen"));
            }
        }

        // "Page 2 of 5. 7 of 12 unlocked." A tab whose entries can't be moved to is read whole.
        private static string PageText()
        {
            var tab = CurrentTab();
            if (tab == null)
            {
                return string.Empty;
            }

            if (tab.tabType == EGalleryTab.Stats)
            {
                return Statistics();
            }

            var t = Traverse.Create(_manager);
            var pages = Traverse.Create(_manager.pageNavigation);
            var images = t.Field("mGalleryImages").GetValue<List<GalleryImage>>();
            var buttons = t.Field("mGalleryImagesButtons").GetValue<List<UIButton>>();
            var data = Traverse.Create(tab).Field("mImagesData").GetValue<List<GalleryImageData>>();
            if (images == null || data == null || data.Count == 0)
            {
                return "Nothing here yet.";
            }

            var page = pages.Field("mCurrentPage").GetValue<int>();
            var max = Mathf.Max(1, pages.Field("mMaxPages").GetValue<int>());
            var text = max > 1 ? "Page " + (page + 1) + " of " + max + "." : string.Empty;
            var here = data.Skip(page * images.Count).Take(images.Count).ToList();
            var open = here.Count(d => Traverse.Create(d).Field("mIsAvailable").GetValue<bool>());
            if (tab.tabType != EGalleryTab.EventChecklist)
            {
                text += " " + open + " of " + here.Count + (tab.tabType == EGalleryTab.SpecialStuff ? " done." : " unlocked.");
            }

            if (images.Count > 0 && (images[0] is GalleryImage_EventChecklist || images[0] is GalleryImage_SpecialStuff)
                && (buttons == null || !buttons.Any(b => b != null && b.isEnabled && b.gameObject.activeInHierarchy)))
            {
                foreach (var image in images.Where(i => i.gameObject.activeSelf))
                {
                    text += " " + Thumbnail(image);
                }
            }

            return text.Trim();
        }

        private static string Statistics()
        {
            var s = _manager.galleryStats;
            if (s == null)
            {
                return string.Empty;
            }

            var lines = new[]
            {
                Stat("Runs", s.Total_RunsLabel), Stat("Events", s.Total_EventsLabel), Stat("Outcomes", s.Total_OutcomesLabel),
                Stat("Secret endings", s.Total_SecretEndingsLabel), Stat("Special stuff", s.Total_SpecialStuffLabel),
                Stat("Success endings", s.Total_SuccessEndingsLabel), Stat("Drinks", s.Total_DrinksLabel),
                Stat("Backpack items", s.Total_BackpackItemsLabel), Stat("Ending pictures", s.Total_GalleryEndingImagesLabel),
                Stat("Ending variations", s.Total_GalleryEndingVariationsLabel), Stat("Backgrounds", s.Total_GalleryBackgroundImagesLabel),
                Stat("Background variations", s.Total_GalleryBackgroundVariationsLabel), Stat("Character pictures", s.Total_GalleryCharacterImagesLabel),
                Stat("Character variations", s.Total_GalleryCharacterVariationsLabel),
            };
            return string.Join(" ", lines.Where(l => l.Length > 0));
        }

        private static string Stat(string name, UILabel value)
        {
            var text = LabelText(value);
            return text.Length > 0 ? name + ": " + text + "." : string.Empty;
        }

        // The picture open in the gallery; its layers from the back to the front.
        private static List<string> OpenNames()
        {
            var panel = _manager.focusPanel;
            return Names(new[] { panel.sprite1, panel.sprite2, panel.sprite3 }.Concat(panel.spriteVariations).ToArray());
        }

        private static bool PictureOpen()
        {
            return _manager.focusPanel.container.activeInHierarchy || _manager.fullscreenPanel.container.activeInHierarchy;
        }

        private static string DescribeOpenPicture()
        {
            if (Manager == null)
            {
                return string.Empty;
            }

            if (PictureOpen())
            {
                return Pictures.Describe(OpenNames());
            }

            return _lastThumbnail != null && _lastThumbnail.gameObject.activeInHierarchy ? Thumbnail(_lastThumbnail) : PageText();
        }

        private static void Speak(string text, string source, bool interrupt)
        {
            HookContext.Speech?.Speak(text, SpeechCategory.Focus, source, interrupt);
        }

        private static void Guard(string where, Action action)
        {
            try
            {
                action();
            }
            catch (Exception e)
            {
                Hub.Log.LogWarning("Gallery, " + where + ": " + e);
            }
        }

        [HarmonyPatch(typeof(GalleryUIManager), "SetTab")]
        private static class TabPatch
        {
            private static void Prefix(GalleryUIManager __instance, out GalleryTab __state)
            {
                _manager = __instance;
                __state = CurrentTab();
            }

            private static void Postfix(GalleryTab __state)
            {
                Guard("tab", () =>
                {
                    var tab = CurrentTab();
                    if (tab != null && tab != __state)
                    {
                        _lastThumbnail = null;
                        FocusAnnouncement.TryAnnounceGameObject(tab.gameObject, "GalleryUIManager.SetTab");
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
                    Guard("page", () => Speak(PageText(), "GalleryUIManager.Page", false));
                }
            }
        }

        // Hovering a thumbnail. Items also go through the button hooks; the same text twice
        // is said once.
        [HarmonyPatch(typeof(GalleryImage), "UiSetImage")]
        private static class ThumbnailPatch
        {
            private static void Postfix(GalleryImage __instance)
            {
                if (Manager != null)
                {
                    Guard("thumbnail", () => FocusAnnouncement.TryAnnounceGameObject(__instance.gameObject, "GalleryImage.UiSetImage"));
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
                Guard("picture", () =>
                {
                    var panel = _manager.focusPanel;
                    if (!panel.container.activeInHierarchy)
                    {
                        return;
                    }

                    var parts = new List<string>();
                    if (panel.textBox.activeSelf)
                    {
                        Add(parts, LabelText(panel.textLabel));
                    }

                    Add(parts, Reader.All(OpenNames()));
                    if (parts.Count == 0)
                    {
                        parts.Add("Picture without a description");
                    }

                    var variations = panel.variationButtons.Where(b => b.buttonGameObject.activeInHierarchy).Select(VariationName).ToArray();
                    if (variations.Length > 0)
                    {
                        parts.Add(variations.Length == 1 && variations[0] == "Variation" ? "Has variations" : "Variations: " + string.Join(", ", variations));
                    }

                    Speak(string.Join(" ", parts.Select(Ended)), "GalleryUIManager.SetFocusImage", true);
                });
            }
        }

        [HarmonyPatch(typeof(FocusPanel), "AdvanceFocusVariation")]
        private static class NextVariationPatch
        {
            private static void Postfix() { SpeakVariation(); }
        }

        [HarmonyPatch(typeof(FocusPanel), "GoBackFocusVariation")]
        private static class PreviousVariationPatch
        {
            private static void Postfix() { SpeakVariation(); }
        }

        private static void SpeakVariation()
        {
            if (Manager != null)
            {
                Guard("variation", () =>
                {
                    var text = Reader.Changed(OpenNames());
                    Speak(text.Length > 0 ? text : "Changed, no description", "FocusPanel.Variation", true);
                });
            }
        }

        [HarmonyPatch(typeof(GalleryUIManager), "ShowFullscreenImageOnFocus")]
        private static class FullscreenPatch
        {
            private static void Postfix()
            {
                // Moving to the next picture in full screen comes through here too and has just spoken.
                if (Manager != null && _manager.fullscreenPanel.container.activeInHierarchy
                    && Time.realtimeSinceStartup - Hub.LastSpeakTime > 0.5f)
                {
                    Speak("Full screen", "GalleryUIManager.Fullscreen", true);
                }
            }
        }
    }
}
