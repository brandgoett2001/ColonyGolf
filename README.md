# Colony Golf

![Colony Golf](ColonyGolf/About/Preview.png)

A [RimWorld](https://rimworldgame.com/) mod by **Krab Shack Games**. Your colonists deserve a round of golf.

**[Get it on the Steam Workshop](https://steamcommunity.com/sharedfiles/filedetails/?id=3851581486)**

Works with RimWorld **1.6** and **1.7**. No other mods or DLC are required, and it is safe to add to an existing save.

## Features

- **Build a course.** Place tees and holes from Architect > Golf, then paint tee boxes, fairways, rough, putting greens, bunkers, and water hazards. Every shot is played from where the ball actually lies. Number up to nine holes and your colonists will play a full round.
- **Golf level and XP.** Every colonist has a golf level from 0 to 20 that grows as they play. This is the mod's own progression, not a new vanilla skill, so it stays compatible with other mods.
- **Feel and aim matter.** Manipulation drives distance and putting (a pawn needs enough Manipulation to play). Sight drives aim.
- **Visiting golfers.** Now and then, golfers from a friendly or neutral faction walk in to play your course. They can borrow clubs from a golf bag rack, and when they leave they pay a silver green fee and you gain goodwill. Better courses bring them more often.
- **Challenge matches.** Send your best golfer to challenge a visitor for bragging rights.
- **Scorecard.** Follow live visitor rounds and past tournaments on a hole-by-hole scorecard.
- **Settings.** Turn visiting golfers off, or tune how often they visit and how much they pay, under Options > Mod settings > Colony Golf.

The full mod also includes golf club sets, carts, tournaments and seasonal majors, weather and wind, a clubhouse, course pieces, and plenty of on-course personality. See [CHANGELOG.md](CHANGELOG.md) for the complete history.

## Install

The easiest way to play is the [Steam Workshop page](https://steamcommunity.com/sharedfiles/filedetails/?id=3851581486). To install from this repository, copy the `ColonyGolf` folder into RimWorld's `Mods` folder, then enable **Colony Golf** in the Mods menu.

## Build from source

You need the [.NET SDK 10](https://dotnet.microsoft.com/download). From `src/ColonyGolf`:

```bash
dotnet build -c Release
```

That builds both assemblies:

- RimWorld 1.6 (`net472`) → `ColonyGolf/1.6/Assemblies/ColonyGolf.dll`
- RimWorld 1.7 (`net10.0`) → `ColonyGolf/1.7/Assemblies/ColonyGolf.dll`

Release assemblies are already included, so you can install the `ColonyGolf` folder without building first. After a build, `python3 tools_validate.py` from the repo root runs offline checks (XML, def references, textures, and types in the DLLs).

## Source layout

- `ColonyGolf/` — the installable mod (About, Defs, Textures, Sounds, and versioned Assemblies)
- `src/ColonyGolf/` — C# source
- `art/` — scripts that regenerate textures, preview art, and sound effects
- `tools/` and `tools_validate.py` — talk-line generation, a Python shot-model sandbox, and the validator
- `workshop/description_steam.txt` — the Steam Workshop description (BBCode)

## Credits

Made by **Krab Shack Games**.

Sound effects are original and dedicated to the public domain under [CC0](ColonyGolf/LICENSE-Sounds.txt). Logo type uses Fraunces and Josefin Sans (SIL Open Font License 1.1) in the preview art only; those fonts are not shipped in the mod.

This project was built with help from AI tools.

## Rights

Colony Golf is © Krab Shack Games. All rights reserved, except for the sound effects noted above.
