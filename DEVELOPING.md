# Monster Prom Hub: developer notes

One BepInEx 5 plugin (32-bit) for the four Monster Prom games. The hub itself is game-neutral; each game's own code is a module that the hub loads when it finds that game.

## Layout

| Path | What it is |
|---|---|
| `src/MonsterPromHub` | The hub, `MonsterPromHub.dll`: the BepInEx plugin, game detection, speech (Prism), the keys g, t, o, i and m, the picture descriptions (`Pictures.cs`) and when they are spoken (`PictureNarrator.cs`), the text-field check, the settings list, the update check, and the check for the old separate mods. |
| `src/Games/MonsterProm` | Monster Prom (base game, DLC, demo): `MonsterPromHub.MonsterProm.dll`. |
| `src/Games/MonsterCamp` | Monster Camp: `MonsterPromHub.MonsterCamp.dll`. Ran on MelonLoader before the hub. |
| `src/Games/MonsterRoadtrip` | Monster Roadtrip: `MonsterPromHub.MonsterRoadtrip.dll`. |
| `src/Games/MonsterCon` | Monster Con: `MonsterPromHub.MonsterCon.dll`. |
| `src/Games/MonsterCampDemo` | The Monster Camp demo. It's an older build, close to Monster Prom, so it uses the `MonsterProm` module's code with `CAMP_DEMO` defined. |
| `src/Games/MonsterRoadtripDemo` | The Monster Roadtrip demo: the `MonsterRoadtrip` module's code with `ROADTRIP_DEMO` defined. |
| `src/Games/MonsterConDemo` | The Monster Con demo: the `MonsterCon` module's code with `CON_DEMO` defined. |
| `src/Games/<Game>/data` | The module's text files, copied to `Games/<Game>/`. |
| `build/Games.props` | Where the four games and their demos are installed. |
| `build/Module.props` | Shared build settings for the modules. |
| `loadstone-packages`, `installer` | The Loadstone installer's package files and profile. |

The built mod (`bin/MonsterPromHub`, and `MonsterPromHub/` in the release zip) goes into `BepInEx\plugins`:

```
MonsterPromHub/
  MonsterPromHub.dll        the hub
  prism.dll                 speech
  Prism/                    Prism's license files
  Games/
    MonsterPromHub.<Game>.dll
    <Game>/...              that module's text files
```

## How it fits together

- BepInEx loads only `MonsterPromHub.dll` as a plugin. The modules don't contain BepInEx plugins, so BepInEx leaves them alone; the hub loads the one for the running game (by .exe name) with `Assembly.LoadFrom` and creates its `IHubModule`.
- The hub targets .NET 3.5 and uses only Unity APIs that exist from Unity 2017.4 (Monster Prom) to 2022.3 (Monster Con). Keys come straight from Windows (`GetAsyncKeyState`) and XInput, because Unity's `Input` class is in `UnityEngine.InputModule` in 2017 and `UnityEngine.InputLegacyModule` from 2019.
- Each module targets what its game's Mono runs, and compiles against its own game's `Assembly-CSharp.dll`. Monster Prom's old Mono can't `[DllImport]` `prism.dll`, so the hub binds Prism's exports with `GetProcAddress`; modules never touch Prism and call `Hub.Speak`.
- The Monster Camp, Roadtrip and Con demos have their own `Assembly-CSharp.dll`, so each has its own module, compiled from the full game's source files (linked in the demo's project) with a define for the few places where the demo differs. Files only a demo needs are in the demo's own folder. The Monster Prom demo runs the full `MonsterProm` module, which checks at runtime for what the demo lacks. A demo reads its full game's text files (`GameInfo.Files` in `HubPlugin.cs`).
- The hub runs on a hidden object of its own, because some of these games stop updating BepInEx's manager object. Monster Con's module also calls `Hub.Tick()` from a game patch; a second call in a frame does nothing.
- The hub's keys (g, t, o, i, m) were chosen because none of the four games binds them in normal play: checked against each game's direct `Input.GetKey` reads, its Unity input axes, and for Monster Roadtrip and Monster Con the Rewired keyboard and controller maps (dumped at runtime). The demos were checked the same way and don't use them either; the Roadtrip demo reads m only with its developer shortcuts on. The games use r (Roadtrip: Prank Dares), c (Camp, Roadtrip, Con: next subsection), e, q, z, f, h, Tab, 1-4 and w/a/s/d.
- A module's `IsPressed` adds the old keys where its game leaves them free (Monster Prom's r, e, c and left bumper; r in Camp and Con) and stick clicks the hub's XInput read can't see: Rewired pads by button name (`Hub.RewiredStickClick`) in Roadtrip and Con, and Unity buttons 8/9 (Xbox) or 10/11 (PlayStation) by pad name in Monster Prom and Camp. Unity's 8/9 on a PlayStation pad are Create and Options, and Options pauses Roadtrip and Con.
- `Pictures` (hub) turns the names of the sprites on screen into words. A module's `data/Pictures.txt` has one `name = description` line per sprite, and the hub's `Moods.txt` names expressions, so a character needs one line and not one per expression. `Pictures.ScreenSource` lets a module answer i itself (an open gallery picture, a sticker design) and `Pictures.FirstSource` is asked before `Pictures.txt`. `PictureReader.All` reads a whole layered picture, `PictureReader.Changed` only the layers that changed.
- Monster Prom's old Mono has no `System.Func` in its mscorlib, where the newer module looks for it, so public hub members that its module uses need their own delegate types. It also doesn't know the attribute the compiler puts on `yield` methods, so keep those out of Harmony patch classes: Harmony reads the attributes of every method in one.
- While a text field has focus (NGUI `UICamera.inputHasFocus`, or a focused Unity UI or TextMesh Pro input field), the hub ignores its letter keys and the module's `IsPressed`.
- While the settings list is open, the hub switches off Rewired's keyboard and joysticks and NGUI's `UICamera` keyboard and controller input by reflection (all four games use both), and puts them back when the list closes.

## Building

You need the .NET SDK (version 6 or later) and all four games and the Camp, Roadtrip and Con demos installed, because each module compiles against its own game's files. BepInEx's files come from Monster Prom's folder (`BepInExCore` in `build/Games.props`).

```
dotnet build MonsterPromHub.sln -c Release
```

If the games aren't in the default Steam folder, add `-p:SteamCommon="<steamapps\common folder>"`, or set `MonsterPromDir`, `MonsterCampDir`, `MonsterRoadtripDir`, `MonsterConDir`, `MonsterCampDemoDir`, `MonsterRoadtripDemoDir` or `MonsterConDemoDir` one by one. The built mod is in `bin\MonsterPromHub`.

To hear every spoken line in the log, set `LogLevels = All` under `[Logging.Disk]` in the game's `BepInEx\config\BepInEx.cfg`; lines then show as `Speak: ...`.

## Packaging and releasing

Build the release zip into `dist\MonsterPromHub.zip`:

```
powershell -ExecutionPolicy Bypass -File scripts\package-release.ps1
```

Add `-SteamCommon "<steamapps\common folder>"` if the games aren't in the default Steam folder.

To publish a release:

1. Update the version in `src/MonsterPromHub/Hub.cs`, `README.md`, `changes-latest.md` and `CHANGELOG.md`.
2. Build the zip.
3. Create a draft GitHub release with the zip attached:

   ```
   gh release create vX.Y.Z --draft --title "Monster Prom Hub X.Y.Z" --notes-file changes-latest.md dist\MonsterPromHub.zip
   ```

4. Run the **Release** workflow from the Actions tab with the same tag. It builds the installer, writes `loadstone-release.json` and attaches both to the draft, which stays a draft so it can be checked.
5. To publish, run the workflow again with **publish** ticked, or publish the draft on GitHub.

The installer's package files are in `loadstone-packages`, and its settings are in `installer\profile.json`. One game package, `monster-prom-games`, lists all four games and their demos as Steam apps, so the installer shows each copy you have, for example "Steam Monster Camp copy". The installer reads the package files straight from this repository, so changes to them reach players a few minutes after they're pushed.

The four old repositories' package files point at this repository's releases (`"source": "github:shaysters/monster-prom-hub"`), so their old installers install Monster Prom Hub. Those installers compare release versions with the old mods' versions (up to 1.1.4), which is why the hub started at 2.0.0.

## Checking a game update

When a game updates on Steam, decompile its new `Assembly-CSharp.dll` (ilspycmd), compare it with the previous one, and check the types, methods and fields the module patches or reads by name. Then rebuild that module.
