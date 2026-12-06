using System.Collections.Generic;
using RimWorld;
using Verse;

namespace ColonyGolf
{
    /// <summary>
    /// Adds an occasional extra sentence to golf interactions in the social log,
    /// picked by the initiator's traits, how the two compare on form, rivalry and
    /// the champion title.
    /// </summary>
    public static class GolfSocialFlavor
    {
        public static void Add(string family, Pawn initiator, Pawn recipient, List<RulePackDef> extra, float chance)
        {
            if (extra == null || !Rand.Chance(chance)) return;
            var options = new List<string>();
            if (GolfLines.HasTrait(initiator, "Abrasive")) options.Add("Abrasive");
            if (GolfLines.HasTrait(initiator, "Kind")) options.Add("Kind");
            GolfTracker tracker = GolfTracker.Get;
            if (tracker != null)
            {
                if (tracker.AreRivals(initiator, recipient)) options.Add("Rivals");
                if (tracker.IsChampion(initiator)) options.Add("Champion");
                GolfRecord a = tracker.RecordFor(initiator, create: false);
                GolfRecord b = tracker.RecordFor(recipient, create: false);
                if (a != null && b != null && a.Qualified && b.Qualified)
                {
                    float diff = a.RecentAverage - b.RecentAverage;
                    if (diff <= -0.3f) options.Add("Ahead");
                    else if (diff >= 0.3f) options.Add("Behind");
                }
            }
            if (options.Count == 0) return;
            RulePackDef pack = DefDatabase<RulePackDef>.GetNamedSilentFail($"ColonyGolf_Sentence_{family}_{options.RandomElement()}");
            if (pack != null) extra.Add(pack);
        }
    }

    /// <summary>Golf banter between colonists playing at the same time.</summary>
    public class InteractionWorker_GolfBanter : InteractionWorker
    {
        public override void Interacted(Pawn initiator, Pawn recipient, List<RulePackDef> extraSentencePacks, out string letterText,
            out string letterLabel, out LetterDef letterDef, out LookTargets lookTargets)
        {
            letterText = null;
            letterLabel = null;
            letterDef = null;
            lookTargets = null;
            GolfSocialFlavor.Add("Banter", initiator, recipient, extraSentencePacks, 0.35f);
        }

        public override float RandomSelectionWeight(Pawn initiator, Pawn recipient)
        {
            if (!BothGolfing(initiator, recipient)) return 0f;
            return GolfTracker.Get?.AreRivals(initiator, recipient) == true ? 0.3f : 0.8f;
        }

        public static bool BothGolfing(Pawn a, Pawn b) =>
            a?.jobs?.curDriver is JobDriver_PlayGolf && b?.jobs?.curDriver is JobDriver_PlayGolf;
    }

    /// <summary>Trash talk: between golf rivals on the course, or from abrasive golfers.</summary>
    public class InteractionWorker_GolfTrashTalk : InteractionWorker
    {
        public override void Interacted(Pawn initiator, Pawn recipient, List<RulePackDef> extraSentencePacks, out string letterText,
            out string letterLabel, out LetterDef letterDef, out LookTargets lookTargets)
        {
            letterText = null;
            letterLabel = null;
            letterDef = null;
            lookTargets = null;
            GolfSocialFlavor.Add("Trash", initiator, recipient, extraSentencePacks, 0.5f);
        }

        public override float RandomSelectionWeight(Pawn initiator, Pawn recipient)
        {
            if (!InteractionWorker_GolfBanter.BothGolfing(initiator, recipient)) return 0f;
            if (GolfTracker.Get?.AreRivals(initiator, recipient) == true) return 0.5f;
            return GolfPersonality.IsSoreLoser(initiator) ? 0.2f : 0.03f;
        }
    }

    /// <summary>Social opinion of a golf rival (the top two golfers).</summary>
    public class ThoughtWorker_GolfRival : ThoughtWorker
    {
        protected override ThoughtState CurrentSocialStateInternal(Pawn p, Pawn otherPawn)
        {
            GolfTracker tracker = GolfTracker.Get;
            if (tracker == null || !tracker.AreRivals(p, otherPawn)) return ThoughtState.Inactive;
            return ThoughtState.ActiveAtStage(GolfPersonality.IsSoreLoser(p) ? 1 : 0);
        }
    }
}
