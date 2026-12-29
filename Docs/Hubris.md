# Hubris

Design spec for Hecatomb's signature mechanic. The system is called **Hubris** (Stefan, 17 Dec 2026: "evocative and
explanatory"); its moment, when a turn crosses the line, is a **Hecatomb**, and that is the player-facing word for now
(whether "hubris" itself appears in the game is Open). Started 17 Dec 2026.
Each item is marked **Decided** (Stefan said so), **Proposed** (an agent's suggestion, not yet agreed) or **Open**.
The prototype in the test chamber (see the end) builds the Decided parts and the Proposed parts it needs to be playable.

## The hook

> **Grow too powerful. Anger the gods. Beat them too.**

This is the tagline (Decided, Stefan, 23 Dec 2026). Its cut-down is the first two beats: *Grow too powerful. Anger the
gods.* Each beat has a job:
1. **The desire:** the fantasy of an overpowered build, which is more than playing well.
2. **The turn:** the build gets so strong that a god comes to stop it.
3. **The dare:** angering the gods is a goal, not a punishment. The offhand "too" is the hubris. Keep this beat the
   shortest, and never say "kill" (gods relent, pillar 6).

Store short description draft (167 of 300 characters):
*Build a deck so powerful it angers the gods, then beat them too. Chain followers, spells and rituals into game-breaking
turns in a roguelike deckbuilder of Greek myth.*

Where each version goes (Proposed):

| Place | Beats | Why |
|---|---|---|
| Short description, press emails | Three | Nobody has seen the game yet, so the words must say that angering the gods is a good thing |
| Trailer | Three, split up | The first two open it; the third waits for the climax (see Marketing uses) |
| Trailer end card, key art, social banners | Three | There is time to read it |
| Shorts (first frame), Reddit titles | Two | "Can they beat Zeus?" is the reason to keep watching |
| Steam capsule | None | Title and art only; the art can imply it (a god looming over something small) |

Don't use "Anger the Gods" alone as a title or tagline: Magic: The Gathering has a card called Anger of the Gods.

Why it works: in most deckbuilders, power beyond what the fight needs is wasted. A Hecatomb turns that excess into
content. It is built on the part of Hecatomb that is already the most fun, sequencing a turn so the ball keeps rolling
(ritual → gold → cards → offerings → ritual), and gives that chain a ceiling worth breaking through. It shows in one
shot, it is a decision (cross the line now or not), and it is ours: a hecatomb was a sacrifice so large it drew a god's
attention, so the game's title becomes its biggest moment.

## Why the gods come (Decided, Stefan, 29 Dec 2026)

Using that many rituals in one turn is offering too much to one god. The others come for two reasons:
1. **Jealousy:** one god receives so great a sacrifice and they get nothing.
2. **Indignation at hubris:** a mortal shouldn't hold so much power.

So the god who comes is never the one you fed, and (outside the tutorial) the fed god is the one who blesses you afterwards. Copy about a
Hecatomb should carry both reasons (the tutorial's prompts and the Library's *Which God comes* do).

## Pillars

These are the rules every later decision answers to.

1. **Never punish using rituals.** Nothing about the Hecatomb may make a player hesitate to use their altars in a normal
   turn. Normal play never comes near the line. (Decided in spirit: "we don't want to add a chilling effect".)
2. **Crossing is always a deliberate click.** The player always knows, before the activation, that it will cross the
   line. (Decided.)
3. **The combo finishes.** Nothing interrupts the turn in which the line is crossed. (Decided.)
4. **The god threatens your board; it doesn't erase it.** Its arrival sets up danger you can answer. Wiping the board the
   player just built would punish the best turn of their run. (Proposed.)
5. **Blessings produce, wraths constrain.** A blessing makes resources (offerings, gold, cards) so it feeds the next
   chain; a wrath changes how you play, never "rituals cost more". (Proposed.)
6. **Gods relent; they don't die.** Gods are immortal. Beating one means it withdraws, which is true to the myth and
   explains why gods come back stronger. (Proposed.)

## Terms

- **Hecatomb:** the moment the line is crossed. HECATOMB fills the screen. Also the name of the counter. (Decided.)
- **The line:** how many offerings you must spend on rituals in one turn to make a Hecatomb.
- **Ire:** the state between crossing the line and the god's arrival. (Decided, Stefan's word.)
- **Rival:** the god who comes for you. **Fed god:** the god whose ritual crossed the line.
- **Hubris:** the system as a whole (the count, the line, the Ire, god fights). Whether the word is player-facing is
  Open; Hecatomb is. (Decided 17 Dec.)

## Rules

### The count (Decided)
- Counts **offerings spent on rituals** by the player, **this turn only**. It resets at the end of the turn, like
  offerings themselves. Only a big single turn can cross it; it is never a clock that every run reaches.
- An offering counts as what was actually paid: the ritual's cost after cost reductions. Gold is not an offering and
  never counts.
- Only the player's own activations count. Enemies never make Hecatombs.
- Rituals of **sated** gods don't count (see below).

### The line (Proposed numbers; Open until playtested)
- Should sit above any single ritual's cost, so only a chain crosses it. At 10 one ritual breaks this: Old Ones costs 12,
  so a single cast makes the first Hecatomb.
- **10, then 15, 20 and 30** (Stefan, 29 Dec; it was 15, 25, 35 from 24 Dec, and 50 while there was no play data). A fifth
  would be 40: past the list the line keeps rising by the last gap. Real play data should set both numbers: every editor/dev-build
  turn is logged (see Prototype), and `Tools/Hubris/hubris_report.py` summarises the log.
- Watch for stacked escalation: a rising line, sated gods and stronger gods all make the next Hecatomb harder. Sated
  gods may already be enough, so the line may only need to rise slowly.

### Crossing (Decided)
- When an activation would cross the line, the altar shows it before the click: the counter's preview, the rival's sign
  over the altar, the light shifting.
- On the click: the ritual resolves as normal, then **HECATOMB** (screen-wide banner, deep brass hit, the counter blazes).
- The fed god is the god of the ritual that crossed the line. The rival follows from what that ritual costs (below), so players
  learn it and can plan ("cross with Aphrodite and Hera comes").

### The Ire (Decided)
- From the crossing until the turn ends, the rival's Ire looms: lighting, sound and VFX make it unmistakable.
- The player keeps playing. The rest of the turn is preparation for the god.
- **Proposed:** show who is coming and what their entrance will do as soon as the Ire begins
  ("Hera: your two strongest followers are cursed"), so the rest of the turn is a puzzle with full information.
- **Open:** whether spending past the line during the Ire means anything. Lean: nothing for now. If it ever does, it must
  improve the blessing, never strengthen the god (that would reward stopping, a chilling effect).

### The arrival (Decided)
- **If the player kills the enemy during the Ire:** the turn ends at once and the god arrives and replaces them.
- **Otherwise, at the end of the turn:** the god comes down from above, kills the enemy and takes their place.
- Either way the god's turn comes next. The player keeps their board, hand, health and heartstrings.
- The enemy's portrait holder shatters, and its debris stays on the board for the rest of the fight. Gods have their own
  grander holder. (Decided.)
- Each god has its own **Enter effect**: summoning followers, affecting the player's (within pillar 4). (Decided.)
- The enemy's followers go with them. Prototype: they are struck from the board without dying (no death triggers, no
  Bone), so the god's sweep can't set off the old enemy's death effects. **Open:** whether some gods should instead
  claim the enemy's followers as their own.

### God fights (Proposed, Decided that they must feel spectacular)
- **Scale:** followers are small pottery figures; the god is colossal, a towering presence in the world behind the
  enemy row, with the portrait holder as its seat. That size contrast is the clip.
- **Signature kill:** each god removes the old enemy its own way (Zeus's bolt, Poseidon's wave, Artemis's arrows).
- **Divine intents:** each turn the god announces its next act one turn ahead. God fights become their own puzzle, unlike
  normal AI fights, and read clearly in footage.
- **Its own rituals:** the god casts its own Major and Minor rituals at a god's power. Cheap, and it shows the player
  their own tools in a god's hands.
- **Music:** a god-fight track, or one theme with a motif per god.
- **Colour:** light each god fight in its god's colour, kept away from the offering colours (red Blood, white Bone,
  green Crop, blue Scroll), which carry meaning on the board.
- **Losing:** a killing blow snaps a heartstring as in any fight. Crossing the line on your last heartstring is all-in,
  which is a good moment, not a problem.
- **Winning:** "Hera relents." Rewards below, and then whatever the original enemy would have given (Stefan, 29 Dec; until
  then the god's reward replaced it).

### Rewards (Decided shape, Open contents)
- A **blessing** from the fed god: a lasting buff for the run, strong enough to take the engine to new heights. Should
  push further in the direction that god already goes (pillar 5).
- A **wrath** from the rival: a lasting debuff, narrow and flavourful (pillar 5). **Player-facing name: anathema**
  (Stefan, 17 Dec); the god names two punishments of Tartarus and you choose one. See
  [Design/HubrisContent.md](Design/HubrisContent.md) §6.
- **Shape of the reward (Decided 17 Dec):** a random offering multiplier (one of the offerings in the fed god's
  ritual, e.g. "+1 Bone whenever a follower dies") **and** a pick of one of 2–3 blessings drawn from the fed god's pool.
  Each god needs a small pool of blessings, not one, so the predictable first Hecatomb (from the starting devotion)
  still gives a different reward each run. A purely random reward was rejected: it would feel bad after the hardest
  fight of the run.
- Both are trinkets. **Proposed:** a wrath can be given in tribute at a temple to be rid of it (ties the Hecatomb to the
  Tribute system).
- Content is the developer's: a pool of blessings per ritual god, one wrath per rival, four multipliers. A first pass
  at all of it (Zeus's fight, blessings, favours, wraths as Tartarus curses, new cards) is pitched in
  [Design/HubrisContent.md](Design/HubrisContent.md).

### Sated gods (Decided)
- After a Hecatomb, the fed god is **sated**: its rituals no longer count toward the line for the rest of the run. The
  altar stays and works as normal.
- Effect: the next Hecatomb has to come through the other altar or a new ritual from a temple. Variety without taking
  anything away. With pillar 5, the blessed god becomes the fuel and the other altar the outlet.
- Shown on the altar (proposed: grey smoke, no light on the counter).
- **Decided (Stefan, 26 Dec 2026): sated for the rest of the run.** The highest peaks should need a build that keeps changing;
  leaning on one build stays viable with a lower ceiling.
- **Leaning (Stefan, 26 Dec 2026):** at most two Hecatombs in act 1 and two in act 2. See [Design/StoryAndActs.md](Design/StoryAndActs.md) section 8.

### Escalation (Decided)
- Each Hecatomb raises the line and the next god is stronger. Strong players chain Hecatombs across a run; the first may
  take a newcomer several runs. A difficulty curve the player sets inside the run.

### Special cases (Proposed; Open)
- **Boss fights (the Fates, the Gate):** the god doesn't replace the boss. It waits until the boss falls, then arrives as
  an encore.
- **The Throne:** a Hecatomb there brings Zeus himself as a secret last fight. Secrets like this are what players tell
  each other about and what streamers chase.
- **During a god fight:** prototype disallows a second Hecatomb in the same fight. Open: allow it (the next rival
  replaces the current god) for the pros.
- **Archiereus and the tutorial's two scripted fights:** off, except the guaranteed first Hecatomb below. The rest of the
  tutorial run follows the normal rules.

### Who comes (Built, 24 Dec 2026)
The god you neglected: Apollo when the ritual that crossed the line costs only Blood or Bone, Ares when it costs only
Crop or Scroll, Zeus for a mix. A god beaten this run stays away until all three are beaten. Details and reasons:
[Design/GodFights.md](Design/GodFights.md) G1. (It replaced a table of nine rivals, one per fed god.)
**Pitch, built 25 Dec 2026:** with Poseidon and Aphrodite the same rule splits four ways, so a ritual costing only Crop
brings Poseidon and one costing only Bone brings Aphrodite: [Design/StoryAndActs.md](Design/StoryAndActs.md) section 5.
**Never a god you used (Stefan, 29 Dec 2026):** a god whose ritual counted toward the line that turn doesn't come; the next
one does. So a Hecatomb made with Zeus's rituals brings Ares, not Zeus. If every other god is beaten, a beaten one comes
back. The tutorial's scripted Hecatomb follows it too: Zeus's rituals, so Ares comes.

## The counter (Proposed)

The counter has to give an exact number (pillar 2) and look like it belongs in the world.

- **A frieze of sacrificial bulls**: a band of black-figure bulls on terracotta along the altar plinth or the board's
  edge, one per offering of the line. Each offering spent lights a bull in that offering's colour. A literal hecatomb,
  in the game's black-and-terracotta identity, and the lit band records the combo in colour, so the screenshot tells
  the story.
- **Preview:** hovering a ritual ghost-fills the bulls it would light (like Slay the Spire's damage preview), and shows
  the rival's sign when it would cross.
- **Sound:** each bull lit plays a slightly higher note; under the last few a low drone builds (dread sits low); at the
  line a deep brass hit.
- **Sated gods:** their altar smokes grey and lights nothing.
- **When the line rises:** the frieze grows by the new bulls, visibly.
- **Hidden until relevant:** for new players the counter can stay hidden until the first turn they reach half the line.

Alternative considered: a column of smoke rising from the altar (the gods' share of a Greek sacrifice was the smoke),
clouds parting at the line. More diegetic, but needs the sky in frame and reads less exactly. Could be the VFX layer on
top of the frieze.

## Onboarding: staged runs (Decided in principle, details Open)

The worry: new players already meet an unusual attack system and offerings + rituals. Stefan's plan staggers the rest:

1. **First stage:** one map ending at a boss. Hecatombs are in; the Styx isn't. Tribute at temples exists, and simply
   looks like giving cards up for rituals.
2. **Second stage:** further, ending at the Styx, which is explained there. The reveal: the river kept what you gave.
3. **Third stage:** the full run, including the final boss, with the player now preparing their deck for the crossing
   all run.

Proposed adjustments:
- **Don't call the stages Ascensions.** Deckbuilder players read Ascension as harder versions of a run they've beaten;
  locking the Styx and the Throne behind "Ascension" reads as "the real game is locked". Name them in the fiction
  ("the river is closed to you until you've proven yourself") and keep Ascension for real difficulty after the full run
  (the demo's end screen already promises it).
- **Separate teaching from lengthening.** Today's run is one act (floors 1–10, a boss on 11, the Styx on 12, the Throne on
  14). A second act is a content expansion on top of the Hecatomb; only add it if playtests say runs feel short. Lighter
  version: stage 1 ends at the floor-11 boss; stage 2 is today's full run.
- **Guarantee the first Hecatomb.** The marketing promises gods coming down. If most new players don't cross the line for
  several runs, they'll feel misled inside the refund window. **Built (24 Dec 2026):** in the tutorial's second fight the
  altars fill on turn 4, or as soon as the enemy would die (it clings to life at 1 health), with enough to reach a line
  of 8. A gentle Ares comes: 12 health, a Peltast and an Amazon, 1 Gold a turn, no Twist of Fate, and Bloodlust. Beating him gives a
  regular trinket pick, then the fight's own cards. That's about what a starting devotion gives, so the tutorial is never the
  better way to start a run (Stefan, 29 Dec 2026); the prompt promises far greater rewards for gods beaten outside it. It's a
  lesson, so it doesn't raise the run's line or count him as beaten.
  Code: `Assets/Scripts/Tutorial/TutorialHecatomb.cs`.
- **Test it on new players.** Watch three to five people who've never played go through the first run without help.

## Marketing uses

- **Trailer, built on the three beats:**
  - **Opening, first five seconds:** GROW TOO POWERFUL over the frieze lighting bull by bull with rising notes, then
    HECATOMB. ANGER THE GODS as the board darkens, the portrait holder shatters and the god comes down. Then cut away,
    with the fight unresolved. The real sequence runs about 6.5 s, so it needs a cut.
  - **Middle:** the rest of the game.
  - **Climax:** back to the god fight. BEAT THEM TOO, and the god relents.
  - **End card:** the full tagline.
- **Biggest offering:** track the largest single-turn ritual spend per run and all-time; show it on the end-of-run screen
  and in the Library, the way Balatro shows your best hand. A number players compare and post. Natural achievements too
  ("Anger every god", "Three Hecatombs in one run").
- **End-of-run vase** (an earlier idea): paints the gods you defied.
- **The reveal** of the mechanic is itself a marketing beat: a demo update that adds Hecatombs, a reveal trailer built on
  the arrival, sent to everyone who wishlisted.

## Build order

1. **Find the fun (the prototype).** Counter, line, preview, crossing, Ire, a placeholder god that replaces the enemy.
   Questions: does crossing feel great, and how often do good decks reach it? Read the turn log.
2. **One god, fully polished.** Arrival, holder, debris, Enter effect, fight, blessing and wrath. That god is the reveal
   trailer, so pick the best entrance (Zeus, coming down from above?).
3. **Breadth.** The other rivals, blessings and wraths; the staged runs; the guaranteed first Hecatomb; boss-fight rules.
4. **Release work.** Save the run state (crossings, sated gods, line) in `RunSaveData` (new fields only, no version
   bump), the counter's final art, achievements, store page and trailer.

## The prototype (built 17 Dec 2026; in runs since 17 Dec)

Step 1 of the build order. It is **on in every run in the editor and dev builds** (so Stefan can play normal runs and
see how big turns get) and **off in release builds**. All its numbers are in
`Assets/Resources/Content/Hubris/HubrisSettings.asset`:
- `InRuns` (on), `InReleaseBuilds` (off: release builds never run it until this is ticked);
- `Lines` (10, 15, 20, 30: the line for each Hecatomb of a run);
- `GodHealth` (30), `GodHealthStep` (+10 per earlier Hecatomb);
- the two stings' volumes.

**Switching it**
- **Runs:** on from the first fight with a ritual (the counter stays hidden until you have one). **Ctrl+Shift+H**
  toggles it for the rest of the run without resetting the run's Hubris state.
- **Test chamber:** off by default. Row 6 of the legend (**Hubris**): Left / Right picks off, or on with a line of 6, 8,
  10, 12, 15, 20, 25, 30, 40 or 50 (the low lines are for trying the flow with the test deck's Zeus and Old Ones).
  While it is on, the chamber's rituals cost their real price.

**What is built**
- **The counter:** a black-glaze dish at the top left, above the player's altars, with no text on it. An ox skull (the
  sacrifice) sits in a ring cut into one segment per offering of the line, in groups of five from 11 up. Each segment
  fills in the colour of the offering that paid it, and the skull brightens with them. Hovering the dish says what it
  is: "Spend 10 offerings on rituals in one turn" (plus the count so far; it doesn't list the sated gods). In a
  god fight the god's sigil takes the skull's place; in fights with no Hecatomb (bosses, Archiereus) it
  dims and still counts what you spend. In the tutorial's scripted fights it stays hidden until the altars fill.
- **Preview:** hovering or selecting an altar ghost-fills the segments it would light. If it would cross, they and the
  skull blaze.
- **HECATOMB** (`HubrisMoment`): the ritual resolves and the lights go out. HECATOMB lands at the top of the screen in
  white, letter by letter, each with a low drum and a small shake. Then two eye-shaped pools of light open over the
  player's portrait while the camera trembles, "Zeus is coming" appears under the word, and the brass call plays. A
  beat, and the light is back, cold now. Copy, timing and look are on the HubrisHUD prefab (`Moment`) and
  `HubrisEyes.mat`.
- **The Ire** (`GodStage`): the fires sink, the light turns cold, storm clouds close in on the board's edges, with far
  lightning and low thunder over the drone, until the turn ends. The counter's popup says who comes and when.
- **The arrival**, either way the Decided rules say:
  1. **Strike:** near black; Zeus's bolts fall round the enemy, then on it. The portrait burns (if it hasn't already)
     and its clay holder shatters. The pieces lie on the board for the rest of the fight.
  2. **Sweep:** the enemy's whole row is crushed at once, without death triggers.
  3. **Descent:** a held breath in the dark, then the god's holder (a marble temple front with its sigil in the
     pediment) falls from above the camera with the god inside. It lands with dust, a shake, two bolts and the brass
     chord with choir (`GodArrives`); the god's name crosses the board.
  4. **The god fight:** the god's rituals, deck, health and starting followers are set, and the god takes its turn.

- **The god fight's look** (`GodStage`): until the fight ends the board stays in cold storm light, clouds stand where the
  board's far edge was, a warm light falls on the god alone, lightning flickers every 6 to 13 s, and the enemy's deck,
  offerings, hand and buffs stand aside for the wider holder. Ares and Apollo have their
  own look (`looks` on the prefab): ember light, black smoke and far drums; hard gold noon and ochre haze. Their holders are
  cut from their altar's stone. Each has a `GodSet` too: Ares kills the enemy with three thrown spears, plants more round
  the board, and his row burns as Bloodlust grows; Apollo looses one volley of golden arrows and stands in shafts of sun. Poseidon
  (pitch) puts one trident through the enemy, and painted water covers the ground deeper as his Tide rises; Aphrodite
  (pitch) needs one arrow, and petals drift over the board.
- **Zeus's fight** (17 Dec; design in `Design/HubrisContent.md` §2, Z0–Z2). He comes down with a full row and Lightning in hand
  (he casts it on his first turn), both stronger at the second and third Hecatomb, and fights with his own deck (`ZeusCards.cs`, placeholder paintings
  borrowed from existing cards) and his rule, **the Tallest Tree**: at the start of his turn his bolts strike your
  followers with the most attack (ties: the rightmost), one each, for 5 (+1 per earlier Hecatomb). They strike only followers, and never on
  the turn he arrives. He starts with one bolt, and **his storm gathers**: a Twist of Fate, whose only buff for him
  (Gathering Storm) adds a bolt, every second turn at the first Hecatomb and every turn from his second on at later
  ones. A painted storm cloud hangs over each target during your turn, from his arrival on, and moves with it; the
  glints inside flicker real light on the card. The bolts fall from the clouds, which re-form on your next turn.
- **Ares's and Apollo's fights** (24 Dec): [Design/GodFights.md](Design/GodFights.md). A painted haze lies on every Sick
  follower, and a golden apple hangs over the follower Eris will provoke.
- **Sated gods and escalation:** the fed god is sated for the run. The line follows `Lines`.
- **Saved:** a run save keeps the Hecatomb count, the sated gods and the run's best turn (three additive
  `RunSaveData` fields; older saves load with none).
- **Winning the god fight:** "{God} relents" over the board, then the god's reward and after it the fight's own (its cards):
  a favour, a pick of the fed god's blessings and a pick of two anathemas, on the trinket reward screen in stages
  (Docs/Design/HubrisContent.md §3–§6). A beaten god's cards join the shop for the rest of the run, and beaten gods
  are saved (`hubrisBeatenGods`).

**The turn log** (`HubrisLog`, editor and dev builds): every player turn appends a line to
`Claude/Hubris/hubris_log.csv` (dev builds: `hubris_log.csv` in the persistent data folder), Hubris on or off. Columns:
time, kind (`turn`, or an event: `hecatomb`, `arrival`, `enemy fell`, `won`, `lost`), mode (`run`, `tutorial`,
`chamber`, `soak`, `clip`), run seed, act, fight, enemy, turn, what counted, offerings spent on rituals and by type,
rituals used, offerings left unspent, both altars, whether Hubris was on, the line. A fight won on your own turn logs
that last turn too.

**Reading it:** `python Tools/Hubris/hubris_report.py` writes `Claude/Hubris/hubris_report.md`: the spread of
offerings spent per ritual turn, how many fights would reach each candidate line, best turns by act and per run, and
the ten biggest turns with their rituals. It counts only real runs unless `--modes` says otherwise.

**Placeholders, to be replaced** (Stefan, 17 Dec: art, animation and music wait until god content is designed)
- **God portraits:** Zeus, Ares and Apollo have their own (`Images/Portraits/{God}`); any other god shows the ritual painting.
- **The gods' new cards, rule icons and Twist of Fate icons** borrow existing art (no new art while prototyping); the storm cloud is a first
  pass with the Ink strokes, darkened.
- **God fights** use the Trials music.

**Not built yet:** Enter effects beyond a starting row, signature kills,
divine intents for gods other than Zeus, blessings and wraths, boss-fight encores, the Throne secret, the counter's final art, sated-altar smoke
and per-skull notes.

**Questions the prototype should answer**
1. Does crossing feel great, and is the Ire a good kind of pressure?
2. How big do good turns get in normal runs? Read the report after a few runs; it sets the line.
3. Is the god fight different enough from a normal fight with a placeholder deck, or does it need divine intents first?

**Code:** `Assets/Scripts/Hubris/`, with notes in its `CLAUDE.md`. The HUD prefab is
`Assets/Resources/Hubris/HubrisHUD.prefab`. It loads itself from Resources rather than sitting in GameScene, so the
prototype doesn't touch the scene. It should move into GameScene once the design is kept. The skull and vignette
sprites come from `Tools/Hubris/make_sprites.py`; the stings from `Tools/Audio/build_hubris_sounds.py`.
