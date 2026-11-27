# Combat cues (trigger flashes, cue sounds, spell casts)

Presentation only: nothing here changes game state, and none of it runs in AI simulations.

## Triggered abilities (`TriggerCue`)

- Every follower trigger already opens `ActionHandler.BeginTrigger` (play history); that also opens a **cue scope**. Start/end-of-turn follower effects (Helios, Scylla, Charybdis, Minotaur, Hydra) get one from `Player.StartTurn` / `DoEndOfTurnActions` via `ActionHandler.BeginCue`.
- Actions added while a scope is open are stamped `GameAction.Cue` (direct results only, not actions they cause later). `UpdateStatsInstance` (stat auras) opts out with the history (`RecordsInPlayHistory`), so auras stay silent; static keywords never trigger.
- A cue whose ability did nothing never plays. Abilities that store a reward for later (Oracle, Cassandra) call `ActionHandler.MarkTriggerActed()`.
- **Placement** (the order is what makes combos readable): just before the first animation of its first action (`AnimationHandler.AddGameActionToQueue` → `TakeAnimationForPlacement`). If no action animates, once they have all run; if it only `MarkTriggerActed`, right after the action that caused it. A follower's **own On Death** cue is queued the moment it fires, so it lands after the lethal damage and before the death animation (developer's rule). Via-ally On Death abilities (Keres, Charon, Melpomene) play after the neighbour's death.
- `AddAction(action, true, true)` is *front of queue*, not forced evaluation.
- `TriggerCueAnimation`: plays the cue sound (`CuePlayer`), flashes the source card in the `HighlightPalette.Triggered` preset (votive gold, `CardHighlightEffect.Flare(preset, duration)`) and pulses its `CardHolder` (`TriggerFlash`), then holds for a short beat (`CuePlayer.Beat`). Dying sources hold until the pulse ends so the death animation gets a clean `CardHolder`.
- **Pacing:** deaths, damage numbers and offering tokens are stackable and overlap; a non-stackable cue between them would serialize whole death animations. So cues are stackable (they start alongside what is already playing) but `HoldsFollowing` (nothing queued after them starts until their beat ends; `AnimationHandler.holdingAnimation`). They are non-stackable only when their result is (a projectile), so the flash sits right before the shot. A follower's own On Death cue overlays the lethal damage and flashes `OwnDeathDelay` into it. Measured: a Lightning chain with ten triggers drains in 15.3 s vs 12.7 s with `TriggerCue.Disabled` (`CueTestBench.TimeUntilIdle`).
- The flare runs on **unscaled** time, so it won't show when filming at a slow `Time.timeScale`; film flashes at 1.

## What plays (`CueLibrary`, `SpellCues`)

- One table, keyed by class name. Follower abilities resolve: effect def (`LifeSiphonEffectDef` → Siphon) → the trinket/buff behind an action's `SourceEffect` → card (`"Card.Trigger"` then `"Card"`) → a **family inferred from the actions** (`InferFamily`: damage → Strike, gold → Gold, summon → Summon, stats ± → Empower/Weaken, draw → Draw...). New content works without an entry.
- Projectiles for abilities and buffs are set view side in `CueLibrary.DecorateForView` (damage) / `DecorateAnimations` (Erinyes' life loss), not in content code. Siren water, Chimera fire, Erinyes ink, Hera Major blood, Tunic of Nessus fire.
- Trinkets and ritual buffs: `View.OnPlayerEffectTriggered` → `CueLibrary.PlayEffectCue` (once per 0.3 s per effect). Effects that act without an action (`MarkTriggered`) raise `TriggeredWithoutAction`, which the view queues as an `EffectFlareAnimation` so the flare and sound happen in turn (not at logic time, before the AI's animations). Passive auras (The Aegis) flare silently (empty sound). Repeatable ritual buffs need their actions' `SourceEffect = this` to flare and sound (Demeter, Hermes, Hera, Poseidon Majors set it).
- Spells: `PlaySpellAction.GetAnimationActions` → card arrives, `CastSoundAnimation`, VFX (`Spell.GetPlayVfx` wins over `SpellCues`), projectile (`GetThrowStyle` wins), Twist of Fate's buff reveal, wait, remove. DevKill is silent. Spells without an entry play `CastSpell`.
- **Tools → Cues → Coverage Report** writes `Claude/Cues/CueCoverage.md`: every follower / spell / effect and what it resolves to, plus missing or unused sound files. Run it after adding content.

## Sounds (`CuePlayer`)

- Clips: `Resources/Audio/SFX/Cues/<Id>.wav` (variants `<Id>_2`... rotate), rendered by `Tools/Audio/build_cue_sounds.py` from the CC0 VSCO samples in `Tools/Audio/Samples` plus synthesis. No voices. `--preview <folder>` writes an HTML page with players and spectrograms.
- Trigger cues are short (hold ~0.22 s then fade; `BREVITY` lets rare ones ring longer). Spell casts are longer. Levels are mastered per sound (`LEVELS`), then scaled by `AudioHandler.CueVolume` / `SpellCastVolume`.
- Repeats of one sound within 0.75 s climb a semitone each (max 7), get slightly quieter and shorten their beat, so combos read as a run of notes. Played on `AudioHandler.PlayPitched` (a small voice pool; `PlayOneShot` can't pitch per shot).
- Timings shared with VFX are constants on both sides: `HEARTBEATS` ↔ `HeartbeatVfx.Beats` (Price Of...), `FATE_STRIKE` ↔ `TwistOfFateVfx.GatherTime`, `GNAW_CLOSE` ↔ `BiteVfx.CloseTime`.

## Mixer and levels (all game audio, not just cues)

- Everything plays through `Resources/Content/Audio/GameMixer.mixer`: Master (0 dB, Compressor at -3 dB as a safety limiter) > **Music** > Tracks (-8 dB), and Master > **SFX** > Board (-2 dB: `SoundEffectSource`, i.e. every `AudioHandler.PlayOneShot` / `PlaySoundEffect`) / Cues (-16 dB, pitched voices) / Rituals (-16 dB, invocations) / Offerings (-7.2 dB) / Ambience (+12 dB, flame bed and rumble loops). `AudioHandler.Start` assigns the groups to the sources; runtime-made sources pick their group where they're created.
- **Clip levels:** one-shots are mastered so their loudest 0.1 s is about -16 dBFS RMS (peaks under -1 dBFS); the cue/ritual/death scripts master their own output near that. The stat-change sounds and offering collects were re-levelled to -16 (they were 17–32 dB quieter), with their trims compensated so they sound the same. Other hand-made board sounds were already within ~6 dB and are untouched (`Thunder.wav` is also an input to `build_cue_sounds.py`). A new hand-made clip should be levelled to -16 before it gets a trim.
- **Music:** per-track trims are `AudioHandler.CombatMusicLevels` (dB, at most 0 because they're on the source) plus `MenuMusicDecibels`. They were set from each track's integrated loudness (BS.1770 LUFS, measured in C# via `AudioClip.GetData`) so every combat track lands at the old combat average, 7.6 dB under the menu track; `Hades.mp3` has no `DeckName` and never plays.
- The settings sliders set the exposed `MusicVolume` / `SFXVolume` faders via `AudioHandler.SliderToDecibels` (40·log10: 1 = 0 dB, 0.8 = -3.9 dB, 0.5 = -12 dB). New players start at 0.8 (`DefaultUserVolume`). The code no longer multiplies anything by the slider value.
- **Bus levels live on the mixer faders** (Window → Audio → Audio Mixer, "Edit in Play Mode"); the `AudioHandler` fields are trims within a bus. Cues and Rituals sit 14 dB under Board, so compare trims within a bus only.
- **Headroom rule:** at full sliders the hottest peaks should stay under -3 dBFS (the Compressor isn't a true limiter). Today the Bump (legal-target hover, -0.9 dBFS peak, trim 1 on Board) and the rumble set the ceiling, at about -3 and -5. Raising a bus or a trim past that needs those sounds turned down first, or a real limiter.
- `AudioSource.volume` clamps at 1, so a trim above 1 does nothing on `PlayPitched`, the music, the flame loop or the rumble (their ranges stop at 1 / 0 dB; raise the bus fader instead). `PlayOneShot` trims (offering collects, Board sounds) can go above 1. `FlameOngoing.wav` is still mastered ~20 dB under the other loops and has no trim.
- To measure a bus: loop a steady sine on a probe AudioSource routed to the group and read `AudioListener.GetOutputData` in a later `execute_code` call. A mono source loses 3 dB to panning. One-shot clips end between calls, so snapshots of real sounds are unreliable.

## VFX (`StrokeProjectile.cs`, `CueVfx.cs`)

- Everything is painted brushstrokes (`BrushStrokeReveal` shader, state in vertex colour), facing the camera. Stroke sets: `Images/Particles/Water`, `Fire` (painted), `Blood`, `Ink`, `Gold` (recoloured from Water by `Tools/VFX/build_stroke_sets.py`; they must import as Sprite, mesh Tight).
- `ArcProjectileStyle.StrokeFolder` makes `ArcProjectileAnimation` paint the projectile instead of instantiating a prefab; it bursts on impact and plays `ImpactCue`.
- Sizes and offsets are written for a card ~2.5 units wide and scaled by `CueVfxUtil.Unit` (board cards are ~6.5 units wide, so Unit ≈ 2.6). Always multiply world offsets by it.
- Bespoke: `FearVfx` (Panic), `RoarVfx`, `BiteVfx` (Gnaw), `HeartbeatVfx` (Price Of...), `TwistOfFateVfx` (+ `PostFXPulse.TwistOfFate`, settings in `PostFXPulseSettings`).

## Testing

- **By hand:** test chamber, **L** / **K** for the next / previous bench in `CueTestSetups.Setups` (each rebuilds the fight via `Controller.LoadLevel`'s dev hook: rows, hands, trinkets, ritual buffs, then `AfterStart`, e.g. the AI casting Twist of Fate). Only on your turn with nothing animating. Rewards staged by placing the rows (Oracle, Cassandra) are dropped. **[** / **]** step `AudioHandler.CueVolume` and `SpellCastVolume` by 20% (play mode only; the label shows the values to put in the inspector). Add a bench for new content by adding a `Setup`.
- **From code:** 
`Assets/Scripts/Editor/CueTestBench.cs` from MCP `execute_code` in play mode: `Stage("Hoplite,Keres", "Siren,Charon")` (starts the chamber, 60 health, clears and summons), `Attack`, `Damage`, `Cast(human, "Roar", "player:human")`, `DumpQueue(from)` (the animation order, cues show source/trigger/sound), `Film(step, count, timeScale)` → `Claude/Cues/Shots/film_NN.png`, contact sheet with `python Tools/VFX/film_sheet.py name x0 y0 x1 y1 [cols]`. The test chamber starts players at 1 health, so stage before anything can hit a portrait. `Controller.AnimationDebugMode = true` logs every animation as it plays (cues included).
