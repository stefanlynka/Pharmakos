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
- **Act 2 has only five fights of its own**, so a typical route uses them all. After that it draws act 1 fights this run hasn't
  met, at full strength, before anything repeats.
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

## 4. Ten encounters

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

## 7. Boons (Pitch, not built)

A boon is what a boss gives you for good: beat it once and you can bring its boon into later runs. The Fates (Strings of
Fate) and the Gate (Gates Beyond) have theirs. These are for the five that don't. Written 26 Dec 2026.

**What makes a good boon.** The two we have don't make fights easier. They change how you shape the run, and they work by
giving something up. So each of these:

- changes a decision on the map, in a reward or in your deck, more than it adds power;
- turns the boss's own rule, or its beat of the story, to your side;
- is safe to carry from the first stop, when the deck is weakest.

Saves store cards by class name only, so nothing here changes a card permanently.

| Boss | Boon | Text | The other option |
|---|---|---|---|
| The Serpent | **In Your Place** | The first time each fight you would lose a heartstring, your Follower with the most Health is given in tribute instead | **Shed Skin:** at each temple, the first card you give in tribute is replaced by a card from an enemy you've beaten |
| Argus | **The Watchman** | On the map, you can see which fight or event waits on the hexes ahead | **Unsleeping:** your opponent's hand is face up |
| The Judges | **Three Judgments** | Three times a run, have a reward, a shop or a tribute drawn again | **An Equal Share:** when you take a card as a reward, you may give one in tribute |
| Thanatos | **Not Yet** | Once a run, when you would die, you wake: the fight starts again, you have 1 heartstring, and the cards in your hand are given in tribute | **Death in Chains:** once each fight, a Follower of yours that would die on your opponent's turn survives with 1 Health |
| The Eidolon | **The Likeness** | Each fight starts with a copy of the Follower in your deck with the most Attack in your row. It has 1 Health | **Twice Seen:** the first card you take as a reward in each act comes with a copy of itself |

### Notes on each

- **In Your Place** is the opening scene as a trade: she steps in the way, and she's gone from your deck. It only counts
  Followers from your deck, or a summoned 1/1 would pay for it. Close to Pandora's Hope, but it costs you a card.
- **The Watchman** is the most "looking" of them. Card rewards come from the enemy you beat, so seeing the fight means
  choosing your rewards: a route becomes a plan. Enemies and events are picked when you enter a node today, so they'd have
  to be picked earlier and saved.
- **Three Judgments** gives one appeal per judge. The game has no way to redraw an offer today.
- **Not Yet** is the premise of the game happening to Orpheus: those who die wake soon after. It's the most powerful of
  the five and the simplest to understand. If two boons about surviving are too many, use Death in Chains here.
- **The Likeness** gives a reason to take the 5 and 6 Gold Followers, which the audit found aren't worth a slot in the
  deck. **Helios is the risk:** he destroys an enemy at the start and end of each turn, so he may need leaving out.
- **Considered and dropped:** the Judges' rule turned round (your opponent's last Follower is destroyed when they have
  more). Far too strong to carry from the first fight.

### Open

- **One boon a run, or all of them?** Today you can bring every one you've unlocked. Pitch: one.
- **Do boons cross the Styx?** Today they don't: the river swaps every trinket you carry, so a boon is left behind just
  before the Throne. Pitch: boons cross with you.

## 8. Status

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
| Not built | The ending (*Look*), the three opening lines, the five boons (section 7) | Section 1: waiting for Stefan |

Where a mark hangs over one of your followers, that's what the rule will take next (`Acts/RuleMarks.cs`): the Bite, the
Scales, What You Love, the Tide and Eyes Only for Her all show their target for a full turn first.
