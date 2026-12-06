using RimWorld;
using UnityEngine;
using Verse;

namespace ColonyGolf
{
    /// <summary>
    /// Trees and hedges between the golfer and the target. A ball only clips them
    /// while it is low: just after the strike and as it comes down to land. Mature
    /// trees can also catch a ball in their canopy mid-flight. Each obstacle cell
    /// along the flight is checked once and the first hit wins.
    /// </summary>
    public static class GolfObstacles
    {
        /// <summary>Fraction of the flight right after the strike where the ball is still low.</summary>
        public const float LowStart = 0.15f;
        /// <summary>Fraction of the flight before landing where the ball is low again.</summary>
        public const float LowEnd = 0.20f;
        /// <summary>Tree counts as mature (full canopy) from this growth on.</summary>
        public const float MatureGrowth = 0.7f;

        public const float MatureTreeLow = 0.40f;
        public const float MatureTreeCanopy = 0.10f;
        public const float YoungTreeLow = 0.25f;
        public const float HedgeLow = 0.35f;

        /// <summary>A golfer considers aiming this far left or right (degrees) to go around trees.</summary>
        public static readonly float[] AimOffsets = { 0f, -6f, 6f, -12f, 12f, -18f, 18f };
        /// <summary>Cost of aiming off line, per degree, in the same units as clip risk.</summary>
        public const float AimOffsetCost = 1f / 60f;

        public static Thing ObstacleAt(IntVec3 c, Map map)
        {
            if (map == null || !c.InBounds(map)) return null;
            Building ed = c.GetEdifice(map);
            if (ed != null && GolfFoliage.IsShrubDef(ed.def)) return ed;
            Plant p = c.GetPlant(map);
            if (p == null || p.def.plant == null) return null;
            if (p.def.plant.IsTree || GolfFoliage.IsShrubDef(p.def)) return p;
            return null;
        }

        /// <summary>Chance this obstacle stops the ball at flight fraction f (0 = strike, 1 = landing).</summary>
        public static float ClipChance(Thing obstacle, float f)
        {
            bool low = f <= LowStart || f >= 1f - LowEnd;
            if (obstacle is Plant plant && plant.def.plant != null && plant.def.plant.IsTree)
            {
                bool mature = plant.Growth >= MatureGrowth;
                if (low) return mature ? MatureTreeLow : YoungTreeLow;
                return mature ? MatureTreeCanopy : 0f;
            }
            // Vanilla bushes / brambles, and leftover v0.7 hedge buildings: low shots only.
            return low ? HedgeLow : 0f;
        }

        private delegate bool CellVisitor(IntVec3 cell, Thing obstacle, float f, Vector3 point);

        /// <summary>Walks the straight flight, once per obstacle cell, skipping the golfer's own and adjacent cell.</summary>
        private static void Walk(Map map, Vector3 from, Vector3 to, CellVisitor visit)
        {
            from.y = to.y = 0f;
            float len = (to - from).MagnitudeHorizontal();
            if (len < 1.2f || map == null) return;
            Vector3 dir = (to - from) / len;
            IntVec3 start = from.ToIntVec3();
            IntVec3 last = start;
            for (float t = 0.35f; t <= len + 0.01f; t += 0.35f)
            {
                Vector3 p = from + dir * Mathf.Min(t, len);
                IntVec3 c = p.ToIntVec3();
                if (c == last) continue;
                last = c;
                if (!c.InBounds(map)) return;
                if (t < 1.1f) continue; // first cell next to the ball
                Thing obstacle = ObstacleAt(c, map);
                if (obstacle == null) continue;
                if (!visit(c, obstacle, Mathf.Clamp01(t / len), p)) return;
            }
        }

        /// <summary>Chance (0..1) that a flight along this line is stopped by something.</summary>
        public static float Risk(Map map, Vector3 from, Vector3 to)
        {
            float clear = 1f;
            Walk(map, from, to, (c, o, f, p) => { clear *= 1f - ClipChance(o, f); return true; });
            return 1f - clear;
        }

        /// <summary>Rolls the dice along the flight. Returns true and the hit point if the ball clips something.</summary>
        public static bool TryClip(Map map, Vector3 from, Vector3 to, out Vector3 hit, out Thing obstacle)
        {
            Vector3 h = Vector3.zero;
            Thing o2 = null;
            Walk(map, from, to, (c, o, f, p) =>
            {
                if (!Rand.Chance(ClipChance(o, f))) return true;
                h = p;
                o2 = o;
                return false;
            });
            hit = h;
            obstacle = o2;
            return o2 != null;
        }

        /// <summary>
        /// Picks the aim direction with the best trade-off between clip risk and
        /// going off line. Straight wins ties, so open holes play as before.
        /// </summary>
        public static Vector3 PlanAround(Map map, Vector3 ball, Vector3 dir, float carry)
        {
            float best = float.MaxValue;
            Vector3 bestDir = dir;
            foreach (float off in AimOffsets)
            {
                Vector3 d = Quaternion.AngleAxis(off, Vector3.up) * dir;
                float score = Risk(map, ball, ball + d * carry) + Mathf.Abs(off) * AimOffsetCost;
                if (score < best - 0.0001f)
                {
                    best = score;
                    bestDir = d;
                }
            }
            return bestDir;
        }
    }
}
