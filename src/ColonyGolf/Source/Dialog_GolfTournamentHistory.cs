using System.Collections.Generic;
using RimWorld;
using UnityEngine;
using Verse;

namespace ColonyGolf
{
    /// <summary>
    /// Tournament history: a scrollable list of every past tournament on this map
    /// (newest first) and the full final standings of the one you pick.
    /// </summary>
    public class Dialog_GolfTournamentHistory : Window
    {
        private readonly Map map;
        private Vector2 listScroll;
        private Vector2 standingsScroll;
        private int selected; // index into the list shown (live visit first, then Results newest first)
        private bool liveKnown;
        private int liveCount;
        private const float RowHeight = 46f;
        private const float StandRow = 28f;

        public Dialog_GolfTournamentHistory(Map map)
        {
            this.map = map;
            doCloseX = true;
            doCloseButton = true;
            closeOnClickedOutside = true;
            absorbInputAroundWindow = true;
            draggable = true;
            selected = 0;
        }

        public override Vector2 InitialSize => new Vector2(1060f, 640f);

        public override void DoWindowContents(Rect inRect)
        {
            GolfTournamentComponent t = GolfTournamentComponent.For(map);
            IReadOnlyList<TournamentRecord> results = t?.Results;
            // v0.9: a visit underway is shown live at the top.
            // v1.1: guests of other mods (Hospitality / Hotels and Recreation) can be live at the same time.
            var lives = new List<TournamentRecord>();
            TournamentRecord live = GolfVisitorComponent.For(map)?.LiveRecord();
            if (live != null) lives.Add(live);
            TournamentRecord guestLive = GolfGuestComponent.For(map)?.LiveRecord();
            if (guestLive != null) lives.Add(guestLive);
            if (lives.Count > 0)
            {
                var withLive = new List<TournamentRecord>(lives);
                if (results != null) withLive.AddRange(results);
                results = withLive;
            }
            // Keep the same row selected when a live row appears or disappears above it.
            if (!liveKnown) { liveKnown = true; liveCount = lives.Count; }
            else if (lives.Count != liveCount)
            {
                selected = Mathf.Max(0, selected + (lives.Count - liveCount));
                liveCount = lives.Count;
            }
            int count = results?.Count ?? 0;
            if (selected >= count) selected = 0;

            float y = inRect.y;
            Text.Font = GameFont.Medium;
            Widgets.Label(new Rect(inRect.x, y, inRect.width, 34f), "Tournament History");
            y += 36f;
            Text.Font = GameFont.Small;
            GUI.color = new Color(0.8f, 0.8f, 0.8f);
            Widgets.Label(new Rect(inRect.x, y, inRect.width, 24f), t?.HistorySummary() ?? "No tournament data.");
            GUI.color = Color.white;
            y += 28f;
            Widgets.DrawLineHorizontal(inRect.x, y, inRect.width);
            y += 8f;

            // Leave room for the Close button.
            Rect body = new Rect(inRect.x, y, inRect.width, inRect.yMax - y - 50f);
            float leftW = 340f;
            Rect left = new Rect(body.x, body.y, leftW, body.height);
            Rect right = new Rect(left.xMax + 12f, body.y, body.width - leftW - 12f, body.height);
            Widgets.DrawMenuSection(left);
            Widgets.DrawMenuSection(right);

            if (count == 0)
            {
                GUI.color = Color.gray;
                Widgets.Label(left.ContractedBy(12f), "No tournaments have been held on this map yet.\n\nHold one from a course tee or the golf leaderboard, or leave Automatic tournaments on.");
                GUI.color = Color.white;
                return;
            }

            DrawList(left.ContractedBy(4f), results);
            DrawDetail(right.ContractedBy(8f), results[selected]);
        }

        private void DrawList(Rect rect, IReadOnlyList<TournamentRecord> results)
        {
            Rect view = new Rect(0f, 0f, rect.width - 16f, results.Count * RowHeight);
            Widgets.BeginScrollView(rect, ref listScroll, view);
            for (int i = 0; i < results.Count; i++)
            {
                TournamentRecord r = results[i];
                Rect row = new Rect(0f, i * RowHeight, view.width, RowHeight);
                if (i == selected) Widgets.DrawHighlightSelected(row);
                else if (i % 2 == 1) Widgets.DrawLightHighlight(row);
                Widgets.DrawHighlightIfMouseover(row);
                if (Widgets.ButtonInvisible(row)) selected = i;

                Text.Font = GameFont.Small;
                Text.Anchor = TextAnchor.MiddleLeft;
                if (r.calledOff) GUI.color = new Color(0.7f, 0.7f, 0.7f);
                else if (i == selected) GUI.color = Color.white;
                float tagWidth = r.IsMajor ? 138f : r.isVisit ? 70f : 0f;
                Rect title = new Rect(row.x + 8f, row.y + 2f, row.width - 12f - tagWidth, 22f);
                Widgets.Label(title, r.ListTitle().Truncate(title.width));
                if (r.IsMajor)
                {
                    // Majors wear a seasonal tag: MAJOR, in the season's color.
                    Text.Font = GameFont.Tiny;
                    Text.Anchor = TextAnchor.MiddleRight;
                    GUI.color = GolfSeasons.AccentColor(r.majorSeason);
                    Widgets.Label(new Rect(row.xMax - tagWidth - 4f, row.y + 3f, tagWidth, 20f), r.majorName.ToUpperInvariant().Truncate(tagWidth));
                    Text.Anchor = TextAnchor.MiddleLeft;
                    Text.Font = GameFont.Small;
                    GUI.color = r.calledOff ? new Color(0.7f, 0.7f, 0.7f) : Color.white;
                }
                else if (r.isVisit)
                {
                    // v0.9: visiting golfers' rounds wear a teal VISITORS tag.
                    Text.Font = GameFont.Tiny;
                    Text.Anchor = TextAnchor.MiddleRight;
                    GUI.color = VisitorColor;
                    Widgets.Label(new Rect(row.xMax - tagWidth - 4f, row.y + 3f, tagWidth, 20f), r.IsGuests ? "GUESTS" : "VISITORS");
                    Text.Anchor = TextAnchor.MiddleLeft;
                    Text.Font = GameFont.Small;
                    GUI.color = Color.white;
                }
                Text.Font = GameFont.Tiny;
                GUI.color = new Color(0.7f, 0.7f, 0.7f);
                Rect sub = new Rect(row.x + 8f, row.y + 22f, row.width - 12f, 20f);
                Widgets.Label(sub, r.ListSub().Truncate(sub.width));
                GUI.color = Color.white;
                Text.Anchor = TextAnchor.UpperLeft;
                Text.Font = GameFont.Small;
            }
            Widgets.EndScrollView();
        }

        private void DrawDetail(Rect rect, TournamentRecord r)
        {
            float y = rect.y;
            Text.Font = GameFont.Medium;
            string head = r.calledOff ? $"Tournament #{r.number} (called off)" : $"Tournament #{r.number}";
            if (r.IsMajor) head = $"{r.majorName}: " + head;
            if (r.IsMajor) GUI.color = GolfSeasons.AccentColor(r.majorSeason);
            if (r.isVisit)
            {
                head = r.IsGuests ? $"Guests from {r.visitFaction ?? "afar"}" : $"Visitors from {r.visitFaction ?? "afar"}";
                GUI.color = VisitorColor;
            }
            Widgets.Label(new Rect(rect.x, y, rect.width, 28f), r.number > 0 || r.isVisit ? head : "Past tournament");
            GUI.color = Color.white;
            y += 30f;
            Text.Font = GameFont.Small;
            GUI.color = new Color(0.8f, 0.8f, 0.8f);
            string info = r.ListSub();
            if (r.isVisit)
            {
                string mood = string.IsNullOrEmpty(r.visitUnhappy) ? "left happy" : $"left unhappy ({r.visitUnhappy})";
                string gw = r.visitGoodwill == 0 ? "" : $", goodwill {(r.visitGoodwill > 0 ? "+" : "")}{r.visitGoodwill}";
                if (r.IsGuests)
                    info = (r.visitLive ? "Guests golfing now (live scorecard; not a tournament)" : $"Guests (not a tournament): paid {r.visitPaid} silver in green fees")
                        + (string.IsNullOrEmpty(r.visitSource) ? "" : $", via {r.visitSource}") + "   |   " + info;
                else if (r.visitLive)
                    info = "Visiting golfers, playing now (live scorecard; not a tournament)   |   " + info;
                else
                    info = $"Visiting golfers (not a tournament): paid {r.visitPaid} silver{gw}, {mood}   |   " + info;
            }
            else if (!r.calledOff && !string.IsNullOrEmpty(r.winnerName))
            {
                string score = r.hasWinningScore
                    ? $"{r.winnerName} won at {GolfUtility.ToParString(r.winnerToPar)}"
                      + (r.winnerStrokes > 0 ? $" ({r.winnerStrokes} strokes)" : "")
                    : $"{r.winnerName} won";
                info = score + (string.IsNullOrEmpty(info) ? "" : "   |   " + info);
            }
            Widgets.Label(new Rect(rect.x, y, rect.width, 40f), info);
            GUI.color = Color.white;
            y += 44f;

            if (!r.hasStandings || r.standings == null || r.standings.Count == 0)
            {
                GUI.color = new Color(0.85f, 0.8f, 0.6f);
                Widgets.Label(new Rect(rect.x, y, rect.width, 80f),
                    "Full standings were not recorded for this tournament (it was played before Tournament History kept them).\n\n"
                    + "New tournaments will show every golfer's final score here.");
                GUI.color = Color.white;
                return;
            }

            // Scorecard legend.
            Text.Font = GameFont.Tiny;
            float lx = rect.x;
            lx = LegendSwatch(lx, y, AceColor, "Ace (boxed)");
            lx = LegendSwatch(lx, y, EagleColor, "Eagle or better");
            lx = LegendSwatch(lx, y, BirdieColor, "Birdie");
            lx = LegendSwatch(lx, y, Color.clear, "Par");
            lx = LegendSwatch(lx, y, BogeyColor, "Bogey");
            LegendSwatch(lx, y, DoubleColor, "Double bogey+");
            Text.Font = GameFont.Small;
            y += 22f;

            int holeCount = 0;
            List<int> pars = null;
            foreach (TournamentStanding e in r.standings)
            {
                int n = e.holeStrokes?.Count ?? 0;
                if (n > holeCount) holeCount = n;
                if (e.holePars != null && (pars == null || e.holePars.Count > pars.Count)) pars = e.holePars;
            }
            if (r.courseHoles > holeCount) holeCount = r.courseHoles;
            holeCount = Mathf.Clamp(holeCount, 0, GolfCourseComponent.MaxHoles * 2);

            // Columns: Pos, Golfer, one per hole, Total, To par, Status.
            float avail = rect.width - 16f;
            float fixedW = PosW + TotalW + ToParW + StatusW;
            float holeW = holeCount == 0 ? 0f : Mathf.Clamp((avail - fixedW - MinNameW) / holeCount, MinHoleW, MaxHoleW);
            float nameW = Mathf.Max(MinNameW, avail - fixedW - holeW * holeCount);
            float tableW = fixedW + nameW + holeW * holeCount; // wider than avail = scroll sideways
            var layout = new Layout { nameW = nameW, holeW = holeW, holes = holeCount };

            // Header and par row (clipped and shifted with the horizontal scroll).
            Rect headRect = new Rect(rect.x, y, avail, 44f);
            Widgets.BeginGroup(headRect);
            float hx = -standingsScroll.x;
            DrawHeader(new Rect(hx, 0f, tableW, 22f), layout);
            DrawParRow(new Rect(hx, 22f, tableW, 22f), layout, pars, r.coursePar);
            Widgets.EndGroup();
            y += 44f;
            Widgets.DrawLineHorizontal(rect.x, y, avail);
            y += 3f;

            Rect outRect = new Rect(rect.x, y, rect.width, rect.yMax - y);
            bool sideways = tableW > outRect.width - 16f + 0.5f;
            float rowsH = r.standings.Count * StandRow;
            Rect view = new Rect(0f, 0f, Mathf.Max(outRect.width - 16f, tableW), rowsH);
            Widgets.BeginScrollView(outRect, ref standingsScroll, view, showScrollbars: true);
            int pos = 0;
            int shown = 0;
            int? lastToPar = null;
            for (int i = 0; i < r.standings.Count; i++)
            {
                TournamentStanding e = r.standings[i];
                pos++;
                bool tied = e.finished && lastToPar == e.ToPar && e.holesDone > 0;
                if (!tied) shown = pos;
                bool tiedNext = i + 1 < r.standings.Count && r.standings[i + 1].finished
                    && r.standings[i + 1].holesDone == e.holesDone && r.standings[i + 1].ToPar == e.ToPar && e.finished;
                if (e.finished) lastToPar = e.ToPar;

                Rect row = new Rect(0f, i * StandRow, tableW, StandRow);
                if (i % 2 == 1) Widgets.DrawLightHighlight(row);
                bool winner = e.finished && i == 0 && !r.calledOff && !r.isVisit;
                bool dead = IsDeceased(e);
                if (winner) Widgets.DrawBoxSolid(row, new Color(1f, 0.86f, 0.4f, 0.18f));
                Color color = dead ? new Color(0.55f, 0.55f, 0.55f)
                    : winner ? new Color(1f, 0.86f, 0.4f)
                    : e.role == "visitor" ? VisitorColor
                    : e.role == "challenger" ? new Color(1f, 0.86f, 0.55f)
                    : e.withdrawn || !e.finished ? new Color(0.7f, 0.7f, 0.7f)
                    : Color.white;
                string posText = e.holesDone == 0 ? "-" : ((tied || tiedNext) ? "T" : "") + shown;
                string total = e.holesDone == 0 ? "-" : e.strokes.ToString();
                string toPar = e.holesDone == 0 ? "-" : GolfUtility.ToParString(e.ToPar);
                string status = e.finished ? "Done" : e.holesDone == 0 ? "DNS" : "DNF";
                if (e.role == "challenger") status = e.note == "won the match" ? "Won" : e.note == "lost the match" ? "Lost" : e.note == "halved the match" ? "Tied" : "Match";
                else if (e.role == "visitor" && !e.finished && e.holesDone > 0) status = "Part";
                string name = e.name + (dead ? " (deceased)" : "") + (winner ? " (winner)" : "");

                float x = row.x;
                Cell(new Rect(x, row.y, PosW, row.height), posText, color, TextAnchor.MiddleLeft); x += PosW;
                Rect nameRect = new Rect(x, row.y, nameW, row.height);
                Cell(nameRect, name, color, TextAnchor.MiddleLeft); x += nameW;
                if (Text.CalcSize(name).x > nameRect.width - 6f) TooltipHandler.TipRegion(nameRect, name);
                for (int h = 0; h < holeCount; h++)
                {
                    Rect c = new Rect(x, row.y, holeW, row.height);
                    DrawHoleCell(c, e, h, pars);
                    x += holeW;
                }
                Cell(new Rect(x, row.y, TotalW, row.height), total, color, TextAnchor.MiddleCenter); x += TotalW;
                Color parColor = e.holesDone == 0 ? color : e.ToPar < 0 ? BirdieText : e.ToPar > 0 ? BogeyText : color;
                Cell(new Rect(x, row.y, ToParW, row.height), toPar, parColor, TextAnchor.MiddleCenter); x += ToParW;
                Rect st = new Rect(x, row.y, StatusW, row.height);
                Cell(st, status, color, TextAnchor.MiddleLeft);
                if (e.role == "challenger")
                {
                    TooltipHandler.TipRegion(st, "Your colonist's match against a visitor, over the holes both played.");
                }
                else if (!e.finished)
                {
                    string why = e.holesDone == 0 ? "Did not start" : $"Did not finish ({e.holesDone} {(e.holesDone == 1 ? "hole" : "holes")} played)";
                    if (!string.IsNullOrEmpty(e.note)) why += $": {e.note}";
                    TooltipHandler.TipRegion(st, why);
                }
                if (e.holesDone > 0 && e.holeStrokes != null && e.holeStrokes.Count > 0)
                {
                    TooltipHandler.TipRegion(new Rect(row.x, row.y, PosW + nameW, row.height), HoleTooltip(e));
                }
            }
            Widgets.EndScrollView();
            if (sideways)
            {
                GUI.color = Color.gray;
                Text.Font = GameFont.Tiny;
                Widgets.Label(new Rect(rect.x, rect.yMax + 2f, rect.width, 16f), "Scroll sideways for more holes.");
                Text.Font = GameFont.Small;
                GUI.color = Color.white;
            }
        }

        // ---- Scorecard ----------------------------------------------------------

        private const float PosW = 38f;
        private const float MinNameW = 110f;
        private const float MinHoleW = 24f;
        private const float MaxHoleW = 34f;
        private const float TotalW = 46f;
        private const float ToParW = 50f;
        private const float StatusW = 50f;

        private static readonly Color VisitorColor = new Color(0.45f, 0.88f, 0.85f);
        private static readonly Color AceColor = new Color(1f, 0.8f, 0.2f, 0.55f);
        private static readonly Color EagleColor = new Color(1f, 0.78f, 0.25f, 0.38f);
        private static readonly Color BirdieColor = new Color(0.35f, 0.85f, 0.35f, 0.32f);
        private static readonly Color BogeyColor = new Color(0.95f, 0.45f, 0.35f, 0.22f);
        private static readonly Color DoubleColor = new Color(0.9f, 0.25f, 0.2f, 0.42f);
        private static readonly Color BirdieText = new Color(0.55f, 1f, 0.55f);
        private static readonly Color BogeyText = new Color(1f, 0.6f, 0.5f);

        private struct Layout
        {
            public float nameW, holeW;
            public int holes;
        }

        private static void Cell(Rect r, string text, Color color, TextAnchor anchor)
        {
            TextAnchor old = Text.Anchor;
            Text.Anchor = anchor;
            GUI.color = color;
            Rect inner = anchor == TextAnchor.MiddleLeft ? new Rect(r.x + 4f, r.y, r.width - 6f, r.height) : r;
            Widgets.Label(inner, text.Truncate(inner.width));
            GUI.color = Color.white;
            Text.Anchor = old;
        }

        private static void DrawHeader(Rect row, Layout l)
        {
            Color c = new Color(0.75f, 0.75f, 0.75f);
            float x = row.x;
            Cell(new Rect(x, row.y, PosW, row.height), "Pos", c, TextAnchor.MiddleLeft); x += PosW;
            Cell(new Rect(x, row.y, l.nameW, row.height), "Golfer", c, TextAnchor.MiddleLeft); x += l.nameW;
            for (int h = 0; h < l.holes; h++)
            {
                Cell(new Rect(x, row.y, l.holeW, row.height), (h + 1).ToString(), c, TextAnchor.MiddleCenter);
                x += l.holeW;
            }
            Cell(new Rect(x, row.y, TotalW, row.height), "Total", c, TextAnchor.MiddleCenter); x += TotalW;
            Cell(new Rect(x, row.y, ToParW, row.height), "To par", c, TextAnchor.MiddleCenter); x += ToParW;
            Cell(new Rect(x, row.y, StatusW, row.height), "", c, TextAnchor.MiddleLeft);
        }

        private static void DrawParRow(Rect row, Layout l, List<int> pars, int coursePar)
        {
            Widgets.DrawBoxSolid(row, new Color(1f, 1f, 1f, 0.06f));
            Color c = new Color(0.85f, 0.85f, 0.7f);
            float x = row.x + PosW;
            Cell(new Rect(x, row.y, l.nameW, row.height), "Par", c, TextAnchor.MiddleLeft); x += l.nameW;
            int sum = 0;
            for (int h = 0; h < l.holes; h++)
            {
                int p = pars != null && h < pars.Count ? pars[h] : 0;
                sum += p;
                Cell(new Rect(x, row.y, l.holeW, row.height), p > 0 ? p.ToString() : "-", c, TextAnchor.MiddleCenter);
                x += l.holeW;
            }
            int total = coursePar > 0 ? coursePar : sum;
            Cell(new Rect(x, row.y, TotalW, row.height), total > 0 ? total.ToString() : "-", c, TextAnchor.MiddleCenter);
        }

        private static void DrawHoleCell(Rect c, TournamentStanding e, int h, List<int> pars)
        {
            if (e.holeStrokes == null || h >= e.holeStrokes.Count)
            {
                Cell(c, "-", new Color(0.45f, 0.45f, 0.45f), TextAnchor.MiddleCenter);
                return;
            }
            int strokes = e.holeStrokes[h];
            if (strokes <= 0)
            {
                // v0.9: a hole a visitor skipped (unreachable) or a challenger didn't play.
                Cell(c, "-", new Color(0.45f, 0.45f, 0.45f), TextAnchor.MiddleCenter);
                TooltipHandler.TipRegion(c, $"Hole {h + 1}: not played");
                return;
            }
            int par = e.holePars != null && h < e.holePars.Count && e.holePars[h] > 0 ? e.holePars[h]
                : pars != null && h < pars.Count ? pars[h] : 0;
            Rect box = c.ContractedBy(2f);
            Color text = Color.white;
            string tip = $"Hole {h + 1}: {strokes} {(strokes == 1 ? "stroke" : "strokes")}";
            if (strokes == 1)
            {
                Widgets.DrawBoxSolid(box, AceColor);
                GUI.color = new Color(1f, 0.9f, 0.4f);
                Widgets.DrawBox(box, 2);
                GUI.color = Color.white;
                text = new Color(1f, 0.95f, 0.7f);
                tip += par > 0 ? $", par {par}: HOLE IN ONE!" : ": HOLE IN ONE!";
            }
            else if (par > 0)
            {
                int d = strokes - par;
                if (d <= -2) Widgets.DrawBoxSolid(box, EagleColor);
                else if (d == -1) Widgets.DrawBoxSolid(box, BirdieColor);
                else if (d == 1) Widgets.DrawBoxSolid(box, BogeyColor);
                else if (d >= 2) Widgets.DrawBoxSolid(box, DoubleColor);
                text = d < 0 ? new Color(0.85f, 1f, 0.85f) : d > 0 ? new Color(1f, 0.85f, 0.8f) : Color.white;
                tip += $", par {par} ({GolfUtility.ResultName(par, strokes)}, {GolfUtility.ToParString(d)})";
            }
            Cell(c, strokes.ToString(), text, TextAnchor.MiddleCenter);
            TooltipHandler.TipRegion(c, tip);
        }

        private static float LegendSwatch(float x, float y, Color color, string label)
        {
            Rect sw = new Rect(x, y + 4f, 12f, 12f);
            if (color.a > 0f) Widgets.DrawBoxSolid(sw, color);
            GUI.color = new Color(0.6f, 0.6f, 0.6f);
            Widgets.DrawBox(sw, 1);
            GUI.color = new Color(0.8f, 0.8f, 0.8f);
            float w = Text.CalcSize(label).x;
            Widgets.Label(new Rect(x + 16f, y + 1f, w + 4f, 18f), label);
            GUI.color = Color.white;
            return x + 16f + w + 14f;
        }

        private static string HoleTooltip(TournamentStanding e)
        {
            var parts = new List<string>();
            int n = e.holeStrokes.Count;
            for (int i = 0; i < n; i++)
            {
                int s = e.holeStrokes[i];
                if (s <= 0) { parts.Add($"Hole {i + 1}: not played"); continue; }
                if (e.holePars != null && i < e.holePars.Count && e.holePars[i] > 0)
                    parts.Add($"Hole {i + 1}: {s} (par {e.holePars[i]}, {GolfUtility.ToParString(s - e.holePars[i])})");
                else
                    parts.Add($"Hole {i + 1}: {s}");
            }
            return string.Join("\n", parts.ToArray());
        }

        private static bool IsDeceased(TournamentStanding e)
        {
            if (string.IsNullOrEmpty(e.pawnId)) return false;
            GolfRecord rec = GolfTracker.Get?.RecordById(e.pawnId);
            if (rec != null) return rec.deceased;
            return false;
        }
    }
}
