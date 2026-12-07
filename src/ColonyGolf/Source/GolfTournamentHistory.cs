using System.Collections.Generic;
using System.Text.RegularExpressions;
using RimWorld;
using UnityEngine;
using Verse;

namespace ColonyGolf
{
    /// <summary>One golfer's final (or last known) card in a past tournament.</summary>
    public class TournamentStanding : IExposable
    {
        public string pawnId;
        public string name = "Unknown";
        public int holesDone;
        public int strokes;
        public int par;
        public bool finished;
        public bool withdrawn;
        public string note;
        public string role;              // v0.9: "visitor" or "challenger" on a visit scorecard, else null
        public List<int> holeStrokes = new List<int>();
        public List<int> holePars = new List<int>();

        public int ToPar => strokes - par;

        public static TournamentStanding From(TournamentEntry e)
        {
            return new TournamentStanding
            {
                pawnId = e.pawn?.GetUniqueLoadID(),
                name = e.name,
                holesDone = e.holesDone,
                strokes = e.strokes,
                par = e.par,
                finished = e.finished,
                withdrawn = e.withdrawn,
                note = e.note,
                holeStrokes = e.holeStrokes != null ? new List<int>(e.holeStrokes) : new List<int>(),
                holePars = e.holePars != null ? new List<int>(e.holePars) : new List<int>(),
            };
        }

        public void ExposeData()
        {
            Scribe_Values.Look(ref pawnId, "pawnId");
            Scribe_Values.Look(ref name, "name", "Unknown");
            Scribe_Values.Look(ref holesDone, "holesDone", 0);
            Scribe_Values.Look(ref strokes, "strokes", 0);
            Scribe_Values.Look(ref par, "par", 0);
            Scribe_Values.Look(ref finished, "finished", false);
            Scribe_Values.Look(ref withdrawn, "withdrawn", false);
            Scribe_Values.Look(ref note, "note");
            Scribe_Values.Look(ref role, "role");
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
    /// A finished or called-off tournament, kept forever for the history window.
    /// Older saves only have a one-line headline; those load with <see cref="hasStandings"/> false.
    /// </summary>
    public class TournamentRecord : IExposable
    {
        public int number;
        public long absTicks;
        public string date;
        public int courseHoles;
        public int coursePar;
        public int fieldSize;
        public bool calledOff;
        public string callOffReason;
        public bool hasStandings;
        public string winnerName;
        public string winnerId;
        public int winnerStrokes;
        public int winnerToPar;
        public bool hasWinningScore; // false when an old headline didn't include one
        public string majorName;     // v0.8: "Spring Open" etc. for a seasonal major, else null
        public int majorSeason = -1; // 0 spring, 1 summer, 2 autumn, 3 winter
        public bool IsMajor => !isVisit && !string.IsNullOrEmpty(majorName);
        // v0.9: a visiting golfers' round, kept with the tournaments but never counted as one.
        public bool isVisit;
        public bool visitLive;           // not saved: the visit underway, shown at the top of the list
        public string visitFaction;
        public int visitPaid;
        public int visitGoodwill;
        public string visitUnhappy;
        public string visitKind;         // v1.1: "guests" for Hospitality / Hotels and Recreation guests, else null (visiting golfers)
        public string visitSource;       // v1.1: which mod the guests came with
        public bool IsGuests => isVisit && visitKind == "guests";
        public List<TournamentStanding> standings = new List<TournamentStanding>();
        public string headline;

        public string MakeHeadline()
        {
            if (isVisit)
            {
                string best = hasWinningScore && !string.IsNullOrEmpty(winnerName) ? $", best {winnerName} {GolfUtility.ToParString(winnerToPar)}" : "";
                if (IsGuests) return $"Guests from {visitFaction ?? "afar"}{best}, green fees {visitPaid} silver";
                return $"Visitors from {visitFaction ?? "afar"}{best}, paid {visitPaid} silver";
            }
            string tag = IsMajor ? $" [{majorName}]" : "";
            if (calledOff) return $"#{number}{tag}: called off ({callOffReason})";
            if (string.IsNullOrEmpty(winnerName)) return $"#{number}{tag}: no finisher";
            string score = hasWinningScore ? GolfUtility.ToParString(winnerToPar) : "?";
            string when = string.IsNullOrEmpty(date) ? "" : $" ({date})";
            return $"#{number}{tag}: {winnerName} won at {score}{when}";
        }

        public string ListTitle()
        {
            if (IsGuests)
            {
                string who = hasWinningScore && !string.IsNullOrEmpty(winnerName)
                    ? $"{winnerName.Replace(" (guest pro)", "").Replace(" (guest)", "")}  {GolfUtility.ToParString(winnerToPar)}" : "no holes played";
                return visitLive ? $"Guests (live): {who}" : $"Guests: {who}";
            }
            if (isVisit && visitLive)
            {
                return !hasWinningScore || string.IsNullOrEmpty(winnerName) ? "Visitors: playing now"
                    : $"Visitors (live): {winnerName.Replace(" (visitor)", "").Replace(" (visiting pro)", "")}  {GolfUtility.ToParString(winnerToPar)}";
            }
            if (isVisit)
            {
                if (!hasWinningScore || string.IsNullOrEmpty(winnerName)) return "Visitors: no holes played";
                return $"Visitors: {winnerName.Replace(" (visitor)", "").Replace(" (visiting pro)", "")}  {GolfUtility.ToParString(winnerToPar)}";
            }
            if (calledOff) return $"#{number}  Called off";
            if (string.IsNullOrEmpty(winnerName)) return $"#{number}  No finisher";
            string score = hasWinningScore ? GolfUtility.ToParString(winnerToPar) : "won";
            return $"#{number}  {winnerName}  {score}";
        }

        public string ListSub()
        {
            var bits = new List<string>();
            if (!string.IsNullOrEmpty(date)) bits.Add(date);
            if (fieldSize > 0) bits.Add(fieldSize == 1 ? "1 golfer" : fieldSize + " golfers");
            if (courseHoles > 0) bits.Add(courseHoles == 1 ? "1 hole" : courseHoles + " holes" + (coursePar > 0 ? $", par {coursePar}" : ""));
            if (calledOff && !string.IsNullOrEmpty(callOffReason)) bits.Add(callOffReason);
            if (isVisit)
            {
                bits.Insert(0, visitFaction ?? (IsGuests ? "guests" : "visitors"));
                if (IsGuests && !string.IsNullOrEmpty(visitSource)) bits.Add(visitSource);
                if (visitLive) bits.Add("playing now");
                else bits.Add(visitPaid + (IsGuests ? " silver in fees" : " silver"));
                if (!string.IsNullOrEmpty(visitUnhappy)) bits.Add("unhappy (" + visitUnhappy + ")");
            }
            return bits.Count == 0 ? "Details not recorded" : string.Join("  ·  ", bits);
        }

        public void ExposeData()
        {
            Scribe_Values.Look(ref number, "number", 0);
            Scribe_Values.Look(ref absTicks, "absTicks", 0L);
            Scribe_Values.Look(ref date, "date");
            Scribe_Values.Look(ref courseHoles, "courseHoles", 0);
            Scribe_Values.Look(ref coursePar, "coursePar", 0);
            Scribe_Values.Look(ref fieldSize, "fieldSize", 0);
            Scribe_Values.Look(ref calledOff, "calledOff", false);
            Scribe_Values.Look(ref callOffReason, "callOffReason");
            Scribe_Values.Look(ref hasStandings, "hasStandings", false);
            Scribe_Values.Look(ref winnerName, "winnerName");
            Scribe_Values.Look(ref winnerId, "winnerId");
            Scribe_Values.Look(ref winnerStrokes, "winnerStrokes", 0);
            Scribe_Values.Look(ref winnerToPar, "winnerToPar", 0);
            Scribe_Values.Look(ref hasWinningScore, "hasWinningScore", false);
            Scribe_Values.Look(ref majorName, "majorName");
            Scribe_Values.Look(ref majorSeason, "majorSeason", -1);
            Scribe_Values.Look(ref isVisit, "isVisit", false);
            Scribe_Values.Look(ref visitFaction, "visitFaction");
            Scribe_Values.Look(ref visitPaid, "visitPaid", 0);
            Scribe_Values.Look(ref visitGoodwill, "visitGoodwill", 0);
            Scribe_Values.Look(ref visitUnhappy, "visitUnhappy");
            Scribe_Values.Look(ref visitKind, "visitKind");
            Scribe_Values.Look(ref visitSource, "visitSource");
            Scribe_Collections.Look(ref standings, "standings", LookMode.Deep);
            Scribe_Values.Look(ref headline, "headline");
            if (Scribe.mode == LoadSaveMode.PostLoadInit)
            {
                if (standings == null) standings = new List<TournamentStanding>();
                if (string.IsNullOrEmpty(headline)) headline = MakeHeadline();
            }
        }

        // "#1: Simpson won at -2 (15th of Jugust, 5500)"
        // "#2: no finisher"
        // "#3: called off (called off by the colony)"
        private static readonly Regex Won = new Regex(
            @"^#(\d+):\s+(.*) won at ([+\-]?\d+|E)\s+\((.+)\)\s*$", RegexOptions.Compiled);
        private static readonly Regex NoFinisher = new Regex(
            @"^#(\d+):\s+no finisher\s*$", RegexOptions.Compiled | RegexOptions.IgnoreCase);
        private static readonly Regex CalledOff = new Regex(
            @"^#(\d+):\s+called off\s+\((.*)\)\s*$", RegexOptions.Compiled | RegexOptions.IgnoreCase);

        public static TournamentRecord FromLegacyLine(string line)
        {
            var rec = new TournamentRecord { hasStandings = false, headline = line };
            if (string.IsNullOrEmpty(line)) return rec;
            Match m;
            if ((m = CalledOff.Match(line)).Success)
            {
                rec.number = int.Parse(m.Groups[1].Value);
                rec.calledOff = true;
                rec.callOffReason = m.Groups[2].Value;
                return rec;
            }
            if ((m = NoFinisher.Match(line)).Success)
            {
                rec.number = int.Parse(m.Groups[1].Value);
                return rec;
            }
            if ((m = Won.Match(line)).Success)
            {
                rec.number = int.Parse(m.Groups[1].Value);
                rec.winnerName = m.Groups[2].Value;
                rec.date = m.Groups[4].Value;
                string score = m.Groups[3].Value;
                rec.hasWinningScore = true;
                rec.winnerToPar = score == "E" ? 0 : int.Parse(score);
                return rec;
            }
            // Unknown format: keep the raw line so it still shows in the list.
            return rec;
        }
    }
}
