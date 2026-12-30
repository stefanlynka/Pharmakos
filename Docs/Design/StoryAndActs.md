# Story, acts, bosses, encounters and events

The launch content push Stefan asked for on 25 Dec 2026: ten more encounters, two more gods, bosses for each act, a
truly final boss, ten more events. Designed and built by an agent while he was away, so **everything here is a Pitch
until he says otherwise**. *Status* at the end says what is actually built and how far it was checked.

## 1. The story

Stefan's idea, kept whole (his words are in the request; this is the short form):

- Orpheus, too full of love, looks at Eurydice instead of the path. She sees the serpent in the grass, steps in the way
  and is bitten.
- Hades sees it: a look, and something given up for it. He has never given up anything for Persephone. He takes her and
  leaves his throne.
- With nobody on the throne, death holds no sway. The dead wake. But Eurydice went down moments before, so she stays.
- Orpheus goes down to find out why, and to see her. Being alive, he can't stay. He gets one instant.

**The question the game asks: how much would you give up to see her for an instant?**

### Why it suits a roguelike

- **The loop is the story.** You look, you're sent back to the living, and you start down again because you want to look
  again. Most roguelikes have to explain why the hero restarts. Here restarting is the point.
- **The mechanics already say it.** You give followers in tribute. Gods take and give up nothing. Their eyes are hidden.

### Looking, as a rule for everything we write

- **To look at something is to want it.** Mortals in events look, and it costs them.
- **Gods don't look back.** Their eyes are always hidden.
- **Being looked at is dangerous too:** Medusa, Argus, the serpent that saw Eurydice first.

### How to tell it without stopping the game

Nothing here is a cutscene, and all of it can be skipped by playing on.

| Where | What | Cost |
|---|---|---|
| Boss names and rules | Each boss is one beat of the story, told by its rule (section 3) | Built with the bosses |
| Events | Myths of people who looked. Two of them (Laodamia, Alcestis) are his own bargain | Built with the events |
| The final fight | The followers you gave up this run come back against you | Built with the Throne |
| **The ending (pitch, not built)** | After the Throne: a dark meadow, one button, **Look**. She turns, you see her for one second, white. Then the run's summary: *You saw her for an instant.* Next win, a little longer | One screen, one painting |
| **The first run (pitch, not built)** | Three lines over the map before the first node: *You were looking at her. You did not see the serpent. She did.* | One text screen |

The ending is the shareable moment and the best trailer closer we have. It's left as a pitch because it's his story to
approve, and because it needs the one painting that has to be right: her face.

## 2. Two acts

**Layout decided by Stefan, 26 Dec 2026:** two acts of the same length and size, then a short ending.

| | Act 1: the living world | Act 2: the underworld | The ending |
|---|---|---|---|
| Floors | 1 to 11 | 12 to 22 | 23 to 25 and the Throne |
| Nodes | 47, up to 7 wide | 46, up to 7 wide | 8 |
| Fights / events / temples / shops on the map | 22 / 10 / 9 / 4 | 22 / 10 / 9 / 4 | 0 / 2 / 1 / 2 |
| Regular fights on a random route | about 5 | about 5 | none |
| Closes with | Two different bosses side by side, drawn from four: the player picks | One boss, drawn from three | Two Styx nodes, then a shop, a temple and an event in random order, then a shop and an event, then the Throne |

- **A run is 26 stops:** 11, 11, the Styx, two last stops, the Throne.
- **Act 2 follows act 1's floor rules**, counted from its first floor (`OverworldMapNode.AssignEncountersOnFloor`).
- **Act 2 has ten fights of its own** (five until 27 Dec), so a typical route meets about half of them. Each has two decks: one
  for its first half (floors 12 to 16) and a stronger one after that (pools 3 and 4, `Players/EnemyPools.cs`). If they ever run out it draws act 1
  fights this run hasn't met before anything repeats.
- **The Styx now comes after act 2**, so the deck swapped there is used for the Throne alone, and tribute builds up over
  both acts.
- **Health (agent's first guess):** act 2's regular enemies go from 35 to 50, below its boss (55).
- **Each part has its own switch** in `Resources/Content/ActSettings` (encounters, bosses, act two, events): on in the
  editor and development builds, off in release builds, the same as Hubris. With act two off the map is the old one, and
  the five underworld fights join its late floors (7 and up).

## 3. Bosses

**How many feel satisfying: a run fights three** (act 1, act 2, final). Act 1's is a choice of two. For runs to
differ, each act needs at least three to draw from. So: four in act 1, three in act 2, one final.

| Boss | Act | Story beat | Rule |
|---|---|---|---|
| The Fates *(exists)* | 1 | Whose thread was cut | Your own deck |
| The Gate *(exists)* | 1 | The way down | Monsters without end |
| **The Serpent** | 1 | The one in the grass | **The Bite:** at the start of its turn it strikes for 2, and 1 more each turn. Your Follower with the most Health steps in the way. With no Followers, it bites you |
| **Argus Panoptes** | 1 | A hundred eyes that never want what they see | **A Hundred Eyes:** every 3rd card you play, he summons an Eye (1/2 Archer) |
| **The Judges** | 2 | What was your love worth? | **The Scales:** at the start of their turn, if you have more Followers than they do, your last one is judged and destroyed |
| **Thanatos** | 2 | Death, with nothing to do | **No Sway:** the first time each of his Followers dies, it wakes at the end of the turn with 1 Health |
| **The Eidolon** | 2 | Something wearing her face | **What You Love:** at the start of its turn it summons a copy of your Follower with the most Attack, with 1 Health |
| **The Throne** | Final | The empty chair, and what fills it | Two fights in one (below) |

- **The Serpent's rule is the opening scene.** Someone steps in the way of the bite, every turn, and you choose who by
  who you keep healthy.
- Every rule is announced on the enemy's buff row from the first turn, nothing strikes on the first turn, and each has a
  clear answer: feed the Serpent a big body, play fewer cards against Argus, stay level with the Judges, strike
  Thanatos's killers last, keep your best follower off the board against the Eidolon.

### The Throne, two fights in one

1. **The Empty Throne.** Today's fight, unchanged.
2. When it falls, it doesn't end. The dark on the seat stands up: **The Unseen** (what the Greeks called Hades; he left
   the name behind when he went). The row is swept, it takes the Throne's place, and it brings **the followers you gave
   up this run**.
   - It arrives with the three strongest of them and 30 Health.
   - **The Dead Are Mine:** at the start of its turn, the last of your Followers to die rises on its side. If none has,
     another of the ones you gave in tribute does.
   - A player who refused every tribute faces Nameless Dead (1/1) instead.

That makes tribute a decision that comes back, and it's a line for the store page: *the last boss fights you with
everything you gave up.*

## 4. The encounters

Each asks one question. Three gaps from the [audit](Audit.md) are filled on purpose: an enemy that punishes a wide row,
one that builds to a big ritual turn, and one that races.

### Act 1

| Encounter | Question | New cards |
|---|---|---|
| **The Argonauts** | Can you survive the first three turns? Fast, low health (75%) | Harpy, The Boreads |
| **Calydon** | Is your row too wide? One boar that hits three at a time | Calydonian Boar, Meleager |
| **Colchis** | Can you thin a crowd before the big ritual turn? (Hestia Major) | Bronze Bull, Sleepless Dragon |
| **The Gorgons** | What if your best attacker is turned to stone? | Stheno, Euryale |
| **Aeaea** | Circe turns your strongest into a pig. What's your second strongest? | Circe, Swine |

### Act 2

| Encounter | Question | New cards |
|---|---|---|
| **Asphodel** | A crowd that keeps coming. Can you end it? | Pale Meadow |
| **Tartarus** | Slow engines that get worse every turn. Can you be quick? | Sisyphus, Tantalus, Ixion |
| **The Furies** | Everything you play and every death costs you | Alecto, Megaera, Tisiphone |
| **The House of Sleep** | Your best follower sleeps, theirs is a copy of it | Hypnos, Morpheus, Phobetor |
| **Elysium** | The heroes of Troy, at rest and at full strength | none: every hero we have |
| **The River Lethe** | Your hand and your Followers' Attack wash away. What do you play first? | Naiad of Lethe, The Forgetful |
| **The River of Fire** | Everything burns a little every turn. Do you have anyone who lasts? | River of Fire, Cinder Shade |
| **The Crossroads** | Spells feed the archers behind the pack. Can you reach them? | Lampad, Hound of Hecate |
| **The Garden of Persephone** | A wall that heals and grows. Can you break it early? | Pomegranate Tree, Ascalaphus |
| **The Hundred-Handers** | Few of them, and enormous. How do you bring one down? | Cottus, Briareus |

The last five were added 27 Dec 2026 (**Pitch**, agent), so act 2 doesn't show the same five fights every run. The Garden is
Persephone's, left to run wild since she went with Hades: a hint at why the throne is empty.

## 5. Two gods: Poseidon and Aphrodite

They fill the two holes in who comes for a Hecatomb. Ares is Blood and Bone, Apollo is Crop and Scroll. **Poseidon is
Bone and Scroll, Aphrodite is Blood and Crop.** The rule stays "the god you neglected":

| The ritual that crossed the line costs | Who comes |
|---|---|
| Only Blood, or Blood and Bone | Apollo |
| Only Scroll, or Crop and Scroll | Ares |
| Only Bone, or Bone and Scroll | **Aphrodite** |
| Only Crop, or Blood and Crop | **Poseidon** |
| Anything else | Zeus |

| God | Rule | What it punishes | What you do about it |
|---|---|---|---|
| Poseidon | **The Tide:** at the start of his turn, your Followers with less Attack than the Tide drown. Then it rises by 1. After 4 it goes out to 0 | A row of small bodies | Raise their Attack, spend them first, or wait for low tide |
| Aphrodite | **Eyes Only for Her:** at the start of her turn, the last of your Followers that attacked goes over to her | Ending on your best attack | Choose who looks at her last |

- **Aphrodite's rule is the theme as a mechanic.** The last one to look at her is lost.
- Both follow Stefan's rules from Zeus: nothing on the first turn, no Twist of Fate on the first turn, and the threat is
  shown for a full turn before it lands.
- **Twist of Fate:** Poseidon's *Spring Tide* (the Tide rises by one more), Aphrodite's *The Girdle* (Followers that go
  over to her gain +2 Attack).
- New cards: **Hippocamp**, **Triton** (Poseidon), **Helen**, **Anteros** (Aphrodite).

## 6. Ten events about looking

| Event | The look |
|---|---|
| **Actaeon** | He saw Artemis bathing |
| **Semele** | She asked to see Zeus as he is |
| **Gyges** | The king hid him to look at the queen, and she saw |
| **Selene** | She looks at a man who will never look back |
| **The Graeae** | Three sisters, one eye |
| **Orion** | Blind, walking toward the sunrise |
| **Clytie** | She watched the sun until she took root |
| **Laodamia** | Three hours with her dead husband |
| **Alcestis** | A veiled woman, back from the dead. Lift the veil? |
| **Aegeus** | Watching the sea for a white sail |

## 7. Boons

A boon is what a boss gives you for good: beat it once and you can bring its boon into later runs. The Fates (Strings of
Fate) and the Gate (Gates Beyond) have theirs.

**Decided (Stefan, 26 Dec 2026):** you bring one boon into a run.

**Built 26 Dec 2026**, for the editor and dev builds (`ActSettings`, *Boons*): all six below, one brought per run, and gifts
crossing the Styx. Release builds keep the two Styx trinkets, taken or left one by one. In the editor every boon can be picked
without beating its boss (*All Boons In Editor*). How it works: `Assets/Scripts/Boons/CLAUDE.md`.

**Built 26 Dec 2026** (Stefan's idea): in the Second and Third Descents, beating the act 1 boss gives you its boon for the
rest of the run, on top of the one you brought, whether or not you had unlocked it. The choice of trinket he floated with it
isn't built: only worth adding if the boon alone feels thin.

**Built 29 Dec 2026** (Stefan): in the Third Descent the act 2 boss gives its boon for the rest of the run too, and then a pick
of one of three trinkets. The Styx is always the next stop, so the picked trinket crosses it like any other gift. The boon
comes first, so with What You Leave Behind the two you don't take wait at the Styx, and you end up with all three.

**What makes a good boon.** The two we have change how you shape the run, and they work by giving something up. So a boon
changes a decision more than it adds power, turns the boss's rule or story to your side, and is safe to carry from the first
stop. **Anything it takes from you, you choose** (Stefan: being robbed at random, at a bad time, is only frustrating).
**No boon may make one kind of stop the best route** (Stefan, 26 Dec 2026): temples are already the best way to prepare for
the Styx, so nothing more should hang on them. **No new buttons or menus** (Stefan, 26 Dec 2026): a boon should simply
happen, or change something you already do. **Boons are about the run, not the fight** (Stefan, 26 Dec 2026): the map, rewards,
gods and the Styx. That sets them apart from trinkets. One or two may matter only at the Styx. Saves store cards by class name only, so nothing here changes a card permanently.

| Boss | Boon | Text | State |
|---|---|---|---|
| The Serpent | **What the Serpent Saw** | After an event, your next move can reach one hex further to either side | Built |
| Argus | **The Watchman** | On the map, you can see which fight or event waits on the hexes ahead | Built |
| The Judges | **Three Judgments** | After a fight, take three cards instead of two | Built |
| The Eidolon | **Two Faces** | When you beat a god, take two blessings instead of one, and both anathemas | Built |
| Thanatos | **What You Leave Behind** | Trinkets you're offered but don't take wait at the Styx | Built |
| The Unseen | **The Road Not Taken** | Start with two random boss boons, even ones you haven't unlocked. Their bosses don't appear on the map | Built |

Spares, for a boss that wants a different one or a boss still to come:

| Boon | Text |
|---|---|
| **The Dead Market** | On each act's map, two fights become shops |
| **Old Vows** | Your two rituals are among the choices at the Styx (Third Descent only) |
| **All Four Roads** | Each time you've finished a fight, a temple, an event and a shop, gain a heartstring (needs a small tracker) |

- **What the Serpent Saw:** four hexes to choose from instead of two, and no stop is skipped or gained. It also tells a story:
  each event shows one more memory of the day she died, from the grass, in order and kept between runs. The last one shows
  what only the serpent saw: she looked at it, then at him, and stepped in; and someone else was watching from the trees.
  There are seven, and the words are a first draft for Stefan to edit: `Resources/Content/SerpentMemories`.
  It hints at Hades without holding the main story back from players who never take it.
- **Three Judgments:** six cards are offered and you take two today, so this changes one number. It also makes fights a better
  stop, which is where temples need the competition.
- **Two Faces:** everything about a god comes double. Three blessings and two anathemas are offered today, so you still choose
  the blessings, and the anathema choice goes away. It does nothing until you make a Hecatomb, so taking it is a promise to
  the gods. It can only ship with Hubris.
- **What You Leave Behind:** starting devotions, shops and the Archiereus all count: around six trinkets on a typical route.
  It matters only in the Third Descent, but Thanatos is first beaten at the end of the Second at the earliest, so it unlocks
  when it becomes useful. It doesn't reward temples, and shops can't be chased (four at most).
- **The Road Not Taken:** the bosses you never meet have already left you something. There are always enough left to fill the
  map: act 1 needs two of its four, act 2 one of its three. With the act 1 boss's boon you'd carry three from act 2 on.
  Built with two small rules: it only gives boons that do something in this run (Two Faces needs Hubris; once there are
  Descents, What You Leave Behind only in the Third), and carrying one this way doesn't unlock it; beating its boss does.
- **The Dead Market** (simulated on 2,000 maps): shops on a random route go from 1.5 to 2.2, and fights from 9.3 to 8.5.
- **Dropped:** The Likeness, No Sway and The Dead Are Mine (about the fight; they could come back as ordinary trinkets),
  Look Back (Stefan: far too strong), Through the Grass (more pull to temples), Grave Goods (the hammer again), and One Look,
  The Cap of Hades, Another Face, In Your Place and Not Yet (each needs a new choice screen or button).
- **Tested and dropped:** a reward for each temple you walk past. A player hunting for it could pass 11 a run.
- **The Watchman:** card rewards come from the enemy you beat, so seeing the fight means choosing your rewards. It names the
  fight, boss or event on every hex you can go to next, on the map and on the map opened during a stop. What it names is
  what you get, and it's saved with the map.
- **The boss of any boon you bring stays off the map** (pitch, built: The Road Not Taken's rule for every boon; *Boon Boss
  Stays Away* turns it off). You never win a boon you already carry. Bosses whose boon you haven't won come first on the map.
- **Boons cross the Styx** (Decided, Stefan, 26 Dec 2026). They're a major source of power, so the river doesn't take them.
  Built.

### Trinkets at the river

**Concern (Stefan, 26 Dec 2026):** the hammer (Gates Beyond) shouldn't feel required to beat the Third Descent, and trinkets
should be useful in all three.

The river swaps every trinket you carry for the ones you gave away, and the hammer is the only thing that gives a trinket
away. Blessings, favours and anathemas are trinkets too, so without the rule below they're lost with the rest.

- **Gifts cross** (Decided, Stefan, 26 Dec 2026; **built** with the boons): boons, blessings, favours, and anathemas with them,
  and the trinket picked from the act 2 boss. The river
  takes only what you found or bought.
- **The hammer is closed during fights, and from the last boss before the Styx until you cross** (Decided, Stefan, 26 Dec
  2026; **built**). The trinket, the Status screen and the compendium all say so. Otherwise everything you were about to lose
  could be traded for heartstrings and cross as well.
- **What You Leave Behind** (above) sends trinkets ahead without giving any up, so the hammer isn't the only way. With gifts
  crossing, a player with neither still reaches the Throne with their boons and blessings.

### Temples and the Styx

**Concern (Stefan, 26 Dec 2026):** temples are the best way to prepare for the Styx, and it shouldn't be best to chase one kind
of stop. Measured on 2,000 simulated maps, 22 stops over both acts:

| Route | Fights | Events | Temples | Shops |
|---|---|---|---|---|
| Random choices | 9.3 | 5.1 | 4.2 | 1.5 |
| Chasing temples | 5.7 | 2.8 | **10.4** | 1.2 |
| Chasing events | 5.1 | **11.6** | 2.1 | 1.2 |

Ten temples are about 31 cards sent ahead, against the 20 the Styx deck starts with. Two pitches, not built:

1. **What you turn away from waits too** (Third Descent only): after a fight, one of the cards you didn't take, at random,
   drifts to the Styx. Fights are the most common stop, so every route builds the Styx deck, with nothing new to click.
2. **A temple or event never leads straight to another of its kind.** Chasing temples drops from 10.4 to 8.6, and chasing
   events from 11.7 to 9.5, while a random route barely changes.

## 8. The three Descents

**Decided (Stefan, 26 Dec 2026):** the game is played as three Descents. Winning one ends the run and unlocks the next for
good. The Styx is only tracked in the Third.

**Built 26 Dec 2026**, for the editor and dev builds (`ActSettings`, *Descents*): the three run lengths, the unlocks, the act 1
boss's boon mid-run, and a plain menu to choose one. How it works: `Assets/Scripts/Descents/CLAUDE.md`.

| Descent | Stops | Bosses | Styx |
|---|---|---|---|
| First | 11 | 1 | Not tracked: no Status tab, no legend row, nothing recorded |
| Second | 22 | 2 | The same |
| Third | 26 | 3 | Tracked from the first stop |

- **Small rules (pitch, built):** the tutorial is a First Descent. The First only draws act 1's fights. What You Leave Behind
  is only offered in the Third. The hammer never closes in the First and Second, since there's no river to protect.
- **Players from before the Descents** (pitch, built): the first time the game runs with them, anyone who has beaten an act 1
  boss starts with the Second open, and anyone who has reached the Throne or beaten an act 2 boss with all three. Nobody loses
  a part of the road they've already walked.
- **Opening and closing words** (built 27 Dec 2026, first drafts for Stefan to edit): each Descent opens with a few lines the first
  time it's chosen (`Prefabs/DescentMenu`, *Openings*), and ends with a few more (`Prefabs/Success Screen`, *Words*). They follow
  the table below. The demo has neither; *Opening In Demo* on the same prefab adds the first one.
- **Not built:** the boons in niches on the stair, what's held back until the Second, the limit on Hecatombs, the bundles, and teaching
  the river at the start of the Third (its landing on the stair and the compendium mention it).
- **The demo is the First Descent** (Decided, Stefan, 26 Dec 2026; **built**): *Demo* in `ActSettings`, for any build. The other
  two are on the menu as "In the Full Game, Coming soon", and winning ends on the demo's own words with a wishlist button.
  A demo win still counts as finishing the First, so the full game on the same computer starts with the Second open. A run
  saved by an older demo keeps its whole road.
  **Its content is the old game's plus Hubris** (Decided, Stefan, 26 Dec 2026): the nine old fights, the Fates and the Gate, the
  thirteen old events, and Hecatombs. No new fights, bosses, events or boons. The flag decides this by itself, in every kind of
  build: the other switches don't add anything to the demo.
  **Its gods are Zeus, Ares and Apollo** (Stefan, 27 Dec 2026; *Demo Has New Gods* in `ActSettings` adds the other two): Poseidon and
  Aphrodite were pitched as held back until the Second, and they give the full game something to promise. Without them the
  offerings are split as they were before: Blood and Bone bring Apollo, Crop and Scroll bring Ares, a mix brings Zeus.
- **Playing the demo in the editor** (built 27 Dec 2026): Ctrl+Shift+D on the main menu, or Tools > Playtest. It has its own saved
  run, so a long run in the full game waits.

What each one is in the story (pitch, agreed in outline):

| Descent | Is | Opens with | He learns | Ends with |
|---|---|---|---|---|
| First | Act 1 | The serpent. The dead have stopped staying dead. She didn't wake | She went down just before it stopped: the last to die | Her shape, far off in the dark |
| Second | Acts 1 and 2 | He knows the way now | Nobody is on the throne | Her reflection in the Styx |
| Third | Acts 1 and 2, the Styx, the Throne | "How much would you give up?" | Hades saw them, and left for love | Her face, for an instant |

- **The dead waking is the setting, not a discovery** (Stefan): it's said in the first lines, and it's why Orpheus gets up
  after every lost run. The mystery is why she didn't (the *He learns* column for the First is a pitch).
- **Choosing a Descent** (Built 2026-12-29, except the niches): in the menu temple, the altar scrapes aside and shows a stair going down, with a landing
  for each Descent. Locked landings are dark. Boons sit in niches on the way.
- **Held back until the Second** (Decided in principle). Pitch: the five new act 1 fights, the ten new events, Poseidon and
  Aphrodite.

### Hecatombs per act

**Leaning (Stefan, 26 Dec 2026):** two in act 1 and two more in act 2. There's no limit today. Pitch, to go with it:

- **Unused ones don't carry over**, or act 2 could have four.
- **Fed gods stay fed for the whole run** (Decided, Stefan). The highest peaks belong to players who keep changing their
  build. Finding one build and leaning on it should work, with a lower ceiling. With two altars, keeping your first two gods
  means at most two Hecatombs all run; the third and fourth need new gods.
- **So temples have to make changing possible** (pitch): they offer two random rituals and ignore who is fed, so an offer can
  be a god who no longer counts. Pitch: fed gods' rituals stop being offered.
- **The line** is 10, 15, 20, 30 (Stefan, 29 Dec 2026), one for each of the four. Each god has three
  strengths, so a fourth would be the third with more Health.
- With five gods and at most four Hecatombs, a run never runs out of gods.

### Bundles unlocked by playing

**Decided in principle (Stefan, 26 Dec 2026):** some cards, rituals, trinkets and starting devotions come in bundles,
unlocked one after each run, won or lost, so early runs are less overwhelming. Pitch for the first set, simplest first:

| Bundle | What it teaches | Contents |
|---|---|---|
| The Muse | Spells in a row | Muse Major, Acolyte of the Muse, Thamyris |
| Pan | Making Followers attack | Pan Minor and Major, Acolyte of Pan, Pan, Pan's Flute |
| Artemis | Beasts | Artemis Minor and Major, Acolyte of Artemis, Golden Hind, Calydonian Boar |
| Hecate | Discarding as fuel | Hecate Minor and Major, Acolyte of Hecate, Sibyl of Cumae, Penelope, Waters of Lethe, Hecate's Torch, Crossroads Offering |
| Prometheus | Paying with life | Prometheus Minor, Blood Oath, Blood Debt, Machaira, Ichor, Nekyia, Strix, Korybant, Cadmus |
| The restless dead | Deaths on demand | Polyandrion, Pomegranate, Atropos, Moros, Lekythos |
| The Old Ones | One huge turn | Old Ones Minor, their Acolyte, Typhon, Echidna, Scylla, Hydra's Scale |

- **Each unlock should be met at once:** the next run is sure to offer something from the new bundle.
- **Devotions:** every god above has one now except the Old Ones and the restless dead (two are held back); see
  [StartingDevotions.md](StartingDevotions.md).

## 9. Status

Built 25 Dec 2026, all of it **Pitch** until Stefan has played it. Every number below is a first guess: the fights were
played by random legal moves to find bugs, not to judge balance.

| Part | What's built | How it was checked |
|---|---|---|
| Encounters | All ten, `Acts/ActEncounters.cs`; their cards in `Acts/ActCards.cs`. In rewards and the shop when the switch is on | Each played 2 to 5 turns in the test chamber (Enemy row), no errors |
| Bosses | The Serpent, Argus (40 Health); the Judges, Thanatos, the Eidolon (55); the Throne's second fight, the Unseen (30). `Acts/ActBosses.cs`, `BossRules.cs`, `BossPhases.cs` | Each played 3 to 4 turns; rule tests; the Throne beaten on both sides' turns, the Unseen beaten |
| Act two | Rebuilt 26 Dec to Stefan's layout (section 2), `OverworldMapController` | 300 different maps built and 3,000 random routes walked: no dead ends, layout right every time; the map data reloads the same; looked at after act 1, after act 2 and at the last stop; switched off, the old map comes back |
| Gods | Poseidon and Aphrodite: rules, three tiers, cards, portraits, their own stage (rising water and tridents; petals, one arrow) | Rule tests on a bench with simulated copies; arrivals watched; 4 to 5 turns each |
| Events | Ten, on kraters painted like the others (`Tools/Events/gen_panels.py`) | Each opened on its krater with every option hovered; all 23 options tried |
| Compendium | A page for each new enemy, shown once it's been met | All 16 pages looked at |
| Boons (26 Dec) | All six of section 7, one brought per run, gifts crossing the Styx, an icon each. `Boons/`, `ActSettings.Boons` | Each played in the editor on its own screens: boss draws for every set of boons a run can start with, 84 hexes foreseen the same during and after a stop, a save and Continue, the river, the Throne's reveal. Switched off: the old altar, Library and river |
| Act 2's second five (27 Dec) | Ten new cards, two decks for every act 2 fight | Rule tests; the fight simulator (below); each played a few turns |
| Compendium (27 Dec) | Pages for the Descents, Hecatombs, beating a god, boons and the five new enemies. Every page and paragraph can be for one version of the game (the demo, the full game, the old road), so the demo's never mentions the Styx | Every page opened in both |
| Not built | The ending (*Look*) | Section 1 |

Where a mark hangs over one of your followers, that's what the rule will take next (`Acts/RuleMarks.cs`): the Bite, the
Scales, What You Love, the Tide and Eyes Only for Her all show their target for a full turn first.
