using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Text;
using System.Text.RegularExpressions;
using UnityEngine;

namespace MonsterPromHub
{
    // Our own kinds of callback: System.Func would keep Monster Prom's module from loading, as that
    // game's old runtime has no System.Func in the place a newer module looks for it.
    public delegate string PictureLookup(string name);
    public delegate string ScreenLookup();

    // Descriptions of the games' pictures. Each picture on screen has a name in the game's files;
    // Games\<Game>\Pictures.txt says what each one shows, and Moods.txt names the expressions of
    // characters, which the games draw as many versions of one picture or as a separate layer.
    // A picture without a description (a foreground, an empty layer) is left out.
    public static class Pictures
    {
        // A module's own descriptions by picture name, asked before Pictures.txt.
        public static PictureLookup FirstSource;

        // What i describes when a module knows better than "everything on screen", such as an
        // open gallery picture. Null or empty means everything on screen.
        public static ScreenLookup ScreenSource;

        // The picture component of all four games (NGUI), found by name so the hub builds once.
        private const string SpriteTypeName = "UI2DSprite";
        private const float SeenAlpha = 0.15f;
        // Painted this dark, a picture is a black silhouette: the game is hiding who or what it is.
        private const float Silhouette = 0.1f;

        private static readonly Regex VersionInName = new Regex(
            @"^(npc_.+?_\d\d|(?:shop|conshop)_(?:shopkeeper|bartender)_\d\d|bartershop_shopkeeper)_(.+)$", RegexOptions.IgnoreCase);
        private static readonly Regex MoodLayer = new Regex(@"^npc_([^_]+)_mood_(.+)$", RegexOptions.IgnoreCase);
        private static readonly Regex OutfitLayer = new Regex(@"^npc_([^_]+)_", RegexOptions.IgnoreCase);
        private static readonly Regex FullMood = new Regex(@"^(.+_fullmood_[^_]+)_(.+)$", RegexOptions.IgnoreCase);
        private static readonly Regex BenchMood = new Regex(@"^(.+_bench)_mood_(.+)$", RegexOptions.IgnoreCase);
        // Behind the character in every unhappy ending of Camp and Con; said after the character,
        // so a page of them doesn't start with the same words each time.
        private const string FailureBackdrop = "background_failure";
        // Copies of a described picture: a shop's small one, the lit one under the pointer, and one
        // that faces the other way.
        private static readonly string[] CopyEndings = { "_small", "_highlight" };
        private const string SpeakerFace = "icon_npc_";
        private const string FacingRight = "_right";
        private const string FacingLeft = "_left";
        private static readonly string[] LanguageEndings = { "_ch", "_tc" };

        private static Dictionary<string, string> _pictures;
        private static Dictionary<string, string> _moods;
        // Whether a picture has anything to say, by the game's name for it: asked several times a second.
        private static readonly Dictionary<string, bool> Known = new Dictionary<string, bool>();
        private static Type _spriteType;
        private static PropertyInfo _sprite, _visible, _depth, _panel, _color;
        private static FieldInfo _alpha, _panelField;
        private static PropertyInfo _panelDepth;

        // What one picture shows, e.g. "Vera, a green gorgon ... Angry." Empty when unknown.
        public static string Describe(string pictureName)
        {
            string mood;
            string text = Split(pictureName, out mood);
            return text.Length > 0 ? Join(text, Sentence(mood)) : text;
        }

        // The description without the expression, and the expression apart (null when the
        // picture isn't one of several expressions).
        internal static string Split(string pictureName, out string mood)
        {
            mood = null;
            string name = Clean(pictureName);
            if (name.Length == 0)
            {
                return string.Empty;
            }

            string text = Find(name);
            if (text.Length > 0)
            {
                return text;
            }

            Match layer = MoodLayer.Match(name);
            if (layer.Success)
            {
                mood = Mood(layer.Groups[2].Value);
                return string.Empty;
            }

            foreach (Regex form in new[] { FullMood, BenchMood, VersionInName })
            {
                Match m = form.Match(name);
                if (m.Success)
                {
                    text = Find(m.Groups[1].Value);
                    if (text.Length > 0)
                    {
                        mood = Mood(m.Groups[2].Value);
                        return text;
                    }
                }
            }

            return string.Empty;
        }

        // Several pictures drawn on top of each other, as one description. A character's
        // expression layer is said right after the character.
        public static string Describe(IList<string> pictureNames)
        {
            if (pictureNames.Count > 1 && Clean(pictureNames[0]) == FailureBackdrop)
            {
                var order = new List<string>(pictureNames);
                order.RemoveAt(0);
                order.Add(FailureBackdrop);
                pictureNames = order;
            }

            var parts = new List<string>();
            var owners = new List<string>();
            var moods = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            for (int i = 0; i < pictureNames.Count; i++)
            {
                string name = Clean(pictureNames[i]);
                string known = Find(name);
                Match mood = known.Length > 0 ? Match.Empty : MoodLayer.Match(name);
                if (mood.Success)
                {
                    moods[mood.Groups[1].Value] = Mood(mood.Groups[2].Value);
                    continue;
                }

                string text = Describe(name);
                if (text.Length > 0 && !parts.Contains(text))
                {
                    Match owner = OutfitLayer.Match(name);
                    parts.Add(text);
                    owners.Add(owner.Success ? owner.Groups[1].Value : string.Empty);
                }
            }

            var all = new StringBuilder();
            for (int i = 0; i < parts.Count; i++)
            {
                Append(all, parts[i]);
                string mood;
                if (owners[i].Length > 0 && moods.TryGetValue(owners[i], out mood))
                {
                    Append(all, Sentence(mood));
                    moods.Remove(owners[i]);
                }
            }

            foreach (string mood in moods.Values)
            {
                Append(all, Sentence(mood));
            }

            return all.ToString();
        }

        // Everything seen under root (or on the whole screen when root is null) that has a
        // description: the background first, then what stands in front of it from left to right.
        public static List<string> VisibleNames(GameObject root)
        {
            var found = new List<Seen>();
            if (!FindSpriteType())
            {
                return new List<string>();
            }

            UnityEngine.Object[] all = root == null
                ? UnityEngine.Object.FindObjectsOfType(_spriteType)
                : root.GetComponentsInChildren(_spriteType, false);
            foreach (UnityEngine.Object item in all)
            {
                var part = item as Behaviour;
                if (part == null || !part.isActiveAndEnabled)
                {
                    continue;
                }

                var sprite = _sprite.GetValue(part, null) as Sprite;
                if (sprite == null)
                {
                    continue;
                }

                string given = sprite.name;
                bool known;
                if (!Known.TryGetValue(given, out known))
                {
                    string clean = Clean(given);
                    known = Describe(clean).Length > 0 || MoodLayer.IsMatch(clean);
                    Known[given] = known;
                }

                if (!known || !IsSeen(part))
                {
                    continue;
                }

                string name = Clean(given);

                found.Add(new Seen
                {
                    Name = name,
                    Background = name.StartsWith("background", StringComparison.OrdinalIgnoreCase)
                        || name.StartsWith("bg", StringComparison.OrdinalIgnoreCase)
                        // Comic panels are laid down in reading order, not from left to right.
                        || name.StartsWith("comic_", StringComparison.OrdinalIgnoreCase),
                    Depth = Depth(part),
                    X = part.transform.position.x,
                });
            }

            found.Sort(Compare);
            var names = new List<string>();
            foreach (Seen s in found)
            {
                if (!names.Contains(s.Name))
                {
                    names.Add(s.Name);
                }
            }

            return names;
        }

        internal static bool IsMoodLayer(string name)
        {
            return MoodLayer.IsMatch(name);
        }

        // What the module says this screen shows, or empty.
        internal static string ScreenText()
        {
            if (ScreenSource != null)
            {
                try
                {
                    return ScreenSource() ?? string.Empty;
                }
                catch (Exception e)
                {
                    Hub.LogException("Picture description", e);
                }
            }

            return string.Empty;
        }

        // The i key.
        internal static void SpeakScreen()
        {
            string text = ScreenText();
            if (text.Length == 0)
            {
                List<string> names = VisibleNames(null);
                // The speaker's small face by the text says nothing new next to the whole character.
                names.RemoveAll(face => face.StartsWith(SpeakerFace, StringComparison.OrdinalIgnoreCase)
                    && names.Exists(n => n.StartsWith("npc_" + face.Substring(SpeakerFace.Length) + "_", StringComparison.OrdinalIgnoreCase)));
                if (Hub.Log != null)
                {
                    Hub.Log.LogDebug("Pictures on screen: " + string.Join(", ", names.ToArray()));
                }

                text = Describe(names);
            }

            Hub.Speak(text.Length > 0 ? text : "No picture to describe here.", true);
        }

        // The wording for one of the games' expression names; empty for a neutral face.
        public static string Mood(string gameName)
        {
            Load();
            string word = (gameName ?? string.Empty).ToLowerInvariant();
            string text;
            foreach (string form in MoodForms(word))
            {
                if (_moods.TryGetValue(form, out text))
                {
                    return text;
                }
            }

            return word.Replace('_', ' ');
        }

        private static IEnumerable<string> MoodForms(string word)
        {
            yield return word;
            string noDigits = word.TrimEnd('0', '1', '2', '3', '4', '5', '6', '7', '8', '9').TrimEnd('_');
            yield return noDigits;
            if (word.EndsWith("host"))
            {
                yield return word.Substring(0, word.Length - 4);
            }

            if (word.Length > 3 && (word.EndsWith("a") || word.EndsWith("b")))
            {
                yield return word.Substring(0, word.Length - 1);
            }
        }

        private static string Find(string name)
        {
            Load();
            string text;
            if (FirstSource != null)
            {
                text = FirstSource(name);
                if (!string.IsNullOrEmpty(text))
                {
                    return text;
                }
            }

            if (_pictures.TryGetValue(name, out text))
            {
                return text;
            }

            string original = name;
            foreach (string ending in CopyEndings)
            {
                original = WithoutEnding(original, ending);
            }

            if (_pictures.TryGetValue(original, out text))
            {
                return text;
            }

            string turned = WithoutEnding(original, FacingRight);
            return turned != original && _pictures.TryGetValue(turned + FacingLeft, out text) ? text : string.Empty;
        }

        private static string WithoutEnding(string name, string ending)
        {
            return name.EndsWith(ending, StringComparison.OrdinalIgnoreCase)
                ? name.Substring(0, name.Length - ending.Length)
                : name;
        }

        private static string Clean(string name)
        {
            if (string.IsNullOrEmpty(name))
            {
                return string.Empty;
            }

            string s = name.Replace("(Clone)", string.Empty).Trim();
            foreach (string ending in LanguageEndings)
            {
                if (s.EndsWith(ending, StringComparison.OrdinalIgnoreCase))
                {
                    s = s.Substring(0, s.Length - ending.Length);
                }
            }

            return s;
        }

        private static void Load()
        {
            if (_pictures != null)
            {
                return;
            }

            _pictures = ReadFile(Hub.GameFolder, "Pictures.txt");
            _moods = ReadFile(Hub.Folder, "Moods.txt");
            Hub.Log.LogInfo("Picture descriptions: " + _pictures.Count + ".");
        }

        // One "name = description" per line; # starts a comment.
        private static Dictionary<string, string> ReadFile(string folder, string file)
        {
            var map = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            try
            {
                string path = Path.Combine(folder, file);
                if (!File.Exists(path))
                {
                    return map;
                }

                foreach (string line in File.ReadAllLines(path, Encoding.UTF8))
                {
                    int split = line.IndexOf('=');
                    if (split > 0 && line[0] != '#')
                    {
                        map[line.Substring(0, split).Trim()] = line.Substring(split + 1).Trim();
                    }
                }
            }
            catch (Exception e)
            {
                Hub.LogException("Reading " + file, e);
            }

            return map;
        }

        internal static string Sentence(string words)
        {
            return string.IsNullOrEmpty(words) ? string.Empty : char.ToUpperInvariant(words[0]) + words.Substring(1) + ".";
        }

        private static string Join(string a, string b)
        {
            return b.Length == 0 ? a : a + " " + b;
        }

        private static void Append(StringBuilder all, string text)
        {
            if (text.Length > 0)
            {
                all.Append(all.Length > 0 ? " " : string.Empty).Append(text);
            }
        }

        private static bool FindSpriteType()
        {
            if (_spriteType != null)
            {
                return true;
            }

            foreach (Assembly a in AppDomain.CurrentDomain.GetAssemblies())
            {
                Type t = a.GetType(SpriteTypeName, false);
                if (t != null)
                {
                    _sprite = t.GetProperty("sprite2D");
                    _visible = t.GetProperty("isVisible");
                    _depth = t.GetProperty("depth");
                    _alpha = t.GetField("finalAlpha");
                    _panel = t.GetProperty("panel");
                    _panelField = t.GetField("panel");
                    _color = t.GetProperty("color");

                    if (_sprite != null)
                    {
                        _spriteType = t;
                        return true;
                    }
                }
            }

            return false;
        }

        private static bool IsSeen(Behaviour part)
        {
            if (_alpha != null && (float)_alpha.GetValue(part) < SeenAlpha)
            {
                return false;
            }

            if (_color != null && ((Color)_color.GetValue(part, null)).maxColorComponent < Silhouette)
            {
                return false;
            }

            return _visible == null || (bool)_visible.GetValue(part, null);
        }

        private static int Depth(Behaviour part)
        {
            int depth = _depth == null ? 0 : (int)_depth.GetValue(part, null);
            object panel = _panel != null ? _panel.GetValue(part, null) : _panelField != null ? _panelField.GetValue(part) : null;
            if (panel is UnityEngine.Object && (UnityEngine.Object)panel != null)
            {
                if (_panelDepth == null)
                {
                    _panelDepth = panel.GetType().GetProperty("depth");
                }

                if (_panelDepth != null)
                {
                    depth += (int)_panelDepth.GetValue(panel, null) * 1000;
                }
            }

            return depth;
        }

        private static int Compare(Seen a, Seen b)
        {
            if (a.Background != b.Background)
            {
                return a.Background ? -1 : 1;
            }

            return a.Background ? a.Depth.CompareTo(b.Depth) : a.X != b.X ? a.X.CompareTo(b.X) : a.Depth.CompareTo(b.Depth);
        }

        private struct Seen
        {
            public string Name;
            public bool Background;
            public int Depth;
            public float X;
        }
    }

    // Reads a picture that changes while it stays open, such as a gallery picture with
    // variations: all of it the first time, then only the layers that changed.
    public sealed class PictureReader
    {
        private List<string> _last = new List<string>();

        public string All(IList<string> names)
        {
            _last = new List<string>(names);
            return Pictures.Describe(names);
        }

        public string Changed(IList<string> names)
        {
            var known = new List<string>();
            string mood;
            foreach (string name in _last)
            {
                known.Add(Pictures.Split(name, out mood));
            }

            var fresh = new List<string>();
            foreach (string name in names)
            {
                if (_last.Contains(name))
                {
                    continue;
                }

                // The same character with another face: only the face is news.
                string text = Pictures.Split(name, out mood);
                if (mood != null && (text.Length == 0 || known.Contains(text)))
                {
                    text = Pictures.Sentence(mood.Length > 0 ? mood : "neutral expression");
                }
                else
                {
                    text = Pictures.Describe(name);
                }

                if (text.Length > 0 && !fresh.Contains(text))
                {
                    fresh.Add(text);
                }
            }

            _last = new List<string>(names);
            return string.Join(" ", fresh.ToArray());
        }
    }
}
