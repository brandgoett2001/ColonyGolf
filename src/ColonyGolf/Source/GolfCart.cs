using System.Collections.Generic;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.AI;
using Verse.Sound;

namespace ColonyGolf
{
    /// <summary>
    /// A golf cart parked near the course. A golfer starting a course round walks to
    /// a free cart nearby and rides it for the rest of the round: a "riding a golf
    /// cart" hediff speeds them up, and the cart is drawn under them while they move
    /// and parked beside them while they play a shot. The parked building shows an
    /// empty bay until the round ends and the cart returns.
    /// </summary>
    public class Building_GolfCart : Building
    {
        /// <summary>A cart is on the course if it is this close to any numbered course tee.</summary>
        public const float PickupRange = 40f;
        /// <summary>Between holes, a golfer without a cart will only detour this far to grab one.</summary>
        public const float MidRoundPickupRange = 20f;

        private Pawn rider;

        public Pawn Rider => rider;
        public bool InUse => rider != null;

        public bool Available(Pawn p) =>
            !InUse && Spawned && !this.IsForbidden(p) && !this.IsBurning()
            && p.CanReserveAndReach(this, PathEndMode.Touch, Danger.None);

        public void Claim(Pawn p)
        {
            rider = p;
            if (Spawned)
            {
                DirtyMapMesh(Map);
                GolfDefOf.ColonyGolf_CartStart?.PlayOneShot(new TargetInfo(Position, Map));
            }
        }

        public void Release()
        {
            if (rider == null) return;
            rider = null;
            if (Spawned) DirtyMapMesh(Map);
        }

        public override void Print(SectionLayer layer)
        {
            if (InUse) GolfTextures.CartBayGraphic.Print(layer, this, 0f);
            else base.Print(layer);
        }

        public override void TickRare()
        {
            base.TickRare();
            // Safety net: the cart comes back if its rider stopped golfing for any reason.
            if (rider != null && (rider.Dead || !rider.Spawned || rider.Map != Map
                || !(rider.jobs?.curDriver is JobDriver_PlayGolf d) || d.Cart != this))
            {
                Release();
            }
        }

        public override string GetInspectString()
        {
            string b = base.GetInspectString();
            string s = InUse
                ? $"Out on the course with {rider.LabelShortCap}."
                : GolfCartUtility.IdleReason(this);
            return b.NullOrEmpty() ? s : b + "\n" + s;
        }

        public override void DeSpawn(DestroyMode mode = DestroyMode.Vanish)
        {
            rider = null;
            base.DeSpawn(mode);
        }

        public override void ExposeData()
        {
            base.ExposeData();
            Scribe_References.Look(ref rider, "rider");
        }
    }

    public static class GolfCartUtility
    {
        /// <summary>Move speed multiplier while riding (keep in sync with the hediff XML).</summary>
        public const float SpeedFactor = 1.6f;

        /// <summary>True if this cart is within pickup range of any numbered course tee.</summary>
        public static bool NearCourse(Thing cart)
        {
            if (cart?.Map == null) return false;
            List<Building_GolfTee> tees = GolfCourseComponent.For(cart.Map)?.CourseTees();
            if (tees == null || tees.Count == 0) return false;
            for (int i = 0; i < tees.Count; i++)
            {
                if (cart.Position.DistanceTo(tees[i].Position) <= Building_GolfCart.PickupRange) return true;
            }
            return false;
        }

        public static string IdleReason(Building_GolfCart cart)
        {
            string speed = $"+{(SpeedFactor - 1f) * 100f:0}% move speed";
            if (cart.IsBurning()) return "On fire. Golfers won't use it until it's put out.";
            if (cart.IsForbidden(Faction.OfPlayer)) return "Forbidden. Unforbid it and golfers will use it.";
            List<Building_GolfTee> tees = GolfCourseComponent.For(cart.Map)?.CourseTees();
            if (tees == null || tees.Count == 0)
                return $"Parked. Number a course of 2 or more holes nearby and golfers will ride it between holes ({speed}).";
            if (tees.Count < 2)
                return "Parked. Golfers only ride a cart on a course of 2 or more holes.";
            if (!NearCourse(cart))
                return $"Parked too far from the course (more than {Building_GolfCart.PickupRange:0} cells from every course tee). Move it closer and golfers will pick it up.";
            return $"Parked and ready. Golfers starting or continuing a course round ride it between holes ({speed}).";
        }

        /// <summary>
        /// The nearest free cart the pawn can reserve, on the course and within
        /// <paramref name="range"/> of <paramref name="near"/>. Tries the next
        /// nearest if a reservation fails, so two golfers starting together
        /// don't both give up on the same cart.
        /// </summary>
        public static Building_GolfCart FindAndReserveCart(Pawn p, Job job, IntVec3 near, float range, Building_GolfCart skip = null)
        {
            if (p?.Map == null || job == null) return null;
            List<Building_GolfCart> found = new List<Building_GolfCart>();
            foreach (Thing t in p.Map.listerThings.ThingsOfDef(GolfDefOf.ColonyGolf_GolfCart))
            {
                if (!(t is Building_GolfCart cart) || cart == skip || !cart.Available(p) || !NearCourse(cart)) continue;
                if (cart.Position.DistanceTo(near) > range) continue;
                found.Add(cart);
            }
            if (found.Count == 0) return null;
            found.Sort((a, b) => a.Position.DistanceToSquared(near).CompareTo(b.Position.DistanceToSquared(near)));
            for (int i = 0; i < found.Count; i++)
            {
                if (p.Reserve(found[i], job, 1, -1, null, errorOnFailed: false)) return found[i];
            }
            return null;
        }

        /// <summary>Kept for older call sites; prefers a reserved cart near <paramref name="near"/>.</summary>
        public static Building_GolfCart FindCart(Pawn p, IntVec3 near) =>
            FindAndReserveCart(p, p?.CurJob, near, Building_GolfCart.PickupRange);

        public static bool IsRiding(Pawn p) =>
            p?.health?.hediffSet != null && p.health.hediffSet.HasHediff(GolfDefOf.ColonyGolf_RidingCart);

        public static void StartRiding(Pawn p)
        {
            if (p?.health == null || IsRiding(p)) return;
            p.health.AddHediff(GolfDefOf.ColonyGolf_RidingCart);
        }

        public static void StopRiding(Pawn p)
        {
            Hediff h = p?.health?.hediffSet?.GetFirstHediffOfDef(GolfDefOf.ColonyGolf_RidingCart);
            if (h != null) p.health.RemoveHediff(h);
        }
    }

    /// <summary>The riding hediff removes itself if the golfer isn't on a cart round anymore.</summary>
    public class Hediff_RidingGolfCart : HediffWithComps
    {
        public override bool ShouldRemove =>
            base.ShouldRemove || pawn == null || pawn.Dead || pawn.Downed
            || !(pawn.jobs?.curDriver is JobDriver_PlayGolf d) || d.Cart == null;
    }

    /// <summary>Draws the carts golfers are riding: under them while moving, parked beside them otherwise.</summary>
    public class GolfCartRenderer : MapComponent
    {
        private class Parked
        {
            public Vector3 pos;
            public Rot4 rot;
        }

        private readonly Dictionary<Pawn, Parked> parked = new Dictionary<Pawn, Parked>();

        public GolfCartRenderer(Map map) : base(map) { }

        public override void MapComponentUpdate()
        {
            if (Find.CurrentMap != map) return;
            // No carts on this map: nothing to draw (and no per-pawn hediff checks).
            if (map.listerThings.ThingsOfDef(GolfDefOf.ColonyGolf_GolfCart).Count == 0)
            {
                parked.Clear();
                return;
            }
            if (parked.Count > 0 && Time.frameCount % 300 == 0)
            {
                List<Pawn> gone = null;
                foreach (Pawn k in parked.Keys)
                    if (k == null || !k.Spawned || k.Map != map) (gone ?? (gone = new List<Pawn>())).Add(k);
                if (gone != null) foreach (Pawn k in gone) parked.Remove(k);
            }
            Graphic g = GolfDefOf.ColonyGolf_GolfCart.graphic;
            IReadOnlyList<Pawn> pawns = map.mapPawns.AllPawnsSpawned;
            for (int i = 0; i < pawns.Count; i++)
            {
                Pawn p = pawns[i];
                if (!GolfCartUtility.IsRiding(p))
                {
                    if (parked.Count > 0) parked.Remove(p);
                    continue;
                }
                bool moving = p.pather != null && p.pather.Moving;
                if (moving || !parked.TryGetValue(p, out Parked spot))
                {
                    // Riding: the cart sits under the golfer. Remember where it would park:
                    // one cell to the side of where they stop.
                    Rot4 rot = p.Rotation;
                    Vector3 side = rot.Rotated(RotationDirection.Clockwise).FacingCell.ToVector3() * 0.85f;
                    spot = new Parked { pos = p.DrawPos + side, rot = rot };
                    if (moving)
                    {
                        parked[p] = spot;
                        Draw(g, p.DrawPos + new Vector3(0f, 0f, -0.15f), rot, p.DrawPos.y - 0.02f);
                        continue;
                    }
                    parked[p] = spot;
                }
                Draw(g, spot.pos, spot.rot, AltitudeLayer.ItemImportant.AltitudeFor());
            }
        }

        private static void Draw(Graphic g, Vector3 pos, Rot4 rot, float y)
        {
            pos.y = y;
            Mesh mesh = g.MeshAt(rot);
            Material mat = g.MatAt(rot);
            Graphics.DrawMesh(mesh, pos, Quaternion.identity, mat, 0);
        }
    }
}
