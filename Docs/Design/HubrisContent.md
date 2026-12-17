# Hubris content: a first pass (December 2026)

Content for one full run with Hubris in it: Zeus's god fight, blessings for every god with a ritual, the offering
favours, Tartarus curses, and the cards, rituals and trinkets that let every offering reach a Hecatomb. Everything here
is **Pitch** unless it says otherwise. Every item has an ID: answer by ID ("yes B2, no T6, B16 but cheaper") and I'll
update the page.

Read with [Hubris.md](../Hubris.md) (the rules) and [Audit.md](Audit.md) (why: section 9 says only Blood reaches big
turns today; section 10 has the rules of thumb every item below was checked against).

## Contents

1. [What this content is for](#1-what-this-content-is-for)
2. [Zeus, the first god](#2-zeus-the-first-god) (Z)
3. [The reward after a god fight](#3-the-reward-after-a-god-fight)
4. [Favours](#4-favours) (F)
5. [Blessings](#5-blessings) (B)
6. [Curses: the punishments of Tartarus](#6-curses-the-punishments-of-tartarus) (T)
7. [New rituals](#7-new-rituals) (R)
8. [New cards](#8-new-cards) (C)
9. [New trinkets](#9-new-trinkets) (K)
10. [Reworks for content without a home](#10-reworks-for-content-without-a-home) (W)
11. [Open design space in combat](#11-open-design-space-in-combat) (S)
12. [Can every offering reach the line?](#12-can-every-offering-reach-the-line)
13. [Loops and their brakes](#13-loops-and-their-brakes)
14. [What to build first](#14-what-to-build-first)
15. [Concerns and open questions](#15-concerns-and-open-questions)

## 1. What this content is for

The hook is the combo turn: chain cards and rituals until a god notices. Today only Blood can chain that far (Audit
§9), because Crop, Scroll and Bone make one offering per action and Blood makes as much as the number is big. So most
of this page does one of five jobs:

1. **Multiply** the count-based offerings (two Crop per body, two Scroll per spell, two Bone per death), so a wide,
   spell or death deck can reach the line too.
2. **Bank** across turns, so a player can set up on one turn and go off on the next: cards that grow while held,
   offerings that keep, health spent now and healed back later.
3. **Convert** one offering into another, so any engine can feed any altar.
4. **Amplify** a single turn (the Bacchanal doubles everything for the rest of the turn): the button you press when
   you've decided this is the turn.
5. **Punish and reward the crossing** (the god, the blessing, the curse) so that a Hecatomb changes the run.

Four patterns run through the blessings and are worth naming, because they keep the pool readable:

| Pattern | What it does | Why |
|---|---|---|
| **Tithe** | the god you fed now pays you in another offering | After a Hecatomb the fed god is sated (no longer counts toward the line). A tithe turns its altar into fuel for your other altar, which is the next Hecatomb's outlet (Hubris.md, sated gods). |
| **Standing rite** | a lasting ritual starts every fight already cast | Saves the setup turn, so the engine runs from turn one. Only for gods whose ritual lasts. |
| **Companion** | the god's sacred animal (or object) joins your row at the start of every fight | Visible, memorable, screenshot material: your run has an eagle in it. |
| **Rule** | a small change to how something works | The run-defining ones. |

What blessings never do: **discount**. Hubris counts what was paid, so a discount lowers the count (Audit §9: the Wide
deck with Demeter's Sickle cast Hestia 17 times a fight and never got near a line). A blessing should make more, not
cost less.

## 2. Zeus, the first god

For the one-run slice, **Zeus answers every Hecatomb** (see question 1 in §15). He is the right first god: he's the
one the myths have punishing hubris (Salmoneus, Prometheus, Ixion, Tantalus, Phaethon, Bellerophon), he comes down from
above, and the thunderbolt is the most readable act in Greek myth.

### Z0. His rule: the Tallest Tree

> *You see how the god strikes the tallest trees and the highest houses with his bolts: he loves to cut down whatever
> stands out.* (Herodotus, *Histories* 7.10, paraphrased: the classical text on why gods punish pride.)

**At the start of Zeus's turn, his bolt strikes your follower with the highest attack for 5 damage** (ties: the one
that entered last; if you have no followers, it strikes you). All through your turn a storm cloud hangs over the
follower it will hit, and moves when attacks change.

- It's a **divine intent** in its simplest form: one rule, always visible, so the rest of your turn is a puzzle with full
  information (Hubris.md proposes intents for every god).
- It answers the deck that just crossed the line: engines grow tall followers. It doesn't wipe the board (pillar 4).
- Counterplay: keep attacks level (wide decks shrug it off), sacrifice the marked follower for value before he can,
  protect it (Pallas's Shield, R3), or raise a decoy.
- The footage: a cloud over your best follower, and you can see the player deciding what to do about it.

### Z1. His arrival

**The storm cloud gathers as soon as the Ire begins**, over your proudest follower, so the rest of the crossing turn
is the window to answer the first bolt (the spec's proposal to show the god's entrance during the Ire). If the player
ends the turn by killing the enemy, they've already had that window.

Then Zeus descends (the strike, sweep and reveal the prototype already has), with **Nike** and an **Eagle of Zeus**.
No damage on arrival: the first bolt falls at the start of his first turn, on the follower the cloud marked.

Scaling: 30 health, +10 per earlier Hecatomb (the prototype's settings), and the bolt deals 1 more per earlier
Hecatomb. 5 Gold a turn. His altars are Zeus Minor (1/1 copy) and Zeus Major (4 damage), the player's own tools in a
god's hands: his deck makes all four offerings, so he casts them.

### Z2. His deck (16 cards)

God-only cards unless marked. All of them want to be played now, because the AI plays everything it can (Audit §8,
rule 5); only Arges cares about position.

| ID | Card | Type | Gold | Atk/HP | Text | Copies |
|---|---|---|---|---|---|---|
| Z2a | Eagle of Zeus | Beast | 2 | 2/2 | Archer. Sprint | 3 |
| Z2b | Kouretes | Mortal | 1 | 1/3 | Taunt *(they clashed their shields so Cronus wouldn't hear the infant Zeus)* | 2 |
| Z2c | Ganymede | Mortal | 1 | 1/2 | At the start of your turn, gain 3 life *(Blood for Zeus)* | 1 |
| Z2d | Nike | Divine | 2 | 2/3 | Your other followers have +1 attack | 1 |
| Z2e | Brontes | Monster | 3 | 3/5 | Low Vision. At the end of your turn, add a Thunderbolt to your hand | 1 |
| Z2f | Steropes | Monster | 3 | 3/5 | Low Vision. When you cast a spell, deal 1 damage to your opponent's follower with the highest attack | 1 |
| Z2g | Arges | Monster | 3 | 2/6 | Low Vision. Adjacent followers have +1 Shield | 1 |
| Z2h | The White Bull | Beast | 3 | 4/4 | Sprint. On Death: summon an Eagle of Zeus *(Zeus in disguise; Europa)* | 1 |
| Z2i | Thunderclap | Spell | 1 | | Deal 2 damage to each enemy follower with 3 or more attack | 2 |
| Z2j | Amalthea's Aegis | Spell | 1 | | Give a follower +2 Shield | 2 |
| Z2k | Lightning *(existing)* | Spell | 2 | | Deal 2 damage to all enemies | 1 |
| Z2l | Thunderbolt *(token from Brontes)* | Spell | 0 | | Deal 4 damage to your opponent's follower with the highest attack (or to them, if they have none) | |

- **The three Cyclopes forged Zeus's thunderbolt** (Brontes "Thunder", Steropes "Lightning", Arges "Bright"). In the
  fight they're a target-priority puzzle: Brontes makes bolts, Steropes aims more at your tallest, Arges shields them.
- **Zeus Minor copying Brontes** gives him a second forge. That's the moment the player sees their own ritual used
  against them.
- **Tune it with DuelSim** against the archetype decks, starting from a typical post-Hecatomb board. The limit is pillar
  4: about two of your followers lost per Zeus turn, not the board. If it's too much, the bolt drops to 4 first.

### Prototype status (17 Dec): built and simulated

Z0–Z2 are built and playable (`Assets/Scripts/Hubris/Zeus*.cs`; how to switch and test it is in `../Hubris.md`, *The
prototype*). Every card works in the editor with no errors over three Zeus turns. Where the build differs from the
pitch above, each is a prototype choice for Stefan to keep or change:

- **Ties go to the rightmost follower**, not the one that entered last: the cloud shows the target either way, and
  "rightmost" can be read off the board.
- **Nike gives "Start of your turn: your other followers gain +1 attack"**, not a standing aura (the engine has no
  attack aura yet, and a threat that grows each turn gives the player a clear "kill Nike first" target).
- **Nike only comes with him, not in his deck too** (a third Kouretes takes the deck slot). With two Nikes, his Eagles
  were at 5–6 attack by his third turn in the editor test, and the board was gone.
- **Placeholder paintings** are borrowed from existing cards (Stymphalian Bird for the Eagle, Cyclops for the three
  Cyclopes, Atalanta for Nike, Minotaur for the Bull...): no new art while prototyping.
- **The storm cloud** is a first pass in the Ink strokes, darkened, with gold glints whose real light flickers on the
  marked card. It reads as "something hangs over this card"; it doesn't yet read as a storm. It needs an art pass
  once the fight is kept.

**What DuelSim says** (`Claude/Design/Sim/07_zeus`, `08_zeus_50hp`; the six archetype decks from Audit §9 at fight 7,
25 health; 10 fights each, so treat the gaps as rough):

| Deck | vs Zeus | vs Zeus, no rule | vs Zeus at 50 health | Turns to win (30 / 50 health) |
|---|---|---|---|---|
| Sacrifice (crosses 50) | 100% | 100% | 90% | 4.4 / 5.8 |
| Engine (crosses 25) | 100% | 100% | 100% | 2.9 / 3.8 |
| Spells | 70% | 90% | 30% | 4.6 / 6.0 |
| Aggro | 90% | 70% | | 3.7 |
| Wide | 30% | 70% | | 6.2 |
| Old Ones | 0% | 30% | | 3.8 (losses) |

- **The decks that summon him beat him easily.** Sacrifice and Engine won every fight at 30 health, Engine in three
  turns, and both finished at full health: his whole offence never reached them.
- **The Tallest Tree punishes the wrong decks.** It barely touches loop decks (their followers are fodder anyway) and
  costs the decks that never cross: Wide drops from 70% to 30%, Old Ones from 30% to 0%.
- **More health doesn't fix it.** At 50, Engine still wins every fight at full health, a turn later; the middling Spells
  deck drops to 30%. Health only makes the fight longer.
- **Limits:** DuelSim starts both sides fresh, with the player going first. In the game Zeus arrives into the board
  the player just built and acts first, so the real fight is easier still for the engine decks, and the first bolt
  lands on a real target.

**So Zeus needs a rule aimed at engines, not more health** (Audit §9 said the same: "a wrath or a rival that taxes
ritual uses"). Three options, simplest first:
1. **Zeus hears every prayer** *(my pick)*: each ritual you use in his fight adds 1 to his next bolt. It answers loops
   directly, it is the Hubris idea again in the fight itself (the more you pray, the harder he strikes), and the cloud
   can grow with each prayer. Easy to read: one number on the cloud.
2. **The bolt hits your altar too:** the ritual you used most last turn costs 1 more next turn. Precise, but less
   visible, and it adds a second kind of target.
3. **He strikes the tallest and you:** the bolt also hits the player for its damage. Simple, but loop decks heal it
   back (health is Blood for them), so it may feed the engine it should stop.

The Tallest Tree itself is still worth keeping: it's readable, the cloud is the most shareable piece, and it makes the
first turn after a crossing a puzzle. It just can't be his only answer.

### Second pass (17 Dec): the gathering storm (Stefan's changes)

- **His storm gathers**, Twist of Fate style: every second turn of his he plays **The Storm Gathers** (his own Twist of
  Fate card), which grants a **Gathering Storm** buff: the Tallest Tree throws one more bolt. Bolts strike different
  followers, most attack first; a bolt with no follower left strikes the player (all such bolts land together). So
  it's 1 bolt on his turns 1–2, 2 on turns 3–4, 3 on 5–6...
- **One cloud per bolt**, and no cloud until he has arrived (during the Ire it read as a mystery). His first bolt
  comes from his portrait as he arrives; from then on the clouds gather on your turn over each target.
- **He comes down with Eagle, Nike, Eagle and two Lightning in hand**, which he casts on his first turn (2 damage to
  every enemy, twice).

**DuelSim** (`Claude/Design/Sim/09_zeus_storm`, `10_zeus_nostorm`; same six decks, seed and fight counts as `07_zeus`,
player win rates; 10 fights each, so a gap under ~25 points may be noise):

| Deck | First Zeus (07) | New start, no storm (10) | New start + storm (09) | Turns (09) | Health left when winning (09) |
|---|---|---|---|---|---|
| Sacrifice | 100% | 90% | 90% | 3.3 | 25 / 25 |
| Engine | 100% | 100% | 70% | 3.3 | 24 / 25 |
| Spells | 70% | 80% | 40% | 4.5 | 20 / 25 |
| Aggro | 90% | 30% | 50% | 3.9 | 6 / 25 |
| Wide | 30% | 30% | 30% | 3.3 | 15 / 25 |
| Old Ones | 0% | 10% | 0% | 3.6 | |

- **The storm is what reaches engines.** Engine goes from 100% to 70% only once the storm is on; Spells from 80% to
  40%. Decks with few followers take the spare bolts in the face.
- **The two Lightnings are what reach wide boards.** Aggro drops from 90% to 30–50% with the new start: 4 damage to
  every follower clears its small creatures.
- **The fastest Hecatomb deck still walks through.** Sacrifice wins 90% in about three turns at full health. The
  second bolt only arrives on his third turn, and most of its wins are over by then.
- **Limits are as before:** both sides start fresh with the player first; in a run he lands on the board the player
  just built and acts first.

**Open choices for Stefan:**
1. **Gather sooner** (his first Storm Gathers on his turn 1, so 2 bolts from turn 2). The simplest way to reach the
   three-turn decks, if they should be reached.
2. **Prayers feed the storm** (each ritual you use in his fight adds 1 to the next bolt's damage, or a bolt every N
   uses). Aims at Sacrifice and Engine directly and keeps the Hubris theme inside the fight.
3. **Keep the two Lightnings?** They answer wide boards well, but they land right after the player's best turn: a
   4-damage wipe plus a bolt can feel like punishment for the Hecatomb. Worth judging in play; one Lightning plus a
   follower is the softer version.
4. **Steropes fires on The Storm Gathers** (it's a spell), 1 damage extra every second turn. Harmless; say if it
  should only count cards from his hand.

### Z3. Other gods' rules (for later, one line each)

So the pattern is known before more gods are built. Each is one rule shown on your board.

| God | Rule |
|---|---|
| Hera | *Jealousy:* at the start of her turn, your follower with the most attack above its printed attack loses its buffs |
| Poseidon | *The Tide:* at the start of his turn, your follower with the lowest attack is drowned |
| Hades | *None Leave:* at the end of his turn, the last follower that died this fight rises on his side |
| Demeter | *Famine:* you make no Crop while she's here |
| Hermes | *Thief:* at the start of his turn, he copies the most expensive card in your hand |
| Apollo | *Plague Arrows:* at the start of his turn, 1 damage to each of your followers |
| Athena | *Strategy:* her followers take no damage from followers with less attack |
| Ares | *Bloodlust:* his followers attack twice the turn they enter |

## 3. The reward after a god fight

Decided (17 Dec): a random offering favour from the fed god's ritual, and a pick of one blessing from 2–3 drawn from
that god's pool. This page adds the curse:

1. **"Zeus relents."** The fight ends.
2. **Favour:** one of the fed god's offerings at random (F1–F4), shown and given.
3. **Blessing:** pick one of up to three from the fed god's pool (§5).
4. **Sentence:** the rival names two punishments of Tartarus; you choose one (§6). Choosing your own punishment is a
   good moment, and it means a curse is never a pure feel-bad after the hardest fight of the run.

The god's reward replaces the original enemy's card reward (the spec's lean).

**Naming clash:** the game already has a spell called **Blessing** (+2 attack; Melpomene makes free ones). If the god
reward is a *blessing*, the spell needs another player-facing name (the class can stay `Blessing`, so saves are safe).
Candidates: *Anointing*, *Strength of Heracles*, *Bless*. **Open.**

## 4. Favours

One per offering. Each stacks with itself. Named for the god who gave it ("Hestia's Favour").

| ID | Offering | Text |
|---|---|---|
| F1 | Crop | Followers entering a row on your turn make 1 more Crop |
| F2 | Scroll | Your spells make 1 more Scroll |
| F3 | Bone | Followers dying on your turn make 1 more Bone |
| F4 | Blood | Each change to a life total on your turn makes 1 more Blood |

This is the evener the audit asked for (rule 4): it doubles the count-based offerings, and adds only a little to Blood,
which already scales. Hestia always gives F1, Hades F3, Aphrodite F4, Hermes F2; Zeus can give any of the four.

## 5. Blessings

Two or three per god with a ritual. The reward shows up to three, so gods with two show both. Starter-bundle gods
(Zeus, Hestia, Aphrodite, Hades, Hermes) get three each: they're fed most often, because the first Hecatomb usually
comes from the starting ritual.

| ID | God | Blessing | Pattern | Text |
|---|---|---|---|---|
| B1 | Zeus | The Golden Scales | Rule | You may pay any offering a ritual is missing with 2 of another *(each 2 paid counts toward the line)* |
| B2 | Zeus | Aetos Dios | Companion | Each fight starts with Zeus's Eagle in your row: 2/2 Archer. Whenever you use a ritual, it gains +1 attack |
| B3 | Zeus | The Four Winds | Rule | The first time each turn you've made all four offerings, gain 1 of each |
| B4 | Hera | Queen of Heaven | Standing rite | Hera's ritual starts every fight already cast |
| B5 | Hera | The Milky Way | Rule | Healing you is doubled *(healing only counts below your maximum, so it doubles the Blood healing makes)* |
| B6 | Hera | Argus's Eyes | Tithe | Whenever your life changes on your turn, gain 1 Scroll |
| B7 | Athena | The Owl's Eyes | Rule | Spells that cost 0 Gold make 2 Scroll *(Athena's own ritual makes free spells)* |
| B8 | Athena | The Olive Branch | Rule | The first spell you cast each turn: add a copy of it to your hand that costs 0 Gold |
| B9 | Athena | Pallas's Counsel | Standing rite | Athena's ritual starts every fight already cast |
| B10 | Ares | Phobos and Deimos | Companion | Each fight starts with Fear and Terror in your row: two 2/1 followers with Sprint and "On Death: your opponent loses 2 life" |
| B11 | Ares | Spoils of War | Tithe | When one of your followers kills an enemy follower, gain 1 Gold |
| B12 | Ares | The War-Cry | Standing rite | Your Ares ritual starts every fight already cast |
| B13 | Aphrodite | Eros | Companion | When a follower runs away with another or switches sides, summon a 1/1 Eros (Archer) in your row |
| B14 | Aphrodite | Aphrodite's Girdle | Tithe | When an enemy follower runs away or switches sides, gain Blood equal to its attack |
| B15 | Aphrodite | The Golden Apple | Rule | At the start of your turn, the enemy follower with the highest attack attacks its neighbour *(deaths then are on your turn: your Bone)* |
| B16 | Apollo | Laurel of Delphi | Rule | Your "next turn" effects happen twice *(Apollo Minor, Oracle of Delphi, Cassandra, Hera's Vow, the Descent...)* |
| B17 | Apollo | The Pythia's Tripod | Rule | At the start of your turn, gain 1 Scroll for each card you kept in hand (up to 5) |
| B18 | Hermes | Caduceus | Rule | When you discard a card, gain 1 Scroll (the first 3 each turn) |
| B19 | Hermes | The Stolen Cattle | Rule | Cards Hermes copies for you cost 0 Gold |
| B20 | Hermes | Herald of the Gods | Tithe | When you use a Hermes ritual, add a Herald to your hand *(0 Gold: draw a card)* |
| B21 | Demeter | Eleusinian Mysteries | Tithe | When one of your followers dies on your turn, gain 1 Crop |
| B22 | Demeter | Triptolemus's Chariot | Rule | The first follower you play each turn is summoned twice (the copy is 1/1) |
| B23 | Demeter | The Two Goddesses | Standing rite | Your Demeter ritual starts every fight already cast |
| B24 | Hades | Charon's Obol | Tithe | When one of your followers dies on your turn, gain 1 Gold |
| B25 | Hades | Asphodel | Rule | Followers you bring back from the dead have Sprint |
| B26 | Hades | Lord of the Dead | Standing rite | Hades's Major starts every fight already cast *(strong: test first)* |
| B27 | Hephaestus | The Anvil | Rule | Spells you cast on your own followers make 2 Scroll |
| B28 | Hephaestus | Talos | Companion | Each fight starts with Talos in your row: 2/6 Object, Taunt. When you cast a spell on Talos, it gains +2 attack |
| B29 | Hephaestus | The Forge Fire | Standing rite | Hephaestus's ritual starts every fight already cast |
| B30 | Poseidon | The Trident | Tithe | Whenever a follower dies on your turn, your opponent loses 1 life *(Bone becomes Blood)* |
| B31 | Poseidon | Low Tide | Rule | At the start of your turn, the follower with the lowest attack on each side is drowned |
| B32 | Poseidon | Earth-Shaker | Standing rite | Poseidon's Major starts every fight already cast |
| B33 | Dionysus | The Endless Krater | Tithe | When you sacrifice a follower, gain 2 Crop |
| B34 | Dionysus | Thyrsus | Rule | When you sacrifice a follower, summon a 2/1 Satyr (the first 3 times each turn) |
| B35 | Hestia | The Hearth | Companion | Each fight starts with the Hearth in your row: 0/6 Object, Immobile. At the start of your turn, gain 1 Crop for each turn it has burned |
| B36 | Hestia | First Portion | Tithe | The first time each turn you use a ritual, gain 2 Crop *(Hestia was given the first portion of every sacrifice)* |
| B37 | Hestia | Hearth-Warmth | Rule | Hestia's ritual also gives +1/+1 to the target's neighbours |
| B38 | Muse | Calliope's Stylus | Rule | When you cast your fifth spell in a turn, draw 3 cards |
| B39 | Muse | Mnemosyne | Rule | Your hand refills to 7 |
| B40 | Old Ones | Gaia's Brood | Rule | Your followers that cost 5 or more Gold cost 2 less *(the one discount here: it's Gold, not offerings, so the count is safe; it pays off Typhon, Helios, Echidna, Scylla, Pan)* |
| B41 | Old Ones | Titan Blood | Rule | Monsters you play have +1/+1 and Sprint |

Notes:

- **Companions are the marketing pick.** A run with an eagle in it, or Fear and Terror at your side, is a run with an
  identity you can see in a screenshot. B2's eagle grows with every ritual, which makes it the scoreboard of your engine
  ("my eagle had 40 attack").
- **Standing rites** only work for lasting rituals. A god with two rituals gets it for whichever lasting one is on your
  altar.
- **B26 and B12 may be too strong.** Hades Major every turn from turn one, or every follower with Sprint (that's the Ares
  Minor trinket that makes Bacchanalia's pool 2 the run's biggest spike, Audit §7). Sim them before keeping them.
- New gods in §7 (Prometheus, Hecate) need blessings too; drafts are in their entries.

## 6. Curses: the punishments of Tartarus

The Tartarus sinners were mostly punished for hubris, which is exactly our theme: you overreached, a god came down, and
it sentences you. There are ten canonical ones, which is enough for the pool.

Rules for every curse (pillar 5 and the audit's rules of thumb):

- It **changes how you play**; it never makes rituals cost more and never punishes using rituals.
- It's **narrow**: some decks barely notice it.
- **Some deck can turn it into fuel.** "My curse became my engine" is a story players tell, and it keeps the curse
  inside the combo game instead of outside it.
- It can be **given in tribute** at a temple to be rid of it (the spec's proposal).

Curses stack: by the third Hecatomb you carry three, which is the difficulty the player chose.

| ID | Sinner | Punishment | Text | Who can use it | Counterplay |
|---|---|---|---|---|---|
| T1 | Sisyphus *(cheated death twice)* | The Boulder | A card in your deck: 2 Gold spell. Can't be discarded. Put it on top of your deck | It's a spell: Scroll, spell triggers (Nereid, Apollo Major, Orpheus) | Carry it (one hand slot fewer) or pay 2 Gold a turn to push it; it always comes back |
| T2 | Tantalus *(served his son to the gods)* | Out of Reach | At the start of your turn, the most expensive card in your hand can't be played or discarded this turn | Cheap decks barely notice | Keep your hand cheap |
| T3 | Ixion *(tried to seduce Hera)* | The Wheel | At the start of your turn, your row turns: your leftmost follower moves to the right end and takes 1 damage | Bone decks (1-health tokens die on your turn); you can use the move | Plan positions a turn ahead |
| T4 | Tityos *(a giant who attacked Leto)* | The Vultures | At the start of your turn, lose 2 life | Blood decks: 2 Blood a turn, and healing it back makes more | Heal; win fast |
| T5 | The Danaids *(killed their husbands)* | The Sieve | Your hand refills to 5, not 6 | Nobody: a tax on assembling combos | Draw cards |
| T6 | Salmoneus *(faked Zeus's thunder)* | False Thunder | When you damage your opponent with a spell, you take 1 damage | Blood decks (your life change is Blood too) | Hit with followers instead |
| T7 | Phlegyas *(burned Apollo's temple)* | The Hanging Rock | At the start of your turn, the follower in the middle of your row takes 2 damage | Put fodder in the middle (a Sheep: Gold and Bone) | Keep the middle for something sturdy; Pytho hates it |
| T8 | Ocnus *(his rope is eaten as fast as he plaits it)* | The Rope | At the end of your turn, discard a random card from your hand | Discard decks (Libations, Lethe, §8–9) | Empty your hand |
| T9 | The Aloadae *(piled Ossa on Pelion to storm Olympus)* | Ossa on Pelion | Your followers can't have more than 6 attack | Wide decks don't care | Go wide, not tall |
| T10 | Cronus *(swallowed his children)* | The Devoured | At the end of your turn, the last follower you played this turn is sacrificed | Sacrifice payoffs (Tunic of Nessus, Medea's Potion copies it back, Poseidon Major's Drown) | Play a token last |

Later, god-specific punishments (not Tartarus, but famous punishments of hubris), if rivals each want their own:

| ID | God | Sinner | Text |
|---|---|---|---|
| T11 | Athena | Arachne | At the start of your turn, a random follower of yours is webbed: it can't attack this turn |
| T12 | Apollo | Niobe | At the end of your turn, if you have 5 or more followers, your strongest is shot (sacrificed) |
| T13 | Demeter | Erysichthon | At the end of your turn, if you summoned no follower this turn, lose 4 life |
| T14 | Poseidon | Cassiopeia | Every fight starts with Cetus (a 3/5 sea monster) on the enemy's side |
| T15 | Hera | Echo | You can't cast the same spell twice in a turn |
| T16 | Dionysus | Midas | At the start of your turn, a random card in your hand turns to gold: it becomes "0 Gold: gain 1 Gold" |

## 7. New rituals

The gods with one ritual get a second, each built to set up or finish a combo turn. Two existing weak rituals are
reworked (Demeter's: 0.2 uses a fight and no measurable value in *02_rituals_f4*). Two new gods are proposed, each for a
reason.

| ID | Ritual | Cost | Text | Job |
|---|---|---|---|---|
| R1 | **Hestia Major: Kindle the Hearth** | Cr4 | Lasting: at the start of your turn, gain 1 Crop for each of your followers | The big Crop payoff the audit asked for; a bank that starts every turn with fuel |
| R2 | **Hera Minor: Hera's Vow** | Bl2 | Lose 3 life. At the start of your next turn, gain 6 life | A health battery: Blood now, Blood again next turn (the cap only lets the heal count below max) |
| R3 | **Athena Minor: Pallas's Shield** | Bl1 Sc2 | A follower can't be damaged or destroyed until your next turn | Protect what you're building (Pithos, a multiplier follower, Zeus's target) |
| R4 | **Hephaestus Minor: Forge a Tool** | Bo2 Sc1 | Add a random tool to your hand (Harpe of Perseus, Shield of Ajax, Talaria or Contraption). It costs 0 Gold | A battery in your hand: free spells you can hold for the big turn |
| R5 | **Dionysus Major: The Bacchanal** | Bl5 Cr5 | For the rest of this turn, every offering you make is doubled (Gold isn't an offering; doesn't stack) | **The go button.** You set up, you decide this is the turn, you press it |
| R6 | **Muse Major: Calliope's Epic** | Sc4 | Deal damage to your opponent equal to the number of spells you've cast this turn | A spell-count finisher; with it, put Muse Minor in the temple pool (it's in none today) |
| R7 | **Demeter Minor rework: The Descent** | Bo2 Cr2 | Sacrifice a follower. At the start of your next turn, summon it again with +2/+2 | Persephone: bury it now (Bone, sacrifice triggers), it returns stronger (Crop, On Enter again) |
| R8 | **Demeter Major rework: The Granary** | Cr3 | Keep your unspent Gold and Crop for your next turn | Store the harvest: a planned Hecatomb, and a home for the 5–6 Gold cards |
| R9 | **Prometheus Minor: Stolen Fire** *(new god)* | Cr1 Sc1 | Lose 2 life: add a First Flame to your hand *(0 Gold: deal 3 damage, restore 3 life)* | Blood, Scroll and reach. **Rival: Zeus.** Feeding Prometheus brings Zeus down, the oldest story of hubris there is |
| R10 | **Hecate Minor: Hecate's Supper** *(new god)* | Bo1 Sc1 | Discard your hand, then draw that many cards | The discard engine (§11). Suppers for Hecate were food left at crossroads: an offering thrown away |
| R11 | **Hecate Major: Dark of the Moon** *(new god)* | Bo3 Sc3 | Lasting: when you discard a card, gain 1 Bone (the first 4 each turn) | Discard as fuel |

Blessings for the new gods (drafts): Prometheus, *Fennel Stalk*: "When you gain life on your turn, deal 1 damage to a
random enemy." Hecate, *Torchbearer*: "When you discard a card, draw a card (the first 2 each turn)"; *Keys of Hades*:
"Followers you discard are summoned instead (the first each turn)."

R7 and R8 change shipping rituals, so they're yours to approve. The class names stay (`DemeterMinor`, `DemeterMajor`),
so saves keep working; only the effect changes.

## 8. New cards

Grouped by job. All Gold costs assume the flat 4 Gold a turn.

### Health as a cost (Blood, and healing it back)

The health cap made this family work: paying life makes Blood, and healing it back makes Blood again. The best healing
happens **at the start of your turn**: the enemy's attacks on their turn made room under the cap, and a start-of-turn
heal turns that room into your Blood. Being hit becomes setup.

| ID | Card | Type | Gold | Atk/HP | Text |
|---|---|---|---|---|---|
| C1 | Blood Oath | Spell | 0 | | Lose 2 life. Draw a card |
| C2 | Machaira *(the sacrificial knife)* | Spell | 0 | | Lose 2 life. Deal 3 damage to a follower |
| C3 | Nekyia *(Odysseus's blood-filled trench, where the shades came to drink)* | Spell | 1 | | Lose 3 life. Summon two Shades *(1/1, On Enter: draw a card)* |
| C4 | Ichor | Spell | 1 | | Lose 4 life. Give a follower +3/+3 |
| C5 | Strix | Monster | 1 | 2/2 | At the start of your turn, lose 1 life and this gains +1/+1 |
| C6 | Korybant | Mortal | 2 | 2/3 | Whenever you lose life on your turn, this gains +1 attack |
| C7 | Prometheus | Divine | 3 | 2/6 | At the start of your turn, lose 3 life. At the end of your turn, gain 3 life *(the eagle eats, the liver regrows: 3 Blood a turn at no net cost)* |
| C8 | Hygieia | Divine | 2 | 1/4 | At the start of your turn, gain 2 life |
| C9 | Nepenthe | Spell | 1 | | Gain back all the life you've lost this turn *(doubles a turn's self-damage Blood)* |

### Multipliers (two offerings per action)

The heart of making Hubris more than a Blood mechanic. They're the first thing the enemy should kill, so the AI must
value them (their `inherentValue`), and protecting them is part of the game (R3).

| ID | Card | Type | Gold | Atk/HP | Text |
|---|---|---|---|---|---|
| C10 | Triptolemus *(Demeter's prince who carried grain to the world)* | Mortal | 2 | 1/3 | Your followers make 2 Crop when they enter |
| C11 | Orpheus | Mortal | 2 | 1/3 | Your spells make 2 Scroll |
| C12 | Thanatos | Divine | 3 | 2/4 | Followers that die on your turn make 2 Bone |

### Pop-off pieces for Crop, Scroll and Bone

| ID | Card | Type | Gold | Text |
|---|---|---|---|---|
| C13 | Aeacus's Prayer *(Zeus turned ants into the Myrmidons)* | Spell | 1 | Summon a 1/1 Myrmidon for each follower you have |
| C14 | Sibylline Leaves | Spell | 1 | Add 3 Heralds to your hand *(0 Gold: draw a card)* |
| C15 | Echo | Spell | 0 | Add a copy of the last spell you cast this turn (not an Echo) to your hand. It costs 0 Gold |
| C16 | Apollo's Plague *(the arrows of Iliad book 1)* | Spell | 2 | Deal 1 damage to all followers. Repeat while any follower died |
| C17 | Pyre of Patroclus | Spell | 1 | Sacrifice all your followers with 2 or less attack. Draw a card for each |

### Discard: Libations

New keyword **Libation**: *when you discard this card, ...* Pouring wine out for the gods is throwing it away as an
offering, so the theme carries the rule. Every Libation card is fine to play and fine to pour out, which makes each one
a decision.

| ID | Card | Type | Gold | Atk/HP | Text |
|---|---|---|---|---|---|
| C18 | Kykeon *(the barley drink of the Eleusinian Mysteries)* | Spell | 1 | | Gain 4 life. Libation: gain 2 Crop |
| C19 | Burnt Offering *(Prometheus's trick: the gods got the bones)* | Spell | 0 | | Draw a card. Libation: gain 2 Bone |
| C20 | Votive Tablet | Spell | 1 | | Draw 2 cards. Libation: draw a card |
| C21 | Honey Cake *(the cake that put Cerberus to sleep)* | Spell | 1 | | An enemy follower can't attack on its next turn. Libation: draw a card |
| C22 | Restless Shade | Mortal | 1 | 2/1 | Libation: summon it |
| C23 | Sibyl of Cumae *(her prophecies were leaves the wind scattered)* | Mortal | 2 | 1/4 | When you discard a card, draw a card (the first 2 each turn) |

### Ripening: cards that grow while you hold them

New keyword **Ripens**: *gets better for each turn it stays in your hand.* The hand is already kept between turns; this
makes holding a plan, not a leftover.

| ID | Card | Type | Gold | Text |
|---|---|---|---|---|
| C24 | Aged Wine | Spell | 0 | Gain 1 Gold. Ripens: +1 Gold |
| C25 | Pomegranate | Spell | 0 | Summon a 0/1 Seed. Ripens: one more Seed |
| C26 | Sealed Prophecy | Spell | 1 | Draw a card. Ripens: +1 card |

### Banking and grudges

| ID | Card | Type | Gold | Atk/HP | Text |
|---|---|---|---|---|---|
| C27 | **Pithos** *(the storage jar; Pandora's "box" was one)* | Object | 2 | 0/4 | Immobile. At the end of your turn, it stores up to 6 of your unspent offerings. On Death: whoever's turn it is gains them |
| C28 | Nemesis | Divine | 2 | 1/4 | At the start of your turn, deal damage to your opponent equal to the life you lost on their turn (up to 5) |

The Pithos is my favourite card on this page. You can watch it fill with coloured offerings over two or three turns,
then break it yourself on the big turn (sacrifice: Bone too). But if the enemy breaks it on *their* turn, the offerings
are theirs. Setup, payoff and risk in one card.

## 9. New trinkets

| ID | Trinket | Text | Job |
|---|---|---|---|
| K1 | Waters of Lethe | When you discard a card, gain 1 Scroll (the first 3 each turn) | Discard as fuel |
| K2 | Hecate's Torch | When you discard a card, deal 1 damage to a random enemy (the first 3 each turn) | Discard as reach (face hits are Blood) |
| K3 | Crossroads Offering | For each card you discard this turn, gain 1 Gold next turn (up to 3) | Discard as banking |
| K4 | Thymiaterion *(incense burner)* | At the end of your turn, every 3 unspent offerings become 1 Gold next turn (up to 3) | Nothing wasted (77–90% of offerings go unspent with one altar, Audit §3) |
| K5 | Kernos *(a vessel with many cups, for many offerings at once)* | The first time each turn you use both your altars, gain 2 Gold | Rewards fuel altar + outlet altar |
| K6 | Treasury of Atreus | Unspent Gold carries over to your next turn (up to 3) | Gold banking as a trinket, if not as a base rule (Audit §5) |
| K7 | Castalian Spring | At the start of your turn, gain 3 life | Turns the enemy's damage into your Blood |
| K8 | **Shears of Atropos** | Once a run: cut one of your heartstrings to gain 5 of each offering this turn | A Hecatomb bought with a life. Rare (a Styx unlock or a Fates reward) |
| K9 | Phiale *(libation bowl)* | Your Libations happen twice | Libation payoff |

## 10. Reworks for content without a home

The shared problem: defensive cards (Phalangite, Shield of Ajax, Aegis, vanilla bodies) make no offering beyond their
Crop and do nothing in a four-turn fight (Audit §5). One fix covers most of them: **defence banks fuel for your next
turn.** What happens on the enemy's turn pays you on yours, which turns defending into setting up.

| ID | Card | Today | Pitch |
|---|---|---|---|
| W1 | Phalangite | Adjacent followers have +1 Shield | Add: "When an adjacent follower is attacked, gain 1 Gold next turn." Or move it to enemy and god decks only (Athena, Ares), where an on-curve aura is the right kind of card |
| W2 | Shield of Ajax | +2 health and Taunt (1 Gold) | Add "Draw a card": it becomes Scroll fuel that doesn't cost a hand slot |
| W3 | Aegis (trinket) | Taunt followers have +2 Shield | Add: "When one is attacked, draw a card next turn" |
| W4 | Myrmidon (starter) | 3 Gold vanilla 3/5 | "On Enter: summon a 1/1 Peltast" (two bodies, two Crop), or cost 2 |
| W5 | Typhon, Helios, Echidna, Scylla, Pan | 5–6 Gold, score below nothing | Add "Ripens: costs 1 less Gold" (C24's keyword), or Gold banking (R8, K6, or the base rule) |
| W6 | Demeter Minor and Major | Bo4 Cr4 each, almost never cast | R7 and R8 |
| W7 | Muse Minor | in no pool | Temple pool, with R6 |
| W8 | Haunt | no way in | Shop and the Hades/Hecate pools (it draws: discard fodder) |
| W9 | Final Rites, Macabre Festivities, Prophetic Draught | only from the Demeter event | Shop and reward pools. They're converters (Scroll to Bone and Gold, Bone to bodies, Blood to Heralds): exactly the pieces that let any engine feed any altar. Lasting Gift is already in the shop |
| W10 | Hermes Major | Sc5, cast 0.1 times a fight | Leave it: Orpheus, F2 and B18 make Sc5 reachable. If it stays dead, Sc4 |
| W11 | Blessing (spell) | name clashes with the god reward | Rename (§3) |

Starter vanillas (Hoplite, Hippeis, Peltast, Thureophoros) stay as they are: they teach the board.

## 11. Open design space in combat

Places where the game has room for new mechanics, most already used above.

| ID | Space | Where it's used | What it opens |
|---|---|---|---|
| S1 | **Discard** | Libations (C18–C23), K1–K3, K9, Hecate (R10–R11), B18, T8 | Discarding is free today (drag a card to the pile). Payoffs make it fuel, and that gives draw a context: more cards means more to pour out. **Every discard payoff needs a per-turn cap** ("the first 3 each turn"): discards are free and the deck reshuffles, so an uncapped "discard: gain an offering" next to any draw is an infinite loop (§13). |
| S2 | **Holding** | Ripens (C24–C26), B17 | The kept hand becomes a plan. It also pulls against discarding: hold it to ripen, or pour it out now. |
| S3 | **Banking** | Pithos, the Granary, Hera's Vow, K3–K6, the Hearth | Offerings and Gold that cross turns, so a Hecatomb can be planned, not only found. |
| S4 | **The enemy's turn pays you** | Start-of-turn heals (C8, K7), Nemesis (C28), W1–W3 | Damage taken becomes Blood room; defence becomes setup. |
| S5 | **Turn amplifiers** | The Bacchanal (R5) | A button that says "this is the turn". The Balatro-style spike. |
| S6 | **Multiplier followers** | Triptolemus, Orpheus, Thanatos | Kill priorities on both sides; protection matters. |
| S7 | **Companions** | B2, B10, B28, B35 | Your run's identity, on the board, every fight. |
| S8 | **Intents** | Zeus's storm cloud (Z0), the rules in Z3 | One rule per god, shown on your board. Later: Oracle or Cassandra could reveal a normal enemy's next card. |
| S9 | **Heartstrings as stakes** | Shears of Atropos (K8) | Your lives are already the shop's money; spending one for power is the purest hubris. |
| S10 | **Follower types** | Mostly unused | Beast, Monster, Mortal, Divine and Object rarely matter. Artemis (Beasts and Archers, the right rival for Aphrodite), Old Ones (Monsters), Hephaestus (Objects). |

## 12. Can every offering reach the line?

A rough check by hand against a first line of 20 (Stefan's "about 20/30/40/50, rising"). Sim it before trusting it.

| Offering | A turn that crosses 20 | Pieces it needs |
|---|---|---|
| **Crop** | Kindle the Hearth with 4–6 followers at the start of the turn (4–6) + Dragon Teeth (6 with Triptolemus) + Endymion and his two Sheep (6) + two cheap followers (4) = 20–22 Crop, spent on Hestia Minor 10 times. With Peltast Trumpet each cast makes its own 1/1 (2 Crop), so it runs until the row is full | Triptolemus, Kindle the Hearth, a token card or two |
| **Scroll** | 8 spells with Orpheus = 16, one of them Sibylline Leaves, whose 3 Heralds add 6 more = 22 Scroll, spent on Hermes or Muse Minor and Calliope's Epic | Orpheus, free spells, Muse in the pool |
| **Bone** | Poseidon Minor kills 4 (8 Bone with Thanatos), Pyre of Patroclus sacrifices 3 more (6), a second Poseidon Minor clears the Peltasts a Trojan Horse left (6) = 20 Bone, spent on Hades | Thanatos, a sweeper, a sacrifice outlet |
| **Blood** | Already crosses (Audit §9). New: Hera's Vow, Nepenthe, the Bacchanal | |
| **Any** | The Bacchanal doubles the rest of the turn; Golden Scales (B1) lets one engine feed both altars | |

With these, a Crop, Scroll or Bone deck needs one multiplier, one payoff ritual and a few token or free cards: about
what the Blood loop needs today (one ritual plus two or three trinkets).

## 13. Loops and their brakes

Rule 3: a "when X, gain Y" where Y pays for X needs a brake. Every loop this page creates:

| Loop | Brake |
|---|---|
| Triptolemus + Peltast Trumpet + Hestia Minor | The row (8 followers) |
| Hecate's Supper + Waters of Lethe + Dark of the Moon | Per-turn caps (3 and 4) |
| Aphrodite's Girdle + Aphrodite Minor | Enemy followers run out |
| Hera's Vow, cast many times | Your health; next turn's heal stops at your maximum |
| The Bacchanal + Dionysus Minor + Endless Krater | Your followers run out |
| Echo + Orpheus | Echo can't copy an Echo; Echo cards in hand |
| Golden Scales | Paying 2 for 1 is an outlet, not a source |
| Aetos Dios (eagle grows per ritual) | It attacks once a turn; growth isn't income |
| Restless Shade + Sibyl of Cumae | Sibyl's cap (2) |
| Lord of the Dead + Charon's Obol | Bodies |

## 14. What to build first

**Tier 1: one run with Hubris in it.**

| What | Size | Notes |
|---|---|---|
| Zeus: the Tallest Tree (Z0) with its storm cloud | M | A start-of-turn effect on the god plus a marker in the view |
| Zeus's deck: 10 new cards and the Thunderbolt token (Z2) | M | Placeholder art first |
| Zeus answers every Hecatomb | S | One line in the rival table |
| The reward flow: relents, favour, blessing pick, sentence pick (§3) | M | Reuse the trinket reward screen |
| Favours F1–F4 | S | Four hooks at the four places offerings are made |
| Blessings for every god a player can feed (B1–B37, B40–B41; Muse's wait until Muse is in a pool) | L | Many are small: tithes and standing rites share code. Or half of them first (§15) |
| Curses: six of the ten (T1, T3, T4, T8, T9, T10 are the clearest) | M | |

**Tier 2: Hecatombs beyond Blood.** Triptolemus, Orpheus, Thanatos (C10–C12); Kindle the Hearth (R1); the converters
into the pools (W9); the Bacchanal (R5); Hera's Vow (R2); Pallas's Shield (R3).

**Tier 3: new systems.** Libations and discard payoffs, Ripens, the Pithos, Nemesis and the start-of-turn heals,
Prometheus and Hecate, the Shears.

Then test: DuelSim the archetype decks with the Tier 2 pieces (does each offering reach 20?), and DuelSim Zeus against
a post-Hecatomb board (does he take about two followers a turn?).

## 15. Concerns and open questions

My honest worries first:

- **This is a lot of content before the fun is proven.** About 40 blessings, 16 curses, 10 god cards, 11 rituals, 28
  cards and 9 trinkets. The Hubris build order says prove the fun first. I'd build Tier 1 with **half** the blessings
  (the starter gods' and a few others) and six curses, play it, then fill in. Content written now can wait on a page.
- **The god fight comes right after the best turn of the run.** If Zeus's first turn wipes the board the player just
  built, it'll feel like punishment for playing well. The Tallest Tree is one follower a turn on purpose; watch the rest
  of his deck doesn't add up to a wipe.
- **Discounts fight Hubris.** Nothing here discounts offerings; the existing discount trinkets still do. Worth deciding
  whether to keep them in the pool once Hubris ships, or have them reduce Gold instead.
- **Text length.** Caps like "the first 3 each turn" cost a line. I kept them to the discard family, where they're
  needed.
- **Positional cards stay weak for enemies** until the AI learns placement (Audit §8). Zeus's deck avoids them.

Questions (my recommendation in brackets):

1. **Who comes in the slice?** Zeus for every Hecatomb, including when Zeus's own ritual crosses? [Yes for the slice: "You
   presume to command the king of the gods?" Hera is the second god to build, and takes over when Zeus is fed.]
2. **Curses: fixed per rival, or choose one of two from the Tartarus pool?** [Choose one of two. Zeus judged most of
   Tartarus's sinners, so every punishment fits him.]
3. **"Curse" for the player-facing word**, and the spec's *wrath* renamed to match? [Yes; the screen can say "Zeus
   sentences you".]
4. **The Blessing spell's name** (§3).
5. **Keywords:** *Libation* (discard) and *Ripens* (held)? Or other words.
6. **Gold banking:** a base rule (the audit's pitch), a ritual (R8), a trinket (K6), or none?
7. **Demeter reworks (R7, R8)?** They replace two shipping rituals.
8. **New gods:** Prometheus (whose ritual brings Zeus) and Hecate (discard)? Artemis later, as Aphrodite's rival?
9. **God cards as rewards:** after beating Zeus, could one of his cards (an Eagle, Brontes) be offered later? [Later; it
   would make god fights collectible.]
