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
            "ColonyGolf_HedgePlant", "Plant_Bush", "Plant_Brambles", "Plant_Berry", "Plant_ShrubLow",
        };

        /// <summary>The golf hedge's own plant def (never a tree, its own clipped-hedge art).</summary>
        public const string HedgePlantName = "ColonyGolf_HedgePlant";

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

        /// <summary>The foliage planting order on a cell (tree, hedge, or the old shared order), or null.</summary>
        public static Designation OrderAt(IntVec3 c, Map map)
        {
            DesignationManager dm = map?.designationManager;
            if (dm == null) return null;
            return dm.DesignationAt(c, GolfDefOf.ColonyGolf_PlantTree)
                ?? dm.DesignationAt(c, GolfDefOf.ColonyGolf_PlantHedge)
                ?? dm.DesignationAt(c, GolfDefOf.ColonyGolf_PlantFoliage);
        }

        public static GolfFoliageKind KindOf(Designation d)
        {
            if (d == null) return GolfFoliageKind.Legacy;
            if (d.def == GolfDefOf.ColonyGolf_PlantTree) return GolfFoliageKind.Tree;
            if (d.def == GolfDefOf.ColonyGolf_PlantHedge) return GolfFoliageKind.Hedge;
            return GolfFoliageKind.Legacy;
        }

        /// <summary>Removes every foliage planting order on a cell (any kind).</summary>
        public static void RemoveOrders(IntVec3 c, Map map)
        {
            DesignationManager dm = map?.designationManager;
            if (dm == null) return;
            dm.TryRemoveDesignation(c, GolfDefOf.ColonyGolf_PlantTree);
            dm.TryRemoveDesignation(c, GolfDefOf.ColonyGolf_PlantHedge);
            dm.TryRemoveDesignation(c, GolfDefOf.ColonyGolf_PlantFoliage);
        }

        public static bool AnyOrder(Map map)
        {
            DesignationManager dm = map?.designationManager;
            if (dm == null) return false;
            return dm.AnySpawnedDesignationOfDef(GolfDefOf.ColonyGolf_PlantTree)
                || dm.AnySpawnedDesignationOfDef(GolfDefOf.ColonyGolf_PlantHedge)
                || dm.AnySpawnedDesignationOfDef(GolfDefOf.ColonyGolf_PlantFoliage);
        }

        public static ThingDef DefaultTree()
        {
            return DefDatabase<ThingDef>.GetNamedSilentFail("Plant_TreeOak")
                ?? DefDatabase<ThingDef>.GetNamedSilentFail("Plant_TreePoplar")
                ?? Trees().FirstOrDefault();
        }

        public static ThingDef DefaultShrub()
        {
            return DefDatabase<ThingDef>.GetNamedSilentFail(HedgePlantName)
                ?? DefDatabase<ThingDef>.GetNamedSilentFail("Plant_Bush")
                ?? Shrubs().FirstOrDefault();
        }

        /// <summary>
        /// The plant a foliage order on this cell will plant.
        /// v1.2 fix: the order's own designation says tree or hedge. The stored species is only
        /// used if it matches that kind, so a hedge order can never plant a tree (and the other
        /// way round). Old shared orders (from earlier saves) use the stored species as before.
        /// </summary>
        public static ThingDef PlantForOrder(IntVec3 c, Map map)
        {
            Designation order = OrderAt(c, map);
            if (order == null) return null;
            ThingDef stored = GolfFoliageComponent.For(map)?.Planned(c);
            switch (KindOf(order))
            {
                case GolfFoliageKind.Tree:
                    return stored != null && stored.plant != null && stored.plant.IsTree ? stored : DefaultTree();
                case GolfFoliageKind.Hedge:
                    return stored != null && IsShrubDef(stored) && stored != GolfDefOf.ColonyGolf_Hedge ? stored : DefaultShrub();
                default:
                    return stored;
            }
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
            GolfLie lie = GolfTerrain.LieAt(c, map);
            if (lie == GolfLie.Water) return "Can't plant in a water hazard.";
            if (lie == GolfLie.LostBall) return "Can't plant on a lost-ball hazard.";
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
            // Evidence trail: what was asked for and what is actually standing on the cell.
            if (t == null || t.def != plantDef)
                Log.Warning("[Colony Golf] asked to plant " + plantDef.defName + " at " + c + " but the cell now holds " + (t?.def?.defName ?? "nothing"));
            else
                Log.Message("[Colony Golf] planted " + plantDef.defName + " at " + c + " (tree: " + (plantDef.plant != null && plantDef.plant.IsTree) + ")");
            return plant;
        }
    }

    /// <summary>
    /// Pending plant species per cell, because a vanilla designation doesn't store a def.
    /// v1.2 fix: this used to be two parallel lists (cells, plants) matched by index. Now it is
    /// one dictionary keyed by cell, so the species can't slide onto the wrong cell.
    /// Old saves stored the two lists; they are read once and merged in.
    /// </summary>
    public class GolfFoliageComponent : MapComponent
    {
        private Dictionary<IntVec3, ThingDef> planned = new Dictionary<IntVec3, ThingDef>();

        // Legacy (v0.7.1 to v1.2 before the fix): parallel lists. Only read, never written again.
        private List<IntVec3> legacyCells;
        private List<ThingDef> legacyPlants;

        private readonly List<IntVec3> pruneTmp = new List<IntVec3>();

        public GolfFoliageComponent(Map map) : base(map) { }

        public static GolfFoliageComponent For(Map map) => map?.GetComponent<GolfFoliageComponent>();

        public override void ExposeData()
        {
            base.ExposeData();
            Scribe_Collections.Look(ref planned, "plannedFoliage", LookMode.Value, LookMode.Def);
            if (Scribe.mode == LoadSaveMode.LoadingVars)
            {
                Scribe_Collections.Look(ref legacyCells, "cells", LookMode.Value);
                Scribe_Collections.Look(ref legacyPlants, "plants", LookMode.Def);
            }
            if (Scribe.mode == LoadSaveMode.PostLoadInit)
            {
                if (planned == null) planned = new Dictionary<IntVec3, ThingDef>();
                if (legacyCells != null && legacyPlants != null)
                {
                    int n = Mathf.Min(legacyCells.Count, legacyPlants.Count);
                    for (int i = 0; i < n; i++)
                    {
                        if (legacyPlants[i] != null && !planned.ContainsKey(legacyCells[i]))
                            planned[legacyCells[i]] = legacyPlants[i];
                    }
                }
                legacyCells = null;
                legacyPlants = null;
                // Drop null keys/values defensively.
                pruneTmp.Clear();
                foreach (KeyValuePair<IntVec3, ThingDef> kv in planned)
                    if (kv.Value == null) pruneTmp.Add(kv.Key);
                foreach (IntVec3 c in pruneTmp) planned.Remove(c);
                pruneTmp.Clear();
            }
        }

        public ThingDef Planned(IntVec3 c)
        {
            return planned.TryGetValue(c, out ThingDef d) ? d : null;
        }

        public void Set(IntVec3 c, ThingDef plant)
        {
            if (plant == null) { planned.Remove(c); return; }
            planned[c] = plant;
        }

        public void Clear(IntVec3 c)
        {
            planned.Remove(c);
        }

        public override void MapComponentTick()
        {
            if (map.IsHashIntervalTick(30) && planned.Count > 0) Prune();
        }

        /// <summary>Drops orders whose designation was cancelled.</summary>
        public void Prune()
        {
            pruneTmp.Clear();
            foreach (IntVec3 c in planned.Keys)
            {
                if (GolfFoliage.OrderAt(c, map) == null) pruneTmp.Add(c);
            }
            foreach (IntVec3 c in pruneTmp) planned.Remove(c);
            pruneTmp.Clear();
        }
    }

    /// <summary>What kind of foliage a planting order is for.</summary>
    public enum GolfFoliageKind
    {
        /// <summary>Old shared order (v0.7.1 to v1.2 before the fix): the kind only comes from the stored species.</summary>
        Legacy,
        Tree,
        Hedge,
    }

    public abstract class Designator_PlantGolfFoliage : Designator
    {
        protected ThingDef species;
        private List<ThingDef> cached;

        protected abstract List<ThingDef> SpeciesList();
        protected abstract string KindLabel();
        protected abstract string KindDesc();
        /// <summary>The designation this tool places. Tree and hedge tools place different ones.</summary>
        protected abstract DesignationDef OrderDef { get; }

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
            // v1.2 fix: replace any foliage order here (tree, hedge or old shared) with this tool's own order.
            GolfFoliage.RemoveOrders(c, Map);
            Map.designationManager.AddDesignation(new Designation(c, OrderDef));
            GolfFoliageComponent.For(Map)?.Set(c, Species);
            Log.Message("[Colony Golf] marked " + KindLabel() + " " + Species.defName + " at " + c);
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

        protected override DesignationDef OrderDef => GolfDefOf.ColonyGolf_PlantTree;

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
            Species = GolfFoliage.DefaultShrub();
        }

        protected override List<ThingDef> SpeciesList() => GolfFoliage.Shrubs();

        protected override DesignationDef OrderDef => GolfDefOf.ColonyGolf_PlantHedge;

        protected override string KindLabel() => "Golf hedge";

        protected override string KindDesc() =>
            "Plant a vanilla bush, bramble or berry bush as a hedge. Low shots over one have a 35% chance to be knocked down, and rolling balls stop against it. "
            + "A colonist with Plants skill 3 or more (Growing work) plants an established bush, so it looks and weathers like the rest of the map's foliage. "
            + "Right-click the button to pick a kind, then click and drag to mark cells.";
    }

    /// <summary>
    /// Growing work: plant the golf trees and hedges marked with the Golf tab.
    /// This is a cell-only scanner (its def sets scanCells true and scanThings false).
    /// v1.2: it still answers the thing-scan questions safely. WorkGiverDef.scanThings
    /// defaults to true, so before v1.2 the game also searched for work THINGS with the
    /// default request ThingRequest(group Undefined), and ListerThings.ThingsMatching
    /// throws "Invalid ThingRequest" on that. Now the def turns thing scanning off, and
    /// the two thing-scan members return "nothing" instead of "undefined" or null, so a
    /// mod that patches the work search can't trip over this scanner either.
    /// </summary>
    public class WorkGiver_PlantGolfFoliage : WorkGiver_Scanner
    {
        private static readonly List<Thing> NoWorkThings = new List<Thing>();

        public override PathEndMode PathEndMode => PathEndMode.Touch;

        /// <summary>Cell-only scanner: never look for work things. Nothing (not Undefined) is a valid, empty request.</summary>
        public override ThingRequest PotentialWorkThingRequest => ThingRequest.ForGroup(ThingRequestGroup.Nothing);

        /// <summary>An empty list rather than null, so the game never falls back to a request-based search.</summary>
        public override IEnumerable<Thing> PotentialWorkThingsGlobal(Pawn pawn) => NoWorkThings;

        /// <summary>Nothing marked for planting on this map: skip this work giver entirely.</summary>
        public override bool ShouldSkip(Pawn pawn, bool forced = false)
        {
            return !GolfFoliage.AnyOrder(pawn?.Map);
        }

        public override IEnumerable<IntVec3> PotentialWorkCellsGlobal(Pawn pawn)
        {
            DesignationManager dm = pawn?.Map?.designationManager;
            if (dm == null) yield break;
            foreach (Designation d in dm.SpawnedDesignationsOfDef(GolfDefOf.ColonyGolf_PlantTree))
                yield return d.target.Cell;
            foreach (Designation d in dm.SpawnedDesignationsOfDef(GolfDefOf.ColonyGolf_PlantHedge))
                yield return d.target.Cell;
            foreach (Designation d in dm.SpawnedDesignationsOfDef(GolfDefOf.ColonyGolf_PlantFoliage))
                yield return d.target.Cell;
        }

        public override bool HasJobOnCell(Pawn pawn, IntVec3 c, bool forced = false)
        {
            if (GolfFoliage.OrderAt(c, pawn.Map) == null) return false;
            ThingDef plant = GolfFoliage.PlantForOrder(c, pawn.Map);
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
            Job job = JobMaker.MakeJob(GolfDefOf.ColonyGolf_PlantFoliageJob, cell);
            // v1.2 fix: the job carries the plant to put down (vanilla's own sow field, saved with the job),
            // so it doesn't depend on looking the species up again later.
            job.plantDefToSow = GolfFoliage.PlantForOrder(cell, pawn.Map);
            return job;
        }
    }

    public class JobDriver_PlantGolfFoliage : JobDriver
    {
        private float workDone;

        /// <summary>The plant this job puts down: the one stored on the job, else resolved from the order.</summary>
        private ThingDef PlantDef
        {
            get
            {
                if (job.plantDefToSow != null) return job.plantDefToSow;
                return GolfFoliage.PlantForOrder(job.targetA.Cell, pawn.Map);
            }
        }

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
                || GolfFoliage.OrderAt(job.targetA.Cell, pawn.Map) == null);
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
                GolfFoliage.RemoveOrders(c, map);
                GolfFoliageComponent.For(map)?.Clear(c);
                if (def != null && GolfFoliage.CanPlantAt(def, c, map).Accepted)
                    GolfFoliage.FinishPlanting(def, c, map);
            };
            finish.defaultCompleteMode = ToilCompleteMode.Instant;
            yield return finish;
        }
    }
}
