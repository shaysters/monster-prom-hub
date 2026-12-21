using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using BeautifulGlitch;
using BeautifulGlitchConfig;
using Game;
using HarmonyLib;
using MonsterPromHub;
using UnityEngine;

namespace RoadtripAccessibilityProbe
{
    // The Sticker Studio: what each background and sticker shows, the editor's tools, where the
    // chosen sticker is, how big and how turned, what it covers, and the saved designs. A saved
    // design gets a text file beside its picture, so it can be described again later.
    // StickerStudioPatches.cs says it at the right moments.
    internal static partial class StickerStudio
    {
        private const string Source = "stickers:read";
        private static StickerSceneController _scene;
        private static float _lastSpoke = -10f;
        private static StickerTab _tabJustRead;
        private static string _lastPlace = string.Empty;
        private static float _placeChanged, _placeSpoken;
        private static bool _placePending;

        // True right after the studio said something, so a button that gets focus because of it
        // waits its turn.
        internal static bool JustSpoke
        {
            get { return _scene != null && Time.unscaledTime - _lastSpoke < 0.6f; }
        }

        private static void Speak(string text, bool interrupt)
        {
            if (string.IsNullOrEmpty(text))
            {
                return;
            }

            Plugin.Speech.Speak(text, interrupt, Source);
            _lastSpoke = Time.unscaledTime;
        }

        // What a tab, picture or tool says when it gets focus: empty for anything else, null
        // when it has just been said.
        internal static string Describe(GameObject go)
        {
            if (_scene == null || go == null)
            {
                return string.Empty;
            }

            StickerImage image = go.GetComponent<StickerImage>();
            if (image != null)
            {
                return Thumbnail(image);
            }

            StickerTab tab = go.GetComponent<StickerTab>();
            if (tab != null)
            {
                if (tab == _tabJustRead && JustSpoke)
                {
                    return null;
                }

                return TabName(tab) + " tab" + (IsCurrent(tab) ? ", selected" : string.Empty);
            }

            StickerToolbarButton tool = go.GetComponent<StickerToolbarButton>();
            if (tool != null)
            {
                return ToolName(tool);
            }

            FocusPanelStickers panel = _scene.stickersUIManager.focusPanelStickers;
            if (Is(panel.fullscreenButton, go)) return Label(panel.fullscreenButton, "Save a copy to a file");
            if (Is(panel.closeButton, go)) return Label(panel.closeButton, "Close picture");
            return string.Empty;
        }

        // For the i key; empty outside the studio.
        internal static string DescribeScreen()
        {
            if (_scene == null)
            {
                return string.Empty;
            }

            StickerUIManager ui = _scene.stickersUIManager;
            if (ui.focusPanelStickers.container.activeInHierarchy)
            {
                return DesignText(Traverse.Create(ui.focusPanelStickers).Field("mCurrentShownImagePath").GetValue<string>());
            }

            if (!ui.stickerSelectView.gameObject.activeInHierarchy && Composition != null && ui.stickerCompositionView.gameObject.activeInHierarchy)
            {
                return DesignSummary();
            }

            GameObject focused = Traverse.Create(GeneralManager.Instance.navigationManager).Method("GetHoveredObject").GetValue<GameObject>();
            StickerImage image = focused == null ? null : focused.GetComponent<StickerImage>();
            return image == null ? string.Empty : Thumbnail(image);
        }

        // Every frame: while a sticker is moved, turned or resized, its new place is said when
        // the arrow keys are let go, and now and then on the way.
        internal static void Tick()
        {
            StickerWidget sticker = _scene == null ? null : Selected;
            if (sticker == null || !IsEditing(Mode))
            {
                _lastPlace = string.Empty;
                _placePending = false;
                return;
            }

            StickerToolbarMode mode = Mode;
            string place = mode == StickerToolbarMode.Move ? Where(sticker)
                : mode == StickerToolbarMode.Rotate ? Turn(sticker, true) : Size(sticker);
            float now = Time.unscaledTime;
            if (place != _lastPlace)
            {
                if (_lastPlace.Length > 0)
                {
                    if (!_placePending)
                    {
                        _placeSpoken = now;
                    }

                    _placePending = true;
                }

                _lastPlace = place;
                _placeChanged = now;
            }

            if (!_placePending)
            {
                return;
            }

            if (now - _placeChanged > 0.25f)
            {
                _placePending = false;
                string around = mode == StickerToolbarMode.Rotate ? string.Empty : Around(sticker);
                Speak(place + "." + (around.Length > 0 ? " " + around : string.Empty), true);
            }
            else if (now - _placeSpoken > 1f)
            {
                _placeSpoken = now;
                Speak(place, true);
            }
        }

        private static CompositionWidget Composition
        {
            get { return Traverse.Create(_scene).Field("mCompositionWidget").GetValue<CompositionWidget>(); }
        }

        private static StickerWidget Selected
        {
            get
            {
                CompositionWidget c = Composition;
                return c == null ? null : Traverse.Create(c).Field("mCurrentSelectedWidget").GetValue<StickerWidget>();
            }
        }

        private static List<StickerWidget> Stickers(CompositionWidget c)
        {
            return Traverse.Create(c).Field("mStickerWidgets").GetValue<List<StickerWidget>>();
        }

        private static StickerToolbarMode Mode
        {
            get { return ModeOf(_scene.stickersUIManager.stickerCompositionView.toolbarWidget); }
        }

        private static StickerToolbarMode ModeOf(StickerToolbarWidget toolbar)
        {
            return Traverse.Create(toolbar).Field("toolbarMode").GetValue<StickerToolbarMode>();
        }

        private static bool IsEditing(StickerToolbarMode mode)
        {
            return mode == StickerToolbarMode.Move || mode == StickerToolbarMode.Rotate || mode == StickerToolbarMode.Scale;
        }

        private static bool Is(ButtonHandler button, GameObject go)
        {
            return button != null && button.gameObject == go;
        }

        private static string Label(ButtonHandler button, string otherwise)
        {
            string text = button.buttonLabel == null ? string.Empty : UiTextUtility.NormalizeForSpeech(button.buttonLabel.text);
            return text.Length > 0 ? text : otherwise;
        }

        private static string TabName(StickerTab tab)
        {
            return Label(tab, Plugin.Localization.Get("MOD_STICKERS_TAB_" + tab.tabType));
        }

        private static string ToolName(StickerToolbarButton tool)
        {
            switch (tool.buttonToolbarMode)
            {
                case StickerToolbarMode.Move: return Label(tool, "Move");
                case StickerToolbarMode.Rotate: return Label(tool, "Rotate");
                case StickerToolbarMode.Scale: return Label(tool, "Resize");
                case StickerToolbarMode.MoveToFront: return Label(tool, "Bring forward");
                case StickerToolbarMode.MoveToBack: return Label(tool, "Send back");
                case StickerToolbarMode.Mirror: return Label(tool, "Mirror");
                case StickerToolbarMode.Delete: return Label(tool, "Delete");
                default: return Label(tool, string.Empty);
            }
        }

        private static StickerTab CurrentTab(StickerTabsWidget widget)
        {
            return Traverse.Create(widget).Method("GetCurrentTab").GetValue<StickerTab>();
        }

        private static bool IsCurrent(StickerTab tab)
        {
            var widget = Traverse.Create(tab).Field("mTabsWidget").GetValue<StickerTabsWidget>();
            return widget != null && CurrentTab(widget) == tab;
        }

        private static string Thumbnail(StickerImage image)
        {
            var data = Traverse.Create(image).Method("GetCurrentImageData").GetValue<StickerImageData>();
            if (data == null)
            {
                return "Empty";
            }

            Traverse t = Traverse.Create(data);
            var paths = t.Method("GetPaths").GetValue<List<string>>();
            if (t.Method("GetStickerImageType").GetValue<StickerImageType>() == StickerImageType.None)
            {
                return DesignText(paths.Count > 0 ? paths[0] : null);
            }

            if (!IsAvailable(data))
            {
                return "Locked";
            }

            string words = Pictures.Describe(paths);
            return words.Length > 0 ? words : "Picture without a description";
        }

        private static bool IsAvailable(StickerImageData data)
        {
            return Traverse.Create(data).Method("IsAvailable").GetValue<bool>();
        }

        // "Page 2 of 5. 7 of 10 unlocked."
        private static string PageText(StickerPageNavigation pages)
        {
            Traverse t = Traverse.Create(pages);
            int page = t.Method("GetCurrentPage").GetValue<int>();
            int count = t.Method("GetNumOfPages").GetValue<int>();
            string text = count > 1 ? "Page " + (page + 1) + " of " + count + "." : string.Empty;
            StickerUIManager ui = _scene.stickersUIManager;
            foreach (StickerTabsWidget widget in new[] { ui.backgroundSelectView.tabsWidget, ui.stickerSelectView.tabsWidget })
            {
                if (widget.pageNavigation != pages)
                {
                    continue;
                }

                StickerTab tab = CurrentTab(widget);
                var layout = Traverse.Create(widget).Field("mCurrentLayout").GetValue<StickerImagesLayout>();
                if (tab == null || layout == null)
                {
                    continue;
                }

                var images = Traverse.Create(tab).Method("GetImagesData").GetValue<List<StickerImageData>>();
                int size = Math.Max(1, layout.imageReferences.Count);
                List<StickerImageData> here = images.Skip(page * size).Take(size).ToList();
                text += " " + here.Count(IsAvailable) + " of " + here.Count + " unlocked.";
            }

            return text.Trim();
        }

        private static string Name(StickerWidget sticker)
        {
            Sprite picture = sticker.stickerSprite.sprite2D;
            string words = picture == null ? string.Empty : Pictures.Describe(picture.name);
            return words.Length > 0 ? words : "A sticker.";
        }

        // The first few words of a sticker's description, to mention it by.
        private static string ShortName(StickerWidget sticker)
        {
            string text = Name(sticker).Split(',', '.', ';', ':')[0];
            foreach (string joint in new[] { " with ", " holding ", " wearing ", " and ", " in ", " on " })
            {
                int cut = text.IndexOf(joint, StringComparison.Ordinal);
                if (cut > 7)
                {
                    text = text.Substring(0, cut);
                }
            }

            return text;
        }

        private static Rect Box(UI2DSprite sprite)
        {
            Vector3[] c = sprite.worldCorners;
            float left = c.Min(v => v.x), right = c.Max(v => v.x), low = c.Min(v => v.y), high = c.Max(v => v.y);
            return new Rect(left, low, right - left, high - low);
        }

        private static string Where(StickerWidget sticker)
        {
            Rect canvas = Box(Composition.backgroundSprite);
            Vector3 p = sticker.transform.position;
            return Mathf.RoundToInt((p.x - canvas.xMin) / canvas.width * 100f) + " percent across, "
                + Mathf.RoundToInt((canvas.yMax - p.y) / canvas.height * 100f) + " percent down";
        }

        private static string Size(StickerWidget sticker)
        {
            float start = Traverse.Create(sticker).Field("mInitialWidth").GetValue<float>();
            return "Size " + (start > 0f ? Mathf.RoundToInt(sticker.stickerSprite.width / start * 100f) : 100) + " percent";
        }

        private static string Turn(StickerWidget sticker, bool always)
        {
            int angle = Mathf.RoundToInt(Mathf.DeltaAngle(0f, sticker.transform.eulerAngles.z));
            if (angle == 0)
            {
                return always ? "Upright" : string.Empty;
            }

            return Math.Abs(angle) >= 178 ? "Upside down" : "Turned " + Math.Abs(angle) + " degrees " + (angle < 0 ? "right" : "left");
        }

        private static bool Mirrored(StickerWidget sticker)
        {
            return Traverse.Create(sticker).Field("mIsMirrored").GetValue<bool>();
        }

        // What a sticker covers or is covered by, and whether it sticks out of the picture.
        private static string Around(StickerWidget sticker)
        {
            CompositionWidget c = Composition;
            Rect canvas = Box(c.backgroundSprite), box = Box(sticker.stickerSprite);
            string text = string.Empty;
            float inside = Shared(canvas, box) / Mathf.Max(0.000001f, box.width * box.height);
            if (inside < 0.02f) text = "Outside the picture.";
            else if (inside < 0.9f) text = "Partly outside the picture.";

            List<StickerWidget> all = Stickers(c);
            int own = all.IndexOf(sticker);
            var over = new List<string>();
            var under = new List<string>();
            for (int i = 0; i < all.Count; i++)
            {
                if (i == own)
                {
                    continue;
                }

                Rect other = Box(all[i].stickerSprite);
                if (Shared(box, other) > 0.15f * Mathf.Min(box.width * box.height, other.width * other.height))
                {
                    (i < own ? over : under).Add(ShortName(all[i]));
                }
            }

            if (over.Count > 0) text += " In front of: " + string.Join("; ", over.ToArray()) + ".";
            if (under.Count > 0) text += " Behind: " + string.Join("; ", under.ToArray()) + ".";
            return text.Trim();
        }

        private static float Shared(Rect a, Rect b)
        {
            return Mathf.Max(0f, Mathf.Min(a.xMax, b.xMax) - Mathf.Max(a.xMin, b.xMin))
                * Mathf.Max(0f, Mathf.Min(a.yMax, b.yMax) - Mathf.Max(a.yMin, b.yMin));
        }

        // Where it is, and its size, turn and mirroring where they were changed.
        private static string Place(StickerWidget sticker)
        {
            string text = Where(sticker) + ".";
            string size = Size(sticker);
            if (size != "Size 100 percent") text += " " + size + ".";
            string turn = Turn(sticker, false);
            if (turn.Length > 0) text += " " + turn + ".";
            if (Mirrored(sticker)) text += " Mirrored.";
            return text;
        }

        private static string SelectedText(StickerWidget sticker, bool added)
        {
            List<StickerWidget> all = Stickers(Composition);
            string text = "Sticker " + (all.IndexOf(sticker) + 1) + " of " + all.Count + ": " + Name(sticker);
            return added ? "Added. " + text : (text + " " + Place(sticker) + " " + Around(sticker)).Trim();
        }

        private static string DesignSummary()
        {
            CompositionWidget c = Composition;
            Sprite background = c.backgroundSprite.sprite2D;
            string words = background == null ? string.Empty : Pictures.Describe(background.name);
            string text = "Background: " + (words.Length > 0 ? words : "no description.");
            List<StickerWidget> all = Stickers(c);
            if (all.Count == 0)
            {
                return text + " No stickers.";
            }

            text += all.Count == 1 ? " One sticker." : " " + all.Count + " stickers, from the back to the front.";
            StickerWidget selected = Selected;
            for (int i = 0; i < all.Count; i++)
            {
                text += " " + (i + 1) + (selected != null && all[i] == selected ? ", selected" : string.Empty) + ": " + Name(all[i]) + " " + Place(all[i]);
            }

            return text;
        }

        private static string DesignText(string file)
        {
            if (string.IsNullOrEmpty(file))
            {
                return "Empty";
            }

            string number = Path.GetFileNameWithoutExtension(file).Split('_').Last().TrimStart('0');
            string name = "Design " + (number.Length > 0 ? number : "0") + ".";
            string words = Path.ChangeExtension(file, ".txt");
            return File.Exists(words) ? name + " " + UiTextUtility.NormalizeForSpeech(File.ReadAllText(words)) : name + " Made without a description.";
        }
    }
}
