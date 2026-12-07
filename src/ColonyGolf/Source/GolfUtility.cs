using System.Collections.Generic;
using System.Linq;
using RimWorld;
using UnityEngine;
using Verse;

namespace ColonyGolf
{
    /// <summary>Shared golf math: par, XP, results and leaderboard text.</summary>
    public static class GolfUtility
    {
        /// <summary>A tee and hole closer than this can't be linked.</summary>
        public const float MinHoleDistance = 4f;

        // Straight-line distance (in cells) limits for each par.
        public const float Par3MaxDistance = 14f;
        public const float Par4MaxDistance = 28f;

        /// <summary>Shots this short (in cells) are putts: the ball rolls instead of flying.</summary>
        public const float PuttDistance = 4f;

        public static int ParForDistance(float cells)
        {
            if (cells <= Par3MaxDistance) return 3;
            if (cells <= Par4MaxDistance) return 4;
            return 5;
        }

        /// <summary>True if the pawn has the Golf Enthusiast trait.</summary>
        /// <summary>
        /// Casual golf is for the colony's own people only: free colonists and
        /// slaves of the colony. Visitors, traders, quest lodgers, prisoners
        /// and guests are excluded (tees are not forbidden to them by default).
        /// </summary>
        public static bool MayPlayGolf(Pawn pawn)
        {
            if (pawn == null || pawn.Dead || pawn.Faction != Faction.OfPlayer) return false;
            if (pawn.IsPrisoner || pawn.IsQuestLodger()) return false;
            return pawn.IsFreeColonist || pawn.IsSlaveOfColony;
        }

        public static bool IsEnthusiast(Pawn pawn) =>
            pawn?.story?.traits != null && GolfDefOf.ColonyGolf_GolfEnthusiast != null
            && pawn.story.traits.HasTrait(GolfDefOf.ColonyGolf_GolfEnthusiast);

        /// <summary>Golf Enthusiasts get more recreation out of golf.</summary>
        public static float JoyFactor(Pawn pawn) => IsEnthusiast(pawn) ? 1.4f : 1f;

        /// <summary>XP for one completed hole, scaled by the pawn's global learning factor.</summary>
        public static int XpForRound(Pawn pawn, int par, int strokes)
        {
            float xp = 120f + Mathf.Max(0, par - strokes) * 40f;
            if (strokes == 1) xp += 200f;
            float learning = pawn.GetStatValue(StatDefOf.GlobalLearningFactor);
            if (IsEnthusiast(pawn)) learning *= 1.5f; // Golf Enthusiast trait
            return Mathf.Max(10, Mathf.RoundToInt(xp * learning));
        }

        /// <summary>Plain golf name for a hole score, e.g. "birdie" (used in inspect text).</summary>
        public static string ResultName(int par, int strokes)
        {
            if (strokes == 1) return "hole in one";
            switch (strokes - par)
            {
                case int d when d <= -3: return "albatross";
                case -2: return "eagle";
                case -1: return "birdie";
                case 0: return "par";
                case 1: return "bogey";
                case 2: return "double bogey";
                default: return "triple bogey+";
            }
        }

        /// <summary>The floating text shown when the ball drops in the cup.</summary>
        public static string ResultMoteText(int par, int strokes)
        {
            if (strokes == 1) return "Hole in one!";
            if (strokes >= GolfShot.MaxStrokes(par)) return "Picked up";
            switch (strokes - par)
            {
                case int d when d <= -3: return "Albatross!";
                case -2: return "Eagle!";
                case -1: return "Birdie!";
                case 0: return "Par";
                case 1: return "Bogey";
                default: return "Double bogey+";
            }
        }

        /// <summary>Green under par, white at par, amber over par, gold for a hole in one.</summary>
        public static Color ResultColor(int toPar, bool holeInOne = false)
        {
            if (holeInOne) return new Color(1f, 0.85f, 0.25f);
            if (toPar < 0) return new Color(0.45f, 1f, 0.45f);
            if (toPar == 0) return Color.white;
            return new Color(1f, 0.75f, 0.4f);
        }

        public static string ToParString(float toPar, bool decimals = false)
        {
            if (Mathf.Abs(toPar) < 0.05f) return "E"; // "even" par
            string num = decimals ? toPar.ToString("0.0") : Mathf.RoundToInt(toPar).ToString();
            return toPar > 0 ? "+" + num : num;
        }

        /// <summary>
        /// Called the moment the last stroke of a hole is hit: records stats, levels up
        /// the golfer, gives a mood thought, and announces a hole in one.
        /// The result text itself floats up when the ball drops (see GolfBallRenderer).
        /// </summary>
        /// <param name="announceDelay">Ticks until the ball reaches the cup, so letters line up with it.</param>
        public static void FinishHole(Pawn pawn, Building_GolfTee tee, int par, int strokes, int announceDelay)
        {
            GolfTracker tracker = GolfTracker.Get;
            GolfRecord rec = tracker?.RecordFor(pawn);
            int toPar = strokes - par;
            bool holeInOne = strokes == 1;
            bool isPlayer = pawn.Faction == Faction.OfPlayer;

            if (rec != null)
            {
                rec.holesPlayed++;
                rec.totalStrokes += strokes;
                rec.totalToPar += toPar;
                rec.AddHoleResult(toPar);
                if (toPar < rec.bestToPar) rec.bestToPar = toPar;
                if (holeInOne) rec.holesInOne++;

                int levelsGained = rec.GainXp(XpForRound(pawn, par, strokes));
                if (levelsGained > 0 && isPlayer)
                {
                    Messages.Message($"{pawn.LabelShortCap}'s golf level is now {rec.level}.",
                        pawn, MessageTypeDefOf.PositiveEvent, historical: false);
                }
            }

            bool newRecord = tee != null && tee.RecordRound(pawn, strokes);
            GiveMoodThought(pawn, par, strokes);
            tracker?.RefreshChampion(announce: true);

            int witnesses = holeInOne ? GolfPersonality.CheerHoleInOne(pawn) : 0;
            if (holeInOne && isPlayer)
            {
                string crowd = witnesses == 0 ? " Nobody saw it, which nobody will believe."
                    : witnesses == 1 ? " One lucky colonist saw it happen."
                    : $" {witnesses} colonists saw it and are still cheering.";
                Find.LetterStack.ReceiveLetter(
                    $"{pawn.LabelShortCap} sank a hole in one",
                    $"{pawn.LabelShortCap} just sank a hole in one on a par {par}!{crowd} The whole colony will be hearing about this for days.",
                    LetterDefOf.PositiveEvent,
                    new LookTargets(pawn),
                    delayTicks: Mathf.Max(0, announceDelay));
            }
            else if (newRecord && isPlayer)
            {
                Messages.Message($"New hole record: {pawn.LabelShortCap} scored {strokes} on a par {par}.",
                    pawn, MessageTypeDefOf.PositiveEvent, historical: false);
            }
        }

        /// <summary>
        /// Called when a golfer finishes every hole of the course in order.
        /// Partial rounds never reach this.
        /// </summary>
        /// <summary>
        /// Records a full round. Returns " New course record!", " Personal best!" or "".
        /// With <paramref name="quiet"/> the caller posts its own message (tournaments).
        /// </summary>
        public static string FinishCourseRound(Pawn pawn, int strokes, int par, int holes, string layout, bool quiet = false)
        {
            int toPar = strokes - par;
            bool personalBest = GolfTracker.Get?.RecordFor(pawn)?.RecordRound(strokes, toPar, holes, layout) ?? false;
            bool courseRecord = GolfCourseComponent.For(pawn.Map)?.RecordRound(pawn, strokes, toPar, layout) ?? false;

            GolfTracker.Get?.RefreshChampion(announce: true);
            GolfPersonality.AfterRound(pawn, toPar, holes);
            var memories = pawn.needs?.mood?.thoughts?.memories;
            if (memories != null)
            {
                int stage = toPar < 0 ? 0 : toPar == 0 ? 1 : 2;
                memories.RemoveMemoriesOfDef(GolfDefOf.ColonyGolf_FinishedRound);
                memories.TryGainMemory(ThoughtMaker.MakeThought(GolfDefOf.ColonyGolf_FinishedRound, stage));
            }

            if (pawn.Spawned)
            {
                MoteMaker.ThrowText(pawn.DrawPos + new Vector3(0f, 0f, 0.9f), pawn.Map,
                    $"Round: {strokes} ({ToParString(toPar)})", ResultColor(toPar), 4f);
            }

            string extra = courseRecord ? " New course record!"
                : personalBest && (GolfTracker.Get?.RecordFor(pawn)?.fullRounds ?? 0) > 1 ? " Personal best!" : "";
            if (!quiet && pawn.Faction == Faction.OfPlayer)
            {
                string text = $"{pawn.LabelShortCap} finished a {holes}-hole round: {strokes} strokes ({ToParString(toPar)}, par {par}).{extra}";
                Messages.Message(text, pawn,
                    extra.Length > 0 ? MessageTypeDefOf.PositiveEvent : MessageTypeDefOf.SilentInput,
                    historical: false);
            }
            return extra;
        }

        /// <summary>v1.1: guests get the same hole mood as colonists (it feeds how happy they are with their stay).</summary>
        public static void GiveGuestMoodThought(Pawn pawn, int par, int strokes) => GiveMoodThought(pawn, par, strokes);

        private static void GiveMoodThought(Pawn pawn, int par, int strokes)
        {
            var memories = pawn.needs?.mood?.thoughts?.memories;
            if (memories == null) return;

            if (strokes == 1)
            {
                memories.TryGainMemory(GolfDefOf.ColonyGolf_HoleInOne);
                return;
            }

            // Stage 0 = under par, 1 = par, 2 = over par. Replace the old golf memory
            // so the mood always reflects the most recent hole.
            int stage = strokes < par ? 0 : strokes == par ? 1 : 2;
            memories.RemoveMemoriesOfDef(GolfDefOf.ColonyGolf_PlayedGolf);
            memories.TryGainMemory(ThoughtMaker.MakeThought(GolfDefOf.ColonyGolf_PlayedGolf, stage));
            // Masterwork or legendary clubs are a joy to swing.
            Apparel_GolfClubs clubs = GolfClubs.WornBy(pawn);
            if (clubs != null && clubs.Quality >= QualityCategory.Masterwork)
            {
                memories.RemoveMemoriesOfDef(GolfDefOf.ColonyGolf_FineClubs);
                memories.TryGainMemory(ThoughtMaker.MakeThought(GolfDefOf.ColonyGolf_FineClubs,
                    clubs.Quality == QualityCategory.Legendary ? 1 : 0));
            }
        }

        /// <summary>
        /// While a course tee or hole is selected: white lines from each cup to the
        /// next hole's tee, so the walking route of a round is visible.
        /// </summary>
        public static void DrawCoursePath(Map map)
        {
            var tees = GolfCourseComponent.For(map)?.CourseTees();
            if (tees == null) return;
            for (int i = 0; i + 1 < tees.Count; i++)
            {
                Building_GolfHole cup = tees[i].LinkedHole;
                if (cup != null) GenDraw.DrawLineBetween(cup.TrueCenter(), tees[i + 1].TrueCenter(), SimpleColor.White);
            }
        }

        public static void OpenLeaderboard(Map map)
        {
            Find.WindowStack.Add(new Dialog_GolfLeaderboard(map));
        }

        public static void OpenTournamentHistory(Map map)
        {
            Find.WindowStack.Add(new Dialog_GolfTournamentHistory(map));
        }

        /// <summary>One-line summary of the best golfer, for inspect panes.</summary>
        public static string TopGolferLine()
        {
            GolfTracker tracker = GolfTracker.Get;
            Pawn champ = tracker?.Champion;
            if (champ != null)
            {
                GolfRecord cr = tracker.RecordFor(champ, create: false);
                return $"Colony Champion: {champ.LabelShortCap} (form {cr?.FormString() ?? "-"} over the last {cr?.FormHoles ?? 0} holes, golf level {cr?.level ?? 0})";
            }
            GolfRecord top = tracker?.Ranked().FirstOrDefault();
            return top == null ? null : $"Top golfer: {top.pawnName} (form {top.FormString()}, golf level {top.level})";
        }

        /// <summary>A float menu for picking a cosmetic style; the current one is marked.</summary>
        public static void StyleMenu(string[] names, int current, System.Action<int> pick)
        {
            var options = new List<FloatMenuOption>();
            for (int i = 0; i < names.Length; i++)
            {
                int index = i;
                options.Add(new FloatMenuOption(index == current ? names[i] + " (current)" : names[i], () => pick(index)));
            }
            Find.WindowStack.Add(new FloatMenu(options));
        }

        /// <summary>Dev mode only: one float menu with every golf testing shortcut.</summary>
        public static void DevToolsMenu(Map map)
        {
            GolfTournamentComponent t = GolfTournamentComponent.For(map);
            var options = new List<FloatMenuOption>
            {
                new FloatMenuOption("Start a tournament now (skips the cooldown and danger checks)", () =>
                {
                    string why = t?.CannotStartReason(dev: true);
                    if (why != null) { Messages.Message(why, MessageTypeDefOf.RejectInput, historical: false); return; }
                    t.StartTournament(automatic: false);
                    OpenTournament(map);
                }),
                new FloatMenuOption("Finish the tournament now", () =>
                {
                    if (t == null || !t.Active) { Messages.Message("No tournament is running.", MessageTypeDefOf.RejectInput, historical: false); return; }
                    t.Finish();
                }),
                new FloatMenuOption("Start this season's major now (skips the cooldown and checks)", () =>
                {
                    string why = t?.CannotStartReason(dev: true);
                    if (why != null) { Messages.Message(why, MessageTypeDefOf.RejectInput, historical: false); return; }
                    t.DevResetMajor();
                    t.StartTournament(automatic: false, major: true);
                    OpenTournament(map);
                }),
                new FloatMenuOption("Weather: roll a new wind direction", () =>
                {
                    GolfWeatherComponent w = GolfWeatherComponent.For(map);
                    w?.DevRollWind();
                    Messages.Message("Wind now: " + GolfWeather.WindSummary(GolfWeather.Now(map)), MessageTypeDefOf.TaskCompletion, historical: false);
                }),
                new FloatMenuOption("Weather: soak the ground (full wet)", () =>
                {
                    GolfWeatherComponent.For(map)?.DevSetWet(1f);
                    Messages.Message("The course is soaked. It dries out over about 0.4 days.", MessageTypeDefOf.TaskCompletion, historical: false);
                }),
                new FloatMenuOption("Reset the automatic tournament cooldown", () =>
                {
                    t?.DevSkipCooldown();
                    Messages.Message("Tournament cooldown reset.", MessageTypeDefOf.TaskCompletion, historical: false);
                }),
                new FloatMenuOption("Visitors: send visiting golfers now (skips the weather, rack and cooldown checks)", () =>
                {
                    GolfVisitorComponent.For(map)?.DevSendVisitors();
                }),
                new FloatMenuOption("Visitors: end the visit now (pays for holes played)", () =>
                {
                    GolfVisitorComponent v = GolfVisitorComponent.For(map);
                    if (v == null || !v.VisitActive) { Messages.Message("No visitors are playing.", MessageTypeDefOf.RejectInput, historical: false); return; }
                    v.DevFinishVisit();
                }),
                new FloatMenuOption("Guests: who can golf right now (Hospitality / Hotels and Recreation)", () =>
                {
                    Find.WindowStack.Add(new Dialog_MessageBox(GolfGuestComponent.DevReport(map), title: "Guest golfers"));
                }),
                new FloatMenuOption("Visitors: reset the time between visits", () =>
                {
                    GolfVisitorComponent.For(map)?.DevResetCooldown();
                    Messages.Message("Visitor cooldown reset.", MessageTypeDefOf.TaskCompletion, historical: false);
                }),
                new FloatMenuOption("Visitors: show the course rating", () =>
                {
                    GolfVisitorComponent v = GolfVisitorComponent.For(map);
                    if (v == null) return;
                    v.RefreshQuality();
                    Find.WindowStack.Add(new Dialog_MessageBox(v.Quality.Breakdown() + $"\n\nAverage time between visits: about {v.MtbDays(v.Quality):0.#} days.\nCan host now: {v.CannotHostReason() ?? "yes"}."));
                }),
                new FloatMenuOption("Next tee shot by anyone is a hole in one", () =>
                {
                    GolfShot.DevForceAceNext = true;
                    Messages.Message("The next tee shot will be a hole in one.", MessageTypeDefOf.TaskCompletion, historical: false);
                }),
                new FloatMenuOption("Make two colonists golf rivals...", () => DevRivalMenu(null)),
                new FloatMenuOption("Give a colonist the Golf Enthusiast trait...", DevGiveEnthusiastMenu),
            };
            Find.WindowStack.Add(new FloatMenu(options));
        }

        private static void DevRivalMenu(Pawn first)
        {
            var options = new List<FloatMenuOption>();
            foreach (Pawn p in PawnsFinder.AllMaps_FreeColonists)
            {
                if (p == first) continue;
                Pawn pawn = p;
                options.Add(new FloatMenuOption(first == null ? $"{pawn.LabelShortCap}..." : $"{first.LabelShortCap} vs. {pawn.LabelShortCap}", () =>
                {
                    if (first == null) DevRivalMenu(pawn);
                    else GolfTracker.Get?.SetRivals(first, pawn, announce: true);
                }));
            }
            if (options.Count == 0) options.Add(new FloatMenuOption("(Need two colonists)", null));
            Find.WindowStack.Add(new FloatMenu(options));
        }

        public static void OpenTournament(Map map)
        {
            if (map == null) return;
            if (!Find.WindowStack.IsOpen<Dialog_GolfTournament>()) Find.WindowStack.Add(new Dialog_GolfTournament(map));
        }

        /// <summary>
        /// Hold a tournament: if this season's major is still open, offer the choice between
        /// an ordinary tournament and the major; otherwise just confirm an ordinary one.
        /// </summary>
        public static void ChooseTournament(Map map)
        {
            GolfTournamentComponent t = GolfTournamentComponent.For(map);
            if (t == null) return;
            if (t.CannotStartReason(dev: false) == null && t.MajorAvailable(out int season))
            {
                string major = GolfSeasons.MajorName(season);
                Find.WindowStack.Add(new FloatMenu(new List<FloatMenuOption>
                {
                    new FloatMenuOption($"The {major} (this {GolfSeasons.SeasonWord(season)}'s major: gold trophy, bigger mood boost)", () => ConfirmStartTournament(map, major: true)),
                    new FloatMenuOption("An ordinary tournament", () => ConfirmStartTournament(map)),
                }));
                return;
            }
            ConfirmStartTournament(map);
        }

        /// <summary>Asks to confirm, then starts a tournament.</summary>
        public static void ConfirmStartTournament(Map map, bool major = false)
        {
            GolfTournamentComponent t = GolfTournamentComponent.For(map);
            if (t == null) return;
            string why = t.CannotStartReason(dev: false);
            if (why != null)
            {
                Messages.Message(why, MessageTypeDefOf.RejectInput, historical: false);
                return;
            }
            int field = Mathf.Min(GolfTournamentComponent.MaxEntrants, map.mapPawns.FreeColonistsSpawned.Count(GolfTournamentComponent.CanEnter));
            string intro = major
                ? $"Hold the {GolfSeasons.MajorName(GolfSeasons.Index(map))} now? It's this season's major.\n\n"
                : "Hold a golf tournament now?\n\n";
            string text = intro + $"Up to {GolfTournamentComponent.MaxEntrants} colonists ({field} available) will each play one full round of the course, "
                + "in pairs (an odd field leaves one golfer playing solo). Golfers leave their work when it's their turn, so expect most of a day of lost work. "
                + "Play is postponed during danger, thunderstorms and extreme cold or heat, and paused at night; the event ends after two days of actual play at most.\n\n"
                + (major ? "The winner takes home a special gold trophy and a bigger mood boost; everyone who plays and anyone watching nearby gets a smaller one."
                         : "The winner gets an engraved trophy and a big mood boost; everyone who plays and anyone watching nearby gets a smaller one.");
            Find.WindowStack.Add(Dialog_MessageBox.CreateConfirmation(text, () =>
            {
                t.StartTournament(automatic: false, major: major);
                OpenTournament(map);
            }));
        }

        /// <summary>Dev mode only: give a colonist the Golf Enthusiast trait.</summary>
        public static void DevGiveEnthusiastMenu()
        {
            TraitDef def = GolfDefOf.ColonyGolf_GolfEnthusiast;
            var options = new List<FloatMenuOption>();
            foreach (Pawn p in PawnsFinder.AllMaps_FreeColonists)
            {
                if (p.story?.traits == null || p.story.traits.HasTrait(def)) continue;
                Pawn pawn = p;
                options.Add(new FloatMenuOption(pawn.LabelShortCap, () =>
                {
                    pawn.story.traits.GainTrait(new Trait(def, 0, true));
                    Messages.Message($"{pawn.LabelShortCap} is now a Golf Enthusiast.", pawn, MessageTypeDefOf.TaskCompletion, historical: false);
                }));
            }
            if (options.Count == 0) options.Add(new FloatMenuOption("(Every colonist already has it)", null));
            Find.WindowStack.Add(new FloatMenu(options));
        }
    }
}
