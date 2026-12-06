using System.Collections.Generic;
using System.Linq;
using Verse;

namespace ColonyGolf
{
    /// <summary>
    /// One colonist's golf history. Stored in <see cref="GolfTracker"/> instead of
    /// adding a new SkillDef, so the mod never touches the vanilla skill list.
    /// </summary>
    public class GolfRecord : IExposable
    {
        public const int MaxLevel = 20;
        public const int NoScore = int.MaxValue;

        public string pawnName = "Unknown";
        public int xp;              // XP earned toward the next level
        public int level;           // 0..20

        // Per-hole stats (any hole, on a course or not).
        public int holesPlayed;     // saved as "rounds" so v0.1 saves keep their count
        public int totalStrokes;
        public int totalToPar;      // sum of (strokes - par) over all holes
        public int bestToPar = NoScore; // best single-hole score relative to par
        public int holesInOne;

        // Full course rounds (v0.2). Partial rounds aren't counted here.
        public int fullRounds;
        public int bestRoundToPar = NoScore;
        public int bestRoundStrokes;
        public int bestRoundHoles;
        public string bestRoundLayout; // course layout the best round was played on (v0.4; null for older saves)

        // Set once the golfer is known to have died (v0.4). Kept on the leaderboard, grayed out.
        public bool deceased;

        public int tournamentWins;     // v0.5

        // Form (v0.5.1): to-par results of the most recent holes, oldest first.
        public const int FormWindow = 18;
        /// <summary>Holes a golfer must have played to be ranked (and to be Colony Champion).</summary>
        public const int QualifyHoles = 9;
        public List<int> recentToPar = new List<int>();

        public bool Qualified => holesPlayed >= QualifyHoles;

        public float LifetimeAverage => holesPlayed == 0 ? 0f : (float)totalToPar / holesPlayed;

        /// <summary>Holes that count toward form right now (up to the last 18).</summary>
        public int FormHoles => System.Math.Min(FormWindow, holesPlayed);

        /// <summary>
        /// Average score to par over the last 18 holes (or all holes, if fewer).
        /// Saves from before v0.5.1 have no hole history, so until 18 new holes are
        /// played, the missing holes are filled in at the golfer's lifetime average.
        /// </summary>
        public float RecentAverage
        {
            get
            {
                int window = FormHoles;
                if (window == 0) return 0f;
                int known = System.Math.Min(recentToPar.Count, window);
                float sum = 0f;
                for (int i = recentToPar.Count - known; i < recentToPar.Count; i++) sum += recentToPar[i];
                int missing = window - known;
                if (missing > 0)
                {
                    // Lifetime average of the holes *not* in the recorded history.
                    int olderHoles = holesPlayed - recentToPar.Count;
                    int olderToPar = totalToPar - recentToPar.Sum();
                    float olderAvg = olderHoles > 0 ? (float)olderToPar / olderHoles : LifetimeAverage;
                    sum += olderAvg * missing;
                }
                return sum / window;
            }
        }

        public void AddHoleResult(int toPar)
        {
            recentToPar.Add(toPar);
            if (recentToPar.Count > FormWindow) recentToPar.RemoveRange(0, recentToPar.Count - FormWindow);
        }

        public string FormString() => holesPlayed == 0 ? "-" : GolfUtility.ToParString(RecentAverage, decimals: true);

        /// <summary>
        /// Leaderboard order, best first: golfers with 9+ holes ahead of the rest, then
        /// lower recent average (last 18 holes), then higher level, then lower lifetime average.
        /// Averages are compared rounded to 0.01 so tiny float noise never decides it.
        /// </summary>
        public static int Compare(GolfRecord a, GolfRecord b)
        {
            if (a == b) return 0;
            if (a.Qualified != b.Qualified) return a.Qualified ? -1 : 1;
            int c = R(a.RecentAverage).CompareTo(R(b.RecentAverage));
            if (c != 0) return c;
            if (a.level != b.level) return b.level.CompareTo(a.level);
            c = R(a.LifetimeAverage).CompareTo(R(b.LifetimeAverage));
            if (c != 0) return c;
            return b.holesPlayed.CompareTo(a.holesPlayed);
        }

        private static int R(float v) => UnityEngine.Mathf.RoundToInt(v * 100f);

        public static readonly IComparer<GolfRecord> Comparer = Comparer<GolfRecord>.Create(Compare);

        /// <summary>XP needed to go from <paramref name="lvl"/> to lvl + 1.</summary>
        public static int XpToNextLevel(int lvl) => 200 + 150 * lvl;

        public int XpToNext => level >= MaxLevel ? 0 : XpToNextLevel(level);

        public bool HasRound => fullRounds > 0 && bestRoundToPar != NoScore;

        /// <summary>Adds XP and returns how many levels were gained.</summary>
        public int GainXp(int amount)
        {
            int gained = 0;
            if (level >= MaxLevel) return 0;
            xp += amount;
            while (level < MaxLevel && xp >= XpToNextLevel(level))
            {
                xp -= XpToNextLevel(level);
                level++;
                gained++;
            }
            if (level >= MaxLevel) xp = 0;
            return gained;
        }

        public string AverageToParString()
        {
            if (holesPlayed == 0) return "-";
            return GolfUtility.ToParString((float)totalToPar / holesPlayed, decimals: true);
        }

        public string BestHoleString() => bestToPar == NoScore ? "-" : GolfUtility.ToParString(bestToPar);

        /// <summary>e.g. "38 (+2), 9 holes", or "-" if no full round yet.</summary>
        public string BestRoundString()
        {
            if (!HasRound) return "-";
            return $"{bestRoundStrokes} ({GolfUtility.ToParString(bestRoundToPar)}), {bestRoundHoles} {(bestRoundHoles == 1 ? "hole" : "holes")}";
        }

        /// <summary>
        /// Records a finished full round. Returns true if it's this golfer's best.
        /// Lower score vs par wins; ties go to the longer course.
        /// </summary>
        public bool RecordRound(int strokes, int toPar, int holes, string layout = null)
        {
            fullRounds++;
            bool better = !HasRound || toPar < bestRoundToPar
                || (toPar == bestRoundToPar && holes > bestRoundHoles);
            if (better)
            {
                bestRoundToPar = toPar;
                bestRoundStrokes = strokes;
                bestRoundHoles = holes;
                bestRoundLayout = layout;
            }
            return better;
        }

        public void ExposeData()
        {
            Scribe_Values.Look(ref pawnName, "pawnName", "Unknown");
            Scribe_Values.Look(ref xp, "xp", 0);
            Scribe_Values.Look(ref level, "level", 0);
            Scribe_Values.Look(ref holesPlayed, "rounds", 0); // v0.1 name, kept for save compatibility
            Scribe_Values.Look(ref totalStrokes, "totalStrokes", 0);
            Scribe_Values.Look(ref totalToPar, "totalToPar", 0);
            Scribe_Values.Look(ref bestToPar, "bestToPar", NoScore);
            Scribe_Values.Look(ref holesInOne, "holesInOne", 0);
            Scribe_Values.Look(ref fullRounds, "fullRounds", 0);
            Scribe_Values.Look(ref bestRoundToPar, "bestRoundToPar", NoScore);
            Scribe_Values.Look(ref bestRoundStrokes, "bestRoundStrokes", 0);
            Scribe_Values.Look(ref bestRoundHoles, "bestRoundHoles", 0);
            Scribe_Values.Look(ref bestRoundLayout, "bestRoundLayout");
            Scribe_Values.Look(ref deceased, "deceased", false);
            Scribe_Values.Look(ref tournamentWins, "tournamentWins", 0);
            Scribe_Collections.Look(ref recentToPar, "recentToPar", LookMode.Value);
            if (Scribe.mode == LoadSaveMode.PostLoadInit && recentToPar == null) recentToPar = new List<int>();
        }
    }
}
