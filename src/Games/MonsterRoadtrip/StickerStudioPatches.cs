using System.Collections.Generic;
using System.IO;
using BeautifulGlitch;
using BeautifulGlitchConfig;
using Game;
using HarmonyLib;

namespace RoadtripAccessibilityProbe
{
    // The moments in the Sticker Studio that say something.
    internal static partial class StickerStudio
    {
        private static bool _undone, _adding, _toldKeys;
        private static string _designFile, _designText;
        private static readonly HashSet<StickerToolbarMode> ToldTools = new HashSet<StickerToolbarMode>();

        internal static void Install(Harmony harmony)
        {
            Patching.Install(harmony, typeof(StickerStudio));
        }

        [HarmonyPatch(typeof(StickerSceneController), "Awake")]
        private static class OpenPatch
        {
            private static void Prefix(StickerSceneController __instance)
            {
                _scene = __instance;
            }
        }

        [HarmonyPatch(typeof(StickerUIManager), "GoToStickersMainView")]
        private static class MainViewPatch
        {
            private static void Postfix() { Speak(Plugin.Localization.Get("MOD_STICKERS_MAIN_VIEW"), true); }
        }

        [HarmonyPatch(typeof(StickerUIManager), "GoToBackgroundSelection")]
        private static class BackgroundViewPatch
        {
            private static void Postfix() { Speak(Plugin.Localization.Get("MOD_STICKERS_BACKGROUND_VIEW"), true); }
        }

        [HarmonyPatch(typeof(StickerUIManager), "GoToViewMyDesigns")]
        private static class DesignsViewPatch
        {
            private static void Postfix()
            {
                Patching.Guard("My designs", () =>
                {
                    var files = Traverse.Create(_scene).Method("GetSavedCompositionFiles").GetValue<List<string>>();
                    int count = files == null ? 0 : files.Count;
                    Speak(Plugin.Localization.Get("MOD_STICKERS_MY_DESIGNS_VIEW") + " "
                        + (count == 0 ? "No designs yet." : count == 1 ? "One design." : count + " designs."), true);
                });
            }
        }

        [HarmonyPatch(typeof(StickerUIManager), "GoToViewStickerComposition")]
        private static class EditorViewPatch
        {
            private static void Postfix()
            {
                Patching.Guard("Sticker editor", () =>
                {
                    CompositionWidget c = Composition;
                    if (c == null)
                    {
                        return;
                    }

                    int count = Stickers(c).Count;
                    string text = Plugin.Localization.Get("MOD_STICKERS_COMPOSITION_VIEW") + " "
                        + (count == 0 ? DesignSummary() : count == 1 ? "One sticker." : count + " stickers.");
                    if (!_toldKeys)
                    {
                        _toldKeys = true;
                        text += " Tab goes to the next sticker, i describes the whole design.";
                    }

                    Speak(text, true);
                });
            }
        }

        [HarmonyPatch(typeof(StickerSelectView), "Show")]
        private static class ChooseStickerPatch
        {
            private static void Postfix() { Speak("Choose a sticker.", true); }
        }

        [HarmonyPatch(typeof(StickerTabsWidget), "ShowTab")]
        private static class TabPatch
        {
            private static void Prefix(StickerTabsWidget __instance, out StickerTab __state)
            {
                __state = CurrentTab(__instance);
            }

            private static void Postfix(StickerTabsWidget __instance, StickerTab __state)
            {
                Patching.Guard("Sticker tab", () =>
                {
                    StickerTab tab = CurrentTab(__instance);
                    if (_scene != null && tab != null && tab != __state)
                    {
                        _tabJustRead = tab;
                        Speak(TabName(tab) + " tab. " + PageText(__instance.pageNavigation), __state != null);
                    }
                });
            }
        }

        [HarmonyPatch(typeof(StickerPageNavigation), "AdvancePage")]
        private static class NextPagePatch
        {
            private static void Postfix(StickerPageNavigation __instance)
            {
                Patching.Guard("Sticker page", () => Speak(PageText(__instance), true));
            }
        }

        [HarmonyPatch(typeof(StickerPageNavigation), "GoBackPage")]
        private static class PreviousPagePatch
        {
            private static void Postfix(StickerPageNavigation __instance)
            {
                Patching.Guard("Sticker page", () => Speak(PageText(__instance), true));
            }
        }

        [HarmonyPatch(typeof(CompositionWidget), "AddSticker")]
        private static class AddPatch
        {
            private static void Prefix() { _adding = true; }

            private static void Postfix() { _adding = false; }
        }

        [HarmonyPatch(typeof(CompositionWidget), "SelectSticker")]
        private static class SelectPatch
        {
            private static void Prefix(out StickerWidget __state) { __state = Selected; }

            private static void Postfix(StickerWidget __state)
            {
                Patching.Guard("Sticker selected", () =>
                {
                    StickerWidget now = Selected;
                    if (now != null && now != __state) Speak(SelectedText(now, _adding), true);
                });
            }
        }

        [HarmonyPatch(typeof(CompositionWidget), "SelectNextSticker")]
        private static class SelectNextPatch
        {
            private static void Postfix() { SpeakSelected(); }
        }

        [HarmonyPatch(typeof(CompositionWidget), "SelectPreviousSticker")]
        private static class SelectPreviousPatch
        {
            private static void Postfix() { SpeakSelected(); }
        }

        private static void SpeakSelected()
        {
            Patching.Guard("Sticker selected", () =>
            {
                StickerWidget now = Selected;
                Speak(now == null ? "No stickers yet." : SelectedText(now, false), true);
            });
        }

        // A tool starts. Its keys are said the first time.
        [HarmonyPatch(typeof(StickerToolbarWidget), "SetToolbarOpMode")]
        private static class ToolStartPatch
        {
            private static void Postfix(StickerToolbarMode aMode)
            {
                Patching.Guard("Sticker tool", () =>
                {
                    StickerWidget sticker = Selected;
                    if (sticker == null)
                    {
                        return;
                    }

                    _undone = false;
                    string text, keys;
                    if (aMode == StickerToolbarMode.Rotate)
                    {
                        text = "Rotating. " + Turn(sticker, true) + ".";
                        keys = " Right arrow turns it right, left arrow turns it left.";
                    }
                    else if (aMode == StickerToolbarMode.Scale)
                    {
                        text = "Resizing. " + Size(sticker) + ".";
                        keys = " Right arrow makes it bigger, left arrow smaller.";
                    }
                    else
                    {
                        text = "Moving. " + Where(sticker) + ".";
                        keys = " Arrow keys move it.";
                    }

                    if (ToldTools.Add(aMode))
                    {
                        text += keys + " Hold right shift for big steps, left shift for small ones. Enter keeps the change, escape undoes it.";
                    }

                    Speak(text, !JustSpoke);
                });
            }
        }

        [HarmonyPatch(typeof(CompositionWidget), "UndoLastStickerEdit")]
        private static class UndoPatch
        {
            private static void Postfix() { _undone = true; }
        }

        // A tool ends.
        [HarmonyPatch(typeof(StickerToolbarWidget), "SetToolbarModeEnabled")]
        private static class ToolEndPatch
        {
            private static void Prefix(StickerToolbarWidget __instance, out bool __state)
            {
                __state = IsEditing(ModeOf(__instance));
            }

            private static void Postfix(bool __state)
            {
                Patching.Guard("Sticker tool", () =>
                {
                    StickerWidget sticker = Selected;
                    if (__state && sticker != null)
                    {
                        Speak(((_undone ? "Undone. " : "Kept. ") + Place(sticker) + " " + Around(sticker)).Trim(), true);
                        _undone = false;
                    }
                });
            }
        }

        [HarmonyPatch(typeof(CompositionWidget), "Mirror")]
        private static class MirrorPatch
        {
            private static void Postfix()
            {
                Patching.Guard("Sticker mirror", () => Speak(Mirrored(Selected) ? "Mirrored" : "Not mirrored", true));
            }
        }

        [HarmonyPatch(typeof(CompositionWidget), "MoveSelectedSpriteToDepthRelative")]
        private static class LayerPatch
        {
            private static void Prefix(CompositionWidget __instance, out int __state)
            {
                // The game ignores a second press in the same frame.
                __state = Traverse.Create(__instance).Field("mChangedDepthThisFrame").GetValue<bool>() ? -1 : Stickers(__instance).IndexOf(Selected);
            }

            private static void Postfix(CompositionWidget __instance, int aToDepthInComposition, int __state)
            {
                Patching.Guard("Sticker layer", () =>
                {
                    StickerWidget sticker = Selected;
                    if (__state < 0 || sticker == null)
                    {
                        return;
                    }

                    List<StickerWidget> all = Stickers(__instance);
                    int now = all.IndexOf(sticker);
                    if (now == __state)
                    {
                        Speak(aToDepthInComposition < now ? "Already at the back" : "Already at the front", true);
                        return;
                    }

                    string edge = now == 0 ? ", the back." : now == all.Count - 1 ? ", the front." : ".";
                    Speak(("Layer " + (now + 1) + " of " + all.Count + edge + " " + Around(sticker)).Trim(), true);
                });
            }
        }

        [HarmonyPatch(typeof(CompositionWidget), "DeleteSelectedSticker")]
        private static class DeletePatch
        {
            private static void Prefix(out string __state)
            {
                StickerWidget sticker = Selected;
                __state = sticker == null ? null : ShortName(sticker);
            }

            private static void Postfix(CompositionWidget __instance, string __state)
            {
                if (__state != null)
                {
                    int left = Stickers(__instance).Count;
                    Speak("Deleted: " + __state + ". " + (left == 0 ? "No stickers left." : left == 1 ? "One sticker left." : left + " stickers left."), true);
                }
            }
        }

        // Saving: the design's description goes beside its picture, under the same name. It's
        // written once the picture is there, because the game numbers the first design by
        // whether the folder exists yet.
        [HarmonyPatch(typeof(StickerSceneController), "OnConfirmDone")]
        private static class SavePatch
        {
            private static void Prefix(StickerSceneController __instance)
            {
                Patching.Guard("Saving a design", () =>
                {
                    Traverse t = Traverse.Create(__instance);
                    string folder = t.Field("creationsPath").GetValue<string>();
                    string name = "StickerCreation_" + t.Method("GetNewCreationFileNameNumber").GetValue<int>().ToString("0000") + ".txt";
                    _designFile = Path.Combine(folder, name);
                    _designText = DesignSummary();
                });
            }
        }

        [HarmonyPatch(typeof(StickerUIManager), "GoToFocusUserCreatedImageLastOne")]
        private static class SavedPatch
        {
            private static void Prefix()
            {
                Patching.Guard("Saving a design", () =>
                {
                    if (_designFile != null && File.Exists(Path.ChangeExtension(_designFile, ".jpg")))
                    {
                        File.WriteAllText(_designFile, _designText);
                    }

                    _designFile = null;
                });
                Speak("Design saved.", true);
            }
        }

        [HarmonyPatch(typeof(StickerUIManager), "GoToFocusUserCreatedImage")]
        private static class DesignOpenPatch
        {
            private static void Postfix() { Patching.Guard("Design", () => Speak(DescribeScreen(), !JustSpoke)); }
        }
    }
}
