using UnityEngine;

namespace MonsterPromHub
{
    // The hub's keys that do something in every game.
    public enum HubAction
    {
        Repeat,
        Stats,
        OnlineCode,
        Pictures,
    }

    // One game's part of the mod: everything that reads that game's own screens. The hub loads
    // the one that matches the running game from Games\MonsterPromHub.<Game>.dll and creates it
    // with its parameterless constructor.
    public interface IHubModule
    {
        // Install patches and add components to host, a hidden object that lives as long as the game.
        void Initialize(GameObject host);

        // Called once a frame, after the hub's own keys.
        void Tick();

        // r, or left stick click: say the last line again, by this game's rules.
        void Repeat();

        // t, or right stick click.
        void SpeakStats();

        // c: read the online lobby code again.
        void SpeakOnlineCode();

        // Extra keys or buttons this game keeps for an action, e.g. Roadtrip's g for Repeat.
        // The hub already handles g, t, o, i, m and XInput stick clicks.
        bool IsPressed(HubAction action);

        void Shutdown();
    }
}
