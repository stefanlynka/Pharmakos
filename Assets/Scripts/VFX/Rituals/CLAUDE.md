# Ritual invocations (sound + VFX)

What plays when a ritual is used. Entry point: `Ritual.GetPlayVfx` → `VfxLibrary.RitualInvocation` →
`RitualInvocationVfx` (queued by `PlayRitualAction` as a `PlayVfxAnimation`; AI rituals get `RitualUsePulseAnimation` first).

- **Timeline is shared by sound and VFX.** Notes fall on `RitualInvocationVfx.MajorBeats` (0 / 0.40 / 0.90 s) or
  `MinorBeats` (0 / 0.60 s); the last beat is the climax (flash, shockwave, particles, shake, tinted `PostFXPulse.Ritual`,
  lightning if the theme asks). The queue is released `ReleaseAfterClimax` (0.15 s) after it, so the ritual's own effect
  animates during the tail. Change the beats in **both** `RitualInvocationVfx` and `Tools/Audio/build_ritual_sounds.py`.
- **Pace:** every god plays at `RitualTheme.Pace` 0.75 (the beats above are the pace-1 originals: in game a Major's notes
  fall on 0 / 0.30 / 0.675 s and holds the queue 0.79 s; a Minor's on 0 / 0.45 s, 0.56 s). Pace scales everything for
  that god: beats, tail, particles, shake, lights, post pulse. Its clips must be rendered at the same pace:
  `DEFAULT_TEMPO` (0.75 pace, final notes x0.6) or a per-ritual entry in `TEMPO` in `build_ritual_sounds.py`.
  Fixed offsets inside a score (drum hits between beats) must be multiplied by `m.tempo`.
- **Lightning** (`RitualTheme.LightningStrike`, Zeus) is for Major rituals only: Zeus Minor has none. Zeus Major is a storm: `StormBolts` hit the board beside the target on the gathering notes and `ClimaxRestrikes` flicker the final bolt back down (`RestrikeGap`), all through `LightningStrikes.Strike(..., thunder: false, flashScale)`; their thunder and the storm bed are in `ZeusMajor.wav` (`s_zeus_major`), and only the final bolt plays the shared Thunder clip.
- "Major" = class name ends in `Major`, plus `OldOnesMinor` (`RitualInvocationVfx.IsMajor`). Minors play smaller
  (`MinorScale`), with 60% of the particles and `AudioHandler.MinorRitualVolumeScale`.
- **Look per god:** `RitualTheme` assets in `Resources/Content/RitualThemes/<God>.asset` (god from `Ritual.God`, fallback
  `Default`): glow colour, sigil texture, three particle layers (Burst / Drift / Extra), shake, lightning. Tune them in the
  inspector. `Tools → Rituals → Create Missing Ritual Themes` (`Editor/RitualThemeBuilder.cs`) only creates themes that
  don't exist, so delete an asset to get its starting values back.
- **Sound per ritual:** `Resources/Audio/SFX/Rituals/Invocations/<RitualClass>.wav`, played by
  `AudioHandler.PlayRitualInvocation` on its own AudioSource at `RitualInvocationVolume` (falls back to the old whoosh if a
  clip is missing). Rendered offline from VSCO 2 CE samples (CC0) by `Tools/Audio/build_ritual_sounds.py`; the samples
  are not needed at runtime. `Tools/Audio/Samples` (outside Assets, so never imported or shipped) holds only the samples
  the scores use, trimmed by `extract_samples.py`, and renders byte-identical clips. A score needing other notes or
  instruments needs the full VSCO 2 CE set (`--samples`); re-run `extract_samples.py --full <set>` afterwards. The full
  set dropped into `Assets/Resources/Audio/Instruments` is git-ignored. A new ritual needs a score function there (and an entry in `SCORES`).
- **Weight:** `WEIGHT` in `build_ritual_sounds.py` gives a ritual the follower death's depth: a heavy hit on the climax
  (pitched-down, low-passed hand/bass/tenor drums + a sub falling 90 → 45 Hz), a low D2 pedal swelling into it, and
  `tame` pulling the instruments' highs down from the climax. Keep the weight at 45-160 Hz: sub-45 Hz energy is
  inaudible (the first try lived there and nobody could hear it). `master` levels the instruments without the weight,
  then levels each weight part against the *reverberant* mix (the hall adds a lot under the final note; levelling
  against the dry mix left the hit ~8 dB too quiet) and adds it under a soft limiter. Measure with
  `Claude/RitualFX/Weight/measure_all.py`. Every ritual has it: `MAJOR_WEIGHT` (hit 1.5, pedal 0.6, tame 0.5; also
  Old Ones) and a slightly lighter `MINOR_WEIGHT` (1.3, 0.5, 0.45); `WEIGHT` overrides one ritual (None = none). Result:
  final notes +4-5 dB, mostly 45-160 Hz, build-ups at most +1.2 dB, tails unchanged.
- **Textures:** `Resources/Images/RitualFX` (sigils + particle sprites), built by `Tools/RitualFX/build_ritual_textures.py`.
  Sigils reuse the altar corner emblems from `Tools/Blender/altar_textures.py` (`CORNERS`), so a god's sigil matches its
  altar. Shader `Pharmakos/RitualGlow`; materials `Resources/VFX/Materials/RitualGlowAdd` / `RitualGlowAlpha`.
- **Lighting:** `LightingHandler.PlayRitualLighting` dims Left/Right lights and drives the EyeLight spotlight in the god's
  colour; the board's centre lights belong to a flicker script, so the real darkening comes from
  `PostFXPulse.RitualGather` (settings: `PostFXPulseSettings.RitualGather`), which hands over to the climax pulse.
  `DimLights`/`RestoreLights` (ritual aiming) cancel an invocation's lighting still fading out.
- The sigil hangs `SigilLift` toward the camera from the target and is clamped on screen (`KeepOnScreen`), so targets at
  the top edge (the enemy portrait) don't cut it off.
- **Preview (editor only):** in a running combat, `Tools → Rituals → Preview Every Ritual Invocation`, or
  `RitualInvocationPreview.Play("ZeusMajor", targetId, captureTimes, folder)` via execute_code (screenshots at those times).
- **Painted invocation** (`RitualTheme.Painted`, on for every god; untick it to get the old glow version back, whose
  code and theme fields are untouched). Per theme: `StrokeSet` (a folder in `Images/Particles` with matching
  `BrushStroke<Set>` / `BrushStroke<Set>Ritual` materials and `Images/RitualFX/Paint/<Set>` shapes), `PaintColor` (the
  sigil's tint, at the light end of the set's ramp so the sigil is the light heart) and `PaintMotion`.
  - **Gathering:** the middle stays empty: a ring (enso) paints round the target on the board, a swirl winds in where
    the sigil will be, strokes spiral onto that spot on each note, offering motes are paint dabs, and a point light in
    the god's colour builds.
  - **Strike:** a slam stroke lands just before the final note (`PaintSlamLead`) and on the note the sigil appears
    (`SigilsPainted/<God>`, impasto body in a Kiln Black outline, built by `painted_sigil` in
    `Tools/RitualFX/build_ritual_textures.py`; Hades has his own drawn skull, `painted_skull`; painted with
    `BrushStrokeSigil`): revealed in `PaintedSigilReveal` 0.06 s at `PaintedSigilPunch` 1.6x size, snapping down over
    `PaintedSigilSnap`, held `PaintedSigilHold`, then charred away. A splash is flung out, the light flares, and the god's motion plays (`PaintedMotion` → `PaintMotionRun.Play` in
    `VFX/Effects/PaintMotions.cs`, one case per `PaintMotion`, many strokes staggered after the note; the painted spell
    casts use the same motions). Motion strokes are `MotionStrokeScale` 1.7x and reach
    `MotionReach` past the sigil so they read over the shared shapes; under a directional motion the splash is 0.75 size
    (`SplashScale`). Ares' Spray runs from the source (altar, or the AI's portrait) through the target.
  - Big shapes come from `Tools/VFX/build_ritual_paint.py` (FLUX black-on-white sources in `Tools/VFX/RitualPaint`, a
    ramp per set, paint-order maps in `Paint/Order`). A new set: add it to `build_stroke_sets.SETS` (god ramps get a
    `GOD_RAMP_GAMMA` so their light heart stays in the brightest streaks), run both builders, import the sprite folders
    like `Particles/Gold` (Sprite, Tight; every file, the folders hold eight) and `Paint/Gold`, and copy
    `BrushStrokeGold(.mat|Ritual.mat)` with a dark contour in the set's hue.
  - The ordered materials must stay real assets in Resources: a keyword enabled only on a runtime material copy gets its
    shader variant stripped from builds (and the editor shows a cyan placeholder while it compiles). Everything struck at
    the climax hangs at the sigil's depth facing the camera, because a raised portrait hides anything at the target's depth.
  - Gotcha: theme fields set in play mode for a preview get written to disk by the next `AssetDatabase` save or import
    (creating a material, reimporting a texture); check `git diff` on `RitualThemes` before committing (changes to a
    loaded ScriptableObject outlive play mode in memory: set them back). The stroke painter destroys itself once its
    strokes are gone, so `Painter()` makes a new one when needed.
  - Captures of every god: `Claude/VFXReview/Ritual/v5` (`sheet.py` makes contact sheets from preview shots).
