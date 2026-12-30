# Starting devotions

What a run offers before it begins: three gods, each with its Minor ritual, three cards and a trinket. **Asked for by
Stefan (27 Dec 2026):** wider pools that all share a shape, and a devotion for every god's Minor ritual that is a single,
fairly cheap effect (so not the Old Ones, not Demeter). The pools are the agent's, for Stefan to change.
Code: `Assets/Scripts/Rewards/StartingDevotions.cs` (one entry per god; that list is the only place to edit).

## The shape

Every god has ten cards in three groups, and a run draws **one from each**, so any two offers are a fair choice:

| Group | Cards | What it's for |
|---|---|---|
| **Synergy** | Three that work with this ritual, and the god's Acolyte (rare: about 1 draw in 10) | Shows how the god plays |
| **Cheap** (0 or 1 Gold) | A Price Of card, a Follower, a spell | Something to do on the first turns |
| **Scaling** | Three of the scaling cards below | An engine to build a Hecatomb on |

Nothing in a devotion costs more than 4 Gold (Stefan, 29 Dec).

**Scaling** replaced a group of three finishers, Big, on 29 Dec (Stefan). A scaling card has a trigger that other cards can
set off several times in one turn, and that leads to offerings. They are how a deck gets to a Hecatomb, so every devotion
holds one. The list is `CardRewardOffers.ScalingCards`:

| Set off by | Cards |
|---|---|
| Followers dying | Erinyes, Melpomene, Charon, Adonis\*, Thanatos\* |
| Followers entering | Sphinx, Triptolemus\* |
| Casting spells | Asclepius, Atropos\*, Thamyris\* |
| Life changing | Cadmus\*, Moros\* |
| Neighbours killing or dealing damage | Calchas, Empusa |
| Discarding | Penelope\*, Sibyl of Cumae\* |

Erinyes is rare (Stefan, 29 Dec): a devotion that can hold her does about 1 time in 7.

Tisiphone counts too, but she's an act 2 card, so no devotion has her. Not scaling: cards that only grow (Sarpedon,
Diomedes), and those that trigger once a turn or on their own attack (Strix, Golden Hind, Agamemnon).

Each god's three were picked to pay for its ritual or to be set off by it, then for the myth (agent). The Synergy cards that
moved to Scaling were replaced, mostly with the god's old finishers. **Pan doesn't get Moros:** each Panic's hit would summon
a Doomed, and that pays for the next Panic, up to five times a turn from the first fight.

Before, each god had five or six cards of no fixed mix, so one offer could be three cheap cards and the next three dear ones.

## The pools

\* only in runs with Hubris on. Without Hubris the first ten gods are offered, and each group still has at least two cards.

| God | How it plays (shown on the screen) | Synergy | Cheap | Scaling |
|---|---|---|---|---|
| **Zeus** | Copy your best Followers | Atalanta, Patroclus, Endymion, Acolyte of Zeus\* | Price of Reprisal, Toxotes, Smite | Sphinx, Erinyes, Moros\* |
| **Hades** | Bring back your dead | Corridor, River Styx, Vengeance, Acolyte of Hades\* | Price of Wealth, Trojan Horse, Polyandrion\* | Erinyes, Charon, Thanatos\* |
| **Aphrodite** | Lure your enemies away | Lamia, Endymion, Paris, Acolyte of Aphrodite\* | Price of Renewal, Satyr, Restoration | Asclepius, Empusa, Cadmus\* |
| **Hermes** | Steal your opponent's cards | Reflection, Prophetic Draught, Pyrrhus, Acolyte of Hermes\* | Price of Knowledge, Wild Mares, Talaria | Melpomene, Sphinx, Thamyris\* |
| **Hestia** | Make many small Followers strong | Dragon Teeth, Oracle of Delphi, Agamemnon, Acolyte of Hestia\* | Price of Legacy, Trojan Horse, Lasting Gift | Sphinx, Melpomene, Triptolemus\* |
| **Apollo** | Save up for one great turn | Cassandra, Oracle of Delphi, Paris, Acolyte of Apollo\* | Price of Profit, Toxotes, Scry | Calchas, Asclepius, Thamyris\* |
| **Ares** | Attack the moment you arrive | Dragon Teeth, Patroclus, Agamemnon, Acolyte of Ares\* | Price of Reprisal, Trojan Horse, Harpe of Perseus | Calchas, Erinyes, Cadmus\* |
| **The Muse** | Cast spells, draw more | Cassandra, Reflection, Atalanta, Acolyte of the Muse\* | Price of Inspiration, Siren, Scry | Melpomene, Calchas, Thamyris\* |
| **Poseidon** | Drown the weak | Drown, Corridor, Trojan Horse, Acolyte of Poseidon\* | Price of Reprisal, Wild Mares, Throw Stone | Erinyes, Melpomene, Adonis\* |
| **Dionysus** | Give up one Follower for a feast | Maenad, Endymion, Korybant\*, Acolyte of Dionysus\* | Price of Renewal, Satyr, Aged Wine\* | Melpomene, Empusa, Adonis\* |
| **Artemis** | Trade Followers for Hounds | Atalanta, Endymion, Golden Hind, Acolyte of Artemis\* | Price of Wealth, Boar, Release Prey | Erinyes, Adonis\*, Triptolemus\* |
| **Athena** | Send in one hero nobody can hurt | Harpe of Perseus, Pyrrhus, Diomedes, Acolyte of Athena\* | Price of Knowledge, Chariot, Shield of Ajax | Calchas, Asclepius, Empusa |
| **Hecate** | Throw your hand away for a new one | Sibylline Leaves\*, Prophetic Draught, Medea, Acolyte of Hecate\* | Price of Inspiration, Strix\*, Blood Oath\* | Penelope\*, Sibyl of Cumae\*, Empusa |
| **Hephaestus** | Arm your Followers for free | Patroclus, Achilles, Icarus, Acolyte of Hephaestus\* | Price of Profit, Corridor, Harpe of Perseus | Asclepius, Atropos\*, Thamyris\* |
| **Pan** | Attack more than once | Echo\*, Maenad, Pyrrhus, Acolyte of Pan\* | Price of Legacy, Satyr, Panic | Calchas, Empusa, Triptolemus\* |
| **Prometheus** (held back) | Pay with your life for fire | Korybant\*, Icarus, Lightning, Acolyte of Hephaestus\* | Price of Renewal, Strix\*, Machaira\* | Erinyes, Cadmus\*, Atropos\* |

## Prometheus is held back, but may be ready

Prometheus is written, but not offered (`HeldBack` in the code). His ritual used to pay for itself, so it could be used
without end: the First Flame's 3 damage to the opponent made 3 Blood, even at full life. **Since 29 Dec (Stefan) it costs
2 Blood, 2 Bone and 2 Scroll, and the First Flame only hits Followers,** so each use loses at least 1 Bone and 1 Scroll.
At 6 offerings he'd be the dearest devotion after Dionysus (7). To offer him, delete the `HeldBack` line. Not simulated yet.

**Artemis was held back too,** while her ritual cost 1 Blood, 1 Bone and 1 Crop: the sacrifice gave the Bone back, the
Hound arriving the Crop, and its attack the Blood. At 2 Blood and 2 Crop each use loses offerings, so she is offered
(Stefan, 29 Dec). Not simulated again yet.

## What the simulator says

Measured before the 29 Dec ritual changes (Artemis, Hecate, the Muse, Prometheus, the limit of 10 Gold) and before the
Scaling group. Batch *07_devotions_f4*: every devotion with three different draws (no trinket) against the nine act 1 enemies at floor 4,
27 fights each, so a gap under about 20 points means little. The simulated player undervalues drawing and saving.

| Win rate | Devotions |
|---|---|
| Endless | Prometheus 96%, Artemis 85% |
| Strong | Zeus 81%, Hestia 78%, Hephaestus 78%, Hermes 74%, Ares 74% |
| Middle | Hades 67%, Aphrodite 67%, Pan 67%, Athena 63%, the Muse 52%, Poseidon 52% |
| No better than the bare deck (44%) | Hera 44%, Apollo 41%, Hecate 33%, Dionysus 26% |

The last four all draw or save, which is what the simulated player is worst at. **Dionysus is the one to watch:** at 7
offerings he is the dearest devotion, close to the "cheap" line, and was used about once a fight.

## Choices made

- **Dionysus and Ares are in.** Stefan named only the Old Ones and Demeter as too much. Ares's Sprint lasts, but it costs 4.
- **Hera is out** (Stefan, 29 Dec): her ritual does nothing on its own. She's still in temples in Hubris runs.
- **Prometheus has no Acolyte** (he's a Titan), so his pool has Hephaestus', whose forge he stole the fire from.
- **No act 2 enemy cards in the pools**, so the demo and the full game offer the same devotions.
- **The Archiereus** still draws on the old five rituals, so that fight didn't change.

## The screen

A dark hall with a stone shrine for each god offered. **Built 27 Dec 2026** on Stefan's ask for a new 3D area: easy to get
around, clear, and as much its own place as the other screens.

- **You choose a god, not a row.** Each god sits as a statue behind a brazier. On the stone in front: the ritual on the left, the
  trinket on the right, the god's name, one line on how they play, and the three cards.
- **The fires do the talking.** The hall opens dark and the fires light one by one, the middle first. Choosing a god feeds that
  fire, the other two sink to embers and the camera leans toward the choice.
- **Nothing is chosen at first,** so Continue waits for a decision. Click anywhere on a shrine, or use Left and Right, then Enter.
- **Statues.** Gods that already had one on their altar use it. Hades has his empty throne, which is the story. Hestia, Hecate,
  Pan, Artemis, Prometheus and the Muse had none: theirs are AI paintings turned into shallow sculptures, posed on the sculpted
  ones so they match. They can be swapped one at a time in `Resources/Content/GodStatues`.

**Tried and dropped:** drifting incense behind the statues (it read as paint smears), and a camera that slides to the chosen
shrine (Continue covered its cards and the far shrine left the frame; it turns instead).
