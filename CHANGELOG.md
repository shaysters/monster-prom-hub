# Changelog

All notable changes to Monster Prom Hub. Newest first.

## Installer update, 2026-12-28

- The installer now finds the game by itself from any store: Steam, the itch app, Epic, GOG, the Xbox app and others, and copies unpacked in Downloads, Desktop, Documents or a folder called Games. If the installer you have doesn't offer to update itself, download it once more; from then on it always asks. The mod itself hasn't changed.

## 2.3.0

Pictures are now described by themselves while you play, so you rarely need the i key.

### Added

- All games and demos: new places, characters, endings and story pictures are described when they appear, after the game's own words. Each is described once per playthrough.
- All games and demos: characters' expressions are read when they change, for example "Zoe: laughing."
- All games and demos: items, places, characters and quiz pictures are described when you move to them, as the gallery pictures already were.
- A setting to turn off the descriptions while playing, or only the expressions. Press m and go to "Picture descriptions while playing". i still works when they're off.
- About 650 new picture descriptions, including the title screens, the opening scenes, Monster Con's comics, Monster Roadtrip's destinations and passengers, the shops, and the maps of Monster Prom and Monster Con.

### Changed

- If the game's next line cuts off a description right away, the description is said again after that line.
- i no longer describes the speaker twice when their small face is next to the text.

## 2.2.0

All four Monster Prom games and their demos now have picture descriptions, and the Sticker Studio in Monster Roadtrip is accessible.

### Added

- Picture descriptions in all four games and their demos: gallery pictures, endings, Polaroids, comics, credits, concept art and fan art, characters and their expressions, backgrounds, items and drinks.
- i describes the pictures on screen now, in all four games and their demos. With a gallery picture open, it describes that picture.
- The galleries of Monster Prom, Monster Camp and Monster Con say what each picture shows, whether it's new or locked, and how many are unlocked on the page. The event checklists and statistics are read too.
- Monster Roadtrip: the Sticker Studio is accessible. Backgrounds and stickers are described, and moving, turning, resizing and layering say where each sticker ends up. Saved designs keep their description.
- The descriptions are in text files that can be edited or translated.

### Changed

- Opening a picture reads its full description, and the variation button says only what changed.
- Monster Roadtrip: the trinkets in the gallery have new descriptions. The old ones described the wrong pictures.

### Fixed

- Monster Roadtrip: moving between pictures in the gallery was silent.
- Monster Roadtrip: a picture's description is no longer cut off by "Close" when it opens.

## 2.1.0

The demos of Monster Camp, Monster Roadtrip and Monster Con now work with Monster Prom Hub, as the Monster Prom demo already did.

### Added

- The Monster Camp, Monster Roadtrip and Monster Con demos: every screen is read, from the title to the end of the demo, with the same keys as the full games. The installer finds them too.
- In the demos, the Online and Gallery buttons on the title screen read the notice the game shows for them, such as "Online. Online mode will be available on the game's release!"
- Monster Con demo: the slideshow pictures in the middle of the demo are described.
- Monster Prom: the title screen's settings read their value with each arrow and after each change, such as "8 of 10" for the music volume.
- Monster Roadtrip: stops on the map read the resources you can gain or lose there. Actions read their sign, such as "Guess which resource you'll gain and which you'll lose." Places at a pitstop have names, and say who is there or who has taken them.

### Changed

- Monster Prom: the customisation screen says "Name" and "Pronouns" before each value, and the player count screen asks its question.
- Monster Roadtrip and Monster Con: characters are called by their proper names, and the narrator is always "Narrator".
- Monster Con: places on the map are called by the name on their sign, such as "Hotel & outdoors".

### Fixed

- Monster Prom: typing a name with the on-screen letters no longer sets off the mod's letter keys, and each letter you type is spoken.
- Monster Prom demo: the button to get the full game can be reached with the arrow keys, to the right of Settings.
- Monster Con: the first answer is read as soon as the choices open, without having to move off it and back.
- Monster Con: if a game update changes one screen, the mod keeps reading all the others.
- Monster Roadtrip: a focused item that the mod had missed is read again.
- Monster Roadtrip demo: the arrow keys and the D-pad keep working after an event at a pitstop.

## 2.0.0

The four Monster Prom mods are now one mod, Monster Prom Hub. Everything each of them read is still read. The version number carries on from the four mods' 1.x versions, so their installers see Monster Prom Hub as an update.

### Added

- One mod for Monster Prom (with its DLC and the demo), Monster Camp, Monster Roadtrip and Monster Con. It works out which game it's in.
- One installer that finds every Monster Prom game you have and installs, updates or removes the mod in each.
- The same keys in all four games: g repeats, t reads stats, o reads the online code and m opens the settings. The left and right stick clicks repeat and read stats on a controller. None of the four games uses these keys.
- While you're typing in a name or other text field, the mod's letter keys just type.
- The stick clicks work on PlayStation controllers too, including the DualSense.
- A settings list, opened with m: speech output, Windows speech speed, and whether to announce updates. The game's controls are paused while it's open.
- Monster Con: works with the December 2026 update (the Hololive plotline).

### Changed

- Monster Camp now runs on BepInEx, like the other three games, instead of MelonLoader. The installer removes MelonLoader and the old Monster Camp mod.
- The online code moved from c to o, because Monster Camp, Monster Roadtrip and Monster Con use c for the next subsection. Monster Prom still accepts c.
- Repeat is g in every game. r still repeats in Monster Prom, Monster Camp and Monster Con, but not in Monster Roadtrip, where the game uses r for Prank Dares.
- Monster Prom: stats are on t as in the other games, and e still works. The left bumper still repeats.
- Monster Prom: speech output and speed moved from the settings file and F4 and F5 to the settings list. Your old settings are carried over.
- Monster Roadtrip and Monster Con: stick clicks no longer read Options on a PlayStation controller as a stick click, which also paused the game.
- The installer removes the four old mods, so the old and new mods never talk over each other. If an old mod is still there, Monster Prom Hub says so and stays quiet.

### Earlier versions

The history of the four separate mods is in their own repositories:

- [Monster Prom Accessibility](https://github.com/shaysters/MonsterProm-Accessibility-Mod/blob/main/CHANGELOG.md) (last version 1.1.4)
- [Monster Camp Accessibility](https://github.com/shaysters/monster-camp-accessibility-mod/blob/main/CHANGELOG.md) (last version 1.0.1)
- [Monster Roadtrip Accessibility](https://github.com/shaysters/monster-roadtrip-accessibility-mod/blob/master/CHANGELOG.md) (last version 1.0.2)
- [Monster Con Accessibility](https://github.com/shaysters/Monster-Con-Accessibility/blob/main/CHANGELOG.md) (last version 1.1.4)
