using System.Collections.Generic;
using System.Linq;
using RimWorld;
using UnityEngine;
using Verse;

namespace ColonyGolf
{
    /// <summary>The cup and flag. Tees link to it; it mostly just shows info.</summary>
    public class Building_GolfHole : Building
    {
        // Flag style (index into GolfTextures.FlagGraphics); the last one is cup only.
        private int flagStyle;

        public override Graphic Graphic =>
            flagStyle > 0 && flagStyle < GolfTextures.FlagGraphics.Count ? GolfTextures.FlagGraphics[flagStyle] : base.Graphic;

        public override void ExposeData()
        {
            base.ExposeData();
            Scribe_Values.Look(ref flagStyle, "flagStyle", 0);
        }

        private IEnumerable<Building_GolfTee> LinkedTees =>
            !Spawned ? Enumerable.Empty<Building_GolfTee>()
            : Map.listerThings.ThingsOfDef(GolfDefOf.ColonyGolf_GolfTee)
                .OfType<Building_GolfTee>()
                .Where(t => t.LinkedHole == this);

        public override string GetInspectString()
        {
            string baseStr = base.GetInspectString();
            var tees = LinkedTees.ToList();
            string info = tees.Count == 0
                ? "No tee linked. Build a golf tee a few cells away."
                : string.Join("\n", tees.Select(t => (t.OnCourse ? $"Course hole {t.CourseNumber}: " : "Practice hole: ") + (t.HasDogleg ? $"dogleg, plays {t.HoleDistance:0} cells, par {t.Par}" : $"tee {t.HoleDistance:0} cells away, par {t.Par}")));
            if (Spawned)
            {
                float green = GolfTerrain.GreenCoverage(Position, Map);
                info += green > 0.01f
                    ? $"\nPutting green around the cup: {green * 100f:0}%"
                    : "\nTip: paint a putting green around the cup (Architect > Floors > golf terrain) for easier putts.";
            }
            string conditions = GolfWeather.ConditionsText(Map);
            if (!conditions.NullOrEmpty()) info += "\n" + conditions;
            string top = GolfUtility.TopGolferLine();
            if (top != null) info += "\n" + top;
            return baseStr.NullOrEmpty() ? info : baseStr + "\n" + info;
        }

        public override IEnumerable<Gizmo> GetGizmos()
        {
            foreach (Gizmo g in base.GetGizmos()) yield return g;
            if (Faction != Faction.OfPlayer) yield break;
            yield return new Command_Action
            {
                defaultLabel = "Flag style",
                defaultDesc = "Change this hole's flag color, or take the flag out and leave just the cup. Purely cosmetic.",
                icon = GolfTextures.FlagIcon,
                action = () => GolfUtility.StyleMenu(GolfTextures.FlagStyleNames, flagStyle, i =>
                {
                    flagStyle = i;
                    if (Spawned) DirtyMapMesh(Map);
                }),
            };
            yield return new Command_Action
            {
                defaultLabel = "Golf leaderboard",
                defaultDesc = "See every colonist's golf level and best scores.",
                icon = GolfTextures.LeaderboardIcon,
                action = () => GolfUtility.OpenLeaderboard(Map),
            };
        }

        public override void DrawExtraSelectionOverlays()
        {
            base.DrawExtraSelectionOverlays();
            foreach (Building_GolfTee tee in LinkedTees)
            {
                GenDraw.DrawLineBetween(this.TrueCenter(), tee.TrueCenter(), SimpleColor.Green);
            }
            if (LinkedTees.Any(t => t.OnCourse)) GolfUtility.DrawCoursePath(Map);
            GolfWeather.DrawArrow(Map, this.TrueCenter() + new Vector3(0f, 0f, 1.6f));
        }

        /// <summary>Shows the course hole number over the flag when zoomed in.</summary>
        public override void DrawGUIOverlay()
        {
            base.DrawGUIOverlay();
            if (Find.CameraDriver.CurrentZoom != CameraZoomRange.Closest) return;
            Building_GolfTee tee = LinkedTees.FirstOrDefault(t => t.OnCourse);
            if (tee != null) GenMapUI.DrawThingLabel(this, tee.CourseNumber.ToString(), Color.white);
        }
    }
}
