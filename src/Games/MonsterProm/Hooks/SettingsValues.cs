using UnityEngine;

namespace MonsterPromAccessibility.Hooks
{
    // The title screen's settings are pairs of arrow buttons around a value: a word such as
    // "FULLSCREEN", or a volume bar. The value is read with each arrow, and again after a press.
    internal static class SettingsValues
    {
        private const float ReadDelay = 0.15f;

        private static Transform _pressed;
        private static float _readAt;

        // The current value of the setting this button changes, or nothing for any other button.
        internal static string Read(Transform button)
        {
            string name = button.name;
            string parent = button.parent == null ? null : button.parent.name;
            // The window's size, shown only in windowed mode.
            bool windowSize = parent == "WindowedSettings" && name.StartsWith("ChangeWindowedSettings");
            if (parent != "SettingsButtons" && !windowSize) return string.Empty;

            if (name.StartsWith("Music")) return PlayerPrefs.GetInt("MusicVolume", 10) + " of 10";
            if (name.StartsWith("Sfx")) return PlayerPrefs.GetInt("SfxVolume", 10) + " of 10";

            string label = windowSize ? "WindowedSettingsLabel"
                : name.EndsWith("VoiceLabel") ? "VoiceEnabledLabel"
                : name.StartsWith("ChangeWindowMode") ? "WindowModeSettingLabel"
                : name.StartsWith("ChangeDisplay") ? "DisplaySettingLabel"
                : name.StartsWith("ChangeBlur") ? "BlurSettingLabel"
                : name.StartsWith("ChangeLanguage") ? "LanguageSettingLabel"
                : null;
            Transform value = label == null ? null : button.parent.Find(label);
            UILabel text = value == null ? null : value.GetComponent<UILabel>();
            return text == null ? string.Empty : EventHooks.StripNguiMarkup(text.text);
        }

        // Reads the new value once the game has changed it. False if the button is no setting.
        internal static bool Pressed(Transform button)
        {
            if (string.IsNullOrEmpty(Read(button))) return false;

            _pressed = button;
            _readAt = Time.unscaledTime + ReadDelay;
            return true;
        }

        // Called every frame from RepeatKeyListener.Update.
        internal static void Tick()
        {
            if (_pressed == null || Time.unscaledTime < _readAt) return;

            string value = Read(_pressed);
            _pressed = null;
            Plugin.Speech?.Speak(value);
        }
    }
}
