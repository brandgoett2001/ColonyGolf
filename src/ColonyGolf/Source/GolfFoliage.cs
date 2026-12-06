using System.Collections.Generic;
using System.Linq;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.AI;
using Verse.Sound;

namespace ColonyGolf
{
    /// <summary>
    /// Placeable course trees and hedges. The Golf tab designators don't invent new
    /// plants: a grower plants a real vanilla tree or bush (oak, poplar, pine, and so
    /// on, or a wild bush), already established, so the v0.7 clip physics, vanilla
    /// graphics, leafless winter art and snow overlays all apply. Golf terrain has no
    /// fertility, so these are landscaping jobs, not farmed saplings that would never grow.
    /// </summary>
    public static class GolfFoliage
    {
        public const int MinPlantsSkill = 3;
        public const float TreeWork = 2000f;
        public const float ShrubWork = 800f;
        public const float MatureGrowth = 1f;

        /// <summary>Known vanilla shrubs used as golf hedges, if the def exists in this game.</summary>
        public static readonly string[] ShrubDefNames =
        {
            "Plant_Bush", "Plant_Brambles", "Plant_Berry", "Plant_ShrubLow",
        };

        public static List<ThingDef> Trees()
        {
            var list = new List<ThingDef>();
            foreach (ThingDef d in DefDatabase<ThingDef>.AllDefsListForReading)
            {
                if (d.category == ThingCategory.Plant && d.plant != null && d.plant.IsTree && !d.plant.isStump)
                    list.Add(d);
            }
            list.Sort((a, b) => string.Compare(a.label, b.label, System.StringComparison.OrdinalIgnoreCase));
            return list;
        }

        public static List<ThingDef> Shrubs()
        {
            var list = new List<ThingDef>();
            foreach (string name in ShrubDefNames)
            {
                ThingDef d = DefDatabase<ThingDef>.GetNamedSilentFail(name);
                if (d != null && d.plant != null) list.Add(d);
            }
            return list;
        }

        public static bool IsShrubDef(ThingDef def)
        {
            if (def == null) return false;
            if (def == GolfDefOf.ColonyGolf_Hedge) return true;
            for (int i = 0; i < ShrubDefNames.Length; i++)
                if (def.defName == ShrubDefNames[i]) return true;
            return false;
        }

        public static float WorkFor(ThingDef plant)
            => plant != null && plant.plant != null && plant.plant.IsTree ? TreeWork : ShrubWork;

        /// <summary>
        /// Where a landscaping tree or hedge may be planted. Fertility and biome are
        /// ignored on purpose: golf terrain has no fertility, and a course can use
        /// any vanilla species.
        /// </summary>
        public static AcceptanceReport CanPlantAt(ThingDef plant, IntVec3 c, Map map, bool wipeNonTrees = true)
        {
            if (plant == null || map == null) return false;
            if (!c.InBounds(map)) return false;
            if (c.Fogged(map)) return "Unexplored.";
            if (GolfTerrain.LieAt(c, map) == GolfLie.Water) return "Can't plant in a water hazard.";
            if (plant.plant != null && plant.plant.interferesWithRoof && c.Roofed(map)) return "Blocked by a roof.";
            if (!c.Standable(map)) return "Needs open ground.";
            Plant existing = c.GetPlant(map);
            if (existing != null)
            {
                if (existing.def.plant != null && existing.def.plant.IsTree) return "There's already a tree there.";
                if (!wipeNonTrees) return "There's already a plant there.";
            }
            Building ed = c.GetEdifice(map);
            if (ed != null) return "Blocked by " + ed.Label;
            return true;
        }

        public static Plant FinishPlanting(ThingDef plantDef, IntVec3 c, Map map)
        {
            Plant existing = c.GetPlant(map);
            if (existing != null && (existing.def.plant == null || !existing.def.plant.IsTree))
                existing.Destroy();
            Thing t = GenSpawn.Spawn(plantDef, c, map);
            Plant plant = t as Plant;
            if (plant != null) plant.Growth = MatureGrowth;
            return plant;
        }
    }

    /// <summary>Pending plant species per cell, because a vanilla designation doesn't store a def.</summary>
    public class GolfFoliageComponent : MapComponent
    {
        private List<IntVec3> cells = new List<IntVec3>();
        private List<ThingDef> plants = new List<ThingDef>();

        public GolfFoliageComponent(Map map) : base(map) { }

        public static GolfFoliageComponent For(Map map) => map?.GetComponent<GolfFoliageComponent>();

        public override void ExposeData()
        {
            base.ExposeData();
            Scribe_Collections.Look(ref cells, "cells", LookMode.Value);
            Scribe_Collections.Look(ref plants, "plants", LookMode.Def);
            if (Scribe.mode == LoadSaveMode.PostLoadInit)
            {
                if (cells == null) cells = new List<IntVec3>();
                if (plants == null) plants = new List<ThingDef>();
                int n = Mathf.Min(cells.Count, plants.Count);
                if (cells.Count != plants.Count)
                {
                    cells = cells.GetRange(0, n);
                    plants = plants.GetRange(0, n);
                }
            }
        }

        public ThingDef Planned(IntVec3 c)
        {
            int i = cells.IndexOf(c);
            if (i < 0 || i >= plants.Count) return null;
            return plants[i];
        }

        public void Set(IntVec3 c, ThingDef plant)
        {
            int i = cells.IndexOf(c);
            if (i >= 0) plants[i] = plant;
            else { cells.Add(c); plants.Add(plant); }
        }

        public void Clear(IntVec3 c)
        {
            int i = cells.IndexOf(c);
            if (i < 0) return;
            cells.RemoveAt(i);
            if (i < plants.Count) plants.RemoveAt(i);
        }

        public override void MapComponentTick()
        {
            if (map.IsHashIntervalTick(30) && cells.Count > 0) Prune();
        }

        /// <summary>Drops orders whose designation was cancelled.</summary>
        public void Prune()
        {
            for (int i = cells.Count - 1; i >= 0; i--)
            {
                if (map.designationManager.DesignationAt(cells[i], GolfDefOf.ColonyGolf_PlantFoliage) == null)
                {
                    cells.RemoveAt(i);
                    if (i < plants.Count) plants.RemoveAt(i);
                }
            }
        }
    }

    public abstract class Designator_PlantGolfFoliage : Designator
    {
        protected ThingDef species;
        private List<ThingDef> cached;

        protected abstract List<ThingDef> SpeciesList();
        protected abstract string KindLabel();
        protected abstract string KindDesc();

        protected Designator_PlantGolfFoliage()
        {
            useMouseIcon = true;
            soundSucceeded = SoundDefOf.Designate_PlanAdd;
            soundDragSustain = SoundDefOf.Designate_DragStandard;
            soundDragChanged = SoundDefOf.Designate_DragStandard_Changed;
        }

        private List<ThingDef> All()
        {
            if (cached == null || cached.Count == 0) cached = SpeciesList();
            return cached;
        }

        public ThingDef Species
        {
            get
            {
                if (species == null || !All().Contains(species)) species = All().FirstOrDefault();
                return species;
            }
            set
            {
                species = value;
                icon = value?.uiIcon;
                defaultLabel = value == null ? KindLabel() : KindLabel() + ": " + value.label;
            }
        }

        public override DrawStyleCategoryDef DrawStyleCategory => DrawStyleCategoryDefOf.FilledRectangle;

        public override void Selected()
        {
            base.Selected();
            if (Species != null) icon = Species.uiIcon;
        }

        public override AcceptanceReport CanDesignateCell(IntVec3 loc)
        {
            if (Map == null || Species == null) return false;
            return GolfFoliage.CanPlantAt(Species, loc, Map);
        }

        public override void DesignateSingleCell(IntVec3 c)
        {
            if (!CanDesignateCell(c).Accepted) return;
            Map.designationManager.TryRemoveDesignation(c, GolfDefOf.ColonyGolf_PlantFoliage);
            Map.designationManager.AddDesignation(new Designation(c, GolfDefOf.ColonyGolf_PlantFoliage));
            GolfFoliageComponent.For(Map)?.Set(c, Species);
        }

        public override void SelectedUpdate()
        {
            IntVec3 c = UI.MouseCell();
            if (Species != null && c.InBounds(Map) && CanDesignateCell(c).Accepted)
            {
                GhostDrawer.DrawGhostThing(c, Rot4.North, Species, Species.graphic, new Color(0.6f, 1f, 0.6f, 0.45f), AltitudeLayer.Blueprint);
            }
        }

        public override void ProcessInput(Event ev)
        {
            if (All().Count == 0)
            {
                Messages.Message("No vanilla plants of this kind are loaded.", MessageTypeDefOf.RejectInput, historical: false);
                return;
            }
            // Left-click starts placing the current species. Right-click the button to pick another.
            base.ProcessInput(ev);
        }

        public override IEnumerable<FloatMenuOption> RightClickFloatMenuOptions
        {
            get
            {
                foreach (ThingDef d in All())
                {
                    ThingDef pick = d;
                    yield return new FloatMenuOption(pick.LabelCap, () => Species = pick, pick.uiIcon, Color.white);
                }
            }
        }
    }

    public class Designator_PlantGolfTree : Designator_PlantGolfFoliage
    {
        public Designator_PlantGolfTree()
        {
            defaultLabel = "Golf tree";
            Order = 2290f;
            defaultDesc = KindDesc();
            Species = DefDatabase<ThingDef>.GetNamedSilentFail("Plant_TreeOak")
                ?? DefDatabase<ThingDef>.GetNamedSilentFail("Plant_TreePoplar")
                ?? SpeciesList().FirstOrDefault();
        }

        protected override List<ThingDef> SpeciesList() => GolfFoliage.Trees();

        protected override string KindLabel() => "Golf tree";

        protected override string KindDesc() =>
            "Plant a real vanilla tree on the course (oak, poplar, pine, and any other tree in the game). "
            + "A colonist with Plants skill 3 or more (Growing work) plants an established tree, so it affects shots right away and uses the game's own art, winter leafless look and snow. "
            + "Right-click the button to pick a species, then click and drag to mark cells.";
    }

    public class Designator_PlantGolfHedge : Designator_PlantGolfFoliage
    {
        public Designator_PlantGolfHedge()
        {
            defaultLabel = "Golf hedge";
            Order = 2310f;
            defaultDesc = KindDesc();
            Species = DefDatabase<ThingDef>.GetNamedSilentFail("Plant_Bush")
                ?? SpeciesList().FirstOrDefault();
        }

        protected override List<ThingDef> SpeciesList() => GolfFoliage.Shrubs();

        protected override string KindLabel() => "Golf hedge";

        protected override string KindDesc() =>
            "Plant a vanilla bush, bramble or berry bush as a hedge. Low shots over one have a 35% chance to be knocked down, and rolling balls stop against it. "
            + "A colonist with Plants skill 3 or more (Growing work) plants an established bush, so it looks and weathers like the rest of the map's foliage. "
            + "Right-click the button to pick a kind, then click and drag to mark cells.";
    }

    public class WorkGiver_PlantGolfFoliage : WorkGiver_Scanner
    {
        public override PathEndMode PathEndMode => PathEndMode.Touch;

        public override IEnumerable<IntVec3> PotentialWorkCellsGlobal(Pawn pawn)
        {
            if (pawn?.Map == null) yield break;
            foreach (Designation d in pawn.Map.designationManager.SpawnedDesignationsOfDef(GolfDefOf.ColonyGolf_PlantFoliage))
                yield return d.target.Cell;
        }

        public override bool HasJobOnCell(Pawn pawn, IntVec3 c, bool forced = false)
        {
            if (pawn.Map.designationManager.DesignationAt(c, GolfDefOf.ColonyGolf_PlantFoliage) == null) return false;
            ThingDef plant = GolfFoliageComponent.For(pawn.Map)?.Planned(c);
            if (plant == null) return false;
            AcceptanceReport ok = GolfFoliage.CanPlantAt(plant, c, pawn.Map);
            if (!ok.Accepted) return false;
            if (!forced && pawn.skills != null && pawn.skills.GetSkill(SkillDefOf.Plants).Level < GolfFoliage.MinPlantsSkill)
                return false;
            if (c.IsForbidden(pawn) || !pawn.CanReserve(c) || !pawn.CanReach(c, PathEndMode.Touch, pawn.NormalMaxDanger()))
                return false;
            return true;
        }

        public override Job JobOnCell(Pawn pawn, IntVec3 cell, bool forced = false)
        {
            if (!HasJobOnCell(pawn, cell, forced)) return null;
            return JobMaker.MakeJob(GolfDefOf.ColonyGolf_PlantFoliageJob, cell);
        }
    }

    public class JobDriver_PlantGolfFoliage : JobDriver
    {
        private float workDone;

        private ThingDef PlantDef => GolfFoliageComponent.For(pawn.Map)?.Planned(job.targetA.Cell);

        public override void ExposeData()
        {
            base.ExposeData();
            Scribe_Values.Look(ref workDone, "workDone", 0f);
        }

        public override bool TryMakePreToilReservations(bool errorOnFailed)
            => pawn.Reserve(job.targetA, job, 1, -1, null, errorOnFailed);

        public override string GetReport()
        {
            ThingDef def = PlantDef;
            return def == null ? "Planting." : "Planting " + def.label + ".";
        }

        protected override IEnumerable<Toil> MakeNewToils()
        {
            this.FailOn(() => PlantDef == null
                || pawn.Map.designationManager.DesignationAt(job.targetA.Cell, GolfDefOf.ColonyGolf_PlantFoliage) == null);
            yield return Toils_Goto.GotoCell(TargetIndex.A, PathEndMode.Touch);

            Toil plant = ToilMaker.MakeToil("PlantGolfFoliage");
            plant.tickIntervalAction = delta =>
            {
                float speed = pawn.GetStatValue(StatDefOf.PlantWorkSpeed);
                if (speed < 0.05f) speed = 0.05f;
                workDone += speed * delta;
                if (workDone >= GolfFoliage.WorkFor(PlantDef)) ReadyForNextToil();
            };
            plant.defaultCompleteMode = ToilCompleteMode.Never;
            plant.WithEffect(EffecterDefOf.Sow, TargetIndex.A);
            plant.WithProgressBar(TargetIndex.A, () =>
            {
                ThingDef def = PlantDef;
                return def == null ? 1f : Mathf.Clamp01(workDone / GolfFoliage.WorkFor(def));
            });
            plant.activeSkill = () => SkillDefOf.Plants;
            plant.handlingFacing = true;
            plant.tickAction = () => pawn.rotationTracker.FaceCell(job.targetA.Cell);
            yield return plant;

            Toil finish = ToilMaker.MakeToil("FinishGolfFoliage");
            finish.initAction = () =>
            {
                IntVec3 c = job.targetA.Cell;
                ThingDef def = PlantDef;
                Map map = pawn.Map;
                map.designationManager.TryRemoveDesignation(c, GolfDefOf.ColonyGolf_PlantFoliage);
                GolfFoliageComponent.For(map)?.Clear(c);
                if (def != null && GolfFoliage.CanPlantAt(def, c, map).Accepted)
                    GolfFoliage.FinishPlanting(def, c, map);
            };
            finish.defaultCompleteMode = ToilCompleteMode.Instant;
            yield return finish;
        }
    }
}
