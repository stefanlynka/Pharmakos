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
- To reach the screen in play mode: `ContinueRun()`, set `ProgressionHandler.CurrentEnemy` (a field) to an enemy with card rewards (e.g. `Cyclops`; `PlayerStarterDeck`, the test decks, `Fates` and `Archiereus` have none, which leaves every slot's `ViewCard` null and makes `Cleanup` throw), `View.Instance.ShowBoard(...)`, `GoToCardGainRewardScreen()`. Arriving from the map leaves `OverworldCamera` on (same depth), so disable it before a capture, and wait a call or two for the transition to finish.
- **Ritual reward** (`3DAreas/RitualRewardArea`): the same altar, scaled (37.8, 21.21, 40) so the 2 x 2 rituals fit inside the key band; the holders didn't move. It mostly opens after a temple (also events and the tutorial's trinket), so its `RewardGround` has `FollowLastFight` off and always shows the Temple board, whose carved arena outline frames the altar. Camera at 70 degrees, 66 units from the ritual centre, so the altar sits between the CURRENT / NEW labels and Continue. Ritual text lies flat on the altars: a lower camera angle does not make it bigger, only the screen space between the labels and Continue does.
- Refitting after a camera move: raycast the camera's viewport corners onto the ground plane (area y 17.34), size the quad 1.1 x the far edge wide and half as deep, centre it between the near and far edges, and put the torches 12 units outside the far edge's half width.
- **Ground orientation:** the combat board's Plane shows its texture with u running toward -x and v toward the camera; the reward quads are turned (90, 180, 0) to match. At (90, 0, 0) every board showed upside down. The upside-down inscription at the far edge of some boards (Archiereus) is painted that way: it faces the opponent's side in combat too.
- **Trinket reward** (`3DAreas/TrinketRewardArea`, a much smaller area: the trinkets are 0.88 apart at y 1.9): the altar at uniform scale 1.58 (3.0 wide), its panel top at 1.87, centred at z 0.065 so the pucks sit in the middle of the panel; camera 70 degrees, 2.43 from the panel. It follows the last fight (the Archiereus fight leads here). The old `Altar`, `CarpetHolder (1)` and `BackgroundFloor` are inactive.
- **Starter bundles** (`3DAreas/StarterBundleArea`): the three bundle rows fill the frame, so the camera (84 degrees) is unchanged and the altar is sized just past the rows (scale 35.5, 21.21, 48: depth stretched 1.35, the most of any screen), its far and near bands under the title and Continue. Run start, so `FollowLastFight` is off (Temple board): `View.CurrentBoardStyle` would still hold the previous run's last fight.
- **Temple** (`3DAreas/TempleArea`, `TempleHandler`, small units like the trinket area): the altar at uniform scale 2.25, panel top 1.93 (cards land at 1.96), centred at z -0.137 so the card row sits in the middle of the panel; camera 70 degrees, 3.36 away. Always the Temple board. The cards still fly in from `OffScreenLocalOffset` (6 up, 2 back), which stays above the frame. `EndTorch`, the old `Altar` and `BackgroundFloor` are inactive.
- **Market** (`3DAreas/ShopArea`, `ShopHandler`): the stock (price pucks, trinkets, two card rows) and the lyre lie on a slope tilted 8.54 degrees toward the camera (the old `Carpet2`'s tilt), so the altar is tilted the same: rotation (-8.54, 0, 0), scale (1.45, 1.45, 1.24) so the panel fits the stock and lyre closely, panel centre (-0.28, ~1.71, 1.41). The ground quad and torches lie on the altar's tilted base plane. Camera keeps its 55 degree angle, 1.67 from the panel centre, x moved to -0.28 to centre the altar. Always the Temple board. `Loom`, `Carpet2`, `BackgroundFloor`, `RightTorch (1)` and `EndTorch` are inactive. Clicks are the shop's own raycast from `ShopCamera`; the altar has no collider, so it never blocks them.
- **River Styx** (`3DAreas/StyxArea`, `StyxHandler`): one altar (scale 33.6, 21.21, 29.4, panel top 28.58, centre z -6.8) holds the deck grid (6 columns, 5 rows visible), the trinkets and the rituals (3 rows visible), with 2-unit gaps between the groups. The ground is The Gate board (`FollowLastFight` off), whose river runs along the far edge at the top of the frame. Camera at 70 degrees (it was 71.77), position (0, 64.76, -21.14), fitted so the altar's near corners stay on screen; cards came out about 8% smaller than on the old carpets. The grid has `ViewCardScroller.ClipToHeight` on and `StyxHandler` shrinks ritual rows outside the visible rows, so long decks and ritual lists scroll a row at a time without hanging off the altar. `Altar`, `Carpets` and `BackgroundFloor` are inactive.
- **Key band:** the sculpt carves the band as uneven nested squares and Meshy's texture doesn't follow them (splotches up close), so every `RewardAltar` root has an `AltarKeyBand` that draws four flat strips just above the carved tiles (between the rosette corners, which stay the sculpt's) with a running key, plus a thin black skirt on their edges. It rebuilds for the altar's current scale, repeating the key a whole number of times per strip with near-square cells, so uneven altar scales don't stretch it. Band extents (native units) came from a top-down height map of the mesh. Texture `RewardAltar_KeyBand.png` from `Tools/Altar/key_band.py`; materials `RewardAltar_KeyBand.mat` / `_KeyBandSkirt.mat` (copies of `RewardAltar.mat`). A new altar copy needs the component and both materials.

## Ritual select screen (`RitualRewardHandler`)

- Dropping a ritual into a new holder plays `AudioHandler.PlayStoneDrag` (`Resources/Audio/SFX/Rituals/StoneDrag`, rendered by `Tools/Audio/build_stone_drag.py`); a ritual released back where it was is silent.
- On Continue, every ritual the player had when the screen loaded that ends up in a reward holder burns in tribute (the temple's `VfxLibrary.FireBrushStrokes`) before the screen moves on (`Tribute` inspector fields). The fire is tuned for card-sized anchors, so it plays on a child anchor scaled by the ritual's collider width / `cardWidthForFire`. Burned rituals stay hidden (renderers and lights off) until the next `Load`, because the screen may still be fading out when `Cleanup` runs.
- **Starting devotion / Gifts of the Styx clicks:** `MenuSelectionHandler.Activate(..., blockAfterClick, showCardPopups)`. Screens whose clicks only select or toggle pass `blockAfterClick: false`, so quick clicks between choices aren't eaten by the 0.35 s `InputGuard` block; `showCardPopups` shows the full card popup (and any card it names) for a hovered `ViewCard`, which needs the cards' colliders on (`StarterBundleBucket` loads them with colliders).

## Place identity (2026-12-10, `Docs/StyleGuide.md` "One altar, a different place each time")

The altar stays the same; each screen's place is built round it: its band, its light, one low prop on the floor beside
it and a sound bed (`AreaAmbience`, see `Assets/Scripts/Audio/CLAUDE.md`). Decision log with the alternatives tried:
`Claude/AreaIdentity/DecisionLog.md`.

**Props must be low.** Every area camera looks steeply down with a 60-degree lens and the altar fills the middle, so
props stand at the frame edges, where tall things splay outward and read as toppling (tall burners, a tropaion and a
hekataion were all tried and dropped). Squat or flat objects (bowls, a shield lying down, a dish) read well. Place
them by casting from the area's camera at the screen point you want onto `RewardGround`'s plane (the shop's floor is
tilted 8.5 degrees), and size them in the area's altar units: the areas are built at very different scales (the ritual
reward's altar is 16.8x the temple's). Meshy props share the reward altar's material setup, but a bowl facing the main
spot needs a darker tint or the grading saturates it.

- **Temple + ritual reward = a sanctuary** (`TempleArea/Sanctuary`, `RitualRewardArea/Sanctuary`): laurel band
  (`Tools/Altar/laurel_band.py`), two low burners of coals (`MeshyImports/TempleBurner`: emission map cut from the
  texture's ember pixels, tint 0.25/0.185/0.155, `EmberLight` 0.9 with a `TorchFlickerLight`, toggled after changing
  the intensity because it captures its base in `OnEnable`).
- **Market = the Fates' stall** (`ShopArea/Stall`): guilloche band (`Tools/Altar/guilloche_band.py`, two threads
  twisting, the heartstrings), a black-glaze basket of the Fates' wool in the top-left corner (`MeshyImports/FatesBasket`,
  tint lightened to 0.72/0.64/0.57 so the wool reads cream). No lamp: a moving light would move on the cards.
- **Starting devotion = Hecate's crossroads** (`StarterBundleArea/PlaceProps`): keeps the key band (Hecate is the
  key-bearer); Hecate's supper, a dish of cakes, eggs and a lit lamp in the left margin (`MeshyImports/HecateSupper`,
  flame lit by an emission map, tint 0.42/0.36/0.33). `LampLight` is only 9: at 40 it turned the dish and floor red.
- **Card + trinket rewards = the fight's aftermath** (`CardRewardArea/PlaceProps`, `TrinketRewardArea/PlaceProps`):
  key band; fallen arms (shield face up, crested helmet, broken spear; `MeshyImports/FallenArms`) at the left edge.
- Edit-mode renders differ from play: the grading saturates warm props and lights, so judge colour in play mode.

The **River Styx landing** (`3DAreas/StyxArea/StyxLanding`, scene objects):
- **Wave band:** the Styx altar's `AltarKeyBand.BandMaterial` is `RewardAltar_WaveBand.mat` (texture from
  `Tools/Altar/wave_band.py`: a running wave on the key's rails and grid, so `PeriodPerWidth` stays 8/9). Any altar can
  take another band the same way: a band material copy with a new texture.
- **RiverLight:** a cold, muted teal point light (0.34, 0.62, 0.62), 5000 at local (0, 45, 70), range 130, behind the
  river: it washes the bank and the far band, the warm main light still leads on the cards. At (0, 24, 30) it made a hot
  spot on the water. The river itself sits under the title plaque, so the place shows in the margins.
- **MistLeft / MistRight / MistRiver:** `AmbientStrokes` boxes of Foam strokes at the altar's foot (y 18-21), opacity
  0.03-0.07, drifting +x with the river. The altar body hides the strokes behind it.
- **MooringPost:** Meshy sculpt `Assets/MeshyImports/StyxPost` (concept `Claude/AreaIdentity/Styx/StyxPost_concept_a.png`,
  made with the reward altar concept as the style reference; GLB converted with `meshy_glb_to_fbx.py`, decimated to 40k
  tris). The model child is offset so the root sits on the ground; scale 7.4 keeps its top (local y 31.3) under the
  flood anchor (y 32), so the crossing still covers it (checked mid-flood). `LanternLight` is a faint cold spill (30):
  stronger, it lights the post's glossy side teal instead of the lantern.
- Edit-mode renders of `StyxCamera` show the placeholder Temple ground: `RewardGround` swaps in The Gate only at runtime.
