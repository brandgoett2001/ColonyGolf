using System;
using System.Collections.Generic;
using System.Reflection;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.AI;
using Verse.AI.Group;

namespace ColonyGolf
{
    /// <summary>Which guest mod brought this pawn to the colony (v1.1).</summary>
    public enum GuestSource
    {
        None,
        Hospitality,
        Hotel,
    }

    /// <summary>
    /// v1.1 soft integration with the Hospitality and Hotels and Recreation guest mods.
    ///
    /// Nothing here references either mod at compile time. Each mod is found at runtime
    /// (ModsConfig.IsActive plus a type lookup), and everything we call is bound by name with
    /// reflection and wrapped in try/catch. With neither mod installed, <see cref="AnyActive"/> is
    /// false and none of this runs. There are no Harmony patches and no required load order.
    ///
    /// What we rely on:
    /// - Hospitality (Orion.Hospitality): its guests' lord job is Hospitality.LordJob_VisitColony, and
    ///   its recreation picker (JobGiver_Relax) tries every JoyGiverDef, including ours.
    ///   Guests may only use things inside their guest area (ForbidUtility is patched by Hospitality).
    /// - Hotels and Recreation (ROBTRG.HotelsAndRecreation): the documented add-on API.
    ///   RJWHotel.HotelHooks.GuestActivities lists extra place-based JoyGiverDefs guests may use,
    ///   and RJWHotel.HotelApi (IsGuest, CanAccess, Sell) is documented as stable for reflection.
    /// </summary>
    public static class GolfGuestCompat
    {
        public const string HospitalityId = "Orion.Hospitality";
        public const string HotelsId = "ROBTRG.HotelsAndRecreation";
        public const string GiverDefName = "ColonyGolf_PlayGolf";

        private static bool resolved;
        private static bool hospitalityOn;
        private static bool hotelOn;
        private static bool hospitalityBroken;   // mod is loaded but its guest type wasn't found
        private static bool hotelBroken;

        private static Type hospitalityLordJob;
        private static Type hotelLordJob;
        private static FieldInfo hospitalityLeaving;   // LordJob_VisitColony.leaving
        private static FieldInfo hotelLeaveNow;        // LordJob_HotelStay.leaveNow
        private static Func<Pawn, bool> hotelIsGuest;
        private static Func<Pawn, IntVec3, bool> hotelCanAccess;
        private static Func<Pawn, float, float, string, string, int, int, Thing, float> hotelSell;
        private static MethodInfo hotelFor;
        private static MethodInfo hotelInHotel;
        private static bool hotelActivityRegistered;
        private static string hotelNote = "";

        public static bool HospitalityActive { get { Resolve(); return hospitalityOn; } }
        public static bool HotelsActive { get { Resolve(); return hotelOn; } }
        public static bool AnyActive { get { Resolve(); return hospitalityOn || hotelOn; } }

        /// <summary>
        /// Whether a mod with this package id is loaded. Package ids are compared without case (the game stores them
        /// in lower case), and this never throws.
        /// </summary>
        private static bool ModActive(string packageId)
        {
            try
            {
                if (ModsConfig.IsActive(packageId) || ModsConfig.IsActive(packageId.ToLowerInvariant())) return true;
                foreach (ModContentPack mod in LoadedModManager.RunningModsListForReading)
                {
                    if (string.Equals(mod.PackageId, packageId, StringComparison.OrdinalIgnoreCase)
                        || string.Equals(mod.PackageIdPlayerFacing, packageId, StringComparison.OrdinalIgnoreCase)) return true;
                }
            }
            catch (Exception) { }
            return false;
        }

        private static T Bind<T>(Type type, string name) where T : class
        {
            if (type == null) return null;
            try
            {
                MethodInfo m = type.GetMethod(name, BindingFlags.Public | BindingFlags.Static);
                return m == null ? null : Delegate.CreateDelegate(typeof(T), m, false) as T;
            }
            catch (Exception) { return null; }
        }

        private static void Resolve()
        {
            if (resolved) return;
            resolved = true;
            try
            {
                if (ModActive(HospitalityId))
                {
                    hospitalityLordJob = GenTypes.GetTypeInAnyAssembly("Hospitality.LordJob_VisitColony");
                    if (hospitalityLordJob != null)
                    {
                        hospitalityOn = true;
                        hospitalityLeaving = hospitalityLordJob.GetField("leaving", BindingFlags.Public | BindingFlags.Instance | BindingFlags.NonPublic);
                    }
                    else
                    {
                        hospitalityBroken = true;
                        Log.Warning("[Colony Golf] Hospitality is active, but its guest type wasn't found. Guest golfing from Hospitality is off.");
                    }
                }
            }
            catch (Exception e)
            {
                hospitalityOn = false;
                hospitalityBroken = true;
                Log.Warning("[Colony Golf] Couldn't set up Hospitality support, so it's off: " + e.Message);
            }
            try
            {
                if (ModActive(HotelsId))
                {
                    hotelLordJob = GenTypes.GetTypeInAnyAssembly("RJWHotel.LordJob_HotelStay");
                    Type api = GenTypes.GetTypeInAnyAssembly("RJWHotel.HotelApi");
                    hotelIsGuest = Bind<Func<Pawn, bool>>(api, "IsGuest");
                    hotelCanAccess = Bind<Func<Pawn, IntVec3, bool>>(api, "CanAccess");
                    hotelSell = Bind<Func<Pawn, float, float, string, string, int, int, Thing, float>>(api, "Sell");
                    Type comp = GenTypes.GetTypeInAnyAssembly("RJWHotel.MapComponent_Hotel");
                    hotelFor = comp?.GetMethod("For", BindingFlags.Public | BindingFlags.Static, null, new[] { typeof(Map) }, null);
                    hotelInHotel = comp?.GetMethod("InHotel", BindingFlags.Public | BindingFlags.Instance, null, new[] { typeof(IntVec3) }, null);
                    if (hotelLordJob != null) hotelLeaveNow = hotelLordJob.GetField("leaveNow", BindingFlags.Public | BindingFlags.Instance | BindingFlags.NonPublic);
                    hotelOn = hotelLordJob != null || hotelIsGuest != null;
                    if (!hotelOn)
                    {
                        hotelBroken = true;
                        Log.Warning("[Colony Golf] Hotels and Recreation is active, but its guest API wasn't found. Guest golfing from that mod is off.");
                    }
                }
            }
            catch (Exception e)
            {
                hotelOn = false;
                hotelBroken = true;
                Log.Warning("[Colony Golf] Couldn't set up Hotels and Recreation support, so it's off: " + e.Message);
            }
        }

        /// <summary>Called once at startup (after defs are loaded): lists golf as a guest activity for Hotels and Recreation.</summary>
        public static void RegisterAtStartup()
        {
            Resolve();
            if (hospitalityOn)
            {
                Log.Message("[Colony Golf] Hospitality found: its guests can play golf as a recreation choice (inside their guest area).");
            }
            if (!hotelOn) return;
            try
            {
                Type hooks = GenTypes.GetTypeInAnyAssembly("RJWHotel.HotelHooks");
                FieldInfo f = hooks?.GetField("GuestActivities", BindingFlags.Public | BindingFlags.Static);
                ICollection<string> set = f?.GetValue(null) as ICollection<string>;
                if (set == null)
                {
                    hotelNote = "this version of Hotels and Recreation has no GuestActivities hook";
                    Log.Warning("[Colony Golf] Hotels and Recreation found, but it has no GuestActivities hook, so its guests can't pick golf.");
                    return;
                }
                set.Add(GiverDefName);
                hotelActivityRegistered = true;
                Log.Message("[Colony Golf] Hotels and Recreation found: golf added to its guest activities (inside the hotel area).");
            }
            catch (Exception e)
            {
                hotelNote = "registering failed";
                Log.Warning("[Colony Golf] Couldn't register golf with Hotels and Recreation: " + e.Message);
            }
        }

        /// <summary>Short status lines for the mod settings window.</summary>
        public static string StatusLine(GuestSource source)
        {
            Resolve();
            if (source == GuestSource.Hospitality)
                return hospitalityOn ? "Hospitality: found. Its guests can pick golf when they want recreation."
                    : hospitalityBroken ? "Hospitality: found, but this version isn't supported, so its guests can't golf." : "Hospitality: not installed (optional).";
            if (!hotelOn) return hotelBroken ? "Hotels and Recreation: found, but this version isn't supported, so its guests can't golf." : "Hotels and Recreation: not installed (optional).";
            return hotelActivityRegistered ? "Hotels and Recreation: found. Golf is on its guest activity list."
                : "Hotels and Recreation: found, but golf couldn't be added (" + (hotelNote == "" ? "unknown" : hotelNote) + ").";
        }

        public static string SourceLabel(GuestSource s) =>
            s == GuestSource.Hospitality ? "Hospitality" : s == GuestSource.Hotel ? "Hotels and Recreation" : "";

        // ------------------------------------------------------------------ who is a guest

        /// <summary>Cheap on hot paths: false immediately when neither mod is installed or the pawn is a colonist.</summary>
        public static GuestSource SourceOf(Pawn p)
        {
            if (p == null || !AnyActive) return GuestSource.None;
            if (p.Faction == Faction.OfPlayer || p.Dead || p.Destroyed) return GuestSource.None;
            try
            {
                LordJob job = p.GetLord()?.LordJob;
                if (job == null) return GuestSource.None;
                if (hospitalityOn && hospitalityLordJob.IsInstanceOfType(job)) return GuestSource.Hospitality;
                if (hotelOn)
                {
                    if (hotelLordJob != null ? hotelLordJob.IsInstanceOfType(job) : hotelIsGuest != null && hotelIsGuest(p)) return GuestSource.Hotel;
                }
            }
            catch (Exception) { }
            return GuestSource.None;
        }

        /// <summary>True when the guest's group is on its way out (so no new golf).</summary>
        public static bool IsLeaving(Pawn p)
        {
            try
            {
                LordJob job = p.GetLord()?.LordJob;
                if (job != null)
                {
                    if (hospitalityLeaving != null && hospitalityLordJob.IsInstanceOfType(job) && hospitalityLeaving.GetValue(job) is bool a && a) return true;
                    if (hotelLeaveNow != null && hotelLordJob != null && hotelLordJob.IsInstanceOfType(job) && hotelLeaveNow.GetValue(job) is bool b && b) return true;
                }
                switch (p.mindState?.duty?.def?.defName)
                {
                    case "ExitMapBest":
                    case "ExitMapBestAndDefendSelf":
                    case "ExitMapRandom":
                    case "TravelOrLeave":
                    case "TravelOrWait":
                        return true;
                }
            }
            catch (Exception) { }
            return false;
        }

        // ------------------------------------------------------------------ where a guest may go

        /// <summary>
        /// Whether a guest may use this tee or cup. The player forbidding a thing closes it to guests.
        /// Hospitality keeps guests inside their guest area through ForbidUtility, which IsForbidden respects.
        /// Hotels and Recreation guests need the hotel area and their package's zones.
        /// </summary>
        public static bool SpotAllowed(Pawn guest, GuestSource source, Thing t)
        {
            if (t == null || !t.Spawned || t.Map != guest.Map) return false;
            if (t.IsForbidden(Faction.OfPlayer) || t.IsForbidden(guest)) return false;
            return CellAllowed(guest, source, t.Position);
        }

        /// <summary>Whether a guest may stand on this cell: inside their allowed area (Hospitality's guest area), and for Hotels and Recreation also the hotel area and package zones.</summary>
        public static bool CellAllowed(Pawn guest, GuestSource source, IntVec3 c)
        {
            try
            {
                // Vanilla's own area check. Hospitality hooks it, so for its guests this is their guest area.
                if (!c.InAllowedArea(guest)) return false;
                if (source != GuestSource.Hotel) return true;
                Map map = guest.Map;
                if (hotelFor != null && hotelInHotel != null && map != null)
                {
                    object comp = hotelFor.Invoke(null, new object[] { map });
                    if (comp != null && !(bool)hotelInHotel.Invoke(comp, new object[] { c })) return false;
                }
                if (hotelCanAccess != null && !hotelCanAccess(guest, c)) return false;
            }
            catch (Exception) { return false; }
            return true;
        }

        // ------------------------------------------------------------------ green fees

        /// <summary>
        /// Takes a small green fee from a guest and returns what was actually paid (0 when they have nothing to spare;
        /// they still get to play). Hospitality guests pay silver from their pockets, dropped for colonists to haul, like
        /// when they buy things. Hotels and Recreation guests pay through its own sales API, so the money lands in the
        /// hotel's safe and the Finance page.
        /// </summary>
        public static int ChargeGuest(Pawn guest, GuestSource source, int silver, Thing near)
        {
            if (silver <= 0) return 0;
            try
            {
                if (source == GuestSource.Hotel)
                {
                    if (hotelSell == null) return 0;
                    // category 2 = Recreation, finance row 3 = Admission
                    return Mathf.RoundToInt(hotelSell(guest, silver, 0f, "green fee", "the golf course", 2, 3, null));
                }
                if (source == GuestSource.Hospitality)
                {
                    ThingOwner inv = guest.inventory?.innerContainer;
                    if (inv == null) return 0;
                    Thing stack = null;
                    for (int i = 0; i < inv.Count; i++) if (inv[i].def == ThingDefOf.Silver) { stack = inv[i]; break; }
                    if (stack == null) return 0;
                    int pay = Mathf.Min(silver, stack.stackCount);
                    if (pay <= 0) return 0;
                    Map map = guest.MapHeld;
                    IntVec3 cell = near != null && near.Spawned ? near.Position : guest.Position;
                    return inv.TryDrop(stack, cell, map, ThingPlaceMode.Near, pay, out Thing _) ? pay : 0;
                }
            }
            catch (Exception e)
            {
                Log.ErrorOnce("[Colony Golf] Couldn't take a guest's green fee: " + e.Message, 7710044);
            }
            return 0;
        }
    }

    /// <summary>Runs the soft-integration setup once the game has finished loading defs.</summary>
    [StaticConstructorOnStartup]
    public static class GolfGuestStartup
    {
        static GolfGuestStartup()
        {
            try { GolfGuestCompat.RegisterAtStartup(); }
            catch (Exception e) { Log.Warning("[Colony Golf] Guest golf setup failed (guests just won't golf): " + e.Message); }
        }
    }
}
