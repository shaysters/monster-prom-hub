using System.Text;
using MonsterPromAccessibility.Speech;
using NGameConstants;
using UnityEngine;

namespace MonsterPromAccessibility.Hooks
{
    // The demo has no online play, so OnlineCodeHooks can't load there. Calls go through
    // here: the first failed load switches online-code reading off instead of breaking
    // the caller every frame.
    internal static class OnlineCode
    {
        private static bool _missing;

        internal static void Tick()
        {
            if (_missing) return;
            try { TickCore(); }
            catch (System.TypeLoadException) { _missing = true; }
        }

        internal static void SpeakCurrentCode()
        {
            if (!_missing)
            {
                try { SpeakCore(); return; }
                catch (System.TypeLoadException) { _missing = true; }
            }

            Plugin.Speech?.Speak("The demo has no online play.");
        }

        [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.NoInlining)]
        private static void TickCore()
        {
#if !CAMP_DEMO
            OnlineCodeHooks.Tick();
#endif
        }


        [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.NoInlining)]
        private static void SpeakCore()
        {
#if CAMP_DEMO
            Plugin.Speech?.Speak("The demo has no online play.");
#else
            OnlineCodeHooks.SpeakCurrentCode();
#endif
        }
    }

    // Injected as a MonoBehaviour on the hub's object.
    //
    // Monster Prom Hub handles g (repeat), t (stats), o (online code), m and the stick clicks.
    // This game also keeps its old keys: r and the left bumper repeat, e reads stats, c reads
    // the online code (see IsPressed). Monster Prom uses none of them itself.
    // Speech speed moved from F4 / F5 to the hub's settings list (m).
    //
    // Controller cold-start fix (main menu only):
    //     NGUI requires selectedObject to be non-null before controller navigation
    //     works. The main menu scene sets no default selection, so pressing a
    //     direction or button with a controller does nothing until the player first
    //     presses a keyboard key. We detect any controller input while selectedObject
    //     is null and force-select the first available UIKeyNavigation target, giving
    //     the controller an entry point without requiring a keyboard press.
    public class RepeatKeyListener : MonoBehaviour
    {
        private SpeechRouter _speech;
        private bool _axisWasNeutral = true;

        public void Initialize(SpeechRouter speech)
        {
            _speech = speech;
        }

        internal static RepeatKeyListener Instance;

        private void Awake()
        {
            Instance = this;
        }

        private void Update()
        {
            if (_speech == null) return;
            if (MonsterPromHub.Hub.SettingsOpen) return;

            OnlineCode.Tick();
            SettingsValues.Tick();

            if (UICamera.current == null) return;

            // Controller cold-start fix.
            // Only runs when nothing is selected AND a controller is connected.
            if (UICamera.selectedObject == null
                && InputManager.Instance != null
                && InputManager.Instance.GetNumberOfConnectedControllers() > 0
                && AnyControllerInputThisFrame())
            {
                if (UIKeyNavigation.list != null && UIKeyNavigation.list.size > 0)
                {
                    UICamera.selectedObject = UIKeyNavigation.list[0].gameObject;
                }
            }
        }

        internal void SpeakCurrentStats()
        {
            if (_speech == null) return;
            if (GameManager.Instance == null || StatsManager.Instance == null)
            {
                _speech.Speak("Stats not available.");
                return;
            }

            EPlayerColor color = GameManager.Instance.CurrentPlayerColor;
            string name = GameManager.Instance.GetPlayerNameByColor(color);
            if (string.IsNullOrEmpty(name)) name = color.ToString();

            var sb = new StringBuilder(name);
            sb.Append(" — ");

            EStat[] stats = { EStat.Smarts, EStat.Boldness, EStat.Creativity,
                              EStat.Charm, EStat.Fun, EStat.Money };

            for (int i = 0; i < stats.Length; i++)
            {
                if (i > 0) sb.Append(", ");
                int val = StatsManager.Instance.GetStatInt(color, stats[i]);
                sb.Append($"{stats[i]} {val}");
            }
            sb.Append(".");

            _speech.Speak(sb.ToString());
        }

        internal void RepeatLast()
        {
            _speech?.RepeatLast();
        }

        // The keys this game kept from before Monster Prom Hub, plus Unity's view of the stick
        // clicks (which also catches controllers that aren't XInput pads).
        internal static bool IsPressed(MonsterPromHub.HubAction action)
        {
            switch (action)
            {
                // The hub reads g, t, o and m. Monster Prom keeps its old keys, which the game
                // doesn't use: r and the left bumper repeat, e reads stats, c the online code.
                case MonsterPromHub.HubAction.Repeat:
                    return Input.GetKeyDown(KeyCode.R) || Input.GetKeyDown(KeyCode.JoystickButton4) || PadSticks.Pressed(false);
                case MonsterPromHub.HubAction.Stats:
                    return Input.GetKeyDown(KeyCode.E) || PadSticks.Pressed(true);
                case MonsterPromHub.HubAction.OnlineCode:
                    return Input.GetKeyDown(KeyCode.C);
                default:
                    return false;
            }
        }

        // Returns true on the first frame any controller button (0-9) is pressed,
        // or when a stick/d-pad axis first crosses the movement threshold.
        // Threshold of 0.7 avoids false triggers from stick drift.
        private bool AnyControllerInputThisFrame()
        {
            for (int i = 0; i <= 9; i++)
            {
                if (Input.GetKeyDown((KeyCode)((int)KeyCode.JoystickButton0 + i)))
                {
                    _axisWasNeutral = true;
                    return true;
                }
            }

            float h = Input.GetAxisRaw("Horizontal");
            float v = Input.GetAxisRaw("Vertical");
            bool axisActive = Mathf.Abs(h) > 0.7f || Mathf.Abs(v) > 0.7f;
            bool firstPush  = axisActive && _axisWasNeutral;
            _axisWasNeutral = !axisActive;
            return firstPush;
        }
    }
}
