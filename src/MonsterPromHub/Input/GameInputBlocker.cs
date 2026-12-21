using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;

namespace MonsterPromHub.Input
{
    // While the hub's settings list is open, the game shouldn't move its own menus with the
    // same arrow keys. All four games read keyboard and controllers through Rewired and drive
    // their menus with NGUI's UICamera, so both are switched off by reflection (their names are
    // the same in every game) and put back exactly as they were when the list closes.
    internal static class GameInputBlocker
    {
        private static readonly List<KeyValuePair<object, bool>> RewiredControllers = new List<KeyValuePair<object, bool>>();
        private static readonly List<object[]> UiCameras = new List<object[]>();
        private static bool _blocked;

        internal static bool Blocked { get { return _blocked; } }

        internal static void Block()
        {
            if (_blocked)
            {
                return;
            }

            _blocked = true;
            try
            {
                BlockRewired();
            }
            catch (Exception e)
            {
                Hub.Log.LogWarning("Couldn't pause Rewired input: " + e.Message);
            }

            try
            {
                BlockUiCameras();
            }
            catch (Exception e)
            {
                Hub.Log.LogWarning("Couldn't pause NGUI input: " + e.Message);
            }
        }

        internal static void Unblock()
        {
            if (!_blocked)
            {
                return;
            }

            _blocked = false;
            foreach (var pair in RewiredControllers)
            {
                SetBool(pair.Key, "enabled", pair.Value);
            }

            RewiredControllers.Clear();

            foreach (var entry in UiCameras)
            {
                SetField(entry[0], "useKeyboard", (bool)entry[1]);
                SetField(entry[0], "useController", (bool)entry[2]);
            }

            UiCameras.Clear();
        }

        private static void BlockRewired()
        {
            Type reInput = AccessTools.TypeByName("Rewired.ReInput");
            if (reInput == null)
            {
                return;
            }

            PropertyInfo isReady = reInput.GetProperty("isReady", BindingFlags.Public | BindingFlags.Static);
            if (isReady == null || !(isReady.GetValue(null, null) is bool ready) || !ready)
            {
                return;
            }

            object controllers = reInput.GetProperty("controllers", BindingFlags.Public | BindingFlags.Static)?.GetValue(null, null);
            if (controllers == null)
            {
                return;
            }

            object keyboard = controllers.GetType().GetProperty("Keyboard", BindingFlags.Public | BindingFlags.Instance)?.GetValue(controllers, null);
            Disable(keyboard);

            var joysticks = controllers.GetType().GetProperty("Joysticks", BindingFlags.Public | BindingFlags.Instance)?.GetValue(controllers, null) as IEnumerable;
            if (joysticks != null)
            {
                foreach (object joystick in joysticks)
                {
                    Disable(joystick);
                }
            }
        }

        private static void Disable(object controller)
        {
            if (controller == null)
            {
                return;
            }

            PropertyInfo enabled = controller.GetType().GetProperty("enabled", BindingFlags.Public | BindingFlags.Instance);
            if (enabled == null || !enabled.CanWrite)
            {
                return;
            }

            bool was = (bool)enabled.GetValue(controller, null);
            RewiredControllers.Add(new KeyValuePair<object, bool>(controller, was));
            enabled.SetValue(controller, false, null);
        }

        private static void BlockUiCameras()
        {
            Type uiCamera = AccessTools.TypeByName("UICamera");
            if (uiCamera == null)
            {
                return;
            }

            // UICamera.list is NGUI's BetterList<UICamera>: a buffer array plus a size.
            object list = uiCamera.GetField("list", BindingFlags.Public | BindingFlags.Static)?.GetValue(null);
            if (list == null)
            {
                return;
            }

            var buffer = list.GetType().GetField("buffer")?.GetValue(list) as Array;
            object sizeObject = list.GetType().GetField("size")?.GetValue(list);
            int size = sizeObject is int n ? n : 0;
            if (buffer == null)
            {
                return;
            }

            for (int i = 0; i < size && i < buffer.Length; i++)
            {
                object camera = buffer.GetValue(i);
                if (camera == null)
                {
                    continue;
                }

                bool keyboard = GetField(camera, "useKeyboard");
                bool controller = GetField(camera, "useController");
                UiCameras.Add(new object[] { camera, keyboard, controller });
                SetField(camera, "useKeyboard", false);
                SetField(camera, "useController", false);
            }
        }

        private static bool GetField(object target, string name)
        {
            FieldInfo field = target.GetType().GetField(name, BindingFlags.Public | BindingFlags.Instance);
            return field != null && field.GetValue(target) is bool value && value;
        }

        private static void SetField(object target, string name, bool value)
        {
            try
            {
                if (target is UnityEngine.Object unityObject && unityObject == null)
                {
                    return;
                }

                target.GetType().GetField(name, BindingFlags.Public | BindingFlags.Instance)?.SetValue(target, value);
            }
            catch
            {
            }
        }

        private static void SetBool(object target, string property, bool value)
        {
            try
            {
                target.GetType().GetProperty(property, BindingFlags.Public | BindingFlags.Instance)?.SetValue(target, value, null);
            }
            catch
            {
            }
        }
    }
}
