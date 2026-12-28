# Shop (market) notes

## The Fates' loom (2026-12-11)

The market is an upright loom seen straight on (`3DAreas/ShopArea/LoomShop`, scene objects; the old altar, ground,
price pucks and loom model are inactive, not deleted). The stock hangs on threads in front of the half-woven carpet.

- **Camera** `ShopCamera`: local (0.27, 2.6, 0.28), level, FOV 35, solid black background (the back wall is darkness).
  The frame is 3.05 x 1.716 units at the item plane (z 3.0); the camera is offset +0.27 so the carpet sits left of
  centre and the right column holds the lyre and the buttons.
- **Carpet** (quad, z 3.10, 2.1 x 1.48, top edge at y 3.10) and **Warp** (transparent quad above it, 0.55 tall):
  textures from `Tools/Shop/loom_textures.py` (`Resources/Models/Materials/Shop`). The two share their x layout: warp
  threads above the thin terracotta borders are terracotta, the rest dark, so the carpet reads as woven from them.
  Change border width/offset in the script and both follow. The border colour is darker than the altar terracotta
  (lit full-size it shouted over the cards). `LoomCarpet.mat`'s base colour is slightly cool to offset the warm
  grade and lights, which turned the charcoal weave maroon.
- **Structure**: `Crossbar` and two `Upright` cylinders (black glaze, `LoomBand.mat` key band rings). The bars are
  weathered the pottery's way (`LoomPostWear.png` from `loom_textures.py`: brownish brushing along the length, fine
  scratches, bare-clay specks, more wear toward the ends; alpha is smoothness, read from the albedo alpha):
  `LoomPostWorn.mat` (uprights, tiling 1 x 2) and `LoomBarWorn.mat` (crossbar, 1 x 6), tiled so the specks stay round
  on each bar's proportions. Plain `LoomPost.mat` stays on the lyre stand, which has no UVs.
- **Stock layout**: the card placeholders under `ShopItems/CardContainer/Row1` (2, the upper row's outer slots) and
  `Row2` (6) and the three `TrinketContainer` ViewBuffs (scale 0.056, smaller than the altar layout's 0.08) all face
  the camera (rotation 0). Rows are staggered (pitch 0.3115; the lower row sits under the upper row's gaps) so no
  thread crosses an item; each item hangs at a slightly different height. Slot order = Row1's children, then Row2's.
- **Threads** (`LoomShop/Threads`, `HangingString`): one per card slot, one pair per trinket (one thread per
  heartstring). Each sits just above its item's top edge (trinket pairs at the rim) and rises past the frame top.
  Drawn with Graphics.DrawMesh, so they show in edit mode. `ShopHandler.CardStrings` / `TrinketStrings` hold them in
  slot order. Hovering an affordable item lights its threads with the lyre's own `HeartstringGlowing` material.
  **If you move an item placeholder, move its thread with it** (placeholders are destroyed at Awake; the threads
  don't follow them at runtime).
- **Buying**: the item is drawn up its thread (`BuyLift` over `BuyDuration`, easing in) while the thread shortens,
  slipping `BuyRecede` back toward the carpet so it passes behind the items above. Then the card returns to the pool
  / the trinket slot is hidden and put back. Leaving the shop mid-lift finishes it at once (`FinishAllLeaving`).
- **Entrance** (`ShopHandler` Entrance fields): `BeginShop` runs under the black of the screen change; the camera
  starts `CameraPullback` back and glides in, and every item starts `DropHeight` up its thread and is lowered in at its
  own time (dipping past its place and settling). `EndShop` puts the camera and threads back. The camera's rest
  position is read in `Awake`, so move `ShopCamera` in edit mode, never by code.
- **Sway and hanging**: each thread swings gently about its top, out of frame (`SwayDegrees`, `SwayPeriod`, own phase
  per thread), and `HangingString.Lift` raises it for the entrance. Items on display are placed every frame at their
  rest pose + `HangOffset()`, so **code that moves a displayed item must go through the thread**, not the item.
- **Pluck**: a thread that lights under the cursor plays `AudioHandler.PlayThreadPluck` (harp notes in the strum's
  key, rising left to right across the loom; a trinket's pair plucks two neighbouring notes). Rendered by
  `Tools/Audio/build_thread_pluck.py`; volume `AudioHandler.ThreadPluckVolume`.
- **Can't afford it:** the item doesn't light on hover, and clicking it swings it on its thread (`HangingString.Jolt`) with the
  lowest pluck an octave down (`AudioHandler.PlayCannotAfford`, `CannotAffordVolume`).
- **Lit strings** share `HeartstringGlowing.mat` with the lyre (warm gold emission ~3.2; at 42 it blew out to white),
  and the lyre's resting strings are `Heartstring.mat` (soft gold). Both are only used by the lyre and the loom.
- **Light**: the main spot now faces the loom from in front and above (intensity 4.5, warm); the two torches stand
  below the frame (their braziers filled the bottom corners at first) and light the carpet from below; `LyreLight`
  lights the lyre in the dark right column.
- **Lyre**: `LyreAndShears` stands in the right column (local y 2.61), `PlayerLyre` turned 8 degrees (upright, facing
  the camera). It rests on `LyreStand` (child of `LyreAndShears`, so they move together): a turned black-glaze column
  on a tripod with a curved cradle under the soundbox, built by `Tools/Blender/build_lyre_stand.py`
  (`Resources/Models/Meshes/LyreStand.fbx`, materials `LoomPost` + `LyreStandLine`). Its foot is behind Continue.
- **Title** (`ShopScreen.prefab/ShopText`): anchored bottom centre at x -170 (under the carpet), scale 0.62. Its `Price` line
  says what the threads mean (one heartstring each); reword it if the threads stop being the price.
