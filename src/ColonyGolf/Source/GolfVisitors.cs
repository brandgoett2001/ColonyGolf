using System.Collections.Generic;
using System.Linq;
using System.Text;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Verse;
using Verse.AI;
using Verse.AI.Group;

namespace ColonyGolf
{
    /// <summary>One visiting golfer and their scorecard (v0.9).</summary>
    public class GolfVisitor : IExposable
    {
        public Pawn pawn;
        public string name = "Visitor";
        public int level = 8;
        public bool pro;
        public List<int> holeStrokes = new List<int>(); // by course position; 0 = not played
        public List<int> holePars = new List<int>();
        public int nextIndex;            // course position of the next hole to play
        public bool done;
        public string note;
        public bool hasClubs;
        public bool ownClubs;
        public int clubQuality = (int)QualityCategory.Normal;
        public int rackId = -1;          // bag rack the clubs came from
        public int lentClubsId = -1;     // the club set lent out (stays in the rack)
        public int aces;
        public float healthAtArrival = 1f;
        public int needTicks;            // time spent very hungry or very tired
        public int nextPlayTick;         // v1.1 guests: no new round before this tick
        public int practiceHoles;        // v1.1 guests: practice holes played (not on the scorecard)

        public QualityCategory ClubQuality => (QualityCategory)clubQuality;

        public int Holes { get { int n = 0; foreach (int s in holeStrokes) if (s > 0) n++; return n; } }
        public int Strokes { get { int n = 0; foreach (int s in holeStrokes) if (s > 0) n += s; return n; } }
        public int Par
        {
            get
            {
                int n = 0;
                for (int i = 0; i < holeStrokes.Count && i < holePars.Count; i++) if (holeStrokes[i] > 0) n += holePars[i];
                return n;
            }
        }
        public int ToPar => Strokes - Par;
        public int LastPlayedIndex { get { for (int i = holeStrokes.Count - 1; i >= 0; i--) if (holeStrokes[i] > 0) return i; return -1; } }

        public void SetHole(int index, int strokes, int par)
        {
            if (index < 0) return;
            while (holeStrokes.Count <= index) holeStrokes.Add(0);
            while (holePars.Count <= index) holePars.Add(0);
            holeStrokes[index] = strokes;
            holePars[index] = par;
        }

        /// <summary>v1.1 guests can replay holes during a stay; the scorecard keeps their best score for each.</summary>
        public void SetHoleBest(int index, int strokes, int par)
        {
            if (index < 0) return;
            if (index < holeStrokes.Count && holeStrokes[index] > 0 && holeStrokes[index] <= strokes) return;
            SetHole(index, strokes, par);
        }

        public string ClubsText => !hasClubs ? "no clubs yet" : ownClubs ? "their own clubs" : $"borrowed {ClubQuality.GetLabel()} clubs";

        public void ExposeData()
        {
            Scribe_References.Look(ref pawn, "pawn");
            Scribe_Values.Look(ref name, "name", "Visitor");
            Scribe_Values.Look(ref level, "level", 8);
            Scribe_Values.Look(ref pro, "pro", false);
            Scribe_Collections.Look(ref holeStrokes, "holeStrokes", LookMode.Value);
            Scribe_Collections.Look(ref holePars, "holePars", LookMode.Value);
            Scribe_Values.Look(ref nextIndex, "nextIndex", 0);
            Scribe_Values.Look(ref done, "done", false);
            Scribe_Values.Look(ref note, "note");
            Scribe_Values.Look(ref hasClubs, "hasClubs", false);
            Scribe_Values.Look(ref ownClubs, "ownClubs", false);
            Scribe_Values.Look(ref clubQuality, "clubQuality", (int)QualityCategory.Normal);
            Scribe_Values.Look(ref rackId, "rackId", -1);
            Scribe_Values.Look(ref lentClubsId, "lentClubsId", -1);
            Scribe_Values.Look(ref aces, "aces", 0);
            Scribe_Values.Look(ref healthAtArrival, "healthAtArrival", 1f);
            Scribe_Values.Look(ref needTicks, "needTicks", 0);
            Scribe_Values.Look(ref nextPlayTick, "nextPlayTick", 0);
            Scribe_Values.Look(ref practiceHoles, "practiceHoles", 0);
            if (Scribe.mode == LoadSaveMode.PostLoadInit)
            {
                if (holeStrokes == null) holeStrokes = new List<int>();
                if (holePars == null) holePars = new List<int>();
            }
        }
    }

    /// <summary>A group of visiting golfers, from arrival to departure (v0.9).</summary>
    public class GolfVisit : IExposable
    {
        public int number;
        public Faction faction;
        public string factionName = "travelers";
        public List<GolfVisitor> visitors = new List<GolfVisitor>();
        public int arriveTick;
        public int deadlineTick;
        public int extendedTicks;
        public bool finished;
        public int finishedTick;
        public string unhappy;           // null, "hurt", "hungry", "tired", "messy", "hostile"
        public bool timedOut;
        public float quality;
        public int courseHoles;
        public int coursePar;
        public int paid;
        public int goodwill;

        // A match with a colonist.
        public Pawn matchColonist;
        public string matchColonistName;
        public Pawn matchVisitor;
        public string matchVisitorName;
        public int matchStartIndex = -1;
        public List<int> matchStrokes = new List<int>();
        public List<int> matchPars = new List<int>();
        public bool matchColonistDone;
        public bool matchResolved;
        public string matchResult;       // "won", "lost", "halved", "void"

        public bool HasMatch => matchColonist != null || !string.IsNullOrEmpty(matchColonistName);

        public void SetMatchHole(int index, int strokes, int par)
        {
            if (index < 0) return;
            while (matchStrokes.Count <= index) matchStrokes.Add(0);
            while (matchPars.Count <= index) matchPars.Add(0);
            matchStrokes[index] = strokes;
            matchPars[index] = par;
        }

        public void ExposeData()
        {
            Scribe_Values.Look(ref number, "number", 0);
            Scribe_References.Look(ref faction, "faction");
            Scribe_Values.Look(ref factionName, "factionName", "travelers");
            Scribe_Collections.Look(ref visitors, "visitors", LookMode.Deep);
            Scribe_Values.Look(ref arriveTick, "arriveTick", 0);
            Scribe_Values.Look(ref deadlineTick, "deadlineTick", 0);
            Scribe_Values.Look(ref extendedTicks, "extendedTicks", 0);
            Scribe_Values.Look(ref finished, "finished", false);
            Scribe_Values.Look(ref finishedTick, "finishedTick", 0);
            Scribe_Values.Look(ref unhappy, "unhappy");
            Scribe_Values.Look(ref timedOut, "timedOut", false);
            Scribe_Values.Look(ref quality, "quality", 0f);
            Scribe_Values.Look(ref courseHoles, "courseHoles", 0);
            Scribe_Values.Look(ref coursePar, "coursePar", 0);
            Scribe_Values.Look(ref paid, "paid", 0);
            Scribe_Values.Look(ref goodwill, "goodwill", 0);
            Scribe_References.Look(ref matchColonist, "matchColonist");
            Scribe_Values.Look(ref matchColonistName, "matchColonistName");
            Scribe_References.Look(ref matchVisitor, "matchVisitor");
            Scribe_Values.Look(ref matchVisitorName, "matchVisitorName");
            Scribe_Values.Look(ref matchStartIndex, "matchStartIndex", -1);
            Scribe_Collections.Look(ref matchStrokes, "matchStrokes", LookMode.Value);
            Scribe_Collections.Look(ref matchPars, "matchPars", LookMode.Value);
            Scribe_Values.Look(ref matchColonistDone, "matchColonistDone", false);
            Scribe_Values.Look(ref matchResolved, "matchResolved", false);
            Scribe_Values.Look(ref matchResult, "matchResult");
            if (Scribe.mode == LoadSaveMode.PostLoadInit)
            {
                if (visitors == null) visitors = new List<GolfVisitor>();
                visitors.RemoveAll(v => v == null);
                if (matchStrokes == null) matchStrokes = new List<int>();
                if (matchPars == null) matchPars = new List<int>();
            }
        }
    }

    /// <summary>
    /// v0.9 visiting golfers: schedules visits from course quality, follows each
    /// visitor's round, pays the green fee, and runs colonist-versus-visitor matches.
    /// </summary>
    public class GolfVisitorComponent : MapComponent
    {
        public const int ScheduleInterval = 2500;
        public const int UpdateInterval = 250;
        public const int MinTicksBetweenVisits = 4 * GenDate.TicksPerDay;
        public const int NeedLimitTicks = 15000;          // about 6 in-game hours
        public const int BaseDuration = 15000;
        public const int DurationPerHole = 4000;
        public const int MaxDuration = 60000;
        public const int MaxExtension = 30000;             // extra time for storms and tournaments
        public const int DepartureSafetyTicks = 30000;
        public const float FeePerHole = 12f;
        public const int AceTip = 75;
        public const string DoneMemo = "ColonyGolfVisitDone";

        private GolfVisit visit;
        private int lastVisitTick = -9999999;
        private int visitCount;
        private int qualityTick = -99999;
        private GolfCourseQuality quality;

        public GolfVisitorComponent(Map map) : base(map) { }

        public static GolfVisitorComponent For(Map map) => map?.GetComponent<GolfVisitorComponent>();

        public GolfVisit Visit => visit;
        public bool VisitActive => visit != null && !visit.finished;
        public int LastVisitTick => lastVisitTick;

        public GolfVisitor VisitorFor(Pawn p)
        {
            if (visit == null || p == null) return null;
            for (int i = 0; i < visit.visitors.Count; i++) if (visit.visitors[i].pawn == p) return visit.visitors[i];
            return null;
        }

        /// <summary>The visitor record for a pawn on any map, or null. Cheap for colonists.</summary>
        public static GolfVisitor VisitorOf(Pawn p)
        {
            if (p == null || p.Faction == Faction.OfPlayer || p.MapHeld == null) return null;
            // v1.1: guests from Hospitality / Hotels and Recreation keep their card in the guest component.
            return For(p.MapHeld)?.VisitorFor(p) ?? GolfGuestComponent.For(p.MapHeld)?.CardFor(p);
        }

        /// <summary>A visiting golfer who is still playing (not done, visit not over).</summary>
        public static bool IsPlayingVisitor(Pawn p)
        {
            GolfVisitor v = p == null || p.MapHeld == null ? null : For(p.MapHeld)?.VisitorFor(p);
            if (v == null || v.done) return false;
            GolfVisit vis = For(p.MapHeld)?.visit;
            return vis != null && !vis.finished;
        }

        /// <summary>Course quality, cached for 10 seconds.</summary>
        public GolfCourseQuality Quality
        {
            get
            {
                int now = Find.TickManager.TicksGame;
                if (now - qualityTick >= 600 || now < qualityTick)
                {
                    quality = GolfCourseQuality.Evaluate(map);
                    qualityTick = now;
                }
                return quality;
            }
        }

        public void RefreshQuality() => qualityTick = -99999;

        // ------------------------------------------------------------------ scheduling

        public static List<Building_GolfTee> PlayableTees(Map map) =>
            (GolfCourseComponent.For(map)?.CourseTees() ?? new List<Building_GolfTee>()).Where(t => t.LinkedHole != null).ToList();

        public bool HasBagRack => map.listerThings.ThingsOfDef(GolfDefOf.ColonyGolf_GolfBagRack).Any(t => t.Spawned);

        /// <summary>Why visitors can't come right now, or null. Doesn't include the time between visits.</summary>
        public string CannotHostReason()
        {
            if (!ColonyGolfMod.Settings.enableVisitors) return "visiting golfers are turned off in the mod settings";
            if (!map.IsPlayerHome) return "visitors only come to your home map";
            if (visit != null) return "visitors are already here";
            if (PlayableTees(map).Count == 0) return "no numbered course hole (number a tee that has a linked cup)";
            if (!HasBagRack) return "no golf bag rack for visitors to borrow clubs from";
            GolfTournamentComponent t = GolfTournamentComponent.For(map);
            if (t != null && t.Active) return t.PauseState != null ? "a tournament is postponed" : "a tournament is underway";
            if (GolfWeather.Thunder(map)) return "thunderstorm";
            float temp = map.mapTemperature.OutdoorTemp;
            if (temp < GolfWeather.ColdThreshold) return "too cold for golf";
            if (temp > GolfWeather.HeatThreshold) return "too hot for golf";
            if (map.dangerWatcher.DangerRating != StoryDanger.None) return "there's danger on the map";
            if (ChooseFaction() == null) return "no friendly or neutral faction to send golfers";
            return null;
        }

        public static bool CanSendGolfers(Faction f) =>
            f != null && !f.IsPlayer && !f.defeated && !f.Hidden && !f.temporary && f.def.humanlikeFaction
            && !f.HostileTo(Faction.OfPlayer) && !f.def.permanentEnemy;

        public Faction ChooseFaction()
        {
            var options = Find.FactionManager.AllFactionsListForReading.Where(CanSendGolfers).ToList();
            if (options.Count == 0) return null;
            // Friendlier factions visit more often.
            return options.RandomElementByWeight(f => Mathf.Max(5f, f.PlayerGoodwill + 105f));
        }

        public float MtbDays(GolfCourseQuality q) =>
            14f / (0.4f + 1.2f * q.score) / Mathf.Max(ColonyGolfSettings.MinFrequency, ColonyGolfMod.Settings.visitorFrequency);

        public int TicksUntilAllowed => Mathf.Max(0, lastVisitTick + MinTicksBetweenVisits - Find.TickManager.TicksGame);

        public override void MapComponentTick()
        {
            int now = Find.TickManager.TicksGame;
            if (visit == null)
            {
                if (now % ScheduleInterval == 37) TrySchedule();
                return;
            }
            if (now % UpdateInterval == 41) UpdateVisit();
        }

        private void TrySchedule()
        {
            if (!ColonyGolfMod.Settings.enableVisitors || TicksUntilAllowed > 0) return;
            int hour = GenLocalDate.HourOfDay(map);
            if (hour < 7 || hour > 13) return; // arrive in the morning, with daylight for a round
            if (CannotHostReason() != null) return;
            RefreshQuality();
            GolfCourseQuality q = Quality;
            // Only checked 7 hours a day (7:00 to 13:00), so each check covers 24/7 of its share of the day.
            if (!Rand.MTBEventOccurs(MtbDays(q), GenDate.TicksPerDay, ScheduleInterval * 24f / 7f)) return;
            IncidentDef def = GolfDefOf.ColonyGolf_VisitingGolfers;
            if (def == null) return;
            IncidentParms parms = StorytellerUtility.DefaultParmsNow(def.category, map);
            if (def.Worker.CanFireNow(parms)) def.Worker.TryExecute(parms);
        }

        // ------------------------------------------------------------------ arrival

        public bool TryStartVisit(Faction forced, out string fail, bool dev = false)
        {
            fail = dev ? (visit != null ? "visitors are already here" : PlayableTees(map).Count == 0 ? "no numbered course hole (number a tee that has a linked cup)" : null)
                : CannotHostReason();
            if (fail != null && fail != "no friendly or neutral faction to send golfers") return false;
            Faction faction = forced != null && CanSendGolfers(forced) ? forced : ChooseFaction();
            if (faction == null) { fail = "no friendly or neutral faction to send golfers"; return false; }
            if (!RCellFinder.TryFindRandomPawnEntryCell(out IntVec3 entry, map, CellFinder.EdgeRoadChance_Friendly))
            {
                fail = "no way onto the map";
                return false;
            }

            float roll = Rand.Value;
            int count = roll < 0.4f ? 1 : roll < 0.8f ? 2 : 3;
            PawnKindDef kind = faction.def.basicMemberKind ?? PawnKindDefOf.Villager;
            var pawns = new List<Pawn>();
            for (int i = 0; i < count; i++)
            {
                Pawn p = GenerateGolfer(kind, faction) ?? (kind != PawnKindDefOf.Villager ? GenerateGolfer(PawnKindDefOf.Villager, faction) : null);
                if (p != null) pawns.Add(p);
            }
            if (pawns.Count == 0) { fail = "couldn't find anyone fit to play"; return false; }

            RefreshQuality();
            GolfCourseQuality q = Quality;
            List<Building_GolfTee> tees = PlayableTees(map);
            visitCount++;
            var v = new GolfVisit
            {
                number = visitCount,
                faction = faction,
                factionName = faction.Name,
                arriveTick = Find.TickManager.TicksGame,
                quality = q.score,
                courseHoles = tees.Count,
                coursePar = tees.Sum(t => t.Par),
            };
            int duration = Mathf.Min(MaxDuration, BaseDuration + DurationPerHole * tees.Count);
            v.deadlineTick = v.arriveTick + duration;

            bool proGiven = false;
            foreach (Pawn p in pawns)
            {
                GenSpawn.Spawn(p, CellFinder.RandomClosewalkCellNear(entry, map, 5), map);
                // Visitors arrive fed and rested, so trouble later is on the host.
                if (p.needs?.food != null) p.needs.food.CurLevelPercentage = Mathf.Max(p.needs.food.CurLevelPercentage, 0.85f);
                if (p.needs?.rest != null) p.needs.rest.CurLevelPercentage = Mathf.Max(p.needs.rest.CurLevelPercentage, 0.9f);
                var gv = new GolfVisitor
                {
                    pawn = p,
                    name = p.LabelShortCap,
                    level = Rand.RangeInclusive(5, 16),
                    healthAtArrival = p.health?.summaryHealth?.SummaryHealthPercent ?? 1f,
                };
                if (!proGiven && Rand.Chance(0.3f))
                {
                    proGiven = true;
                    gv.pro = true;
                    gv.level = Rand.RangeInclusive(14, GolfRecord.MaxLevel);
                }
                v.visitors.Add(gv);
            }
            visit = v;
            lastVisitTick = Find.TickManager.TicksGame;

            IntVec3 spot = tees[0].Position;
            LordMaker.MakeNewLord(faction, new LordJob_VisitGolfCourse(spot, duration + MaxExtension + 5000), map, pawns);
            SendArrivalLetter(v, q, pawns);
            return true;
        }

        private Pawn GenerateGolfer(PawnKindDef kind, Faction faction)
        {
            for (int attempt = 0; attempt < 4; attempt++)
            {
                Pawn p;
                try
                {
                    p = PawnGenerator.GeneratePawn(new PawnGenerationRequest(kind, faction, PawnGenerationContext.NonPlayer,
                        tile: map.Tile, forceGenerateNewPawn: true, developmentalStages: DevelopmentalStage.Adult));
                }
                catch (System.Exception e)
                {
                    Log.Warning($"[Colony Golf] Couldn't generate a visiting golfer of kind {kind?.defName}: {e.Message}");
                    return null;
                }
                if (p != null && GolfShot.CanSwing(p) && p.health.capacities.CapableOf(PawnCapacityDefOf.Moving) && !p.Downed)
                    return p;
                if (p != null) Find.WorldPawns.PassToWorld(p, PawnDiscardDecideMode.Discard);
            }
            return null;
        }

        public int EstimatedFee(GolfCourseQuality q, int holes, int golfers) =>
            Mathf.RoundToInt(FeePerHole * holes * (0.7f + 0.6f * q.score) * golfers * ColonyGolfMod.Settings.greenFeeMultiplier);

        private void SendArrivalLetter(GolfVisit v, GolfCourseQuality q, List<Pawn> pawns)
        {
            var sb = new StringBuilder();
            string who = GenText.ToCommaList(v.visitors.Select(x => x.name + (x.pro ? " (a touring pro)" : "")), true);
            sb.AppendLine($"{(v.visitors.Count == 1 ? "A golfer" : v.visitors.Count + " golfers")} from {v.factionName} heard about your course and walked in to play a round: {who}.");
            sb.AppendLine();
            sb.AppendLine($"Course: {v.courseHoles} {(v.courseHoles == 1 ? "hole" : "holes")}, par {v.coursePar}. Course rating {q.Percent}% ({q.Rating}).");
            int est = EstimatedFee(q, v.courseHoles, v.visitors.Count);
            if (ColonyGolfMod.Settings.greenFeeMultiplier > 0f)
                sb.AppendLine($"Green fee: about {est} silver for a full round, paid when they leave. Great rounds, holes in one and a beautiful course earn tips.");
            else
                sb.AppendLine("Green fees are turned off in the mod settings, so they play for goodwill only.");
            sb.AppendLine();
            sb.AppendLine("They'll borrow clubs from your bag rack and play the course in order. Their scores go on the scorecard, marked as visitors.");
            sb.AppendLine();
            sb.AppendLine("Keep them safe, don't leave them very hungry or very tired, and keep the course tidy, or they'll pay less and leave unhappy.");
            sb.AppendLine();
            sb.Append("Feeling competitive? Use \"Challenge a visitor\" on the golf scoreboard, a bag rack or a course tee to send your best golfer out for a match.");
            if (q.Messy) sb.Append("\n\nWarning: the course is messy right now (filth or damaged golf buildings). Clean up before they finish.");
            Find.LetterStack.ReceiveLetter($"Visiting golfers: {v.factionName}", sb.ToString(), LetterDefOf.PositiveEvent, new LookTargets(pawns));
        }

        // ------------------------------------------------------------------ the round

        public bool TournamentBlocks => GolfTournamentComponent.For(map)?.Active == true;

        public static bool UrgentNeeds(Pawn p) =>
            (p.needs?.food != null && p.needs.food.CurCategory >= HungerCategory.UrgentlyHungry)
            || (p.needs?.rest != null && p.needs.rest.CurCategory >= RestCategory.VeryTired);

        /// <summary>The next job for a visitor: borrow clubs, then play the next hole. Null = wait or wander.</summary>
        public Job NextJobFor(Pawn pawn)
        {
            GolfVisitor v = VisitorFor(pawn);
            if (v == null || v.done || visit == null || visit.finished) return null;
            if (pawn.Downed || pawn.InMentalState || UrgentNeeds(pawn)) return null;
            if (GolfWeather.BlockReason(pawn, alreadyPlaying: true) != null || TournamentBlocks) return null;

            if (!v.hasClubs)
            {
                Building_GolfBagRack rack = FindRack(pawn, out Thing _);
                if (rack != null) return JobMaker.MakeJob(GolfDefOf.ColonyGolf_BorrowClubs, rack);
                v.hasClubs = true;
                v.ownClubs = true;
                v.clubQuality = (int)QualityCategory.Normal;
                MoteMaker.ThrowText(pawn.DrawPos + new Vector3(0f, 0f, 0.6f), map, "Brought own clubs", new Color(0.7f, 0.95f, 0.95f), 3f);
            }

            Building_GolfTee tee = NextTeeFor(v);
            if (tee == null)
            {
                v.done = true;
                if (v.note == null) v.note = "finished";
                return null;
            }
            if (!pawn.CanReserve(tee, JobDriver_PlayGolf.MaxGolfersPerTee, 0)) return null;
            return JobMaker.MakeJob(GolfDefOf.ColonyGolf_PlayVisitor, tee, tee.LinkedHole);
        }

        /// <summary>Next reachable hole in course order. Holes that can't be reached are skipped (shown as "-").</summary>
        public Building_GolfTee NextTeeFor(GolfVisitor v)
        {
            if (v?.pawn == null) return null;
            List<Building_GolfTee> tees = GolfCourseComponent.For(map)?.CourseTees();
            if (tees == null) return null;
            while (v.nextIndex < tees.Count)
            {
                Building_GolfTee t = tees[v.nextIndex];
                if (t.LinkedHole != null && v.pawn.CanReach(t, PathEndMode.OnCell, Danger.Some)
                    && v.pawn.CanReach(t.LinkedHole, PathEndMode.OnCell, Danger.Some))
                {
                    return t;
                }
                v.SetHole(v.nextIndex, 0, t.Par);
                v.nextIndex++;
            }
            return null;
        }

        public Building_GolfTee NextTeeFor(Pawn pawn) => NextTeeFor(VisitorFor(pawn));

        /// <summary>The nearest reachable bag rack, and the best club set in it not already lent out.</summary>
        public Building_GolfBagRack FindRack(Pawn pawn, out Thing clubs)
        {
            clubs = null;
            Building_GolfBagRack best = null;
            float bestDist = float.MaxValue;
            foreach (Thing t in map.listerThings.ThingsOfDef(GolfDefOf.ColonyGolf_GolfBagRack))
            {
                if (!(t is Building_GolfBagRack rack) || !rack.Spawned) continue;
                if (!pawn.CanReach(rack, PathEndMode.Touch, Danger.Some)) continue;
                float d = rack.Position.DistanceToSquared(pawn.Position);
                if (d < bestDist) { bestDist = d; best = rack; }
            }
            if (best != null) clubs = BestFreeClubs(best);
            return best;
        }

        public Thing BestFreeClubs(Building_GolfBagRack rack)
        {
            Thing best = null;
            QualityCategory bestQ = QualityCategory.Awful;
            var lent = new HashSet<int>(visit?.visitors.Where(x => !x.done).Select(x => x.lentClubsId) ?? Enumerable.Empty<int>());
            SlotGroup group = rack.GetSlotGroup();
            if (group == null) return null;
            foreach (Thing t in group.HeldThings)
            {
                if (t?.def != GolfDefOf.ColonyGolf_GolfClubs || lent.Contains(t.thingIDNumber)) continue;
                QualityCategory q = t.TryGetQuality(out QualityCategory qq) ? qq : QualityCategory.Normal;
                if (best == null || q > bestQ) { best = t; bestQ = q; }
            }
            return best;
        }

        public int LentFrom(Building_GolfBagRack rack)
        {
            if (visit == null || rack == null) return 0;
            return visit.visitors.Count(v => !v.done && !visit.finished && !v.ownClubs && v.rackId == rack.thingIDNumber && v.lentClubsId >= 0);
        }

        /// <summary>Called when a visitor reaches a bag rack.</summary>
        public void Borrow(Pawn pawn, Building_GolfBagRack rack)
        {
            GolfVisitor v = VisitorFor(pawn);
            if (v == null) return;
            v.hasClubs = true;
            Thing clubs = rack != null && rack.Spawned ? BestFreeClubs(rack) : null;
            string text;
            if (clubs != null)
            {
                v.ownClubs = false;
                v.rackId = rack.thingIDNumber;
                v.lentClubsId = clubs.thingIDNumber;
                v.clubQuality = (int)(clubs.TryGetQuality(out QualityCategory q) ? q : QualityCategory.Normal);
                text = $"Borrowed {v.ClubQuality.GetLabel()} clubs";
            }
            else
            {
                v.ownClubs = true;
                v.clubQuality = (int)QualityCategory.Normal;
                text = "Rack empty: own clubs";
            }
            if (pawn.Spawned) MoteMaker.ThrowText(pawn.DrawPos + new Vector3(0f, 0f, 0.6f), pawn.Map, text, new Color(0.7f, 0.95f, 0.95f), 3f);
        }

        /// <summary>Called the moment a visitor's last stroke on a hole is hit.</summary>
        public void RecordVisitorHole(Pawn pawn, Building_GolfTee tee, int par, int strokes, int announceDelay)
        {
            GolfVisitor v = VisitorFor(pawn);
            if (v == null) return;
            int idx = IndexOf(tee);
            if (idx < 0) idx = v.nextIndex;
            v.SetHole(idx, strokes, par);
            if (idx + 1 > v.nextIndex) v.nextIndex = idx + 1;
            if (strokes == 1)
            {
                v.aces++;
                int witnesses = GolfPersonality.CheerHoleInOne(pawn);
                string crowd = witnesses == 0 ? "" : witnesses == 1 ? " One colonist saw it happen." : $" {witnesses} colonists saw it and cheered.";
                string tip = ColonyGolfMod.Settings.greenFeeMultiplier > 0f ? $" Expect a tip of {Mathf.RoundToInt(AceTip * ColonyGolfMod.Settings.greenFeeMultiplier)} silver on top of the green fee." : "";
                Find.LetterStack.ReceiveLetter($"Visitor's hole in one",
                    $"{v.name}, visiting from {visit.factionName}, just sank a hole in one on hole {idx + 1} (par {par}) of your course!{crowd}{tip}",
                    LetterDefOf.PositiveEvent, new LookTargets(pawn), delayTicks: Mathf.Max(0, announceDelay));
            }
        }

        public int IndexOf(Building_GolfTee tee)
        {
            if (tee == null) return -1;
            List<Building_GolfTee> tees = GolfCourseComponent.For(map)?.CourseTees();
            return tees?.IndexOf(tee) ?? -1;
        }

        /// <summary>A visitor's round job ended (finished, stopped or interrupted).</summary>
        public void Notify_VisitorJobEnded(Pawn pawn, bool roundComplete)
        {
            GolfVisitor v = VisitorFor(pawn);
            if (v == null || v.done) return;
            if (roundComplete && NextTeeFor(v) == null)
            {
                v.done = true;
                v.note = "finished";
            }
        }

        // ------------------------------------------------------------------ upkeep and departure

        private void UpdateVisit()
        {
            if (visit.finished)
            {
                TryResolveMatch();
                int now = Find.TickManager.TicksGame;
                bool anyHere = visit.visitors.Any(v => v.pawn != null && v.pawn.Spawned && v.pawn.Map == map && !v.pawn.Dead);
                bool safety = now - visit.finishedTick > DepartureSafetyTicks;
                bool matchSettled = !visit.HasMatch || visit.matchResolved;
                if (!matchSettled && safety) { ForceResolveMatch(); matchSettled = true; }
                if ((!anyHere && matchSettled) || safety)
                {
                    Archive();
                    visit = null;
                }
                return;
            }

            string unhappy = null;
            bool hostile = visit.faction != null && visit.faction.HostileTo(Faction.OfPlayer);
            if (hostile) unhappy = "hostile";
            foreach (GolfVisitor v in visit.visitors)
            {
                Pawn p = v.pawn;
                if (p == null || p.Destroyed || p.Dead)
                {
                    if (!v.done) { v.done = true; v.note = p != null && p.Dead ? "died" : "gone"; }
                    if (p != null && p.Dead) unhappy = "hurt";
                    continue;
                }
                if (!p.Spawned || p.Map != map)
                {
                    if (!v.done) { v.done = true; v.note = "left early"; }
                    continue;
                }
                if (p.Downed || p.health.summaryHealth.SummaryHealthPercent < v.healthAtArrival - 0.05f)
                {
                    unhappy = "hurt";
                    v.note = p.Downed ? "downed" : "hurt";
                    v.done = true;
                    continue;
                }
                if (p.GetLord() == null && !v.done) { v.done = true; v.note = "left"; continue; }
                if (v.done) continue;
                bool hungry = p.needs?.food != null && p.needs.food.CurCategory >= HungerCategory.UrgentlyHungry;
                bool tired = p.needs?.rest != null && p.needs.rest.CurCategory >= RestCategory.VeryTired;
                if (hungry || tired)
                {
                    v.needTicks += UpdateInterval;
                    if (v.needTicks >= NeedLimitTicks && unhappy == null)
                    {
                        unhappy = hungry ? "hungry" : "tired";
                        v.note = hungry ? "went hungry" : "too tired";
                    }
                }
            }

            // Storms and tournaments pause the clock (up to a limit).
            bool paused = TournamentBlocks || GolfWeather.Thunder(map);
            if (paused && visit.extendedTicks < MaxExtension)
            {
                visit.extendedTicks += UpdateInterval;
                visit.deadlineTick += UpdateInterval;
            }

            TryResolveMatch();
            int t = Find.TickManager.TicksGame;
            if (unhappy != null) Finish(unhappy, false);
            else if (visit.visitors.All(v => v.done)) Finish(null, false);
            else if (t >= visit.deadlineTick) Finish(null, true);
        }

        /// <summary>The lord job is sending the visitors home (its own timer, or hostility).</summary>
        public void Notify_LordLeaving(Lord lord, bool hostile)
        {
            if (visit == null || visit.finished) return;
            if (!visit.visitors.Any(v => v.pawn != null && v.pawn.GetLord() == lord)) return;
            leavingLord = lord; // already changing state; don't send it a memo mid-transition
            try { Finish(hostile ? "hostile" : null, timedOut: !hostile); }
            finally { leavingLord = null; }
        }

        private Lord leavingLord;

        private struct Payment
        {
            public float fee, tips, aceTips;
            public List<string> tipReasons;
        }

        public void Finish(string unhappy, bool timedOut)
        {
            if (visit == null || visit.finished) return;
            visit.finished = true;
            visit.finishedTick = Find.TickManager.TicksGame;
            visit.timedOut = timedOut;
            RefreshQuality();
            GolfCourseQuality q = Quality;
            if (unhappy == null && q.Messy) unhappy = "messy";
            visit.unhappy = unhappy;
            int courseHolesNow = PlayableTees(map).Count;

            // Fees and tips.
            var pay = new Payment { tipReasons = new List<string>() };
            bool greatRound = false, anyAce = false;
            foreach (GolfVisitor v in visit.visitors)
            {
                int holes = v.Holes;
                if (holes == 0) continue;
                float baseFee = FeePerHole * holes * (0.7f + 0.6f * q.score);
                pay.fee += baseFee;
                float tipPct = 0f;
                bool complete = holes >= Mathf.Max(1, Mathf.Min(courseHolesNow, visit.courseHoles));
                if (complete && v.ToPar <= 0)
                {
                    tipPct += Mathf.Min(0.6f, 0.2f + 0.1f * -v.ToPar);
                    greatRound = true;
                    pay.tipReasons.Add($"{v.name}'s great round ({GolfUtility.ToParString(v.ToPar)})");
                }
                if (q.Beautiful) tipPct += 0.25f;
                pay.tips += baseFee * tipPct;
                if (v.aces > 0)
                {
                    anyAce = true;
                    pay.aceTips += AceTip * v.aces;
                    pay.tipReasons.Add(v.aces == 1 ? $"{v.name}'s hole in one" : $"{v.name}'s {v.aces} holes in one");
                }
            }
            if (q.Beautiful && pay.fee > 0f) pay.tipReasons.Add("your beautiful course");

            float mult = unhappy == "hurt" || unhappy == "hostile" ? 0f
                : unhappy == "hungry" || unhappy == "tired" ? 0.5f
                : unhappy == "messy" ? 0.6f : 1f;
            float feeMult = ColonyGolfMod.Settings.greenFeeMultiplier;
            int feeSilver = Mathf.RoundToInt(pay.fee * mult * feeMult);
            int tipSilver = Mathf.RoundToInt((pay.tips + pay.aceTips) * mult * feeMult);
            int minFee = Mathf.RoundToInt(10f * feeMult);
            if (feeSilver > 0 && feeSilver < minFee && unhappy == null) feeSilver = minFee;
            int total = feeSilver + tipSilver;
            visit.paid = total;

            // Goodwill.
            int gw;
            if (unhappy == "hostile") gw = 0;
            else if (unhappy == "hurt") gw = -8;
            else if (unhappy == "hungry" || unhappy == "tired") gw = -3;
            else if (unhappy == "messy") gw = -2;
            else if (visit.visitors.All(v => v.Holes == 0)) gw = 0;
            else if (timedOut) gw = 1;
            else gw = 2 + (greatRound ? 1 : 0) + (anyAce ? 1 : 0);
            visit.goodwill = gw;
            Faction f = visit.faction;
            bool gwApplied = false;
            if (gw != 0 && f != null && !f.defeated && !f.IsPlayer && !f.HostileTo(Faction.OfPlayer))
            {
                gwApplied = f.TryAffectGoodwillWith(Faction.OfPlayer, gw, canSendMessage: false, canSendHostilityLetter: true,
                    reason: GolfDefOf.ColonyGolf_GolfVisitGoodwill);
            }

            // Payment, dropped by the clubhouse (the rack they borrowed from), else by the visitors.
            string where = null;
            LookTargets look = null;
            if (total > 0)
            {
                IntVec3 cell;
                Thing rack = visit.visitors.Select(v => v.rackId).Where(id => id >= 0)
                    .Select(id => map.listerThings.ThingsOfDef(GolfDefOf.ColonyGolf_GolfBagRack).FirstOrDefault(r => r.thingIDNumber == id))
                    .FirstOrDefault(r => r != null && r.Spawned)
                    ?? map.listerThings.ThingsOfDef(GolfDefOf.ColonyGolf_GolfBagRack).FirstOrDefault(r => r.Spawned);
                Pawn payer = visit.visitors.Select(v => v.pawn).FirstOrDefault(p => p != null && p.Spawned && p.Map == map);
                if (rack != null) { cell = rack.Position; where = "by the golf bag rack"; }
                else if (payer != null) { cell = payer.Position; where = $"where {payer.LabelShortCap} stood"; }
                else { cell = map.Center; where = "near the middle of the map"; }
                int left = total;
                Thing first = null;
                while (left > 0)
                {
                    Thing silver = ThingMaker.MakeThing(ThingDefOf.Silver);
                    silver.stackCount = Mathf.Min(left, ThingDefOf.Silver.stackLimit);
                    left -= silver.stackCount;
                    if (GenPlace.TryPlaceThing(silver, cell, map, ThingPlaceMode.Near, out Thing placed) && first == null) first = placed;
                }
                if (first != null) look = new LookTargets(first);
            }

            // Send them home.
            foreach (Lord lord in visit.visitors.Select(v => v.pawn?.GetLord()).Where(l => l != null).Distinct().ToList())
            {
                if (lord != leavingLord) lord.ReceiveMemo(DoneMemo);
            }

            TryResolveMatch();
            SendDepartureLetter(q, unhappy, timedOut, feeSilver, tipSilver, pay.tipReasons, gw, gwApplied, where, look);
        }

        private static string UnhappyText(string why)
        {
            switch (why)
            {
                case "hurt": return "One of them got hurt on your land. They paid nothing and won't forget it.";
                case "hungry": return "They were left very hungry for far too long, so they paid only half.";
                case "tired": return "They were left exhausted for far too long, so they paid only half.";
                case "messy": return "The course was messy (filth along the holes or damaged golf buildings), so they knocked 40% off the fee.";
                case "hostile": return "Their faction turned hostile, so they left without paying.";
                default: return null;
            }
        }

        private void SendDepartureLetter(GolfCourseQuality q, string unhappy, bool timedOut, int fee, int tips,
            List<string> tipReasons, int gw, bool gwApplied, string where, LookTargets look)
        {
            var sb = new StringBuilder();
            bool happy = unhappy == null;
            bool played = visit.visitors.Any(v => v.Holes > 0);
            if (happy && !played)
            {
                sb.AppendLine($"The golfers from {visit.factionName} are leaving without playing a hole: "
                    + (PlayableTees(map).Count == 0 ? "the course has no playable holes left." : "they couldn't get onto the course in time (unreachable holes, weather or a tournament)."));
                sb.Append("No fee, no hard feelings.");
                var who = visit.visitors.Where(v => v.pawn != null && v.pawn.Spawned).Select(v => (GlobalTargetInfo)v.pawn).ToList();
                Find.LetterStack.ReceiveLetter("Golfers leave without playing", sb.ToString(), LetterDefOf.NeutralEvent,
                    who.Count > 0 ? new LookTargets(who) : null);
                return;
            }
            sb.AppendLine(happy
                ? (timedOut ? $"The golfers from {visit.factionName} ran out of time and are heading home." : $"The golfers from {visit.factionName} finished their round and are heading home happy.")
                : $"The golfers from {visit.factionName} are leaving unhappy.");
            string why = UnhappyText(unhappy);
            if (why != null) sb.AppendLine(why);
            sb.AppendLine();
            sb.AppendLine("Scorecard:");
            foreach (GolfVisitor v in visit.visitors)
            {
                string line = v.Holes == 0 ? $"  {v.name}: didn't play"
                    : $"  {v.name} (golf level {v.level}{(v.pro ? ", touring pro" : "")}): {v.Strokes} over {v.Holes} {(v.Holes == 1 ? "hole" : "holes")} ({GolfUtility.ToParString(v.ToPar)})";
                if (v.aces > 0) line += v.aces == 1 ? ", 1 hole in one" : $", {v.aces} holes in one";
                if (v.note != null && v.note != "finished") line += $", {v.note}";
                sb.AppendLine(line);
            }
            sb.AppendLine();
            if (ColonyGolfMod.Settings.greenFeeMultiplier <= 0f)
            {
                sb.AppendLine("Green fees are turned off in the mod settings.");
            }
            else if (fee + tips > 0)
            {
                sb.AppendLine($"Green fee: {fee} silver.");
                if (tips > 0) sb.AppendLine($"Tips: {tips} silver ({GenText.ToCommaList(tipReasons, true)}).");
                sb.AppendLine($"Total paid: {fee + tips} silver, left {where}.");
            }
            else sb.AppendLine("They paid nothing.");
            if (gw != 0 && gwApplied) sb.AppendLine($"Goodwill with {visit.factionName}: {(gw > 0 ? "+" : "")}{gw}.");
            if (visit.visitors.Any(v => !v.ownClubs && v.lentClubsId >= 0)) sb.AppendLine("The borrowed clubs are back in the rack.");
            sb.AppendLine($"Course rating at the end of the round: {q.Percent}% ({q.Rating}).");
            if (visit.HasMatch)
            {
                sb.AppendLine();
                sb.AppendLine(visit.matchResolved ? MatchSummary() : $"{visit.matchColonistName} is still playing out the match with {visit.matchVisitorName}; the result comes when they finish.");
            }
            sb.AppendLine();
            sb.Append("The full scorecard is in Past tournaments, marked VISITORS.");

            var targets = new List<GlobalTargetInfo>();
            foreach (GolfVisitor v in visit.visitors) if (v.pawn != null && v.pawn.Spawned) targets.Add(v.pawn);
            if (look != null) foreach (GlobalTargetInfo t in look.targets) targets.Add(t);
            string label = happy ? $"Golfers leave happy: +{fee + tips} silver" : "Golfers leave unhappy";
            if (happy && fee + tips == 0) label = "Golfers leave happy";
            Find.LetterStack.ReceiveLetter(label, sb.ToString(), happy ? LetterDefOf.PositiveEvent : LetterDefOf.NegativeEvent,
                targets.Count > 0 ? new LookTargets(targets) : null);
        }

        // ------------------------------------------------------------------ matches

        public bool MatchUnderway => visit != null && visit.HasMatch && !visit.matchResolved;

        /// <summary>Visitors a colonist could challenge right now.</summary>
        public List<GolfVisitor> Challengeable()
        {
            if (visit == null || visit.finished || visit.HasMatch) return new List<GolfVisitor>();
            List<Building_GolfTee> tees = GolfCourseComponent.For(map)?.CourseTees() ?? new List<Building_GolfTee>();
            return visit.visitors.Where(v => !v.done && v.pawn != null && v.pawn.Spawned && v.nextIndex < tees.Count).ToList();
        }

        public static string ColonistUnavailable(Pawn p)
        {
            if (p.Downed || p.Dead) return "downed";
            if (p.Drafted) return "drafted";
            if (p.InMentalState) return "mental break";
            if (!GolfShot.CanSwing(p)) return "can't swing a club";
            if (UrgentNeeds(p)) return "needs food or rest";
            if (GolfWeather.BlockReason(p, alreadyPlaying: false) is string wx) return wx;
            return null;
        }

        /// <summary>The colony's best available golfer (highest golf level), or null with a reason.</summary>
        public Pawn BestChallenger(out string why)
        {
            why = null;
            GolfTracker tracker = GolfTracker.Get;
            Pawn best = null;
            int bestLevel = -1;
            string firstReason = null;
            foreach (Pawn p in map.mapPawns.FreeColonistsSpawned)
            {
                if (!GolfUtility.MayPlayGolf(p)) continue;
                string r = ColonistUnavailable(p);
                if (r != null) { if (firstReason == null) firstReason = $"{p.LabelShortCap}: {r}"; continue; }
                int lvl = tracker?.LevelOf(p) ?? 0;
                if (lvl > bestLevel) { bestLevel = lvl; best = p; }
            }
            if (best == null) why = firstReason != null ? "no golfer is free (" + firstReason + ")" : "no colonist can play golf";
            return best;
        }

        private int challengerTick = -9999;
        private Pawn challengerCached;
        private string challengerWhy;

        /// <summary>BestChallenger for button state, recomputed once a second (the gizmo is rebuilt every frame while selected).</summary>
        private Pawn BestChallengerCached(out string why)
        {
            int now = Find.TickManager.TicksGame;
            if (now - challengerTick >= 60 || now < challengerTick)
            {
                challengerCached = BestChallenger(out challengerWhy);
                challengerTick = now;
            }
            why = challengerWhy;
            return challengerCached;
        }

        public Command ChallengeGizmo()
        {
            if (visit == null || visit.finished) return null;
            var cmd = new Command_Action
            {
                defaultLabel = "Challenge a visitor",
                defaultDesc = "Send your best colonist golfer (highest golf level) out to play a match against one of the visiting golfers, starting from the hole the visitor is on. Lowest total over the holes both play wins.\n\nA win gives your golfer a mood boost; a loss leaves them grumpy for a while.",
                icon = GolfTextures.ChallengeIcon,
                action = () =>
                {
                    Pawn champ = BestChallenger(out string _);
                    var options = new List<FloatMenuOption>();
                    foreach (GolfVisitor v in Challengeable())
                    {
                        GolfVisitor target = v;
                        string label = $"{v.name} (level {v.level}{(v.pro ? ", pro" : "")}, {(v.Holes == 0 ? "on hole " + (v.nextIndex + 1) : GolfUtility.ToParString(v.ToPar) + " thru " + v.Holes)})";
                        options.Add(new FloatMenuOption(champ != null ? $"{champ.LabelShortCap} challenges {label}" : label,
                            () => StartMatch(target, champ)));
                    }
                    if (options.Count > 0) Find.WindowStack.Add(new FloatMenu(options));
                },
            };
            string reason = null;
            if (visit.HasMatch) reason = visit.matchResolved ? "This group has already played a match." : "A match is already underway.";
            else if (Challengeable().Count == 0) reason = "No visitor has holes left to play.";
            else if (BestChallengerCached(out string why) == null) reason = "Can't start a match: " + why + ".";
            if (reason != null) cmd.Disable(reason);
            return cmd;
        }

        public void StartMatch(GolfVisitor v, Pawn colonist)
        {
            if (v == null || visit == null || visit.finished || visit.HasMatch) return;
            if (colonist == null || ColonistUnavailable(colonist) != null)
            {
                colonist = BestChallenger(out string why);
                if (colonist == null) { Messages.Message("Can't start a match: " + why + ".", MessageTypeDefOf.RejectInput, false); return; }
            }
            List<Building_GolfTee> tees = GolfCourseComponent.For(map)?.CourseTees();
            if (tees == null || v.nextIndex >= tees.Count) return;
            int start = v.nextIndex;
            Building_GolfTee tee = null;
            for (int i = start; i < tees.Count; i++)
            {
                Building_GolfTee t = tees[i];
                if (t.LinkedHole != null && colonist.CanReach(t, PathEndMode.OnCell, Danger.Some)) { tee = t; start = i; break; }
            }
            if (tee == null) { Messages.Message($"{colonist.LabelShortCap} can't reach the visitors' hole.", MessageTypeDefOf.RejectInput, false); return; }

            Job job = JobMaker.MakeJob(GolfDefOf.ColonyGolf_PlayMatch, tee, tee.LinkedHole);
            job.playerForced = true;
            visit.matchColonist = colonist;
            visit.matchColonistName = colonist.LabelShortCap;
            visit.matchVisitor = v.pawn;
            visit.matchVisitorName = v.name;
            visit.matchStartIndex = start;
            visit.matchStrokes = new List<int>();
            visit.matchPars = new List<int>();
            visit.matchColonistDone = false;
            visit.matchResolved = false;
            if (!colonist.jobs.TryTakeOrderedJob(job, JobTag.Misc))
            {
                visit.matchColonist = null;
                visit.matchColonistName = null;
                visit.matchVisitor = null;
                visit.matchVisitorName = null;
                Messages.Message($"{colonist.LabelShortCap} couldn't start the match.", MessageTypeDefOf.RejectInput, false);
                return;
            }
            Messages.Message($"{colonist.LabelShortCap} challenges {v.name} to a match from hole {start + 1}. Lowest total over the holes both play wins.",
                new LookTargets(colonist, v.pawn), MessageTypeDefOf.NeutralEvent, false);
        }

        public bool IsMatchColonist(Pawn p) => visit != null && visit.HasMatch && !visit.matchResolved && visit.matchColonist == p;

        public void RecordMatchHole(Pawn colonist, Building_GolfTee tee, int par, int strokes)
        {
            if (!IsMatchColonist(colonist)) return;
            int idx = IndexOf(tee);
            if (idx >= 0) visit.SetMatchHole(idx, strokes, par);
        }

        /// <summary>Should the challenger keep going to this tee? Not past the visitor's last hole once they're done.</summary>
        public bool MatchShouldContinue(Pawn colonist, Building_GolfTee next)
        {
            if (!IsMatchColonist(colonist)) return false;
            GolfVisitor v = VisitorFor(visit.matchVisitor);
            bool visitorDone = v == null || v.done || visit.finished;
            if (!visitorDone) return true;
            int idx = IndexOf(next);
            return v != null && idx >= 0 && idx <= v.LastPlayedIndex;
        }

        public void Notify_MatchColonistDone(Pawn colonist)
        {
            if (!IsMatchColonist(colonist)) return;
            visit.matchColonistDone = true;
            TryResolveMatch();
        }

        private void TryResolveMatch()
        {
            if (visit == null || !visit.HasMatch || visit.matchResolved) return;
            GolfVisitor v = VisitorFor(visit.matchVisitor);
            bool visitorDone = v == null || v.done || visit.finished;
            Pawn c = visit.matchColonist;
            bool colonistDone = visit.matchColonistDone || c == null || c.Dead || !c.Spawned || c.CurJobDef != GolfDefOf.ColonyGolf_PlayMatch;
            if (!visitorDone || !colonistDone) return;
            ResolveMatch(v);
        }

        private void ForceResolveMatch() => ResolveMatch(VisitorFor(visit?.matchVisitor));

        private void CommonHoles(GolfVisitor v, out int colonistTotal, out int visitorTotal, out int holes)
        {
            colonistTotal = visitorTotal = holes = 0;
            if (v == null) return;
            for (int i = 0; i < visit.matchStrokes.Count && i < v.holeStrokes.Count; i++)
            {
                if (visit.matchStrokes[i] > 0 && v.holeStrokes[i] > 0)
                {
                    colonistTotal += visit.matchStrokes[i];
                    visitorTotal += v.holeStrokes[i];
                    holes++;
                }
            }
        }

        private void ResolveMatch(GolfVisitor v)
        {
            if (visit == null || visit.matchResolved) return;
            visit.matchResolved = true;
            CommonHoles(v, out int ct, out int vt, out int holes);
            Pawn c = visit.matchColonist;
            if (holes == 0) visit.matchResult = "void";
            else visit.matchResult = ct < vt ? "won" : ct > vt ? "lost" : "halved";
            string summary = MatchSummary();
            if (c != null && !c.Dead && c.needs?.mood?.thoughts?.memories != null)
            {
                if (visit.matchResult == "won") c.needs.mood.thoughts.memories.TryGainMemory(GolfDefOf.ColonyGolf_WonVisitorMatch);
                else if (visit.matchResult == "lost") c.needs.mood.thoughts.memories.TryGainMemory(GolfDefOf.ColonyGolf_LostVisitorMatch);
            }
            if (visit.matchResult == "void")
            {
                Messages.Message(summary, c != null && c.Spawned ? new LookTargets(c) : null, MessageTypeDefOf.NeutralEvent, false);
            }
            else
            {
                Find.LetterStack.ReceiveLetter(
                    visit.matchResult == "won" ? $"{visit.matchColonistName} beat a visitor" : visit.matchResult == "lost" ? $"{visit.matchColonistName} lost a match" : "Match halved",
                    summary, visit.matchResult == "won" ? LetterDefOf.PositiveEvent : LetterDefOf.NeutralEvent,
                    c != null && c.Spawned ? new LookTargets(c) : null);
            }
        }

        public string MatchSummary()
        {
            if (visit == null || !visit.HasMatch) return null;
            CommonHoles(VisitorFor(visit.matchVisitor), out int ct, out int vt, out int holes);
            string c = visit.matchColonistName ?? "Your golfer", v = visit.matchVisitorName ?? "the visitor";
            switch (visit.matchResult)
            {
                case "won": return $"Match: {c} beat {v}, {ct} to {vt} over {holes} {(holes == 1 ? "hole" : "holes")}. {c} is walking on air.";
                case "lost": return $"Match: {v} beat {c}, {vt} to {ct} over {holes} {(holes == 1 ? "hole" : "holes")}. {c} is grumbling about the greens.";
                case "halved": return $"Match: {c} and {v} tied at {ct} over {holes} {(holes == 1 ? "hole" : "holes")}. Honors even.";
                case "void": return $"Match: {c} and {v} never finished a hole in common, so the match doesn't count.";
                default: return holes > 0 ? $"Match in progress: {c} {ct}, {v} {vt} over {holes} {(holes == 1 ? "hole" : "holes")}." : $"Match in progress: {c} vs {v}.";
            }
        }

        // ------------------------------------------------------------------ scorecard

        private void Archive()
        {
            if (visit == null) return;
            GolfTournamentComponent t = GolfTournamentComponent.For(map);
            if (t == null) return;
            t.AddVisitRecord(BuildRecord(live: false));
        }

        /// <summary>The visit as a scorecard record. Live records are shown at the top of Past tournaments while visitors play.</summary>
        public TournamentRecord LiveRecord() => visit == null ? null : BuildRecord(live: true);

        private TournamentRecord BuildRecord(bool live)
        {
            var standings = new List<TournamentStanding>();
            foreach (GolfVisitor v in visit.visitors)
            {
                standings.Add(new TournamentStanding
                {
                    name = v.name + (v.pro ? " (visiting pro)" : " (visitor)"),
                    role = "visitor",
                    holesDone = v.Holes,
                    strokes = v.Strokes,
                    par = v.Par,
                    finished = v.Holes > 0 && v.Holes >= visit.courseHoles,
                    withdrawn = !(v.Holes >= visit.courseHoles),
                    note = live && !v.done ? "still playing" : v.note == "finished" ? (visit.timedOut ? "ran out of time" : "skipped unreachable holes") : v.note,
                    holeStrokes = new List<int>(v.holeStrokes),
                    holePars = new List<int>(v.holePars),
                });
            }
            if (visit.HasMatch && visit.matchStrokes.Any(s => s > 0))
            {
                var e = new TournamentStanding
                {
                    pawnId = visit.matchColonist?.GetUniqueLoadID(),
                    name = (visit.matchColonistName ?? "Challenger") + " (challenger)",
                    role = "challenger",
                    holeStrokes = new List<int>(visit.matchStrokes),
                    holePars = new List<int>(visit.matchPars),
                    note = visit.matchResult == "won" ? "won the match" : visit.matchResult == "lost" ? "lost the match" : visit.matchResult == "halved" ? "halved the match" : "match",
                };
                for (int i = 0; i < e.holeStrokes.Count; i++)
                {
                    if (e.holeStrokes[i] <= 0) continue;
                    e.holesDone++;
                    e.strokes += e.holeStrokes[i];
                    e.par += i < e.holePars.Count ? e.holePars[i] : 0;
                }
                e.finished = false;
                standings.Add(e);
            }
            // Best round first: most holes, then lowest to par.
            standings = standings.OrderByDescending(s => s.holesDone > 0).ThenByDescending(s => s.holesDone).ThenBy(s => s.ToPar).ToList();
            TournamentStanding best = standings.FirstOrDefault(s => s.role == "visitor" && s.holesDone > 0);
            var rec = new TournamentRecord
            {
                number = visit.number,
                isVisit = true,
                visitLive = live,
                visitFaction = visit.factionName,
                visitPaid = visit.paid,
                visitGoodwill = visit.goodwill,
                visitUnhappy = visit.unhappy,
                absTicks = GenTicks.TicksAbs,
                date = GenDate.DateFullStringAt(GenTicks.TicksAbs, Find.WorldGrid.LongLatOf(map.Tile)),
                courseHoles = visit.courseHoles,
                coursePar = visit.coursePar,
                fieldSize = visit.visitors.Count,
                hasStandings = true,
                winnerName = best?.name,
                winnerStrokes = best?.strokes ?? 0,
                winnerToPar = best?.ToPar ?? 0,
                hasWinningScore = best != null,
                standings = standings,
            };
            rec.headline = rec.MakeHeadline();
            return rec;
        }

        /// <summary>Live progress for inspect panes.</summary>
        public string StatusText()
        {
            if (visit == null) return null;
            var sb = new StringBuilder();
            if (visit.finished) sb.Append($"Visitors from {visit.factionName} are heading home");
            else sb.Append($"Visitors from {visit.factionName}");
            foreach (GolfVisitor v in visit.visitors)
            {
                string s = v.Holes == 0 ? (v.hasClubs ? "on hole " + (v.nextIndex + 1) : "picking up clubs") : $"{GolfUtility.ToParString(v.ToPar)} thru {v.Holes}";
                if (v.done && !visit.finished) s += " (done)";
                sb.Append($"\n  {v.name}: {s}");
            }
            if (MatchUnderway) sb.Append("\n  " + MatchSummary());
            return sb.ToString();
        }

        // ------------------------------------------------------------------ dev

        public void DevSendVisitors()
        {
            if (visit != null) { Messages.Message("Visitors are already here.", MessageTypeDefOf.RejectInput, false); return; }
            if (!TryStartVisit(null, out string why, dev: true)) Messages.Message("No visitors: " + why + ".", MessageTypeDefOf.RejectInput, false);
        }

        public void DevFinishVisit()
        {
            if (visit == null || visit.finished) return;
            Finish(null, true);
        }

        public void DevResetCooldown() => lastVisitTick = -9999999;

        public override void ExposeData()
        {
            base.ExposeData();
            Scribe_Deep.Look(ref visit, "visit");
            Scribe_Values.Look(ref lastVisitTick, "lastVisitTick", -9999999);
            Scribe_Values.Look(ref visitCount, "visitCount", 0);
            if (Scribe.mode == LoadSaveMode.PostLoadInit && visit != null && visit.visitors.Count == 0) visit = null;
        }
    }

    public class IncidentWorker_VisitingGolfers : IncidentWorker
    {
        protected override bool CanFireNowSub(IncidentParms parms)
        {
            Map map = parms.target as Map;
            GolfVisitorComponent comp = GolfVisitorComponent.For(map);
            return comp != null && comp.CannotHostReason() == null;
        }

        protected override bool TryExecuteWorker(IncidentParms parms)
        {
            Map map = parms.target as Map;
            GolfVisitorComponent comp = GolfVisitorComponent.For(map);
            if (comp == null) return false;
            Faction f = parms.faction != null && GolfVisitorComponent.CanSendGolfers(parms.faction) ? parms.faction : null;
            return comp.TryStartVisit(f, out string _);
        }
    }

    /// <summary>Lord job for visiting golfers: play, then leave. Saved with the map.</summary>
    public class LordJob_VisitGolfCourse : LordJob
    {
        private IntVec3 spot;
        private int durationTicks = 60000;

        public LordJob_VisitGolfCourse() { }

        public LordJob_VisitGolfCourse(IntVec3 spot, int durationTicks)
        {
            this.spot = spot;
            this.durationTicks = durationTicks;
        }

        public override StateGraph CreateGraph()
        {
            var graph = new StateGraph();
            var play = new LordToil_VisitGolf(spot);
            graph.StartingToil = play;
            var leave = new LordToil_ExitMap(LocomotionUrgency.Walk, canDig: false, interruptCurrentJob: true);
            graph.AddToil(leave);
            var leaveAngry = new LordToil_ExitMap(LocomotionUrgency.Jog, canDig: false, interruptCurrentJob: true);
            graph.AddToil(leaveAngry);

            var done = new Transition(play, leave);
            done.AddTrigger(new Trigger_Memo(GolfVisitorComponent.DoneMemo));
            graph.AddTransition(done);

            var timeout = new Transition(play, leave);
            timeout.AddTrigger(new Trigger_TicksPassed(durationTicks));
            timeout.AddPreAction(new TransitionAction_Custom(() => GolfVisitorComponent.For(Map)?.Notify_LordLeaving(lord, false)));
            graph.AddTransition(timeout);

            var hostile = new Transition(play, leaveAngry);
            hostile.AddTrigger(new Trigger_BecamePlayerEnemy());
            hostile.AddPreAction(new TransitionAction_Custom(() => GolfVisitorComponent.For(Map)?.Notify_LordLeaving(lord, true)));
            graph.AddTransition(hostile);
            return graph;
        }

        public override void ExposeData()
        {
            Scribe_Values.Look(ref spot, "spot");
            Scribe_Values.Look(ref durationTicks, "durationTicks", 60000);
        }
    }

    public class LordToil_VisitGolf : LordToil
    {
        private readonly IntVec3 spot;

        public LordToil_VisitGolf(IntVec3 spot) { this.spot = spot; }

        public override void UpdateAllDuties()
        {
            for (int i = 0; i < lord.ownedPawns.Count; i++)
            {
                Pawn p = lord.ownedPawns[i];
                if (p.mindState != null) p.mindState.duty = new PawnDuty(GolfDefOf.ColonyGolf_VisitGolf, spot, 8f);
            }
        }
    }

    /// <summary>Gives visiting golfers their next borrow or play job.</summary>
    public class JobGiver_VisitorGolf : ThinkNode_JobGiver
    {
        protected override Job TryGiveJob(Pawn pawn)
        {
            // Keep the current golf job rather than restarting it.
            if (pawn.CurJob != null && (pawn.CurJobDef == GolfDefOf.ColonyGolf_PlayVisitor || pawn.CurJobDef == GolfDefOf.ColonyGolf_BorrowClubs))
                return pawn.CurJob;
            return GolfVisitorComponent.For(pawn.Map)?.NextJobFor(pawn);
        }
    }

    /// <summary>Walk to a bag rack and borrow its best club set (the set stays in the rack, marked as lent).</summary>
    public class JobDriver_BorrowClubs : JobDriver
    {
        public override bool TryMakePreToilReservations(bool errorOnFailed) => true;

        protected override IEnumerable<Toil> MakeNewToils()
        {
            this.FailOnDespawnedOrNull(TargetIndex.A);
            yield return Toils_Goto.GotoThing(TargetIndex.A, PathEndMode.Touch);
            Toil borrow = ToilMaker.MakeToil("BorrowGolfClubs");
            borrow.initAction = () => GolfVisitorComponent.For(pawn.Map)?.Borrow(pawn, job.GetTarget(TargetIndex.A).Thing as Building_GolfBagRack);
            borrow.defaultCompleteMode = ToilCompleteMode.Delay;
            borrow.defaultDuration = 90;
            borrow.handlingFacing = true;
            borrow.tickIntervalAction = delta => pawn.rotationTracker.FaceTarget(job.GetTarget(TargetIndex.A));
            yield return borrow;
        }
    }
}

namespace ColonyGolf
{
    public static class GolfVisitorUI
    {
        /// <summary>Shows the course rating that draws visiting golfers, and what would raise it.</summary>
        public static Command CourseRatingGizmo(Map map)
        {
            GolfVisitorComponent comp = GolfVisitorComponent.For(map);
            return new Command_Action
            {
                defaultLabel = comp != null ? $"Course rating: {comp.Quality.Percent}%" : "Course rating",
                defaultDesc = "How attractive your course is to visiting golfers. A higher rating brings visitors more often and earns bigger green fees.",
                icon = GolfTextures.VisitorsIcon,
                action = () =>
                {
                    if (comp == null) return;
                    comp.RefreshQuality();
                    GolfCourseQuality q = comp.Quality;
                    var sb = new System.Text.StringBuilder(q.Breakdown());
                    sb.Append("\n\n");
                    if (!ColonyGolfMod.Settings.enableVisitors) sb.Append("Visiting golfers are turned off in the mod settings.");
                    else
                    {
                        sb.Append($"Visiting golfers come about every {comp.MtbDays(q):0.#} days on average (at least 4 days apart).");
                        string why = comp.CannotHostReason();
                        if (comp.VisitActive) sb.Append("\nVisitors are playing right now.");
                        else if (why != null) sb.Append($"\nRight now they can't come: {why}.");
                        else if (comp.TicksUntilAllowed > 0) sb.Append($"\nNext visit possible in {comp.TicksUntilAllowed.ToStringTicksToPeriod()}.");
                        else sb.Append("\nThey could arrive any morning now.");
                    }
                    Find.WindowStack.Add(new Dialog_MessageBox(sb.ToString(), title: "Course rating"));
                },
            };
        }
    }
}
