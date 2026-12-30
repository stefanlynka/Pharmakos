# Hubris content (December 2026)

Content for one full run with Hubris in it: Zeus's god fight, blessings for every god with a ritual, the offering
favours, the anathemas (curses), and the cards, rituals and trinkets that let every offering reach a Hecatomb. Every
item has an ID: answer by ID ("yes B2, no T6, B16 but cheaper") and I'll update the page.

**Status words:** **Built** (in the prototype), **Approved** (Stefan said yes; not built yet), **Pitch** (waiting on
Stefan), **Cut**, **Held** (a good idea kept for later). Anything without a word is a Pitch. Cut items keep their IDs so
old answers still make sense.

**Second pass, 17 Dec:** Stefan's notes on the first pass are folded in. The new pieces are the **Acolytes** (A), the
**turn-trigger followers** (Eosphorus and Hesperus), Hestia's big **Crop payoff**, **Hera's Vow** (keep your offerings),
**Artemis's rituals**, the **god pools**, and pitches that turn the **5–6 Gold cards** into one-card engines.

**In the Library (17 Dec; §17 added 18 Dec):** every item on this page that isn't Cut, Held or a change to an existing card is in the game
as a **draft**: its name, cost, stats and text, with a borrowed painting or icon, and **no effect yet**. Open the Library
in the editor or a dev build and set **Side** (Cards, Trinkets) or **God** (Rituals) to **Hubris** to see only this
content. Favours, blessings and anathemas are listed as trinkets, after yours. Ctrl+Shift+F9 reveals undiscovered
entries. Drafts never reach a run (every pool is an explicit list) and the Library hides them in release builds. Code:
`Assets/Scripts/Hubris/Content/`.

Read with [Hubris.md](../Hubris.md) (the rules) and [Audit.md](Audit.md) (why: section 9 says only Blood reaches big
turns today; section 10 has the rules of thumb every item below was checked against).

## Contents

1. [What this content is for](#1-what-this-content-is-for)
2. [Zeus, the first god](#2-zeus-the-first-god) (Z)
3. [The reward after a god fight](#3-the-reward-after-a-god-fight) (and the god pools)
4. [Favours](#4-favours) (F)
5. [Blessings](#5-blessings) (B)
6. [Anathemas: the punishments of Tartarus](#6-anathemas-the-punishments-of-tartarus) (T)
7. [Rituals](#7-rituals) (R)
8. [Acolytes](#8-acolytes) (A)
9. [New cards](#9-new-cards) (C)
10. [New trinkets](#10-new-trinkets) (K)
11. [Reworks and pool changes](#11-reworks-and-pool-changes) (W)
12. [Open design space in combat](#12-open-design-space-in-combat) (S)
13. [Can every offering reach the line?](#13-can-every-offering-reach-the-line)
14. [Loops and their brakes](#14-loops-and-their-brakes)
15. [What to build next](#15-what-to-build-next)
16. [Concerns and open questions](#16-concerns-and-open-questions)
17. [Third pass: Crop and Bone triggers, Doomed, Panic, and the run list](#17-third-pass-18-dec-crop-and-bone-triggers-doomed-panic-and-the-run-list) (C35–C39, R12, R14–R15, K10–K12, B25, B47–B48, A18)

## 1. What this content is for

The hook is the combo turn: chain cards and rituals until a god notices. Today only Blood can chain that far (Audit
§9), because Crop, Scroll and Bone make one offering per action and Blood makes as much as the number is big. So most
of this page does one of five jobs:

1. **Multiply** the count-based offerings (one more Crop per body, Scroll per spell, Bone per death), so a wide, spell
   or death deck can reach the line too.
2. **Bank** across turns, so a player can set up on one turn and go off on the next: cards that grow while held,
   offerings and Gold that keep, health spent now and healed back later.
3. **Convert** one offering into another, so any engine can feed any altar.
4. **Amplify** a single turn (the Bacchanal doubles everything for the rest of the turn): the button you press when
   you've decided this is the turn.
5. **Punish and reward the crossing** (the god, the blessing, the anathema) so that a Hecatomb changes the run.

**Dense interaction is the goal** (Stefan, 17 Dec). The more systems a card touches, the more decks it can live in and
the more combos players find themselves. Prefer "when you use a ritual on a friendly follower, its neighbours get
+1/+1" (rituals, positions, Crop and buffs at once) to "your Hestia ritual is stronger". And prefer effects that
multiply other effects: the cards that make a player think "I wonder what I could pull off with this" (the Bacchanal,
Eosphorus, Persephone) are the ones worth building first.

Four patterns run through the blessings and keep the pool readable:

| Pattern | What it does | Why |
|---|---|---|
| **Tithe** | the god you fed now pays you in another offering | After a Hecatomb the fed god is sated (no longer counts toward the line). A tithe turns its altar into fuel for your other altar, which is the next Hecatomb's outlet (Hubris.md, sated gods). |
| **Standing rite** | a lasting ritual starts every fight already cast | Saves the setup turn, so the engine runs from turn one. Works with whichever of the god's lasting rituals you have (both, if you have both). |
| **Companion** | the god's sacred animal (or object) joins your row at the start of every fight | Visible, memorable, screenshot material: your run has an eagle in it. |
| **Rule** | a small change to how something works | The run-defining ones. |

What blessings never do:
- **Discount**, as a matter of taste: a blessing should make more, not cost less. (Discount trinkets are fine as they
  are: Stefan, 18 Dec, §16.)
- **Tie you to the ritual you have** (Stefan, 17 Dec). One standing rite per god is enough; a blessing that only pays
  while you keep that god's ritual makes replacing it at a temple feel like losing the blessing too.

**Reuse existing cards** wherever one does the job, in god decks above all (Stefan, 17 Dec: there's a lot of new
content to add, so be economical).

## 2. Zeus, the first god

**Zeus answered every Hecatomb** in the one-run slice; since 24 Dec 2026 he shares them with Ares and Apollo
([GodFights.md](GodFights.md) G1). He is the right first god: he's the one the myths have punishing hubris (Salmoneus, Prometheus, Ixion, Tantalus, Phaethon,
Bellerophon), he comes down from above, and the thunderbolt is the most readable act in Greek myth.

### Z0. His rule: the Tallest Tree (Built)

> *You see how the god strikes the tallest trees and the highest houses with his bolts: he loves to cut down whatever
> stands out.* (Herodotus, *Histories* 7.10, paraphrased: the classical text on why gods punish pride.)

**At the start of Zeus's turn, his bolt strikes your follower with the highest attack for 5 damage** (+1 per earlier
Hecatomb; ties go to the rightmost). It strikes only followers, and never on the turn he arrives (Stefan, 24 Dec).
**His storm gathers:** he plays the usual Twist of Fate card, and his only Twist of Fate buff, *Gathering Storm*, adds
a bolt. At the first Hecatomb that's every second turn of his, at later ones every turn, but never his first. Bolts
strike different followers, most attack first. So at the first Hecatomb it's 1 bolt on his turns 2 and 3, 2 on 4 and
5...; at later ones 1 on turn 2, 2 on turn 3, 3 on turn 4... (each turn's strike comes before that turn's Twist).

A storm cloud hangs over each follower the next bolts will hit, all through your turn, and moves when attacks change.
That's the divine intent in its simplest form: the rest of your turn is a puzzle with full information. Counterplay:
keep attacks level, sacrifice the marked follower for value first, protect it (Pallas's Shield, R3), or raise a decoy.

### Z1. His arrival (Built)

Zeus descends (strike, sweep, descent) stronger each time (Stefan, 24 Dec: a better row and deck, set by feel; tiers in
`HubrisGods.zeusTiers`):

| Hecatomb | Row | Hand | Gold a turn |
|---|---|---|---|
| 1st | Thureophoros, Eagle, Nike, Eagle, Thureophoros | Lightning | 5 |
| 2nd | Thureophoros, Eagle, Brontes, Nike, Eagle, Thureophoros | Lightning, Thunderclap | 6 |
| 3rd on | Thureophoros, White Bull, Brontes, Nike, Steropes, Eagle, Thureophoros | 2 Lightning, Thunderclap | 7 |

He casts the Lightning on his first turn. There's no cloud until he has arrived: during the Ire it read as a mystery. The
Tallest Tree waits a turn, so every bolt is announced by a cloud first.

Scaling: 30 health, +10 per earlier Hecatomb. His altars are Zeus Minor and Zeus Major, the player's own
tools in a god's hands.

### Z2. His deck (Built)

The copies below are the first version's. Since 24 Dec the deck depends on the Hecatomb: the 1st has 4 Eagles, 2
Thureophoroi, both Cyclopes, Smite and 2 Thunderclaps; the 2nd doubles the Cyclopes, White Bulls and Lightning and adds
an Acolyte; the 3rd is mostly Cyclopes, 3 White Bulls and 2 Acolytes. `HubrisGods.zeusTiers` is the source.

| ID | Card | Type | Gold | Atk/HP | Text | Copies |
|---|---|---|---|---|---|---|
| Z2a | Eagle of Zeus | Beast | 2 | 2/2 | Archer. Sprint | 3 |
| Z2b | Thureophoros *(existing)* | Mortal | 1 | 1/4 | Taunt | 3 |
| Z2c | Ganymede | Mortal | 1 | 1/2 | At the start of your turn, gain 3 life | 1 |
| Z2d | Nike | Divine | 2 | 2/3 | At the start of your turn, your other followers gain +1 attack | arrives with him |
| Z2e | Brontes | Monster | 3 | 3/5 | Low Vision. At the end of your turn, add a Thunderbolt to your hand | 1 |
| Z2f | Steropes | Monster | 3 | 3/5 | Low Vision. When you cast a spell, deal 1 damage to your opponent's follower with the highest attack | 1 |
| Z2g | Phalangite *(existing)* | Mortal | 2 | 2/3 | Adjacent followers have +1 Shield | 1 |
| Z2h | The White Bull | Beast | 3 | 4/4 | Sprint. On Death: summon an Eagle of Zeus *(Zeus in disguise; Europa)* | 1 |
| Z2i | Thunderclap | Spell | 1 | | Deal 2 damage to each enemy follower with 3 or more attack | 2 |
| Z2j | Shield of Ajax *(existing)* | Spell | 1 | | Give a Follower +2 Health and Taunt | 2 |
| Z2k | Lightning *(existing)* | Spell | 2 | | Deal 2 damage to all enemies | 1 |
| Z2l | Thunderbolt *(token from Brontes)* | Spell | 0 | | Deal 4 damage to your opponent's follower with the highest attack (or to them, if they have none) | |

- **Pitch: two Acolytes of Zeus (A1) for two of the Thureophoroi.** Each one hands him two free Smites over its life,
  which is the Acolytes' job (fuel for whoever holds them) shown to the player first by the god. Watch the total: two
  Acolytes is up to four Smites on your board over the fight.
- Placeholder paintings are borrowed from existing cards (no new art while prototyping). The storm cloud needs an art
  pass once the fight is kept: it reads as "something hangs over this card", not yet as a storm.

**What we learned from DuelSim** (`Claude/Design/Sim/07`–`10`; 10 fights each, so rough): the decks that summon him beat
the first version easily, and more health only made the fight longer. The gathering storm is what reached engine decks
(Engine 100% → 70%); the opening Lightning is what reached wide boards. The fastest Hecatomb deck (Sacrifice) still won
90% in about three turns. Stefan then cut the opening to one Lightning so the turn after a Hecatomb doesn't feel like
a punishment. No more sims for moment-to-moment changes: only when Stefan asks for a balance test.

### Z3. Other gods' rules (for later, one line each)

Ares and Apollo now have full pitches in [GodFights.md](GodFights.md), with different rules from the lines below.

So the pattern is known before more gods are built. Each is one rule shown on your board.

| God | Rule |
|---|---|
| Hera | *Jealousy:* at the start of her turn, your follower with the most attack above its printed attack loses the buffs it was given *(auras such as Chariot's or Nike's aren't buffs it was given, so they stay)* |
| Poseidon | *The Tide:* at the start of his turn, your follower with the lowest attack is drowned |
| Hades | *None Leave:* at the end of his turn, the last follower that died this fight rises on his side |
| Demeter | *Grief:* when a follower dies, a random follower of hers gains +1 attack *(was Famine, no Crop at all: too devastating for some builds)* |
| Hermes | *Thief:* at the start of his turn, he steals a random card from your hand |
| Apollo | *Plague Arrows:* at the start of his turn, 1 damage to each of your followers |
| Athena | *Strategy:* her followers take no damage from followers with less attack |
| Ares | *Bloodlust:* his followers have Frenzy *(an extra attack each turn, always)* |

## 3. The reward after a god fight

Decided: a random offering favour from the fed god's ritual, a pick of one blessing from the fed god's pool, and an
anathema chosen from two.

1. **"Zeus relents."** The fight ends.
2. **Favour:** one of the fed god's offerings at random (F1–F4), shown and given.
3. **Blessing:** pick one of up to three from the fed god's pool (§5).
4. **Anathema:** the god names two punishments of Tartarus; you choose one (§6). Choosing your own punishment is a good
   moment, and it means an anathema is never a pure feel-bad after the hardest fight of the run.
5. **His pool opens** (below).

The original enemy's own reward (its cards) comes after the god's (Stefan, 29 Dec 2026; it was replaced before).

**"Anathema" is the player-facing word for a curse** (Stefan, 17 Dec). It's a find for this game in particular: in
Greek, an *anathema* was first an offering set up in a temple, a thing devoted to a god, and only later a thing
accursed. A game about offerings whose curses are literally "things given to the gods" is the kind of detail people
quote in reviews. The screen can say "Zeus sentences you" and the item "Anathema of Sisyphus".

**The Blessing spell is renamed** (Approved; W11). My pick: **Paean**, the hymn Greek armies sang before battle (+2
attack). It's also a Muse's song, which fits Melpomene, who makes them. Other options: *Anointing*, *Battle Hymn*.
The class stays `Blessing`, so saves are safe; only `OverrideName` and Melpomene's text changed (the tutorial never names it).

### God pools (Approved in principle)

Each god has a small select pool of cards. **After you beat a god, its pool joins the shop for the rest of the run**:
the god fight becomes collectible, and a run with three Hecatombs has a shop no other run has.

| God | Pool |
|---|---|
| Zeus | Acolyte of Zeus, Eagle of Zeus, Ganymede, Nike, Brontes, Steropes, The White Bull, Thunderclap |

Later gods get theirs when they're built: their Acolyte, their god-only cards, and an existing card or two that suits
them. God-only cards then move from `LibrarySettings.ExcludedCards` to the pools.

## 4. Favours (Approved, **Built**)

One per offering. Each stacks with itself. Named for the god who gave it ("Hestia's Favour").

| ID | Offering | Text |
|---|---|---|
| F1 | Crop | Followers that enter a row on your turn make one more Crop |
| F2 | Scroll | Your spells make one more Scroll |
| F3 | Bone | Followers that die on your turn make one more Bone |
| F4 | Blood | Each change to a life total on your turn makes one more Blood |

This is the evener the audit asked for (rule 4): it doubles the count-based offerings, and adds only a little to Blood,
which already scales. Hestia always gives F1, Hades F3, Aphrodite F4, Hermes F2; Zeus can give any of the four.

## 5. Blessings

Two or three per god with a ritual. The reward shows up to three. Starter-bundle gods (Zeus, Hestia, Aphrodite, Hades,
Hermes) get three each: they're fed most often, because the first Hecatomb usually comes from the starting ritual.

| ID | God | Blessing | Pattern | Text |
|---|---|---|---|---|
| B1 | Zeus | **Keraunos** *(replaces The Golden Scales: too confusing)* | Rule | When you cast a spell, deal 1 damage to a random enemy |
| B2 | Zeus | Aetos Dios | Companion | Each fight starts with an Eagle of Zeus in your row *(his card: 2/2 Archer, Sprint; no new token)*. Whenever you use a ritual, it gains +1 attack |
| B3 | Zeus | The Four Winds | Rule | The first time each turn you've made all four offerings, gain 1 of each |
| B4 | Hera | Queen of Heaven | Standing rite | Your Hera ritual starts every fight already cast |
| B5 | Hera | The Milky Way | Rule | When you gain life, you gain it again *(two heals, not one bigger heal: two Blood triggers, two Hera Major triggers; the second doesn't repeat)* |
| B6 | Hera | Argus's Eyes | Tithe | Whenever your life changes on your turn, gain 1 Scroll |
| B7 | Athena | The Owl's Eyes | Rule | Spells that cost 0 Gold make one more Scroll |
| B8 | Athena | The Olive Branch | Rule | The first spell you cast each turn: add a copy of it to your hand that costs 0 Gold |
| B9 | Athena | Pallas's Counsel | Standing rite | Your Athena ritual starts every fight already cast |
| B10 | Ares | Phobos and Deimos | Companion | Each fight starts with Fear and Terror in your row: two 2/1 followers with Sprint and "On Death: your opponent loses 2 life" |
| B11 | Ares | Spoils of War | Tithe | The first time each turn one of your followers kills an enemy follower, gain 1 Gold |
| B12 | Ares | The War-Cry | Standing rite | Your Ares ritual starts every fight already cast *(whichever you have, both if you have both)* |
| B13 | Aphrodite | Eros | Companion | When a follower runs away with another or switches sides, summon a 1/1 Eros (Archer) in your row |
| B14 | Aphrodite | **Aphrodite's Girdle** *(new text: the old one paid only through her rituals)* | Rule | When you damage your opponent, gain 1 life *(two life changes per hit: double Blood from face damage, below your maximum)* |
| B15 | Aphrodite | The Golden Apple | Rule | At the start of your turn, the enemy follower with the highest attack attacks its neighbour *(deaths then are on your turn: your Bone)* |
| B16 | Apollo | Laurel of Delphi | Rule | Your "next turn" effects happen one more time *(Apollo Minor, Oracle of Delphi, Cassandra, A5...)* |
| B17 | Apollo | The Pythia's Tripod | Rule | At the start of your turn, gain 1 Scroll for each card you kept in hand (up to 5) |
| B18 | Hermes | Caduceus | Rule | When you discard a card, add a Herald to your hand (5x per turn) *(24 Dec, Stefan; was 1 Scroll)* |
| B19 | Hermes | **The Stolen Cattle** *(new text: the old one paid only through his ritual)* | Rule | At the start of each fight, add a copy of a random card from your opponent's deck to your hand |
| B20 | Hermes | Herald of the Gods | Tithe | When you use a Hermes ritual, add a Herald to your hand *(0 Gold: draw a card)* |
| B21 | Demeter | Eleusinian Mysteries | Tithe | When one of your followers dies on your turn, gain 1 Crop |
| B22 | Demeter | Triptolemus's Chariot | Rule | The first follower you play each turn is summoned twice (the copy is 1/1) |
| B23 | Demeter | The Two Goddesses | Standing rite | Your Demeter ritual starts every fight already cast |
| B24 | Hades | Charon's Obol | Tithe | The first time each turn one of your followers dies on your turn, gain 1 Gold |
| B25 | Hades | **Asphodel Meadows** *(reworked in §17)* | Rule | When an enemy follower dies, summon a Doomed (5x per turn) *(24 Dec, Stefan)* |
| B26 | Hades | Lord of the Dead | Standing rite | Your Hades ritual starts every fight already cast *(Hades Major from turn one is strong: test first)* |
| B27 | Hephaestus | The Anvil | Rule | Spells you cast on your own followers make one more Scroll |
| B28 | Hephaestus | Talos | Companion | Each fight starts with Talos in your row: 2/6 Object, Taunt. When you cast a spell on Talos, it gains +2 attack |
| B29 | Hephaestus | The Forge Fire | Standing rite | Your Hephaestus ritual starts every fight already cast |
| B30 | Poseidon | The Trident | Tithe | Whenever a follower dies on your turn, your opponent loses 1 life *(Bone becomes Blood)* |
| B31 | Poseidon | Low Tide | Rule | At the start of your turn, the follower with the lowest attack on each side is drowned |
| B32 | Poseidon | Earth-Shaker | Standing rite | Your Poseidon ritual starts every fight already cast |
| B33 | Dionysus | The Endless Krater | Tithe | When you sacrifice a follower, gain 2 Crop |
| B34 | Dionysus | Thyrsus | Rule | When you sacrifice a follower, summon a 2/1 Satyr (5x per turn) |
| B35 | Hestia | The Hearth | Companion | Each fight starts with the Hearth in your row: 0/6 Object, Immobile. At the start of your turn, gain 1 Crop for each turn it has stayed alive |
| B36 | Hestia | Shared Meal *(was First Portion; code name kept)* | Tithe | When you play a follower, summon an Ekdromos (5x per turn) *(24 Dec, Stefan)*. Was: the first ritual each turn, gain 2 Crop *(Hestia was given the first portion of every sacrifice)* |
| B37 | Hestia | **Hearth-Warmth** *(new text)* | Rule | When you use a ritual on a friendly follower, give its neighbours +1/+1 |
| B38 | Muse | Calliope's Stylus | Rule | When you cast your third spell each turn, draw 3 cards |
| B39 | Muse | Mnemosyne | Rule | Your hand refills to one more card |
| B40 | Old Ones | Gaia's Brood | Rule | Your followers that cost 5 or more Gold cost 2 less *(Gold, not offerings, so the count is safe)* |
| B41 | Old Ones | Titan Blood | Rule | Monsters you play have +1/+1 and Sprint |
| B42 | Artemis | The Silver Bow | Rule | Your Archers have +1 attack |
| B43 | Artemis | Actaeon's Stag | Companion | Each fight starts with a 0/4 Stag (Beast) in your row. On Death: summon three 1/1 Hounds with Sprint |
| B44 | Prometheus | Fennel Stalk | Rule | When you gain life on your turn, deal 1 damage to a random enemy |
| B45 | Hecate | Torchbearer | Rule | When you discard a card, draw a card (5x per turn) |
| B46 | Hecate | Keys of Hades | Rule | The first follower you discard each turn is summoned instead |

**Built** (18 Dec, borrowed icons, Hubris runs only): Zeus B1–B3; Aphrodite B13–B15; Hermes B18–B20; Hades B24–B26;
Hestia B35–B37. Eros comes once per elopement (not per follower that left) and once per follower that switches sides,
on either side. The Hearth lands at your first turn, so it pays its first Crop on your second turn. A god without
built blessings offers Zeus's.

Notes:

- **Companions are the marketing pick.** A run with an eagle in it, or Fear and Terror at your side, has an identity you
  can see in a screenshot. B2's eagle grows with every ritual, which makes it the scoreboard of your engine ("my eagle
  had 40 attack").
- **B14 and B19 were rewritten** so that no blessing besides the standing rites ties you to the ritual you have. B13
  (Eros) still pays only through Aphrodite's rituals: say if it should change too.
- **B12 and B26 may be too strong.** Test them in play before keeping them.
- **Counted "one more"** wherever a blessing adds to something, so it reads as stacking with other effects.

## 6. Anathemas: the punishments of Tartarus

The Tartarus sinners were mostly punished for hubris, which is exactly our theme: you overreached, a god came down, and
it sentences you. The god names two and you choose one (Approved).

Rules for every anathema:

- It **changes how you play**; it never makes rituals cost more and never punishes using rituals.
- It's **narrow**: some decks barely notice it.
- **Some deck can turn it into fuel.** "My curse became my engine" is a story players tell, and it keeps the anathema
  inside the combo game instead of outside it.
- It can be **given in tribute** at a temple to be rid of it.

They stack: by the third Hecatomb you carry three, which is the difficulty the player chose.

| ID | Sinner | Punishment | Text | Who can use it | Counterplay |
|---|---|---|---|---|---|
| T1 | Sisyphus *(cheated death twice)* | The Boulder | A card in your deck: 2 Gold spell, "Put this on top of your deck". When you discard it, it goes on top of your deck too | It's a spell: Scroll, spell triggers (Nereid, Apollo Major, Thamyris) | Carry it (one hand slot fewer) or pay 2 Gold a turn to push it; it always comes back |
| T2 | Tantalus *(served his son to the gods)* | Out of Reach | At the start of your turn, your most or least expensive card in hand (at random) can't be played or discarded this turn | Cheap decks barely notice the first half | Keep a spare card |
| T3 | Ixion *(tried to seduce Hera)* | The Wheel | At the start of your turn, your row turns: your leftmost follower moves to the right end and takes 1 damage | Bone decks (1-health tokens die on your turn); you can use the move | Plan positions a turn ahead |
| T4 | Tityos *(a giant who attacked Leto)* | The Vultures | At the start of your turn, lose 2 life | Blood decks: 2 Blood a turn, and healing it back makes more (Eosphorus doubles it) | Heal; win fast |
| T5 | ~~The Danaids: The Sieve~~ | | **Cut** (18 Dec): hand size −1 is a tax no deck can turn into fuel | | |
| T6 | Salmoneus *(faked Zeus's thunder)* | False Thunder | When you damage your opponent or their followers with a spell, you take 1 damage | Blood decks (your life change is Blood too) | Hit with followers instead |
| T7 | Phlegyas *(burned Apollo's temple)* | The Hanging Rock | At the start of your turn, the follower in the middle of your row takes 2 damage | Put fodder in the middle (a Sheep: Gold and Bone) | Keep the middle for something sturdy; Pytho hates it |
| T8 | Ocnus *(his rope is eaten as fast as he plaits it)* | The Rope | At the end of your turn, discard a random card from your hand | Discard decks (Sibyl, the discard trinkets, Hecate) | Empty your hand |
| T9 | The Aloadae *(piled Ossa on Pelion to storm Olympus)* | Ossa on Pelion | Your followers can't have more than 6 attack | Wide decks don't care | Go wide, not tall |
| T10 | Cronus *(swallowed his children)* | The Devoured | At the end of your turn, the last follower you played this turn is sacrificed | Sacrifice payoffs, and the Acolytes (their On Death) | Play a token last |

**Built** (18 Dec): T1, T3, T4, T8, T9, T10. A won god fight offers two of them.

Later, god-specific punishments (famous punishments of hubris), if rivals each want their own:

| ID | God | Sinner | Text |
|---|---|---|---|
| T11 | Athena | Arachne | At the start of your turn, a random follower of yours is webbed: it can't attack this turn |
| T12 | Apollo | Niobe | At the end of your turn, if you have 5 or more followers, your strongest is shot (sacrificed) |
| T13 | Demeter | Erysichthon | At the end of your turn, if you summoned no follower this turn, lose 4 life |
| T14 | Poseidon | Cassiopeia | Every fight starts with Cetus (a 3/5 sea monster) on the enemy's side |
| T15 | Hera | Echo | You can't cast the same spell twice in a turn |
| T16 | Dionysus | Midas | At the start of your turn, a random card in your hand turns to gold: it becomes "0 Gold: gain 1 Gold" |
| T17 | Artemis | Actaeon | At the start of your turn, a random follower of yours is a stag: the followers beside it attack it (it doesn't use up their attack) |

## 7. Rituals

### Each god's offerings

Each god's rituals cost the same offerings (Stefan, 17 Dec: the first pass broke this). New gods share a scheme with an
old one where the myth fits, as Hermes and the Muse already share Scroll.

| God | Offerings | Rituals today | New here |
|---|---|---|---|
| Aphrodite | Blood | Minor, Major | |
| Hades | Bone | Minor, Major | |
| Hestia | Crop | Minor | Major (R1) |
| Hermes, Muse | Scroll | Hermes both, Muse Minor | Muse Major (R6) |
| Ares | Blood, Bone | Minor, Major | |
| Athena | Blood, Scroll | Major | Minor (R3) |
| Dionysus | Blood, Crop | Minor | Major (R5) |
| Demeter | Bone, Crop | Minor, Major | |
| Hephaestus | Bone, Scroll | Major | Minor (R4) |
| Apollo | Crop, Scroll | Minor, Major | |
| Hera | Blood, Crop, Scroll | Major | Minor (R2) |
| Poseidon | Blood, Bone, Scroll | Minor, Major | |
| Zeus, Old Ones | all four | Zeus both, Old Ones one | |
| **Artemis** *(new)* | Blood, Bone, Crop *(the hunt: blood, bones and the wild; the one three-offering mix not taken)* | | Minor, Major (R12, R13) |
| **Prometheus** *(new)* | Blood, Scroll *(the liver and forethought; Athena's mix, and Athena helped him)* | | Minor (R9) |
| **Hecate** *(new)* | Bone, Scroll *(the dead and witchcraft; Hephaestus's mix)* | | Minor, Major (R10, R11) |

### New rituals

| ID | Ritual | Cost | Text | Job |
|---|---|---|---|---|
| R1 | **Hestia Major: The Common Hearth** *(the town's shared fire, the prytaneion)* | Cr6 | Give a follower +1/+1 for each follower you have | **The big Crop payoff** (Stefan's design). Wide boards become one tall threat, and Zeus's bolt has a target worth fearing. *(Replaces Kindle the Hearth, which was Crop fuel, not a payoff; the Hearth companion B35 does that job.)* |
| R2 | **Hera Minor: Hera's Vow** | Bl1 Cr1 Sc1 | Up to 5 of each offering don't disappear at the end of this turn *(18 Dec: capped, or recasting it every turn banked without limit and a Hecatomb came from stalling)* | **Bank a Hecatomb** (Stefan's design). Two turns of offerings spent in one. Hera keeps vows. *(Replaces the health-battery version, now C29.)* |
| R3 | **Athena Minor: Pallas's Shield** | Bl1 Sc2 | A follower can't be damaged or destroyed until your next turn | Protect what you're building (Pithos, a multiplier, Zeus's target) |
| R4 | **Hephaestus Minor: Forge a Tool** | Bo2 Sc1 | Add a random tool to your hand (Harpe of Perseus, Shield of Ajax, Talaria or Contraption). It costs 0 Gold | A battery in your hand: free spells to hold for the big turn |
| R5 | **Dionysus Major: The Bacchanal** | Bl4 Cr4 *(29 Dec, Stefan; was 5 and 5)* | For the rest of this turn, every offering you make is doubled (Gold isn't an offering; doesn't stack) | **The go button.** You set up, you decide this is the turn, you press it |
| R6 | **Muse Major: Calliope's Epic** | Sc4 | Deal damage to your opponent equal to the number of spells you've cast this turn | A spell-count finisher, with Muse Minor now in the temple pool (W7) |
| R7 | ~~Demeter Minor rework~~ | | **Cut:** Stefan likes Demeter's rituals (Minor is a win condition, Major is fuel) | |
| R8 | ~~Demeter Major rework: The Granary~~ | | **Cut** (as R7); Gold banking is now a base rule (W12) and Hera's Vow banks offerings | |
| R9 | **Prometheus Minor: Stolen Fire** *(new god)* | Bl2 Bo2 Sc2 *(29 Dec, Stefan; was Bl1 Sc1)* | Deal 1 damage to all your Followers. Gain a First Flame *(29 Dec, Stefan; was "Lose 2 life")* *(0 Gold: deal 3 damage to a Follower, restore 3 life; players were targets too until 29 Dec)* | Blood, Scroll and reach. **Rival: Zeus.** Feeding Prometheus brings Zeus down, the oldest story of hubris there is |
| R10 | **Hecate Minor: Hecate's Supper** *(new god)* | Bo1 Sc1 | Discard your hand, then draw 4 cards *(29 Dec, Stefan; was "that many")* | The discard engine. Suppers for Hecate were food left at crossroads: an offering thrown away |
| R11 | **Hecate Major: Dark of the Moon** *(new god)* | Bo3 Sc3 | Lasting: when you discard a card, summon a Doomed (5x per turn) *(24 Dec, Stefan; was 1 Bone)* | Discard as fuel: Crop, Bone and a death |
| R12 | **Artemis Minor: The Hind at Aulis** *(reworked in §17; was Loose the Hounds)* | Bl2 Cr2 *(29 Dec, Stefan; was Bl1 Bo1 Cr1)* | Sacrifice a follower, then summon a 1/1 Hound (Beast, Sprint) in its place | A repeatable sacrifice: Bone, death and sacrifice payoffs, and a body back |
| R13 | **Artemis Major: Mistress of Beasts** *(Potnia Theron)* | Bl2 Bo2 Cr3 | Lasting: when you kill an enemy with exactly enough damage, summon a 1/1 Hound (Beast, Sprint) *(29 Dec, Stefan; was any kill by one of your Beasts)* | **A chain inside one turn:** each Hound can attack at once, and its kill makes the next Hound. Crop, Bone and face-hit Blood together. The brake is the enemy row and yours |

Artemis's rival is Aphrodite (Hippolytus honoured one and scorned the other), for when rivals return. Her Acolyte is A16.

## 8. Acolytes

**Stefan's series (17 Dec).** One per god: a cheap follower whose effect fires **both when it enters and when it dies**.
They're offering engines in a body: entering makes Crop and dying makes Bone on top of whatever the effect makes, and
everything that copies, resummons or sacrifices a follower doubles them up (Zeus Minor's copy, Hades Minor and Major,
Price of cards, Medea's Potion, Persephone C33 and Eileithyia C34). Each one's effect makes its god's offerings, so an Acolyte also says
which altar it feeds. They also fill the god fights: a god's deck gets its Acolyte.

All are **Mortal, 1 Gold, 1/1** unless noted, and every text reads *"On Enter and On Death: ..."*. Existing cards and
tokens wherever possible.

| ID | Acolyte of | Feeds | On Enter and On Death: | Notes |
|---|---|---|---|---|
| A1 | **Zeus** | all four | Add a free Smite to your hand | Stefan's example. Scroll from the Smite, Bone from what it kills |
| A2 | **Hera** | Blood, Crop, Scroll | Lose 2 life, then gain 2 life | Two life changes each time: 4 Blood at no cost, and two Hera Major triggers. Milky Way (B5) makes it three changes |
| A3 | **Aphrodite** | Blood | Your opponent loses 2 life | 2 Blood and reach |
| A4 | **Ares** | Blood, Bone | Add a free Harpe of Perseus to your hand *(+1 attack and Frenzy)* | More attacks: kills (Bone) and face hits (Blood). Gives Harpe a home |
| A5 | **Apollo** | Crop, Scroll | Next turn, draw a card and gain 1 Gold | Banking, like a small Apollo Minor. Laurel of Delphi (B16) doubles it |
| A6 | **Athena** | Blood, Scroll | Add a free Shield of Ajax to your hand | With W2 it also draws. Protection that pays |
| A7 | **Demeter** | Bone, Crop | Summon a Sheep *(0/1, On Death: gain 1 Gold)* | Bodies that die for Gold: Crop, then Bone |
| A8 | **Dionysus** | Blood, Crop | Summon a Satyr *(On Death: draw a card)* | Fodder for his sacrifice ritual, which pays Blood |
| A9 | **Hades** | Bone | Deal 1 damage to each other follower with 1 health | **The cascade.** Every 1-health follower dies at once, both sides, and every dying Acolyte fires its own On Death. A row of Acolytes plus one Hades Acolyte is a pop-off |
| A10 | **Hephaestus** | Bone, Scroll | Add a free Contraption to your hand *(+1/+0)* | Cast it on the Acolyte: when it dies, Hephaestus Major gives the Contraption back too |
| A11 | **Hermes** | Scroll | Add a Herald to your hand *(0 Gold: draw a card)* | Scroll and cards |
| A12 | **Hestia** | Crop | Summon a 1/1 Peltast | Pure Crop: a body for a body. Targets for her rituals and Hearth-Warmth |
| A13 | **the Muse** | Scroll | Add a free Paean to your hand *(the renamed Blessing: +2 attack)* | Melpomene already makes them |
| A14 | **Poseidon** | Blood, Bone, Scroll | Add a free Drown to your hand | Removal that makes Scroll and Bone |
| A15 | **the Old Ones** | all four | Summon a random 1-Gold Monster | Random bodies (Rat, Siren, Lamia, Keres...). The surprise is the point |
| A16 | **Artemis** | Blood, Bone, Crop | Summon a 1/1 Hound (Beast, Sprint) | Feeds Mistress of Beasts |
| A17 | **Hecate** | Bone, Scroll | Draw 2 cards *(24 Dec, Stefan: discarding is free, and a forced discard would need new targeting and confuse the player)* | Cards to throw away |

Where they live (Stefan, 18 Dec; replaces the 17 Dec answer that tied them to your altars):
- **In the general card pool,** as good fuel for any deck.
- **In each god's deck,** when the god is built (A1 for Zeus now: Z2).
- A god's **unique** cards (Zeus's Eagle, Brontes...) are different: they join the shop only once that god is beaten
  (§3).

Power check: A1 is a 1/1 and two Smites for 1 Gold, far above the curve on purpose. They're build-arounds whose payoff
is the offerings, not the board. **They're rare** (Stefan, 18 Dec): all of them stay in the general pool, because any
god's Acolyte can open a new direction (Blood fuel in a Bone deck leads to Ares), but each turns up less often than a
common card. The AI needs to value their deaths (their `inherentValue`), or it will kill them for
free and hand the player the second trigger.

## 9. New cards

All Gold costs assume the flat 4 Gold a turn (plus banked Gold, W12).

### Turn-trigger followers

**Stefan's request (17 Dec).** The morning star and the evening star were once thought to be two gods, Eosphorus and
Hesperus, before the Greeks learned they were the same planet. Two cards that each double one end of the turn, and two
that each double one trigger (Stefan, 17 Dec: Persephone doubles On Death only, someone else On Enter):

| ID | Card | Type | Gold | Atk/HP | Text |
|---|---|---|---|---|---|
| C30 | **Eosphorus** *(the morning star)* | Divine | 2 | 1/3 | Your start-of-turn effects happen one more time |
| C31 | **Hesperus** *(the evening star)* | Divine | 2 | 1/3 | Your end-of-turn effects happen one more time |
| C33 | **Persephone** *(queen of the dead)* | Divine | 2 | 1/3 | Your On Death effects happen one more time |
| C34 | **Eileithyia** *(goddess of childbirth: everything that enters, twice)* | Divine | 2 | 1/3 | Your On Enter effects happen one more time |

- **What they double:** your followers' (Strix, Hygieia, Helios, Scylla, Brontes-style), your lasting rituals'
  (Hades Major, the Hearth), your trinkets' and blessings', and your anathemas' too (Tityos becomes 4 Blood a turn).
  Not the god's or the enemy's.
- **"One more time" stacks:** two Eosphoruses are three times. The brake is that they're followers: the enemy can kill
  them, and Zeus's bolt goes for whatever got tall.
- **Persephone and Eileithyia are the Acolytes' cards,** one for each half of an Acolyte. With both, every Acolyte
  triggers twice and the Hades cascade runs twice. Split, each is 2 Gold 1/3 like the stars.
- **"Next turn" effects count as start of turn** (Approved, 17 Dec): Eosphorus doubles them. Laurel of Delphi (B16) is
  then a whole-run Eosphorus for "next turn" effects only.

### Multipliers (Approved: "one more", 2 Gold each)

The heart of making Hubris more than a Blood mechanic. They're the first thing the enemy should kill, so the AI must
value them, and protecting them is part of the game (R3).

| ID | Card | Type | Gold | Atk/HP | Text |
|---|---|---|---|---|---|
| C10 | Triptolemus *(Demeter's prince who carried grain to the world)* | Mortal | 2 | 1/3 | Followers that enter on your turn make one more Crop *(the same words as the Crop Favour, as Thamyris and Thanatos share theirs)* |
| C11 | **Thamyris** *(renamed from Orpheus, the player's own character; Thamyris was the bard who boasted he could out-sing the Muses, and they took his voice)* | Mortal | 2 | 1/3 | Your spells make one more Scroll |
| C12 | Thanatos | Divine | 2 | 1/3 | Followers that die on your turn make one more Bone |

### Health as a cost (Blood, and healing it back)

The health cap made this family work: paying life makes Blood, and healing it back makes Blood again. The best healing
happens **at the start of your turn**: the enemy's attacks made room under the cap, and a start-of-turn heal turns that
room into your Blood. Being hit becomes setup.

| ID | Card | Type | Gold | Atk/HP | Text |
|---|---|---|---|---|---|
| C1 | Blood Oath | Spell | 0 | | Lose 2 life. Draw a card |
| C2 | Machaira *(the sacrificial knife)* | Spell | 0 | | Lose 2 life. Deal 3 damage to a follower |
| C3 | Nekyia *(Odysseus's blood-filled trench, where the shades came to drink)* | Spell | 1 | | Lose 3 life. Summon two Shades *(existing: 1/1, On Enter: draw a card)* |
| C4 | Ichor | Spell | 1 | | Lose 4 life. Give a follower +3/+3 |
| C5 | Strix | Monster | 1 | 2/2 | At the start of your turn, lose 1 life and this gains +1/+1 |
| C6 | Korybant | Mortal | 2 | 2/3 | Whenever you lose life on your turn, this gains +1 attack |
| C7 | Prometheus | Divine | 3 | 2/6 | At the start of your turn, lose 3 life. At the end of your turn, gain 3 life *(the eagle eats, the liver regrows)*. **Only from his event** (Stefan, 17 Dec), not the shop |
| C8 | Hygieia | Divine | 2 | 1/4 | At the end of your turn, heal adjacent followers to full health *(24 Dec, Stefan)* |
| C9 | ~~Nepenthe~~ | | | | **Cut** |
| C29 | **Blood Debt** *(was Hera's Vow, R2's first version)* | Spell | 1 | | Lose 3 life. At the start of your next turn, gain 6 life |

C7 with both stars (Eosphorus, Hesperus) is 12 Blood a turn at no net cost: the kind of discovery the page is for.

### Pop-off pieces for Crop, Scroll and Bone

| ID | Card | Type | Gold | Text |
|---|---|---|---|---|
| C13 | ~~Aeacus's Prayer~~ | | | **Cut** (18 Dec, Stefan): too close to Dragon Teeth |
| C14 | Sibylline Leaves | Spell | 1 | Add 3 Heralds to your hand *(0 Gold: draw a card)* |
| C15 | Echo | Spell | 0 | Add a copy of the last spell you cast this turn (not an Echo) to your hand. It costs 0 Gold |
| C16 | Apollo's Plague *(the arrows of Iliad book 1)* | Spell | 2 | Deal 1 damage to all followers. Repeat while any follower died |
| C17 | Pyre of Patroclus | Spell | 1 | Sacrifice all your followers with 2 or less attack. Draw a card for each |

### Discard

**Libations are cut** (C18–C22): too close, one to one, to the Sly keyword in *Slay the Spire 2*, which is very popular
right now. Discarding stays as a space (Sibyl, the discard trinkets K1–K3, Hecate), with these two cards:

| ID | Card | Type | Gold | Atk/HP | Text |
|---|---|---|---|---|---|
| C23 | Sibyl of Cumae *(her prophecies were leaves the wind scattered)* | Mortal | 2 | 1/4 | When you discard a card, draw a card (5x per turn) |
| C32 | **Penelope** *(she unpicked her weaving every night to keep the suitors waiting)* | Mortal | 2 | 1/4 | When you discard a card, summon a 1/1 Peltast (5x per turn) |

C32 turns discards into bodies (Crop now, Bone later). Her suitors are **Peltasts** (a 1/1 Suitor would be a Peltast
with another name). There's already a Penelope event about her waiting: she could be its reward, as Prometheus is his.

### Ripening: cards that grow while you hold them (Approved)

New keyword **Ripens**: *gets better for each turn it stays in your hand.* The hand is already kept between turns; this
makes holding a plan, not a leftover.

| ID | Card | Type | Gold | Text |
|---|---|---|---|---|
| C24 | Aged Wine | Spell | 0 | Gain 1 Gold. Ripens: +1 Gold |
| C25 | Pomegranate *(Persephone ate its seeds in the underworld, and that bound her to it)* | Spell | 0 | Summon a Doomed. Ripens: one more Doomed *(18 Dec: was a 0/1 Seed, a token that did less than Sheep and Peltast)* |
| C26 | Sealed Prophecy | Spell | 1 | Draw a card. Ripens: +1 card |

### Banking

| ID | Card | Type | Gold | Atk/HP | Text |
|---|---|---|---|---|---|
| C27 | **Pithos** *(the storage jar; Pandora's "box" was one)* | Object | 1 | 0/4 | Immobile. At the end of your turn, it fills with your unspent offerings until it holds 8. On Death: you gain them |
| C28 | ~~Nemesis~~ | | | | **Cut** |

**Pithos (Stefan's numbers):** it fills one of each kind in turn, skipping kinds you've run out of. With 5 Blood,
8 Crop and 2 Bone unspent it takes 2 Bone, 3 Blood and 3 Crop. You can watch it fill with coloured offerings over two
or three turns, then break it yourself on the big turn (sacrifice: Bone too). If the
enemy breaks it on their turn, the offerings are still yours (29 Dec 2026; they used to go to whoever's turn it was).

## 10. New trinkets

All passive (Stefan, 17 Dec: no trinkets you activate, for now).

| ID | Trinket | Text | Status |
|---|---|---|---|
| K1 | Waters of Lethe | When you discard a card, gain 1 Scroll (5x per turn) | |
| K2 | Hecate's Torch | When you discard a card, deal 1 damage to a random enemy (5x per turn) | |
| K3 | Crossroads Offering | For each card you discard this turn, gain 1 Gold next turn (up to 3) | |
| K4 | ~~Thymiaterion~~ | | **Cut:** it rewarded waste |
| K5 | Kernos *(a vessel with many cups)* | The first time each turn you use both your altars, gain 2 Gold | |
| K6 | ~~Treasury of Atreus~~ | | **Cut:** Gold banking is now a base rule (W12) |
| K7 | Castalian Spring | At the start of your turn, gain 3 life | |
| K8 | Shears of Atropos | Once a run: cut one of your heartstrings to gain 5 of each offering this turn | **Held:** you'd activate it, a new kind of interaction. Keep for a boss trinket |
| K9 | ~~Phiale~~ | | **Cut** with the Libations |

## 11. Reworks and pool changes

| ID | Card | Today | Change | Status |
|---|---|---|---|---|
| W1 | Phalangite | in player pools | Enemy and god decks only | **Built:** out of the Cyclops rewards (and so the shop) and the tutorial market (Chariot instead); an enemy card in the Library |
| W2 | Shield of Ajax | +2 health and Taunt (1 Gold) | Add "Draw a card" | **Built** |
| W3 | Aegis (trinket) | Taunt followers have +2 Shield | Add "When one is attacked, draw a card next turn" | **Built:** each attack on one queues a draw, with no limit |
| W4 | Myrmidon (starter) | 3 Gold vanilla 3/5 | No change for now: the starter deck gets its own conversation | **Held** |
| W5 | The 5–6 Gold cards | sit in hand | One-card engines (below), with Gold banking (W12) to save up for them | Pitch |
| W6 | Demeter Minor and Major | | No change | **Decided** |
| W7 | Muse Minor | in no pool | Temple pool | **Built** (and in the Library) |
| W8 | Haunt | no way in | Stays a Styx card for now | **Decided** |
| W9 | Final Rites, Macabre Festivities, Prophetic Draught | only from the Demeter event | Shop and reward pools: they're the converters that let any engine feed any altar | **Built:** Macabre Festivities in the Bacchanalia's rewards, Final Rites in Troy's (Hector's funeral), Prophetic Draught in Delphi's; all three reach the shop |
| W10 | Hermes Major | Sc5, cast 0.1 times a fight | Sc4 | **Built** |
| W11 | Blessing (spell) | name clashes with the god reward | Rename to **Paean** (§3) | **Built:** the class stays `Blessing` (saves); Melpomene's text says Paean |
| W12 | **Gold banking** | Gold resets every turn | **A base rule:** unspent Gold carries over to your next turn, **up to 10** (Stefan, 17 Dec) | **Built:** 10 is the most Gold either side can have (`Player.MaxGold`): anything gained past it is lost, whatever it came from (Stefan, 29 Dec; before, 10 could be saved on top of each turn's Gold); each fight starts at 0, and a turn's Gold comes as the turn starts, the first included (Stefan, 29 Dec); the Compendium's Combat chapter says so |

### W5: the expensive cards as one-card engines

Stefan (17 Dec): cards you save up for or earn are good, and with banked Gold and the Gold makers they're viable. They
should mostly be **one-card engine builders**. Typhon already is. Pitches for the rest:

| Card | Today | Pitch | Why |
|---|---|---|---|
| Pan | 5 Gold 5/5. Sprint. On Attack: draw 2 cards and gain 3 life | Sprint. **At the start of your turn, add a Panic to your hand** *(0 Gold: make a follower attack)* | "Panic" comes from Pan. An extra attack every turn, with a free spell's Scroll; Eosphorus makes it two |
| Scylla | 5 Gold 0/6. At the end of your turn, deal 1 damage to an adjacent enemy 6 times | At the end of your turn, deal 1 damage to **a random enemy** 6 times | Six heads over the whole board: kills (Bone) and face hits (Blood). Hesperus makes it twelve |
| Echidna | 5 Gold 4/6. On Kill: summon a Monster | **At the end of your turn,** summon a random Monster | The Mother of Monsters makes one every turn, not only on a kill: Crop every turn, bodies for sacrifice. Hesperus makes it two |
| Helios | 6 Gold 6/6. Start of turn: destroy the rightmost enemy. End of turn: destroy the leftmost | No change | Already a one-card engine; with Eosphorus and Hesperus he clears four a turn, the run's best screenshot |
| Typhon | 5 Gold 4/6 | No change | Stefan: already quite cool |

## 12. Open design space in combat

| ID | Space | Where it's used | What it opens |
|---|---|---|---|
| S1 | **Discard** | Sibyl, Penelope, K1–K3, Hecate (R10, R11, A17), B18, B45, B46, T8 | Discarding is free today (drag a card to the pile). Payoffs make it fuel, which gives draw a context. **Every discard payoff needs a per-turn cap** ("3x each turn"): discards are free and the deck reshuffles, so an uncapped "discard: gain an offering" next to any draw is an infinite loop. |
| S2 | **Holding** | Ripens (C24–C26), B17 | The kept hand becomes a plan. It also pulls against discarding: hold it to ripen, or throw it now. |
| S3 | **Banking** | Gold banking (W12), Hera's Vow (R2), Pithos, Blood Debt, K3, the Hearth, A5 | Offerings and Gold that cross turns, so a Hecatomb can be planned, not only found. |
| S4 | **The enemy's turn pays you** | Start-of-turn heals (C8, K7), W2–W3 | Damage taken becomes Blood room; defence becomes setup. |
| S5 | **Turn amplifiers** | The Bacchanal (R5) | A button that says "this is the turn". The Balatro-style spike. |
| S6 | **Multiplier followers** | Triptolemus, Thamyris, Thanatos | Kill priorities on both sides; protection matters. |
| S7 | **Companions** | B2, B10, B28, B35, B43 | Your run's identity, on the board, every fight. |
| S8 | **Intents** | Zeus's storm clouds (Z0), the rules in Z3 | One rule per god, shown on your board. |
| S9 | **Heartstrings as stakes** | Shears of Atropos (K8, held) | Your lives are already the shop's money; spending one for power is the purest hubris. |
| S10 | **Follower types** | Artemis (Beasts: R13, A16, B42), Old Ones (Monsters), Hephaestus (Objects) | Beast, Monster, Mortal, Divine and Object rarely matter today. |
| S11 | **Trigger timing** *(new)* | Acolytes (enter and death), Eosphorus, Hesperus, Persephone, Eileithyia | Doubling *when* things happen rather than *what*: every follower, ritual, trinket and anathema with that timing becomes a combo piece. |
| S12 | **Altars shape the shop** *(new)* | Acolytes in the shop while you hold their god's ritual; god pools (§3) | Temples become deckbuilding choices, and no two runs' shops look alike. |

## 13. Can every offering reach the line?

A rough check by hand against a first line of 20. Not simulated.

| Offering | A turn that crosses 20 | Pieces it needs |
|---|---|---|
| **Crop** | Bank last turn's Crop with Hera's Vow (6), then Acolytes of Hestia and Demeter (4 with Triptolemus, 8 with Eileithyia), Dragon Teeth (6 with Triptolemus), a cheap follower or two (4) = 20+ Crop, spent on Hestia Minor until the row is right, then **The Common Hearth** on the tallest | Triptolemus, Hera's Vow, the Common Hearth, token makers |
| **Scroll** | 8 spells with Thamyris = 16, one of them Sibylline Leaves, whose 3 Heralds add 6 = 22 Scroll, spent on Hermes (Sc4) or Muse Minor and Calliope's Epic | Thamyris, free spells (Acolytes of Zeus, Hermes, Poseidon), Muse in the pool |
| **Bone** | A row of Acolytes and tokens, then an **Acolyte of Hades**: the cascade kills every 1-health follower on both sides (6–8 deaths, double with Thanatos), and each dying Acolyte's trigger adds more = 20 Bone, spent on Hades | Thanatos, Acolyte of Hades, token makers |
| **Blood** | Already crosses (Audit §9). New: Acolytes of Hera and Aphrodite, Blood Debt, Aphrodite's Girdle, the Milky Way, Prometheus with the stars, the Bacchanal | |
| **Any** | The Bacchanal doubles the rest of the turn; Hera's Vow and banked Gold turn two turns into one | |

## 14. Loops and their brakes

Rule 3: a "when X, gain Y" where Y pays for X needs a brake.

| Loop | Brake |
|---|---|
| Triptolemus + Peltast Trumpet + Hestia Minor | The row (8 followers) |
| Hecate's Supper + Waters of Lethe + Dark of the Moon | Per-turn caps (5x per turn) |
| Hera's Vow every turn | It keeps up to 5 of each offering; its cost every turn |
| The Bacchanal + Dionysus Minor + Endless Krater | Your followers run out |
| Echo + Thamyris | Echo can't copy an Echo |
| Aetos Dios (eagle grows per ritual) | It attacks once a turn; growth isn't income |
| Sibyl or Penelope + discarding | Their caps (5x per turn) |
| Lord of the Dead + Charon's Obol | Bodies; Obol once a turn |
| **Acolyte of Hades + a row of Acolytes** | Each 1-health follower dies once; the row refills only by playing cards |
| **Persephone or Eileithyia + Acolytes + Hades Minor** | Hades Minor's cost per copy; they die like anyone |
| **Aphrodite's Girdle + Hera Major** (heal → 2 damage → heal...) | Your maximum health: a heal at full life changes nothing, so it stops. Bounded by your missing life |
| **The Milky Way + Hera Major** | The second heal doesn't repeat; your maximum |
| **Eosphorus or Hesperus, stacked** | They're bodies on the board: the enemy (and Zeus's bolt) can kill them |
| **Mistress of Beasts** (kill → Hound → kill) | The enemy row and yours |

## 15. What to build next

*Superseded by the run list in §17.9 (18 Dec), which adds this pass and a suggested first slice.*

**Tier 1: one run with Hubris in it.**

| What | Size | Status |
|---|---|---|
| Zeus: the Tallest Tree, the storm, his arrival and deck (Z0–Z2) | M | **Built** |
| Acolyte of Zeus in his deck, and his pool in the shop after he's beaten | S | **Built** (pool in the shop) |
| The reward flow: relents, favour, blessing pick, anathema pick (§3) | M | **Built** (the trinket reward screen, in stages) |
| Favours F1–F4 | S | **Built** |
| Blessings for every god a player can feed (half first: the starter gods' and a few others) | L | **Starter gods built** (all 15) |
| Anathemas: six of the ten (T1, T3, T4, T8, T9, T10 are the clearest) | M | **Built** |

**Tier 2: Hecatombs beyond Blood.** The multipliers (C10–C12); Eosphorus and Hesperus; the Acolytes of the starter
gods (Zeus, Hestia, Aphrodite, Hades, Hermes); the Common Hearth (R1); Hera's Vow (R2); the Bacchanal (R5). Plus the
approved shipping changes (W1–W3, W7, W9–W12), which are small.

**Tier 3: new systems.** Ripens, the Pithos, Persephone, Eileithyia and the rest of the Acolytes, the W5 reworks, Artemis,
Prometheus and Hecate, the discard pieces.

## 16. Concerns and open questions

My worries:

- **Still a lot of content before the fun is proven.** Tier 1 with half the blessings and six anathemas, played, tells
  us more than any page.
- **The Acolytes are strong on purpose,** and the first one players meet is in Zeus's hands. Two of them in his deck is
  up to four Smites on your board over the fight. If his fight starts feeling like a wipe, that's the first thing to
  take out.
- **Timing doublers and the AI.** Eosphorus, Hesperus, Persephone and Eileithyia make some boards worth far more than their stats.
  The AI needs to value them as kill targets, or they'll never die.
- **Positional cards stay weak for enemies** until the AI learns placement (Audit §8). Zeus's deck avoids them.

Answered (17 Dec):

1. **Who comes in the slice?** Zeus for every Hecatomb.
2. **Anathemas:** choose one of two from the Tartarus pool.
3. **The word for a curse:** *anathema*.
4. **The Blessing spell:** renamed (the name is Q1 below).
5. **Keywords:** no Libation; yes Ripens.
6. **Gold banking:** a base rule.
7. **Demeter:** her rituals stay as they are.
8. **New gods:** yes to Prometheus and Hecate; Artemis needs rituals (now R12, R13).
9. **God cards as rewards:** each god has a pool that joins the shop for the rest of the run.

Answered (17 Dec):

1. **The Blessing spell's new name:** Paean.
2. **Where Acolytes live:** god decks, god pools, and the shop while you hold that god's ritual.
3. **Gold banking's cap:** 10.
4. **"Next turn" effects:** Eosphorus doubles them.
5. **Persephone:** doubles On Death only; Eileithyia (C34) doubles On Enter.
6. **Acolyte of Hades:** hits both sides.
7. **Eros (B13):** left as it is.
8. **Does the enemy bank Gold too?** Yes, both sides bank.
9. ~~**The Gold dial reads "15/5"** once Gold is banked.~~ Settled 29 Dec: it reads out of 10, the most Gold you can have,
   and the per-turn amount is in its tooltip.

Answered (18 Dec):

1. **Discount trinkets stay as they are.** A discount loses no offerings: a ritual going from 2 to 1 is one you can cast
   twice. A spam deck that falls short of the line lacks recurring offerings, which is the thing to add. One rule
   instead: **a ritual is never entirely free.** Any one offering may drop to 0, but if every offering a ritual costs
   would, the one it costs most of stays at 1 (built: `Ritual.GetCost`).
2. **Acolytes go in the general pool** as fuel; a god's unique cards wait for its defeat (§8).
3. **§17 is approved** (the third pass: Doomed and its sources, the Crop and Bone pieces, Artemis Minor reworked, Pan's
   rituals, Knisa, the pool cuts and the run list).
4. **A trigger works once, five times or without limit** (five since 24 Dec, was three). No caps of 2 or 4: players shouldn't have to remember which
   number a card uses. Caps read "(5x per turn)"; once reads "the first time each turn". Sibyl, Penelope,
   Torchbearer (B45) and Dark of the Moon (R11) moved to 3. Caps on an amount ("up to 5 Scroll") aren't trigger counts.
5. **Acolytes and the "happen one more time" cards are rare;** all of them stay in (§8, §17.9).
6. **Hera's Vow keeps up to 5 of each offering** (R2).
7. **Paying life can cost a heartstring.** A life cost that would be lethal takes a heartstring, as any lethal damage
   does. Players may make that mistake: heartstrings are second chances.
8. **Pomegranate makes Doomed;** the Seed token is gone. **The Sieve (T5) is cut.** Ixion's Wheel stays (it moves one
   follower, the leftmost, to the right end).
9. **Identical effects read identically:** Triptolemus and the Crop Favour, Thanatos and the Bone Favour.

Open: none.

## 17. Third pass (18 Dec): Crop and Bone triggers, Doomed, Panic, and the run list

**Approved** (Stefan, 18 Dec): every item in this section.

Stefan's brief: fill the gaps where nothing makes Crop or Bone on a trigger, add content that summons **Doomed** on a
trigger, pitch a **Panic ritual**, and reach a full list of what a run with Hubris needs, cutting dead weight from the
reward and shop pools. The direction is combo and synergy: the offering events are the building blocks, and the player
explores what chains off them.

One idea runs through it: **new pieces listen to an event the player already knows** (a ritual, a spell, a death, a
life change, the start of the turn, a discard) **and answer with a body.** A Peltast is Crop now and a Bone later; a
Doomed is both at once. Two tokens carry most of the new content, so the player learns two things, not twenty.

### 17.1 What makes Crop and Bone on a trigger

New pieces in bold. Bone also comes from every kill on your turn; this table is what makes bodies or deaths on its own.

| When... | makes Crop (a body) | makes Bone (a death) |
|---|---|---|
| you use a ritual | Peltast Trumpet | **K10 Lekythos** |
| you cast a spell | (Atropos's Doomed) | **C36 Atropos** |
| a follower attacks | Agamemnon | kills; Ares Major |
| a follower is damaged | Menelaus | |
| one of yours dies | Trojan Horse, Corridor (their own death); **C35 Adonis** (any) | it is the death |
| you lose life | **C37 Cadmus** | |
| your opponent loses life | | **C38 Moros** |
| the start of your turn | the Hearth (B35, Crop); **K11 Amalthea's Horn** | **B25 Asphodel Meadows** (rework) |
| you discard | Penelope (C32) | Dark of the Moon (R11) |
| a follower enters | | none, on purpose: a Doomed enters, so "enters → Doomed" would loop |

### 17.2 Doomed (Stefan's token)

| Token | Type | Gold | Atk/HP | Text |
|---|---|---|---|---|
| **Doomed** | Mortal | 0 | 0/0 | Dies as it enters |

- **What one Doomed does:** it enters (1 Crop, and On Enter and "when a follower enters" effects) and dies (1 Bone on
  your turn, and every death effect). It needs a free place in the row, but doesn't keep it.
- **What it works with** (existing): Triptolemus and Thanatos (one more of each); Demeter Major (each Doomed is a life
  and a card); Sphinx, Cassandra and the Oracle of Delphi when it enters beside them; Charon, Melpomene, Keres and
  Erinyes when it dies beside them. Summons enter at the **right end of the row**, so who stands there is a choice.
- **A trap worth knowing:** Hades Minor and Major copy the last follower that died. After a Doomed, that's a Doomed.
- **Brakes:** every source that makes Doomed on a trigger has a per-turn cap; a full row stops it; Doomed made on the
  enemy's turn make them the Bone, so every source fires on your turn.
- **It has to read.** A 0/0 that vanishes looks like a bug. It needs its own short death: a shade that crumbles into a
  Bone mote. Done well, a turn of Doomed is one of the run's best clips.

Sources:

| ID | Name | Kind | Text | Job |
|---|---|---|---|---|
| K10 | **Lekythos** *(the oil flask left at graves)* | Trinket | When you use a ritual, summon a Doomed (5x per turn) | Peltast Trumpet's Bone twin, for the ritual deck. Capped because a Doomed doesn't fill the row (below) |
| C36 | **Atropos** *(the Fate who cuts the thread)* | Divine, 2 Gold, 1/4 | When you cast a spell, summon a Doomed (5x per turn) | Scroll into Crop and Bone |
| C38 | **Moros** *(Doom itself, son of Night)* | Divine, 2 Gold, 1/4 | When your opponent loses life on your turn, summon a Doomed (5x per turn) | Blood into Bone, a crossing nothing made before. Attacks, Hera Major, Acolyte of Aphrodite |
| C39 | **Polyandrion** *(the common grave of the war dead)* | Spell, 1 Gold | Summon 3 Doomed | Dragon Teeth's twin: three Crop, three Bone, three deaths |
| B25 | Hades: **Asphodel Meadows** *(replaces Asphodel, "revived followers have Sprint")* | Blessing | *(reworked again 24 Dec: when an enemy follower dies, summon a Doomed, 5x each turn)* | Kills pay twice |

### 17.3 Crop pieces

| ID | Name | Kind | Text | Job |
|---|---|---|---|---|
| C35 | **Adonis** *(killed, mourned, back every spring)* | Mortal, 2 Gold, 1/3 | When another of your followers dies on your turn, summon a 1/1 Peltast (5x per turn) | Bone into Crop as a body. Each Doomed leaves a Peltast behind |
| C37 | **Cadmus** *(sowed the dragon's teeth)* | Mortal, 2 Gold, 1/4 | When you lose life on your turn, summon an Ekdromos (5x per turn) | Blood into Crop: the life-cost cards make bodies. A second way out of Blood |
| K11 | **Amalthea's Horn** *(the cornucopia)* | Trinket | At the start of your turn, summon a 1/1 Peltast | Steady Crop and a body to spend; Eosphorus makes two |

### 17.4 The third recurring sacrifice: Artemis Minor, reworked

Stefan has Hephaestus's and Dionysus's rituals and wants one more. Artemis has the myth for it: at Aulis Agamemnon
sacrificed Iphigenia to her, and in the oldest version she put a deer on the altar in the girl's place.

| ID | Ritual | Cost | Text | Job |
|---|---|---|---|---|
| R12 | **Artemis Minor: The Hind at Aulis** *(replaces Loose the Hounds)* | Bl1 Bo1 Cr1 | Sacrifice a follower, then summon a 1/1 Hound (Beast, Sprint) in its place | A sacrifice outlet you can use every turn: Bone, death and sacrifice payoffs (Poseidon Major, Medea's Potion, Tunic of Nessus, the Endless Krater), and a body back in the same place (Crop, an attack now). Hounds feed Mistress of Beasts (R13). Cheap enough for the ritual deck |

### 17.5 Panic: Pan's rituals

Pan as a ritual god, sharing Dionysus's offerings (Blood and Crop): he's in Dionysus's train, as the Muse shares
Hermes's Scroll. Each Panic is a 0-Gold spell (Scroll) that makes an attack (On Attack effects, kills, face Blood), so
Pan feeds the attack deck and the spell deck at once.

| ID | Ritual | Cost | Text | Job |
|---|---|---|---|---|
| R14 | **Pan Minor: The Syrinx** | Bl1 Cr1 | Gain a Panic | Cheap and repeatable: a ritual trigger and a spell together |
| R15 | **Pan Major: Panic Fear** *(panikon deima)* | Bl3 Cr3 | Lasting: when a Follower dies while attacking, gain a Panic *(29 Dec, Stefan; was two Panics at the start of your turn)* | The attack deck's engine |

- **Rival: Apollo.** Pan challenged him at music and lost; Midas disagreed with the verdict and got ass's ears.
- **Blessings:** B47 **Panic in the Ranks** (Standing rite: your Pan ritual starts every fight already cast) and B48
  **Echo of the Pipes** (Rule: your On Attack effects happen one more time; Agamemnon, Sarpedon, the Golden Hind,
  Odysseus and Pan become two each, the same family as Eosphorus).
- **Acolyte:** A18 **Acolyte of Pan**: On Enter and On Death: add a Panic to your hand.
- **Lighter option:** only R14, or R15 as Dionysus Major if the Bacchanal (R5) moves to another god.
- **Pan the card:** if R15 ships, keep his current text; the W5 rework would repeat what R15 does.

### 17.6 Ritual triggers

The ritual deck (cheap rituals, discount trinkets, ritual triggers) has Peltast Trumpet, Golden Fleece Tuft, Lyre of
Apollo, Vial of Ambrosia and Kernos (K5). Two more, so it can lean on Bone and Blood too:

| ID | Trinket | Text |
|---|---|---|
| K10 | Lekythos | (above) When you use a ritual, summon a Doomed (5x per turn) |
| K12 | **Knisa** *(the savour of the burnt offering, the gods' share)* | When you use a ritual, deal 1 damage to a random enemy |

### 17.7 Loops and brakes for this pass

| Loop | Brake |
|---|---|
| Lekythos + Hestia Minor with a Sickle (costs 1; each Doomed makes 1 Crop) | Lekythos's cap (5x per turn). Without it this runs forever: a Doomed never fills the row |
| Lekythos + Triptolemus + any 2-Crop ritual | The same cap |
| Hades Minor on a Doomed + any two of Funeral Amphora (stacks), Thanatos, Bone Favour (3 Bone paid for by the Doomed it brings back) | None, on purpose: it's endless, but hard to assemble (Stefan, 2026-12-23) |
| Moros + Erinyes (opponent loses life → Doomed dies → Erinyes hits → ...) | Moros's cap (5x per turn) |
| Adonis + Doomed sources (death → Peltast) | Adonis's cap (5x per turn); Peltasts fill the row |
| Peltast Trumpet + Triptolemus + Hestia Minor | The row (8), as before |

### 17.8 Pool cuts

Not a judgement of strength. A card leaves the **player's** pools (rewards and shop) when it makes nothing beyond the
baseline, sets off nothing, is set off by nothing, and isn't cheap fuel. These stay in enemy decks and in the Library as
enemy cards, as Phalangite did.

| Card | Why |
|---|---|
| Cyclops | a 3/4 with a drawback |
| Hector | a big wall: better in an enemy's hands |
| Nemean Lion | the same |
| Minotaur | heals itself; touches nothing else |
| Hydra | heals and grows itself; touches nothing else |
| Rat | shrinks what it hits; filler defence |
| Nereid | reacts to spells, but only to grow its own health |
| Podalirius | moves health between followers; no link to an offering |

Kept, though they look weak: **Reverie, Stygian Pact, Lasting Gift, Price of Renewal** are the healing half of the
life-cost plan (spend life now, heal it back under the cap). **Wild Mares, Ekdromos, Toxotes**: cheap bodies are fuel.
Every enemy keeps at least four rewards after the cuts.

Homes for the new cards (rewards, and so the shop): Atropos in Delphi's, Moros and Polyandrion in Troy's, Adonis in the
Bacchanalia's, Cadmus in the Labyrinth's. Lekythos, Amalthea's Horn and Knisa join the trinket pool. Acolytes go in the
general pool (§16).

### 17.9 The run list

Everything a run with Hubris needs. **Bold** is new in this pass; the rest are earlier pitches or approved items.

**Systems**

1. The reward after a god fight: relents, favour, blessing pick, anathema pick (§3).
2. Favours F1–F4.
3. Blessings: two or three for every god a player can feed, which is every god with a ritual in the temples (15) plus
   any new god that ships (Pan, Artemis, Prometheus, Hecate).
4. Anathemas: six to start (T1, T3, T4, T8, T9, T10).
5. A beaten god's unique cards join the shop (Zeus's pool, §3).
6. The AI values multipliers, timing doublers, Acolytes and the Pithos as kill targets.
7. Run-save fields for any new run state (additive, no version bump).
8. **Rarity** (new, 18 Dec; Acolytes rarer still since 29 Dec, see below): card rewards and the shop weight cards, so some turn up less often. Rare: every Acolyte
   the four "happen one more time" cards (Eosphorus, Hesperus, Persephone, Eileithyia), and Erinyes (Stefan, 29 Dec).
   There are only these two tiers, common and rare. A rare card is a third as likely (`IRareCard`, `HubrisSettings.RareCardWeight`)
   in card rewards, the Archiereus's, the shop and the starting devotions. Players aren't shown it, and it only applies while
   Hubris is on.
   Erinyes also waits for act 2 (Stefan, 29 Dec): no starting devotion, act 1 fight or act 1 shop has her
   (`ProgressionHandler.ActTwoCardTypes`; act 2 starts at floor `Acts.FirstActTwoFloor`), and she fires 5x per turn at most.

**Content**

| Kind | Items |
|---|---|
| Tokens | **Doomed**; Hound; Herald, Peltast, Satyr and Sheep already exist |
| Multipliers and timing | C10–C12; C30, C31, C33, C34 |
| Life as a cost | C1–C6, C8, C29 (C7 from his event) |
| Pop-off | C14–C17; **C39 Polyandrion**; C25 Pomegranate now makes Doomed |
| Crop and Bone engines | **C35 Adonis, C36 Atropos, C37 Cadmus, C38 Moros** |
| Discard | C23, C32 |
| Holding and banking | C24–C26, C27 |
| Acolytes | A1–A17 for the gods that ship; **A18 Pan** |
| Rituals | R1–R6, R9–R11, **R12 (reworked)**, R13, **R14, R15** |
| Trinkets | K1–K3, K5, K7; **K10 Lekythos, K11 Amalthea's Horn, K12 Knisa** |
| Blessings | B1–B46 with **B25 reworked**; **B47, B48** |
| Reworks and cuts | W5 (Scylla, Echidna); **§17.8** |

**Suggested order: one playable slice first.** Systems 1–5 and 8; blessings for the five starter gods; Doomed with Lekythos,
Atropos and Polyandrion; the three multipliers; the starter gods' Acolytes (A1, A3, A9, A11, A12); Pan Minor; the cuts.
A Hecatomb fed by a god whose blessings aren't built yet offers Zeus's instead.
That's a run where Crop, Bone, Blood and Scroll can each build toward a Hecatomb. The
rest follows by god.

### 17.10 Built: the first slice (cards and pools, 18 Dec)

**Built** (playable, borrowed art; only in runs with Hubris on): Doomed; C10 Triptolemus, C11 Thamyris, C12 Thanatos;
C36 Atropos; C39 Polyandrion; K10 Lekythos; A1 Zeus, A3 Aphrodite, A9 Hades, A11 Hermes and A12 Hestia's Acolytes;
R14 Pan Minor; the §17.8 cuts; rarity (system 8). Systems 1–5 and 7 are built too: beating a god shows "{God} relents", then
one favour (one of the fed ritual's offerings), a pick of up to three of the fed god's blessings and a pick of one of
two anathemas, on the trinket reward screen in stages; F1–F4; the blessings in §5; the six anathemas in §6; beaten
gods' cards (Zeus's seven, not his Acolyte) join the shop; beaten gods are saved (`hubrisBeatenGods`).

Calls made while building (Stefan was away; each is easy to change):
- **Everything waits for Hubris.** The cuts, the new cards' homes, the Acolytes and rarity apply only while Hubris is
  on (editor and dev-build runs). Release builds offer exactly what they did. To ship them, tick
  `HubrisSettings.InReleaseBuilds`.
- **Homes for the multipliers** (the page gave none): Thamyris at Delphi (the Muses' bard; Scroll), Triptolemus at the
  Bacchanalia (Demeter's prince; Crop), Thanatos at the Throne (Bone; since 29 Dec at the Trials and in Tartarus, as bosses give no cards). Atropos and Polyandrion are where §17.8 put them.
- **The general pool** is every fight's card rewards plus the shop: the five built Acolytes join each fight's choices,
  weighted down as rare. Rarity uses one weight, `HubrisSettings.RareCardWeight` (1/3), in the inspector. With all
  eighteen Acolytes built that made about 4 in 10 cards offered an Acolyte, so together they are held down:
  one card reward in three holds one (`HubrisSettings.AcolyteRewardChance`), and at most 5% of the shop's cards are
  Acolytes (`AcolyteChance`). The Archiereus's reward always holds one or two (`CardRewardOffers`).
- **A multiplier counts the follower that brings it in**: Triptolemus entering makes 2 Crop. It's in the row when
  its own Crop is made, and the text ("Followers that enter a row") covers it.
- Pan Minor and Pan Major joined the temples on 24 Dec (§17.13).
- **The AI** values a multiplier in a row at +3 (it protects its own and goes for yours). Acolytes get no extra
  value: the AI's search already plays out their death triggers.
- **Doomed dies with the ordinary death animation.** The pitch's own short death moment is still to do.
- **The cut cards still count as "Yours" in the Library**, because release runs still offer them.

### 17.11 Built: life as a cost (24 Dec)

Stefan asked for the whole set except Prometheus, who came later with his event (§17.13). Hubris runs only, with their
own paintings. Rule checks pass and the setup was played. Commons, except the Acolyte. Homes (Claude's picks, easy to change in
`HubrisPools`; Cadmus's was already set in §17.8):

| Fight | Cards |
|---|---|
| Cyclops | C2 Machaira |
| Labyrinth | C37 Cadmus, C29 Blood Debt *(Athens's blood tribute to Minos)* |
| Hunt | C8 Hygieia *(beside Asclepius)* |
| Seaside Cliffs | C3 Nekyia *(the Odyssey's coast)* |
| Caves | C5 Strix |
| Trials | C1 Blood Oath, C4 Ichor |
| Bacchanalia | C6 Korybant |
| Every fight, rare | A2 Acolyte of Hera |

The test chamber's "Life as a cost" setup has them all.

### 17.12 Built: the discard set and Hecate (24 Dec)

Hubris runs only, with their own art. Rule checks pass and the setup was played. Reward homes and the rival are Claude's picks:

| Piece | Where |
|---|---|
| C23 Sibyl of Cumae | Delphi |
| C32 Penelope | Seaside Cliffs *(Ithaca's shore)* |
| A17 Acolyte of Hecate | Every fight, rare |
| R10 Hecate Minor, R11 Hecate Major | Temples |
| K1 Waters of Lethe, K2 Hecate's Torch, K3 Crossroads Offering | Trinket rewards and shops, once each |
| B45 Torchbearer, B46 Keys of Hades | Hecate's blessings: feed a Hecate ritual to a Hecatomb, then beat the god who comes |

- **Rival: Hades** (Hecate lit Persephone's way out of his house). No longer used: who comes is decided by what the ritual costs ([GodFights.md](GodFights.md) G1).
- **Keys of Hades** still counts as a discard for every other trigger. With a full row it's an ordinary discard and the
  turn's use is kept. It has no cost limit, so a 6 Gold follower is free: watch it.
- **Hecate Minor** counts the hand before discarding, so cards the Sibyl draws on the way are extra.
- Hecate has her own altar and invocation (§17.13).

The test chamber has a "Discarding" setup, and the Rituals row has the Hecate pair.

### 17.13 Built: everything else (24 Dec)

Stefan asked for all the remaining drafts. Every Hubris card, ritual, trinket, blessing and anathema on this page that has
art is now built, for Hubris runs only. `HubrisContentTests` has 60 rule checks for them; the rituals, companions,
anathemas, ripening cards and the Prometheus event were also played in the editor. **No full run has been played with
them, and the balance is untested.**

**Homes** (Claude's picks, in `HubrisPools`):

| Where | Cards |
|---|---|
| Delphi | Sibylline Leaves |
| Cyclops | Aged Wine |
| Labyrinth | Pithos |
| Hunt | Echo, Persephone |
| Seaside Cliffs | Hesperus |
| Caves | Eileithyia, Pomegranate |
| Trials | Eosphorus, Sealed Prophecy |
| Troy | Moros, Pyre of Patroclus, Apollo's Plague |
| Bacchanalia | Adonis |
| Every fight, rare | The other 11 Acolytes |
| Prometheus's event | Prometheus, instead of First Flame, while Hubris is on |

**Rulings:**

- **Rivals:** Pan's is Apollo, Artemis's is Hera, Prometheus's is Zeus.
- **The cap of 5** also covers the "when you use a ritual" trinkets (release build too) and the blessings that answer
  rituals. The Eagle of Zeus card has no cap.
- **Hephaestus Major** returns spells cast by either side (its text no longer says so, 29 Dec).
- **Asphodel Meadows** answers enemy deaths on either turn.
- **Hera Minor and Dionysus Major** don't stack with themselves. "One more time" effects do.
- **Persephone** doesn't repeat her own death.
- **Athena Minor:** a protected follower can still be sacrificed.
- **The Milky Way:** the second gain does nothing at full life.
- **False Thunder** hurts once per spell. **Low Tide** breaks ties at random. **The Hanging Rock** takes the left of two
  middles. **Spoils of War** also pays on the enemy's turn.
- **The Golden Touch** replaces the card for that fight only.
- **Watch:** Fennel Stalk with Aphrodite's Girdle chains until your life is full. Keys of Hades has no cost limit.

### 17.14 Scaling cards in every fight (29 Dec)

Stefan's rule: every fight in both acts can offer at least one scaling card, and each scaling card is offered by at least
one fight. What counts as scaling: [StartingDevotions.md](StartingDevotions.md). The homes are the agent's picks. **New** ones:

| Fight | Card | Why there |
|---|---|---|
| Cyclops | Asclepius | Apollo killed the Cyclopes to avenge him. A Price of Reprisal on his neighbour sets him off |
| Trials | Charon, Thanatos\* | Heracles crossed Charon's river for his last labour, and wrestled Death for Alcestis |
| Troy | Calchas | The Greeks' seer there, among heroes who kill |
| Calydon | Adonis\* | A boar killed him |
| Colchis | Cadmus\* | The teeth sown there are the rest of his dragon's |
| Aeaea | Penelope\* | In the lost end of the Odyssey, Circe makes her immortal there |
| Tartarus | Thanatos\* | Sisyphus is there for chaining him |
| Furies | Erinyes | She is one, and she's in their deck |
| House of Sleep | Moros\* | Doom is Sleep's brother |
| Elysium | Calchas | The seer of the heroes who rest there |
| River of Fire | Erinyes | It carries those who killed their kin |
| River of Fire | Charon | The ferryman of the underworld's rivers, paid as Cinder Shades burn out beside him |
| Hundred-Handers | Atropos\* | Their rewards are mostly spells, which set her off |

\* Hubris runs only. With Hubris off, nine fights still offer none: Bacchanalia, Seaside Cliffs, Delphi, Calydon, Colchis,
Aeaea, Tartarus, House of Sleep and Hundred-Handers. Bosses give no cards, so the Throne is no longer anyone's home.

Erinyes is rare, and since 29 Dec not in act 1 at all (Stefan), so the Cyclops offers Asclepius alone. With a Price Of card
in every fight as well (Stefan), a scaling card is in about 61% of the Cyclops's rewards, 64% of the River of Fire's, 47% of
Troy's, and at least 42% anywhere (Elysium); a Price Of card is in 26% (Troy) to 64% (Furies).

Before she was made rare: simulated card rewards and shops (6,000 to 20,000 runs, devotions left out), scaling cards seen: act 1 of the full game 3.3 to
4.6, act 2 2.6 to 4.5, the demo 4.0 to 5.1. Fights whose offer holds none: about 60 to 70% before, about 40% now.
