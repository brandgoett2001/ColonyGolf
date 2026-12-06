using System.Collections.Generic;
using System.Text;
using RimWorld;
using UnityEngine;
using Verse;

namespace ColonyGolf
{
    /// <summary>
    /// v0.9: how attractive the course is to visiting golfers, 0 to 1.
    /// 30% holes (9 for full marks), 20% a clubhouse, 15% trees, shrubs and hedges
    /// along the holes, 15% real putting greens, 20% upkeep (tidy and in good repair).
    /// </summary>
    public struct GolfCourseQuality
    {
        public int holes;
        public bool clubhouse;
        public int foliage;
        public int greens;       // holes with a putting green around the cup
        public int filth;        // filth things near the holes
        public float filthScore; // tracked dirt and sand count a quarter; blood, trash, vomit and the like count fully
        public float repair;     // average hit points of the golf buildings, 0 to 1
        public float score;

        public const int FullHoles = 9;
        public const int FullFoliage = 12;
        public const int MessyFilth = 12;
        public const float PoorRepair = 0.6f;
        public const float BeautifulScore = 0.75f;

        public float HolePart => 0.30f * Mathf.Min(holes, FullHoles) / FullHoles;
        public float ClubhousePart => clubhouse ? 0.20f : 0f;
        public float FoliagePart => 0.15f * Mathf.Min(foliage / (float)FullFoliage, 1f);
        public float GreenPart => holes == 0 ? 0f : 0.15f * greens / holes;
        public float Upkeep => (1f - Mathf.Min(filthScore / 20f, 1f)) * repair;
        public float UpkeepPart => 0.20f * Upkeep;
        public bool Messy => holes > 0 && (filthScore >= MessyFilth || repair < PoorRepair);
        public bool Beautiful => score >= BeautifulScore;
        public int Percent => Mathf.RoundToInt(score * 100f);

        public string Rating =>
            score >= 0.85f ? "championship" : score >= BeautifulScore ? "beautiful" : score >= 0.55f ? "good"
            : score >= 0.35f ? "modest" : "rough";

        public string Breakdown()
        {
            var sb = new StringBuilder();
            sb.AppendLine($"Course rating: {Percent}% ({Rating})");
            sb.AppendLine($"  Holes: {holes} of {FullHoles} for full marks (+{Mathf.RoundToInt(HolePart * 100)})");
            sb.AppendLine($"  Clubhouse: {(clubhouse ? "yes" : "none")} (+{Mathf.RoundToInt(ClubhousePart * 100)})");
            sb.AppendLine($"  Trees, shrubs and hedges along the holes: {foliage} of {FullFoliage} (+{Mathf.RoundToInt(FoliagePart * 100)})");
            sb.AppendLine($"  Holes with a putting green: {greens} of {holes} (+{Mathf.RoundToInt(GreenPart * 100)})");
            sb.AppendLine($"  Upkeep: {filth} filth near the course, buildings at {Mathf.RoundToInt(repair * 100)}% (+{Mathf.RoundToInt(UpkeepPart * 100)})");
            if (Messy) sb.AppendLine("  The course is messy: visitors will pay less and leave unhappy.");
            if (Beautiful) sb.AppendLine("  Beautiful course: visitors tip 25% more.");
            return sb.ToString().TrimEnd();
        }

        public static bool IsTrackedDirt(ThingDef def)
        {
            string n = def?.defName ?? "";
            return n.Contains("Dirt") || n.Contains("Sand") || n.Contains("Mud");
        }

        public static GolfCourseQuality Evaluate(Map map)
        {
            var q = new GolfCourseQuality { repair = 1f };
            if (map == null) return q;
            GolfCourseComponent course = GolfCourseComponent.For(map);
            List<Building_GolfTee> tees = course?.CourseTees() ?? new List<Building_GolfTee>();
            var seenThings = new HashSet<Thing>();
            var seenCells = new HashSet<IntVec3>();
            foreach (Building_GolfTee tee in tees)
            {
                Thing hole = tee.LinkedHole;
                if (hole == null) continue;
                q.holes++;
                if (GolfTerrain.GreenCoverage(hole.Position, map) > 0.3f) q.greens++;

                // Walk the hole's line (tee, corners, cup) and look a few cells to each side.
                List<IntVec3> pts = tee.PathCells();
                for (int i = 0; i + 1 < pts.Count; i++)
                {
                    Vector3 a = pts[i].ToVector3Shifted();
                    Vector3 b = pts[i + 1].ToVector3Shifted();
                    float len = (b - a).MagnitudeHorizontal();
                    int steps = Mathf.Max(1, Mathf.CeilToInt(len / 3f));
                    for (int k = 0; k <= steps; k++)
                    {
                        IntVec3 center = Vector3.Lerp(a, b, k / (float)steps).ToIntVec3();
                        foreach (IntVec3 c in GenRadial.RadialCellsAround(center, 3.9f, true))
                        {
                            if (!c.InBounds(map) || !seenCells.Add(c)) continue;
                            List<Thing> things = c.GetThingList(map);
                            for (int t = 0; t < things.Count; t++)
                            {
                                Thing th = things[t];
                                if (th is Filth)
                                {
                                    if (seenThings.Add(th))
                                    {
                                        q.filth++;
                                        q.filthScore += IsTrackedDirt(th.def) ? 0.25f : 1f;
                                    }
                                }
                                else if (th is Plant plant && (plant.def.plant?.IsTree == true || GolfFoliage.IsShrubDef(plant.def)))
                                {
                                    if (seenThings.Add(th)) q.foliage++;
                                }
                                else if (th.def == GolfDefOf.ColonyGolf_Hedge)
                                {
                                    if (seenThings.Add(th)) q.foliage++;
                                }
                            }
                        }
                    }
                }
            }

            // Clubhouse: a scoreboard or bag rack in a room with the clubhouse role.
            float hpSum = 0f;
            int hpCount = 0;
            foreach (Building b in map.listerBuildings.allBuildingsColonist)
            {
                if (b?.def == null || !b.def.defName.StartsWith("ColonyGolf_")) continue;
                if (!q.clubhouse && RoomRoleWorker_GolfClubhouse.IsClubhousePiece(b.def))
                {
                    Room room = b.GetRoom();
                    if (room != null && !room.PsychologicallyOutdoors && room.Role == GolfDefOf.ColonyGolf_Clubhouse) q.clubhouse = true;
                }
                if (b.def.useHitPoints && b.MaxHitPoints > 0)
                {
                    hpSum += b.HitPoints / (float)b.MaxHitPoints;
                    hpCount++;
                }
            }
            q.repair = hpCount == 0 ? 1f : hpSum / hpCount;
            q.score = q.holes == 0 ? 0f : Mathf.Clamp01(q.HolePart + q.ClubhousePart + q.FoliagePart + q.GreenPart + q.UpkeepPart);
            return q;
        }
    }
}
