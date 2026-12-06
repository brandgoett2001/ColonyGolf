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
    }

    /// <summary>Reads golf terrain from the map. Vanilla water counts as a water hazard.</summary>
    public static class GolfTerrain
    {
        public static GolfLie LieAt(IntVec3 c, Map map)
        {
            if (map == null || !c.InBounds(map)) return GolfLie.Plain;
            TerrainDef t = map.terrainGrid.TerrainAt(c);
            if (t == null) return GolfLie.Plain;
            if (t == GolfDefOf.ColonyGolf_TeeBox) return GolfLie.TeeBox;
            if (GolfFairwayStriper.IsFairway(t)) return GolfLie.Fairway;
            if (t == GolfDefOf.ColonyGolf_Rough) return GolfLie.Rough;
            if (t == GolfDefOf.ColonyGolf_PuttingGreen) return GolfLie.Green;
            if (t == GolfDefOf.ColonyGolf_Bunker) return GolfLie.Bunker;
            if (t == GolfDefOf.ColonyGolf_WaterHazard || t.IsWater) return GolfLie.Water;
            return GolfLie.Plain;
        }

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
