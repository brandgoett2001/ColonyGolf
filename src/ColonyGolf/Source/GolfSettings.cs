using RimWorld;
using UnityEngine;
using Verse;

namespace ColonyGolf
{
    /// <summary>v0.9 mod settings (Options > Mod settings > Colony Golf).</summary>
    public class ColonyGolfSettings : ModSettings
    {
        public bool enableVisitors = true;
        public float visitorFrequency = 1f;   // 0.25 to 4: how often visiting golfers come
        public float greenFeeMultiplier = 1f; // 0 to 3: scales green fees and tips
        public bool enableGuestGolf = true;   // v1.1: guests of Hospitality / Hotels and Recreation may play
        public bool guestGreenFees = true;    // v1.1: and pay a small green fee per hole

        public const float MinFrequency = 0.25f;
        public const float MaxFrequency = 4f;
        public const float MaxFee = 3f;

        public override void ExposeData()
        {
            base.ExposeData();
            Scribe_Values.Look(ref enableVisitors, "enableVisitors", true);
            Scribe_Values.Look(ref visitorFrequency, "visitorFrequency", 1f);
            Scribe_Values.Look(ref greenFeeMultiplier, "greenFeeMultiplier", 1f);
            Scribe_Values.Look(ref enableGuestGolf, "enableGuestGolf", true);
            Scribe_Values.Look(ref guestGreenFees, "guestGreenFees", true);
            visitorFrequency = Mathf.Clamp(visitorFrequency, MinFrequency, MaxFrequency);
            greenFeeMultiplier = Mathf.Clamp(greenFeeMultiplier, 0f, MaxFee);
        }
    }

    public class ColonyGolfMod : Mod
    {
        private static ColonyGolfSettings settings;

        /// <summary>Never null, even before the mod class is constructed.</summary>
        public static ColonyGolfSettings Settings => settings ?? (settings = new ColonyGolfSettings());

        public ColonyGolfMod(ModContentPack content) : base(content)
        {
            settings = GetSettings<ColonyGolfSettings>();
        }

        public override string SettingsCategory() => "Colony Golf";

        private static Vector2 scroll;
        private static float viewHeight = 700f;

        public override void DoSettingsWindowContents(Rect inRect)
        {
            ColonyGolfSettings s = Settings;
            float width = Mathf.Min(inRect.width, 600f);
            var view = new Rect(0f, 0f, width - 18f, viewHeight);
            Widgets.BeginScrollView(new Rect(inRect.x, inRect.y, width, inRect.height), ref scroll, view);
            var list = new Listing_Standard();
            list.Begin(view);

            Text.Font = GameFont.Medium;
            list.Label("Visiting golfers");
            Text.Font = GameFont.Small;
            list.GapLine();

            list.CheckboxLabeled("Allow visiting golfers", ref s.enableVisitors,
                "Golfers from friendly and neutral factions now and then visit to play your course. They borrow clubs from a golf bag rack, play a full round and pay a green fee when they leave.");
            list.Gap(6f);

            Rect freqRect = list.Label($"Visit frequency: {s.visitorFrequency:0.00}x");
            TooltipHandler.TipRegion(freqRect, "How often visiting golfers come. 1x is about once every 9 to 35 days, sooner on a better course. Visits are always at least 4 days apart.");
            s.visitorFrequency = list.Slider(s.visitorFrequency, ColonyGolfSettings.MinFrequency, ColonyGolfSettings.MaxFrequency);
            s.visitorFrequency = Mathf.Round(s.visitorFrequency * 20f) / 20f;

            Rect feeRect = list.Label(s.greenFeeMultiplier <= 0.001f ? "Green fees: free (no silver, goodwill only)" : $"Green fee multiplier: {s.greenFeeMultiplier:0.00}x");
            TooltipHandler.TipRegion(feeRect, "Scales the silver visiting golfers pay, tips included, and guests' green fees. Goodwill is unchanged. 0 lets them play for free.");
            s.greenFeeMultiplier = list.Slider(s.greenFeeMultiplier, 0f, ColonyGolfSettings.MaxFee);
            s.greenFeeMultiplier = Mathf.Round(s.greenFeeMultiplier * 20f) / 20f;

            list.Gap(10f);
            GUI.color = new Color(0.75f, 0.75f, 0.75f);
            list.Label("Visitors only come when at least one numbered course hole and a golf bag rack exist, the weather is fit for golf, nothing dangerous is on the map and no tournament is underway. A better course (more holes, a clubhouse, Golf trees and hedges, real greens, tidy and well kept) brings them more often and earns bigger fees.");
            GUI.color = Color.white;

            if (list.ButtonText("Reset visitor settings"))
            {
                s.enableVisitors = true;
                s.visitorFrequency = 1f;
                s.greenFeeMultiplier = 1f;
            }

            list.Gap(18f);
            Text.Font = GameFont.Medium;
            list.Label("Guests from other mods");
            Text.Font = GameFont.Small;
            list.GapLine();

            bool anyGuestMod = GolfGuestCompat.AnyActive;
            GUI.color = anyGuestMod ? new Color(0.7f, 0.9f, 0.7f) : new Color(0.75f, 0.75f, 0.75f);
            list.Label(GolfGuestCompat.StatusLine(GuestSource.Hospitality));
            list.Label(GolfGuestCompat.StatusLine(GuestSource.Hotel));
            GUI.color = Color.white;
            list.Gap(6f);

            list.CheckboxLabeled("Let guests play golf", ref s.enableGuestGolf,
                "Guests from the Hospitality and Hotels and Recreation mods can pick golf when they want recreation. Hospitality guests stay inside their guest area, and Hotels and Recreation guests inside the hotel area. Does nothing when neither mod is installed.");
            list.CheckboxLabeled("Guests pay a small green fee", ref s.guestGreenFees,
                "A few silver per hole, scaled by your course and by the green fee multiplier above. Guests with no silver to spare still play for free.");
            list.Gap(6f);
            GUI.color = new Color(0.75f, 0.75f, 0.75f);
            list.Label("Guests golf like any other recreation: only when they have time, are not hungry or tired, and the weather is fit. The course is off limits while a tournament is underway. Forbid a tee or hole to keep guests off it.");
            GUI.color = Color.white;

            if (list.ButtonText("Reset guest settings"))
            {
                s.enableGuestGolf = true;
                s.guestGreenFees = true;
            }
            list.End();
            viewHeight = list.CurHeight + 12f;
            Widgets.EndScrollView();
        }
    }
}
