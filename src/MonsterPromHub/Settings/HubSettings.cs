using System;
using System.Collections.Generic;
using System.IO;
using BepInEx;

namespace MonsterPromHub.Settings
{
    // Which pictures are described without pressing i.
    internal enum PictureSpeech
    {
        Everything,
        NoExpressions,
        KeyOnly,
    }

    // The hub's settings, changed in the settings list (m) and saved quietly to
    // BepInEx\config\MonsterPromHub.txt. Nobody needs to open that file.
    internal static class HubSettings
    {
        private const string FileName = "MonsterPromHub.txt";

        // Prism output name, or empty for the automatic choice.
        internal static string SpeechOutput = string.Empty;

        // Windows speech speed, -10 to 10.
        internal static int SpeechRate;

        // Say on the title screen when a newer version is out. Off means no update check at all.
        internal static bool AnnounceUpdates = true;

        internal static PictureSpeech Pictures = PictureSpeech.Everything;

        private static string FilePath
        {
            get { return Path.Combine(Paths.ConfigPath, FileName); }
        }

        internal static void Load()
        {
            try
            {
                if (!File.Exists(FilePath))
                {
                    ImportMonsterPromSettings();
                    return;
                }

                foreach (string line in File.ReadAllLines(FilePath))
                {
                    int eq = line.IndexOf('=');
                    if (eq <= 0)
                    {
                        continue;
                    }

                    Apply(line.Substring(0, eq).Trim(), line.Substring(eq + 1).Trim());
                }
            }
            catch (Exception e)
            {
                Hub.LogException("Loading settings", e);
            }
        }

        internal static void Save()
        {
            try
            {
                Directory.CreateDirectory(Paths.ConfigPath);
                File.WriteAllLines(FilePath, new[]
                {
                    "SpeechOutput=" + SpeechOutput,
                    "SpeechRate=" + SpeechRate,
                    "AnnounceUpdates=" + (AnnounceUpdates ? "on" : "off"),
                    "Pictures=" + Pictures,
                });
            }
            catch (Exception e)
            {
                Hub.LogException("Saving settings", e);
            }
        }

        private static void Apply(string key, string value)
        {
            if (key.Equals("SpeechOutput", StringComparison.OrdinalIgnoreCase))
            {
                SpeechOutput = value;
            }
            else if (key.Equals("AnnounceUpdates", StringComparison.OrdinalIgnoreCase))
            {
                AnnounceUpdates = !value.Equals("off", StringComparison.OrdinalIgnoreCase);
            }
            else if (key.Equals("Pictures", StringComparison.OrdinalIgnoreCase))
            {
                foreach (PictureSpeech choice in Enum.GetValues(typeof(PictureSpeech)))
                {
                    if (value.Equals(choice.ToString(), StringComparison.OrdinalIgnoreCase))
                    {
                        Pictures = choice;
                    }
                }
            }
            else if (key.Equals("SpeechRate", StringComparison.OrdinalIgnoreCase))
            {
                int rate;
                if (int.TryParse(value, out rate))
                {
                    SpeechRate = Math.Max(-10, Math.Min(10, rate));
                }
            }
        }

        // Monster Prom's old mod kept its speech output and speed in a BepInEx .cfg file.
        // Carry them over the first time the hub starts in that game.
        private static void ImportMonsterPromSettings()
        {
            string old = Path.Combine(Paths.ConfigPath, "com.accessibility.monsterprom.cfg");
            if (!File.Exists(old))
            {
                return;
            }

            var values = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            foreach (string line in File.ReadAllLines(old))
            {
                string trimmed = line.Trim();
                if (trimmed.StartsWith("#") || trimmed.StartsWith("["))
                {
                    continue;
                }

                int eq = trimmed.IndexOf('=');
                if (eq > 0)
                {
                    values[trimmed.Substring(0, eq).Trim()] = trimmed.Substring(eq + 1).Trim();
                }
            }

            string provider;
            if (values.TryGetValue("PreferredProvider", out provider))
            {
                Apply("SpeechOutput", provider);
            }

            string rate;
            if (values.TryGetValue("SAPIRate", out rate))
            {
                Apply("SpeechRate", rate);
            }

            Save();
            Hub.Log.LogInfo("Carried over speech settings from the old Monster Prom mod.");
        }
    }
}
