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
| **Big** (2 Gold or more) | Three finishers | Something to build towards |

Before, each god had five or six cards of no fixed mix, so one offer could be three cheap cards and the next three dear ones.

## The pools

\* only in runs with Hubris on. Without Hubris the first ten gods are offered, and each group still has at least two cards.

| God | How it plays (shown on the screen) | Synergy | Cheap | Big |
|---|---|---|---|---|
| **Zeus** | Copy your best Followers | Atalanta, Patroclus, Endymion, Acolyte of Zeus\* | Price of Reprisal, Toxotes, Smite | Sarpedon, Golden Hind, Lightning |
| **Hades** | Bring back your dead | Charon, Corridor, Erinyes, Acolyte of Hades\* | Price of Wealth, Trojan Horse, Polyandrion\* | Vengeance, Charybdis, River Styx |
| **Aphrodite** | Lure your enemies away | Asclepius, Lamia, Endymion, Acolyte of Aphrodite\* | Price of Renewal, Satyr, Restoration | Menelaus, Paris, Empusa |
| **Hermes** | Steal your opponent's cards | Melpomene, Sphinx, Thamyris\*, Acolyte of Hermes\* | Price of Knowledge, Mare of Diomedes, Talaria | Achilles, Pyrrhus, Reflection |
| **Hestia** | Make many small Followers strong | Dragon Teeth, Oracle of Delphi, Triptolemus\*, Acolyte of Hestia\* | Price of Legacy, Trojan Horse, Lasting Gift | Agamemnon, Menelaus, Hippolyta |
| **Apollo** | Save up for one great turn | Cassandra, Oracle of Delphi, Calchas, Acolyte of Apollo\* | Price of Profit, Toxotes, Scry | Helios, Sarpedon, Paris |
| **Ares** | Attack the moment you arrive | Dragon Teeth, Patroclus, Cadmus\*, Acolyte of Ares\* | Price of Reprisal, Trojan Horse, Harpe of Perseus | Diomedes, Agamemnon, Pyrrhus |
| **The Muse** | Cast spells, draw more | Melpomene, Calchas, Thamyris\*, Acolyte of the Muse\* | Price of Inspiration, Siren, Scry | Achilles, Cassandra, Reflection |
| **Poseidon** | Drown the weak | Drown, Corridor, Trojan Horse, Acolyte of Poseidon\* | Price of Reprisal, Mare of Diomedes, Throw Stone | Charybdis, Gorgon, Vengeance |
| **Dionysus** | Give up one Follower for a feast | Maenad, Endymion, Korybant\*, Acolyte of Dionysus\* | Price of Renewal, Satyr, Aged Wine | Pan, Medea, Empusa |
| **Artemis** (held back) | Trade Followers for Hounds | Atalanta, Endymion, Adonis\*, Acolyte of Artemis\* | Price of Wealth, Boar, Release Prey | Golden Hind, Agamemnon, Hippolyta |
| **Athena** | Send in one hero nobody can hurt | Harpe of Perseus, Pyrrhus, Calchas, Acolyte of Athena\* | Price of Knowledge, Chariot, Shield of Ajax | Diomedes, Achilles, Gorgon |
| **Hecate** | Throw your hand away for a new one | Penelope\*, Sibyl of Cumae\*, Sibylline Leaves\*, Acolyte of Hecate\* | Price of Inspiration, Strix\*, Blood Oath\* | Medea, Empusa, Scylla |
| **Hephaestus** | Arm your Followers for free | Asclepius, Atropos\*, Patroclus, Acolyte of Hephaestus\* | Price of Profit, Corridor, Harpe of Perseus | Achilles, Icarus, Lightning |
| **Pan** | Attack more than once | Echo\*, Maenad, Pyrrhus, Acolyte of Pan\* | Price of Legacy, Satyr, Panic | Pan, Golden Hind, Sarpedon |
| **Prometheus** (held back) | Pay with your life for fire | Cadmus\*, Korybant\*, Atropos\*, Acolyte of Hephaestus\* | Price of Renewal, Strix\*, Machaira\* | Icarus, Medea, Lightning |

## Two are held back: their rituals never stop

Artemis and Prometheus are written, but not offered (`HeldBack` in the code). Each ritual pays for itself, so it can be
used without end, and as a starting devotion it wins every fight of the run on the first turn or two:

- **Prometheus Minor** (1 Blood, 1 Scroll): the First Flame's 3 damage gives 3 Blood and casting it gives the Scroll back.
  Since 29 Dec it deals 1 damage to all your Followers instead of costing 2 life, which costs an empty row nothing.
- **Artemis Minor** cost 1 Blood, 1 Bone and 1 Crop when this was measured: the sacrifice gave the Bone back, the Hound
  arriving the Crop, and its attack the Blood. The simulated player used it 15 times in one turn. **At 2 Blood and 2 Crop
  (Stefan, 29 Dec) each use loses offerings,** so it may be ready to offer. Not simulated again yet.

**This is true wherever they turn up**, so temples and events can already hand a player Prometheus in a Hubris run.
**Pitch,** one number: Prometheus costs 2 Scroll, so each lap loses one. Then delete the `HeldBack` lines.

## What the simulator says

Measured before the 29 Dec ritual changes (Artemis, Hecate, the Muse, Prometheus). Batch *07_devotions_f4*: every devotion with three different draws (no trinket) against the nine act 1 enemies at floor 4,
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
