# Boss boons

What a boss gives for good: beat it once and its boon can be brought into later runs, one per run. Design:
`Docs/Design/StoryAndActs.md`, section 7. Switch: `ActSettings.Boons` (needs the bosses on). Off, the game has only the two
old Styx trinkets, taken or left one by one, and the river swaps every trinket.

| File | Role |
|---|---|
| `BossBoons.cs` | The list (boss, map node, unlock key, trinket), what the altar offers, unlocking, The Road Not Taken's draw, which bosses a map leaves out, what crosses the Styx, What You Leave Behind. |
| `BoonTrinkets.cs` | The six trinkets. Their effects do nothing in a fight: the screens ask `BossBoons.Carrying<T>()`. |
| `Watchman.cs`, `WatchmanLabels.cs` | Decides what waits on the hexes ahead (`OverworldMapNode.Waiting`, saved) and names it on plaques authored under `OverworldMapController/WatchmanLabels`. |
| `SerpentMemories.cs` | The Serpent's story, one memory per event, words in `Resources/Content/SerpentMemories`. How far it's told is in PlayerPrefs, between runs. |

## Where each one acts

- **What the Serpent Saw:** `OverworldMapController.IsNextStop` (the last stop's type is saved as `lastStop`, since a finished
  hex goes blank) and `EventHandler.CloseKraterEvent`.
- **The Watchman:** `OverworldMapController.LookAhead`, then `BeginRandomEvent` / `SetupNextCombatEnemy` take `node.Waiting`.
- **Three Judgments:** `CardGainRewardHandler`. **Two Faces:** `Controller.GoToGodReward`. **What You Leave Behind:** the shop,
  `TrinketRewardHandler` and the starting devotions (held until the run starts, since that empties the Styx).
- **The Road Not Taken:** a second step on the altar screen; `ActBosses` leaves the drawn boons' bosses out.

- **An act's boss** also gives its boon mid-run: act 1's in the Second and Third Descents, act 2's in the Third, then a trinket pick that crosses the Styx (`BossBoons.GivenBy`, `GivesTrinketPick`, `Trinket.GivenByBoss`; see
  `Assets/Scripts/Descents`). `TrinketUnlockHandler.Reveal` picks the title and the plaque under it: unlocked, given, or both.

## Things to know

- **A plaque never lies:** what's waiting on the hex comes before `FORCED_FIRST_EVENT` / `FORCED_FIRST_ENEMY`, which apply
  again after Continue.
- **Foresight doesn't touch `MetaRNG`:** each hex has its own seed, so the run's order of draws is the same with the boon.
- **The move border is an outline effect drawn over everything**, plaques included. Keep them inside their hex.
- **Testing:** the Serpent's reach only shows with `OverworldMapNode.DevMoveAnywhere` off. Every boon is pickable in the
  editor (`ActSettings.AllBoonsInEditor`). The test chamber unlocks nothing.
- **Never leave `Time.timeScale` changed when play mode stops:** the editor keeps it in `ProjectSettings/TimeManager.asset`.
- **The Watchman explains its names:** hovering a named hex shows `Watchman.Describe` (an enemy's Compendium caption, or what
  each of an event's choices gives), and right-click opens `Watchman.PageOf`. `OverworldMapController.Update` drives it.
- **Icons are the boss's portrait**, full bleed in the trinket ring with a thin gold line, so a boon never looks like an
  ordinary trinket on white marble. `python3 Tools/Art/boon_icons.py` makes them; crops are in its table. The older painted
  icons (`Tools/Art/specs/boons`) are retired.
