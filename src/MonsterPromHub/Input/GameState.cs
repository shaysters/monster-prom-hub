using System;
using System.Collections;
using System.Reflection;
using UnityEngine;

namespace MonsterPromHub.Input
{
    // What the hub needs to know from the game, read by reflection so the hub builds once for
    // all four games: whether a text field is taking typing, and the stick clicks of pads that
    // Rewired (Monster Roadtrip, Monster Con) sees but XInput doesn't, such as a DualSense.
    internal static class GameState
    {
        private const float RetrySeconds = 2f;

        private static float _nextLookup;
        private static PropertyInfo _nguiInputHasFocus;
        private static FieldInfo _nguiInputHasFocusField;
        private static FieldInfo _letterScreen;
        private static FieldInfo _letterScreenIsForMatchIds;
        private static FieldInfo _modLetterScreen;
        private static PropertyInfo _eventSystemCurrent;
        private static PropertyInfo _eventSystemSelected;
        private static Type _uguiInputField;
        private static Type _tmpInputField;
        private static PropertyInfo _rewiredReady;
        private static PropertyInfo _rewiredControllers;
        private static bool _allFound;
        private static bool _logged;

        private static int _stickFrame = -1;
        private static bool _leftStick, _rightStick;

        // True while the player is typing into a name, pronoun or other text field, when a
        // letter key has to type its letter and nothing else.
        internal static bool TextEntryActive()
        {
            Lookup();
            try
            {
                if (_nguiInputHasFocus != null && (bool)_nguiInputHasFocus.GetValue(null, null))
                {
                    return true;
                }

                if (_nguiInputHasFocusField != null && (bool)_nguiInputHasFocusField.GetValue(null))
                {
                    return true;
                }

                // Monster Prom's on-screen letters take typing with no text field focused. The
                // one for match IDs only takes numbers, so the hub's keys keep working there.
                if (IsShown(_letterScreen, _letterScreenIsForMatchIds) || IsShown(_modLetterScreen, null))
                {
                    return true;
                }

                if (_eventSystemCurrent != null)
                {
                    object system = _eventSystemCurrent.GetValue(null, null);
                    GameObject selected = system == null ? null : _eventSystemSelected.GetValue(system, null) as GameObject;
                    if (selected != null && (IsFocused(selected, _uguiInputField) || IsFocused(selected, _tmpInputField)))
                    {
                        return true;
                    }
                }
            }
            catch (Exception)
            {
                // A text field the hub can't read is treated as not typing.
            }

            return false;
        }

        private static bool IsShown(FieldInfo instance, FieldInfo except)
        {
            Component screen = instance == null ? null : instance.GetValue(null) as Component;
            return screen != null && screen.gameObject.activeInHierarchy
                && (except == null || !(bool)except.GetValue(screen));
        }

        // A stick click pressed this frame on any pad Rewired knows, found by the button's name,
        // because each kind of pad numbers its buttons differently.
        internal static bool RewiredStickClick(bool right)
        {
            if (_stickFrame != Time.frameCount)
            {
                _stickFrame = Time.frameCount;
                ReadRewiredSticks();
            }

            return right ? _rightStick : _leftStick;
        }

        private static void ReadRewiredSticks()
        {
            _leftStick = _rightStick = false;
            Lookup();
            if (_rewiredControllers == null)
            {
                return;
            }

            try
            {
                if (_rewiredReady != null && !(bool)_rewiredReady.GetValue(null, null))
                {
                    return;
                }

                object helper = _rewiredControllers.GetValue(null, null);
                IEnumerable joysticks = helper?.GetType().GetProperty("Joysticks")?.GetValue(helper, null) as IEnumerable;
                if (joysticks == null)
                {
                    return;
                }

                foreach (object joystick in joysticks)
                {
                    Type type = joystick.GetType();
                    IEnumerable buttons = type.GetProperty("ButtonElementIdentifiers")?.GetValue(joystick, null) as IEnumerable;
                    MethodInfo down = type.GetMethod("GetButtonDownById", new[] { typeof(int) });
                    if (buttons == null || down == null)
                    {
                        continue;
                    }

                    foreach (object button in buttons)
                    {
                        Type bt = button.GetType();
                        string name = bt.GetProperty("name")?.GetValue(button, null) as string;
                        int side = StickSide(name);
                        if (side == 0)
                        {
                            continue;
                        }

                        int id = (int)bt.GetProperty("id").GetValue(button, null);
                        if ((bool)down.Invoke(joystick, new object[] { id }))
                        {
                            if (side < 0) _leftStick = true; else _rightStick = true;
                        }
                    }
                }
            }
            catch (Exception)
            {
                // Rewired not ready or a pad without these buttons: no stick clicks this frame.
            }
        }

        // -1 for the left stick's click, 1 for the right stick's, 0 for any other button.
        private static int StickSide(string name)
        {
            if (string.IsNullOrEmpty(name))
            {
                return 0;
            }

            string n = name.Trim().ToLowerInvariant();
            if (n == "l3" || (n.Contains("left stick") && (n.Contains("button") || n.Contains("click") || n.Contains("press"))))
            {
                return -1;
            }

            if (n == "r3" || (n.Contains("right stick") && (n.Contains("button") || n.Contains("click") || n.Contains("press"))))
            {
                return 1;
            }

            return 0;
        }

        private static string Found(bool found)
        {
            return found ? "found" : "not found";
        }

        private static bool IsFocused(GameObject selected, Type fieldType)
        {
            if (fieldType == null)
            {
                return false;
            }

            Component field = selected.GetComponent(fieldType);
            if (field == null)
            {
                return false;
            }

            PropertyInfo focused = fieldType.GetProperty("isFocused");
            return focused != null && (bool)focused.GetValue(field, null);
        }

        // The game's assemblies load as it starts, so keep looking until everything is found.
        private static void Lookup()
        {
            if (_allFound || Time.realtimeSinceStartup < _nextLookup)
            {
                return;
            }

            _nextLookup = Time.realtimeSinceStartup + RetrySeconds;
            foreach (Assembly assembly in AppDomain.CurrentDomain.GetAssemblies())
            {
                if (_nguiInputHasFocus == null && _nguiInputHasFocusField == null)
                {
                    Type camera = assembly.GetType("UICamera", false);
                    if (camera != null)
                    {
                        _nguiInputHasFocus = camera.GetProperty("inputHasFocus", BindingFlags.Public | BindingFlags.Static);
                        _nguiInputHasFocusField = _nguiInputHasFocus == null ? camera.GetField("inputHasFocus", BindingFlags.Public | BindingFlags.Static) : null;
                        Type letters = assembly.GetType("VirtualKeyboardManager", false);
                        _letterScreen = letters?.GetField("Instance", BindingFlags.Public | BindingFlags.Static);
                        _letterScreenIsForMatchIds = letters?.GetField("IsOnlineMatchKeyboard");
                        _modLetterScreen = assembly.GetType("ModVirtualKeyboard", false)?.GetField("Instance", BindingFlags.Public | BindingFlags.Static);
                    }
                }

                if (_eventSystemCurrent == null)
                {
                    Type system = assembly.GetType("UnityEngine.EventSystems.EventSystem", false);
                    if (system != null)
                    {
                        _eventSystemCurrent = system.GetProperty("current", BindingFlags.Public | BindingFlags.Static);
                        _eventSystemSelected = system.GetProperty("currentSelectedGameObject");
                    }
                }

                if (_uguiInputField == null)
                {
                    _uguiInputField = assembly.GetType("UnityEngine.UI.InputField", false);
                }

                if (_tmpInputField == null)
                {
                    _tmpInputField = assembly.GetType("TMPro.TMP_InputField", false);
                }

                if (_rewiredControllers == null)
                {
                    Type reInput = assembly.GetType("Rewired.ReInput", false);
                    if (reInput != null)
                    {
                        _rewiredReady = reInput.GetProperty("isReady", BindingFlags.Public | BindingFlags.Static);
                        _rewiredControllers = reInput.GetProperty("controllers", BindingFlags.Public | BindingFlags.Static);
                    }
                }
            }

            _allFound = (_nguiInputHasFocus != null || _nguiInputHasFocusField != null)
                && _eventSystemCurrent != null && _uguiInputField != null && _rewiredControllers != null;

            if (!_logged && (_allFound || Time.realtimeSinceStartup > 15f))
            {
                _logged = true;
                Hub.Log.LogInfo("Game input: NGUI text fields " + Found(_nguiInputHasFocus != null || _nguiInputHasFocusField != null)
                    + ", Unity UI text fields " + Found(_eventSystemCurrent != null && _uguiInputField != null)
                    + ", Rewired " + Found(_rewiredControllers != null) + ".");
            }
        }
    }
}
