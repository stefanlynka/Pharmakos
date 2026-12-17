# Hubris (prototype)

The design is in `Docs/Hubris.md`; its last section says what the prototype builds and how it is switched. The system
is **Hubris**; the moment a turn crosses the line is a **Hecatomb** (the player-facing word), so the classes for that
moment keep the name (`HecatombCrossAction`, `HecatombMomentAnimation`, `QueueHecatombMoment`).

It is on in every run in the editor and dev builds, off in the test chamber until its row switches it on, and off in
release builds unless `HubrisSettings.InReleaseBuilds` is ticked.

## Files

| File | Role |
|---|---|
| `HubrisSettings.cs` | ScriptableObject with every number (line, step, god health, sting volumes, on in runs / release). Asset: `Resources/Content/Hubris/HubrisSettings.asset`. `Get()` loads it (main thread only). |
| `HubrisRules.cs` | Static rules and state: the count, line, sated gods, Ire, arrival, rival table, god colours; run start, save and fight-end hooks. |
| `HubrisActions.cs` | `HecatombCrossAction`, `GodStrikesAction`, `GodSweepAction`, `GodArrivesAction`. |
| `HubrisAnimations.cs` | Their animations, the shared banner, `HubrisSounds`, and `TogetherAnimation`. |
| `HubrisGods.cs` | Placeholder god decks and entering followers; `Dress` turns the enemy into the god; portraits. |
| `HubrisHud.cs` | The counter and the Ire tint. Prefab `Resources/Hubris/HubrisHUD`, loaded by `Ensure()`. |
| `HubrisLog.cs` | Dev-only CSV of every player turn and Hubris event at `Claude/Hubris/hubris_log.csv`. |

Tools: `Tools/Hubris/hubris_report.py` (summarises the log), `Tools/Hubris/make_sprites.py` (skull, pip and vignette
sprites), `Tools/Audio/build_hubris_sounds.py` (the two stings, with a synthesised formant choir; `--no-choir` builds
plain brass versions).

## Hooks into the game

These are the only places outside this folder that know about it:
- **`Controller.StartGame` / `LoadTutorialNew`:** `HubrisRules.OnRunStart(testChamber)` reads the settings and resets the
  run's state. `LoadLevel` calls `OnFightStart`.
- **`Controller.CheckForPlayerDeath` / `BeginOpponentDefeatFade`:** `OnFightEnded(won)` logs the result (and the
  winning turn, which never reaches end of turn). They also wait while `HoldsEnemyDeath`, as does
  `HoldCombatCardsForDefeat`.
- **`RunSave.Capture` / `Apply`:** `WriteSave` / `ApplySave` (`hubrisCrossings`, `hubrisSatedGods`, `hubrisBestTurn`).
- **`Ritual.Play`:**
  - Reads the cost before paying (after reductions, Gold excluded), then calls `OnRitualPaid`, which counts real human
    activations on the live state whether Hubris is on or not (the log needs them) and only crosses when it is on.
  - On a crossing, it queues the `PlayRitualAction` without evaluating (`startEvaluating: false`), then queues the
    `HecatombCrossAction`. So HECATOMB plays right after the ritual and ahead of anything the ritual sets off, such as
    the end of turn a kill causes.
- **`Player.DoEndOfTurnActions`:** calls `OnHumanTurnEnded` (logs the turn, resets the count).
- **`Player.ChangeHealth`** (live Player2 only): calls `OnEnemyHealthChanged`. A kill during the Ire calls
  `Controller.TryEndTurn()` once. The `humanTurnEnding` flag stops a second call when the kill happens inside
  end-of-turn effects.
- **`EndTurnAction.Execute`:** on the human's end turn with the Ire pending, `TryQueueArrival` queues strike → sweep →
  arrival and returns before the turn ends. `GodArrivesAction` adds a fresh `EndTurnAction(human)` last, so the god's
  turn comes next.
- **`Controller.HandleDevHotkeys`:** Ctrl+Shift+H. **`TestChamberControls`:** the Hubris row; the expanded legend moves
  right of the counter while Hubris is on.

## Gotchas

- **Player2 is reused, not replaced.** `HubrisGods.Dress` does the following to the same `Player`, then loads the
  god's details and deck:
  - unapplies its effects and clears its delayed actions;
  - removes its hand, deck, graveyard and ritual IDs from `TargetsByID`.

  Anything that adds per-player state must be reset there too, or the god inherits the old enemy's.
- **The rules run ahead of the animations.** By the time the strike animation plays, `GodFight` is already true and the
  god's turn may be underway in the model. The HUD follows the animations, not the rules: `ireShown`, `godShown` and
  `descending` are set by `OnHecatomb`, `OnGodDescends` and `OnGodArrived`. Do the same for any new arrival visual.
- **Settings are read on the main thread only.** `HubrisRules` caches `LineStep`, `GodHealth` and `GodHealthStep` at
  run start and on load, because simulation (AI planning, DuelSim) runs on worker threads and must not load assets.
- **Changing the settings asset in play mode changes the asset.** It's a ScriptableObject: a value set from code in
  play mode stays after play mode ends. Set it back.
- **Rewards after a god fight are the original enemy's.** `CurrentEnemy` never changes. The test enemy has none, so the
  reward screen is empty in the test chamber.
- **The sweep is not a death.** `GodSweepAction` removes followers like an elopement: no On Death effects, no Bone, no
  death counts.
- **`TogetherAnimation` plays its children directly, not through the queue.** The queue moves on after `handOver`
  seconds even while they finish. Don't put animations that must block in it.
- **The counter's layout:** the plaque sits above the upper altar because popups open to the right of followers and
  altars; on the right side, the end followers' popups covered it. Above 15 the marks become pips (`maxSkulls`,
  `pipsPerRow`); empty pips are dimmed by `emptyPipAlpha` because the canvas blends in linear space and faint fills
  read brighter than their alpha.

## Testing

- **Cross:** in play mode, `Controller.Instance.StartTestChamber()`, then `HubrisRules.SetEnabled(true, 8)` and set
  Player1's four offerings to 10. Cast `Player1.MajorRitual.Play(Player2.BattleRow.Followers[0])` twice: Zeus costs 4,
  so the second cast crosses.
- **The kill path:** make the second cast `MajorRitual.Play(Player2)`. The test enemy has 1 health.
- **A run:** `Controller.Instance.StartGame()` gives line 50; enter a node with
  `BeginEncounterFromOverworldNode(node)` (find a `Combat` node at `R == 1`). The counter is hidden until you have a
  ritual.
- **The soak bot** logs as mode `soak`. To make it cross, lower `HubrisSettings.StartingLine` (to about 8) before
  `SoakBot.Begin`, and set it back to 50 afterwards.
- **Time animations from `View.Instance.AnimationHandler.AnimationActionQueue` transitions.** A loop of
  `ScreenCapture.CaptureScreenshot` calls runs well behind its `WaitForSecondsRealtime`, so contact sheets overstate
  the gaps.
- **Don't restart the test chamber while the god (or any AI) is mid-turn.** Its leftover animations throw in
  `ViewHandHandler.RemoveCard`. Wait for your turn, or restart play mode.
