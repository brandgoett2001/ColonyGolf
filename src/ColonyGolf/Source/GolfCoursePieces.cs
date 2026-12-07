using System.Collections.Generic;
using System.Linq;
using System.Text;
using RimWorld;
using UnityEngine;
using Verse;

namespace ColonyGolf
{
    /// <summary>
    /// A dogleg corner flag. Placed with a tee's "Add dogleg corner" button, it
    /// bends that hole: golfers lay up toward it before playing on to the green.
    /// </summary>
    public class Building_GolfDoglegMarker : Building
    {
        public Building_GolfTee tee;

        public int CornerIndex => tee?.Doglegs.IndexOf(this) ?? -1;

        public override void ExposeData()
        {
            base.ExposeData();
            Scribe_References.Look(ref tee, "tee");
        }

        public override void DeSpawn(DestroyMode mode = DestroyMode.Vanish)
        {
            Building_GolfTee t = tee;
            tee = null;
            base.DeSpawn(mode);
            t?.Notify_DoglegRemoved(this);
        }

        private string HoleName => tee == null ? "no hole" : tee.OnCourse ? $"course hole {tee.CourseNumber}" : "a practice hole";

        public override string GetInspectString()
        {
            var sb = new StringBuilder();
            string baseStr = base.GetInspectString();
            if (!baseStr.NullOrEmpty()) sb.AppendLine(baseStr);
            if (tee == null || !tee.Spawned)
            {
                sb.AppendLine("Not linked to a tee. Remove it and add corners from a tee instead.");
            }
            else
            {
                sb.AppendLine($"Dogleg corner {CornerIndex + 1} of {tee.Doglegs.Count} on {HoleName}");
                sb.AppendLine($"The hole plays {tee.HoleDistance:0} cells (par {tee.Par}). Golfers lay up here, then play on.");
            }
            return sb.ToString().TrimEnd();
        }

        public override IEnumerable<Gizmo> GetGizmos()
        {
            foreach (Gizmo g in base.GetGizmos()) yield return g;
            if (Faction != Faction.OfPlayer) yield break;
            yield return new Command_Action
            {
                defaultLabel = "Remove corner",
                defaultDesc = "Remove this dogleg corner. The hole's par is recalculated and its record resets.",
                icon = GolfTextures.DoglegClearIcon,
                action = () => { if (!Destroyed) Destroy(); },
            };
        }

        public override void DrawExtraSelectionOverlays()
        {
            base.DrawExtraSelectionOverlays();
            if (tee != null && tee.Spawned) tee.DrawHolePath();
        }

        public override void DrawGUIOverlay()
        {
            base.DrawGUIOverlay();
            if (tee != null && Find.CameraDriver.CurrentZoom == CameraZoomRange.Closest)
            {
                string label = tee.OnCourse ? $"Hole {tee.CourseNumber} corner {CornerIndex + 1}" : $"Corner {CornerIndex + 1}";
                GenMapUI.DrawThingLabel(this, label, Color.white);
            }
        }
    }

    /// <summary>A yardage post: shows the distance to the nearest cup.</summary>
    public class Building_GolfYardageMarker : Building
    {
        private Building_GolfHole NearestHole(out float dist)
        {
            dist = 0f;
            if (!Spawned) return null;
            Building_GolfHole best = null;
            float bestSq = float.MaxValue;
            foreach (Thing t in Map.listerThings.ThingsOfDef(GolfDefOf.ColonyGolf_GolfHole))
            {
                float sq = Position.DistanceToSquared(t.Position);
                if (sq < bestSq) { bestSq = sq; best = t as Building_GolfHole; }
            }
            if (best != null) dist = Mathf.Sqrt(bestSq);
            return best;
        }

        public override string GetInspectString()
        {
            var sb = new StringBuilder();
            string baseStr = base.GetInspectString();
            if (!baseStr.NullOrEmpty()) sb.AppendLine(baseStr);
            Building_GolfHole hole = NearestHole(out float d);
            if (hole == null) sb.AppendLine("No golf hole on the map yet.");
            else
            {
                Building_GolfTee tee = Map.listerThings.ThingsOfDef(GolfDefOf.ColonyGolf_GolfTee).OfType<Building_GolfTee>()
                    .FirstOrDefault(t => t.LinkedHole == hole);
                string which = tee == null ? "the nearest cup" : tee.OnCourse ? $"the cup on hole {tee.CourseNumber} (par {tee.Par})" : $"the nearest cup (par {tee.Par})";
                sb.AppendLine($"{d:0} cells to {which}");
            }
            return sb.ToString().TrimEnd();
        }

        public override void DrawGUIOverlay()
        {
            base.DrawGUIOverlay();
            if (Find.CameraDriver.CurrentZoom != CameraZoomRange.Closest) return;
            if (NearestHole(out float d) != null) GenMapUI.DrawThingLabel(this, $"{d:0}", Color.white);
        }
    }

    /// <summary>
    /// The clubhouse scoreboard: shows the champion and the last tournament,
    /// opens the leaderboard and tournament history, and can be read for recreation.
    /// </summary>
    public class Building_GolfScoreboard : Building
    {
        public override string GetInspectString()
        {
            var sb = new StringBuilder();
            string baseStr = base.GetInspectString();
            if (!baseStr.NullOrEmpty()) sb.AppendLine(baseStr);
            string top = GolfUtility.TopGolferLine();
            sb.AppendLine(top ?? "No Colony Champion yet.");
            GolfTournamentComponent t = GolfTournamentComponent.For(Map);
            if (t != null)
            {
                if (t.Active) sb.AppendLine("A tournament is underway.");
                TournamentRecord last = t.LastTournament;
                if (last != null) sb.AppendLine($"Last tournament {last.MakeHeadline()}");
                else if (!t.Active) sb.AppendLine("No tournaments held yet.");
            }
            sb.AppendLine(GolfClubhouseInfo.StatusLine(this));
            GolfVisitorComponent visitors = GolfVisitorComponent.For(Map);
            string vs = visitors?.StatusText();
            if (vs != null) sb.AppendLine(vs);
            else if (visitors != null) sb.AppendLine($"Course rating: {visitors.Quality.Percent}% ({visitors.Quality.Rating})");
            string gs = GolfGuestComponent.For(Map)?.StatusText();
            if (gs != null) sb.AppendLine(gs);
            return sb.ToString().TrimEnd();
        }

        public override IEnumerable<Gizmo> GetGizmos()
        {
            foreach (Gizmo g in base.GetGizmos()) yield return g;
            Command challenge = GolfVisitorComponent.For(Map)?.ChallengeGizmo();
            if (challenge != null) yield return challenge;
            yield return GolfVisitorUI.CourseRatingGizmo(Map);
            yield return new Command_Action
            {
                defaultLabel = "Golf leaderboard",
                defaultDesc = "See every colonist's golf level and best scores.",
                icon = GolfTextures.LeaderboardIcon,
                action = () => GolfUtility.OpenLeaderboard(Map),
            };
            GolfTournamentComponent t = GolfTournamentComponent.For(Map);
            if (t != null && t.Active)
            {
                yield return new Command_Action
                {
                    defaultLabel = "Tournament scoreboard",
                    defaultDesc = "Open the live scoreboard for the golf tournament that's underway.",
                    icon = GolfTextures.TournamentIcon,
                    action = () => GolfUtility.OpenTournament(Map),
                };
            }
            yield return new Command_Action
            {
                defaultLabel = "Past tournaments",
                defaultDesc = "Browse every past tournament (winners, full standings and hole-by-hole scores) and every visiting golfers' scorecard.",
                icon = GolfTextures.TournamentIcon,
                action = () => GolfUtility.OpenTournamentHistory(Map),
            };
        }
    }


    /// <summary>Stores golf club sets and reports whether this room is a clubhouse.</summary>
    public class Building_GolfBagRack : Building_Storage
    {
        /// <summary>
        /// Frame.CompleteConstruction copies the frame's storage settings onto the
        /// new building (or the other way) before SpawnSetup. If settings is still
        /// null, StorageSettings.CopyFrom throws. Make sure they exist as soon as
        /// the thing is created, and after an old save is loaded.
        /// </summary>
        public override void PostMake()
        {
            base.PostMake();
            EnsureSettings();
        }

        public override void ExposeData()
        {
            base.ExposeData();
            if (Scribe.mode == LoadSaveMode.PostLoadInit) EnsureSettings();
        }

        private void EnsureSettings()
        {
            if (settings != null) return;
            settings = new StorageSettings(this);
            if (def?.building?.defaultStorageSettings != null)
                settings.CopyFrom(def.building.defaultStorageSettings);
        }

        public override string GetInspectString()
        {
            var sb = new StringBuilder();
            string baseStr = base.GetInspectString();
            if (!baseStr.NullOrEmpty()) sb.AppendLine(baseStr);
            sb.AppendLine(GolfClubhouseInfo.StatusLine(this));
            int lent = GolfVisitorComponent.For(Map)?.LentFrom(this) ?? 0;
            if (lent > 0) sb.AppendLine(lent == 1 ? "1 club set lent to a visiting golfer." : $"{lent} club sets lent to visiting golfers.");
            return sb.ToString().TrimEnd();
        }

        public override IEnumerable<Gizmo> GetGizmos()
        {
            foreach (Gizmo g in base.GetGizmos()) yield return g;
            Command challenge = GolfVisitorComponent.For(Map)?.ChallengeGizmo();
            if (challenge != null) yield return challenge;
        }
    }

    /// <summary>
    /// A room with a golf scoreboard or golf bag rack becomes a clubhouse. Score: 35 per
    /// scoreboard or bag rack, +10 per golf trophy, +4 per other recreation building.
    /// Trophies alone don't make a clubhouse, so rooms that already show off a trophy
    /// (dining rooms, rec rooms) keep their role. Never outdoors.
    /// </summary>
    public class RoomRoleWorker_GolfClubhouse : RoomRoleWorker
    {
        public const float ScorePerPiece = 35f;
        public const float ScorePerTrophy = 10f;
        public const float ScorePerJoyBuilding = 4f;

        public static bool IsClubhousePiece(ThingDef def)
            => def == GolfDefOf.ColonyGolf_Scoreboard || def == GolfDefOf.ColonyGolf_GolfBagRack;

        public override float GetScore(Room room)
        {
            if (room == null || room.PsychologicallyOutdoors) return 0f;
            int pieces = 0, trophies = 0, joy = 0;
            List<Thing> things = room.ContainedAndAdjacentThings;
            for (int i = 0; i < things.Count; i++)
            {
                Thing t = things[i];
                if (!(t is Building) || t.GetRoom() != room) continue;
                if (IsClubhousePiece(t.def)) pieces++;
                else if (t.def == GolfDefOf.ColonyGolf_Trophy) trophies++;
                else if (t.def.building != null && t.def.building.joyKind != null) joy++;
            }
            return pieces == 0 ? 0f : ScorePerPiece * pieces + ScorePerTrophy * trophies + ScorePerJoyBuilding * joy;
        }
    }

    /// <summary>
    /// Golfers who played recently enjoy unwinding in a clubhouse.
    /// Stage by room impressiveness: below 30, 30 to 65, 65 and up.
    /// </summary>
    public class ThoughtWorker_GolfClubhouse : ThoughtWorker
    {
        public const float NiceImpressiveness = 30f;
        public const float GrandImpressiveness = 65f;

        protected override ThoughtState CurrentStateInternal(Pawn p)
        {
            if (p == null || !p.Spawned || p.needs?.mood?.thoughts?.memories == null) return ThoughtState.Inactive;
            Room room = p.GetRoom();
            if (room == null || room.PsychologicallyOutdoors || room.Role != GolfDefOf.ColonyGolf_Clubhouse) return ThoughtState.Inactive;
            MemoryThoughtHandler mem = p.needs.mood.thoughts.memories;
            if (mem.GetFirstMemoryOfDef(GolfDefOf.ColonyGolf_PlayedGolf) == null
                && mem.GetFirstMemoryOfDef(GolfDefOf.ColonyGolf_FinishedRound) == null) return ThoughtState.Inactive;
            float imp = room.GetStat(RoomStatDefOf.Impressiveness);
            return ThoughtState.ActiveAtStage(imp >= GrandImpressiveness ? 2 : imp >= NiceImpressiveness ? 1 : 0);
        }
    }


    /// <summary>Inspect line for the scoreboard and bag rack so a clubhouse is easy to confirm.</summary>
    public static class GolfClubhouseInfo
    {
        public static string StatusLine(Thing t)
        {
            if (t == null || !t.Spawned || t.Map == null) return "Not in a clubhouse: needs an enclosed indoor room";
            Room room = t.GetRoom();
            if (room == null || room.PsychologicallyOutdoors)
                return "Not in a clubhouse: needs an enclosed indoor room";
            if (room.Role != GolfDefOf.ColonyGolf_Clubhouse)
                return "Not in a clubhouse: add a scoreboard or bag rack to an enclosed room (a trophy alone isn't enough)";
            float imp = room.GetStat(RoomStatDefOf.Impressiveness);
            int mood = imp >= ThoughtWorker_GolfClubhouse.GrandImpressiveness ? 6
                : imp >= ThoughtWorker_GolfClubhouse.NiceImpressiveness ? 4 : 2;
            return $"Clubhouse: yes (impressiveness {imp:0}, mood +{mood})";
        }
    }

    /// <summary>
    /// A windsock: points downwind and fills out as the wind picks up, so you can read
    /// the course's wind at a glance. Inspect it for the wind speed and direction.
    /// </summary>
    public class Building_GolfWindsock : Building
    {
        protected override void DrawAt(Vector3 drawLoc, bool flip = false)
        {
            if (!Spawned) { base.DrawAt(drawLoc, flip); return; }
            GolfConditions c = GolfWeather.Now(Map);
            int stage = c.windStrength < 0.3f ? 0 : c.windStrength < 0.8f ? 1 : 2;
            // The sock streams toward the wind's heading and flutters a little, more when it blows harder.
            float flutter = stage == 0 ? 0f : Mathf.Sin((Find.TickManager.TicksGame + thingIDNumber * 17) * 0.13f) * (3f + 5f * Mathf.Clamp01(c.windStrength / 1.5f));
            float heading = c.windStrength < 0.15f ? 180f : c.windToDeg;
            Quaternion rot = Quaternion.AngleAxis(heading - 90f + flutter, Vector3.up);
            Vector3 pos = drawLoc;
            pos.y = AltitudeLayer.BuildingOnTop.AltitudeFor();
            Graphics.DrawMesh(MeshPool.plane10, Matrix4x4.TRS(pos, rot, new Vector3(2f, 1f, 2f)), GolfTextures.WindsockMats[stage], 0);
        }

        public override string GetInspectString()
        {
            var sb = new StringBuilder();
            string baseStr = base.GetInspectString();
            if (!baseStr.NullOrEmpty()) sb.AppendLine(baseStr);
            sb.AppendLine("Wind: " + GolfWeather.WindSummary(GolfWeather.Now(Map)));
            string rest = GolfWeather.ConditionsText(Map);
            int nl = rest.IndexOf('\n');
            if (nl >= 0) sb.AppendLine(rest.Substring(nl + 1));
            return sb.ToString().TrimEnd();
        }

        public override void DrawExtraSelectionOverlays()
        {
            base.DrawExtraSelectionOverlays();
            GolfWeather.DrawArrow(Map, this.TrueCenter() + new Vector3(0f, 0f, 1.6f));
        }
    }
}
