using System.Collections.Generic;
using Verse;

namespace ColonyGolf
{
    /// <summary>What the ball is sitting on. Decides how the next shot plays.</summary>
    public enum GolfLie
    {
        Plain,    // any unpainted ground: works fine, just nothing special
        TeeBox,
        Fairway,
        Rough,
        Green,
        Bunker,
        Water,
        LostBall, // v1.2: a GolfSurfaceExtension "lost ball" (terrain or thing): penalty, replay from the previous spot
    }

    /// <summary>
    /// Reads the golf lie of a cell. v1.2 priority:
    ///   1. Colony Golf's own painted golf terrain,
    ///   2. a GolfSurfaceExtension on the terrain,
    ///   3. vanilla water (TerrainDef.IsWater),
    ///   4. plain ground,
    /// and then a spawned thing in the cell with a GolfSurfaceExtension replaces that
    /// ground lie (the ball lies on top of the thing).
    /// </summary>
    public static class GolfTerrain
    {
        public static GolfLie LieAt(IntVec3 c, Map map)
        {
            if (map == null || !c.InBounds(map)) return GolfLie.Plain;
            if (TryThingSurface(c, map, out GolfLie thingLie)) return thingLie;
            return GroundLieAt(c, map);
        }

        /// <summary>The lie of the ground itself, ignoring things standing on it.</summary>
        public static GolfLie GroundLieAt(IntVec3 c, Map map)
        {
            if (map == null || !c.InBounds(map)) return GolfLie.Plain;
            TerrainDef t = map.terrainGrid?.TerrainAt(c);
            if (t == null) return GolfLie.Plain;

            // 1. Our own painted golf terrain always wins, so a patch on one of our terrains can't change it.
            if (t == GolfDefOf.ColonyGolf_TeeBox) return GolfLie.TeeBox;
            if (GolfFairwayStriper.IsFairway(t)) return GolfLie.Fairway;
            if (t == GolfDefOf.ColonyGolf_Rough) return GolfLie.Rough;
            if (t == GolfDefOf.ColonyGolf_PuttingGreen) return GolfLie.Green;
            if (t == GolfDefOf.ColonyGolf_Bunker) return GolfLie.Bunker;
            if (t == GolfDefOf.ColonyGolf_WaterHazard) return GolfLie.Water;

            // 2. Another mod's extension on this terrain.
            if (TryExtensionLie(t, out GolfLie extLie)) return extLie;

            // 3. Vanilla water.
            if (t.IsWater) return GolfLie.Water;

            // 4. Plain ground.
            return GolfLie.Plain;
        }

        /// <summary>
        /// A spawned thing in this cell whose def has a GolfSurfaceExtension. With several,
        /// the most severe wins: lost ball, water, bunker, rough, fairway.
        /// Only the cell's own thing list is read, so this stays cheap.
        /// </summary>
        public static bool TryThingSurface(IntVec3 c, Map map, out GolfLie lie)
        {
            lie = GolfLie.Plain;
            if (map?.thingGrid == null || !c.InBounds(map)) return false;
            List<Thing> things = c.GetThingList(map);
            if (things == null) return false;
            bool found = false;
            int best = -1;
            for (int i = 0; i < things.Count; i++)
            {
                Thing t = things[i];
                if (t == null || t.def == null || t.Destroyed || !t.Spawned) continue;
                if (!TryExtensionLie(t.def, out GolfLie candidate)) continue;
                int severity = Severity(candidate);
                if (severity > best)
                {
                    best = severity;
                    lie = candidate;
                    found = true;
                }
            }
            return found;
        }

        private static bool TryExtensionLie(Def def, out GolfLie lie)
        {
            lie = GolfLie.Plain;
            GolfSurfaceExtension ext = def?.GetModExtension<GolfSurfaceExtension>();
            if (ext == null) return false;
            switch (ext.surface)
            {
                case GolfSurface.Fairway: lie = GolfLie.Fairway; return true;
                case GolfSurface.Rough: lie = GolfLie.Rough; return true;
                case GolfSurface.Bunker: lie = GolfLie.Bunker; return true;
                case GolfSurface.Water: lie = GolfLie.Water; return true;
                case GolfSurface.LostBall: lie = GolfLie.LostBall; return true;
                default: return false; // unknown value: ignore it (ConfigErrors reports it)
            }
        }

        private static int Severity(GolfLie lie)
        {
            switch (lie)
            {
                case GolfLie.LostBall: return 4;
                case GolfLie.Water: return 3;
                case GolfLie.Bunker: return 2;
                case GolfLie.Rough: return 1;
                case GolfLie.Fairway: return 0;
                default: return -1;
            }
        }

        /// <summary>Water and lost-ball cells: a ball can't be dropped or played from there.</summary>
        public static bool IsHazard(GolfLie lie) => lie == GolfLie.Water || lie == GolfLie.LostBall;

        public static string LieLabel(GolfLie lie)
        {
            switch (lie)
            {
                case GolfLie.TeeBox: return "tee box";
                case GolfLie.Fairway: return "fairway";
                case GolfLie.Rough: return "rough";
                case GolfLie.Green: return "green";
                case GolfLie.Bunker: return "bunker";
                case GolfLie.Water: return "water";
                case GolfLie.LostBall: return "lost ball";
                default: return "ground";
            }
        }

        /// <summary>How much of the area around a cup is painted putting green (0 to 1).</summary>
        public static float GreenCoverage(IntVec3 cup, Map map, float radius = 2.9f)
        {
            int total = 0, green = 0;
            foreach (IntVec3 c in GenRadial.RadialCellsAround(cup, radius, true))
            {
                if (!c.InBounds(map)) continue;
                total++;
                if (LieAt(c, map) == GolfLie.Green) green++;
            }
            return total == 0 ? 0f : green / (float)total;
        }

        /// <summary>
        /// Greens, tee boxes, bunkers and water hazards are kept clear of snow so
        /// they stay readable in winter. Fairways and rough still hold snow (and
        /// can be cleared by hand with the vanilla snow-clearing designation).
        /// </summary>
        public static bool KeepsSnowOff(TerrainDef t) =>
            t == GolfDefOf.ColonyGolf_TeeBox
            || t == GolfDefOf.ColonyGolf_PuttingGreen
            || t == GolfDefOf.ColonyGolf_Bunker
            || t == GolfDefOf.ColonyGolf_WaterHazard;

        /// <summary>Removes leftover snow from open golf surfaces (safe to call often; no-ops if there's no snow).</summary>
        public static void ClearSnowFromOpenSurfaces(Map map)
        {
            if (map?.snowGrid == null) return;
            SnowGrid snow = map.snowGrid;
            if (snow.TotalDepth <= 0f) return;
            foreach (IntVec3 c in CellRect.WholeMap(map))
            {
                if (KeepsSnowOff(map.terrainGrid.TerrainAt(c)) && snow.GetDepth(c) > 0f)
                    snow.SetDepth(c, 0f);
            }
        }
    }
}
