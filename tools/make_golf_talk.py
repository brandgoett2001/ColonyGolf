"""Generates ColonyGolf/Defs/InteractionDefs/Interactions_Golf.xml and the extra-sentence
RulePackDefs (Defs/RulePackDefs/RulePacks_GolfTalk.xml). Edit the lists here, then run:
python3 tools/make_golf_talk.py"""
import os
from xml.sax.saxutils import escape

ROOT = os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "ColonyGolf", "Defs")
I, R = "[INITIATOR_nameDef]", "[RECIPIENT_nameDef]"

BANTER = [
    f"{I} and {R} [golf_banter] while golfing.",
    f"{I} [golf_complimented] {R}'s [golf_goodshot].",
    f"{I} and {R} argued happily about [golf_topic].",
    f"{I} told {R} a long story about [golf_story].",
    f"{I} and {R} laughed about [golf_mishap].",
    f"{I} showed {R} [golf_tip].",
    f"{I} asked {R} for advice on [golf_topic].",
    f"{I} and {R} agreed that [golf_opinion].",
    f"{I} bet {R} [golf_wager] on the next hole.",
    f"{I} gave {R} a play-by-play of [INITIATOR_possessive] last birdie. Twice.",
    f"{I} and {R} tried to name the course. [golf_name] won the vote.",
    f"{I} helped {R} look for a ball in the rough. They found [golf_found].",
    f"{I} and {R} compared golf gloves. Both had holes in them.",
    f"{I} hummed a little tune while {R} lined up a putt.",
    f"{I} told {R} that [RECIPIENT_possessive] [golf_bodypart] looked very professional today.",
    f"{I} and {R} played rock-paper-scissors to decide who tees off first.",
    f"{I} explained [golf_theory] to {R}, who nodded politely.",
    f"{I} and {R} wondered out loud whether [golf_wonder].",
    f"{I} cheered as {R}'s ball [golf_goodbounce].",
    f"{I} and {R} made up a new rule: [golf_rule].",
    f"{I} pointed out [golf_scenery] to {R} between shots.",
    f"{I} and {R} reminisced about [golf_memory].",
    f"{I} kept {R}'s score and only made [golf_count] mistakes.",
    f"{I} admitted to {R} that [INITIATOR_pronoun] [golf_confession].",
    f"{I} and {R} shared a snack on the walk to the next tee.",
    f"{I} gave {R} a fist bump after a solid par.",
    f"{I} and {R} practiced their celebration dances, just in case.",
    f"{I} asked {R} if the flag was really that far away or if [INITIATOR_pronoun] needed glasses.",
    f"{I} and {R} agreed to blame the wind for everything today.",
    f"{I} and {R} invented a secret handshake for birdies.",
    f"{I} told {R} that [golf_compliment].",
    f"{I} and {R} debated whether golf counts as exercise if you walk slowly.",
    f"{I} quizzed {R} on golf terms. {R} thought an albatross was [golf_albatross].",
    f"{I} and {R} counted the steps to the green and got different numbers.",
    "golf_banter->swapped golf stories",
    "golf_banter->traded swing tips",
    "golf_banter->debated whether the bunker was placed out of spite",
    "golf_banter->joked about the water hazard",
    "golf_banter->ranked every hole from easiest to cruelest",
    "golf_banter->planned an imaginary dream course",
    "golf_complimented->complimented",
    "golf_complimented->cheered",
    "golf_complimented->whistled at",
    "golf_complimented->applauded",
    "golf_goodshot->drive",
    "golf_goodshot->long putt",
    "golf_goodshot->chip shot",
    "golf_goodshot->recovery from the rough",
    "golf_goodshot->bunker escape",
    "golf_goodshot->follow-through",
    "golf_topic->the best grip",
    "golf_topic->whether putting counts as a real shot",
    "golf_topic->which hole is the hardest",
    "golf_topic->who would win a tournament",
    "golf_topic->the right way to read a green",
    "golf_topic->whether a gimme is ever really a gimme",
    "golf_topic->how to stay out of the sand",
    "golf_story->the time a squirrel stole a ball",
    "golf_story->a legendary hole in one nobody else saw",
    "golf_story->a golf course on a glitterworld",
    "golf_story->an uncle who played with a broom",
    "golf_mishap->a ball that bounced off a rock",
    "golf_mishap->a swing that missed the ball entirely",
    "golf_mishap->a putt that circled the cup and left",
    "golf_mishap->a tee shot that went backward somehow",
    "golf_tip->a better stance",
    "golf_tip->how to keep the head down",
    "golf_tip->a trick for reading slopes",
    "golf_tip->the proper waggle",
    "golf_opinion->the third hole is cursed",
    "golf_opinion->putting greens should be twice as big",
    "golf_opinion->bunkers are a personal attack",
    "golf_opinion->the flag is too far away on purpose",
    "golf_wager->a fine meal",
    "golf_wager->a week of dish duty",
    "golf_wager->bragging rights",
    "golf_wager->their dessert",
    "golf_name->Rimrock Links",
    "golf_name->Pebble Patch",
    "golf_name->The Boomalope Bowl",
    "golf_name->Sand and Sorrow National",
    "golf_found->three other balls and a rusty spoon",
    "golf_found->a very offended squirrel",
    "golf_found->nothing, but it was nice to chat",
    "golf_bodypart->swing",
    "golf_bodypart->stance",
    "golf_bodypart->putting face",
    "golf_bodypart->backswing",
    "golf_theory->a complicated theory about wind",
    "golf_theory->why the ball always rolls toward the water",
    "golf_theory->the science of the perfect tee height",
    "golf_wonder->raiders ever take a day off to golf",
    "golf_wonder->mechanoids would be good at putting",
    "golf_wonder->a thrumbo could hit a ball farther than anyone",
    "golf_goodbounce->kicked off a rock and rolled onto the green",
    "golf_goodbounce->dropped in from the fringe",
    "golf_goodbounce->stopped a foot from the cup",
    "golf_rule->a ball that hits a chicken is a free drop",
    "golf_rule->whoever wins the hole picks dinner",
    "golf_rule->no talking during backswings, mostly",
    "golf_scenery->a nice cloud",
    "golf_scenery->a bird that seemed to be judging them",
    "golf_scenery->the sunset over the fairway",
    "golf_memory->their first time on the course",
    "golf_memory->the day someone hit the clubhouse",
    "golf_memory->the best round anyone ever played here",
    "golf_count->two",
    "golf_count->a handful of",
    "golf_count->several hilarious",
    "golf_confession->practices putting in the hallway at night",
    "golf_confession->named [INITIATOR_possessive] putter",
    "golf_confession->has never read the actual rules",
    "golf_compliment->a swing like that belongs on a postcard",
    "golf_compliment->nobody reads a green like [RECIPIENT_objective]",
    "golf_compliment->the course is more fun with [RECIPIENT_objective] on it",
    "golf_albatross->a kind of soup",
    "golf_albatross->a cursed bird",
    "golf_albatross->an insult",
]

TRASH = [
    f"{I} told {R} that [golf_taunt].",
    f"{I} [golf_mocked] {R}'s [golf_badshot].",
    f"{I} asked {R} if [golf_question].",
    f"{I} offered {R} [golf_fakegift].",
    f"{I} narrated {R}'s backswing like a nature documentary.",
    f"{I} coughed loudly during {R}'s putt.",
    f"{I} gave {R}'s last shot a [golf_score] out of ten.",
    f"{I} suggested {R} try [golf_othersport] instead.",
    f"{I} reminded {R} about [golf_shame].",
    f"{I} called {R}'s putter [golf_insultname].",
    f"{I} told {R} that even [golf_creature] could [golf_animalfeat].",
    f"{I} pretended to fall asleep while {R} lined up a shot.",
    f"{I} kept a tally of {R}'s bunker visits and read it out loud.",
    f"{I} told {R} the green breaks left. It broke right.",
    f"{I} laughed a little too hard when {R}'s ball [golf_badbounce].",
    f"{I} told {R} that [RECIPIENT_possessive] [golf_bodypart] needs work. A lot of work.",
    f"{I} asked {R} whether [RECIPIENT_pronoun] was golfing or digging for treasure.",
    f"{I} handed {R} a map of the course \"so [RECIPIENT_pronoun] can find the fairway.\"",
    f"{I} started calling {R} \"[golf_nickname].\"",
    f"{I} told {R} that [INITIATOR_pronoun] could beat [RECIPIENT_objective] [golf_handicap].",
    f"{I} yelled \"Fore!\" at {R} for no reason at all.",
    f"{I} held up a scorecard with {R}'s worst hole circled in red.",
    f"{I} told {R} the water hazard has [RECIPIENT_possessive] picture on the wall.",
    f"{I} slow-clapped as {R} finally got out of the sand.",
    f"{I} offered to carry {R}'s bag \"since it's the only thing [RECIPIENT_pronoun] can carry today.\"",
    f"{I} asked {R} for [RECIPIENT_possessive] secret to hitting every tree on the course.",
    f"{I} explained to {R} that the goal is fewer strokes, not more.",
    f"{I} wrote \"{R} was here\" in the bunker sand.",
    f"{I} told {R} [golf_prediction].",
    f"{I} measured {R}'s drive with a tape measure. It didn't take long.",
    f"{I} told {R} that [golf_backhanded].",
    f"{I} whistled the funeral march as {R} walked to the next tee.",
    f"{I} told {R} that the ball is scared of [RECIPIENT_objective].",
    f"{I} asked {R} to sign [INITIATOR_possessive] scorecard \"as a witness to greatness.\"",
    "golf_taunt->the water hazard sends its regards",
    "golf_taunt->the ball goes in the little hole, actually",
    "golf_taunt->they swing like they're swatting flies",
    "golf_taunt->second place is just the first loser",
    "golf_taunt->the bunker is starting to feel like home for them",
    "golf_taunt->the cup was moved just to make them feel better",
    "golf_mocked->mocked",
    "golf_mocked->slow-clapped",
    "golf_mocked->made a show of yawning at",
    "golf_mocked->did a dramatic reenactment of",
    "golf_mocked->gave a sarcastic golf clap for",
    "golf_badshot->slice",
    "golf_badshot->three-putt",
    "golf_badshot->swing",
    "golf_badshot->trip into the bunker",
    "golf_badshot->tee shot into the trees",
    "golf_badshot->air swing",
    "golf_question->the ball owed them money",
    "golf_question->they were aiming for the water on purpose",
    "golf_question->they'd ever met a fairway",
    "golf_question->the flag needed to be bigger for them",
    "golf_fakegift->a bucket and a shovel for the bunker",
    "golf_fakegift->a fishing net for the water hazard",
    "golf_fakegift->a participation ribbon",
    "golf_fakegift->a ball on a string",
    "golf_score->generous three",
    "golf_score->solid two",
    "golf_score->heartfelt one",
    "golf_othersport->horseshoes",
    "golf_othersport->bowling, since the gutters are bigger",
    "golf_othersport->knitting",
    "golf_othersport->competitive napping",
    "golf_shame->the time they lost four balls on one hole",
    "golf_shame->last week's eleven on a par 3",
    "golf_shame->the putt that rolled off the green and into a pond",
    "golf_insultname->\"the excuse stick\"",
    "golf_insultname->\"Mister Lip-Out\"",
    "golf_insultname->\"a very expensive cane\"",
    "golf_creature->a muffalo",
    "golf_creature->a boomrat",
    "golf_creature->a three-legged alpaca",
    "golf_creature->the colony's chicken",
    "golf_animalfeat->find the fairway more often",
    "golf_animalfeat->putt better than that",
    "golf_animalfeat->stay out of the sand",
    "golf_badbounce->rolled back down the hill",
    "golf_badbounce->hit the flagstick and bounced away",
    "golf_badbounce->found the only rock on the green",
    "golf_bodypart->swing",
    "golf_bodypart->stance",
    "golf_bodypart->follow-through",
    "golf_bodypart->short game",
    "golf_nickname->Sandy",
    "golf_nickname->Captain Splash",
    "golf_nickname->Three-Putt",
    "golf_nickname->Old Shanky",
    "golf_handicap->one-handed",
    "golf_handicap->blindfolded",
    "golf_handicap->with a frying pan",
    "golf_handicap->while eating lunch",
    "golf_prediction->the next shot is going in the water. [RECIPIENT_pronoun] could feel it too",
    "golf_prediction->a bogey is coming, maybe two",
    "golf_prediction->the leaderboard has a spot for them, near the bottom",
    "golf_backhanded->their swing is really improving, from terrible to just bad",
    "golf_backhanded->it's brave to golf with a swing like that",
    "golf_backhanded->they're the best golfer in their bedroom",
]

FLAVOR = {
    "Banter_Abrasive": [
        "Somehow, even [INITIATOR_nameDef]'s compliments sounded like complaints.",
        "[INITIATOR_nameDef] couldn't resist adding a small critique at the end.",
        "[RECIPIENT_nameDef] wasn't sure whether that was friendly. Neither was [INITIATOR_nameDef].",
        "[INITIATOR_nameDef] then pointed out three things wrong with [RECIPIENT_nameDef]'s grip.",
    ],
    "Banter_Kind": [
        "[INITIATOR_nameDef] made sure [RECIPIENT_nameDef] felt like the best golfer out there.",
        "[INITIATOR_nameDef] offered to help [RECIPIENT_nameDef] practice later.",
        "It was the nicest thing anyone had said on the course all week.",
        "[INITIATOR_nameDef] even picked up [RECIPIENT_nameDef]'s tee for [RECIPIENT_objective].",
    ],
    "Banter_Ahead": [
        "[INITIATOR_nameDef] casually mentioned [INITIATOR_possessive] recent scores. Several times.",
        "[INITIATOR_nameDef] has been on a hot streak lately and it showed.",
        "[INITIATOR_nameDef] was in a very good mood. [INITIATOR_possessive] numbers explain why.",
    ],
    "Banter_Behind": [
        "[INITIATOR_nameDef] asked how [RECIPIENT_nameDef] has been scoring so well lately.",
        "[INITIATOR_nameDef] took mental notes. [INITIATOR_possessive] form could use the help.",
        "[INITIATOR_nameDef] blamed [INITIATOR_possessive] recent slump on the weather.",
    ],
    "Banter_Rivals": [
        "Considering they're golf rivals, it was almost friendly.",
        "For two rivals, they got along suspiciously well.",
        "Both of them were secretly counting the other's strokes.",
    ],
    "Banter_Champion": [
        "[INITIATOR_nameDef] wore the colony champion title like a crown.",
        "[INITIATOR_nameDef] signed off with \"champion's advice, free of charge.\"",
        "[RECIPIENT_nameDef] listened closely. It's not every day the champion gives tips.",
    ],
    "Trash_Abrasive": [
        "[INITIATOR_nameDef] didn't even bother to smile.",
        "Even by [INITIATOR_nameDef]'s standards, that one stung.",
        "[INITIATOR_nameDef] added a few more words that aren't fit for the clubhouse.",
        "[RECIPIENT_nameDef] is going to remember that one.",
    ],
    "Trash_Kind": [
        "[INITIATOR_nameDef] immediately apologized and offered a snack.",
        "[INITIATOR_nameDef] winked to show it was all in good fun.",
        "Then [INITIATOR_nameDef] said [INITIATOR_pronoun] was only joking. Mostly.",
        "[INITIATOR_nameDef] felt a little bad about it afterward.",
    ],
    "Trash_Ahead": [
        "[INITIATOR_nameDef]'s recent scores gave [INITIATOR_objective] plenty of ammunition.",
        "With [INITIATOR_possessive] current form, [INITIATOR_nameDef] could afford to talk.",
        "[INITIATOR_nameDef] pointed at the leaderboard for emphasis.",
    ],
    "Trash_Behind": [
        "Bold words from someone with [INITIATOR_nameDef]'s recent scores.",
        "[RECIPIENT_nameDef] pointed out that [INITIATOR_nameDef] is behind on the leaderboard.",
        "[INITIATOR_nameDef] seemed to be talking to [INITIATOR_objective]self a little, too.",
    ],
    "Trash_Rivals": [
        "The rivalry between them grows a little hotter.",
        "Rivals gonna rival.",
        "[RECIPIENT_nameDef] has already started planning a comeback line.",
        "Neither of them will ever let this go.",
    ],
    "Trash_Champion": [
        "Spoken like the reigning colony golf champion.",
        "[INITIATOR_nameDef] tapped the champion's crown for effect.",
        "The champion has spoken.",
    ],
}


def rules_xml(lines, indent="        "):
    return "\n".join(f"{indent}<li>{escape(l)}</li>" for l in lines)


def main():
    entries_b = [l for l in BANTER if not l.split("->")[0].startswith("golf_")]
    entries_t = [l for l in TRASH if not l.split("->")[0].startswith("golf_")]
    banter = [f"r_logentry->{l}" if not l.startswith("golf_") else l for l in BANTER]
    trash = [f"r_logentry->{l}" if not l.startswith("golf_") else l for l in TRASH]
    xml = f'''<?xml version="1.0" encoding="utf-8"?>
<!-- Generated by tools/make_golf_talk.py. Edit the lists there, not this file. -->
<Defs>

  <!-- Friendly chat between colonists who are golfing at the same time. -->
  <InteractionDef>
    <defName>ColonyGolf_GolfBanter</defName>
    <label>golf banter</label>
    <workerClass>ColonyGolf.InteractionWorker_GolfBanter</workerClass>
    <symbol>Things/Mote/SpeechSymbols/ColonyGolf_Banter</symbol>
    <initiatorThought>ColonyGolf_GolfBanterMemory</initiatorThought>
    <recipientThought>ColonyGolf_GolfBanterMemory</recipientThought>
    <initiatorXpGainSkill>Social</initiatorXpGainSkill>
    <initiatorXpGainAmount>4</initiatorXpGainAmount>
    <logRulesInitiator>
      <rulesStrings>
{rules_xml(banter)}
      </rulesStrings>
    </logRulesInitiator>
  </InteractionDef>

  <!-- Rivals (and abrasive golfers) needling each other on the course. -->
  <InteractionDef>
    <defName>ColonyGolf_GolfTrashTalk</defName>
    <label>golf trash talk</label>
    <workerClass>ColonyGolf.InteractionWorker_GolfTrashTalk</workerClass>
    <symbol>Things/Mote/SpeechSymbols/ColonyGolf_TrashTalk</symbol>
    <recipientThought>ColonyGolf_TrashTalkedMemory</recipientThought>
    <logRulesInitiator>
      <rulesStrings>
{rules_xml(trash)}
      </rulesStrings>
    </logRulesInitiator>
  </InteractionDef>

</Defs>
'''
    open(os.path.join(ROOT, "InteractionDefs", "Interactions_Golf.xml"), "w").write(xml)
    packs = []
    for name, lines in FLAVOR.items():
        packs.append(f'''  <RulePackDef>
    <defName>ColonyGolf_Sentence_{name}</defName>
    <rulePack>
      <rulesStrings>
{rules_xml(["r_logentry->" + l for l in lines], "        ")}
      </rulesStrings>
    </rulePack>
  </RulePackDef>
''')
    os.makedirs(os.path.join(ROOT, "RulePackDefs"), exist_ok=True)
    open(os.path.join(ROOT, "RulePackDefs", "RulePacks_GolfTalk.xml"), "w").write(
        '<?xml version="1.0" encoding="utf-8"?>\n<!-- Generated by tools/make_golf_talk.py. Extra sentences added to golf\n     interactions by trait, form, rivalry and champion status. -->\n<Defs>\n\n'
        + "\n".join(packs) + "\n</Defs>\n")
    print(f"banter templates: {len(entries_b)}, trash talk templates: {len(entries_t)}, "
          f"flavor packs: {len(FLAVOR)} ({sum(len(v) for v in FLAVOR.values())} sentences)")


if __name__ == "__main__":
    main()
