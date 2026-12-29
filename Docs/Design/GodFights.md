# God fights: Ares and Apollo

Two more gods for the Hecatomb, next to Zeus (his fight is [HubrisContent.md](HubrisContent.md) §2). **Built**
(24 Dec 2026): both fights play in Hubris runs with their full engine-made look (G3) and
their own card paintings, icons and portraits (G4). The music is still borrowed. The numbers are by feel: played for a few turns in
the test chamber, never balanced or simulated.

> Since 27 Dec 2026 no enemy has altars, gods included ([decision log](README.md#decision-log)). The altar rows and the
> lines about gods using rituals below are the original design; `HubrisGods` still holds the data.

**Why these two.** Ares fights with Blood and Bone, Apollo with Crop and Scroll. Together they cover each offering once,
and Zeus covers all four. Both already have two rituals, an altar, a sigil, an invocation sound, built blessings and an
Acolyte.

**Each god asks a different question:**

| God | Rule | What he punishes | What you do about it |
|---|---|---|---|
| Zeus | The Tallest Tree | One follower standing out | Level your attacks, or offer a decoy |
| Ares | Bloodlust | Killing in the wrong order | Kill the big one first, or all of them at once |
| Apollo | The Far-Shooter | A crowd standing together | Get rid of the sick before it spreads |

Rules both follow, from Stefan's notes on Zeus: nothing strikes on the god's first turn, no Twist of Fate on his first
turn, and any strike is marked on your board for a full turn first.

> **Pitch, 25 Dec 2026:** Poseidon and Aphrodite join them ([StoryAndActs.md](StoryAndActs.md) section 5). They're built, and
> on in the editor and development builds. While they're in, who comes is split four ways: Blood (with or without Bone)
> brings Apollo, Scroll (with or without Crop) Ares, Crop (with or without Blood) Poseidon, Bone (with or without Scroll)
> Aphrodite, and any other mix Zeus. The table below is how it was with three gods.

## Who comes (G1)

**The god you neglected comes** (`HubrisSettings.WhoComes`, which can also name one god for every Hecatomb). It replaces the old rival table, which needs
nine gods.

| The ritual that crossed the line costs | Gods | Who comes |
|---|---|---|
| Only Blood and/or Bone | Aphrodite, Hades, Ares | **Apollo** |
| Only Crop and/or Scroll | Hestia, Hermes, the Muse, Apollo | **Ares** |
| A mix of both pairs | Zeus, Hera, Athena, Poseidon, Demeter, Dionysus, Hephaestus, the Old Ones, Pan, Artemis, Prometheus, Hecate | **Zeus** |

- Of the ten starting devotions without Hubris rituals, three bring Apollo (Aphrodite, Hades, Ares), four bring Ares
  (Hestia, Hermes, the Muse, Apollo) and three bring Zeus. See [StartingDevotions.md](StartingDevotions.md).
- **A god you've already beaten this run doesn't come back** until you've beaten all three. If he would, the next one in
  the order Zeus, Ares, Apollo comes instead.
- **A god whose ritual counted toward the line that turn never comes** (Stefan, 29 Dec 2026): the next in the order does, so
  Zeus's own rituals bring Ares.
- The strength tier follows the Hecatomb, not the god: Ares at your 2nd Hecatomb uses his 2nd tier.
- Health (30/40/50) and Gold (5/6/7) stay the same as Zeus's.

## Ares (Blood, Bone)

### AR0. His rule: Bloodlust

> **Bloodlust: when one of Ares's Followers dies, his other Followers gain +1 Attack**

- He comes down with a crowd of weak bodies and a few killers. Clearing the weak ones first feeds the killers.
- It counts only his followers. Counting every death would punish the player's Bone decks for playing normally.
- It also works on his own turn: when his soldiers die attacking you, the rest hit harder.
- **Twist of Fate, Drums of War:** "Bloodlust gives one more Attack". Every 3rd turn at the 1st Hecatomb, every 2nd
  after that.

### AR1. New cards

| ID | Card | Type | Gold | Atk/HP | Text | Notes |
|---|---|---|---|---|---|---|
| AR1a | **Eris** *(Strife, his sister, who threw the golden apple)* | Divine | 3 | 2/4 | Start of your turn: the enemy Follower with the most Attack attacks its neighbour | The Golden Apple blessing (B15) as a follower: same words, same code. An apple hangs over the follower she'll provoke, so its place in your row matters. The deaths are Bone for Ares |
| AR1b | **Dragon of Ares** *(Cadmus killed it, and its sown teeth grew into soldiers)* | Monster | 3 | 4/4 | On Death: Summon three 1/1 Peltasts | Trojan Horse's effect on a real threat. Killing it leaves three more bodies for Bloodlust |

### AR2. Existing cards he uses

| Card | Gold | What it does | Why Ares |
|---|---|---|---|
| Phobos, Deimos | 1 (was 0) | 2/1 Sprint, On Death: Your opponent loses 2 life | His sons, Fear and Terror. They flank his row |
| Amazon | 1 | 3/2 | His daughters |
| Hippolyta | 2 | 3/3, On Enter: Grant adjacent Followers +2 attack and Sprint | His daughter; the belt was his gift |
| Wild Mares | 1 | 3/1 Sprint | Their owner, Diomedes of Thrace, was his son |
| Hoplite, Ekdromos | 1 | 1/3; 2/1 Sprint | The rank and file |
| Dragon Teeth | 1 | Summon 3 1/1 Peltasts | His own dragon's teeth |
| Roar | 2 | All enemy Followers lose 1 Attack | Wounded at Troy, he bellowed like ten thousand men (*Iliad* 5) |
| Harpe of Perseus | 1 | Give a Follower +1 Attack and Frenzy | What his Acolyte hands out |
| Acolyte of Ares | 1 | On Enter and On Death: Add a free Harpe of Perseus to your hand | His priest |

### AR3. Row, hand and deck

| | 1st Hecatomb | 2nd | 3rd on |
|---|---|---|---|
| **Row** | Phobos, Hoplite, Amazon, Hoplite, Deimos | Phobos, Hoplite, Amazon, Dragon, Amazon, Deimos | Phobos, Amazon, Dragon, Amazon, Dragon, Hoplite, Deimos |
| **Row total (Atk/HP)** | 9/10 | 15/13 | 19/17 |
| *Zeus's, to compare* | *8/15* | *11/20* | *16/27* |
| **Hand** | Dragon Teeth | Roar, Harpe | Roar, Hippolyta, Harpe |
| **Altars** | Ares Minor | Ares Minor, Ares Major | Ares Minor, Ares Major |
| **Twist every** | 3 turns | 2 | 2 |

| Deck | 1st (16) | 2nd (17) | 3rd (18) |
|---|---|---|---|
| Amazon | 3 | 3 | 3 |
| Ekdromos | 3 | 2 | |
| Hoplite | 2 | | |
| Wild Mares | 1 | 2 | 2 |
| Phobos, Deimos | | 1 each | 1 each |
| Hippolyta | 1 | 1 | 2 |
| Eris | 1 | 1 | 1 |
| Dragon of Ares | 1 | 2 | 3 |
| Acolyte of Ares | | 1 | 2 |
| Dragon Teeth | 2 | 2 | 2 |
| Harpe of Perseus | 1 | | |
| Roar | 1 | 1 | 1 |

**No Ares Major at the 1st Hecatomb** (his followers attack again on a kill). The AI recasts a lasting ritual whenever
it can pay, and the copies stack, so with Bloodlust it could clear a row in one turn.

**How it should play:** fast and fragile. He hits hardest early, and each turn you choose what to kill, in what order.

## Apollo (Crop, Scroll)

### AP0. His rule: the Far-Shooter, and Sick

In the *Iliad*, Apollo's arrows bring a plague that burns through the Greek camp for nine days. One new keyword:

> **Sick:** at the start of the enemy's turn, this takes 1 Damage and its neighbours fall Sick

> **The Far-Shooter: at the start of Apollo's turn, if none of your Followers are Sick, your middle Follower falls Sick**

- **Pace, if you do nothing:** his 1st turn marks one follower. On his 2nd it takes 1 damage and there are 3 sick; on his
  3rd those take damage and there are 5.
- A follower that has just fallen sick takes nothing until the next turn, so every point of damage is shown first.
- **Counterplay:** sacrifice or trade the sick follower, or play new followers at the far end of the row. A small row suffers little.
- With an even row, the middle is the left of the two (the Hanging Rock's ruling).
- **It works for the player too.** Enemies you make Sick take their damage at the start of your turn, so deaths are your
  Bone. That's what makes his cards worth winning.
- **Twist of Fate, Nine Days:** "Sick deals one more Damage to your opponent's Followers". Every 3rd turn at the 1st
  Hecatomb, every 2nd at the 2nd, every turn at the 3rd.
- **Simpler fallback, no keyword:** "At the start of Apollo's turn, deal 1 Damage to each of your Followers". Easier to
  read, but it gives you nothing to do about it.

### AP1. New cards

| ID | Card | Type | Gold | Atk/HP | Text | Notes |
|---|---|---|---|---|---|---|
| AP1a | **Chryses** *(the priest whose prayer brought the plague)* | Mortal | 2 | 2/3 | On Enter: the enemy Follower with the most Health falls Sick | A second place for it to spread from |
| AP1b | **Arrows of Smintheus** *(Apollo's name as lord of mice and plague)* | Spell | 1 | | Deal 2 Damage to each Sick enemy Follower | The payoff for letting it spread. Never hits his own row |

### AP2. Existing cards he uses

| Card | Gold | What it does | Why Apollo |
|---|---|---|---|
| Toxotes, Paris | 1, 2 | 1/2 and 3/2 Archers | The archer god; he guided Paris's arrow into Achilles |
| Rat | 1 | 1/1, On Damage: Reduce target's Attack by 1 | The mice of Smintheus |
| Oracle of Delphi | 2 | 1/4, When an adjacent Follower enters: Gain 1 gold next turn | His oracle. Works for the AI, which always plays beside its last follower |
| Cassandra | 2 | 2/4, When an adjacent Follower enters: Draw 1 extra card next turn | He gave her prophecy, and the curse |
| Asclepius | 2 | 2/4, When an adjacent Follower is targeted by a spell: You gain 3 life | His son |
| Melpomene | 2 | 2/4, When an adjacent Follower dies: Add a free Paean to your hand | He leads the Muses |
| Helios | 6 | 6/6, destroys your end followers each turn | The sun. His late threat, sooner with Apollo Major's discount |
| Acolyte of Apollo | 1 | On Enter and On Death: Next turn, draw a card and gain 1 Gold | His priest |
| Paean | 1 | Give a Follower +2 Attack | A paean is a hymn to Apollo |
| Sibylline Leaves | 1 | Add 3 Heralds to your hand | One card, four spells: Scroll, and four discounts from Apollo Major |
| Scry | 1 | Draw 2 Cards | Prophecy |

### AP3. Row, hand and deck

| | 1st Hecatomb | 2nd | 3rd on |
|---|---|---|---|
| **Row** | Paris, Rat, Cassandra, Toxotes, Oracle | Paris, Toxotes, Asclepius, Melpomene, Cassandra, Oracle | Paris, Toxotes, Melpomene, Asclepius, Cassandra, Paris, Oracle |
| **Row total (Atk/HP)** | 8/13 | 11/20 | 14/22 |
| *Zeus's, to compare* | *8/15* | *11/20* | *16/27* |
| **Hand** | Paean | Chryses | Chryses, Paean, Sibylline Leaves |
| **Altars** | Apollo Minor, Apollo Major | the same | the same |
| **Twist every** | 3 turns | 2 | 1 |

| Deck | 1st (16) | 2nd (17) | 3rd (18) |
|---|---|---|---|
| Toxotes | 4 | 3 | 2 |
| Paris | 1 | 2 | 3 |
| Rat | 3 | 2 | 1 |
| Cassandra | 1 | 1 | 1 |
| Oracle of Delphi | 1 | 1 | |
| Chryses | 1 | 1 | 2 |
| Acolyte of Apollo | | 1 | 2 |
| Helios | | 1 | 1 |
| Paean | 2 | 2 | 2 |
| Sibylline Leaves | 1 | 2 | 2 |
| Scry | 1 | | |
| Arrows of Smintheus | 1 | 1 | 2 |

**Left out on purpose:**
- **Apollo's Plague:** the AI must play every card it can pay for, so it would kill his own archers and rats.
- **Smite:** with your row empty, the AI would have to aim it at its own follower.
- **Pytho:** it needs the middle of the row, and the AI only plays at the right end.

**How it should play:** slow and tightening. His archers reach nearly anything and take nothing back, his altars bring
more cards and Gold, and the sickness is the clock.

## Winning (G2)

The favour, blessing and anathema work as they do now. Beating a god adds his cards to the shop for the rest of the run:

| God | Joins the shop |
|---|---|
| Ares | Eris, Dragon of Ares, Phobos, Deimos, Amazon |
| Apollo | Chryses, Arrows of Smintheus, Apollo's Plague *(moves here from Troy's rewards)* |

**Phobos and Deimos should cost 1 Gold** (0 now). At 0 they're strictly better than an Ekdromos. The blessing that puts
them in your row (B10) isn't affected.

## How you know who it is (G3)

Same stage as Zeus (strike, sweep, descent, marble holder with the god's sigil), dressed for each god. One glance at a
screenshot should name him.

All built. Each god's own things are a `GodSet` on the `GodStage` prefab.

| | Zeus | Ares | Apollo |
|---|---|---|---|
| **Light** | Cold blue storm | Low ember orange, as if a city burns behind the board | Hard pale-gold noon, the only time the table is in daylight |
| **Board's edges** | Storm clouds, lightning | Black smoke, drifting sparks, spears planted in the ground | Shafts of sun, a sallow haze low over your row |
| **Kills the enemy with** | Lightning bolts | Spears thrown through the portrait | One silent volley of golden arrows |
| **Marks on your board** | A cloud over the next target | Eris's golden apple. His own row smoulders brighter as Bloodlust grows | An ochre haze and dark flecks on the Sick |
| **Holder** | White marble | Stone from his altar | Stone from his altar |
| **Sound** | Thunder | War drums, bronze on bronze | Bowstrings, a lyre chord that sours |

Ember orange, not red, and ochre, not green: Blood red and Crop green already mean offerings.

## Art (G4)

### Painted (24 Dec 2026)

Stefan picked all seven from drafts; prompts are in `Tools/Art/specs/hubris/godfights.json`.

| # | Piece | What was painted |
|---|---|---|
| 1 | **Eris** card | A sly goddess in a dark purple cloak, holding out a golden-red apple |
| 2 | **Chryses** card | The priest from behind on the beach, arms and staff raised to a huge sun, ships offshore |
| 3 | **Arrows of Smintheus** card | A volley of arrows in a yellow sky over dark tents, one black mouse in the open |
| 4 | **Bloodlust** icon | A bronze helmet from the front, its eye slits burning |
| 5 | **Drums of War** icon | A hide war drum with two bone sticks |
| 6 | **The Far-Shooter** icon | A black arrow across a golden sun (the brief's silver bow was too thin to read at icon size) |
| 7 | **Nine Days** icon | Nine arrows stuck in the ground |
| 8 | **Zeus portrait** | Bearded and wreathed in a storm, his cloak pinned on one shoulder, his eyes lost in the shadow of his brow |
| 9 | **Ares portrait** | A bronze Greek helmet with broad cheek plates and a black crest, its eye holes empty, fire behind him |
| 10 | **Apollo portrait** | A blue blindfold and laurel, the sun behind his head as a halo |

The portraits (`Images/Portraits/{God}.png`, prompts in `godportraits.json`; Zeus's
collar and Ares's helmet were then changed with `hecatomb_art.py edit` to look more Greek) are close-ups on purpose: the window is about
140 px wide at 1080p, and the health badge and plinth cover its bottom quarter. A god without one shows his ritual painting.

### Better with its own art, works without

| # | Piece | Now |
|---|---|---|
| 11 | **God-fight music** | All god fights borrow the Trials track. One theme could serve all three |

### Already exists

- **Dragon of Ares:** `Images/Cards/Dragon.png`, finished and used by no card: a green serpent coiled round a tree.
- Every other card in both decks, both gods' sigils, altars, altar stone, ritual paintings and invocation sounds.

### Made in the engine, no painting (done)

- Ares: smoke and sparks, planted and thrown bronze spears, the fire behind his row.
- Apollo: sun shafts, golden arrows (his volley, the Far-Shooter's mark, Arrows of Smintheus), the low haze, the Sick haze
  and its dark flecks.
- Eris's apple marker, cut from the Golden Apple icon.
- Sounds: `Bronze` and `SourLyre` (`Tools/Audio/build_hubris_sounds.py`), plucked strings for the bow.

## What was built (G5)

All of it, 24 Dec 2026.

1. **Gods by tier:** `HubrisGods` gives only Zeus tiers now. Give every god tiers, and let a tier leave an altar empty.
2. **Rules:** Bloodlust, the Far-Shooter and the two Twist of Fate buffs, on the Tallest Tree's pattern.
3. **Sick:** a new `StaticEffect`, so the AI's copies and state signature carry it. Its tick runs at the start of the other
   player's turn. Reminder text in `StaticEffectReminders`.
4. **Four cards**, marked `IHubrisContent`.
5. **Who comes:** the G1 table in `HubrisRules.ComingFor`, skipping beaten gods. The counter's preview then names the
   right god by itself.
6. **Shop pools** in `GodRewards.cardPools`; Apollo's Plague leaves Troy.
7. **The stage:** light, edges, strike and landing per god in `GodStage`, where only Zeus's bolts are special now. The Sick
   haze and Eris's apple follow `ZeusStormMarker`.
8. **A test chamber row** to pick which god comes, and rule checks in `HubrisContentTests`.

Release builds aren't affected (Hubris is off in them), and saves need no new fields.

## Watch in play (G6)

- **Bloodlust with a wide row:** one death can add 7 attack at once, more after Drums of War. If it runs away, slow the
  drums first.
- **Ares on his first turn:** a fast row right after your biggest turn could feel like a punishment. If so, swap Phobos
  and Deimos for Hoplites in the first tier.
- **Sick is a new keyword.** If players don't read it in one fight, use the fallback in AP0.
- **Helios** destroys two of your followers every turn. If Apollo's 2nd tier feels unfair, he goes first.
