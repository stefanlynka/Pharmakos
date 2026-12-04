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
- **Painted prototype** (`RitualTheme.Painted`, off on every theme): the sigil texture drawn as a sprite with the theme's
  `StrokeSet` living-paint material (`Resources/VFX/Materials/BrushStroke<Set>`, falling back to Fire) tinted
  `PaintColor` through a property block, painting in from the bottom over the gathering and charring away after the
  climax; `StrokeProjectileView` strokes from `Images/Particles/<StrokeSet>` gather onto it on each note and a hollow
  ring splashes off the target on the final note. Offering motes become paint flecks (the `ParticleDefault` dab sheet,
  one dab per mote via `_MainTex_ST`). The sigil is drawn at `PaintedSigilSize` 0.8 and `PaintedSigilAlpha` 0.88 since
  paint is opaque. The glow glyphs and particle layers are skipped; lighting, post pulse, shake and lightning still play.
  Poseidon, Hephaestus, Hades, Ares and Apollo have painted settings saved (still off).
  Second pass (the first lost the glow version's weight): big painted shapes from `Resources/Images/RitualFX/Paint/<Set>/`
  (`Tools/VFX/build_ritual_paint.py`, from FLUX-generated black-on-white sources in `Tools/VFX/RitualPaint`): a ring
  painted round the target on the board, a swirl winding in behind the sigil, a slam stroke landing on the sigil just
  before the final note, and a splash flung out at it, plus a real point light in the god's colour (`PaintLightPeak`)
  that builds and flares, so the board takes the god's colour as light. They reveal by paint-order maps (`Order/`) through
  `BrushStroke<Set>Ritual` materials (`_USE_STROKE_ORDER` on, narrow contour). Those must stay real assets in Resources:
  a keyword enabled only on a runtime material copy gets its shader variant stripped from builds (and the editor shows
  a cyan placeholder while it compiles). Everything struck at the climax hangs at the sigil's depth facing the camera,
  because a raised portrait hides anything at the target's own depth.
  The sigil is the focus among strokes of its own colour, so it doesn't use the glow sigil: `SigilsPainted/<God>`
  (`painted_sigil` in `Tools/RitualFX/build_ritual_textures.py`, from the same altar emblems) is a crisp white body in
  a Kiln Black outline with low relief and inner seams incised in Kiln Black, painted with `BrushStrokeSigil` (flow
  streaks, no torn edges, no extra contour; the tint can't lighten the black). Its `PaintColor` sits at the light end
  of the god's ramp so it's the light heart among the mid-value strokes. The glow sigils' soft halo is what made the
  living-paint contour patchy on them. Hades has its own drawn skull there (`painted_skull`: brow, angular sockets,
  cheekbones, wedge-gap teeth); the altar's round-cranium skull read as a cartoon once outlined. An impasto variant
  (`impasto=True`) was compared in `Claude/VFXReview/Ritual/v4/plain_vs_impasto.png`; plain is in use.
  Gotcha: theme fields set in play mode for a preview get written to disk by the next `AssetDatabase` save or import
  (creating a material, reimporting a texture); check `git diff` on `RitualThemes` before committing. The painter destroys itself
  once its strokes are gone, so `Painter()` makes a new one per burst. Try it on a god in play mode by setting the fields on the loaded theme (changes to a
  loaded ScriptableObject outlive play mode in memory: set them back). Shipped-vs-painted captures are in
  `Claude/VFXReview/Ritual`.
