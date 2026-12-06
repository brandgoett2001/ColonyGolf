using RimWorld;
using UnityEngine;
using Verse;

namespace ColonyGolf
{
    /// <summary>
    /// The four seasonal majors. One per season: Spring Open, Summer Championship,
    /// Autumn Classic, Winter Invitational. Seasons come from vanilla's local season for
    /// the map's latitude; worlds with a permanent season fall back to the four quadrums
    /// (Aprimay, Jugust, Septober, Decembary).
    /// </summary>
    public static class GolfSeasons
    {
        public static readonly string[] MajorNames = { "Spring Open", "Summer Championship", "Autumn Classic", "Winter Invitational" };
        public static readonly string[] SeasonWords = { "spring", "summer", "autumn", "winter" };

        /// <summary>A season is 15 days. Majors are held on days 2 to 13 of it (days 1 to 12 counting from zero).</summary>
        public const int FirstMajorDay = 1;
        public const int LastMajorDay = 12;
        /// <summary>A season is never longer than this, so an old major can't block a new season's.</summary>
        public const int SeasonTicks = GenDate.TicksPerDay * 30;

        /// <summary>Accent colors: spring green, summer gold, autumn orange, winter ice blue.</summary>
        public static Color AccentColor(int index)
        {
            switch (index)
            {
                case 0: return new Color(0.58f, 0.88f, 0.55f);
                case 1: return new Color(1f, 0.86f, 0.35f);
                case 2: return new Color(0.96f, 0.62f, 0.30f);
                case 3: return new Color(0.62f, 0.82f, 1f);
                default: return new Color(1f, 0.86f, 0.4f);
            }
        }

        public static string MajorName(int index) => index >= 0 && index < MajorNames.Length ? MajorNames[index] : null;
        public static string SeasonWord(int index) => index >= 0 && index < SeasonWords.Length ? SeasonWords[index] : "season";

        /// <summary>0 spring, 1 summer, 2 autumn, 3 winter.</summary>
        public static int Index(Map map)
        {
            switch (GenLocalDate.Season(map))
            {
                case Season.Spring: return 0;
                case Season.Summer: return 1;
                case Season.Fall: return 2;
                case Season.Winter: return 3;
            }
            Quadrum q = GenDate.Quadrum(GenTicks.TicksAbs, Find.WorldGrid.LongLatOf(map.Tile).x);
            switch (q)
            {
                case Quadrum.Aprimay: return 0;
                case Quadrum.Jugust: return 1;
                case Quadrum.Septober: return 2;
                case Quadrum.Decembary: return 3;
            }
            return 0;
        }

        /// <summary>Day of the season, counting from 0.</summary>
        public static int DayOfSeason(Map map)
        {
            Season s = GenLocalDate.Season(map);
            bool normal = s == Season.Spring || s == Season.Summer || s == Season.Fall || s == Season.Winter;
            return normal ? GenLocalDate.DayOfSeason(map) : GenLocalDate.DayOfQuadrum(map);
        }
    }
}
