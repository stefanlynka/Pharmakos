# The three Descents

How far down a run goes: act 1 (First), acts 1 and 2 (Second), or all of it with the Styx and the Throne (Third). Winning one
ends the run and unlocks the next for good. Design: `Docs/Design/StoryAndActs.md`, section 8. Switch: `ActSettings.Descents`
(needs act two on). Off, every run is `Descent.None`: the whole road, no menu, as before.

| File | Role |
|---|---|
| `Descents.cs` | Which one this run is, what that leaves out (`HasActTwo`, `HasStyx`), which boss ends it (`EndsWith`), the unlocks. |
| `DescentMenu.cs` | The menu over the altar. Every text is in `Prefabs/DescentMenu`, instanced under `StartScreen`. |

## Where it acts

- **Starting:** `MainMenuAltar.Commit` holds the New Run card in the groove while the menu is up, then
  `Controller.GoToStarterBundleScreen(descent)`. The Descent is set before the devotions, since the boons offered depend on it.
  The tutorial is always the First.
- **The map:** `OverworldMapController.SetRoad` shows `ActTwoObjects`, `RiverObjects` and `ShortMapObjects`, moves the one
  `EndTorch` behind the last boss (play mode only), and the camera's limit follows `Acts.LastFloor`. `OverworldLegend` drops
  its Styx row.
- **No Styx:** `StyxRunState.Record*` do nothing, the Status screen has no tabs, `Acts.LastBossBeforeStyxFloor` is never
  reached (so the hammer stays open), and What You Leave Behind isn't offered.
- **Act 1's boss** gives its boon in the Second and Third (`BossBoons.GivenBy`), only after a fight that was just won:
  `CurrentEnemy` stays the last one fought through temples and shops.
- **Winning:** `Controller.ApplyPostEncounterProgression` settles it first (`NoteWin`, save deleted), then shows the boon, then
  Success (`SuccessScreen.Words`; `None` keeps the scene's own text).

- **Opening words:** `DescentMenu.Openings`, shown on the same overlay after choosing (`Choice` hides, `Opening` fades in), the first
  time each is chosen on this machine (PlayerPrefs `DescentOpeningSeen_<n>`; *Always Show Opening* for reading them over). The
  closing words are `SuccessScreen.Words`.
- **The demo** (`ActSettings.IsDemo`: its *Demo* box, off by default, or `PlaytestMode`): `Descents.On` whatever the other switches say, only the First is open
  (even with *All Descents In Editor*), the menu shows each plaque's `FullGameSide`, and `SuccessScreen` uses `DemoWords` and
  its wishlist button. `NoteWin` still saves the unlock, but `JustUnlocked` stays None. An older save (`None`) plays on to the
  Throne and ends on the scene's own text. `ReleaseBuild.Preflight` says which kind of build it is.

## Things to know

- **Saves** hold `descent`; 0, or missing in an older save, is `None`, so an old run keeps its whole road.
- **The unlock** is PlayerPrefs `DescentUnlocked`. The first time it's asked for, `EarnedBefore` opens what the player had
  already reached: any act 1 boon the Second, any act 2 boon or having met the Throne the Third.
- **Testing:** in the editor all three are open (`ActSettings.AllDescentsInEditor`). To play the unlocks, turn that off and use
  the asset's context menu, *Lock Descents And Boons Again* (it also forgets this machine's boons).
- **To end a fight from a script** use `Player2.ChangeHealth`, not `Health = 0`: the Unseen only stands up through the first.
