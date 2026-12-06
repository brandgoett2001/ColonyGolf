using System.Collections.Generic;
using UnityEngine;
using Verse;

namespace ColonyGolf
{
    /// <summary>
    /// Keeps fairway mowing stripes running along each hole. Terrain textures
    /// can't rotate per cell, so the fairway comes in four variants (stripes
    /// north-south, east-west, and two diagonals). Players only ever paint the
    /// plain "fairway"; this component swaps each fairway cell to the variant
    /// that matches the nearest tee-to-hole line. Fairway that isn't near any
    /// hole goes back to the plain north-south version.
    ///
    /// It works through the map a slice at a time (a full pass about every
    /// 20 seconds at normal speed), and does a full pass right away when a
    /// tee is built, removed or relinked. Uses only vanilla terrain calls, so it
    /// behaves the same on 1.6 and 1.7. Nothing is saved: the stripes live in
    /// the terrain itself.
    /// </summary>
    public class GolfFairwayStriper : MapComponent
    {
        /// <summary>Fairway farther than this from every tee-to-hole line keeps plain stripes.</summary>
        public const float MaxDistance = 40f;

        private const int TickInterval = 60;
        private const int Slices = 20;

        private int nextIndex;
        private bool dirty = true;

        public GolfFairwayStriper(Map map) : base(map) { }

        public static GolfFairwayStriper For(Map map) => map?.GetComponent<GolfFairwayStriper>();

        /// <summary>Restripe the whole map on the next tick (tees changed).</summary>
        public void MarkDirty() => dirty = true;

        public static bool IsFairway(TerrainDef t) =>
            t != null && (t == GolfDefOf.ColonyGolf_Fairway || t == GolfDefOf.ColonyGolf_Fairway_H
                || t == GolfDefOf.ColonyGolf_Fairway_D1 || t == GolfDefOf.ColonyGolf_Fairway_D2);

        public override void MapComponentTick()
        {
            if (Find.TickManager.TicksGame % TickInterval != 0) return;
            int total = map.cellIndices.NumGridCells;
            if (total <= 0) return;

            List<(Vector2 a, Vector2 b)> holes = null;
            if (dirty)
            {
                dirty = false;
                holes = Segments();
                Process(0, total, holes);
                nextIndex = 0;
                return;
            }

            int count = (total + Slices - 1) / Slices;
            int end = Mathf.Min(total, nextIndex + count);
            holes = Segments();
            Process(nextIndex, end, holes);
            nextIndex = end >= total ? 0 : end;
        }

        private List<(Vector2 a, Vector2 b)> Segments()
        {
            var list = new List<(Vector2, Vector2)>();
            foreach (Thing t in map.listerThings.ThingsOfDef(GolfDefOf.ColonyGolf_GolfTee))
            {
                if (!(t is Building_GolfTee tee) || !tee.Spawned) continue;
                if (tee.LinkedHole == null) continue;
                // One segment per leg, so doglegs stripe along each leg.
                List<IntVec3> cells = tee.PathCells();
                for (int i = 0; i + 1 < cells.Count; i++)
                    list.Add((new Vector2(cells[i].x, cells[i].z), new Vector2(cells[i + 1].x, cells[i + 1].z)));
            }
            return list;
        }

        private void Process(int start, int end, List<(Vector2 a, Vector2 b)> holes)
        {
            TerrainGrid grid = map.terrainGrid;
            for (int i = start; i < end; i++)
            {
                TerrainDef current = grid.TopTerrainAt(i);
                if (!IsFairway(current)) continue;
                IntVec3 c = map.cellIndices.IndexToCell(i);
                TerrainDef want = VariantFor(c, holes);
                if (want != null && want != current) grid.SetTerrain(c, want);
            }
        }

        /// <summary>The fairway variant whose stripes follow the nearest hole.</summary>
        public static TerrainDef VariantFor(IntVec3 c, List<(Vector2 a, Vector2 b)> holes)
        {
            Vector2 p = new Vector2(c.x, c.z);
            float best = MaxDistance * MaxDistance;
            Vector2 dir = Vector2.zero;
            foreach ((Vector2 a, Vector2 b) in holes)
            {
                Vector2 ab = b - a;
                float len2 = ab.sqrMagnitude;
                if (len2 < 0.01f) continue;
                float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / len2);
                float d2 = (a + ab * t - p).sqrMagnitude;
                if (d2 < best)
                {
                    best = d2;
                    dir = ab;
                }
            }
            return VariantForDirection(dir);
        }

        public static TerrainDef VariantForDirection(Vector2 dir)
        {
            if (dir == Vector2.zero) return GolfDefOf.ColonyGolf_Fairway; // no hole nearby: plain stripes
            float ax = Mathf.Abs(dir.x), az = Mathf.Abs(dir.y);
            // Within about 22.5 degrees of an axis: straight stripes. Otherwise diagonal.
            if (ax > az * 2.414f) return GolfDefOf.ColonyGolf_Fairway_H;
            if (az > ax * 2.414f) return GolfDefOf.ColonyGolf_Fairway;
            // Same signs: the hole runs SW-NE ("/"), otherwise NW-SE ("\").
            return (dir.x > 0) == (dir.y > 0) ? GolfDefOf.ColonyGolf_Fairway_D1 : GolfDefOf.ColonyGolf_Fairway_D2;
        }
    }
}
