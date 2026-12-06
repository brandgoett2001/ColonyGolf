using System.Collections.Generic;
using System.Linq;
using RimWorld;
using UnityEngine;
using Verse;

namespace ColonyGolf
{
    /// <summary>Live tournament scoreboard. Non-modal, so the game keeps running behind it.</summary>
    public class Dialog_GolfTournament : Window
    {
        private readonly Map map;
        private Vector2 scroll;
        private const float RowHeight = 28f;

        private static readonly (string title, float width)[] Columns =
        {
            ("Pos", 44f), ("Golfer", 0f), ("Thru", 70f), ("To par", 70f), ("Strokes", 70f), ("Status", 230f),
        };

        public Dialog_GolfTournament(Map map)
        {
            this.map = map;
            doCloseX = true;
            closeOnClickedOutside = false;
            absorbInputAroundWindow = false;
            preventCameraMotion = false;
            draggable = true;
        }

        public override Vector2 InitialSize => new Vector2(720f, 470f);

        public override void DoWindowContents(Rect inRect)
        {
            GolfTournamentComponent t = GolfTournamentComponent.For(map);
            if (t == null || t.Number == 0)
            {
                Close();
                return;
            }
            float y = inRect.y;
            Text.Font = GameFont.Medium;
            Widgets.Label(new Rect(inRect.x, y, inRect.width - 30f, 34f), (t.IsMajor || t.MajorName != null ? $"{t.MajorName}  (tournament #{t.Number})" : $"Golf Tournament #{t.Number}") + (t.Active ? "" : " (final)"));
            y += 36f;
            Text.Font = GameFont.Small;

            string line = $"{t.CourseHoles} {(t.CourseHoles == 1 ? "hole" : "holes")}, par {t.CoursePar}   |   ";
            if (!t.Active) line += "Finished";
            else if (t.PauseState == "danger") line += "Paused: the colony is in danger";
            else if (t.PauseState == "storm") line += "Postponed: thunderstorm";
            else if (t.PauseState == "weather") line += "Postponed: too cold or hot to play";
            else if (t.PauseState == "night") line += "Paused for the night";
            else line += $"In play, {t.TicksLeft.ToStringTicksToPeriod()} left";
            GUI.color = new Color(0.8f, 0.8f, 0.8f);
            Widgets.Label(new Rect(inRect.x, y, inRect.width, 24f), line);
            GUI.color = Color.white;
            y += 30f;

            float[] widths = Widths(inRect.width - 16f);
            DrawRow(new Rect(inRect.x, y, inRect.width - 16f, 24f), widths, Columns.Select(c => c.title).ToArray(), new Color(0.75f, 0.75f, 0.75f));
            y += 24f;
            Widgets.DrawLineHorizontal(inRect.x, y, inRect.width - 16f);
            y += 4f;

            List<TournamentEntry> standings = t.Standings();
            Rect outRect = new Rect(inRect.x, y, inRect.width, inRect.yMax - y - 44f);
            Rect viewRect = new Rect(0f, 0f, outRect.width - 16f, standings.Count * RowHeight);
            Widgets.BeginScrollView(outRect, ref scroll, viewRect);
            int pos = 0;
            int? lastToPar = null;
            int lastHoles = -1;
            int shownPos = 0;
            for (int i = 0; i < standings.Count; i++)
            {
                TournamentEntry e = standings[i];
                pos++;
                // Ties share a position (T2).
                bool tied = e.holesDone > 0 && lastToPar == e.ToPar && lastHoles == e.holesDone;
                if (!tied) shownPos = pos;
                bool tiedNext = i + 1 < standings.Count && standings[i + 1].holesDone == e.holesDone && standings[i + 1].holesDone > 0 && standings[i + 1].ToPar == e.ToPar;
                lastToPar = e.ToPar;
                lastHoles = e.holesDone;

                Rect row = new Rect(0f, i * RowHeight, viewRect.width, RowHeight);
                if (i % 2 == 1) Widgets.DrawLightHighlight(row);
                bool playing = t.Active && GolfTournamentComponent.IsPlayingNow(e.pawn);
                if (playing) Widgets.DrawBoxSolid(row, new Color(0.3f, 0.6f, 0.3f, 0.18f));

                string posText = e.holesDone == 0 ? "-" : ((tied || tiedNext) ? "T" : "") + shownPos;
                string thru = e.finished ? "F" : e.holesDone == 0 ? "-" : e.holesDone.ToString();
                string toPar = e.holesDone == 0 ? "-" : GolfUtility.ToParString(e.ToPar);
                string strokes = e.holesDone == 0 ? "-" : e.strokes.ToString();
                string status = Status(t, e, playing);
                Color color = e.withdrawn ? new Color(0.55f, 0.55f, 0.55f)
                    : e.finished && i == 0 ? new Color(1f, 0.86f, 0.4f) : Color.white;
                string name = e.name + (GolfTracker.Get?.RivalOf(e.pawn) != null ? "  (rival)" : "");
                DrawRow(row, widths, new[] { posText, name, thru, toPar, strokes, status }, color);
                if (e.holesDone > 0)
                {
                    float x = row.x + widths[0] + widths[1] + widths[2];
                    Rect parCell = new Rect(x + 4f, row.y, widths[3] - 6f, row.height);
                    Widgets.DrawBoxSolid(new Rect(parCell.x - 2f, row.y + 6f, 3f, row.height - 12f), GolfUtility.ResultColor(e.ToPar));
                    GUI.color = Color.white;
                }
            }
            Widgets.EndScrollView();

            // Bottom buttons.
            Rect close = new Rect(inRect.xMax - 120f, inRect.yMax - 35f, 120f, 35f);
            if (Widgets.ButtonText(close, "Close")) Close();
            if (t.Active)
            {
                Rect cancel = new Rect(inRect.x, inRect.yMax - 35f, 170f, 35f);
                if (Widgets.ButtonText(cancel, "Call off tournament"))
                {
                    Find.WindowStack.Add(Dialog_MessageBox.CreateConfirmation(
                        "Call off the golf tournament? Nobody wins, and the golfers go back to work. Rounds already finished still count on the leaderboard.",
                        () => t.Cancel("called off by the colony"), destructive: true));
                }
            }
            float left = inRect.x + (t.Active ? 180f : 0f);
            Rect board = new Rect(left, inRect.yMax - 35f, 150f, 35f);
            if (Widgets.ButtonText(board, "Golf leaderboard")) GolfUtility.OpenLeaderboard(map);
            Rect past = new Rect(board.xMax + 10f, inRect.yMax - 35f, 150f, 35f);
            if (Widgets.ButtonText(past, "Past tournaments")) GolfUtility.OpenTournamentHistory(map);
        }

        private static string Status(GolfTournamentComponent t, TournamentEntry e, bool playing)
        {
            if (e.finished) return "Finished";
            if (e.withdrawn) return "Withdrew" + (e.note != null ? $" ({e.note})" : "");
            if (!t.Active) return "Did not finish";
            if (playing) return $"Playing hole {e.holesDone + 1}";
            if (t.PauseState != null) return "Waiting (play paused)";
            if (e.note != null) return e.holesDone == 0 ? $"Not started ({e.note})" : $"Off the course ({e.note})";
            return e.holesDone == 0 ? "Waiting to tee off" : $"Waiting for hole {e.holesDone + 1}";
        }

        private static float[] Widths(float total)
        {
            float fixedSum = Columns.Sum(c => c.width);
            return Columns.Select(c => c.width > 0f ? c.width : Mathf.Max(120f, total - fixedSum)).ToArray();
        }

        private static void DrawRow(Rect row, float[] widths, string[] cells, Color color)
        {
            TextAnchor old = Text.Anchor;
            Text.Anchor = TextAnchor.MiddleLeft;
            GUI.color = color;
            float x = row.x;
            for (int c = 0; c < cells.Length; c++)
            {
                Rect cell = new Rect(x + 4f, row.y, widths[c] - 6f, row.height);
                Widgets.Label(cell, cells[c].Truncate(cell.width));
                x += widths[c];
            }
            GUI.color = Color.white;
            Text.Anchor = old;
        }
    }
}
