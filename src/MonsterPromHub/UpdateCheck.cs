using System;
using System.Text.RegularExpressions;
using UnityEngine;
using UnityEngine.Networking;

namespace MonsterPromHub
{
    // Once per game start, asks GitHub for the latest release and says so if it's newer than the
    // installed hub. Reads the release manifest the installer itself uses
    // (releases/latest/download/loadstone-release.json: a plain redirect, no API token or rate
    // limit). Nothing is sent except the request itself; a failed check is only logged.
    internal static class UpdateCheck
    {
        private const string ManifestUrl = "https://github.com/shaysters/monster-prom-hub/releases/latest/download/loadstone-release.json";
        private static readonly Regex VersionField = new Regex("\"version\"\\s*:\\s*\"v?([0-9.]+)\"");

        // Lines the hub speaks by itself before the game's title menu: "Monster Prom Hub loaded."
        private const int StartupLines = 1;
        private const float QuietSeconds = 2f;
        private const float FallbackQuietSeconds = 30f;

        private static UnityWebRequest _request;
        private static string _newerVersion;
        private static bool _started;
        private static bool _done;

        internal static void Tick()
        {
            if (_done)
            {
                return;
            }

            if (_newerVersion != null)
            {
                if (!ReadyToSpeak())
                {
                    return;
                }

                _done = true;
                if (!Settings.HubSettings.AnnounceUpdates)
                {
                    return;
                }

                Hub.Speak(Hub.Name + " version " + _newerVersion + " is available. Run the " + Hub.Name + " installer to update.", false);
                return;
            }

            if (!_started)
            {
                _started = true;
                if (!Settings.HubSettings.AnnounceUpdates)
                {
                    _done = true;
                    return;
                }

                try
                {
                    _request = UnityWebRequest.Get(ManifestUrl);
                    _request.timeout = 15;
                    _request.SendWebRequest();
                }
                catch (Exception e)
                {
                    Hub.Log.LogInfo("Update check skipped: " + e.Message);
                    _done = true;
                }

                return;
            }

            if (_request == null || !_request.isDone)
            {
                return;
            }

            try
            {
                // Only error and responseCode: they exist in every Unity from 2017 to 2022.
                if (!string.IsNullOrEmpty(_request.error) || _request.responseCode != 200)
                {
                    Hub.Log.LogInfo("Update check skipped: " + (_request.error ?? ("HTTP " + _request.responseCode)));
                    _done = true;
                    return;
                }

                Match m = VersionField.Match(_request.downloadHandler.text);
                Version latest = m.Success ? Parse(m.Groups[1].Value) : null;
                Version installed = Parse(Hub.Version);
                Hub.Log.LogInfo("Update check: installed " + installed + ", latest " + latest);
                if (latest != null && installed != null && latest > installed)
                {
                    _newerVersion = m.Groups[1].Value;
                }
                else
                {
                    _done = true;
                }
            }
            finally
            {
                _request.Dispose();
                _request = null;
            }
        }

        // After the title menu's first line has been read and the game has then been quiet for a
        // moment, so the notice neither cuts off start-up speech nor gets cut off by it. If the
        // menu never speaks by itself, a longer silence will do.
        private static bool ReadyToSpeak()
        {
            if (Hub.SettingsOpen)
            {
                return false;
            }

            float quiet = Time.realtimeSinceStartup - Hub.LastSpeakTime;
            if (quiet < QuietSeconds)
            {
                return false;
            }

            return Hub.SpeakCount > StartupLines
                || (quiet >= FallbackQuietSeconds && Time.realtimeSinceStartup >= 30f);
        }

        private static Version Parse(string s)
        {
            try
            {
                return new Version(s);
            }
            catch
            {
                return null;
            }
        }
    }
}
