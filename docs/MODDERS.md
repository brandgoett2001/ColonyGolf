# Colony Golf: golf surfaces for other mods (v1.2)

Colony Golf decides how a ball plays from the **lie** of the cell it lands on, rolls through or comes to rest on: plain ground, tee box, fairway, rough, putting green, bunker, water hazard, and (new in v1.2) **lost ball**.

By default the lie comes from Colony Golf's own painted golf terrain, and vanilla water (`TerrainDef.IsWater`) counts as a water hazard. With the `ColonyGolf.GolfSurfaceExtension` mod extension, any mod or XML patch can mark **any TerrainDef or ThingDef** as a golf surface. Your patch mod doesn't need to reference Colony Golf's assembly to do this, and there is no load order to set (see Compatibility).

## Values

| `<surface>` | What happens to the ball |
| --- | --- |
| `Fairway` | Plays like a fairway: full distance, rolls out. |
| `Rough` | Plays like rough: shorter, less accurate. |
| `Bunker` | Plays like a bunker: no roll, hard to get out. |
| `Water` | Water hazard: **+1 penalty stroke**, ball dropped near where it went in (not nearer the cup). |
| `LostBall` | Lost ball: **+1 penalty stroke**, and the next stroke is played from where this stroke was played (stroke and distance, Rules of Golf 18.2). No drop near the spot. |

A lost-ball surface is for things that swallow a ball: tar pits, lava, deep mud, pits. Water-style drops would put the ball right next to them again.

## Priority

Ground, in this order:

1. **Colony Golf's own painted golf terrain** (tee box, fairway and its stripes, rough, putting green, bunker, water hazard). A patch on one of our terrains can't change it.
2. **`GolfSurfaceExtension` on the terrain.**
3. **Vanilla water** (`TerrainDef.IsWater`).
4. **Plain ground.**

Then, if a **spawned thing** in the cell has a `GolfSurfaceExtension` on its def, that thing's surface replaces the ground lie, because the ball is lying on top of the thing. If several things in the cell have the extension, the most severe wins: lost ball > water > bunker > rough > fairway.

Only the thing list of the cells a shot actually lands on, rolls through or rests on is checked, so this costs nothing on maps without the extension.

Things and plants are otherwise only obstacles (trees and hedges can knock a ball down in flight). The extension is what turns a thing into a surface.

## Example: a tar pit as a lost ball (illustration only)

Medieval Overhaul has tar pits. This patch is an illustration: **replace the defName with the one from the mod you want to support**. Colony Golf does not reference or require Medieval Overhaul.

Put this in your own patch mod, for example `Patches/GolfSurfaces.xml`:

```xml
<?xml version="1.0" encoding="utf-8"?>
<Patch>
  <!-- Illustration only. Change the defName to the ThingDef you want to mark. -->
  <Operation Class="PatchOperationAddModExtension">
    <xpath>Defs/ThingDef[defName="DankPyon_TarPit"]</xpath>
    <value>
      <li Class="ColonyGolf.GolfSurfaceExtension">
        <surface>LostBall</surface>
      </li>
    </value>
  </Operation>
</Patch>
```

For a terrain, use `Defs/TerrainDef[...]` in the xpath instead.

To mark several defs at once, widen the xpath, for example `Defs/ThingDef[defName="A" or defName="B"]`.

If the def is not loaded, `PatchOperationAddModExtension` logs a vanilla patch warning and does nothing. Colony Golf itself never needs the patch.

## Putting it straight in a def

If you are the author of the def, add the extension directly:

```xml
<ThingDef>
  <defName>MyMod_TarPit</defName>
  <!-- ... -->
  <modExtensions>
    <li Class="ColonyGolf.GolfSurfaceExtension">
      <surface>LostBall</surface>
    </li>
  </modExtensions>
</ThingDef>
```

An unknown `<surface>` value is reported by the game as an XML error when the def loads.

## Compatibility

- No Harmony, no dependency, no load order. The extension class lives in Colony Golf's assembly, and the game resolves `Class="ColonyGolf.GolfSurfaceExtension"` when it loads defs.
- If Colony Golf is not installed, a patch that adds this extension will fail to find the class. Make Colony Golf a soft requirement of your patch (for example with `PatchOperationFindMod`), or ship the patch in a small compatibility mod.
- Saved games are not affected: nothing new is saved. The lie is read from the map when a shot is played.
