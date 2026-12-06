using RimWorld;
using Verse;

namespace ColonyGolf
{
    /// <summary>Mood buff for whoever is currently the Colony Golf Champion.</summary>
    public class ThoughtWorker_GolfChampion : ThoughtWorker
    {
        protected override ThoughtState CurrentStateInternal(Pawn p)
        {
            GolfTracker tracker = GolfTracker.Get;
            return tracker != null && tracker.IsChampion(p) ? ThoughtState.ActiveAtStage(0) : ThoughtState.Inactive;
        }
    }
}
