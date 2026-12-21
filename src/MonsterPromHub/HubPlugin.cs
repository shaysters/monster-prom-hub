using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using BepInEx;
using MonsterPromHub.Settings;
using MonsterPromHub.Speech;
using UnityEngine;

namespace MonsterPromHub
{
    // The one BepInEx plugin. It works out which Monster Prom game is running, starts speech,
    // and loads that game's module from the Games folder next to it.
    [BepInPlugin("shaysters.monsterpromhub", Hub.Name, Hub.Version)]
    public sealed class HubPlugin : BaseUnityPlugin
    {
        private sealed class GameInfo
        {
            internal string Id;
            internal string Name;

            // Whose text files to use, when they're another module's: a demo uses its full game's.
            internal string Files;
        }

        // Keyed by the game's .exe name.
        private static readonly Dictionary<string, GameInfo> Games = new Dictionary<string, GameInfo>(StringComparer.OrdinalIgnoreCase)
        {
            { "MonsterProm", new GameInfo { Id = "MonsterProm", Name = "Monster Prom" } },
            { "MonsterPromDemo", new GameInfo { Id = "MonsterProm", Name = "Monster Prom demo" } },
            { "MonsterCampDemo", new GameInfo { Id = "MonsterCampDemo", Name = "Monster Camp demo", Files = "MonsterCamp" } },
            { "MonsterRoadtripDemo", new GameInfo { Id = "MonsterRoadtripDemo", Name = "Monster Roadtrip demo", Files = "MonsterRoadtrip" } },
            { "MonsterCon_Demo", new GameInfo { Id = "MonsterConDemo", Name = "Monster Con demo", Files = "MonsterCon" } },
            { "MonsterCamp", new GameInfo { Id = "MonsterCamp", Name = "Monster Camp" } },
            { "MonsterRoadtrip", new GameInfo { Id = "MonsterRoadtrip", Name = "Monster Roadtrip" } },
            { "MonsterCon", new GameInfo { Id = "MonsterCon", Name = "Monster Con" } },
        };

        // Files the four separate mods used to install. If one is still there, it would talk over
        // the hub, so the hub says so and leaves the game to the old mod until it's removed.
        private static readonly string[] OldModFiles =
        {
            @"BepInEx\plugins\MonsterPromAccessibility.dll",
            @"BepInEx\plugins\RoadtripAccessibilityMod.dll",
            @"BepInEx\plugins\MonsterConAccessibilityMod.dll",
            @"Mods\GameMod.dll",
        };

        private void Awake()
        {
            Hub.Log = Logger;
            try
            {
                Hub.Folder = Path.GetDirectoryName(Info.Location);
                AppDomain.CurrentDomain.AssemblyResolve += ResolveHub;

                HubSettings.Load();
                Hub.Prism = new PrismOutput(Logger);
                if (Hub.Prism.Load(Hub.Folder))
                {
                    Hub.Prism.Rate = HubSettings.SpeechRate;
                    Hub.Prism.Select(HubSettings.SpeechOutput);
                }

                SettingsMenu.Build();

                // A hidden object of the hub's own drives everything: some of these games stop
                // updating BepInEx's manager object.
                var host = new GameObject("MonsterPromHub");
                host.hideFlags = HideFlags.HideAndDontSave;
                DontDestroyOnLoad(host);
                host.AddComponent<HubDriver>();

                GameInfo game;
                if (!Games.TryGetValue(Paths.ProcessName, out game))
                {
                    Logger.LogWarning("Not a Monster Prom game: " + Paths.ProcessName);
                    return;
                }

                Hub.GameId = game.Id;
                Hub.GameName = game.Name;
                Hub.GameFolder = Path.Combine(Path.Combine(Hub.Folder, "Games"), game.Files ?? game.Id);
                Logger.LogInfo(Hub.Name + " " + Hub.Version + " in " + game.Name + ", speaking through " + Hub.OutputName);

                string oldMod = FindOldMod();
                if (oldMod != null)
                {
                    Logger.LogWarning("Old mod still installed: " + oldMod);
                    Hub.Speak("The old accessibility mod for " + game.Name + " is still installed, so " + Hub.Name
                        + " is staying quiet. Run the " + Hub.Name + " installer again to remove it.", true);
                    return;
                }

                Hub.Module = LoadModule(game.Id);
                if (Hub.Module == null)
                {
                    Hub.Speak(Hub.Name + " couldn't start its " + game.Name + " part. The log in BepInEx has the details.", true);
                    return;
                }

                Hub.Speak(Hub.Name + " loaded.", true);
                Hub.Module.Initialize(host);
                Logger.LogInfo(game.Name + " module started.");
            }
            catch (Exception e)
            {
                Logger.LogError("Start-up failed: " + e);
            }
        }

        private void OnDestroy()
        {
            // BepInEx's manager object can be destroyed by some games; the hub keeps running on
            // its own object, so nothing is shut down here.
        }

        private static string FindOldMod()
        {
            foreach (string relative in OldModFiles)
            {
                string path = Path.Combine(Paths.GameRootPath, relative);
                if (File.Exists(path))
                {
                    return path;
                }
            }

            return null;
        }

        private IHubModule LoadModule(string id)
        {
            string path = Path.Combine(Path.Combine(Hub.Folder, "Games"), "MonsterPromHub." + id + ".dll");
            if (!File.Exists(path))
            {
                Logger.LogError("Game module missing: " + path);
                return null;
            }

            try
            {
                Assembly assembly = Assembly.LoadFrom(path);
                Type[] types;
                try
                {
                    types = assembly.GetTypes();
                }
                catch (ReflectionTypeLoadException e)
                {
                    // A type that needs something this copy of the game lacks (the demo, say)
                    // doesn't stop the rest.
                    types = e.Types.Where(t => t != null).ToArray();
                }

                Type moduleType = types.FirstOrDefault(t => typeof(IHubModule).IsAssignableFrom(t) && !t.IsAbstract && !t.IsInterface);
                if (moduleType == null)
                {
                    Logger.LogError("No IHubModule in " + path);
                    return null;
                }

                return (IHubModule)Activator.CreateInstance(moduleType);
            }
            catch (Exception e)
            {
                Logger.LogError("Loading " + path + " failed: " + e);
                return null;
            }
        }

        // Game modules refer to MonsterPromHub.dll by name; hand them the copy already loaded.
        private static Assembly ResolveHub(object sender, ResolveEventArgs args)
        {
            Assembly hub = typeof(Hub).Assembly;
            return new AssemblyName(args.Name).Name == hub.GetName().Name ? hub : null;
        }
    }
}
