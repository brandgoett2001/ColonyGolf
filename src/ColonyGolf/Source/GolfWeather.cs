using System.Text;
using RimWorld;
using UnityEngine;
using Verse;

namespace ColonyGolf
{
    /// <summary>
    /// A snapshot of the course conditions on one map: wind, rain and wet ground,
    /// fog and storms. Plain data, cheap to build, safe to read from the shot model.
    /// </summary>
    public struct GolfConditions
    {
        /// <summary>The map's wind speed from vanilla (1.0 = 100%), capped at 2.5.</summary>
        public float windStrength;
        /// <summary>Direction the wind blows toward, in degrees: 0 = north (+z), 90 = east (+x).</summary>
        public float windToDeg;
        /// <summary>How soaked the ground is, 0 (dry) to 1 (squelching).</summary>
        public float wet;
        public bool raining;
        /// <summary>0 (clear) to 1 (thick fog).</summary>
        public float fog;
        public bool thunder;

        public Vector3 WindVector
        {
            get
            {
                float r = windToDeg * Mathf.Deg2Rad;
                return new Vector3(Mathf.Sin(r), 0f, Mathf.Cos(r));
            }
        }

        /// <summary>
        /// Where the wind pushes a ball that stays in the air for a carry of
        /// <paramref name="carry"/> cells: wind strength x 1.4 cells per second x airtime,
        /// and airtime grows with the carry (6 ticks plus 3.2 ticks per cell). Putts
        /// never leave the ground, so they are never pushed. Capped at 4.5 cells.
        /// </summary>
        public Vector3 Drift(float carry)
        {
            if (windStrength <= 0.01f || carry <= 0.01f) return Vector3.zero;
            float airSeconds = (GolfWeather.AirtimeOffsetTicks + GolfWeather.AirtimeTicksPerCell * carry) / 60f;
            Vector3 d = WindVector * (windStrength * GolfWeather.WindCellsPerSecond * airSeconds);
            float m = d.magnitude;
            return m > GolfWeather.MaxDrift ? d * (GolfWeather.MaxDrift / m) : d;
        }
    }

    /// <summary>Weather rules for golf: wind, wet ground, fog, storms and temperature comfort.</summary>
    public static class GolfWeather
    {
        // ---- Tuning -----------------------------------------------------------
        public const float WindCellsPerSecond = 1.4f;
        public const float AirtimeOffsetTicks = 6f;
        public const float AirtimeTicksPerCell = 3.2f;
        public const float MaxDrift = 4.5f;
        /// <summary>A golfer cancels this share of the expected drift by aiming off (skill 0 to 1).</summary>
        public static readonly FloatRange Compensation = new FloatRange(0.35f, 0.85f);
        /// <summary>Sd of the golfer's misjudgement of the wind, as a share of the drift (skill 0 to 1).</summary>
        public static readonly FloatRange CompensationNoise = new FloatRange(0.30f, 0.10f);

        public const float ColdThreshold = 5f;     // deg C outdoors: below this only warmly dressed golfers play
        public const float HeatThreshold = 38f;    // deg C outdoors: above this only golfers comfortable in the heat play
        public const float HeatMargin = 4f;        // a golfer's comfort range may fall this short of the heat
        public const float KeepPlayingSlack = 3f;  // golfers already out tolerate this much extra before they quit

        public const float FogPinVisibility = 26f; // cells: in fog nobody can see a pin farther than this

        // ---- Reading the weather ------------------------------------------------

        public static GolfConditions Now(Map map)
        {
            if (map == null) return default;
            GolfWeatherComponent comp = GolfWeatherComponent.For(map);
            return comp != null ? comp.Now() : default;
        }

        public static bool Thunder(Map map)
        {
            if (map?.weatherManager?.curWeather == null) return false;
            if (map.weatherManager.curWeather.defName.IndexOf("Thunderstorm", System.StringComparison.OrdinalIgnoreCase) >= 0) return true;
            return GameConditionDefOf.Flashstorm != null && map.gameConditionManager != null
                && map.gameConditionManager.ConditionIsActive(GameConditionDefOf.Flashstorm);
        }

        /// <summary>0 (clear) to 1 (thick fog), from vanilla's fog weathers or any weather that caps sight range.</summary>
        public static float FogAmount(Map map)
        {
            WeatherDef w = map?.weatherManager?.curWeather;
            if (w == null) return 0f;
            if (w.defName.IndexOf("Fog", System.StringComparison.OrdinalIgnoreCase) >= 0) return 1f;
            return w.maxRangeCap > 0f ? 0.7f : 0f;
        }

        /// <summary>The deepest snow at the midpoint of any tee-to-hole line (greens and tees are kept clear, so this reads the fairway).</summary>
        public static float CourseSnowDepth(Map map)
        {
            if (map?.snowGrid == null || map.snowGrid.TotalDepth <= 0f) return 0f;
            float best = 0f;
            foreach (Thing t in map.listerThings.ThingsOfDef(GolfDefOf.ColonyGolf_GolfTee))
            {
                if (!(t is Building_GolfTee tee) || tee.LinkedHole == null) continue;
                IntVec3 mid = new IntVec3((tee.Position.x + tee.LinkedHole.Position.x) / 2, 0, (tee.Position.z + tee.LinkedHole.Position.z) / 2);
                best = Mathf.Max(best, SnowDepthAt(map, mid));
            }
            return best;
        }

        public static float SnowDepthAt(Map map, IntVec3 c) => map?.snowGrid != null && c.InBounds(map) ? map.snowGrid.GetDepth(c) : 0f;

        // ---- Temperature comfort --------------------------------------------------

        /// <summary>
        /// Why this colonist shouldn't golf right now, or null if they can. A thunderstorm
        /// stops everyone. In extreme cold only golfers whose comfortable range reaches down
        /// to the outdoor temperature (dressed warmly) play; in extreme heat only golfers
        /// whose range reaches within 4 degrees of it. Golfers already out get 3 degrees of slack.
        /// </summary>
        public static string BlockReason(Pawn pawn, bool alreadyPlaying)
        {
            Map map = pawn?.MapHeld;
            if (map == null) return null;
            if (Thunder(map)) return "thunderstorm";
            if (map.mapTemperature == null) return null;
            float temp = map.mapTemperature.OutdoorTemp;
            bool cold = temp < ColdThreshold;
            bool hot = temp > HeatThreshold;
            if (!cold && !hot) return null;
            FloatRange comfy;
            try { comfy = pawn.ComfortableTemperatureRange(); }
            catch { return null; }
            float slack = alreadyPlaying ? KeepPlayingSlack : 0f;
            if (cold && comfy.min > temp + slack) return "too cold";
            if (hot && comfy.max + HeatMargin + slack < temp) return "too hot";
            return null;
        }

        /// <summary>The same reason, worded for a message ("a thunderstorm rolled in").</summary>
        public static string BlockPhrase(string reason)
        {
            switch (reason)
            {
                case "thunderstorm": return "a thunderstorm rolled in";
                case "too cold": return "it's too cold to play without warmer clothes";
                case "too hot": return "it's too hot to play";
                default: return reason;
            }
        }

        // ---- Wind words ---------------------------------------------------------

        public static string WindTier(float strength)
        {
            if (strength < 0.25f) return "Calm";
            if (strength < 0.6f) return "Light breeze";
            if (strength < 1.0f) return "Breezy";
            if (strength < 1.5f) return "Windy";
            return "Gale";
        }

        private static readonly string[] Compass = { "N", "NE", "E", "SE", "S", "SW", "W", "NW" };
        private static readonly string[] CompassWords =
            { "north", "north-east", "east", "south-east", "south", "south-west", "west", "north-west" };

        public static string CompassName(float deg, bool words = false)
        {
            int i = Mathf.RoundToInt(Mathf.Repeat(deg, 360f) / 45f) % 8;
            return words ? CompassWords[i] : Compass[i];
        }

        /// <summary>"Breezy, from the north-west (95%)" or "Calm".</summary>
        public static string WindSummary(GolfConditions c)
        {
            if (c.windStrength < 0.25f) return "Calm";
            return $"{WindTier(c.windStrength)}, from the {CompassName(c.windToDeg + 180f, true)} ({c.windStrength * 100f:0}%)";
        }

        /// <summary>How a shot along <paramref name="dir"/> meets the wind: "headwind", "tailwind", "crosswind from the left"...</summary>
        public static string WindRelative(GolfConditions c, Vector3 dir)
        {
            if (c.windStrength < 0.25f || dir.sqrMagnitude < 0.01f) return null;
            Vector3 w = c.WindVector;
            dir = new Vector3(dir.x, 0f, dir.z).normalized;
            float along = Vector3.Dot(w, dir);               // + tailwind
            float side = dir.x * w.z - dir.z * w.x;          // - wind pushes toward the golfer's right
            bool head = along < -0.5f, tail = along > 0.5f, cross = Mathf.Abs(side) > 0.5f;
            string fromSide = side < 0f ? "left" : "right";
            if (head && !cross) return "headwind";
            if (tail && !cross) return "tailwind";
            if (head) return $"headwind and crosswind from the {fromSide}";
            if (tail) return $"tailwind and crosswind from the {fromSide}";
            return $"crosswind from the {fromSide}";
        }

        /// <summary>The wet ground word for hints, or null when dry.</summary>
        public static string WetWord(GolfConditions c)
        {
            if (c.raining) return c.wet > 0.7f ? "Pouring" : "Raining";
            if (c.wet > 0.66f) return "Soaked ground";
            if (c.wet > 0.33f) return "Damp ground";
            if (c.wet > 0.1f) return "Drying out";
            return null;
        }

        /// <summary>
        /// Everything the course looks like right now, one line per effect (for tee and
        /// clubhouse inspect text). Returns null when conditions are plain.
        /// </summary>
        public static string ConditionsText(Map map, Vector3? shotDir = null)
        {
            GolfConditions c = Now(map);
            var sb = new StringBuilder();
            string rel = shotDir.HasValue ? WindRelative(c, shotDir.Value) : null;
            sb.Append("Wind: ").Append(WindSummary(c));
            if (rel != null) sb.Append(" - ").Append(rel);
            if (c.thunder) sb.Append("\nThunderstorm: golfers have gone indoors.");
            string wet = WetWord(c);
            if (wet != null)
            {
                sb.Append("\n").Append(wet).Append(": greens roll slower, fairways give ")
                  .Append(Mathf.RoundToInt(100f * (1f - RollMultiplier(GolfLie.Fairway, c, 0f)))).Append("% less roll, and the rough is stickier.");
            }
            if (c.fog > 0.05f)
            {
                sb.Append("\nFog: shots carry ").Append(Mathf.RoundToInt(c.fog * 10f)).Append("% shorter and fly less true; pins beyond ")
                  .Append(FogPinVisibility.ToString("0")).Append(" cells can't be seen.");
            }
            float snow = CourseSnowDepth(map);
            if (snow >= 0.1f)
            {
                int cut = Mathf.RoundToInt(100f * (1f - RollMultiplier(GolfLie.Fairway, default, snow)));
                sb.Append(snow >= 0.4f ? "\nDeep snow on the fairway and rough: balls roll " : "\nLight snow on the fairway and rough: balls roll ")
                  .Append(cut).Append("% less.");
            }
            float temp = map?.mapTemperature != null ? map.mapTemperature.OutdoorTemp : 20f;
            if (temp < ColdThreshold) sb.Append($"\nBitterly cold ({temp:0}C): only golfers dressed warmly will play.");
            else if (temp > HeatThreshold) sb.Append($"\nSweltering ({temp:0}C): only golfers who can take the heat will play.");
            return sb.ToString();
        }

        /// <summary>Draws the wind arrow on the ground at <paramref name="center"/> (selected tee, windsock...). Longer in stronger wind.</summary>
        public static void DrawArrow(Map map, Vector3 center, float scale = 1f)
        {
            GolfConditions c = Now(map);
            if (c.windStrength < 0.25f) return;
            float len = Mathf.Lerp(0.9f, 1.9f, Mathf.Clamp01(c.windStrength / 1.8f)) * scale;
            center.y = AltitudeLayer.MetaOverlays.AltitudeFor();
            Graphics.DrawMesh(MeshPool.plane10, Matrix4x4.TRS(center, Quaternion.AngleAxis(c.windToDeg, Vector3.up), new Vector3(len * 0.55f, 1f, len)),
                GolfTextures.WindArrowMat, 0);
        }

        /// <summary>Wind label color: calm gray-green, then yellow, orange and red as it picks up.</summary>
        public static Color WindColor(float strength)
        {
            if (strength < 0.25f) return new Color(0.75f, 0.9f, 0.75f);
            if (strength < 0.6f) return new Color(0.8f, 0.95f, 0.7f);
            if (strength < 1.0f) return new Color(1f, 0.92f, 0.5f);
            if (strength < 1.5f) return new Color(1f, 0.7f, 0.35f);
            return new Color(1f, 0.45f, 0.35f);
        }

        // ---- Shot modifiers --------------------------------------------------------

        /// <summary>
        /// How far a ball rolls after landing, relative to the dry-ground roll: wet ground
        /// shortens it (fairway -50%, tee -40%, green -35%, rough -70% at full wet), and
        /// deep snow on the fairway or rough cuts up to 55% more (from 0.10 deep, full at 0.60).
        /// </summary>
        public static float RollMultiplier(GolfLie lie, GolfConditions c, float snowDepth)
        {
            float wetCut;
            switch (lie)
            {
                case GolfLie.Fairway: wetCut = 0.50f; break;
                case GolfLie.TeeBox: wetCut = 0.40f; break;
                case GolfLie.Green: wetCut = 0.35f; break;
                case GolfLie.Rough: wetCut = 0.70f; break;
                case GolfLie.Bunker: return 1f;
                default: wetCut = 0.30f; break;
            }
            float m = 1f - wetCut * c.wet;
            if (lie == GolfLie.Fairway || lie == GolfLie.Rough || lie == GolfLie.Plain)
            {
                m *= 1f - 0.55f * Mathf.Clamp01((snowDepth - 0.10f) / 0.50f);
            }
            return Mathf.Max(0.05f, m);
        }
    }

    /// <summary>
    /// Per-map weather state for golf: which way the wind blows (vanilla only tracks how
    /// hard) and how wet the ground is. Direction drifts slowly and shifts when the weather
    /// changes. Old saves load fine: a new direction is picked on first use.
    /// </summary>
    public class GolfWeatherComponent : MapComponent
    {
        private float windToDeg;
        private bool windSet;
        private float wetness;
        private string lastWeather;

        public GolfWeatherComponent(Map map) : base(map) { }

        public static GolfWeatherComponent For(Map map) => map?.GetComponent<GolfWeatherComponent>();

        private void EnsureWind()
        {
            if (windSet) return;
            windSet = true;
            windToDeg = Mathf.Repeat(map.uniqueID * 137f + 43f, 360f);
        }

        public GolfConditions Now()
        {
            EnsureWind();
            WeatherManager wm = map.weatherManager;
            float rain = wm != null ? wm.RainRate : 0f;
            bool raining = rain > 0.05f;
            float wind = map.windManager != null ? map.windManager.WindSpeed : 0f;
            return new GolfConditions
            {
                windStrength = Mathf.Clamp(wind, 0f, 2.5f),
                windToDeg = windToDeg,
                raining = raining,
                wet = Mathf.Max(wetness, raining ? 0.6f : 0f),
                fog = GolfWeather.FogAmount(map),
                thunder = GolfWeather.Thunder(map),
            };
        }

        public override void MapComponentTick()
        {
            if (Find.TickManager.TicksGame % 60 != 0) return;
            EnsureWind();
            WeatherManager wm = map.weatherManager;
            // Wind direction: a slow random walk (about 6 degrees an hour), and a new
            // front when the weather changes.
            windToDeg = Mathf.Repeat(windToDeg + Rand.Gaussian(0f, 0.9f), 360f);
            string cur = wm?.curWeather?.defName;
            if (cur != lastWeather)
            {
                if (lastWeather != null) windToDeg = Mathf.Repeat(windToDeg + Rand.Range(-60f, 60f), 360f);
                lastWeather = cur;
            }
            // Wet ground: soaks up over about an hour of rain, dries out in about 0.4 days.
            float rain = wm != null ? wm.RainRate : 0f;
            if (rain > 0.05f) wetness = Mathf.Min(1f, wetness + 0.025f * Mathf.Clamp(rain, 0.5f, 2f));
            else wetness = Mathf.Max(0f, wetness - 0.0025f);
        }

        public void DevRollWind()
        {
            EnsureWind();
            windToDeg = Rand.Range(0f, 360f);
        }

        public void DevSetWet(float v) => wetness = Mathf.Clamp01(v);

        public override void ExposeData()
        {
            base.ExposeData();
            Scribe_Values.Look(ref windToDeg, "windToDeg", 0f);
            Scribe_Values.Look(ref windSet, "windSet", false);
            Scribe_Values.Look(ref wetness, "wetness", 0f);
            Scribe_Values.Look(ref lastWeather, "lastWeather");
        }
    }
}
