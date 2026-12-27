# Design audit (December 2026)

An audit of Hecatomb's combat design and content as of 17 Dec 2026, written before the next big content push (god
fights, blessings and wraths, new cards, rituals, trinkets and encounters). It's meant to be argued with: where it's
wrong about how the game feels, say so and we'll fix the page.

Sources: the code (rules, cards, rituals, trinkets, enemy decks; full list in [Catalogue.md](Catalogue.md)) and about
5,000 simulated fights (DuelSim, batches named in *italics*; how to rerun them is in the appendix and the
[README](README.md)). Marks: **Pitch** = my proposal, **Open** = your call.

## Summary

1. **The core is strong; protect it.** Every card pays twice (its effect, then an offering), and every god asks for a
   verb, not a colour (summon, cast, kill, bleed). That reads instantly and makes each turn a puzzle (section 2).
2. **At a line of 50, Hubris belongs to one deck.** Only a Blood loop (Dionysus Minor + Hades Minor) reached 50, in
   about one fight in five. A good Engine deck tops out near 40, and wide or aggressive decks never pass 15. Expect the
   line to land around 25–30, and expect Hubris to stay a Blood mechanic unless Crop, Bone and Scroll get payoffs that
   make two or more per action (sections 3 and 9).
3. **The biggest cards are traps.** Gold is a flat 4 a turn and doesn't bank, so the 5–6 Gold monsters (Typhon,
   Helios, Echidna, Scylla, Pan) score below adding nothing to a deck. They're also the most clip-worthy cards in the
   game. Gold carry-over would fix both and feed Hubris turns (section 5).
4. **A ritual is worth what you can pay for.** Cheap, flexible rituals win. Zeus Major (one of each offering, 4 damage,
   repeatable) is the ritual every deck wants, and the expensive single-offering ones are usually dead picks in act 1
   (section 4).
5. **The first choice isn't level.** Zeus's starter bundle wins 83% of floor-4 fights, Hermes's 48% (section 4).
6. **Floor-4 difficulty depends on the enemy more than your deck.** Bacchanalia's second pool (the Ares Minor trinket
   gives every follower Sprint) deals four times the damage of its peers; Seaside barely scales (section 7).
7. **Loops are earned, not broken.** The big turns need a ritual plus two or three trinkets together; remove any one
   and the deck is still good. The brake is that targets and cards run out (section 6).
8. **The enemy can't play positions or hold back.** It always places on the right and uses every altar it can, so
   positional enemy cards underperform. Worth fixing before god fights (section 8).

## 1. How a combat turn works

The numbers here are the shipping (Blitz) rules.

- **Two currencies, two jobs.** You get **4 Gold** a turn; Gold buys cards, and every card costs only Gold (0 to 6, most
  1–3). **Offerings** buy rituals, and nothing else does. Offerings start each turn at zero and are made by what you do
  in the turn.
- **Four offerings, four verbs.** Whoever's turn it is gets the offering, whichever side it happened to:

  | Offering | Made by | Scales with | Pure sink today |
  |---|---|---|---|
  | **Crop** | any follower entering any row (yours or theirs: Release Prey, Dragon Teeth on the enemy still pay you) | bodies, so cards and tokens | Hestia (Cr2) |
  | **Scroll** | each spell you cast (free spells too) | spells cast | Hermes (Sc2 / Sc5), Muse (Sc2, not obtainable) |
  | **Bone** | any follower dying on your turn, on either side | deaths: trades, sacrifices, sweepers | Hades (Bo3 / Bo5) |
  | **Blood** | any change in either player's life on your turn: damage, self-damage and healing all count (healing stops at max health since 17 Dec, so only real changes count) | **the size of the numbers** | Aphrodite (Bl2 / Bl7) |

- **Everything is this turn.** Offerings vanish at end of turn; the hand is kept and refills to 6; Gold resets to 4.
  Every turn is a self-contained puzzle with a budget of about 4 Gold and 6 cards.
- **Rituals are the payoff.** Two altars, each usable any number of times a turn while you can pay. Lasting rituals
  (Ares Major, Hades Major, Athena Major...) stack when used again.
- **The row is a geometry puzzle.** Both rows are centred; a follower reaches enemy followers within one step of it, and
  reaches the enemy's face only when the enemy row is too narrow to fill its reach. So **width buys face access**: going
  wider than the enemy (Crop) is what opens the face (Blood). Taunt closes it, Archers ignore both (they hit anything out
  of melee reach, Taunt or not, always the face, and take no damage). 23 of the 67 player followers (34%) care about neighbours or
  position: Chariot, Phalangite, Maenad, Oracle, Charon, Calchas, Medea, Melpomene, Cassandra, Sphinx, Minotaur,
  Pytho...
- **Life is a currency.** Health resets each fight; heartstrings are both your lives and the shop's money. Blood counts
  every life change, so the Price Of cards (sacrifice a follower, often paying life) are offering engines: Price of
  Wealth on a 3-attack follower makes 1 Scroll, 1 Bone, 3 Blood and 3 Gold.

## 2. What makes it work

These are the qualities I'd protect in every new piece of content.

1. **Every card pays twice.** Its effect, then its offering. A Satyr is a 2/1 body, a Crop, then a Bone and a card when
   it dies. Content that only does one of the two (vanilla bodies, or effects that make no offering) is the weakest
   part of the pool.
2. **Gods ask for verbs, not colours.** Each offering measures a kind of play (summon, cast, kill, bleed), so a ritual's
   cost tells you how to play: Hades wants deaths, Hermes wants spells, Aphrodite wants blood. This is the game's most
   distinctive idea and it reads instantly. It's also why your Hubris instinct (count offerings spent on rituals) fits:
   it measures how hard you worshipped this turn.
3. **The ball rolls.** The best turns are loops: a ritual or card that returns Gold, cards, bodies or life feeds the next
   play. You named this as the most fun part, and the content that creates loops is listed in section 6.
4. **Turns are puzzles, fights are short.** A fight is 2–6 of your turns (about 4 on floor 4); only the walls
   (Labyrinth, the Gate) run to about 10. A puzzle-per-turn game lives or dies on whether turns
   have enough options; a 6-card hand with 4 Gold and two altars does.
5. **The theme is the mechanic.** Sacrifice makes Bone, bleeding makes Blood, the gods take what you give them. The
   Price Of cards and Dionysus Minor are the purest examples.

And where it can break:

- **Count-based offerings can't make big numbers; Blood can.** Crop, Scroll and Bone are bounded by how many cards you
  play (about 4–6 a turn). Blood is bounded by attack and healing values, which grow. Any per-turn threshold (Hubris) or
  expensive ritual is easier for Blood decks. In the strong decks of *05_hubris_archetypes*, Blood is 47–71% of
  all offerings made (64% in turns that spent 30 or more on rituals); only the Old Ones deck, which pays all four
  evenly, falls to 28%.
- **Loops have no brake** *(fixed 17 Dec: health is now capped at the fight's starting health, so healing only makes
  Blood after you've lost health; the numbers below were measured before the cap)*. Life had no cap and healing makes Blood, so "ritual → gain life" trinkets (Vial of Ambrosia:
  +3 life per ritual) refund Blood-priced rituals: with Vial, Aphrodite Minor (Bl2) pays for itself plus one, limited
  only by targets. Fine while targets run out; worth watching as content grows (section 6).
- **The enemy can't play the geometry.** The shipping AI always puts followers on the right end (section 8), so a third
  of the follower pool is weaker in enemy hands than in yours.

## 3. The economy in numbers

**The starter deck** (*01_starter_vs_enemies*, about 2,500 turns, no ritual):

| Per turn | Mean | Median | 90th pct | Max |
|---|---|---|---|---|
| Offerings made | 8.7 | 8 | 13 | 22 |
| Blood | 2.7 | 2 | 7 | 14 |
| Bone | 1.7 | 1 | 4 | 11 |
| Crop | 3.0 | 3 | 4 | 6 |
| Scroll | 1.3 | 1 | 3 | 6 |
| Cards played | 4.3 | 4 | 6 | 9 |
| Attacks | 2.6 | 2 | 5 | 8 |

- **Fights are short:** 2.4–4.8 of your turns at floor 1, 3.5–6 at floor 4. Labyrinth and the Gate are the slow ones
  (about 10 turns): walls to break.
- **One altar can't use what a turn makes.** With one ritual (*02_rituals_f4*), 77–90% of every offering made goes
  unspent (Crop the most, 90%). Early turns throw a lot of tokens around that do nothing; the second altar, and
  ritual-echo trinkets, are what make the economy feel full.
- **Blood is the offering that grows.** In the strong decks of *05_hubris_archetypes*, Blood is 47–71% of everything
  made, and the biggest turns are Blood turns: Crop, Scroll and Bone are capped by how many cards you play; Blood is
  capped by attack values and healing, which grow through a run.
- **Enemies make more than you.** Enemy turns make 12.2 offerings on average (90th percentile 24, max 63), mostly Blood
  from big hits. Several enemies also out-heal the starter deck: Bacchanalia, Caves and the Throne end lost fights with
  more health than they started with.

## 4. Rituals

**What one ritual adds to the starter deck at floor 4** (*02_rituals_f4*: 54 fights each against the nine run enemies,
same enemy draws for every row). *Margin* runs from -1 (lost without scratching them) to +1 (won untouched); *vs none*
is the change in margin from adding the ritual.

| Ritual | Cost | Uses / fight | Win % | vs none | Biggest turn |
|---|---|---|---|---|---|
| **Zeus Major** (4 damage) | Bl1 Bo1 Cr1 Sc1 | 2.7 | **78** | **+0.71** | 12 |
| **Aphrodite Minor** (elope) | Bl2 | 3.6 | **74** | **+0.62** | 8 |
| Hestia Minor (+1/+1) | Cr2 | 4.2 | 59 | +0.46 | 4 |
| Zeus Minor (1/1 copy) | 1/1/1/1 | 3.1 | 57 | +0.38 | 16 |
| Apollo Minor (next turn +2 Gold, draw 2) | Cr2 Sc2 | 1.7 | 50 | +0.26 | 8 |
| Poseidon Minor (destroy least attack) | Bl1 Bo1 Sc1 | 2.6 | 48 | +0.25 | 12 |
| Ares Minor (Sprint) | Bl2 Bo2 | 2.0 | 48 | +0.24 | 8 |
| Hephaestus Major | Bo3 Sc3 | 1.8 | 48 | +0.23 | 18 |
| Ares Major | Bl3 Bo3 | 0.8 | 52 | +0.22 | 12 |
| Hades Minor | Bo3 | 2.1 | 41 | +0.18 | 9 |
| Hermes Minor | Sc2 | 2.2 | 44 | +0.18 | 6 |
| Aphrodite Major (steal) | Bl7 | 0.4 | 44 | +0.16 | 14 |
| Dionysus Minor | Bl4 Cr3 | 1.3 | 46 | +0.14 | 14 |
| Hera Major | Bl4 Cr3 Sc1 | 1.3 | 41 | +0.14 | 8 |
| Old Ones | 3/3/3/3 | 0.2 | 44 | +0.13 | 12 |
| Athena Major | Bl3 Sc3 | 0.9 | 46 | +0.13 | 24 |
| Hades Major | Bo5 | 0.7 | 39 | +0.09 | 5 |
| Apollo Major | Cr3 Sc3 | 0.5 | 37 | +0.04 | 6 |
| Demeter Minor | Bo4 Cr4 | 0.2 | 37 | +0.03 | 8 |
| Demeter Major | Bo4 Cr4 | 0.2 | 35 | +0.03 | 8 |
| Poseidon Major | Bl2 Bo3 Sc3 | 0.5 | 33 | +0.02 | 8 |
| Muse Minor (draw) | Sc2 | 1.8 | 35 | +0.02 | 6 |
| *No ritual* | | | *33* | | |
| Hermes Major | Sc5 | 0.1 | 33 | -0.01 | 5 |

What it says:

- **In a starter-like deck, a ritual's value is mostly whether you can pay for it.** The top five all cost 2–4 in
  offerings the starter makes; the bottom five need 6–8 of one or two offerings it barely makes (it makes 1.3 Scroll a
  turn, so Hermes Major's Sc5 is almost never castable). Temples offer rituals at random, so in act 1 the expensive ones
  are usually dead picks. That's fine for a build-around, but it's worth knowing.
- **Zeus Major is the outlier.** Any deck can pay for it, it's repeatable, and 4 damage to anything (face included) is
  good in every fight: it more than doubles the starter's win rate and makes 4 Blood each time it hits the face,
  partly paying for the next cast. It's the ritual every deck wants. **Open:** is that intended for the king of the
  gods? If not, the lever is its cost (for example Bl2 Bo1 Cr1 Sc1, or once a turn), not its damage.
- **Aphrodite Minor is the best cheap ritual.** 2 Blood to remove an enemy follower (it trades one of yours, often a
  Sheep or a token), used 3.6 times a fight.
- **Draw is undervalued here** (Muse, Apollo Minor): the simulated player doesn't score cards in hand. Real players will
  rate them higher.
- **The starter bundles aren't level.** The run's first choice (*03_bundles_f4*: each bundle's ritual and three cards,
  without its random trinket, at floor 4; starter alone wins 31%):

  | Bundle | Win % | vs none |
  |---|---|---|
  | Zeus (Zeus Minor; Price of Reprisal, Patroclus, Atalanta) | 83 | +0.72 |
  | Hestia (Hestia Minor; Price of Legacy, Hippolyta, Dragon Teeth) | 76 | +0.60 |
  | Aphrodite (Aphrodite Minor; Asclepius, Restoration, Lamia) | 65 | +0.43 |
  | Hades (Hades Minor; Charon, Corridor, Vengeance) | 56 | +0.32 |
  | Hermes (Hermes Minor; Talaria, Price of Knowledge, Melpomene) | 48 | +0.25 |

  Some of Hermes' gap is the simulation undervaluing draw (Price of Knowledge), but Zeus' bundle is clearly ahead:
  Atalanta (an Archer that makes free Smites) and Price of Reprisal are among the strongest cards in the pool
  (section 5). A first choice this uneven teaches players there's a right answer. **Open.**
- **Pitch: show what your deck makes on the ritual reward screen** ("your turns make about 3 Crop, 2 Blood, 2 Bone, 1
  Scroll"). It's the run's most important choice, and right now the player has to guess whether they can feed a
  ritual. Cheap to build: the turn log already counts it.

## 5. Cards

**What two copies of a card add** (*04_cards_f4*: the starter deck plus Zeus Major, plus two copies of each of 103
cards in the game's card list, 27 fights each at floor 4; a few of them, like Haunt, Amazon and Stymphalian Bird, only
reach players through effects or not at all, see section 11). One card's number is noisy (about ±0.14), so trust the groups and the two
ends of the list, not the order in the middle. The full ranking is in `Claude/Design/Sim/04_cards_report.md`.

| Gold cost | Followers: count, average change | Spells: count, average change |
|---|---|---|
| 0 | 3, +0.21 | 15, +0.18 |
| 1 | 20, +0.18 | 14, +0.16 |
| 2 | 24, +0.06 | 5, +0.08 |
| 3 | 14, -0.01 | 1, +0.19 |
| 4 | 1, -0.08 | 1, -0.10 |
| 5–6 | 5, **-0.23** | |

- **Cheap is king, twice over.** A card's value falls steadily with its Gold cost. Gold is 4 every turn for the whole
  run (nothing in the player's pools raises it), it doesn't bank, and the hand doesn't discard. Cheap cards also mean
  more cards a turn, and every card makes an offering (Crop per follower, Scroll per spell). So the economy rewards
  cheap cards in two ways and expensive ones in neither.
- **The big cards are traps.** Typhon, Helios, Echidna, Scylla and Pan (5–6 Gold) all score *below adding nothing*: in
  most decks they sit in a hand slot until the deck can make extra Gold in a turn (Sheep, Charon, Pyrrhus, Oracle of
  Delphi, Price of Profit, Price of Wealth, Final Rites, Golden Fleece Tuft, Apollo Minor). That's a valid
  build-around, but the game never says so, and these are the cards that make the best clips and screenshots: the
  monsters and the sun destroying a row. **Pitch (yours to choose):**
  - unspent Gold carries over to the next turn, up to a cap: saving up for Helios becomes a plan, and a saved-up turn
    is a Hecatomb turn;
  - or big cards get cheaper for each turn they stay in hand;
  - or at least one Gold-making card in every shop and starter bundle, and the big cards' text hints at it.
- **What wins:** free spells that turn a body into damage or tempo (Price of Reprisal, Panic, Price of Legacy), width
  (Create Filth, Dragon Teeth, Trojan Horse: more followers means face access and Crop), Sprint (Pegasus, Mare of
  Diomedes, Ekdromos, Achilles: fights last 3–4 turns, so damage now matters), and life swings (Reverie, Boar: Blood).
- **What loses, besides cost:** slow defence (Shield of Ajax, Roar, Myrmidon's vanilla 3 Gold body) and slow growth
  (Sarpedon, Diomedes). Defence has little to protect in a four-turn fight.
- **The curve is thin at the top.** 44 of 67 followers cost 1–2 Gold; only six cost 4 or more. New content has room
  at 3–4 Gold for cards that are worth their price at a flat 4 Gold a turn.
- **Undervalued by the simulation:** cards that want a position (the simulated player only places at the row's ends,
  so Pytho's "+5 in the middle" rarely fires; 23 of 67 followers care about adjacency) and card draw. Read those as
  "unknown", not "bad".


## 6. Trinkets and loops

**The player's pool** (19 trinkets, three offered at a time, filtered to the offerings your rituals use):

| Role | Trinkets | What they do to a turn |
|---|---|---|
| Discounts | Ares Whetstone (Bl), Funeral Amphora (Bo), Demeter's Sickle (Cr), Athena's Quill (Sc) | -1 of one offering on every ritual use: cheap rituals become nearly free and get used many times a turn |
| Ritual echoes | Golden Fleece Tuft (+1 Gold), Lyre of Apollo (draw 2), Peltast Trumpet (a 1/1, so +1 Crop), Vial of Ambrosia (+3 life, so **+3 Blood**) | every ritual use pays something back: the "ball rolling" trinkets |
| Board rules | Cyclops Eye, Pan's Flute, Hermes Sandals, Aegis, Rod of Asclepius, Wings of Icarus | change how followers fight |
| Sacrifice | Tunic of Nessus (2 damage to a random enemy), Medea's Potion (copy to hand) | pay off the Price Of cards and Dionysus |
| Odd ones | Hydra's Scale (copies 5+ cost followers: five targets in the pool), Pandora's Box (a random spell each turn), Pandora's Hope (a heartstring) | |

Enemy-only trinkets (Twisting Corridors, The Endless Wall, The Great Hunt, Call of the Sea, The Lost Return...) give
each enemy its identity; Strings of Fate and Gates Beyond come from the Styx.

**Is any one trinket a runaway loop?** (*06_loops_f7*: the two strongest decks from section 9 with trinkets removed,
36 fights each at floor 7.)

| Deck | Win % | Margin | Ritual uses / fight | Biggest turn: median / max |
|---|---|---|---|---|
| Engine (Fleece, Lyre, Vial) | 100 | +0.87 | 10.2 | 24 / 42 |
| Engine without Vial | 100 | +0.79 | 8.8 | 25 / 36 |
| Engine with no trinkets | 64 | +0.27 | 12.5 | 13 / 20 |
| Sacrifice (Tunic, Vial) | 92 | +0.71 | 9.4 | 40 / 54 |
| Sacrifice without Vial | 78 | +0.52 | 8.6 | 32 / 67 |
| Sacrifice with no trinkets | 56 | +0.13 | 9.3 | 26 / 44 |
| Starter + Aphrodite Minor + Vial | 58 | +0.15 | 10.6 | 8 / 16 |
| Starter + Aphrodite Minor | 47 | -0.03 | 5.3 | 4 / 8 |

- **No.** The big turns come from a ritual plus two or three trinkets working together, which is exactly the
  "ball rolling" you described, and it's earned over a run. Remove any one trinket and the deck is still good; remove
  all of them and it's ordinary.
- **Vial of Ambrosia doubles a cheap Blood ritual's uses** (Aphrodite Minor: 5.3 to 10.6 a fight) but is held back by
  targets running out. It's the strongest single echo, not a broken one.
- **The Engine is Golden Fleece Tuft plus Lyre of Apollo:** every ritual returns a Gold and two cards, which pay for
  more cards, which make more offerings. Without them the same deck uses its altars *more* (12.5 a fight, on weaker
  targets) and wins far less.
- **The Sacrifice loop doesn't need Vial at all:** Dionysus Minor's own 3 life is Blood, and Hades Minor returns the
  body. Its biggest turn (67) came without Vial. The brake is the hand and the bodies, which run out.
- **So the brake today is "targets and cards run out".** That holds while every echo is "gain a resource". An echo
  that also makes its own target (a body, a card that is a ritual target) would remove it: check new trinkets and
  blessings against that (rule 3 in section 10).

## 7. Enemies and the difficulty curve

**The starter deck against every run enemy** (*01_starter_vs_enemies*, 20 fights each). The starter isn't what you'd
have on floor 7; read across a row (one enemy at three floors) or down a column (all enemies on one floor), not as
absolute difficulty.

| Enemy | Identity | Win f1 | Win f4 | Win f7 | Damage per enemy turn, f4 |
|---|---|---|---|---|---|
| Seaside Cliffs | Sirens that hit back, Nereids, Drown; Poseidon Minor | 100 | 80 | 80 | 1.9 |
| Labyrinth | Corridors (Taunt walls that spawn monsters), Rats, Minotaur; Hephaestus Major | 100 | 75 | 50 | 2.2 |
| Cyclops | big Low Vision bodies, Cyclops Eye; Zeus Major | 100 | 55 | 0 | 3.2 |
| Hunt | Prey for both sides, Boars, Atalanta; Athena Major | 100 | 50 | 10 | 3.8 |
| Caves | Lamia, Pytho, Sphinx, Gorgon, Chimera; Old Ones; discount twists every turn | 100 | 30 | 0 | 2.5 |
| Trials | Amazons, 5/1 Stymphalian Birds, Filth; Hera Major; Pandora's Box | 100 | 15 | 0 | 6.1 |
| Delphi | Sheep, Oracles, Reflection, Smite, Helios; Apollo Major | 95 | 10 | 0 | 2.9 |
| Troy | Walls, Toxotes, heroes; Ares Major; a free Wall every turn | 100 | 0 | 0 | 2.8 |
| **Bacchanalia** | Satyrs, Maenads, Panic, Pan; Dionysus Minor; **every follower has Sprint** (Ares Minor trinket) | 90 | **0** | 0 | **11.3** |
| Throne (boss) | Erinyes, Keres, Cerberus, Charon; Hades Major + Dionysus; Lost Return | | | 0 | 13.6 |
| The Gate (boss) | Eyes in the Dark, Gnaw, Roar | | | 0 | 3.8 |

> **Out of date since 27 Dec 2026:** enemies no longer have rituals, there are four pools instead of three, and Bacchanalia
> gets its Ares trinket from pool 3 on. The table above and the notes here describe the game before that.

- **The floor-4 enemy decides more than your deck does.** Against the same starter deck, floor 4 ranges from 80%
  (Seaside) to 0% (Bacchanalia, Troy). Pool 2 is where enemies get their rituals and trinkets, and they don't grow
  evenly.
- **Bacchanalia's pool 2 is the run's biggest spike.** It deals about four times the damage of the average floor-4
  enemy and ends fights in two turns, because the Ares Minor trinket gives every Satyr and Maenad Sprint and Panic makes
  them attack again. The archetype decks in section 9 handle it, so it may be fine for a built deck; it's the floor-4
  fight most likely to end a run that drew it early. **Open:** intended?
- **Seaside Cliffs barely scales** (80% at both floor 4 and 7 with the starter). It may be the "breather" by design.
- **Troy and Labyrinth are walls**, slow fights against Taunt that ask for Archers, removal or width. Good variety.
- **Twist of Fate** (an enemy trinket every 10, 3, 2 or 1 turns as the pool rises) is a neat anti-stall clock that
  players may not notice. Worth surfacing (a visible countdown on the enemy's portrait).

## 8. The enemy AI

How the shipping AI (`AIPlayer`) plays a turn, and what that means for content.

- **It plans one turn as a search** (4 options kept at each step, 12 decisions deep, 5 s cap) and scores the end state:
  attack + health + inherent value of every follower, plus its own health, plus 15 per lasting effect, minus the same
  for you. It does not value cards in hand, Gold, offerings, position or next turn.
- **Its turn has a fixed order:** paid cards, then free cards, then its Major altar while it can pay, then its Minor
  altar, then attacks in row order. There is no "stop" option in the first three phases: **it plays every card it can
  and uses every altar it can afford**, even when holding would be better.
- **Followers always go on the right end.** It never chooses a position.

Since 27 Dec 2026 enemies have no altars, so the altar phases and the ritual notes below no longer apply.

Consequences for design:

- **Positional cards are weaker for enemies.** Oracle, Charon, Keres, Sphinx, Empusa, Maenad, Phalangite and Cerberus
  only help an enemy by luck of order. Enemy decks built on adjacency (Throne's Keres and Charon, Caves' Sphinx and
  Empusa) are below their paper strength.
- **Enemy rituals fire at the first chance.** Hades Major and Poseidon Minor are used whether or not it helps, so enemy
  altars read as "on a timer" rather than as a threat that waits for its moment.
- **Draw and "next turn" effects are near-worthless to it** (it doesn't score cards in hand), so enemy decks with Scry,
  Apollo Minor or Cassandra underplay them.
- **It's predictable**, which is good for a puzzle game: you can read what the enemy will do. Keep that.

**Pitch: teach the AI two things, carefully.** (1) Choose between the left and right ends when placing (DuelSim's
`Combo` policy already does this, and won 30% against Caves at floor 4 where the shipping policy won 15%, with the
same deck; the cost is about twice the search). (2) Allow it to skip an altar when every target
makes things worse. Both make enemies stronger, so they're balance changes: yours to approve, and worth doing before god
fights, because a god deck built on positioning would otherwise fall flat.

## 9. Hubris: what the data says

Six strong mid-run decks I built (starter plus 7 cards, two rituals, 1–3 trinkets; *05_hubris_archetypes*, floor 7 and
both bosses, 44 fights each). *Spend* is offerings spent on rituals in one turn, what Hubris counts.

| Deck | Altars, trinkets | Win % | Spend per turn: median / 90th / max | Fights whose best turn reaches 20 / 25 / 30 / 50 |
|---|---|---|---|---|
| Sacrifice | Hades Minor + Dionysus Minor; Tunic of Nessus, Vial of Ambrosia | 98 | 10 / 44 / **73** | 100% / 95% / 75% / **18%** |
| Engine | Aphrodite Minor + Zeus Major; Golden Fleece Tuft, Vial, Lyre | 100 | 10 / 28 / 38 | 77% / 45% / 25% / 0 |
| Spells | Hermes Minor + Athena Major; Athena's Quill, Lyre | 73 | 6 / 16 / 36 | 14% / 9% / 5% / 0 |
| Old Ones | Poseidon Minor + Old Ones; Funeral Amphora | 25 | 0 / 10 / 22 | 2% / 0 / 0 / 0 |
| Aggro | Aphrodite Minor + Ares Major; Ares Whetstone, Hermes Sandals | 84 | 1 / 6 / 13 | 0 / 0 / 0 / 0 |
| Wide | Hestia Minor + Demeter Major; Peltast Trumpet, Demeter's Sickle | 73 | 4 / 8 / 9 | 0 / 0 / 0 / 0 |

- **At a line of 50, only one kind of deck ever crosses: a Blood-refund loop.** Dionysus Minor sacrifices a follower
  for 3 life; Vial of Ambrosia gives 3 life per ritual; life is Blood; Hades Minor brings the follower back. That deck
  spent 73 in one turn (11 ritual uses) and reached 50 in 18% of its fights. Every other strong deck topped out at
  9–38.
- **So the starting line is really choosing who Hubris is for.** At 50 it's a secret for loop decks. At 25 the Engine
  deck crosses in about half its fights, Spells in one in ten, and the loop deck in nearly all of them; Aggro and Wide
  never do. Your logged runs should settle it, but expect the number to land well below 50, and expect the decks that
  can reach it at all to be a short list unless that changes (next point).
- **Discounts lower the count.** Hubris counts what was paid, so the Wide deck with Demeter's Sickle cast Hestia 17
  times a fight at 1 Crop each and never got near any line. That's the rule working as written; just know that
  discount trinkets and Hubris pull against each other.
- **Hubris will be a Blood mechanic unless Crop, Scroll and Bone get multipliers** (rule 4 in section 10).
- **Bosses fall to the loops too.** Sacrifice and Engine beat the Throne and the Gate in 7 of 8 and 8 of 8 fights
  (Engine finished the Throne fight with 97 health from 40). It's the combination, not one trinket (section 6). Gods
  will need to answer engines, not just have more health: a wrath or a rival that taxes ritual uses would do it.

## 10. Content still to come: a framework

You listed cards, rituals, trinkets, god decks, blessings, wraths and encounters. These are rules I'd hold each new piece
to, drawn from sections 2–9. All **Pitch**.

### Rules of thumb

1. **Pay twice.** Every new card has an effect and a clear offering story (what it makes, what it turns into what).
2. **Name the verb.** A god's content plays its verb: the offerings its rituals ask for. A blessing feeds that verb, a
   rival's deck plays its own verb against you, a wrath taxes a verb.
3. **Loops need a brake.** A new "when X, gain Y" where Y can pay for X needs a limit (once a turn, a target that runs
   out, a cost that grows). Blood refunds were the riskiest while life had no cap (capped since 17 Dec); health costs next to heals still need one.
4. **Count-based offerings need multipliers to reach big turns.** If Hubris should be reachable by non-Blood decks, some
   payoffs must make 2+ Crop, Scroll or Bone from one action (section 9).
5. **Enemies can't hold, so enemy cards should want to be played now.** Give enemies effects that are good on curve
   (bodies, auras, on-enter, start-of-turn) and leave timing tricks to the player.
6. **One rule per offering, no exceptions** (Stefan, 17 Dec). Players track four offerings already; each must stay one
   sentence they never have to reread. Balance them with content, or with a rule change that keeps the rule that
   simple (a health cap passes; "sacrifices pay by size, other deaths pay 1" doesn't).
7. **Health is a cost** (Stefan, 17 Dec: direction). Much more content should cost health: it makes Blood, makes Blood
   again when healed back, and fits the sacrifice tone. Health costs belong on cards; on a repeatable altar effect
   next to a per-ritual heal (Vial of Ambrosia) they'd loop.

### Gods: verbs and what each piece should do

| God | Verb (offerings asked) | Rituals today | Blessing should... | As a rival, its deck should... |
|---|---|---|---|---|
| Zeus | all four, a little each | Minor: 1/1 copy (1/1/1/1). Major: 4 damage (1/1/1/1) | turn variety into power (e.g. a bonus when all four offerings are made in a turn) | strike from above: direct damage, removal, Archers |
| Hera | Blood + Crop | Major: when your life changes, 2 damage to a random enemy (Bl4 Cr3 Sc1) | reward life swings | punish your life changes (her ritual turned on you) |
| Athena | Blood + Scroll | Major: draw blood → free spell (Bl3 Sc3) | turn hits into spells | out-think you: shields, Taunt, spells that answer yours |
| Ares | Blood + Bone | Minor: Sprint. Major: kill → +1/+0 and attack again | make kills chain | rush you: Sprint, Frenzy, trades |
| Aphrodite | Blood | Minor: elope. Major: steal (Bl7) | make Blood go further | take your followers |
| Apollo | Crop + Scroll | Minor: next turn +2 Gold, draw 2. Major: spells discount followers | feed the next turn | Archers and prophecy (Cassandra, Oracle) |
| Hermes | Scroll | Minor: copy an enemy card. Major: Sprint attackers → Heralds | make Scroll from speed | play fast and copy your cards |
| Demeter | Bone + Crop | Minor: deaths → attack to yours. Major: enters → life + draw (8 each) | the cycle: bodies in, bodies out | grow: wide boards that regrow |
| Hades | Bone | Minor: summon the last dead. Major: every turn | make death pay | never let the dead stay dead |
| Hephaestus | Bone + Scroll | Major: dead followers return their spells | make objects and tools | build walls and contraptions (Labyrinth's kit) |
| Poseidon | Blood + Bone + Scroll | Minor: destroy the least attack. Major: sacrifice → Drown | reward sweeping | drown your weakest |
| Dionysus | Blood + Crop | Minor: sacrifice → Gold, draw 2, 3 life (Bl4 Cr3) | revel: the loop | frenzy (Bacchanalia) |
| Hestia | Crop | Minor: +1/+1 (Cr2) | make the hearth grow | (not a rival) |
| Old Ones | all four, a lot | Typhon + Echidna (3/3/3/3) | monsters | (not a rival) |

Gaps this table shows:

- **Crop has no strong payoff.** It's the offering the starter deck makes most (section 3), but its only pure sink is
  Hestia's +1/+1, and every other Crop cost is paired with something else. A Crop-only ritual with a big effect would
  make "go wide" a real path, and it's the cheapest way to make Hubris reachable without Blood.
- **Seven gods have one ritual** (Athena, Hera, Hephaestus, Dionysus, Hestia, Muse, the Old Ones). If a god has a
  blessing, a wrath and a deck but only one ritual, players meet it rarely. The rival list in the Hubris spec leans on
  gods with two (Zeus, Ares, Hades, Demeter, Hermes, Apollo, Poseidon) plus Hera and Athena.
- **Muse Minor is in no reward pool**: it exists only as a test ritual.

### Encounters

- The pool has nine enemies. Each has a clear identity (section 7), and three pools of growth each. The data suggests
  the problem isn't count but spread: some are much harder than others at the same floor.
- **Missing enemy shapes** that would test different skills: an enemy that punishes going wide (sweepers, Cleave), one
  that plays its own big ritual turn (a mirror of Hubris: an enemy whose altar crosses a line, as a warning of what a
  god looks like), and one that races (low health, fast damage) to reward defence.

## 11. Issues found

Things that look unintended. None changed.

- **`Rituals.txt` is stale.** Zeus Major costs Blood/Bone/Crop/Scroll 1 each in code, but the file says it costs
  nothing; Old Ones' "Give them Sprint" and Aphrodite Major's "It can't attack this turn" are missing.
- **Two dev switches are on in your uncommitted files:** `FORCED_FIRST_EVENT = "Pandora"` (`ProgressionHandler.cs`:
  every run's first event is Pandora) and `OverworldMapNode.DevMoveAnywhere = true` (move to any map node). Fine for
  testing; the steam-push pre-flight (`ReleaseBuild.Preflight`) refuses a build until both are cleared.
- **Some cards have no way in** (from the catalogue's *Get* column): Haunt and Confusion (spells), and the tokens
  Ataphoi, Phantasma, Shade, Filth and Odysseus, which only come from other cards. Haunt tested well (section 5), so it
  may be worth a home. Pegasus comes only from the Bellerophon event, and Amazon and Stymphalian Bird only appear for
  enemies.
- **Muse Minor** can't be obtained (no reward pool, no bundle). Intended?
- **Odyssey** (trinket) comes only from the Penelope event, so it's rare; fine if intended.

## 12. Open questions for you

Your call on each; my recommendation in brackets.

1. **Hubris line and who reaches it.** Set it from your logged runs (`hubris_report.py`). Should Crop, Bone and
   Scroll decks be able to reach it? [Yes: add multiplier payoffs, starting with a big Crop-only ritual.]
2. **The 5–6 Gold cards.** Gold carry-over, cheaper the longer they wait, or just better signposting? [Carry-over up
   to a cap; I can build it as a test-chamber variant first.]
3. **Zeus Major.** Is "the ritual every deck wants" intended for the king of the gods? [If not, raise its cost or make
   it once a turn; keep the 4 damage.]
4. **Starter bundles.** Level them (Hermes up, Zeus down), or leave Zeus as the easy pick? [Level them: the first
   choice should feel like a style, not an answer.]
5. **Bacchanalia's second pool.** Intended spike? [Delay the Ares Minor trinket to pool 3, or drop Pan's Flute twist
   in pool 2.]
6. **Enemy AI.** May I teach it left/right placement and skipping an altar that doesn't help? [Yes, as a variant to
   playtest: enemies get stronger, and god decks will need it.]
7. **Ritual reward screen.** Show what your deck makes per turn next to each ritual's cost? [Yes: cheap, and it's the
   run's biggest decision.]
8. **Muse Minor.** Add it to the temple pool, or cut it? [Add it: draw is undervalued by the AI, not by players.]
9. **`Rituals.txt`.** Should I bring it in line with the code? [Yes, once you confirm the code is right.]

## Appendix: the simulation batches

All with `DuelSim` (see the [README](README.md)), the `Combo` policy for the player and the shipping AI for enemies.
Enemies are built exactly as the run builds them on that floor. Player health follows the run (20 at floor 4, 25 at
floor 7, 40 against bosses). Results are in `Claude/Design/Sim/` (not committed; rerun to refresh).

| Batch | Player | Against | Fights |
|---|---|---|---|
| *01_starter_vs_enemies* | starter deck, no ritual (and the shipping AI's own policy as a check) | the nine run enemies at floors 1, 4 and 7; Throne and the Gate | 640 |
| *02_rituals_f4* | starter + one ritual, each of the 23 | the nine at floor 4 | 1,296 |
| *03_bundles_f4* | starter + each starter bundle's ritual and cards, no trinket | the nine at floor 4 | 324 |
| *04_cards_f4* | starter + Zeus Major, + two copies of each of 103 cards in the card list | the nine at floor 4 | 2,808 |
| *05_hubris_archetypes* | six built decks (section 9) | the nine at floor 7, both bosses | 264 |
| *06_loops_f7* | the two loop decks with and without their trinkets | the nine at floor 7 | 324 |

A batch is a few lines of `execute_code`; for example *02*:

```csharp
var ms = new List<DuelSim.Matchup>();
foreach (var ritual in new[] { "", "ZeusMajor", "AphroditeMinor" /* ... */ })
    foreach (var enemy in new[] { ProgressionHandler.DeckName.Cyclops /* ... the nine */ })
    {
        var p = DuelSim.Starter(4);
        p.Label = ritual == "" ? "No ritual" : ritual;
        p.Major = DuelSim.MakeRitual(ritual);   // either altar works
        ms.Add(new DuelSim.Matchup { Name = p.Label + " vs " + enemy, Player = p, Enemy = DuelSim.Enemy(enemy, 4), Fights = 6 });
    }
DuelSim.Start("02_rituals_f4", ms, 2);
```
