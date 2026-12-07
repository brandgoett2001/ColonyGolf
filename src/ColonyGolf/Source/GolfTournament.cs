using System.Collections.Generic;
using System.Linq;
using System.Text;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.AI;
using Verse.AI.Group;

namespace ColonyGolf
{
    /// <summary>One golfer's card in a tournament.</summary>
    public class TournamentEntry : IExposable
    {
        public Pawn pawn;
        public string name = "Unknown";
        public int holesDone;       // course holes completed (in order)
        public int strokes;
        public int par;
        public bool finished;
        public bool withdrawn;
        public string note;         // last pause reason, e.g. "drafted" or "very hungry"
        public List<int> holeStrokes = new List<int>(); // v0.6.1: per-hole scores
        public List<int> holePars = new List<int>();

        public int ToPar => strokes - par;
        public bool Done => finished || withdrawn;

        public void ExposeData()
        {
            Scribe_References.Look(ref pawn, "pawn", saveDestroyedThings: true);
            Scribe_Values.Look(ref name, "name", "Unknown");
            Scribe_Values.Look(ref holesDone, "holesDone", 0);
            Scribe_Values.Look(ref strokes, "strokes", 0);
            Scribe_Values.Look(ref par, "par", 0);
            Scribe_Values.Look(ref finished, "finished", false);
            Scribe_Values.Look(ref withdrawn, "withdrawn", false);
            Scribe_Values.Look(ref note, "note");
            Scribe_Collections.Look(ref holeStrokes, "holeStrokes", LookMode.Value);
            Scribe_Collections.Look(ref holePars, "holePars", LookMode.Value);
            if (Scribe.mode == LoadSaveMode.PostLoadInit)
            {
                if (holeStrokes == null) holeStrokes = new List<int>();
                if (holePars == null) holePars = new List<int>();
            }
        }
    }

    /// <summary>
    /// The colony golf tournament. Everyone eligible plays the full course once,
    /// in pairs (two golfers on the course at a time), as a stroke-play event.
    /// Lowest score to par wins a trophy.
    ///
    /// The component sends free golfers out to their next hole, so a round
    /// survives interruptions: a drafted, hungry or downed golfer just picks up at
    /// the next hole later (an unfinished hole is replayed from its tee). Play
    /// pauses during raids and at night. If time runs out, unfinished golfers are
    /// listed as "did not finish".
    /// </summary>
    public class GolfTournamentComponent : MapComponent
    {
        public const int MaxEntrants = 8;
        /// <summary>Golfers out on the course at once: pairs, so a full field of 8 is four even pairs.</summary>
        public const int GroupSize = 2;
        public const int DurationTicks = GenDate.TicksPerDay * 2;
        public const int CooldownTicks = GenDate.TicksPerDay * 15;  // between automatic tournaments
        public const float AutoMtbDays = 10f;                       // average wait after the cooldown
        public const int NightStartHour = 21;
        public const int NightEndHour = 6;

        // Saved state.
        private bool active;
        private int startTick;
        private int endTick;
        private int number;              // tournaments held on this map
        private string layout;
        private int coursePar;
        private int courseHoles;
        private List<TournamentEntry> entries = new List<TournamentEntry>();
        private HashSet<string> spectators = new HashSet<string>();
        private int lastEndTick = -9999999;
        public bool autoTournaments = true;
        private string pauseState;       // null, "danger" or "night" (for messages on change)
        private string leaderId;         // clubhouse leader among finishers (for lead-change banter)
        private List<string> history = new List<string>(); // legacy one-liners (still written, no longer capped)
        private List<TournamentRecord> results = new List<TournamentRecord>(); // v0.6.1 full history

        // v0.8: seasonal majors.
        private int majorSeason = -1;                 // season index of the tournament in progress if it's a major, else -1
        private int lastMajorSeason = -1;             // season index of the most recent major
        private int lastMajorTick = -99999999;        // when it started
        private int promptedSeason = -1;              // season we last sent the "major is open" letter for
        private int promptedTick = -99999999;

        public GolfTournamentComponent(Map map) : base(map) { }

        public static GolfTournamentComponent For(Map map) => map?.GetComponent<GolfTournamentComponent>();

        public bool Active => active;
        public int Number => number;
        public int CourseHoles => courseHoles;
        public int CoursePar => coursePar;
        public IReadOnlyList<TournamentEntry> Entries => entries;
        public IReadOnlyList<string> History => history;
        public IReadOnlyList<TournamentRecord> Results => results;
        public int ResultCount => results.Count;
        public int TicksLeft => Mathf.Max(0, endTick - Find.TickManager.TicksGame);
        public bool IsMajor => active && majorSeason >= 0;
        public string MajorName => majorSeason >= 0 ? GolfSeasons.MajorName(majorSeason) : null;
        /// <summary>"The Spring Open" or "Golf tournament #4".</summary>
        public string Title => MajorName ?? $"Golf tournament #{number}";
        public int CooldownLeft => Mathf.Max(0, lastEndTick + CooldownTicks - Find.TickManager.TicksGame);

        public TournamentEntry EntryFor(Pawn p) => p == null ? null : entries.FirstOrDefault(e => e.pawn == p);

        public bool IsEntrant(Pawn p) => active && EntryFor(p) is TournamentEntry e && !e.Done;

        // ---------------------------------------------------------------- start

        public static bool CanEnter(Pawn p)
        {
            return p != null && p.Spawned && !p.Dead && !p.Downed && p.IsFreeColonist && !p.IsQuestLodger()
                && p.needs?.joy != null
                && GolfShot.CanSwing(p)
                && p.health.capacities.CapableOf(PawnCapacityDefOf.Moving);
        }

        /// <summary>Why a tournament can't start right now, or null if it can.</summary>
        public string CannotStartReason(bool dev)
        {
            if (active) return "A tournament is already underway.";
            List<Building_GolfTee> tees = GolfCourseComponent.For(map)?.CourseTees();
            if (tees == null || tees.Count == 0) return "Number at least one tee as a course hole first (\"Course hole\" on a tee).";
            int eligible = map.mapPawns.FreeColonistsSpawned.Count(CanEnter);
            if (eligible < (dev ? 1 : 2)) return "At least two colonists who can swing a club are needed.";
            if (!dev && map.dangerWatcher.DangerRating == StoryDanger.High) return "Not while the colony is in danger.";
            if (!dev && GolfWeather.Thunder(map)) return "Not during a thunderstorm. Wait for it to pass.";
            if (!dev && map.mapPawns.FreeColonistsSpawned.Count(p => CanEnter(p) && GolfWeather.BlockReason(p, false) == null) < 2)
                return "It's too cold or hot for most colonists to golf right now.";
            return null;
        }

        // ---------------------------------------------------------------- seasonal majors

        /// <summary>This season's major, if it hasn't been held yet (and nothing else is underway).</summary>
        public bool MajorAvailable(out int season)
        {
            season = GolfSeasons.Index(map);
            if (active) return false;
            bool done = lastMajorSeason == season && Find.TickManager.TicksGame - lastMajorTick < GolfSeasons.SeasonTicks;
            return !done;
        }

        /// <summary>Short status for the leaderboard: when the next major can be held.</summary>
        public string MajorStatus()
        {
            if (!MajorAvailable(out int season) && !active)
                return $"Next major: next season (the {GolfSeasons.MajorName(season)} is done)";
            if (active && majorSeason >= 0) return $"The {MajorName} is underway";
            if (active) return null;
            int day = GolfSeasons.DayOfSeason(map);
            string name = GolfSeasons.MajorName(season);
            if (day < GolfSeasons.FirstMajorDay) return $"{name}: opens tomorrow";
            if (day > GolfSeasons.LastMajorDay) return $"{name}: the season is almost over, hold it by hand";
            return autoTournaments ? $"{name}: will be held on a calm morning" : $"{name}: open, hold it from a tee";
        }

        public void StartTournament(bool automatic, bool major = false)
        {
            GolfCourseComponent course = GolfCourseComponent.For(map);
            List<Building_GolfTee> tees = course.CourseTees();
            // Seeded like the leaderboard (qualified golfers by recent form); colonists
            // who have never golfed fill any open spots, alphabetically.
            GolfTracker tracker = GolfTracker.Get;
            List<Pawn> pawns = map.mapPawns.FreeColonistsSpawned.Where(CanEnter)
                .OrderBy(p => tracker?.RecordFor(p, create: false) is GolfRecord r && r.holesPlayed > 0 ? 0 : 1)
                .ThenBy(p => tracker?.RecordFor(p, create: false) is GolfRecord r && r.holesPlayed > 0 ? r : null,
                    Comparer<GolfRecord>.Create((a, b) => a == null || b == null ? 0 : GolfRecord.Compare(a, b)))
                .ThenBy(p => p.LabelShortCap)
                .Take(MaxEntrants).ToList();

            active = true;
            number++;
            majorSeason = -1;
            if (major)
            {
                majorSeason = GolfSeasons.Index(map);
                lastMajorSeason = majorSeason;
                lastMajorTick = Find.TickManager.TicksGame;
            }
            startTick = Find.TickManager.TicksGame;
            endTick = startTick + DurationTicks;
            layout = course.LayoutSignature(tees);
            coursePar = course.CoursePar(tees);
            courseHoles = tees.Count;
            entries = pawns.Select(p => new TournamentEntry { pawn = p, name = p.LabelShortCap }).ToList();
            spectators.Clear();
            pauseState = null;
            leaderId = null;

            var sb = new StringBuilder();
            if (majorSeason >= 0)
            {
                string season = GolfSeasons.SeasonWord(majorSeason);
                sb.AppendLine(automatic
                    ? $"It's {season}, and the colony has organized the {MajorName}! One major is held every season, and this is the one for {season}."
                    : $"The {MajorName} is on! One major is held every season, and this is the one for {season}.");
                sb.AppendLine("The winner takes home a special gold trophy and a bigger mood boost than at an ordinary tournament.");
            }
            else
            {
                sb.AppendLine(automatic
                    ? "The colony has organized a golf tournament on the course today!"
                    : "The colony golf tournament is on!");
            }
            sb.AppendLine();
            sb.AppendLine($"Format: one round of stroke play, {courseHoles} {(courseHoles == 1 ? "hole" : "holes")}, par {coursePar}. Lowest score wins the trophy.");
            sb.AppendLine($"Golfers tee off in pairs{(entries.Count % 2 == 1 ? " (with an odd field, the last golfer out plays solo)" : "")}. Play is postponed during danger, thunderstorms and at night (and picks up again afterward), and anyone who gets pulled away resumes at their next hole later.");
            sb.AppendLine();
            sb.AppendLine("Field:");
            foreach (TournamentEntry e in entries)
            {
                GolfRecord r = GolfTracker.Get?.RecordFor(e.pawn, create: false);
                string form = r != null && r.holesPlayed > 0 ? $", form {r.FormString()}" : ", first time out";
                sb.AppendLine($"  {e.name} (golf level {r?.level ?? 0}{form})");
            }
            string rivals = GolfTracker.Get?.RivalryLine();
            if (rivals != null && pawns.Contains(GolfTracker.Get.RivalA) && pawns.Contains(GolfTracker.Get.RivalB))
            {
                sb.AppendLine();
                sb.AppendLine($"All eyes are on the rivalry: {rivals}.");
            }
            sb.AppendLine();
            sb.Append("Colonists watching nearby will enjoy the show. Open the scoreboard from any tee or the golf leaderboard.");
            Find.LetterStack.ReceiveLetter(majorSeason >= 0 ? $"{MajorName}: tournament #{number}" : $"Golf tournament #{number}", sb.ToString().TrimEnd(),
                LetterDefOf.PositiveEvent, new LookTargets(tees[0]));
            Dispatch();
        }

        public void Cancel(string reason)
        {
            if (!active) return;
            active = false;
            lastEndTick = Find.TickManager.TicksGame;
            StopTournamentJobs();
            Archive(calledOff: true, reason);
            Messages.Message($"{Title} was called off: {reason}.", MessageTypeDefOf.NeutralEvent, historical: false);
            // A major that never finished doesn't use up the season's slot.
            if (majorSeason >= 0) lastMajorSeason = -1;
        }

        // ---------------------------------------------------------------- golfer reports

        /// <summary>A tournament golfer finished hole <paramref name="holeNumber"/>.</summary>
        public void RecordHole(Pawn p, int holeNumber, int holeStrokes, int holePar)
        {
            TournamentEntry e = EntryFor(p);
            if (!active || e == null || e.Done) return;
            e.holesDone++;
            e.strokes += holeStrokes;
            e.par += holePar;
            e.holeStrokes.Add(holeStrokes);
            e.holePars.Add(holePar);
            e.note = null;
            if (e.holesDone >= courseHoles) CompleteRound(e);
        }

        /// <summary>The next course tee this golfer should play, or null if their round is done.</summary>
        public Building_GolfTee NextTeeFor(TournamentEntry e)
        {
            List<Building_GolfTee> tees = GolfCourseComponent.For(map)?.CourseTees();
            if (tees == null || e.holesDone >= tees.Count) return null;
            return tees[e.holesDone];
        }

        /// <summary>A golfer left the course mid-round (they'll be sent back out later).</summary>
        public void Pause(Pawn p, string reason)
        {
            TournamentEntry e = EntryFor(p);
            if (!active || e == null || e.Done) return;
            e.note = reason;
        }

        private void CompleteRound(TournamentEntry e)
        {
            e.finished = true;
            e.note = null;
            Pawn p = e.pawn;
            string extra = "";
            if (p != null && !p.Dead)
            {
                // Counts as a normal full round too: personal best, course record, mood.
                extra = GolfUtility.FinishCourseRound(p, e.strokes, e.par, courseHoles, layout, quiet: true);
            }

            // Clubhouse lead.
            TournamentEntry leader = Standings().FirstOrDefault(x => x.finished);
            string msg = $"{e.name} finishes the tournament round at {GolfUtility.ToParString(e.ToPar)} ({e.strokes}).{extra}";
            if (leader == e)
            {
                TournamentEntry previous = leaderId == null ? null : entries.FirstOrDefault(x => x.pawn?.GetUniqueLoadID() == leaderId);
                msg += previous != null && previous != e ? $" New clubhouse leader, ahead of {previous.name}!" : " Clubhouse leader!";
                if (previous != null && previous != e && previous.pawn != null && p != null)
                {
                    msg += " " + GolfLines.LeadChange(p, previous.pawn, e.ToPar, previous.ToPar);
                }
                leaderId = p?.GetUniqueLoadID();
            }
            else if (leader != null)
            {
                msg += $" Clubhouse leader: {leader.name} ({GolfUtility.ToParString(leader.ToPar)}).";
            }
            if (p != null && p.Faction == Faction.OfPlayer)
            {
                Messages.Message(msg, p, MessageTypeDefOf.NeutralEvent, historical: false);
            }
            // The tournament itself wraps up on the next component tick, so no job is
            // ended from inside the golfer's own toil.
        }

        // ---------------------------------------------------------------- ticking

        public override void MapComponentTick()
        {
            int now = Find.TickManager.TicksGame;
            if (!active)
            {
                if (now % 2500 == 0) TryAutoStart();
                return;
            }
            if (now % 120 != 0) return;

            // Course changed (a numbered tee removed, relinked or renumbered)?
            GolfCourseComponent course = GolfCourseComponent.For(map);
            if (course == null || course.LayoutSignature() != layout)
            {
                Cancel("the course changed during play");
                return;
            }
            // Withdraw golfers who died, left, or were captured.
            foreach (TournamentEntry e in entries)
            {
                if (e.Done) continue;
                Pawn p = e.pawn;
                if (p == null || p.Dead || p.Destroyed || !p.IsFreeColonist)
                {
                    e.withdrawn = true;
                    e.note = p != null && p.Dead ? "died" : "left the colony";
                }
            }
            if (entries.All(x => x.Done) || now >= endTick)
            {
                Finish();
                return;
            }

            string paused = map.dangerWatcher.DangerRating == StoryDanger.High ? "danger"
                : GolfWeather.Thunder(map) ? "storm"
                : IsNight() ? "night"
                : EveryoneBlockedByTemperature() ? "weather" : null;
            if (paused != pauseState)
            {
                Building_GolfTee lookTee = GolfCourseComponent.For(map)?.CourseTees().FirstOrDefault();
                LookTargets look = lookTee != null ? new LookTargets(lookTee) : LookTargets.Invalid;
                if (paused == "danger") Messages.Message($"{Title} paused: the colony is in danger.", MessageTypeDefOf.NeutralEvent, historical: false);
                else if (paused == "storm") Messages.Message($"Thunderstorm! {Title} is postponed until the storm passes. Golfers are heading indoors.", look, MessageTypeDefOf.NegativeEvent, historical: false);
                else if (paused == "weather")
                {
                    bool cold = map.mapTemperature.OutdoorTemp < GolfWeather.ColdThreshold;
                    Messages.Message($"{Title} is postponed: it's too {(cold ? "cold" : "hot")} to play ({map.mapTemperature.OutdoorTemp:0}C). Play resumes when it's comfortable again.", look, MessageTypeDefOf.NegativeEvent, historical: false);
                }
                else if (paused == "night") Messages.Message($"{Title} paused for the night. Play resumes in the morning.", MessageTypeDefOf.SilentInput, historical: false);
                else if (pauseState == "storm") Messages.Message($"The storm has passed. {Title} is back on!", look, MessageTypeDefOf.PositiveEvent, historical: false);
                else if (pauseState == "weather") Messages.Message($"It's comfortable again. {Title} is back on!", look, MessageTypeDefOf.PositiveEvent, historical: false);
                else Messages.Message($"{Title} play has resumed.", MessageTypeDefOf.SilentInput, historical: false);
                if (paused == "danger" || paused == "storm") StopTournamentJobs();
                pauseState = paused;
            }
            if (paused != null)
            {
                // Pausing doesn't eat into the tournament's time.
                endTick += 120;
                return;
            }

            Dispatch();
            if (now % 600 == 0) UpdateSpectators();
        }

        public string PauseState => pauseState;

        /// <summary>Everyone still to play is too cold or hot to golf: the event waits for a better day.</summary>
        private bool EveryoneBlockedByTemperature()
        {
            if (map.mapTemperature == null) return false;
            float temp = map.mapTemperature.OutdoorTemp;
            if (temp >= GolfWeather.ColdThreshold && temp <= GolfWeather.HeatThreshold) return false;
            bool any = false;
            foreach (TournamentEntry e in entries)
            {
                if (e.Done || e.pawn == null || !e.pawn.Spawned) continue;
                any = true;
                if (GolfWeather.BlockReason(e.pawn, IsPlayingNow(e.pawn)) == null) return false;
            }
            return any;
        }

        public bool IsNight()
        {
            int hour = GenLocalDate.HourOfDay(map);
            return hour >= NightStartHour || hour < NightEndHour;
        }

        private bool CalmMorningFor(int golfersNeeded)
        {
            int hour = GenLocalDate.HourOfDay(map);
            if (hour < 8 || hour > 11) return false; // mornings only, so there's a full day of play
            if ((GolfCourseComponent.For(map)?.CourseTees().Count ?? 0) < 3) return false;
            if (GolfWeather.Thunder(map)) return false;
            if (map.mapPawns.FreeColonistsSpawned.Count(p => CanEnter(p) && GolfWeather.BlockReason(p, false) == null) < golfersNeeded) return false;
            return map.dangerWatcher.DangerRating == StoryDanger.None;
        }

        /// <summary>
        /// Each season's major: on days 2 to 13 of the season, the first calm morning
        /// (not during danger, a thunderstorm or extreme cold or heat), when there are 3 or more
        /// golfers and a 3+ hole course, and at least 2 days after the last tournament.
        /// With Automatic tournaments off, a letter announces it once and it's held from a tee.
        /// </summary>
        private void TryMajor()
        {
            if (!MajorAvailable(out int season)) return;
            int day = GolfSeasons.DayOfSeason(map);
            if (day < GolfSeasons.FirstMajorDay || day > GolfSeasons.LastMajorDay) return;
            if (Find.TickManager.TicksGame - lastEndTick < GenDate.TicksPerDay * 2) return;
            if (!CalmMorningFor(3)) return;
            if (autoTournaments)
            {
                StartTournament(automatic: true, major: true);
                return;
            }
            bool prompted = promptedSeason == season && Find.TickManager.TicksGame - promptedTick < GolfSeasons.SeasonTicks;
            if (prompted) return;
            promptedSeason = season;
            promptedTick = Find.TickManager.TicksGame;
            string name = GolfSeasons.MajorName(season);
            Find.LetterStack.ReceiveLetter($"The {name} is open",
                $"It's {GolfSeasons.SeasonWord(season)}, and the colony's golfers are ready for the {name}, this season's major. "
                + "Open any course tee and choose \"Hold a tournament\", then pick the " + name + ", or open the golf leaderboard. "
                + "Win it and the champion takes home a special gold trophy and a bigger mood boost. "
                + "(Turn on Automatic tournaments in the golf leaderboard and the colony will organize it by itself.)",
                LetterDefOf.NeutralEvent, GolfCourseComponent.For(map)?.CourseTees().FirstOrDefault() is Building_GolfTee t0 ? new LookTargets(t0) : LookTargets.Invalid);
        }

        private void TryAutoStart()
        {
            // v0.9: the colony doesn't book the course for a tournament while visitors are playing.
            if (GolfVisitorComponent.For(map)?.VisitActive == true) return;
            TryMajor();
            if (active) return;
            if (!autoTournaments || CooldownLeft > 0) return;
            if (!CalmMorningFor(3)) return;
            // Checked every in-game hour from 8 to 11: 4 checks a day.
            if (!Rand.MTBEventOccurs(AutoMtbDays, GenDate.TicksPerDay, GenDate.TicksPerDay / 4f)) return;
            StartTournament(automatic: true);
        }

        /// <summary>Sends free golfers out to their next hole, up to the group size.</summary>
        private void Dispatch()
        {
            int playing = entries.Count(e => !e.Done && IsPlayingNow(e.pawn));
            if (playing >= GroupSize) return;
            // Golfers who are furthest behind go first.
            foreach (TournamentEntry e in entries.Where(x => !x.Done).OrderBy(x => x.holesDone).ToList())
            {
                if (playing >= GroupSize) break;
                Pawn p = e.pawn;
                if (IsPlayingNow(p)) continue;
                string why = WhyNotAvailable(p);
                if (why != null)
                {
                    e.note = why;
                    continue;
                }
                Building_GolfTee tee = NextTeeFor(e);
                if (tee == null)
                {
                    CompleteRound(e);
                    if (!active) return;
                    continue;
                }
                if (!pawn_CanUse(p, tee)) { e.note = "waiting for a tee"; continue; }

                Job job = JobMaker.MakeJob(GolfDefOf.ColonyGolf_PlayTournament, tee, tee.LinkedHole);
                job.ignoreJoyTimeAssignment = true;
                p.jobs.StartJob(job, JobCondition.InterruptForced, null, resumeCurJobAfterwards: false, preToilReservationsCanFail: true);
                if (IsPlayingNow(p))
                {
                    playing++;
                    e.note = null;
                }
            }
        }

        private static bool pawn_CanUse(Pawn p, Building_GolfTee tee) =>
            tee.LinkedHole != null && !tee.IsForbidden(p)
            && p.CanReserveAndReach(tee, PathEndMode.OnCell, Danger.Some, JobDriver_PlayGolf.MaxGolfersPerTee, 0)
            && p.CanReach(tee.LinkedHole, PathEndMode.OnCell, Danger.Some);

        public static bool IsPlayingNow(Pawn p) =>
            p?.CurJobDef != null && p.CurJobDef == GolfDefOf.ColonyGolf_PlayTournament;

        /// <summary>Why a golfer can't be sent out right now, or null if they can.</summary>
        public string WhyNotAvailable(Pawn p)
        {
            if (p == null || !p.Spawned || p.Map != map) return "away";
            if (p.Downed) return "downed";
            if (p.Drafted) return "drafted";
            if (p.InMentalState) return "mental break";
            if (!GolfShot.CanSwing(p)) return "too injured";
            if (GolfWeather.BlockReason(p, false) is string wx) return wx;
            if (p.needs?.food != null && p.needs.food.CurCategory >= HungerCategory.UrgentlyHungry) return "eating";
            if (p.needs?.rest != null && p.needs.rest.CurCategory >= RestCategory.VeryTired) return "resting";
            if (p.CurJobDef == JobDefOf.LayDown || p.InBed()) return "in bed";
            if (p.GetLord() != null) return "busy";
            Job cur = p.CurJob;
            if (cur != null)
            {
                if (cur.def == JobDefOf.Ingest) return "eating";
                if (cur.playerForced || !cur.def.casualInterruptible || DoNotInterrupt.Contains(cur.def.defName)) return "busy";
                if (cur.bill?.recipe != null && cur.bill.recipe.IsSurgery) return "busy";
            }
            return null;
        }

        /// <summary>Jobs a golfer is never pulled away from (by defName, so DLC jobs are fine to list).</summary>
        private static readonly HashSet<string> DoNotInterrupt = new HashSet<string>
        {
            "Lovin", "TendPatient", "Rescue", "Capture", "Arrest", "BeatFire", "ExtinguishSelf", "Flee", "FleeAndCower",
            "Wait_Downed", "TakeToBedToOperate", "DeliverToBed", "CarryToCryptosleepCasket", "Strip", "HaulCorpseToPublicPlace",
            "Deliver", "PrepareCaravan_GatherItems", "PrepareCaravan_GatherAnimals", "PrepareCaravan_GatherDownedPawns",
            "FeedPatient", "Breastfeed", "BottleFeedBaby", "CarryDownedPawnToExit", "Kidnap", "ReleasePrisoner",
            "UseCommsConsole", "TradeWithPawn", "Meditate", "Pray", "Reign", "SpectateCeremony", "GiveSpeech",
        };

        private void StopTournamentJobs()
        {
            foreach (TournamentEntry e in entries)
            {
                if (IsPlayingNow(e.pawn)) e.pawn.jobs.EndCurrentJob(JobCondition.InterruptForced);
            }
        }

        /// <summary>Colonists near the action get a small mood boost, once per tournament.</summary>
        private void UpdateSpectators()
        {
            List<Pawn> golfers = entries.Where(e => IsPlayingNow(e.pawn)).Select(e => e.pawn).ToList();
            if (golfers.Count == 0) return;
            foreach (Pawn p in map.mapPawns.FreeColonistsSpawned)
            {
                if (p.Downed || EntryFor(p) != null || p.needs?.mood == null) continue;
                if (p.jobs?.curDriver != null && p.jobs.curDriver.asleep) continue;
                string id = p.GetUniqueLoadID();
                if (spectators.Contains(id)) continue;
                foreach (Pawn g in golfers)
                {
                    if (p.Position.InHorDistOf(g.Position, 12f) && GenSight.LineOfSight(p.Position, g.Position, map))
                    {
                        spectators.Add(id);
                        p.needs.mood.thoughts.memories.TryGainMemory(GolfDefOf.ColonyGolf_WatchedTournament);
                        break;
                    }
                }
            }
        }

        // ---------------------------------------------------------------- results

        /// <summary>Finishers by score to par (then strokes), then non-finishers by holes played.</summary>
        public List<TournamentEntry> Standings()
        {
            return entries
                .OrderByDescending(e => e.finished)
                .ThenByDescending(e => e.holesDone)
                .ThenBy(e => e.holesDone == 0 ? 0 : e.ToPar)
                .ThenBy(e => e.strokes)
                .ThenByDescending(e => GolfTracker.Get?.LevelOf(e.pawn) ?? 0)
                .ToList();
        }

        public void Finish()
        {
            if (!active) return;
            active = false;
            lastEndTick = Find.TickManager.TicksGame;
            StopTournamentJobs();
            foreach (TournamentEntry e in entries.Where(x => !x.Done))
            {
                e.withdrawn = true;
                e.note = "ran out of time";
            }

            List<TournamentEntry> standings = Standings();
            TournamentEntry winner = standings.FirstOrDefault(e => e.finished);
            List<TournamentEntry> played = standings.Where(e => e.holesDone > 0).ToList();

            var sb = new StringBuilder();
            Thing trophy = null;
            if (winner == null)
            {
                sb.AppendLine("Nobody finished the round, so no trophy this time.");
            }
            else
            {
                sb.AppendLine(majorSeason >= 0
                    ? $"{winner.name} wins the {MajorName} (tournament #{number}) at {GolfUtility.ToParString(winner.ToPar)} ({winner.strokes} strokes)!"
                    : $"{winner.name} wins golf tournament #{number} at {GolfUtility.ToParString(winner.ToPar)} ({winner.strokes} strokes)!");
                TournamentEntry second = standings.Skip(1).FirstOrDefault(e => e.finished);
                if (second != null && second.ToPar == winner.ToPar && second.strokes == winner.strokes)
                {
                    sb.AppendLine($"Tied with {second.name}, and won on the tiebreak (higher golf level).");
                }
                GolfTracker tracker = GolfTracker.Get;
                if (tracker != null && winner.pawn != null)
                {
                    Pawn rival = tracker.RivalOf(winner.pawn);
                    TournamentEntry rivalEntry = rival == null ? null : EntryFor(rival);
                    if (rivalEntry != null && rivalEntry.holesDone > 0)
                    {
                        sb.AppendLine($"Bragging rights: {winner.name} finished ahead of rival {rivalEntry.name}.");
                        tracker.RecordRivalWin(winner.pawn);
                    }
                }
            }

            sb.AppendLine();
            sb.AppendLine("Final standings:");
            int pos = 0;
            foreach (TournamentEntry e in standings)
            {
                pos++;
                string score = e.holesDone == 0 ? "-" : GolfUtility.ToParString(e.ToPar);
                string status = e.finished ? $"{e.strokes}" : $"DNF after {e.holesDone} ({e.note ?? "withdrew"})";
                sb.AppendLine($"  {pos}. {e.name}   {score}   {status}");
            }

            // Rewards.
            if (winner?.pawn != null && !winner.pawn.Dead)
            {
                winner.pawn.needs?.mood?.thoughts?.memories?.TryGainMemory(majorSeason >= 0 && GolfDefOf.ColonyGolf_WonMajor != null
                    ? GolfDefOf.ColonyGolf_WonMajor : GolfDefOf.ColonyGolf_WonTournament);
                GolfRecord rec = GolfTracker.Get?.RecordFor(winner.pawn);
                if (rec != null) rec.tournamentWins++;
                if (played.Count >= 2) trophy = SpawnTrophy(winner);
            }
            List<TournamentEntry> finishers = standings.Where(e => e.finished).ToList();
            TournamentEntry last = finishers.Count >= 3 ? finishers.Last() : null;
            foreach (TournamentEntry e in played)
            {
                if (e == winner || e.pawn == null || e.pawn.Dead) continue;
                e.pawn.needs?.mood?.thoughts?.memories?.TryGainMemory(GolfDefOf.ColonyGolf_PlayedTournament);
                if (e == last) GolfPersonality.CameLast(e.pawn);
            }
            if (trophy != null)
            {
                sb.AppendLine();
                sb.Append(majorSeason >= 0
                    ? $"{winner.name} takes home the {MajorName} trophy: gold, engraved, and a real showpiece. Install it somewhere nice; it adds a lot of beauty to the room."
                    : $"{winner.name} takes home an engraved golf trophy. Install it somewhere nice; it adds beauty to the room.");
            }

            Archive(calledOff: false, reason: null);

            LookTargets look = trophy != null ? new LookTargets(trophy) : winner?.pawn != null ? new LookTargets(winner.pawn) : LookTargets.Invalid;
            Find.LetterStack.ReceiveLetter(winner == null ? (majorSeason >= 0 ? $"{MajorName} over" : "Golf tournament over")
                : majorSeason >= 0 ? $"{winner.name} wins the {MajorName}" : $"{winner.name} wins the golf tournament",
                sb.ToString().TrimEnd(), winner == null ? LetterDefOf.NeutralEvent : LetterDefOf.PositiveEvent, look);
        }

        private Thing SpawnTrophy(TournamentEntry winner)
        {
            bool major = majorSeason >= 0 && GolfDefOf.ColonyGolf_MajorTrophy != null;
            var trophy = (Building_GolfTrophy)ThingMaker.MakeThing(major ? GolfDefOf.ColonyGolf_MajorTrophy : GolfDefOf.ColonyGolf_Trophy);
            trophy.Engrave(winner.name, number, winner.strokes, winner.ToPar, courseHoles,
                GenDate.DateFullStringAt(GenTicks.TicksAbs, Find.WorldGrid.LongLatOf(map.Tile)),
                major ? MajorName : null, major ? majorSeason : -1);
            trophy.SetFaction(Faction.OfPlayer);
            Thing minified = trophy.MakeMinified();
            IntVec3 near = winner.pawn != null && winner.pawn.Spawned && winner.pawn.Map == map ? winner.pawn.Position
                : (GolfCourseComponent.For(map)?.CourseTees().FirstOrDefault()?.Position ?? map.Center);
            if (GenPlace.TryPlaceThing(minified, near, map, ThingPlaceMode.Near, out Thing placed)) return placed;
            return null;
        }

        /// <summary>Keep a permanent record of this tournament for the history window.</summary>
        private void Archive(bool calledOff, string reason)
        {
            List<TournamentEntry> standings = Standings();
            TournamentEntry winner = calledOff ? null : standings.FirstOrDefault(e => e.finished);
            var rec = new TournamentRecord
            {
                number = number,
                absTicks = GenTicks.TicksAbs,
                date = GenDate.DateFullStringAt(GenTicks.TicksAbs, Find.WorldGrid.LongLatOf(map.Tile)),
                courseHoles = courseHoles,
                coursePar = coursePar,
                fieldSize = entries.Count,
                calledOff = calledOff,
                callOffReason = reason,
                hasStandings = true,
                winnerName = winner?.name,
                winnerId = winner?.pawn?.GetUniqueLoadID(),
                winnerStrokes = winner != null ? winner.strokes : 0,
                winnerToPar = winner != null ? winner.ToPar : 0,
                hasWinningScore = winner != null,
                majorName = MajorName,
                majorSeason = majorSeason,
                standings = standings.ConvertAll(TournamentStanding.From),
            };
            rec.headline = rec.MakeHeadline();
            if (results == null) results = new List<TournamentRecord>();
            if (history == null) history = new List<string>();
            results.Insert(0, rec);
            history.Insert(0, rec.headline);
        }

        /// <summary>v0.9: file a visiting golfers' scorecard with the history (newest first).</summary>
        public void AddVisitRecord(TournamentRecord rec)
        {
            if (rec == null) return;
            if (results == null) results = new List<TournamentRecord>();
            rec.isVisit = true;
            results.Insert(0, rec);
        }

        /// <summary>v1.1: a stay's guest scorecard. Kept with the visits, but only the newest few so busy hotels don't flood the list.</summary>
        public void AddGuestRecord(TournamentRecord rec, int keep)
        {
            if (rec == null) return;
            AddVisitRecord(rec);
            int seen = 0;
            for (int i = 0; i < results.Count; i++)
            {
                if (results[i] == null || !results[i].IsGuests) continue;
                if (++seen > keep) { results.RemoveAt(i); i--; }
            }
        }

        /// <summary>The newest real tournament (not a visit), or null.</summary>
        public TournamentRecord LastTournament => results?.FirstOrDefault(r => r != null && !r.isVisit);

        public int TournamentCount => results?.Count(r => r != null && !r.isVisit) ?? 0;
        public int VisitCount => results?.Count(r => r != null && r.isVisit) ?? 0;

        /// <summary>Summary line for the history window: totals, most titles, best winning score.</summary>
        public string HistorySummary()
        {
            string visits = VisitCount == 0 ? "" : VisitCount == 1 ? "   |   1 visit" : $"   |   {VisitCount} visits";
            var results = this.results?.Where(r => r != null && !r.isVisit).ToList();
            if (results == null || results.Count == 0) return "No tournaments have been held on this map yet." + visits;
            int finished = 0, called = 0;
            var titles = new Dictionary<string, int>();
            bool anyScore = false;
            int bestToPar = 0;
            int bestNumber = 0;
            string bestName = null;
            foreach (TournamentRecord r in results)
            {
                if (r.calledOff) { called++; continue; }
                finished++;
                if (string.IsNullOrEmpty(r.winnerName)) continue;
                if (!titles.ContainsKey(r.winnerName)) titles[r.winnerName] = 0;
                titles[r.winnerName]++;
                if (r.hasWinningScore && (!anyScore || r.winnerToPar < bestToPar
                    || (r.winnerToPar == bestToPar && r.number > bestNumber)))
                {
                    anyScore = true;
                    bestToPar = r.winnerToPar;
                    bestNumber = r.number;
                    bestName = r.winnerName;
                }
            }
            string total = results.Count == 1 ? "1 tournament" : results.Count + " tournaments";
            int majors = results.Count(r => !r.calledOff && !string.IsNullOrEmpty(r.majorName));
            if (majors > 0) total += $" ({majors} {(majors == 1 ? "major" : "majors")})";
            if (called > 0) total += $", {called} called off";
            string most = "no titles yet";
            if (titles.Count > 0)
            {
                int top = 0;
                var names = new List<string>();
                foreach (var kv in titles)
                {
                    if (kv.Value > top) { top = kv.Value; names.Clear(); names.Add(kv.Key); }
                    else if (kv.Value == top) names.Add(kv.Key);
                }
                names.Sort();
                string who = names.Count == 1 ? names[0] : names.Count == 2 ? names[0] + " and " + names[1] : string.Join(", ", names);
                most = $"most titles: {who} ({top})";
            }
            string best = !anyScore ? "no winning scores recorded"
                : $"best winning score: {GolfUtility.ToParString(bestToPar)} (#{bestNumber}, {bestName})";
            return $"{total}   |   {most}   |   {best}{visits}";
        }

        // ---------------------------------------------------------------- dev

        public void DevSkipCooldown() => lastEndTick = -9999999;

        /// <summary>Dev: forget that this season's major was held, so it can be held again.</summary>
        public void DevResetMajor()
        {
            lastMajorSeason = -1;
            promptedSeason = -1;
        }

        public override void ExposeData()
        {
            base.ExposeData();
            Scribe_Values.Look(ref active, "active", false);
            Scribe_Values.Look(ref startTick, "startTick", 0);
            Scribe_Values.Look(ref endTick, "endTick", 0);
            Scribe_Values.Look(ref number, "number", 0);
            Scribe_Values.Look(ref layout, "layout");
            Scribe_Values.Look(ref coursePar, "coursePar", 0);
            Scribe_Values.Look(ref courseHoles, "courseHoles", 0);
            Scribe_Collections.Look(ref entries, "entries", LookMode.Deep);
            Scribe_Collections.Look(ref spectators, "spectators", LookMode.Value);
            Scribe_Values.Look(ref lastEndTick, "lastEndTick", -9999999);
            Scribe_Values.Look(ref autoTournaments, "autoTournaments", true);
            Scribe_Values.Look(ref pauseState, "pauseState");
            Scribe_Values.Look(ref leaderId, "leaderId");
            Scribe_Collections.Look(ref history, "history", LookMode.Value);
            Scribe_Collections.Look(ref results, "results", LookMode.Deep);
            Scribe_Values.Look(ref majorSeason, "majorSeason", -1);
            Scribe_Values.Look(ref lastMajorSeason, "lastMajorSeason", -1);
            Scribe_Values.Look(ref lastMajorTick, "lastMajorTick", -99999999);
            Scribe_Values.Look(ref promptedSeason, "promptedSeason", -1);
            Scribe_Values.Look(ref promptedTick, "promptedTick", -99999999);
            if (Scribe.mode == LoadSaveMode.PostLoadInit)
            {
                if (entries == null) entries = new List<TournamentEntry>();
                if (spectators == null) spectators = new HashSet<string>();
                if (history == null) history = new List<string>();
                if (results == null) results = new List<TournamentRecord>();
                // v0.6 and earlier only saved a short list of headlines. Turn those
                // into records so the history window has something to show.
                if (results.Count == 0 && history.Count > 0)
                {
                    foreach (string line in history)
                        results.Add(TournamentRecord.FromLegacyLine(line));
                }
            }
        }
    }
}
