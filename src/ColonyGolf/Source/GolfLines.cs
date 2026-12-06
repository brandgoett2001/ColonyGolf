using System.Collections.Generic;
using System.Linq;
using RimWorld;
using Verse;

namespace ColonyGolf
{
    /// <summary>
    /// Trash talk and flavor lines for golf messages, with no-repeat picking.
    /// Tokens: {A} speaker, {B} target, {Aform}/{Bform} recent form (e.g. "+0.3"),
    /// {Ascore}/{Bscore} tournament score to par (e.g. "-2").
    /// Lines are picked per category, avoiding the last several used.
    /// </summary>
    public static class GolfLines
    {
        /// <summary>How many recent lines per category are kept out of the draw.</summary>
        public const int NoRepeatMemory = 10;

        private static readonly Dictionary<string, List<string>> recent = new Dictionary<string, List<string>>();

        // ---------------------------------------------------------------- takeover (new champion)

        public static readonly string[] Takeover_Base =
        {
            "{A} to {B}: \"Nice try. The ball goes in the little hole, by the way.\"",
            "{A} to {B}: \"You can keep your old scorecard. Frame it.\"",
            "{A} to {B}: \"The water hazard says hi.\"",
            "{A} to {B}: \"First place looks good on me, don't you think?\"",
            "{A} to {B}: \"Don't worry, somebody has to carry the bag.\"",
            "{A} to {B}: \"I'd give you a tip, but you'd just slice it.\"",
            "{A} to {B}: \"Was that a swing or a sneeze?\"",
            "{A} to {B}: \"{Aform} a hole. Write it down. Actually, I'll write it down for you.\"",
            "{A} to {B}: \"You were averaging {Bform}? Bold of you to call that a reign.\"",
            "{A} to {B}: \"The crown's a little sweaty. Did you cry in it?\"",
            "{A} to {B}: \"Hey, at least you're still the best golfer named {B}.\"",
            "{A} to {B}: \"Don't take it hard. Take it from the rough, like usual.\"",
            "{A} to {B}: \"I'll be sure to mention you in my acceptance speech. Briefly.\"",
            "{A} to {B}: \"Somebody fetch {B} a mulligan. Make it a big one.\"",
            "{A} to {B}: \"The leaderboard finally got fixed.\"",
            "{A} to {B}: \"Your putter called. It wants a new owner.\"",
            "{A} to {B}: \"You're still in my top two. Of two.\"",
            "{A} to {B}: \"Wear sunscreen out there. It's bright in my shadow.\"",
            "{A} to {B}: \"Fore! That's how many holes I'll give you as a head start next time.\"",
            "{A} to {B}: \"Ever thought about horseshoes? Way bigger target.\"",
            "{A} to {B}: \"I'd say 'good game,' but I respect you too much to lie.\"",
            "{A} to {B}: \"Practice green's open all night. Just saying.\"",
            "{A} to {B}: \"It's not you, it's your short game. And your long game.\"",
            "{A} to {B}: \"I sank more putts this week than you've sunk all year.\"",
            "{A} to {B}: \"Bunker lessons are free on Tuesdays. I'll save you a seat. In the sand.\"",
            "{A} grins at {B}: \"Champion. Say it with me. Cham-pi-on.\"",
            "{A} hands {B} a tee: \"Here, so you remember where the game starts.\"",
            "{A} pats {B} on the shoulder: \"There's always next season. And the one after that.\"",
            "{A} pretends to polish an invisible crown in front of {B}.",
            "{A} asks {B} for an autograph, \"for the 'former champions' wall.\"",
            "{A} whistles a victory tune every time {B} walks past the course.",
            "{A} to {B}: \"Nothing personal. It's strictly numbers. Mine are better.\"",
            "{A} to {B}: \"{Aform} a hole beats {Bform} a hole. Math is cruel.\"",
            "{A} to {B}: \"I'd let you hold the trophy, but you'd probably three-putt it.\"",
            "{A} to {B}: \"If you need me, I'll be at the top of the leaderboard.\"",
        };

        /// <summary>Extra-savage lines for Abrasive speakers.</summary>
        public static readonly string[] Takeover_Abrasive =
        {
            "{A} to {B}: \"Was your plan to lose slowly, or did that just happen?\"",
            "{A} to {B}: \"Muffalo have better swings than you.\"",
            "{A} to {B}: \"Your follow-through looks like a dropped chair.\"",
            "{A} to {B}: \"Champion? You were a placeholder.\"",
            "{A} to {B}: \"I've seen boomalopes with better aim.\"",
            "{A} to {B}: \"You should golf at night. Fewer witnesses.\"",
            "{A} to {B}: \"Next time bring a shovel. You spend enough time in the sand.\"",
            "{A} to {B}: \"Keep your head down. Mostly so I don't have to look at it.\"",
        };

        /// <summary>Gracious lines for Kind speakers.</summary>
        public static readonly string[] Takeover_Kind =
        {
            "{A} to {B}: \"You pushed me to get better. Rematch soon?\"",
            "{A} to {B}: \"Honestly, your swing is prettier. My putts were just luckier.\"",
            "{A} to {B}: \"The crown's mine for now. Let's see you take it back.\"",
            "{A} offers {B} a hand: \"Great competition. Same time tomorrow?\"",
            "{A} to {B}: \"Couldn't have done it without you setting the bar.\"",
            "{A} to {B}: \"I learned half my game watching you. The good half.\"",
        };

        // ---------------------------------------------------------------- tournament lead change

        public static readonly string[] Lead_Base =
        {
            "{A} to {B}: \"Clubhouse is mine. Enjoy the view from second.\"",
            "{A} to {B}: \"{Ascore} beats {Bscore}. I checked twice.\"",
            "{A} to {B}: \"Better luck next tournament. Or the one after.\"",
            "{A} to {B}: \"You set the bar. I just stepped over it.\"",
            "{A} to {B}: \"Hope you didn't engrave that trophy yet.\"",
            "{A} to {B}: \"Sit down, {B}. Your number's been beaten.\"",
            "{A} to {B}: \"Somebody tell the engraver to put the chisel down.\"",
            "{A} to {B}: \"Lead's lonely, but I'll manage.\"",
            "{A} to {B}: \"Thanks for keeping my seat warm.\"",
            "{A} to {B}: \"{Bscore}? Cute. Watch this: {Ascore}.\"",
            "{A} to {B}: \"Don't look at the scoreboard. Trust me.\"",
            "{A} to {B}: \"You were leader for a whole afternoon. Proud of you.\"",
            "{A} to {B}: \"Should've played faster. Or better. Mostly better.\"",
            "{A} to {B}: \"The trophy and I are already on a first-name basis.\"",
            "{A} to {B}: \"I'd say sorry, but my scorecard says otherwise.\"",
            "{A} to {B}: \"Wipe that smile off the clubhouse board. It's mine now.\"",
            "{A} to {B}: \"New number to beat: {Ascore}. Good luck with that.\"",
            "{A} to {B}: \"The green was fast today. So was I.\"",
            "{A} to {B}: \"Your round was great, right up until mine.\"",
            "{A} to {B}: \"I'll wave from the podium.\"",
            "{A} to {B}: \"First place called. It said it's seeing someone new.\"",
            "{A} to {B}: \"That lead? Borrowed it. Not giving it back.\"",
            "{A} to {B}: \"You'll want to stretch. Long wait in second place.\"",
            "{A} to {B}: \"Leaderboard's been updated. You might want to sit for this.\"",
            "{A} strolls past {B} and taps the scoreboard twice.",
            "{A} tips an imaginary cap at {B} on the way to the clubhouse.",
            "{A} asks {B} how {Bscore} is spelled, \"for the history books.\"",
            "{A} to {B}: \"Somewhere, a crowd is chanting my name. Probably.\"",
            "{A} to {B}: \"Nice round, {B}. Nicer round, me.\"",
            "{A} to {B}: \"I'd frame your card, but it's not a winning one.\"",
        };

        public static readonly string[] Lead_Abrasive =
        {
            "{A} to {B}: \"{Bscore} was never going to hold up. Neither were you.\"",
            "{A} to {B}: \"Second place gets a participation thought. Enjoy it.\"",
            "{A} to {B}: \"Did you play the course or just wander it?\"",
            "{A} to {B}: \"Go practice. Somewhere I can't see.\"",
            "{A} to {B}: \"You choked. Loudly.\"",
        };

        public static readonly string[] Lead_Kind =
        {
            "{A} to {B}: \"Whew, you made me work for that one!\"",
            "{A} to {B}: \"Still anyone's tournament. Good luck out there!\"",
            "{A} to {B}: \"Your {Bscore} had me sweating the whole back nine.\"",
            "{A} to {B}: \"Lucky bounces, I swear. You played great.\"",
        };

        // ---------------------------------------------------------------- rivalry formed

        public static readonly string[] Rivalry_Base =
        {
            "{A} and {B} can't stop comparing scorecards. A golf rivalry is born.",
            "{A} and {B} are neck and neck at the top of the leaderboard. Things are getting competitive.",
            "{A} has started calling {B} \"my future runner-up.\" It's a rivalry now.",
            "{A} and {B} both claim the course record is \"basically theirs.\" Rivalry on.",
            "{A} ({Aform}) and {B} ({Bform}) are separated by a hair. Nobody is talking about anything else.",
            "{A} caught {B} measuring putts at midnight. {B} caught {A} doing the same. Rivalry declared.",
            "{A} and {B} now refuse to share a golf cart. They don't have one, but still.",
            "{A} has a list of {B}'s bad shots. {B} has a longer list of {A}'s. Rivalry on.",
            "{A} and {B} started a friendly wager. It stopped being friendly by hole 3.",
            "{A} and {B} each accuse the other of \"creative math\" on the scorecard. Golf rivalry!",
            "{A} keeps \"accidentally\" standing in {B}'s putting line. {B} noticed. Rivalry begins.",
            "{A} and {B} are now only speaking in golf terms around each other. Fore.",
            "{A} challenged {B} to a duel. With putters. At dawn. It's a rivalry.",
            "{A} and {B} were seen glaring at each other across the green. It's official.",
            "{A} painted \"{A} Country Club\" on the first tee. {B} painted over it. The rivalry is on.",
            "{A} and {B} have each declared themselves \"the real champion.\" Only one can be right.",
            "{A} and {B} keep bumping into each other on the practice tee. On purpose.",
            "The colony has taken sides: Team {A} or Team {B}. A golf rivalry is born.",
            "{A} and {B} are both convinced the wind favors the other. Rivalry declared.",
            "{A} and {B} counted each other's strokes. Out loud. A rivalry is born.",
            "{A} called {B}'s swing \"interpretive dance.\" {B} took it personally. Rivalry on.",
            "{A} and {B} now high-five each other aggressively. Too aggressively.",
            "{A} and {B} were both spotted studying the leaderboard like it's a treasure map.",
            "{A} and {B} each insist they're \"just having fun.\" Nobody believes them.",
            "{A} and {B} were overheard arguing about whether a gimme is ever really a gimme.",
            "{A} and {B} keep score on each other's scorecards now. Trust has left the course.",
        };

        // ---------------------------------------------------------------- picking

        public static string Takeover(Pawn speaker, Pawn target) =>
            Fill(Pick("takeover", Pool(speaker, Takeover_Base, Takeover_Abrasive, Takeover_Kind)), speaker, target);

        public static string LeadChange(Pawn speaker, Pawn target, int speakerToPar, int targetToPar) =>
            Fill(Pick("lead", Pool(speaker, Lead_Base, Lead_Abrasive, Lead_Kind)), speaker, target,
                GolfUtility.ToParString(speakerToPar), GolfUtility.ToParString(targetToPar));

        public static string Rivalry(Pawn a, Pawn b) => Fill(Pick("rivalry", Rivalry_Base), a, b);

        /// <summary>
        /// The base lines, plus trait lines for Abrasive or Kind speakers. Trait lines
        /// make up about half the draw when they apply, so personality shows through.
        /// </summary>
        private static IList<string> Pool(Pawn speaker, string[] baseLines, string[] abrasive, string[] kind)
        {
            string[] extra = null;
            if (HasTrait(speaker, "Abrasive")) extra = abrasive;
            else if (HasTrait(speaker, "Kind")) extra = kind;
            if (extra == null) return baseLines;
            if (Rand.Chance(0.5f)) return extra;
            return baseLines;
        }

        public static bool HasTrait(Pawn p, string defName)
        {
            TraitDef def = DefDatabase<TraitDef>.GetNamedSilentFail(defName);
            return def != null && p?.story?.traits != null && p.story.traits.HasTrait(def);
        }

        /// <summary>Random line from the pool that isn't among the last few used in this category.</summary>
        public static string Pick(string category, IList<string> pool)
        {
            if (!recent.TryGetValue(category, out List<string> used))
            {
                used = new List<string>();
                recent[category] = used;
            }
            List<string> fresh = pool.Where(l => !used.Contains(l)).ToList();
            string line = (fresh.Count > 0 ? fresh : pool.ToList()).RandomElement();
            used.Add(line);
            if (used.Count > NoRepeatMemory) used.RemoveAt(0);
            return line;
        }

        private static string Fill(string line, Pawn a, Pawn b, string aScore = "E", string bScore = "E")
        {
            GolfTracker tracker = GolfTracker.Get;
            string aForm = tracker?.RecordFor(a, create: false)?.FormString() ?? "-";
            string bForm = tracker?.RecordFor(b, create: false)?.FormString() ?? "-";
            return line.Replace("{A}", a?.LabelShortCap ?? "Someone")
                .Replace("{B}", b?.LabelShortCap ?? "someone")
                .Replace("{Aform}", aForm).Replace("{Bform}", bForm)
                .Replace("{Ascore}", aScore).Replace("{Bscore}", bScore);
        }
    }
}
