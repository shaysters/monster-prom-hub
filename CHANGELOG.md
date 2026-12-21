# Changelog

All notable changes to Monster Prom Hub. Newest first.

## Unreleased

### Added

- Picture descriptions in all four games: gallery pictures, endings, Polaroids, comics, credits, concept art and fan art, characters and their expressions, backgrounds, items and drinks.
- i describes the pictures on screen now, in all four games. With a gallery picture open, it describes that picture.
- The galleries of Monster Prom, Monster Camp and Monster Con say what each picture shows, whether it's new or locked, and how many are unlocked on the page. The event checklists and statistics are read too.
- Monster Roadtrip: the Sticker Studio is accessible. Backgrounds and stickers are described, and moving, turning, resizing and layering say where each sticker ends up. Saved designs keep their description.
- The descriptions are in text files that can be edited or translated.

### Changed

- Opening a picture reads its full description, and the variation button says only what changed.
- Monster Roadtrip: the trinkets in the gallery have new descriptions. The old ones described the wrong pictures.

### Fixed

- Monster Roadtrip: moving between pictures in the gallery was silent.
- Monster Roadtrip: a picture's description is no longer cut off by "Close" when it opens.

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
