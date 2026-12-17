# Hecatomb (prototype)

The design is in `Docs/Hecatomb.md`; its last section says what the prototype builds and how to switch it on (test
chamber row 6, or Ctrl+Shift+H). It is off unless switched on, and only dev builds can switch it on.

## Files

| File | Role |
|---|---|
| `HecatombRules.cs` | Static rules and state: the count, line, sated gods, Ire, arrival, rival table, god colours. |
| `HecatombActions.cs` | `HecatombCrossAction`, `GodStrikesAction`, `GodSweepAction`, `GodArrivesAction`. |
| `HecatombAnimations.cs` | Their animations, the shared banner, sounds, and `TogetherAnimation`. |
| `HecatombGods.cs` | Placeholder god decks and entering followers; `Dress` turns the enemy into the god; portraits. |
| `HecatombHud.cs` | The counter and the Ire tint. Prefab `Resources/Hecatomb/HecatombHUD`, loaded by `Ensure()`. |
| `HecatombLog.cs` | Dev-only CSV of every player turn (prototype on or off) at `Claude/Hecatomb/turn_log.csv`. |

## Hooks into the game

These are the only places outside this folder that know about it:
- **`Ritual.Play`:**
  - Reads the cost before paying (after reductions, Gold excluded), then calls `OnRitualPaid`.
  - On a crossing, it queues the `PlayRitualAction` without evaluating (`startEvaluating: false`), then queues the
    `HecatombCrossAction`. So HECATOMB plays right after the ritual and ahead of anything the ritual sets off, such as
    the end of turn a kill causes.
- **`Player.DoEndOfTurnActions`:** calls `OnHumanTurnEnded` (logs the turn, resets the count).
- **`Player.ChangeHealth`** (live Player2 only): calls `OnEnemyHealthChanged`. A kill during the Ire calls
  `Controller.TryEndTurn()` once. The `humanTurnEnding` flag stops a second call when the kill happens inside
  end-of-turn effects.
- **`Controller`:**
  - `CheckForPlayerDeath`, `HoldCombatCardsForDefeat` and `BeginOpponentDefeatFade` wait while `HoldsEnemyDeath`.
  - `LoadLevel` calls `OnFightStart`.
  - The Ctrl+Shift+H hotkey lives here.
- **`EndTurnAction.Execute`:** on the human's end turn with the Ire pending, `TryQueueArrival` queues strike → sweep →
  arrival and returns before the turn ends. `GodArrivesAction` adds a fresh `EndTurnAction(human)` last, so the god's
  turn comes next.
- **`TestChamberControls`:** the Hecatomb row.

## Gotchas

- **Player2 is reused, not replaced.** `HecatombGods.Dress` does the following to the same `Player`, then loads the
  god's details and deck:
  - unapplies its effects and clears its delayed actions;
  - removes its hand, deck, graveyard and ritual IDs from `TargetsByID`.

  Anything that adds per-player state must be reset there too, or the god inherits the old enemy's.
- **The rules run ahead of the animations.** By the time the strike animation plays, `GodFight` is already true and the
  god's turn may be underway in the model. The HUD follows the animations, not the rules: `ireShown`, `godShown` and
  `descending` are set by `OnHecatomb`, `OnGodDescends` and `OnGodArrived`. Do the same for any new arrival visual.
- **Run state is static and not saved:** `Crossings`, `SatedGods` and `StartingLine`. Continuing a saved run loses it.
  `SetEnabled` resets it, and `OnFightStart` resets the per-fight state. Saving it means new `RunSaveData` fields (no
  version bump).
- **Rewards after a god fight are the original enemy's.** `CurrentEnemy` never changes. The test enemy has none, so the
  reward screen is empty in the test chamber.
- **The sweep is not a death.** `GodSweepAction` removes followers like an elopement: no On Death effects, no Bone, no
  death counts.
- **`TogetherAnimation` plays its children directly, not through the queue.** The queue moves on after `handOver`
  seconds even while they finish. Don't put animations that must block in it.

## Testing

- **Cross:** in play mode, `Controller.Instance.StartTestChamber()`, then `HecatombRules.SetEnabled(true, 8)` and set
  Player1's four offerings to 10. Cast `Player1.MajorRitual.Play(Player2.BattleRow.Followers[0])` twice: Zeus costs 4,
  so the second cast crosses.
- **The kill path:** make the second cast `MajorRitual.Play(Player2)`. The test enemy has 1 health.
- **Time animations from `View.Instance.AnimationHandler.AnimationActionQueue` transitions.** A loop of
  `ScreenCapture.CaptureScreenshot` calls runs well behind its `WaitForSecondsRealtime`, so contact sheets overstate
  the gaps.
- **Don't restart the test chamber while the god (or any AI) is mid-turn.** Its leftover animations throw in
  `ViewHandHandler.RemoveCard`. Wait for your turn, or restart play mode.
