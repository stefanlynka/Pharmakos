# Rewards notes

- Ritual reward offers (`RitualRewardHandler.Load`) prefer rituals not yet seen this run: `ProgressionHandler.MarkRitualSeen/HasSeenRitual`, filled with the player's current rituals and every pair offered (including fixed event/tutorial offers). When unseen ones run out it falls back to seen ones, so two are always offered.
- The seen-set is saved as `RunSaveData.seenRituals` (class names, via `ProgressionHandler.Write/ReadRunProgress`). A new run gets a fresh `ProgressionHandler`, so it resets per run; saves from before the field load with an empty set.

## Reward altar (2026-12-09)

The card reward screen (`3DAreas/CardRewardArea`) hands its cards out on an altar standing on the board of the fight just won:
- `RewardAltar/Model`: `Assets/MeshyImports/RewardAltar/RewardAltar.fbx` (Meshy 7.5 through fal, from the concept `Claude/AltarDesign/AltarStyled_NB_Procession.png`, which was generated with the combat pieces as the style reference). fal returns GLB only and the project has no GLB importer: convert with `Tools/Blender/meshy_glb_to_fbx.py`. Material `RewardAltar.mat` uses the terracotta pieces' warm base tint (0.6, 0.4, 0.31), smoothness 0.12, no environment reflections. The parent's scale (21.2, 21.2, 24.8) fits the panel inside the key band round the six cards; the top panel sits at local y 28.69, just under the cards.
- The two card rows (`CardRewardBucket (1)` / `(3)`) are 10.6 apart (they were 17.7), so the altar fits the cards without stretching its rosettes.
- `RewardGround`: a quad laid over the camera's view at the altar's foot, like the combat ground covers the combat camera's (2:1, 1.1x the far edge's width). `RewardGround` swaps in `View.CurrentBoardStyle.Ground` at runtime (fallback: the Temple board) and resets the tiling to 1x1, because board materials carry tiling for the combat plane. If you move the camera, refit the quad to the new view.
- Camera: 70 degrees (the combat angle, so the board's painted composition reads as in the fight), 36 units from the centre of the cards. Code only switches it on and off.
- Light: `Lights/OverworldMainLight` tinted like combat's main light (1, 0.76, 0.76), 9500. The torches stand out of frame at x ±78; their flame particles are big flat sprites that show even when the brazier itself is out of frame.
- The old marble `Altar`, `Carpets` and `BackgroundFloor` are inactive, not deleted.
- **Wear:** `AltarKeyBand.WearMaterial` lays one transparent picture over the whole top (chips, hairline cracks, paint worn off the key, ash), painted by `Tools/Altar/altar_wear.py` (`--strength`, `--seed`). Only the card reward altar and the altar that drops after a fight have it, and both must, or the swap between them shows.
- To reach the screen in play mode: `ContinueRun()`, set `ProgressionHandler.CurrentEnemy` (a field) to an enemy with card rewards (e.g. `Cyclops`; `PlayerStarterDeck`, the test decks, `Fates` and `Archiereus` have none, which leaves every slot's `ViewCard` null and makes `Cleanup` throw), `View.Instance.ShowBoard(...)`, `GoToCardGainRewardScreen()`. Arriving from the map leaves `OverworldCamera` on (same depth), so disable it before a capture, and wait a call or two for the transition to finish.
- **Ritual reward** (`3DAreas/RitualRewardArea`): the same altar, scaled (37.8, 21.21, 40) so the 2 x 2 rituals fit inside the key band; the holders didn't move. It mostly opens after a temple (also events and the tutorial's trinket), so its `RewardGround` has `FollowLastFight` off and always shows the Temple board, whose carved arena outline frames the altar. Camera at 70 degrees, 66 units from the ritual centre, so the altar sits between the CURRENT / NEW labels and Continue. Ritual text lies flat on the altars: a lower camera angle does not make it bigger, only the screen space between the labels and Continue does.
- Refitting after a camera move: raycast the camera's viewport corners onto the ground plane (area y 17.34), size the quad 1.1 x the far edge wide and half as deep, centre it between the near and far edges, and put the torches 12 units outside the far edge's half width.
- **Ground orientation:** the combat board's Plane shows its texture with u running toward -x and v toward the camera; the reward quads are turned (90, 180, 0) to match. At (90, 0, 0) every board showed upside down. The upside-down inscription at the far edge of some boards (Archiereus) is painted that way: it faces the opponent's side in combat too.
- **Trinket reward** (`3DAreas/TrinketRewardArea`, a much smaller area: the trinkets are 0.88 apart at y 1.9): the altar at uniform scale 1.58 (3.0 wide), its panel top at 1.87, centred at z 0.065 so the pucks sit in the middle of the panel; camera 70 degrees, 2.43 from the panel. It follows the last fight (the Archiereus fight leads here). The old `Altar`, `CarpetHolder (1)` and `BackgroundFloor` are inactive.
- **Starting devotion** (`3DAreas/StarterBundleArea`): no longer an altar (2026-12-27): three gods' shrines, see "Starting devotion" below.
- **Near clip planes:** the card reward, ritual reward and Styx cameras use 1.0, the starting devotion's 8 (nothing comes that
  close to them). Card art, costs and icons float only 0.001-0.011 above the card face, and OpenGL (the Linux editor) has no reversed
  depth buffer: at the old 0.01 the depth step 40 units away was about 0.011, so art, costs and stats vanished, far row
  first. At 0.3 the Styx's small ability icons were still cut. Windows builds (reversed depth) shouldn't show this, so
  judge near planes in the Linux editor.
- **Temple** (`3DAreas/TempleArea`, `TempleHandler`, small units like the trinket area): the altar at uniform scale 2.25, panel top 1.93 (cards land at 1.96), centred at z -0.137 so the card row sits in the middle of the panel; camera 70 degrees, 3.36 away. Always the Temple board. The cards still fly in from `OffScreenLocalOffset` (6 up, 2 back), which stays above the frame. `EndTorch`, the old `Altar` and `BackgroundFloor` are inactive.
- **Market**: no longer an altar (2026-12-11): it's the Fates' loom, see `Assets/Scripts/Shop/CLAUDE.md`. Its `RewardAltar` and `RewardGround` are inactive, not deleted.
- **River Styx** (`3DAreas/StyxArea`, `StyxHandler`): one altar (scale 33.6, 21.21, 29.4, panel top 28.58, centre z -6.8) holds the deck grid (6 columns, 5 rows visible), the trinkets and the rituals (3 rows visible), with 2-unit gaps between the groups. The ground is The Gate board (`FollowLastFight` off), whose river runs along the far edge at the top of the frame. Camera at 70 degrees (it was 71.77), position (0, 64.76, -21.14), fitted so the altar's near corners stay on screen; cards came out about 8% smaller than on the old carpets. The grid has `ViewCardScroller.ClipToHeight` on and `StyxHandler` shrinks ritual rows outside the visible rows, so long decks and ritual lists scroll a row at a time without hanging off the altar. `Altar`, `Carpets` and `BackgroundFloor` are inactive.
- **Steps** (2026-12-11, **switched off the same day**: every `Steps` child is inactive, not deleted, because with the altar drop the developer preferred seeing the altar's painted sides as it falls; reactivate them to bring the krepis back): the sculpt's plinth is exactly as wide as its top slab, so from these steep cameras only the
  top showed and the altar read as a flat mat. Every `RewardAltar` root has a `Steps` child (beside `Model`, local
  identity): `RewardAltarSteps.fbx`, three steps (a krepis) built by `Tools/Blender/build_altar_steps.py` in the
  sculpt's native units. They wrap its plinth and plain lower body, so the ground and the top don't move, and stick out
  0.1 per step past the slab, so the up-facing treads show round the altar. Bevelled edges catch the light; a thin
  terracotta line near each tread's edge (a pot's reserved foot line) makes the steps read in the dark glaze. Plain
  black steps were tried first and vanished. Materials `RewardAltar_StepLine.mat` (submesh 0) and `RewardAltar_Steps.mat`
  (submesh 1). They show most on the card, trinket, ritual and Styx screens; the temple, starter and event cameras barely
  see them. Wider footprint: the Styx mooring post was moved 7.7 left to clear the steps' corner.
- **Band frame (`AltarKeyBand`):** the sculpt carves the band as uneven nested squares with soft corner rosettes, and Meshy's texture doesn't follow them (splotches up close; and the old overlay strips stopped at the corner squares and half covered the sculpt's outer line, so seams showed). The band is nearly flat (relief under 0.001 native; rosettes peak at 0.2752), so every `RewardAltar` root's `AltarKeyBand` now paints one flat frame over all of it at `Top` 0.2756: a continuous outer terracotta line (outer edge 0.9085 x 0.5648 native, the outside of the sculpt's own line), an inner line round the panel (0.8016 x 0.4522), the pattern strips between them (`BandMaterial`: key, laurel, guilloche or wave, unchanged textures), and corner panels with a painted rosette set off by a thin line, plus black skirts down the outer and inner edges. Lines keep one world thickness on every side (fractions of the band's narrower side) and the rosette stays round, whatever the altar's scale. Frame pieces sample the atlas `RewardAltar_BandFrame.png` (`Tools/Altar/band_frame.py`: rosette left, solid terracotta / black right) through `RewardAltar_BandFrame.mat`. Measured heights: the band's sculpt surface 0.274, the rim outside it 0.2733, the panel 0.2661. A new altar copy needs the component and its three materials.

## Ritual select screen (`RitualRewardHandler`)

- Dropping a ritual into a new holder plays `AudioHandler.PlayStoneDrag` (`Resources/Audio/SFX/Rituals/StoneDrag`, rendered by `Tools/Audio/build_stone_drag.py`); a ritual released back where it was is silent.
- On Continue, every ritual the player had when the screen loaded that ends up in a reward holder burns in tribute (the temple's `VfxLibrary.FireBrushStrokes`) before the screen moves on (`Tribute` inspector fields). The fire is tuned for card-sized anchors, so it plays on a child anchor scaled by the ritual's collider width / `cardWidthForFire`. Burned rituals stay hidden (renderers and lights off) until the next `Load`, because the screen may still be fading out when `Cleanup` runs.
- **Clicks and card popups (`MenuSelectionHandler`):** a click never blocks the next one, except on the same thing within `InputGuard.ClickBlockDuration` (a double click must not undo a pick). `Activate(..., cardHover)` picks what a hovered `ViewCard` shows: `Reminders` (keyword boxes), `EnlargedBeside` (the full card beside it: starting devotion, Styx gifts) or `EnlargedInCorner` (the full card at the top right, as in combat: card rewards). It needs the cards' colliders on.

## Place identity (2026-12-10, `Docs/StyleGuide.md` "One altar, a different place each time")

The altar stays the same; each screen's place is built round it: its band, its light, one low prop on the floor beside
it and a sound bed (`AreaAmbience`, see `Assets/Scripts/Audio/CLAUDE.md`). Decision log with the alternatives tried:
`Claude/AreaIdentity/DecisionLog.md`.

**Atmosphere over props.** A place reads through its light source and a layer of ambient motion across the visible
floor, not through single small props: one small object per screen looked lost (2026-12-11: a wool basket, a supper
dish and fallen arms were dropped). Tall things at the frame edge splay outward under these steep, wide cameras.
Layers are `AmbientStrokes` boxes laid over the floor the camera sees (cast the viewport corners onto `RewardGround`'s
plane), sized in the area's altar units (areas are built at very different scales: k = altar scale / 2.25). Keep a
layer low: rising strokes come toward the camera and read as scratches; anything above the altar top can cover cards.
Tinted stroke materials are copies of `BrushStrokeFoam` with a `_Color` (Incense, Fog, Smoke, Mist: soft edges, rim a darker
shade of the body; Ember: crisp, deep red-brown rim).

- **Temple + ritual reward = a sanctuary:** laurel band; the area's own two braziers (`Lights/LeftTorch`,
  `RightTorch`: brazier, fire and light together) moved into frame either side of the altar, so the light visibly
  comes from fire on screen; `Incense`: a faint gold haze low on the floor (Gold sprites). The ritual reward's haze is
  half as strong: at the same opacity its larger frame showed smears.
- **Market:** the Fates' loom (see `Assets/Scripts/Shop/CLAUDE.md`), not the altar.
- **Starting devotion = a hall of shrines:** not the altar (see "Starting devotion" below). It was Hecate's crossroads until
  2026-12-27. Painted incense (`AmbientStrokes`) was tried behind the statues and dropped: on pure black it read as smears.
- **Card + trinket rewards = the fight's aftermath:** key band; `Atmosphere`: drifting brown battle smoke (Ink sprites)
  and small embers rising (FireEmber, HDR tint); the side fires turned down to 0.8 and warmer, the fires dying.
- Edit-mode renders differ from play: particles and strokes only run in play, and the grading saturates warm props.

The **River Styx landing** (`3DAreas/StyxArea/StyxLanding`, scene objects):
- **Wave band:** the Styx altar's `AltarKeyBand.BandMaterial` is `RewardAltar_WaveBand.mat` (texture from
  `Tools/Altar/wave_band.py`: a running wave on the key's rails and grid, so `PeriodPerWidth` stays 8/9). Any altar can
  take another band the same way: a band material copy with a new texture.
- **RiverLight:** a cold, muted teal point light (0.34, 0.62, 0.62), 5000 at local (0, 45, 70), range 130, behind the
  river: it washes the bank and the far band, the warm main light still leads on the cards. At (0, 24, 30) it made a hot
  spot on the water. The river itself sits under the title plaque, so the place shows in the margins.
- **MistLeft / MistRight / MistRiver:** `AmbientStrokes` boxes of Foam strokes (material `BrushStrokeMist`) at the altar's foot (y 18-21), opacity
  0.03-0.07, drifting +x with the river. The altar body hides the strokes behind it.
- **MooringPost:** Meshy sculpt `Assets/MeshyImports/StyxPost` (concept `Claude/AreaIdentity/Styx/StyxPost_concept_a.png`,
  made with the reward altar concept as the style reference; GLB converted with `meshy_glb_to_fbx.py`, decimated to 40k
  tris). The model child is offset so the root sits on the ground; scale 7.4 keeps its top (local y 31.3) under the
  flood anchor (y 32), so the crossing still covers it (checked mid-flood). `LanternLight` is a faint cold spill (30):
  stronger, it lights the post's glossy side teal instead of the lantern.
- Edit-mode renders of `StyxCamera` show the placeholder Temple ground: `RewardGround` swaps in The Gate only at runtime.

## Card reward after the altar drop

- `CardRewardArea/CombatBoardEcho` (`RewardBoardEcho`): when the Controller has an `AltarDrop`, it lays a copy of the combat ground (mesh, pose, material with its own tiling) and the board's `BackEdge` round the reward altar exactly as they lay round the dropped altar, and hides `RewardGround`. So the swap from the combat camera to `CardRewardCamera` shows the same ground in the same place. It places itself in `OnEnable`, which runs on every visit (the area is switched off on other screens). With no drop assigned the usual `RewardGround` framing comes back.
- The area's `Atmosphere` strokes (smoke, embers) have `AmbientStrokes.FadeInOnEnable` 2.5 s, so they rise after the drop instead of popping in with the screen. The embers (`FireEmberLayer`, here and in the trinket reward) start fading the moment they look whole: Hold is negative (-0.65 to -0.55 s), because the paint-in eases out and a stroke already looks complete ~60% of the way through Paint In (with Hold 0 they sat whole for ~0.55 s). 24 of them, life ~2.65 s, so one appears about every 0.11 s.
- **Skip:** with nothing picked the button reads Skip (`ContinueLabel`, `SkipText`, `ContinueText` on `CardGainRewardHandler`), so a stray click can't throw the reward away unannounced. The copy-a-card picker does the same (`SelectableDeckViewerScreenHandler`: Skip / Copy Card).
- **The offer** (`CardGainRewardHandler`, rolled by `CardRewardOffers`): `CardsOffered` (6) cards from the enemy's reward pool, no card more than `MaxCopiesOffered` (2) times, filling the active holders' slots in order. Any `rewardCount` (2) of the six can be taken; picking past that lets go of the oldest pick. The holders only lay the cards out: `CardRewardHolder.Load(cards, onClick)` routes their clicks to the handler (the card removal screen still uses the holders' own one-per-row picking). With an 11-card pool, about 4 in 5 offers hold a duplicate. With Hubris on, `HubrisSettings.AcolyteRewardChance` (1/3) of the offers hold at least one Acolyte; the shop has its own `AcolyteChance`.
- **The Archiereus's offer** (`CardRewardOffers.Archiereus`) is a mix, all different: one card of 4+ Gold, and 1 or 2 each of Acolytes, Price Of cards and scaling cards (`ScalingCards`: triggers that go off several times a turn and lead to offerings; add new ones there, and every fight must keep a common one in its rewards), from what the shop could offer this run. After it `Controller.ContinueFromCardReward` goes on to the trinket, then the rituals. The tutorial's Archiereus skips the cards. Tests: `HubrisContentTests.Rewards.cs`.

- **Light at the swap:** `AltarDropTransition` copies the reward screen's own lights (`RewardLights`) round the dropped altar and brings them up as the board's go down, and hides the lanes (`HideAtImpact`) at the impact. The swap then changes nothing but the cards. Change a light on the reward screen and the drop follows; add one and it must join the list.

## Starting devotion (2026-12-27)

Three stone shrines side by side, one per god offered, in a dark hall. **The light is the interface:** each shrine has a fire,
and the fire says what is going on. Rules for what is offered: `Docs/Design/StartingDevotions.md`.

- **Prefabs:** `Prefabs/DevotionShrine.prefab` is one shrine (statue, brazier, ritual on the left, trinket on the right, name and
  line on the front, three cards below). `Prefabs/StarterBundleArea.prefab` holds three of them (`Sanctuary`), the columns, the
  floor and the camera. Change the shrine prefab and all three follow.
- **`DevotionShrine`** owns the look. `Mood`: Dark, Waiting (fire low), Chosen (fire full, the rest of the hall dims), PassedOver
  (embers). All light levels are inspector fields. `StarterBundleBucket` fills it with content, `StarterBundleHandler` runs
  the screen: fires light one by one, middle first, and the camera leans toward the chosen shrine.
- **Nothing is chosen on arrival,** so `SelectedBucket` is null and Continue is off until the player picks.
- **Clicks:** `ClickArea` is a box *behind* the ritual, cards and trinket, so those keep their own hover popups; they pass their
  clicks on to it. In front of them it swallowed every popup. Left / Right (or A / D) choose, Enter continues.
- **Trinket popups use Unity's `OnMouseEnter`,** which follows only the real cursor: `PointerInput.ScriptMove` can't show them.
  To test one, `SendMessage("OnMouseEnter")`.
- **Statues:** `Resources/Content/GodStatues.asset` maps a god to its name on the stone, statue, height and turn. A god with no
  entry gets an empty shrine. Eleven are the altars' sculpted statues, Hades is his empty throne, and Hestia, Hecate, Pan,
  Artemis, Prometheus and the Muse are reliefs: a painting pushed out into a shallow mesh by `Tools/Devotions/statue_relief.py`.
  They only hold up from the front, so don't turn them far or move the camera round them.
- **Tools > Devotion Area** (`Editor/DevotionAreaBuilder.cs`) rebuilds the stone blocks, brazier and statue prefabs. It writes into
  the existing mesh assets through the mesh API: `EditorUtility.CopySerialized` onto a mesh kept the *old* shape on the GPU.
