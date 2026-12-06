using System.Collections.Generic;
using System.Linq;
using RimWorld;
using UnityEngine;
using Verse;

namespace ColonyGolf
{
    /// <summary>
    /// The colony golf leaderboard: a table of every golfer, plus the map's
    /// course summary and course record at the top.
    /// </summary>
    public class Dialog_GolfLeaderboard : Window
    {
        private readonly Map map;
        private Vector2 scroll;

        private const float RowHeight = 30f;
        private const float HeaderHeight = 26f;

        // Column titles and widths (the golfer name column takes the leftover space).
        private static readonly (string title, float width, string tip)[] Columns =
        {
            ("#", 34f, null),
            ("Golfer", 0f, null),
            ("Level", 56f, "Golf level, 0 to 20."),
            ("XP", 96f, "XP toward the next golf level."),
            ("Holes", 60f, "Holes played, on the course or not."),
            ("Form", 64f, "Form: average score per hole over the last 18 holes, relative to par (E means even par). This decides the ranking. Hover a golfer's Form for their lifetime average."),
            ("Avg", 60f, "Lifetime average score per hole, relative to par."),
            ("Best hole", 76f, "Best single-hole score, relative to par."),
            ("Rounds", 64f, "Full course rounds finished. Partial rounds don't count."),
            ("Best round", 150f, "Best full course round: strokes (relative to par), course length."),
            ("Aces", 50f, "Holes in one."),
            ("Titles", 54f, "Golf tournaments won."),
            ("Clubs", 92f, "The golf club set this golfer is wearing, by quality. Better clubs hit farther and straighter, and putt better. No set means improvised clubs (a small penalty). Hover a golfer's clubs for the exact effect."),
            ("Hands / Eyes", 104f, "Manipulation and Sight right now. Manipulation helps distance and putting; Sight helps aim."),
        };

        public Dialog_GolfLeaderboard(Map map)
        {
            this.map = map;
            doCloseX = true;
            doCloseButton = true;
            closeOnClickedOutside = true;
            absorbInputAroundWindow = true;
            draggable = true;
        }

        public override Vector2 InitialSize => new Vector2(1220f, 640f);

        public override void DoWindowContents(Rect inRect)
        {
            float y = inRect.y;

            Text.Font = GameFont.Medium;
            Widgets.Label(new Rect(inRect.x, y, inRect.width, 36f), "Colony Golf Leaderboard");
            y += 38f;

            Text.Font = GameFont.Small;
            Widgets.Label(new Rect(inRect.x, y, inRect.width, 24f), CourseSummary());
            y += 26f;

            GolfTracker tracker = GolfTracker.Get;
            List<KeyValuePair<string, GolfRecord>> ranked = tracker?.RankedWithIds() ?? new List<KeyValuePair<string, GolfRecord>>();
            string records = RecordsLine(ranked);
            if (records != null)
            {
                GUI.color = new Color(0.8f, 0.8f, 0.8f);
                Widgets.Label(new Rect(inRect.x, y, inRect.width, 24f), records);
                GUI.color = Color.white;
            }
            y += 26f;
            string rivalry = tracker?.RivalryLine();
            GolfTournamentComponent tournament = GolfTournamentComponent.For(map);
            string status = TournamentStatus(tournament);
            string info = (rivalry != null ? "Rivalry: " + rivalry : "No golf rivalry yet") + "   |   " + status;
            GUI.color = new Color(0.8f, 0.8f, 0.8f);
            Widgets.Label(new Rect(inRect.x, y, inRect.width, 24f), info.Truncate(inRect.width));
            y += 24f;
            // v0.8: this season's major and the course conditions.
            string major = tournament?.MajorStatus();
            GolfConditions cond = GolfWeather.Now(map);
            string wet = GolfWeather.WetWord(cond);
            string weather = "Wind: " + GolfWeather.WindSummary(cond) + (wet != null ? "   |   " + wet : "")
                + (cond.thunder ? "   |   Thunderstorm" : cond.fog > 0.05f ? "   |   Fog" : "");
            Widgets.Label(new Rect(inRect.x, y, inRect.width, 24f), ((major != null ? major + "   |   " : "") + weather).Truncate(inRect.width));
            GUI.color = Color.white;
            y += 28f;
            DrawTournamentButtons(inRect, tournament);
            string championId = tracker?.ChampionId;
            RefreshPawnLookup(ranked);
            if (ranked.Count == 0)
            {
                GUI.color = Color.gray;
                Widgets.Label(new Rect(inRect.x, y + 10f, inRect.width, 80f),
                    "Nobody has finished a hole yet.\n\nBuild a golf tee and a golf hole, then let your colonists relax. They'll play during recreation time.");
                GUI.color = Color.white;
                return;
            }

            float[] widths = ColumnWidths(inRect.width - 16f);

            // Header row.
            DrawRow(new Rect(inRect.x, y, inRect.width - 16f, HeaderHeight), widths,
                Columns.Select(c => c.title).ToArray(), header: true);
            y += HeaderHeight;
            Widgets.DrawLineHorizontal(inRect.x, y, inRect.width - 16f);
            y += 4f;

            // Body rows, scrollable. Leave room for the Close button.
            Rect outRect = new Rect(inRect.x, y, inRect.width, inRect.yMax - y - 50f);
            Rect viewRect = new Rect(0f, 0f, outRect.width - 16f, ranked.Count * RowHeight);
            Widgets.BeginScrollView(outRect, ref scroll, viewRect);
            for (int i = 0; i < ranked.Count; i++)
            {
                GolfRecord r = ranked[i].Value;
                livingPawns.TryGetValue(ranked[i].Key, out Pawn pawn);
                bool dead = pawn == null && r.deceased;
                bool champion = !dead && pawn != null && championId != null && ranked[i].Key == championId;
                string currentLayout = GolfCourseComponent.For(map)?.LayoutSignature();
                bool oldLayoutRound = r.HasRound && r.bestRoundLayout != null && r.bestRoundLayout != currentLayout;
                Rect row = new Rect(0f, i * RowHeight, viewRect.width, RowHeight);
                if (i % 2 == 1) Widgets.DrawLightHighlight(row);
                Widgets.DrawHighlightIfMouseover(row);

                string rank = r.Qualified ? (i + 1).ToString() : "-";
                string xp = r.level >= GolfRecord.MaxLevel ? "max" : $"{r.xp} / {r.XpToNext}";
                string[] cells =
                {
                    rank, r.pawnName + (tracker.IsRivalId(ranked[i].Key) ? "  (rival)" : ""), r.level.ToString(), xp, r.holesPlayed.ToString(),
                    r.FormString(), r.AverageToParString(), r.BestHoleString(), r.fullRounds.ToString(),
                    r.BestRoundString() + (oldLayoutRound ? " *" : ""), r.holesInOne > 0 ? r.holesInOne.ToString() : "-",
                    r.tournamentWins > 0 ? r.tournamentWins.ToString() : "-",
                    dead || pawn == null ? "-" : GolfClubs.ShortLabel(pawn),
                    dead ? "Deceased" : BodyString(pawn),
                };
                // The champion gets a gold row and a crown next to their name; the dead are grayed out.
                if (champion) GUI.color = new Color(1f, 0.86f, 0.4f);
                else if (dead) GUI.color = new Color(0.55f, 0.55f, 0.55f);
                DrawRow(row, widths, cells, header: false, nameIndent: champion ? 24f : 0f);
                GUI.color = Color.white;
                // Hover the Hands / Eyes cell for details (unconscious, too injured to golf...).
                if (!dead && pawn != null)
                {
                    float bodyX = row.x + widths.Take(widths.Length - 1).Sum();
                    Rect body = new Rect(bodyX, row.y, widths[widths.Length - 1], RowHeight);
                    TooltipHandler.TipRegion(body, BodyTip(pawn));
                    float clubsX = bodyX - widths[widths.Length - 2];
                    TooltipHandler.TipRegion(new Rect(clubsX, row.y, widths[widths.Length - 2], RowHeight), GolfClubs.Tooltip(pawn));
                }
                if (oldLayoutRound)
                {
                    float roundX = row.x + widths.Take(9).Sum();
                    TooltipHandler.TipRegion(new Rect(roundX, row.y, widths[9], RowHeight),
                        "* Played on an earlier version of the course (holes or pars have changed since).");
                }
                {
                    float formX = row.x + widths.Take(5).Sum();
                    string formTip = $"Form: {r.FormString()} per hole over the last {r.FormHoles} {(r.FormHoles == 1 ? "hole" : "holes")}.\nLifetime average: {r.AverageToParString()} over {r.holesPlayed} holes.";
                    if (r.recentToPar.Count < r.FormHoles)
                        formTip += "\n\nSome of these holes were played before v0.5.1 kept hole-by-hole history, so they count at the golfer's older average until 18 new holes are played.";
                    TooltipHandler.TipRegion(new Rect(formX, row.y, widths[5], RowHeight), formTip);
                    if (!r.Qualified)
                    {
                        TooltipHandler.TipRegion(new Rect(row.x, row.y, widths[0], RowHeight),
                            $"Unranked: {r.holesPlayed} of {GolfRecord.QualifyHoles} holes needed to be ranked or become Colony Champion.");
                    }
                }
                if (dead)
                {
                    TooltipHandler.TipRegion(new Rect(row.x + widths[0], row.y, widths[1], RowHeight),
                        $"{r.pawnName} has died. Their scores stay on the leaderboard, but they can't be Colony Champion.");
                }
                if (champion)
                {
                    Rect crown = new Rect(row.x + widths[0] + 2f, row.y + (RowHeight - 20f) / 2f, 20f, 20f);
                    GUI.DrawTexture(crown, GolfTextures.Crown);
                    TooltipHandler.TipRegion(crown, ChampionRule);
                }
            }
            Widgets.EndScrollView();
        }

        private const string ChampionRule =
            "Colony Golf Champion: the best golfer in the colony, with a mood boost.\n\n"
            + "How it's picked: among living colonists who have played at least 9 holes, the lowest Form wins "
            + "(average score per hole over their last 18 holes). Ties go to the higher golf level, then the better lifetime average. "
            + "There's only a champion once two or more colonists qualify. The leaderboard is ranked the same way.";

        private static string TournamentStatus(GolfTournamentComponent t)
        {
            if (t == null) return "";
            if (t.Active) return t.IsMajor ? $"{t.MajorName} underway" : $"Tournament #{t.Number} underway";
            string line;
            if (!t.autoTournaments) line = "Automatic tournaments off";
            else
            {
                int left = t.CooldownLeft;
                line = left > 0 ? $"Next automatic tournament: not for {left.ToStringTicksToPeriod()}" : "An automatic tournament could happen any morning";
            }
            return line;
        }

        /// <summary>Bottom-left buttons: tournament, automatic toggle, history.</summary>
        private void DrawTournamentButtons(Rect inRect, GolfTournamentComponent t)
        {
            if (t == null) return;
            float y = inRect.yMax - 35f;
            // The window's own Close button sits in the middle; these go on either side.
            Rect b1 = new Rect(inRect.x, y, 180f, 35f);
            if (Widgets.ButtonText(b1, t.Active ? "Tournament scoreboard" : "Hold a tournament"))
            {
                if (t.Active) GolfUtility.OpenTournament(map);
                else GolfUtility.ChooseTournament(map);
            }
            Rect b2 = new Rect(b1.xMax + 12f, y + 6f, 200f, 24f);
            bool auto = t.autoTournaments;
            Widgets.CheckboxLabeled(b2, "Automatic tournaments", ref auto);
            t.autoTournaments = auto;
            TooltipHandler.TipRegion(b2, "When on, the colony sometimes holds a tournament by itself on a calm morning (at most once every 15 days).");
            Rect b3 = new Rect(inRect.xMax - 160f, y, 160f, 35f);
            if (Widgets.ButtonText(b3, "Past tournaments"))
            {
                GolfUtility.OpenTournamentHistory(map);
            }
        }

        // Pawn lookup, refreshed every couple of seconds instead of every frame.
        private readonly Dictionary<string, Pawn> livingPawns = new Dictionary<string, Pawn>();
        private float lookupTime = -999f;

        /// <summary>
        /// Finds each golfer's pawn. Living free colonists (on maps or caravans) are
        /// shown with their body stats. Golfers found dead (as a corpse or world pawn)
        /// are remembered as deceased. Anyone else (left the colony, captured) shows "Away".
        /// </summary>
        private void RefreshPawnLookup(List<KeyValuePair<string, GolfRecord>> ranked)
        {
            if (Time.realtimeSinceStartup - lookupTime < 2f) return;
            lookupTime = Time.realtimeSinceStartup;
            livingPawns.Clear();
            foreach (Pawn p in PawnsFinder.AllMapsCaravansAndTravellingTransporters_Alive_FreeColonists)
            {
                livingPawns[p.GetUniqueLoadID()] = p;
            }
            GolfTracker tracker = GolfTracker.Get;
            var wanted = new HashSet<string>(ranked.Select(kv => kv.Key).Where(k => !livingPawns.ContainsKey(k)));
            foreach (KeyValuePair<string, GolfRecord> kv in ranked)
            {
                if (livingPawns.ContainsKey(kv.Key)) kv.Value.deceased = false; // alive again (e.g. resurrected)
            }
            if (wanted.Count == 0) return;

            var dead = new List<Pawn>();
            foreach (Pawn p in PawnsFinder.AllMapsWorldAndTemporary_AliveOrDead)
            {
                if (p != null && p.Dead && wanted.Contains(p.GetUniqueLoadID())) dead.Add(p);
            }
            foreach (Map m in Find.Maps)
            {
                foreach (Thing t in m.listerThings.ThingsInGroup(ThingRequestGroup.Corpse))
                {
                    Pawn inner = (t as Corpse)?.InnerPawn;
                    if (inner != null && wanted.Contains(inner.GetUniqueLoadID())) dead.Add(inner);
                }
            }
            foreach (Pawn p in dead) tracker?.MarkDeceased(p);
        }

        private static string BodyString(Pawn pawn)
        {
            if (pawn == null) return "Away";
            if (pawn.health?.capacities == null) return "-";
            float m = pawn.health.capacities.GetLevel(PawnCapacityDefOf.Manipulation);
            float sight = pawn.health.capacities.GetLevel(PawnCapacityDefOf.Sight);
            string text = $"{m * 100f:0}% / {sight * 100f:0}%";
            if (pawn.Downed) text += " (downed)";
            return text;
        }

        private static string BodyTip(Pawn pawn)
        {
            if (pawn.health?.capacities == null) return "";
            float m = pawn.health.capacities.GetLevel(PawnCapacityDefOf.Manipulation);
            float sight = pawn.health.capacities.GetLevel(PawnCapacityDefOf.Sight);
            float consc = pawn.health.capacities.GetLevel(PawnCapacityDefOf.Consciousness);
            string tip = $"Manipulation {m * 100f:0}%: shot distance and putting.\nSight {sight * 100f:0}%: aim.";
            if (consc < 0.3f) tip += $"\nConsciousness is {consc * 100f:0}% (unconscious or sedated), which drops Manipulation too.";
            if (m < GolfShot.MinManipulationToPlay)
            {
                tip += $"\nCan't golf right now: needs at least {GolfShot.MinManipulationToPlay * 100f:0}% Manipulation.";
            }
            return tip;
        }

        /// <summary>Colony-wide records: most aces and best average.</summary>
        private static string RecordsLine(List<KeyValuePair<string, GolfRecord>> ranked)
        {
            var parts = new List<string>();
            GolfRecord aces = ranked.Select(kv => kv.Value).Where(r => r.holesInOne > 0)
                .OrderByDescending(r => r.holesInOne).FirstOrDefault();
            if (aces != null) parts.Add($"Most aces: {aces.pawnName} ({aces.holesInOne})");
            GolfRecord avg = ranked.Select(kv => kv.Value).Where(r => r.holesPlayed >= 9)
                .OrderBy(r => (float)r.totalToPar / r.holesPlayed).FirstOrDefault();
            if (avg != null) parts.Add($"Best average (9+ holes): {avg.pawnName} ({avg.AverageToParString()} per hole)");
            GolfRecord round = ranked.Select(kv => kv.Value).Where(r => r.HasRound)
                .OrderBy(r => r.bestRoundToPar).ThenByDescending(r => r.bestRoundHoles).FirstOrDefault();
            if (round != null) parts.Add($"Best round ever: {round.pawnName}, {round.BestRoundString()}");
            return parts.Count == 0 ? null : "Records: " + string.Join("   |   ", parts);
        }

        private string CourseSummary()
        {
            GolfCourseComponent course = GolfCourseComponent.For(map);
            List<Building_GolfTee> tees = course?.CourseTees();
            if (tees == null || tees.Count == 0)
            {
                return "No course yet. Select a golf tee and use \"Course hole\" to number holes into a course.";
            }
            string s = $"Course: {tees.Count} {(tees.Count == 1 ? "hole" : "holes")}, par {course.CoursePar(tees)}";
            string rec = course.RecordLine();
            if (rec != null) s += "   |   " + rec;
            else if (course.HasOldRecord) s += "   |   No full rounds on this layout yet (the course changed since the last one)";
            else s += "   |   No full rounds yet";
            if (course.RoundsCompleted > 0) s += $"   |   Rounds finished: {course.RoundsCompleted}";
            return s;
        }

        private static float[] ColumnWidths(float total)
        {
            float fixedSum = Columns.Sum(c => c.width);
            return Columns.Select(c => c.width > 0f ? c.width : Mathf.Max(100f, total - fixedSum)).ToArray();
        }

        private static void DrawRow(Rect row, float[] widths, string[] cells, bool header, float nameIndent = 0f)
        {
            TextAnchor oldAnchor = Text.Anchor;
            Text.Anchor = TextAnchor.MiddleLeft;
            float x = row.x;
            for (int c = 0; c < cells.Length; c++)
            {
                float indent = c == 1 ? nameIndent : 0f;
                Rect cell = new Rect(x + 4f + indent, row.y, widths[c] - 6f - indent, row.height);
                if (header)
                {
                    GUI.color = new Color(0.75f, 0.75f, 0.75f);
                    Widgets.Label(cell, cells[c]);
                    if (Columns[c].tip != null) TooltipHandler.TipRegion(cell, Columns[c].tip);
                    GUI.color = Color.white;
                }
                else
                {
                    Widgets.Label(cell, cells[c].Truncate(cell.width));
                }
                x += widths[c];
            }
            Text.Anchor = oldAnchor;
        }
    }
}
