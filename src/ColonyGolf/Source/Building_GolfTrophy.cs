using RimWorld;
using Verse;

namespace ColonyGolf
{
    /// <summary>
    /// The tournament trophy: a small art piece engraved with the winner, the
    /// tournament number, the score and the date. Arrives packed up (minified)
    /// so the player can install it anywhere.
    /// </summary>
    public class Building_GolfTrophy : Building
    {
        private string winner;
        private int tournament;
        private int strokes;
        private int toPar;
        private int holes;
        private string date;
        private string majorName;      // v0.8: the seasonal major this trophy is for, if any
        private int majorSeason = -1;  // 0 spring, 1 summer, 2 autumn, 3 winter

        /// <summary>Major trophies show the season's ribbon colors.</summary>
        public override Graphic Graphic =>
            majorSeason >= 0 && majorSeason < GolfTextures.MajorTrophyGraphics.Count
                ? GolfTextures.MajorTrophyGraphics[majorSeason] : base.Graphic;

        public void Engrave(string winnerName, int tournamentNumber, int totalStrokes, int scoreToPar, int courseHoles, string dateText,
            string major = null, int season = -1)
        {
            majorName = major;
            majorSeason = season;
            winner = winnerName;
            tournament = tournamentNumber;
            strokes = totalStrokes;
            toPar = scoreToPar;
            holes = courseHoles;
            date = dateText;
        }

        public string Engraving => winner == null
            ? "The engraving plate is blank."
            : $"{(majorName != null ? $"Colony Golf {majorName}, tournament #{tournament}" : $"Colony Golf Tournament #{tournament}")}\nChampion: {winner}\n{strokes} strokes ({GolfUtility.ToParString(toPar)}) over {holes} {(holes == 1 ? "hole" : "holes")}\n{date}";

        public override string LabelNoCount => winner == null ? base.LabelNoCount : $"{base.LabelNoCount} ({winner})";

        public override string DescriptionFlavor => base.DescriptionFlavor + "\n\nThe plate reads:\n" + Engraving;

        public override string GetInspectString()
        {
            string b = base.GetInspectString();
            string e = winner == null ? null
                : majorName != null ? $"Engraved: {majorName} champion {winner} (tournament #{tournament}), {GolfUtility.ToParString(toPar)} ({strokes}), {date}"
                : $"Engraved: tournament #{tournament} champion {winner}, {GolfUtility.ToParString(toPar)} ({strokes}), {date}";
            if (e == null) return b;
            return b.NullOrEmpty() ? e : b + "\n" + e;
        }

        public override void ExposeData()
        {
            base.ExposeData();
            Scribe_Values.Look(ref winner, "winner");
            Scribe_Values.Look(ref tournament, "tournament", 0);
            Scribe_Values.Look(ref strokes, "strokes", 0);
            Scribe_Values.Look(ref toPar, "toPar", 0);
            Scribe_Values.Look(ref holes, "holes", 0);
            Scribe_Values.Look(ref date, "date");
            Scribe_Values.Look(ref majorName, "majorName");
            Scribe_Values.Look(ref majorSeason, "majorSeason", -1);
        }
    }
}
