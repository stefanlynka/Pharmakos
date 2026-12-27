# Design notes

Shared design reference for Hecatomb: how the game works, what the content does, what the data says, and what we've
decided. Stefan has final say on design and content; agents analyse, pitch and prototype. Keep these current: when a
decision is made, log it below and fix the page it changes.

| Page | What it is |
|---|---|
| [Audit.md](Audit.md) | The design audit (Dec 2026): what makes the game work, the economy, every content type's roles, enemies and the difficulty curve, the AI, gaps, issues, and pitches for the content still to come. Start here. |
| [Catalogue.md](Catalogue.md) | Every follower, spell, ritual, trinket and enemy deck, with where players get it and who uses it. Generated from the code; regenerate after content changes. |
| [../Hubris.md](../Hubris.md) | The Hubris spec (the hook): the line, the Hecatomb, the Ire, god fights. |
| [HubrisContent.md](HubrisContent.md) | Content for a run with Hubris (Dec 2026, second pass): Zeus's god fight, favours, blessings for every ritual god, anathemas (curses), the Acolytes, god pools, and the cards, rituals and trinkets that let every offering reach the line. Every item has an ID and a status. |
| [GodFights.md](GodFights.md) | Built (24 Dec 2026): Ares's and Apollo's god fights in full: rules, cards, decks by Hecatomb, who comes when, the look, the art list and what to build. |
| [StartingDevotions.md](StartingDevotions.md) | The starting devotions (27 Dec 2026): the shape every pool shares, all 17 pools, the two held back and why, and the simulated win rates. |
| [StoryAndActs.md](StoryAndActs.md) | **Pitch, built** (25 Dec 2026): the story and how the game tells it, a second act in the underworld, ten encounters, five bosses, the Throne's second fight, Poseidon and Aphrodite, ten events about looking. |
| [../StyleGuide.md](../StyleGuide.md) | Visual rules (not design, but every content pitch has to fit it). |

## How we write these

- Every claim that came from a simulation names its batch (for example *02_rituals_f4*), so it can be rerun after a
  change. Numbers without a batch are from reading the code.
- Proposals are marked **Pitch** (an agent's idea, not agreed), **Decided** (Stefan said so) or **Open** (a question for
  Stefan). The Hubris spec uses the same marks.
- Sim results are evidence, not verdicts: the simulated player is a search AI, not a person (see *Limits* below).

## Tools

- **DuelSim** (`Assets/Scripts/Dev/DuelSim.cs`, editor and dev builds only): fights whole combats headless, on worker
  threads, with the game's real rules, cards and AI. About one fight a second.
  - Each side is a deck, two altars, trinkets, a starting row, health, gold and a policy: `Ai` (the shipping enemy AI's
    order: cards, then the altars, then attacks) or `Combo` (the same search, but altars can be used at any point and
    followers can go on either end, closer to how a person plays a turn).
  - `DuelSim.Starter(fight)` is the run's starting deck with the player's health for that fight; `DuelSim.Enemy(deck,
    floor)` is an enemy exactly as the run builds it on that floor (pool, altars, trinkets, row, Twist of Fate, health,
    gold).
  - `DuelSim.Start(batch, matchups, seed)` runs a batch and writes `Claude/Design/Sim/<batch>_fights.csv`, `_turns.csv`
    and `_summary.md`. Seeds are paired: fight *i* against an enemy has the same seed in every matchup, so two player
    variants meet the same enemy draws.
  - Run it from MCP `execute_code` in play mode after `Controller.Instance.StartTestChamber()`. The batches used in the
    audit are listed in its appendix with their code.
- **`python Tools/Design/sim_report.py <batch> --group-by variant --baseline "<variant>"`**: win rate, margin (how
  decisively a fight was won or lost), turns, ritual uses and best ritual turn per variant, and each variant against a
  baseline fight for fight.
- **`DesignCatalogue.Write()`** (`Assets/Scripts/Dev/DesignCatalogue.cs`, or Tools → Design Catalogue, in play mode):
  regenerates [Catalogue.md](Catalogue.md).
- **`python Tools/Hubris/hubris_report.py`**: what real runs spend on rituals per turn (from the Hubris turn log).

### Limits of the simulation

- The simulated player is a search AI. It plans one turn at a time with a bounded search (about 2,000 state copies a
  plan), never discards, and doesn't plan across turns (holding cards, setting up next turn). People play better
  turns than it does, and worse ones; compare variants with each other, not with real win rates.
- Followers go on the right end (`Ai`) or either end (`Combo`), never in the middle, so adjacency cards are
  undervalued.
- No heartstrings, no run map: each fight starts fresh. Card value is measured in a fixed deck, not in the deck a run
  would build around it.

## Decision log

Newest first. One line per decision: date, what, who, where it's written.

| Date | Decision | By | Page |
|---|---|---|---|
| 2026-12-25 | Stefan asked for about ten more encounters, two more gods, bosses for both acts with a truly final one, and ten events about looking, tied to Orpheus' story. Everything below was designed and built by the agent while he was away: **Pitch**, on in the editor and development builds only, one switch per part in `Content/ActSettings`. | Stefan (the ask), agent (the rest) | [StoryAndActs.md](StoryAndActs.md) |
| 2026-12-25 | Act two is a second small map past the Styx (about seven more floors, then one of two bosses, then the Throne), so the deck you swapped at the river gets a real run of fights. The alternative was to keep one map and mix the underworld enemies into its late floors: that's what happens with `ActTwo` off. | Agent, pitch | [StoryAndActs.md](StoryAndActs.md) |
| 2026-12-25 | A run fights three bosses. Act 1 draws two of four to choose from (the Fates and the Gate, plus the Serpent and Argus), act 2 two of three (the Judges, Thanatos, the Eidolon), 40 and 55 Health. Each boss is one rule and one beat of the story, and the rule's next target is marked on the board for a full turn. | Agent, pitch | [StoryAndActs.md](StoryAndActs.md) |
| 2026-12-25 | The Throne is unchanged until it falls. Then the Unseen stands up in the same fight (30 Health) with the three strongest followers you gave in tribute this run. Undo: `Bosses` off, or `BossPhases.OnFightStart`. | Agent, pitch | [StoryAndActs.md](StoryAndActs.md) |
| 2026-12-25 | Poseidon and Aphrodite join the Hecatomb gods, and who comes is split four ways by what you neglected, so a ritual costing only Bone now brings Aphrodite (was Apollo) and one costing only Crop brings Poseidon (was Ares). Undo: `HubrisRules.ComingFor` and `HubrisGods.Order`. | Agent, pitch | [StoryAndActs.md](StoryAndActs.md) |
| 2026-12-25 | The ten new events use the krater and vase panels like the rest, painted locally with FLUX.2 Klein in place of fal's FLUX.2 Pro. They reuse existing outcomes, cards and trinkets; no new outcome types. | Agent, pitch | [StoryAndActs.md](StoryAndActs.md) |
| 2026-12-25 | The new enemies, cards and rule icons have their own paintings, made locally with the house recipe (Flux.1 with gopFLUX, then the impasto pass): 18 portraits, 29 cards, 10 icons. The agent picked the drafts, so any can be swapped: specs in `Tools/Art/specs/acts`, drafts in `Claude/Art/acts`. Deleting a card's PNG brings its borrowed picture back. | Agent, pitch | [StoryAndActs.md](StoryAndActs.md) |
| 2026-12-25 | The ending (one button, *Look*, and she turns for one second) and three opening lines are written up but not built: it's Stefan's story to approve. | Agent, pitch | [StoryAndActs.md](StoryAndActs.md) |
| 2026-12-24 | Zeus, Ares and Apollo have their own fight portraits, close-ups with their eyes hidden, instead of their ritual paintings. | Stefan | [GodFights.md](GodFights.md) |
| 2026-12-24 | The Ares and Apollo cards (Eris, Chryses, Arrows of Smintheus) and icons (Bloodlust, Drums of War, The Far-Shooter, Nine Days) have their own paintings, picked from drafts. The Far-Shooter is an arrow across the sun instead of a silver bow. | Stefan | [GodFights.md](GodFights.md) |
| 2026-12-24 | The tutorial's second fight always ends in a Hecatomb and a short fight with a gentle Zeus. The line of 8, his strength, the single blessing and not counting it towards the run are the agent's calls, open to change. Built. | Stefan (the idea), agent (details) | [Hubris.md](../Hubris.md) |
| 2026-12-24 | Ares and Apollo get their full look made in the engine (spears, sparks and a burning row; sun shafts, golden arrows and dark flecks on the Sick), with no new paintings for now. Layout and timing are the agent's picks. | Stefan | [GodFights.md](GodFights.md) |
| 2026-12-24 | Ares and Apollo are built as god fights, with stand-in art and simple lighting; the full look comes later. The god you neglected answers a Hecatomb. With it, Phobos and Deimos cost 1 Gold (was 0) and Apollo's Plague moves from Troy's rewards to the shop after beating Apollo. Borrowed icons, the look of each fight and the board marks are the agent's picks. | Stefan | [GodFights.md](GodFights.md) |
| 2026-12-24 | The Tallest Tree strikes only followers and not on Zeus's first turn; no Twist of Fate on his first turn, and at the first Hecatomb only every second turn. The Hecatomb is staged on the board, not in an overlay: lights out, the word letter by letter, eyes of light on the player. The counter carries no text, only a hover popup (its dish design is Claude's). | Stefan | [Hubris.md](../Hubris.md) |
| 2026-12-24 | The Hecatomb line is 15, then 25, then 35. Zeus gets a better starting row, a Twist of Fate every turn (was every second) and a stronger deck at each of the first three Hecatombs, set by feel without sims (tiers, and 5/6/7 Gold a turn, chosen by the agent). Gods get their own grand portrait holder, and a god fight must be recognisable from a screenshot. | Stefan | [../Hubris.md](../Hubris.md), [HubrisContent.md](HubrisContent.md) |
| 2026-12-24 | Every remaining Hubris draft with art is built for Hubris runs: 10 rituals, 32 cards, 4 trinkets, 31 blessings and 10 anathemas, plus Pan Minor in the temples. Homes, rivals and rulings are Claude's picks. | Stefan | [HubrisContent.md](HubrisContent.md) §17.13 |
| 2026-12-24 | Capped triggers go from 3 to 5 a turn, and the "when you use a ritual" trinkets get the same cap (release build too). Hygieia heals her neighbours, Asphodel Meadows answers enemy deaths, First Portion becomes Shared Meal, Caduceus gives Heralds, Cadmus summons Ekdromoi, Hephaestus Major returns every spell cast on the follower. | Stefan | [HubrisContent.md](HubrisContent.md) §17.13 |
| 2026-12-24 | The discard set and Hecate are built for Hubris runs. Hecate Major summons a Doomed per discard (was 1 Bone); the Acolyte of Hecate draws 2 cards (was draw, then discard), because discarding is free and forcing one would confuse the player. Homes and the rival (Hades) are Claude's picks. Not played yet. | Stefan | [HubrisContent.md](HubrisContent.md) §17.12 |
| 2026-12-24 | The life-cost set is built for Hubris runs: Blood Oath, Machaira, Nekyia, Ichor, Blood Debt, Strix, Korybant, Cadmus, Hygieia and the Acolyte of Hera. Prometheus stays a draft until his event. Reward homes are Claude's picks. Not played yet, at Stefan's request. | Stefan | [HubrisContent.md](HubrisContent.md) §17.11 |
| 2026-12-23 | The endless Hades Minor loop stays: a Doomed as the last death, plus any two of Funeral Amphora, Thanatos and Bone Favour, pays for itself forever and never fills the row. It's hard enough to assemble that it needs no cap. Found by reading the code, not played. | Stefan | [HubrisContent.md](HubrisContent.md) §17.7 |
| 2026-12-23 | The hook is **"Grow too powerful. Anger the gods. Beat them too."** (replaces "Feed one god too much, and another will come for you"). It sells the overpowered build, and the third beat makes angering the gods a goal rather than a punishment. New store description draft; the trailer opens on the first two beats and holds the third for its climax. | Stefan | [../Hubris.md](../Hubris.md) |
| 2026-12-18 | Aeacus's Prayer (C13) is cut: too close to Dragon Teeth. Its draft card is gone from the Library. | Stefan | [HubrisContent.md](HubrisContent.md) |
| 2026-12-18 | First Hubris slice built (cards and pools): Doomed, the three multipliers, Atropos, Polyandrion, Lekythos, five Acolytes, Pan Minor, the cuts and rarity, all only while Hubris is on. Judgement calls made while Stefan was away (multiplier homes, general pool = every fight plus the shop, a multiplier counts its own entry, AI values multipliers) are listed for review. | Claude (Stefan AFK) | [HubrisContent.md](HubrisContent.md) §17.10 |
| 2026-12-18 | Review of the Hubris test content: Acolytes and the four "happen one more time" cards are rare (a new rarity weight for rewards and the shop), all kept; Hera's Vow keeps up to 5 of each offering; a lethal life cost takes a heartstring like any lethal damage; Pomegranate makes Doomed and the Seed token goes; The Sieve is cut; matching multipliers and favours share their text; a Hecatomb for a god without built blessings offers Zeus's. | Stefan | [HubrisContent.md](HubrisContent.md) §16, §17 |
| 2026-12-18 | Third Hubris pass approved: Doomed (0/0, dies as it enters) with Lekythos, Atropos, Moros, Polyandrion and Asphodel Meadows; Adonis, Cadmus, Amalthea's Horn; Artemis Minor becomes The Hind at Aulis; Pan becomes a ritual god (Syrinx, Panic Fear, two blessings, an Acolyte); Knisa; Cyclops, Hector, Nemean Lion, Minotaur, Hydra, Rat, Nereid and Podalirius leave the player's pools; the run list and first slice. Triggers work once, 3 times a turn, or without limit: no caps of 2 or 4. | Stefan | [HubrisContent.md](HubrisContent.md) §16, §17 |
| 2026-12-18 | Discount trinkets stay as they are, but a ritual is never entirely free: if every offering it costs would drop to 0, the one it costs most of stays at 1 (built). Acolytes go in the general card pool as fuel; a god's unique cards join the shop only after that god is beaten. Old DuelSim results are history, not evidence for new design. | Stefan | [HubrisContent.md](HubrisContent.md) §8, §16 |
| 2026-12-17 | The approved shipping changes are in the game: Paean, Hermes Major Sc4, Shield of Ajax and the Aegis draw, Muse Minor in temples, the three converters in the Bacchanalia, Troy and Delphi rewards, Phalangite for enemies only, and Gold banking (up to 10, both sides). Soak runs only when Stefan asks for one while preparing a build. | Stefan | [HubrisContent.md](HubrisContent.md) §11, §16 |
| 2026-12-17 | Hubris answers: the Blessing spell becomes **Paean**; Acolytes also turn up in the shop while you hold their god's ritual; Gold banks up to 10; Eosphorus doubles "next turn" effects; Persephone doubles On Death only and **Eileithyia** (new) On Enter; the Acolyte of Hades hits both sides; Eros stays. All Hubris content is now in the Library as drafts (no effects) for review. | Stefan | [HubrisContent.md](HubrisContent.md) §9, §11, §16 |
| 2026-12-17 | Hubris content, second pass: curses are called **anathemas** (choose one of two); each god has a pool that joins the shop once it's beaten; Gold banking becomes a base rule; no Libation keyword (too close to *Slay the Spire 2*'s Sly), Ripens stays; Demeter's rituals stay; blessings mustn't tie you to the ritual you have; trinkets stay passive; Orpheus is the player and never a card; multipliers say "one more" and cost 2. | Stefan | [HubrisContent.md](HubrisContent.md) §1, §3, §9 |
| 2026-12-17 | Approved for the shipping game (built the same day): Phalangite to enemy decks only; Shield of Ajax draws a card; the Aegis draws next turn; Muse Minor and the three converters (Final Rites, Macabre Festivities, Prophetic Draught) into the pools; Hermes Major costs Sc4; the Blessing spell is renamed. Haunt stays a Styx card; starter cards unchanged for now. | Stefan | [HubrisContent.md](HubrisContent.md) §11 |
| 2026-12-17 | Zeus trimmed to existing content: one Lightning, the plain Twist of Fate card, Thureophoros, Phalangite and Shield of Ajax instead of near-copies. Sims only when Stefan asks for a balance test. | Stefan | [HubrisContent.md](HubrisContent.md) §2 |
| 2026-12-17 | Zeus's storm gathers (Twist of Fate style: +1 Tallest Tree bolt every second turn of his), the clouds show only after he arrives, he comes down with Eagle, Nike, Eagle and two Lightning in hand. Built and simulated. | Stefan | [HubrisContent.md](HubrisContent.md) §2, second pass |
| 2026-12-17 | Archers ignore Taunt: they can shoot any enemy out of melee reach (and the face), Taunt or not. The Archer reminder says so. | Stefan | [Audit.md](Audit.md) §1 |
| 2026-12-17 | No generated art, audio or models (or anything that costs money) while content is a prototype; placeholders borrow existing art. | Stefan | [HubrisContent.md](HubrisContent.md) §2 |
| 2026-12-17 | Prototype Zeus's god fight (Z0–Z2) first. Built and simulated; the sim says he needs a rule aimed at engines (options in §2). | Stefan | [HubrisContent.md](HubrisContent.md) §2 |
| 2026-12-17 | Health is capped at the fight's starting health (shown as current/max on the portrait), so only real health changes make Blood. Built. | Stefan | [Audit.md](Audit.md) §1 |
| 2026-12-17 | God-fight reward: a random offering multiplier from the fed god's ritual **and** a pick of one of 2–3 blessings from that god's pool. | Stefan | [Hubris.md](../Hubris.md) |
| 2026-12-17 | Starting devotions: eventually one per Minor ritual; a run offers 3 at random from the unlocked pool. Zeus Major gets a nerf at some point. | Stefan | [Audit.md](Audit.md) §4 |
| 2026-12-17 | Hubris is worth delaying launch for: the missing hook was the game's biggest problem, and playtesters twice named chaining effects as their favourite part. | Stefan | [Hubris.md](../Hubris.md) |
| 2026-12-17 | Each offering keeps one simple rule with no exceptions; balance comes from content or from a rule that stays that simple. | Stefan | [Audit.md](Audit.md) §10 |
| 2026-12-17 | Direction: much more content that costs health. | Stefan | [Audit.md](Audit.md) §10 |
| 2026-12-17 | The system is **Hubris**; its moment is a **Hecatomb** (the player-facing word for now). | Stefan | [Hubris.md](../Hubris.md) |
| 2026-12-17 | The Hubris line is 50 for now, on in every editor and dev-build run, to measure real turns before tuning. | Stefan | [Hubris.md](../Hubris.md) |
| 2026-12-17 | Art, animation and music for Hubris wait until god content is designed and tested. | Stefan | [Hubris.md](../Hubris.md) |
| 2026-12-17 | Before more content: a design audit of what exists, kept here as a living reference. | Stefan | [Audit.md](Audit.md) |
| 2026-12-16 | Hubris counts offerings spent on rituals per turn; crossing is deliberate; the Ire lasts until end of turn; a sated god no longer counts; staged runs (A1–A3) for onboarding; willing to move the release date. | Stefan | [Hubris.md](../Hubris.md) |
| 2026-12-26 | Two acts of the same size (11 floors each). Act 1 closes with two of its four bosses side by side, act 2 with one of its three. Then two Styx nodes, a shop, a temple and an event in random order, and the Throne. Replaces the small act two past the Styx. | Stefan | [StoryAndActs.md](StoryAndActs.md) |
| 2026-12-26 | To fit it: act 2 uses act 1's floor rules, its regular enemies have 35 to 50 Health, and once its five fights are used up it draws act 1 fights the run hasn't met. Undo: `AssignEncountersOnFloor`, `GetEnemyHealthForFloor`, `EnemiesForFloor`. | Agent, pitch | [StoryAndActs.md](StoryAndActs.md) |
| 2026-12-26 | An event and a shop connect the three stops after the Styx to the Throne (which is on the left is random). | Stefan | [StoryAndActs.md](StoryAndActs.md) |
| 2026-12-26 | The game is played in three parts (working name "episodes"): act 1; acts 1 and 2; acts 1 and 2, the Styx and the Throne. Beating one ends the run and unlocks the next for good. The Styx isn't tracked in the first two. Chosen in a 3D place, with story at each start and end. Not built yet. | Stefan | [StoryAndActs.md](StoryAndActs.md) |
| 2026-12-26 | Boons pitched for the five bosses without one: In Your Place (the Serpent), The Watchman (Argus), Three Judgments (the Judges), Not Yet (Thanatos), The Likeness (the Eidolon), each with a second option. Nothing built. | Agent, pitch | [StoryAndActs.md](StoryAndActs.md) |
| 2026-12-26 | The three parts are called Descents, each ending with a closer look at Eurydice and unlocking the next. Chosen on a stair under the menu altar, which scrapes aside. The dead waking is the setting from the first line, not something you find out. Some fights and events wait for the Second Descent. Not built. | Stefan | [StoryAndActs.md](StoryAndActs.md) |
| 2026-12-26 | Boons: one brought into a run. The Watchman and Three Judgments approved; The Likeness copies two random Followers from your deck. In Your Place and Not Yet took things you didn't choose, so both are re-pitched with the choice left to the player. Leaning: the act 1 boss gives its boon mid-run, maybe with a trinket. Not built. | Stefan (the calls), agent (the two reworks) | [StoryAndActs.md](StoryAndActs.md) |
| 2026-12-26 | Leaning: at most two Hecatombs in act 1 and two in act 2. Not built. | Stefan | [StoryAndActs.md](StoryAndActs.md) |
| 2026-12-26 | Cards, rituals, trinkets and starting devotions will be unlocked in bundles, one after each run, won or lost. The bundle list is a pitch. Not built. | Stefan (the idea), agent (the list) | [StoryAndActs.md](StoryAndActs.md) |
| 2026-12-26 | Fed gods stay fed for the whole run, act 2 included: the highest peaks need a build that keeps changing, and leaning on one build has a lower ceiling. Boons cross the Styx. | Stefan | [StoryAndActs.md](StoryAndActs.md) |
| 2026-12-26 | Trinkets at the Styx, so the hammer isn't required: gifts from bosses and gods cross, any temple takes a trinket in place of a card, and the hammer works once after each fight. Also: temples stop offering fed gods' rituals. Nothing built. | Agent, pitch | [StoryAndActs.md](StoryAndActs.md) |
| 2026-12-26 | Anything a boss or god gave you crosses the Styx, anathemas included; the river takes only what you found or bought. Not built. | Stefan | [StoryAndActs.md](StoryAndActs.md) |
| 2026-12-26 | The hammer (Gates Beyond) doesn't work during fights, or from the last boss before the Styx until you cross, and the game says so. Built, release builds too. | Stefan | [StoryAndActs.md](StoryAndActs.md) |
| 2026-12-26 | More boons pitched: Through the Grass (the Serpent; Stefan's idea of moving further after a temple), Grave Goods (Thanatos; trade trinkets at temples), Look Back (the Unseen), Another Face as a spare. In Your Place and Not Yet become spares. Not built. | Stefan (the movement idea), agent | [StoryAndActs.md](StoryAndActs.md) |
| 2026-12-26 | No boon may make one kind of stop the best route; temples already prepare best for the Styx. Look Back is dropped (too strong) and so is Through the Grass (more pull to temples). | Stefan | [StoryAndActs.md](StoryAndActs.md) |
| 2026-12-26 | Boons pitched again: What the Serpent Saw (movement and memories after events; Stefan's idea), Grave Goods (now in shops), One Look (the Unseen); All Four Roads and The Cap of Hades as spares. Also pitched, so temples aren't the only way to build the Styx deck: a card you turn down after a fight drifts there, and no two temples or events in a row. Not built. | Stefan (the event idea), agent | [StoryAndActs.md](StoryAndActs.md) |
| 2026-12-26 | Boons add no new buttons or menus. What the Serpent Saw is approved, and it can lead to another event. Grave Goods is dropped (the hammer again), and so are One Look and every spare that needs a choice screen. Not built. | Stefan | [StoryAndActs.md](StoryAndActs.md) |
| 2026-12-26 | Boons pitched as the boss's own rule on your side: No Sway (Thanatos) and The Dead Are Mine (the Unseen). Three Judgments pitched again without a button: take three cards after a fight instead of two. Not built. | Agent, pitch | [StoryAndActs.md](StoryAndActs.md) |
| 2026-12-26 | Boons are about the run (the map, rewards, gods, the Styx), not the fight, and one or two may matter only at the Styx. Three Judgments is now three cards after a fight instead of two. The Likeness is dropped, along with the pitches for No Sway and The Dead Are Mine. Not built. | Stefan | [StoryAndActs.md](StoryAndActs.md) |
| 2026-12-26 | Boons pitched: Two Faces (the Eidolon; a second blessing and both anathemas), What You Leave Behind (Thanatos; trinkets you don't take wait at the Styx), The Road Not Taken (the Unseen; both act 1 bosses' boons). Spares: The Dead Market, Old Vows, All Four Roads. Not built. | Stefan (the first two ideas), agent | [StoryAndActs.md](StoryAndActs.md) |
| 2026-12-26 | Boon list settled: What the Serpent Saw, The Watchman, Three Judgments, Two Faces, What You Leave Behind, and The Road Not Taken (start with two random boss boons, unlocked or not; their bosses don't appear on the map). Not built. | Stefan | [StoryAndActs.md](StoryAndActs.md) |
| 2026-12-26 | The six boons built for the editor and dev builds, one brought per run; release builds unchanged. Boons and gods' gifts now cross the Styx. Also built from the pitches: the boss of the boon you bring stays off the map (a toggle), and The Road Not Taken only gives boons that do something and doesn't unlock them. | Stefan (the boons), agent (the small rules) | [StoryAndActs.md](StoryAndActs.md) |
| 2026-12-26 | The three Descents built for the editor and dev builds: run lengths, permanent unlocks, the act 1 boss's boon for the rest of the run (Second and Third), and a plain menu. Release builds unchanged. Small rules added with them: the tutorial is a First Descent, and players who had already beaten a boss or reached the Throne start with the Second or all three open. | Stefan (the Descents, the mid-run boon), agent (the small rules) | [StoryAndActs.md](StoryAndActs.md) |
| 2026-12-26 | The demo is the First Descent only: a flag in ActSettings, for demo builds. The menu shows the other two Descents as coming in the full game, and winning has its own words and a wishlist button. Off for now. | Stefan (the demo), agent (the wording, the button) | [StoryAndActs.md](StoryAndActs.md) |
| 2026-12-26 | The demo has only the old content: no new fights, bosses, events, boons or Hubris. | Stefan | [StoryAndActs.md](StoryAndActs.md) |
| 2026-12-26 | The demo includes Hubris, for the First Descent. Still no new fights, bosses, events or boons. | Stefan | [StoryAndActs.md](StoryAndActs.md) |
| 2026-12-27 | The demo's gods are Zeus, Ares and Apollo; Poseidon and Aphrodite wait for the full game. A tick box in ActSettings adds them. | Stefan | [StoryAndActs.md](StoryAndActs.md) |
| 2026-12-27 | Act 2 has five more fights (the River Lethe, the River of Fire, the Crossroads, the Garden of Persephone, the Hundred-Handers), and each of its ten fights has an early and a late deck. Editor and dev builds only. | Agent (pitch, to be played) | [StoryAndActs.md](StoryAndActs.md) |
| 2026-12-27 | First drafts of the words that open and close each Descent, from the agreed table. | Agent (to be edited) | [StoryAndActs.md](StoryAndActs.md) |
| 2026-12-27 | Starting devotions: wider pools that all share one shape, and a devotion for every god's Minor ritual that is a single, fairly cheap effect (not the Old Ones, not Demeter). | Stefan (the brief), agent (the pools) | [StartingDevotions.md](StartingDevotions.md) |
| 2026-12-27 | Artemis's and Prometheus's devotions are written but not offered: both rituals pay for themselves without end. Pitch: 2 Bone and 2 Scroll in their costs. | Agent, waiting for Stefan | [StartingDevotions.md](StartingDevotions.md) |
| 2026-12-27 | The starting devotion is a hall of three shrines, one per god, whose fires show the choice. Nothing is chosen at first. | Stefan (the brief), agent (the design) | [StartingDevotions.md](StartingDevotions.md) |
