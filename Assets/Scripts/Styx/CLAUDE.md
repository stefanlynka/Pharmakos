# Styx / Status screen notes

- **The status screen is a prefab** (`Assets/Prefabs/StatusScreen.prefab`) instanced in `GameScene`. Edit layout in the prefab, not the scene. The scene instance overrides the two tab labels' `fontSize` (15.55); the labels use auto-size, so that override is inert. Don't fight it by editing the scene.
- `StatusScreenHandler` only builds the side sections at runtime: each is a `RawImage` that `ContentScrollView` renders a 3D section into, with a clone of `SectionFrameTemplate` (plaque frame, Fill Center off) stretched over it. Heartstring pips are clones of `HeartstringPipTemplate` in `HeartstringPips`. Titles, subtitles and the Styx tint are inspector fields.
- **No Styx, no tabs:** in the First and Second Descents both tab buttons are hidden and nothing is recorded
  (`Descents.HasStyx`).
- **Styx tab look:** `ContentScrollView.SetBackdropTint` multiplies the carpet backdrop (main view and side-section copies) through a `MaterialPropertyBlock`. `ContentScrollView.Clear`/`Show*`/`Hide` reset it to white, so the deck viewer and play history never inherit it; call it after showing content.
- Side sections stretch their copy of the carpet (`ContentScrollView.SideCarpetWidthScale`) so the carpet's meander borders stay out of their narrow views.
- **Styx area layout** (the reward altar, see `Assets/Scripts/Rewards/CLAUDE.md`) is scene overrides on the `StyxArea` prefab instance. **Don't run Pharmakos → Setup Styx Area**: it deletes and re-clones the decor from `CardRewardArea` and rebuilds the camera, grid and containers, undoing the altar layout.
- Rows outside the visible window shrink away instead of hanging off the altar: the deck grid through `ViewCardScroller.ClipToHeight` (each wheel step is then exactly one row, and the scroll range is rounded up to whole rows, so it never rests on a half-shrunk row), the rituals through `StyxHandler.ApplyRitualVisibility` (hidden rows are deactivated, so their spot lights go out too).
- **Crossing** (`StyxHandler.CrossStyxRoutine`) runs on the flood's own clock (`StyxFloodVfx` timings, see
  `Assets/Scripts/VFX/CLAUDE.md`): surge sound at once; shake and the under-water bed at `FloodCrashTime`; the deck,
  rituals and trinkets swap halfway through the drowned hold (nothing shows through then); the drain sound as it starts;
  Choosing once 85% of the drain has crossed. Hold, sweep times, shake and the three sounds' clips and trims are
  inspector fields under Flood / Flood Sounds. `FloodUnder` is rendered to fit the default timing (crash to drain,
  `FLOOD_UNDER_SECONDS` in `Tools/Audio/build_flood_sounds.py`): re-render it if the hold or sweep times change much.
- **The hammer (Gates Beyond) is closed** during fights, and from the last boss before the Styx until the crossing, its
  rewards included: the river takes everything you carry, so there it would trade things already lost.
  `Controller.GetHammerState` decides; the Status screen's hammer text says why (inspector fields). That boss's floor is
  `Acts.LastBossBeforeStyxFloor` (22, or 11 on the map without an act two), and the Status button is hidden on the map there.
- **Gifts of the Styx and the trinket unlock** (`3DAreas/StyxTrinketArea`, `StyxTrinketUnlockArea`) stand on the reward altar with a wave band, with `StyxLanding` (river light, mist, mooring post) for the place. The old `Altar`, `CarpetHolder (1)`, `BackgroundFloor` and torches are inactive, not deleted. `TrinketUnlockHandler.Show` fills the name and description on the `Details` plaque.
