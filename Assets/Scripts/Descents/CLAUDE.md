# The three Descents

How far down a run goes: act 1 (First), acts 1 and 2 (Second), or all of it with the Styx and the Throne (Third). Winning one
ends the run and unlocks the next for good. Design: `Docs/Design/StoryAndActs.md`, section 8. Switch: `ActSettings.Descents`
(needs act two on). Off, every run is `Descent.None`: the whole road, no menu, as before.

| File | Role |
|---|---|
| `Descents.cs` | Which one this run is, what that leaves out (`HasActTwo`, `HasStyx`), which boss ends it (`EndsWith`), the unlocks. |
| `DescentStair.cs` | Choosing one: the altar slides back off a stair, the camera goes down it, the landings light. Scene object `3DAreas/MenuTemple/DescentStair`. |
| `DescentLanding.cs` | One landing: its words (open, locked, full game) and its fires. |
| `DescentMenu.cs` | The opening words (`ShowOpening`). Its plaques are the old menu, used only if `MainMenuAltar.DescentStair` is empty. Texts in `Prefabs/DescentMenu`, instanced under `StartScreen`. |

## Where it acts

- **Starting:** `MainMenuAltar.Commit` burns the New Run card, runs `DescentStair.Choose`, then `DescentMenu.ShowOpening`, then
  `Controller.GoToStarterBundleScreen(descent)`. None from the stair (Back, Escape) deals the hand again. The Descent is set before the devotions, since the boons offered depend on it.
  The tutorial is always the First.
- **The map:** `OverworldMapController.SetRoad` shows `ActTwoObjects`, `RiverObjects` and `ShortMapObjects`, moves the one
  `EndTorch` behind the last boss (play mode only), and the camera's limit follows `Acts.LastFloor`. `OverworldLegend` drops
  its Styx row.
- **No Styx:** `StyxRunState.Record*` do nothing, the Status screen has no tabs, `Acts.LastBossBeforeStyxFloor` is never
  reached (so the hammer stays open), and What You Leave Behind isn't offered.
- **An act's boss** gives its boon when the run goes on past it: act 1's in the Second and Third, act 2's in the Third (`BossBoons.GivenBy`). Act 2's also gives a pick of three trinkets after it (`GivesTrinketPick`). Only after a fight that was just won:
  `CurrentEnemy` stays the last one fought through temples and shops.
- **Winning:** `Controller.ApplyPostEncounterProgression` settles it first (`NoteWin`, save deleted), then shows the boon, then
  Success (`SuccessScreen.Words`; `None` keeps the scene's own text).

- **Opening words:** `DescentMenu.Openings`, shown over the chosen landing (its words sink, `Opening` fades in), the first
  time each is chosen on this machine (PlayerPrefs `DescentOpeningSeen_<n>`; *Always Show Opening* for reading them over). The
  closing words are `SuccessScreen.Words`.
- **The demo** (`ActSettings.IsDemo`: its *Demo* box, off by default, or `PlaytestMode`): `Descents.On` whatever the other switches say, only the First is open
  (even with *All Descents In Editor*), the locked landings show their `FullGameSide`, and `SuccessScreen` uses `DemoWords` and
  its wishlist button. `NoteWin` still saves the unlock, but `JustUnlocked` stays None. An older save (`None`) plays on to the
  Throne and ends on the scene's own text. `ReleaseBuild.Preflight` says which kind of build it is.

## The stair

- **Where:** the object stands at the temple floor under the altar (world (0, 988.74, 0)), going down toward +Z. `Stair` is off
  until it's needed; the altar hides the hole at rest. `Sliding` lists everything that moves with the altar: anything new put on
  or above the altar has to be added there.
- **The stone** is built by Tools > Main Menu > Build Descent Stair (`Editor/DescentStairBuilder.cs`) into `Assets/MenuTemple/Stair`.
  It also writes `TempleKrepis` and `TemplePlaza`, the temple's floor with the hole cut in it, which the scene uses in place of
  the model's own. **After rebuilding `MenuTemple.fbx` run it again** and check both still have the cut meshes.
- **The words, fires, camera path and Back button** are scene objects. The camera starts from its own resting pose and passes
  `CameraPath`'s points; the last is where the player chooses.
- **Fire is the state,** as on the starting devotion's shrines: low while a landing waits, high under the pointer, none when it's locked.
- **`TheDark`** is a black wall behind the last flight. The altar camera is an overlay, so any gap in the stair shows the combat board.
- **The words have to stay 9 px tall at 1280x800** (Tools > Display > List Small Text). They're stretched along the stair to make up
  for the slant, so moving the last camera point means checking them again.
- **The sound** is `Audio/SFX/Altar/AltarSlide.wav`, from `Tools/Audio/build_altar_slide.py`; keep its `SECONDS` and `SlideDuration` in step.
- **Driving it from a script:** `DebugPointer`, `DebugDown` and `DebugUp`, like `MainMenuAltar`'s.
- Not built: the boons in niches on the way down.

## Things to know

- **Saves** hold `descent`; 0, or missing in an older save, is `None`, so an old run keeps its whole road.
- **The unlock** is PlayerPrefs `DescentUnlocked`. The first time it's asked for, `EarnedBefore` opens what the player had
  already reached: any act 1 boon the Second, any act 2 boon or having met the Throne the Third.
- **Testing:** in the editor all three are open (`ActSettings.AllDescentsInEditor`). To play the unlocks, turn that off and use
  the asset's context menu, *Lock Descents And Boons Again* (it also forgets this machine's boons).
- **To end a fight from a script** use `Player2.ChangeHealth`, not `Health = 0`: the Unseen only stands up through the first.
