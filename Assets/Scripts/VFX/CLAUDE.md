# VFX notes

- **Post-processing pulses:** `PostFXPulse` makes its own GameObject and runtime global Volume (priority 100) on first use
  and animates that volume's weight; settings come from `Resources/Content/PostFXPulseSettings`. Triggers today:
  human damage in `ChangeStatsAnimation`; ritual gathering and climax in `RitualInvocationRun` (see `Rituals/CLAUDE.md`). View code only: never call it
  from game logic (the AI simulates off the main thread). Full post-processing guide: `Docs/PostProcessing.md`.
- **Fire burns** (`VfxLibrary.FireBrushStrokes`: temple tribute, main-menu altar, Strings of Fate discards, a defeated
  portrait) carry a `FireGlow` on the flurry's `Glow` field: a flickering point light and stretched ember particles,
  played in the flurry's own space so they follow the same anchor and area. Sizes are in anchor units (a card is ~5.4
  wide) and light intensity is multiplied by the anchor's scale squared (URP lights fall off with distance squared),
  so one preset fits the temple's small cards (scale 0.15) and the board's (1.2). Particle colours are 8-bit, so ember
  brightness for bloom lives on a material copy (`EmberBrightness` → `_BaseColor`), not in the colours. Embers leave
  the anchor when the fire ends so the last ones finish rising after the card is hidden. The default particle
  material is a 2x2 sheet of dabs: any system drawn with it needs `ParticleBurstVfx.UseDefaultSheet`, or each particle
  shows all four. Water floods have no glow.
- **Fire heat:** those burns also set `HeatFolders` (`FireEmber` / `FireFlame` / `FireCore`, the painted fire strokes
  gradient-mapped by `Tools/VFX/build_stroke_sets.py`). Each stroke's heat picks its set: `HeatOverTime` (flares gold,
  burns orange, smoulders oxblood), `HeatByHeight` (low strokes hotter, tips cooler) and `HeatJitter`. Later strokes paint
  over earlier ones, so the cooling reads. New sprite sets must import as Sprite, mesh Tight, like `Fire`.
- **Living paint** (`BrushStrokeReveal`'s optional `_LIVING_PAINT` keyword, on `Resources/VFX/Materials/BrushStrokeFire`,
  which the fire burns use): crisp stroke silhouettes with a narrow deep-oxblood contour inside them (mean alpha on a
  ring of `_ContourWidth` sprite UV), a dark band running ahead of the wipe so strokes char away, and `PaintedFlameBrush`
  scrolling along each stroke to streak it and tear its edges. The plain `BrushStroke` material (floods, damage icons)
  doesn't have it. Gotchas found tuning it: a dark contour on the soft alpha fringe reads as a muddy
  translucent halo (hence the hard `smoothstep(0.28, 0.42)` alpha), and a wide or half-blended contour reads as brick,
  not as an edge. Near-black (`0.075, 0.01, 0.005`) gives a strong black-figure outline; the kept oxblood is `0.15, 0.018, 0.01`.
- **Per-set stroke materials:** `Resources/VFX/Materials/BrushStroke<Set>` (Fire, Sea, Blood, Ink, Gold, Growth, and the
  ritual-only god ramps Rose, Wine, Olive, Lapis, Sky, Verdigris), each living
  paint with its element's contour colour. `StrokeProjectileView.LoadMaterial` picks one from the stroke folder's last
  segment and falls back to the plain `BrushStroke`. HDR colours come out lighter than their numbers after
  post-processing, so contours must be set very dark. The Drown flurry keeps the plain material (no contour). The
  contour width is in sprite UV, so it grows with the stroke: on the Styx flood's screen-sized strokes Sea's 0.035 drew
  wide flat slate bands, so the flood has its own `BrushStrokeAbyss` / `BrushStrokeFoam` (width 0.012-0.02, strength
  0.55-0.75) and Sea stays as the projectiles and spells use it.
- **Stroke sets:** every set in `Resources/Images/Particles` is the `Water` strokes gradient-mapped by
  `Tools/VFX/build_stroke_sets.py` (fire sets map Fire luminance). `Water` stays as the source; `Sea` (abyss → Scroll
  blue → foam, `t**2.5` so foam stays in the brightest streaks) is what water effects use. God ramps (painted rituals
  only) get `GOD_RAMP_GAMMA` for the same reason. Fire projectiles paint heat
  like the burn: `StrokeProjectileView.heatSets` (FireCore head, FireFlame body, a share of FireEmber in the trail).
- **Paint dabs:** `ParticleBurstVfx` with no material uses `ParticleDefault`, whose texture is the 2x2 dab sheet
  `Assets/VFX/Particles/PaintDabs.png` (`Tools/VFX/build_paint_dabs.py`); the texture-sheet module picks a dab per
  particle and start rotation is random. A burst that sets its own `Material` gets no sheet animation.
- **Altar ready flame** (`Pharmakos/AltarFlame`, `Resources/Models/Materials/AltarFlame`) is alpha-blended in the
  brazier flame's value bands (colours copied from `PaintedFlame.mat`) and torn by `PaintedFlameBrush`; keep the two
  materials' colours in step.
- **Wash colours** (`VfxLibrary.GrowthWash` / `BloodWash` / `HealWash` / `GoldWash`): follower buffs green, harm blood
  red, a player healing the warm top of the Blood ramp (health is life, the Blood offering), heartstrings gold. Rules and ramps for all of this: `Docs/StyleGuide.md` → *Effects (VFX)*.
- **Brazier fire** (`FlickeringFireEffect`, on every brazier's `Fire` child in the 3D area prefabs) is painted by default:
  a bed of coals (`Pharmakos/BrazierCoals`) and seven flame tongues (`Pharmakos/PaintedFlame`, materials in
  `Resources/VFX/Materials`), drawn with `Graphics.DrawMesh` in `LateUpdate` (no child objects, nothing serialized) in
  the space of the sibling `Brazier` model, so they fit its bowl whatever the instance's scale (the area prefabs scale
  braziers 0.7 to 11.2 and their `Fire` objects wildly). Bowl numbers (floor y 0.26, wall r 0.74 at y 0.42, rim 0.57)
  are constants at the top of the painted section. The tongues are torn into shape by the painted fire strokes
  themselves: `Tools/VFX/build_flame_brush.py` scatters them over a seamless texture (`VFX/Fire/Textures/PaintedFlameBrush`,
  R paint, G bristle) that scrolls up through each tongue. Tongues face the camera's plane (`_Billboard` 1), so they point
  up the screen; true verticals lean outward at the edges of a downward camera, so `_FollowUpright` (default 0.35) turns each tongue part of the way toward the on-screen direction of the brazier's own upright through its pivot. 1 is geometrically true but, with these steep close cameras, splays tongues near the frame edge sideways like wind-blown fire (comparison: `Claude/LHF/flames_compare_sheet.png`). The old Flames particle system
  is still built but stopped (`painted` off brings it back); its `playOnAwake` must stay off, or it starts again under the painted
  flame each time a screen is switched off and on. `Strength` (runtime) scales a painted fire; under 0.55 it throws no sparks. DrawMesh in LateUpdate means a manual `Camera.Render()` from
  an Update-time callback misses the fire; render after LateUpdate (e.g. directly from `execute_code`).
- `CueTestBench.CloseUp(file, camera, target, distance)` renders a close-up of a small 3D thing through a temporary copy of
  a named camera (the temple's is `AltarCamera`).
- **Lightning** (`LightningStrikes`: Smite, Lightning, Zeus Major's storm) is painted by default (`painted` on the scene component; off brings back the particle `lightningPrefab`): `PaintedBolt` cracks a jagged chain of Gold strokes from just above the top of the screen (leaning up to 12% of the screen toward the caster) down onto each target in 0.07 s, with an occasional fork and a splash of flecks, then chars away. Strokes overlap heavily (`Spacing` 0.4 of a stroke's length); at 0.85 the bolt read as a string of beads. Thunder and the main light's flash are unchanged. The old bolt started at the cast card, so a multi-target cast criss-crossed the whole row; from the sky they stay parallel.
- **River Styx flood** (`StyxFloodVfx`, played by `StyxHandler`): five `BrushStrokeFlurryVfx` layers on the flood anchor,
  each in its own sorting range: Body (Abyss, `HoldUntilSweepOut`: strokes stay from the front until the drain closes
  their cell, capped per cell, so the area is solidly covered; 0.0% of the frame showing through for ~1.5 s with `FloodHold` 0.7, which is the hold plus ~0.8 s of ragged fronts), Surface (Sea
  strokes drifting with the flow), Crest and Spray (Foam bands riding the wave's front: a short `SweepOutDelay` makes the
  open area a moving band) and Lace (Foam on the drain's edge). Fronts are ragged and lean (`SweepJitter`, `SweepLean`);
  strokes are stretched along their length (`LengthStretch`) so the body reads as current, not cobbles. Timing
  (`CoveredAt`, `DrainAt`, `DrainDuration`) drives the content swap (mid-hold), the shake and the three sounds
  (`FloodSurge` / `FloodUnder` / `FloodDrain`, `Resources/Audio/SFX/Styx`, rendered by `Tools/Audio/build_flood_sounds.py`;
  inspector fields on `StyxHandler`). Coverage was checked by diffing frames against the pre-flood frame
  (`Claude/VFXReview/Flood/coverage.py`).
- **Heartstring wave** (`HeartstringWaveVfx`, from `LoseHeartStringAnimation` via `VfxLibrary.HeartstringWave`): a radial
  wave from the portrait to the farthest screen corner. Strokes are laid out in rings up front, each with the time the
  ragged front reaches it (`Layers`: wash, crest, spray, flecks), in a plane parallel to the board lifted 9 units so cards
  and altars don't cut it. Two materials carry the values: `BrushStrokeGoldWave` (the light crest) and
  `BrushStrokeGoldWash` (deep gold body). With the plain Gold set and tint everywhere it read as straw. It holds the
  queue 1.1 s, so the turn banner waits for it; it destroys itself if the field is switched off mid-wave. Its sound
  (`SFX/HeartstringWave`, `Tools/Audio/build_heartstring_wave.py`, run with `uv run --with numpy`) is a low rush with cellos
  and horn in C, the key of the strum it plays under; it's rendered to `SweepDuration`, so re-render if that changes much.
- **Painted hearts** (Aphrodite's elopement, `FollowerElopeAnimation`): a 2x2 sheet `Assets/VFX/Particles/PaintHearts.png` (`Tools/VFX/build_paint_hearts.py`: two round lobes into a point, bristle streaks along each lobe's stroke, white so particle colour tints them) on `Resources/VFX/Materials/ParticleHearts` (a copy of `ParticleDefault`). Particles that use a sheet set up the texture-sheet module themselves (2x2, random start frame); keep start rotation small, an upside-down heart reads as something else. Deep rose fading to wine: pastel pink read as clip art on the dark board.
- **Arc shots land on moving targets:** `ArcProjectileAnimation` bends the path onto the target's live centre (`AttackArrowPreview.TryGetTargetCenter`) more as it nears it, so stones, arrows and painted projectiles still hit a card that is settling or re-spacing.
- **Ambient strokes** (`AmbientStrokes`, scene component): a place's slow, never-ending paint (the Styx landing's river
  mist). Keeps `Count` SpriteRenderer strokes painting in, drifting and wiping out inside a local box, respawning each
  somewhere new; they start part-way through their lives so the effect is already there on arrival, and only run while
  `FacingCamera` is on. Strokes face the camera but are depth-tested, so a mist laid round an altar's foot shows only
  where the floor does. Overlapping strokes stack their alpha: in a narrow margin 10+ Foam strokes at 0.13 read as
  opaque paper scraps, so ambient mist sits at 0.04-0.09. Count is read in `Start`; change it in edit mode.
- **Air has soft edges:** smoke, fog, incense and mist (`BrushStrokeSmoke` / `Fog` / `Incense` / `Mist`) set
  `_PaintSoftness` 1 and a rim that is a darker shade of their own colour. With the crisp cut and Foam's blue contour they
  read as torn scraps with wiry outlines. `BrushStrokeFoam` stays crisp: the Styx flood paints with it, so the landing's
  mist has its own `BrushStrokeMist`. Contours and `_Color` are HDR (linear), so they show lighter than typed.
- **A camera-facing stroke low over a floor is sliced straight where it dips under it** (the altar drop's dust did, so
  it now lies flat on the board). Lay it flat or lift it toward the camera.
- **`FlickeringFireEffect`** switches its old `Flames` particles off while `painted` is on. Stopping them isn't enough: they play on awake whenever their area is switched back on.
