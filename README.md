# Monster Prom Hub

Monster Prom Hub is one mod that makes all four Monster Prom games by Beautiful Glitch playable with a screen reader: Monster Prom (with its DLC), Monster Prom 2: Monster Camp, Monster Prom 3: Monster Roadtrip and Monster Prom 4: Monster Con, plus the demo of each. It works out which game it's in, and the main keys are the same in all four.

It reads menus, dialogue and choices, stats and their changes, turns, shops, tables and campfire seats, the online code when you host a match, and much more in each game. It also describes the pictures as you play: places, characters and their expressions, endings, items and drinks, and everything in the galleries. It works with NVDA, JAWS and other Windows screen readers, and falls back to Windows' built-in voices if no screen reader is running. If your screen reader has a braille display connected, everything the mod reads goes to braille too.

Monster Prom Hub replaces the four separate mods: Monster Prom Accessibility, Monster Camp Accessibility, Monster Roadtrip Accessibility and Monster Con Accessibility.

Monster Prom Hub is an unofficial, fan-made mod. It isn't affiliated with, endorsed by or supported by Beautiful Glitch.

- Join the Discord to chat, get help or report problems: <https://discord.gg/KNDXhztGGK>
- Support shaysters on Patreon: <https://patreon.com/ShayMods626>

Version 2.3.0. See [CHANGELOG.md](CHANGELOG.md) for what has changed.

## Requirements

- Windows 10 or later, and one or more of the games for Windows, from Steam or GOG:
  - Monster Prom: [Steam](https://store.steampowered.com/app/743450/Monster_Prom/), [GOG](https://www.gog.com/game/monster_prom)
  - Monster Prom 2: Monster Camp: [Steam](https://store.steampowered.com/app/1140270/Monster_Prom_2_Monster_Camp/), [GOG](https://www.gog.com/en/game/monster_prom_2_monster_camp)
  - Monster Prom 3: Monster Roadtrip: [Steam](https://store.steampowered.com/app/1665190/Monster_Prom_3_Monster_Roadtrip/), [GOG](https://www.gog.com/en/game/monster_prom_3_monster_roadtrip)
  - Monster Prom 4: Monster Con: [Steam](https://store.steampowered.com/app/2869860/Monster_Prom_4_Monster_Con/), [GOG](https://www.gog.com/en/game/monster_prom_4_monster_con)
  - Or the demo of any of them, from Steam.
- A screen reader such as NVDA or JAWS (optional; without one, the mod uses Windows' built-in speech).

The mod has been tested with the Steam versions. It doesn't need Steam to run, so the GOG and DRM-free versions should work too, but they haven't been tested yet.

## Installing

1. Close the games if they're running.
2. Download **MonsterPromHubInstaller.exe** from the [latest release](https://github.com/shaysters/monster-prom-hub/releases/latest). It needs 64-bit Windows 10 or later.
3. Run it. Windows SmartScreen may warn that the app is unrecognized, because the installer is not code-signed. Choose **More info**, then **Run anyway**.
4. The installer finds the Monster Prom games by itself, from Steam, GOG, Epic, the itch app, the Xbox app or another store, and also if you unpacked them in your Downloads, Desktop or Documents folder or in a folder called Games. It lists each one, for example "Steam Monster Camp copy". For a game it didn't find, choose "Another folder" and use the Browse button to pick the folder that contains the game's .exe file.
5. Pick a game and choose **Install**. Do this for each game you want the mod in. The installer adds BepInEx if it's missing, then the mod, and removes the old separate Monster Prom mods if they're there.
6. Start your screen reader, then start the game. You'll hear "Monster Prom Hub loaded."

### Updating and uninstalling

Keep the installer. Run it again to update to the newest version, repair the mod, or uninstall it, one game at a time. Close the game first. The installer says on its first page when an update is available, and the mod tells you too, once the title menu has been read.

### Installing by hand

1. Download BepInEx 5 for 32-bit Windows, [BepInEx_win_x86_5.4.23.5.zip](https://github.com/BepInEx/BepInEx/releases/download/v5.4.23.5/BepInEx_win_x86_5.4.23.5.zip). The games are 32-bit, so the x64 package won't work.
2. Extract it into the game folder, the one that contains the game's .exe file. The game folder should then contain `winhttp.dll` and a `BepInEx` folder. On a default Steam install the game folders are:

   ```
   C:\Program Files (x86)\Steam\steamapps\common\Monster Prom
   C:\Program Files (x86)\Steam\steamapps\common\Monster Prom 2 - Monster Camp
   C:\Program Files (x86)\Steam\steamapps\common\Monster Prom 3 - Monster Roadtrip
   C:\Program Files (x86)\Steam\steamapps\common\Monster Prom 4 - Monster Con
   C:\Program Files (x86)\Steam\steamapps\common\Monster Prom Demo
   C:\Program Files (x86)\Steam\steamapps\common\Monster Camp Demo
   C:\Program Files (x86)\Steam\steamapps\common\Monster Roadtrip Demo
   C:\Program Files (x86)\Steam\steamapps\common\Monster Prom 4 - Monster Con - Demo
   ```

   In Steam you can also right-click the game, choose **Manage**, then **Browse local files**. For GOG or DRM-free copies, use the folder you installed the game to.
3. Start the game once so BepInEx can set itself up, then close it.
4. Download **MonsterPromHub.zip** from the [latest release](https://github.com/shaysters/monster-prom-hub/releases/latest) and extract it into `BepInEx\plugins` in the game folder. That folder should then contain a `MonsterPromHub` folder. The same zip works in all four games and their demos.
5. Start your screen reader, then start the game. You'll hear "Monster Prom Hub loaded."

To uninstall a manual install, delete the `MonsterPromHub` folder from `BepInEx\plugins`. To remove BepInEx too, delete the `BepInEx` folder, `winhttp.dll`, `doorstop_config.ini`, `.doorstop_version` and `changelog.txt` from the game folder.

### Moving from the old Monster Prom mods

The installer removes the old mods for you: Monster Prom Accessibility, Monster Roadtrip Accessibility, Monster Con Accessibility, and Monster Camp Accessibility together with MelonLoader, which Monster Camp used before. Monster Camp now runs on BepInEx like the other three games. Your old installers keep working too: they now install Monster Prom Hub.

If you hear "The old accessibility mod for this game is still installed", Monster Prom Hub has found one of the old mods and is staying quiet so the two don't talk over each other. Run the Monster Prom Hub installer again for that game, or delete the old mod's file by hand:

- Monster Prom: `BepInEx\plugins\MonsterPromAccessibility.dll`
- Monster Camp: `Mods\GameMod.dll`, and `version.dll` in the game folder to turn MelonLoader off
- Monster Roadtrip: `BepInEx\plugins\RoadtripAccessibilityMod.dll`
- Monster Con: `BepInEx\plugins\MonsterConAccessibilityMod.dll`

If you used the old Monster Prom mod's settings file, your speech output and speed are carried over.

## Keys

g, t, o, i and m work the same in all four games and their demos. None of them uses these keys, so they never trigger something in the game as well. Some games keep the keys their old mod used, where the game doesn't use them itself. Where a key has no controller button, the Controller column says "None".

| Keyboard | Controller | Where | What it does |
|---|---|---|---|
| g | Left stick click | All games | Repeat the last thing the mod said. In Monster Roadtrip it repeats the last line of dialogue. |
| t | Right stick click | All games | Read the current player's stats. |
| o | None | All games | In an online lobby, read the online code again. |
| i | None | All games | Describe the pictures on screen now, or hear them again: the place, and who is there and how they look. With a gallery picture open, it describes that picture. In Monster Roadtrip's Sticker Studio, it describes your whole design. |
| m | None | All games | Open or close the mod's settings. |
| r | Left bumper | Monster Prom | Repeat the last thing the mod said. |
| e | None | Monster Prom | Read the current player's stats. |
| c | None | Monster Prom | Read the online code again. |
| r | None | Monster Camp, Monster Con | Repeat the last thing the mod said. |
| e | X or left bumper | Monster Roadtrip | The destination guide (a game key; the mod reads what it shows). |
| Hold q | Hold right trigger | Monster Roadtrip | Your Prank Dollarz (a game key; the mod reads what it shows). |
| r | Y or right bumper | Monster Roadtrip | Your current Prank Dares (a game key; the mod reads what it shows). On a controller, move through them with the right stick. |

Notes:

- While you're typing in a text field, such as a name or pronouns, these letters just type and the mod ignores them.
- The stick clicks work on Xbox and PlayStation controllers, including the DualSense, with or without Steam Input.
- Monster Roadtrip has no extra keys: the game itself uses r and c. Monster Camp and Monster Con use c themselves, so the online code moved to o in every game.
- The games' own navigation, confirm and back controls work as normal. In Monster Camp:
  - Arrow keys: move through most menus.
  - Enter: confirm.
  - Escape: go back.
- In Monster Prom, on a controller, press Square on PlayStation or X on Xbox on the main menu to start using the menus. The game needs this; it isn't caused by the mod.
- When you host an online match, the online code is read digit by digit.
- Tables and campfire spots say who is sitting there and how many seats are free, for example "Table 2: Vera, Liam, Shopkeeper. 1 seat free."
- Stat changes are read as they happen, for example "Blue Charm plus 3."
- Pictures are described by themselves, after the game's own words. A new place or character is described the first time you see it in a playthrough, and characters' expressions are read when they change, for example "Zoe: laughing." Items, places and characters you can choose are described when you move to them. The mod's settings can turn this down or off.
- In the galleries, each picture is described when you move to it, and again in full when you open it. If a picture has variations, the variation button says only what changed.
- In Monster Roadtrip, some gallery pictures are unlocked in the Meta-Shop.
- In Monster Con, the schedule screen reads a short summary of the current and next stop.

### The Sticker Studio in Monster Roadtrip

The Sticker Studio is on the title menu. You pick a background and a shape, then put stickers on it and save the result as a picture. The mod describes each background and sticker, and says where a sticker is, how big it is, how it's turned, and which stickers it covers or sits behind.

These are the game's own keys, apart from i:

| Keyboard | What it does |
|---|---|
| Up and down arrows | Move through the tools: Move, Rotate, Scale, Front, Back, Mirror and Delete. Right arrow goes to Add Sticker, and from there to Done. |
| Enter | Use the tool. In Move, Rotate or Scale, keep the change. |
| Arrow keys | In Move, move the sticker. In Rotate and Scale, turn it or change its size. |
| Hold right shift | Bigger steps. |
| Hold left shift | Smaller steps. |
| Escape | In Move, Rotate or Scale, undo the change. |
| Tab | Go to the next sticker. Right shift and Tab goes to the previous one. |
| i | Describe the whole design, from the back to the front. |

When you save a design, the mod also saves its description as a text file with the same name, next to the picture in `UserData\StickerCreations` in the game folder. My Designs reads it back later.

## Settings

Press **m** in any of the games to open the mod's settings.

- Up and Down: move through the list.
- Left, Right, Enter or Space: change a setting.
- Home and End: jump to the first and last setting.
- g or r: repeat the current one.
- Escape or m: close the list.

On a controller:

- D-pad: move through the list.
- A: change a setting.
- Left stick click: repeat the current one.
- B: close the list.

The game's own controls are paused while the list is open. Settings are saved by themselves, and each game keeps its own.

- **Speech output**: Automatic (the default) uses your screen reader if one is running, otherwise Windows speech. You can also pick one, such as NVDA, JAWS, SAPI or OneCore. Outputs that can't start right now, like a screen reader that isn't running, are skipped.
- **Windows speech speed**: from -10 to 10, with 0 as the default. This only changes Windows speech, not your screen reader's speed.
- **Picture descriptions while playing**: on, with expressions (the default); on, without expressions; or off. When it's off, i still describes the pictures. The galleries and the Sticker Studio are always described.
- **Announce updates** (on by default): when a newer version of the mod is out, say so on the title screen. When it's off, the mod doesn't check for updates at all.

## Changing what the mod says

These files are plain text, so you can edit or translate them. They're in `BepInEx\plugins\MonsterPromHub\Games` in the game folder:

- `MonsterProm\Pictures.txt`, `MonsterCamp\Pictures.txt`, `MonsterRoadtrip\Pictures.txt` and `MonsterCon\Pictures.txt`: the picture descriptions. Each line is the picture's name in the game, ` = `, and the description.
- `Moods.txt`, one folder up, in `MonsterPromHub`: the words for the characters' expressions, shared by all four games.
- `MonsterRoadtrip\GalleryDescriptions.txt`: more of Monster Roadtrip's gallery picture descriptions.
- `MonsterRoadtrip\Localization\English.txt`: many of the phrases the mod adds in Monster Roadtrip.
- `MonsterCamp\Localization\English.lang`: the phrases the mod adds in Monster Camp. To translate them, copy it to `<Language>.lang` in the same folder; each line is `key=value`. Monster Camp's own text follows the game's language.

## Known limitations

- All games: the picture descriptions were written by AI and may not be completely accurate. If one is wrong, please report it. Pictures from Monster Prom's player-made mods have no descriptions.
- Monster Con: the schedule screen only has the short summary above. Pepper markers on date choices are only shown as pictures, so the mod can't read them yet. The in-game manual text included with the mod was written by AI and may not be completely accurate.
- Demos: the demos have no online play, no gallery and no Sticker Studio.

## Troubleshooting

BepInEx keeps a log in each game's folder:

```
BepInEx\LogOutput.log
```

It shows whether the mod loaded, which game it found and which speech output it chose. If something goes wrong, include the log when you report it.

- **No speech at all:** make sure BepInEx is installed and that the `MonsterPromHub` folder is in `BepInEx\plugins`, with `MonsterPromHub.dll`, `prism.dll` and the `Games` folder inside it. Running the installer again and choosing Repair fixes most problems.
- **"The old accessibility mod for this game is still installed":** see [Moving from the old Monster Prom mods](#moving-from-the-old-monster-prom-mods).
- **Windows speech talks instead of your screen reader:** start your screen reader before the game. If you start it after, restart the game, or pick your screen reader under Speech output in the settings (m).
- **Speech stops when you switch windows:** this is on purpose. The mod goes quiet while the game isn't the active window.

To report a problem or suggest something, open an issue on the [GitHub page](https://github.com/shaysters/monster-prom-hub/issues).

## Credits

This mod was developed by [Shaysters](https://github.com/shaysters), with code written by Codex (OpenAI) and Claude (Anthropic).

The picture descriptions in all the games and demos, and the manual text for Monster Roadtrip and Monster Con, were made by AI. The Monster Roadtrip manual was edited by Misty Rayburn.

The installer is built with [Loadstone](https://github.com/bradjrenshaw/loadstone) by [Bradley Renshaw](https://github.com/bradjrenshaw).

Speech is provided by [Prism](https://github.com/ethindp/prism) by Ethin Probst, under the MPL-2.0 license. Its license files are in the `Prism` folder.

Monster Prom, Monster Camp, Monster Roadtrip and Monster Con are made by Beautiful Glitch. The games, and their names, characters, art and text, belong to Beautiful Glitch and their other rights holders. This mod isn't affiliated with, endorsed by or supported by Beautiful Glitch.

The mod doesn't include any of the games' code or files, and you need your own copy of a game or its demo to use it. It does include some wording from the games' manuals and pictures. The games only show that text as images, so it's there only to let a screen reader read it. The mod's MIT license covers the mod's own code, not the games' text.

## For developers

Build and release instructions, and how the mod works, are in [DEVELOPING.md](https://github.com/shaysters/monster-prom-hub/blob/main/DEVELOPING.md).
