using System;
using System.Reflection;
using BepInEx.Logging;
using HarmonyLib;
using MonsterPromAccessibility.Hooks;
using MonsterPromAccessibility.Speech;
using MonsterPromHub;
using UnityEngine;

namespace MonsterPromAccessibility
{
    // Monster Prom's part of Monster Prom Hub (the base game, its DLC and the demo). The hub adds
    // this component to its own object (see MonsterPromModule) instead of BepInEx loading it as
    // a plugin. The hub says "Monster Prom Hub loaded" and checks for updates.
    public class Plugin : MonoBehaviour
    {
        public static ManualLogSource Log;
        public static SpeechRouter Speech;

        private Harmony _harmony;

        private void Awake()
        {
            Log = Hub.Log;
            try
            {
                Speech = new SpeechRouter(Log);
                Speech.Initialize();

                EventHooks.Initialize(Speech);
                StatHooks.Initialize(Speech);
                PopQuizHooks.Initialize(Speech);
                UnlockHooks.Initialize(Speech);
                AchievementHooks.Initialize(Speech);
#if !CAMP_DEMO
                ShopHooks.Initialize(Speech);
                if (MenuHooks.HasGallery) GalleryHooks.Initialize(Speech);
#endif
                GameFlowHooks.Initialize(Speech);
                MenuHooks.Initialize(Speech);

                // Announces "Blue's turn. Choose a location." automatically when the
                // LocationsContainer activates, no hover required.
                var watcher = gameObject.AddComponent<LocationWatcher>();
                watcher.Initialize(Speech);

                // Online code polling, this game's extra keys and the controller cold-start fix.
                var keys = gameObject.AddComponent<RepeatKeyListener>();
                keys.Initialize(Speech);

                _harmony = new Harmony("shaysters.monsterpromhub.monsterprom");

                // Patch every [HarmonyPatch] class on its own so that a single missing method
                // (e.g. L_StartNewGlobalTurnCallback, absent in the demo) only skips that one
                // patch class instead of aborting everything.
                int applied = 0, skipped = 0;
                foreach (var type in LoadableTypes())
                {
                    if (type.GetCustomAttributes(typeof(HarmonyPatch), inherit: true).Length == 0)
                        continue;
                    try
                    {
                        _harmony.CreateClassProcessor(type).Patch();
                        applied++;
                    }
                    catch (Exception ex)
                    {
                        Log.LogWarning($"[Monster Prom] Skipped {type.Name}: {ex.Message}");
                        skipped++;
                    }
                }

                Log.LogInfo($"[Monster Prom] {applied} patches applied, {skipped} skipped.");
            }
            catch (Exception e)
            {
                Log.LogError($"[Monster Prom] Startup failed: {e}");
            }
        }

        // The demo's game code lacks some classes the full game has, so a few of this
        // module's classes can't load there. Use the ones that do and name the rest.
        private static Type[] LoadableTypes()
        {
            try
            {
                return Assembly.GetExecutingAssembly().GetTypes();
            }
            catch (ReflectionTypeLoadException ex)
            {
                var missing = new System.Collections.Generic.List<string>();
                foreach (var le in ex.LoaderExceptions)
                {
                    if (le != null && !missing.Contains(le.Message)) missing.Add(le.Message);
                }
                Log.LogInfo("[Monster Prom] Some classes can't load in this version of the game: " + string.Join("; ", missing.ToArray()));
                var types = new System.Collections.Generic.List<Type>();
                foreach (var t in ex.Types)
                {
                    if ((object)t != null) types.Add(t);
                }
                return types.ToArray();
            }
        }
    }

    // Monster Prom, as a Monster Prom Hub module.
    public sealed class MonsterPromModule : IHubModule
    {
        public void Initialize(GameObject host)
        {
            host.AddComponent<Plugin>();
        }

        public void Tick()
        {
        }

        public void Repeat()
        {
            RepeatKeyListener.Instance?.RepeatLast();
        }

        public void SpeakStats()
        {
            RepeatKeyListener.Instance?.SpeakCurrentStats();
        }

        public void SpeakOnlineCode()
        {
            OnlineCode.SpeakCurrentCode();
        }

        public bool IsPressed(HubAction action)
        {
            return RepeatKeyListener.IsPressed(action);
        }

        public void Shutdown()
        {
        }
    }
}
