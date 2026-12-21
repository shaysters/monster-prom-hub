using System;
using System.Collections.Generic;
using System.Reflection;
using System.Text.RegularExpressions;
using UnityEngine;

namespace MonsterPromHub
{
    // Speaks the games' pictures without a key press, always after what the game itself says:
    // - A place, character or story picture is described the first time it's seen in a playthrough.
    // - A character's new expression is said in a word or two.
    // - An item or other picture inside the focused button is described each time it gets focus.
    // The settings list (m) can turn off the expressions, or all of it. Galleries and the Sticker
    // Studio read their own pictures, so this stays quiet there.
    internal static class PictureNarrator
    {
        private const float LookEvery = 0.25f;
        // A focused button's own line comes first.
        private const float FocusDelay = 0.35f;
        // More pictures than this under one "button" means it's really a whole screen.
        private const int MostUnderFocus = 4;

        // Pictures that make up a scene. Everything else (items, icons, stickers) is only
        // described when it has focus.
        private static readonly Regex SceneKind = new Regex(
            "^(background(?!_demo_)|npc|pc|player|character|ending|secretending|credits|creditsepilogue|title|con_title|"
            + "roadtrip_title|prologue(?!_pc_)|hitchhiker|hitchhikers|souvenirshop|shop|conshop|bartershop|campfire|polaroid|"
            + "outdoors|gym|class|bathroom|auditorium|library|generic|turn|thanksforplaying|lastheroine|comic|passenger|"
            + "popquiz_sticker|portrait|map-.+)([_-]|\\d|$)",
            RegexOptions.IgnoreCase);
        private static readonly Regex Owner = new Regex(
            @"^(?:npc|pc|player|shop|conshop|bartershop)_([^_]+)_", RegexOptions.IgnoreCase);

        // When choosing a character the focus is on a small face; the same character's big picture
        // says more. {0} is the character.
        private static readonly Regex Face = new Regex("^icon_(?:pc|player)_(.+)$", RegexOptions.IgnoreCase);
        private static readonly string[] Portraits = { "prologue_pc_big_{0}", "prologue2_{0}_cut", "prologue_{0}" };
        // A picture the scene has just described isn't said again for the button it belongs to.
        private const float SameMoment = 3f;

        // Descriptions already said in this playthrough, and each character's last expression.
        private static readonly Dictionary<string, bool> Heard = new Dictionary<string, bool>();
        private static readonly Dictionary<string, string> LastMood = new Dictionary<string, string>();
        // Title screen art is said once each time the game is started.
        private static readonly Dictionary<string, bool> HeardOnTitle = new Dictionary<string, bool>();

        // What the last look at the scene said, and when.
        private static readonly List<string> JustSaid = new List<string>();
        private static float _justSaidAt = -SameMoment;

        private static float _nextLook;
        private static string _seen = string.Empty;
        private static string _done = string.Empty;
        private static bool _onTitle;
        private static bool _missingUi;
        private static PropertyInfo _hovered;
        private static GameObject _focus;
        private static float _focusSince;
        private static bool _focusDone = true;

        internal static void Tick()
        {
            float now = Time.realtimeSinceStartup;
            if (now < _nextLook)
            {
                return;
            }

            _nextLook = now + LookEvery;
            if (Settings.HubSettings.Pictures == Settings.PictureSpeech.KeyOnly || Hub.SettingsOpen || !Hub.GameWindowInFront())
            {
                return;
            }

            if (HasOwnReader())
            {
                _seen = _done = string.Empty;
                _focus = null;
                return;
            }

            LookAtFocus(now);
            LookAtScene();
        }

        private static void LookAtFocus(float now)
        {
            GameObject focus = Hovered();
            if (!ReferenceEquals(focus, _focus))
            {
                _focus = focus;
                _focusSince = now;
                _focusDone = focus == null;
                return;
            }

            if (_focusDone || _focus == null || now - _focusSince < FocusDelay)
            {
                return;
            }

            _focusDone = true;
            List<string> names = Pictures.VisibleNames(_focus);
            if (names.Count > 0 && names.Count <= MostUnderFocus)
            {
                string mood;
                if (names.Count > 1)
                {
                    // A mark on an answer or a place, showing whose it is: not what the button is about.
                    names.RemoveAll(n => Face.IsMatch(n));
                }

                if (SceneName().StartsWith("Prologue"))
                {
                    for (int i = 0; i < names.Count; i++)
                    {
                        names[i] = Portrait(names[i]);
                    }
                }

                if (now - _justSaidAt < SameMoment)
                {
                    names.RemoveAll(n => JustSaid.Contains(Pictures.Split(n, out mood)));
                }

                string text = Pictures.Describe(names);
                foreach (string name in names)
                {
                    // Said here, so the scene doesn't say it again.
                    Heard[Pictures.Split(name, out mood)] = true;
                }

                Hub.SpeakAfter(text, false);
            }
        }

        private static string Portrait(string name)
        {
            Match face = Face.Match(name);
            if (face.Success)
            {
                foreach (string form in Portraits)
                {
                    string mood;
                    string portrait = string.Format(form, face.Groups[1].Value);
                    if (Pictures.Split(portrait, out mood).Length > 0)
                    {
                        return portrait;
                    }
                }
            }

            return name;
        }

        private static void LookAtScene()
        {
            List<string> names = Pictures.VisibleNames(null);
            // The credits show nothing but story pictures, some of them named by number only.
            if (!SceneName().StartsWith("Credits"))
            {
                names.RemoveAll(n => !SceneKind.IsMatch(n));
            }

            // The map stays behind the conversations, blurred; it's described when it's what you see.
            if (names.Exists(n => n.StartsWith("npc_", StringComparison.OrdinalIgnoreCase)))
            {
                names.RemoveAll(n => n.StartsWith("map-", StringComparison.OrdinalIgnoreCase));
            }

            string screen = Pictures.ScreenText();
            string all = screen + "|" + string.Join("|", names.ToArray());

            // Pictures fade and slide in; speak once two looks in a row see the same ones.
            if (all != _seen)
            {
                _seen = all;
                return;
            }

            if (all == _done)
            {
                return;
            }

            _done = all;
            bool title = OnTitle();
            if (title && !_onTitle)
            {
                // Back on the title screen: a new playthrough describes everything again.
                Heard.Clear();
                LastMood.Clear();
            }

            _onTitle = title;
            string news = News(names, screen, title ? HeardOnTitle : Heard);

            // An expression belongs to its own line; only descriptions are worth repeating after the next.
            Hub.SpeakAfter(news, JustSaid.Count > 0);
        }

        private static string News(List<string> names, string screen, Dictionary<string, bool> heard)
        {
            JustSaid.Clear();
            _justSaidAt = Time.realtimeSinceStartup;
            var parts = new List<string>();
            if (screen.Length > 0 && !heard.ContainsKey(screen))
            {
                heard[screen] = true;
                JustSaid.Add(screen);
                parts.Add(screen);
            }

            var fresh = new List<string>();
            var freshOwners = new List<string>();
            var faces = new Dictionary<string, string>();
            var titles = new Dictionary<string, string>();
            foreach (string name in names)
            {
                string mood;
                string text = Pictures.Split(name, out mood);
                Match m = Owner.Match(name);
                string owner = m.Success ? m.Groups[1].Value.ToLowerInvariant() : name;
                if (mood != null)
                {
                    faces[owner] = mood;
                }

                if (text.Length == 0)
                {
                    continue;
                }

                if (m.Success)
                {
                    titles[owner] = ShortName(text, owner);
                }

                if (!heard.ContainsKey(text))
                {
                    heard[text] = true;
                    JustSaid.Add(text);
                    fresh.Add(name);
                    freshOwners.Add(owner);
                }
            }

            // A new character's expression is said with the character.
            foreach (string name in names)
            {
                Match m = Owner.Match(name);
                if (m.Success && !fresh.Contains(name) && Pictures.IsMoodLayer(name)
                    && freshOwners.Contains(m.Groups[1].Value.ToLowerInvariant()))
                {
                    fresh.Add(name);
                }
            }

            if (fresh.Count > 0)
            {
                parts.Add(Pictures.Describe(fresh));
            }

            foreach (KeyValuePair<string, string> face in faces)
            {
                string before;
                bool known = LastMood.TryGetValue(face.Key, out before);
                LastMood[face.Key] = face.Value;
                if (face.Value.Length == 0 || known && before == face.Value || freshOwners.Contains(face.Key)
                    || Settings.HubSettings.Pictures != Settings.PictureSpeech.Everything)
                {
                    continue;
                }

                string title;
                parts.Add(titles.Count > 1 && titles.TryGetValue(face.Key, out title)
                    ? title + ": " + face.Value + "."
                    : Pictures.Sentence(face.Value));
            }

            return string.Join(" ", parts.ToArray());
        }

        // "Vera" from "Vera, a green gorgon with..."; else the game's own name for the character.
        private static string ShortName(string description, string owner)
        {
            int comma = description.IndexOf(',');
            string start = comma > 0 ? description.Substring(0, comma) : string.Empty;
            return start.Length > 0 && start.Split(' ').Length <= 3
                ? start
                : char.ToUpperInvariant(owner[0]) + owner.Substring(1);
        }

        private static string SceneName()
        {
            return UnityEngine.SceneManagement.SceneManager.GetActiveScene().name ?? string.Empty;
        }

        // Monster Prom's title screen is a scene called Logo.
        private static bool OnTitle()
        {
            string scene = SceneName();
            return scene.StartsWith("Title") || scene == "Logo";
        }

        // Screens whose pictures are read by their own code, or that are on their way in or out.
        private static bool HasOwnReader()
        {
            string scene = SceneName();
            foreach (string start in new[] { "Gallery", "Stickers", "InfoManual", "Loading", "SplashScreen", "ModTool", "LanguageModtool" })
            {
                if (scene.StartsWith(start))
                {
                    return true;
                }
            }

            return false;
        }

        private static GameObject Hovered()
        {
            if (_hovered == null)
            {
                if (_missingUi)
                {
                    return null;
                }

                foreach (Assembly a in AppDomain.CurrentDomain.GetAssemblies())
                {
                    Type t = a.GetType("UICamera", false);
                    if (t != null)
                    {
                        _hovered = t.GetProperty("hoveredObject", BindingFlags.Public | BindingFlags.Static);
                        break;
                    }
                }

                _missingUi = _hovered == null;
                if (_missingUi)
                {
                    return null;
                }
            }

            return _hovered.GetValue(null, null) as GameObject;
        }
    }
}
