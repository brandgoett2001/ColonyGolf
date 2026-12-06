using System.Collections.Generic;
using System.Linq;
using RimWorld;
using UnityEngine;
using Verse;

namespace ColonyGolf
{
    /// <summary>
    /// Colonists reacting to golf: cheering aces, sulking after bad rounds,
    /// trash talk when first place changes hands, and the rivalry between the
    /// top two golfers. Everything here is rare or on a cooldown so it never
    /// floods the message log.
    /// </summary>
    public static class GolfPersonality
    {
        public const float WitnessRange = 14f;

        private static readonly string[] Cheers = { "Woo!", "What a shot!", "No way!", "Ace!", "Get in the hole!", "Unreal!" };

        /// <summary>True for traits that make someone take losing badly (Abrasive, Volatile).</summary>
        public static bool IsSoreLoser(Pawn p)
        {
            var traits = p?.story?.traits;
            if (traits == null) return false;
            TraitDef abrasive = DefDatabase<TraitDef>.GetNamedSilentFail("Abrasive");
            TraitDef nerves = DefDatabase<TraitDef>.GetNamedSilentFail("Nerves");
            if (abrasive != null && traits.HasTrait(abrasive)) return true;
            if (nerves != null && traits.HasTrait(nerves) && traits.DegreeOfTrait(nerves) <= -2) return true; // Volatile
            return false;
        }

        private static void GiveMemory(Pawn p, ThoughtDef def, int stage, Pawn other = null)
        {
            var memories = p?.needs?.mood?.thoughts?.memories;
            if (memories == null || def == null) return;
            Thought_Memory t = ThoughtMaker.MakeThought(def, stage);
            memories.TryGainMemory(t, other);
        }

        public static string RivalryLine(Pawn a, Pawn b) => GolfLines.Rivalry(a, b);

        /// <summary>Nearby colonists who saw a hole in one cheer and remember it.</summary>
        public static int CheerHoleInOne(Pawn golfer)
        {
            if (golfer?.Map == null) return 0;
            Map map = golfer.Map;
            int count = 0;
            foreach (Pawn p in map.mapPawns.FreeColonistsSpawned.ToList())
            {
                if (p == golfer || p.Downed || p.needs?.mood == null) continue;
                if (p.jobs?.curDriver != null && p.jobs.curDriver.asleep) continue;
                if (!p.Position.InHorDistOf(golfer.Position, WitnessRange)) continue;
                if (!GenSight.LineOfSight(p.Position, golfer.Position, map)) continue;
                GiveMemory(p, GolfDefOf.ColonyGolf_SawHoleInOne, 0);
                GiveMemory(p, GolfDefOf.ColonyGolf_AceRespect, 0, golfer);
                if (count < 6)
                {
                    MoteMaker.ThrowText(p.DrawPos + new Vector3(0f, 0f, 0.7f), map, Cheers.RandomElement(), new Color(1f, 0.9f, 0.5f), 3f);
                }
                count++;
            }
            return count;
        }

        /// <summary>A bad full round (about +1 per hole or worse) stings; more for sore losers.</summary>
        public static void AfterRound(Pawn p, int toPar, int holes)
        {
            if (toPar < Mathf.Max(3, holes)) return;
            GiveMemory(p, GolfDefOf.ColonyGolf_BadRound, IsSoreLoser(p) ? 1 : 0);
        }

        /// <summary>Last place in a tournament (of 3 or more).</summary>
        public static void CameLast(Pawn p)
        {
            GiveMemory(p, GolfDefOf.ColonyGolf_BadRound, IsSoreLoser(p) ? 3 : 2);
        }

        /// <summary>First place on the colony leaderboard changed hands.</summary>
        public static void Dethroned(Pawn newChampion, Pawn oldChampion, bool trashTalk)
        {
            if (newChampion == null || oldChampion == null || oldChampion.Dead) return;
            bool sore = IsSoreLoser(oldChampion);
            GiveMemory(oldChampion, GolfDefOf.ColonyGolf_LostFirstPlace, sore ? 1 : 0);
            GiveMemory(oldChampion, GolfDefOf.ColonyGolf_Dethroned, 0, newChampion);
            if (trashTalk && newChampion.Faction == Faction.OfPlayer)
            {
                Messages.Message($"{newChampion.LabelShortCap} takes first place from {oldChampion.LabelShortCap}. " + GolfLines.Takeover(newChampion, oldChampion),
                    new LookTargets(newChampion), MessageTypeDefOf.SilentInput, historical: false);
            }
        }
    }
}
