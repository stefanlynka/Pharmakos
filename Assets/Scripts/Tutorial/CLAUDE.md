# Tutorial

- `TutorialScript.Beats` holds every prompt. **Saves store finished beats by list index, so add new ones only at the end.**
- `TutorialDirector.Raise(trigger, encounter, arg)` plays the matching beats; `TutorialCombatScript` scripts the two
  tutorial fights (`TutorialCombat1` / `2`); `TutorialPresenter` shows the prompts, `TutorialSpotlight` finds what to light.
- The rules run ahead of the animations. A prompt about something the player must first see goes in the animation queue
  with a `TutorialCueAction`, not a direct `Raise`.
- **The second fight shows a Twist of Fate:** the enemy plays one on its first turn (`TutorialCombatScript.TwistComesNow`, called
  from `AIPlayer.StartTurn`), and two prompts follow on the player's next turn, lighting its new icon (`TutorialFocus.EnemyBuffs`).

## The guaranteed first Hecatomb (`TutorialHecatomb.cs`)

Only while Hubris is on; with it off (release builds, for now) the old tutorial plays unchanged.

- **Flow:** `TutorialCombat2` arms it, if the player has a ritual. On turn 4 the altars fill with enough for the ritual to
  reach the tutorial's line. An enemy that would die sooner stays at 1 health and the altars fill at once
  (`LimitEnemyLoss`, from `Player.ChangeHealth`). The gift returns every turn until the Hecatomb is made.
- **The god** is `HubrisGods.TutorialTier` (-1): always Ares, weak, no rituals, no Twist of Fate (the player has only
  Zeus's rituals, so Ares is the jealous one). The win gives a
  regular trinket pick (`GodRewards.LessonTrinkets`, none of them for sale at the tutorial market), then the fight's cards.
- **It doesn't count:** Crossings, sated gods and beaten gods stay empty, so the next line is the run's normal first one.
  The road after the two scripted fights follows normal Hubris rules.
- **Prompts:** `RitualReady` and `EndTurnHovered` are held back during the Ire and arrival, and HECATOMB clears any prompt
  still showing or waiting; otherwise one sits on top of it.
- **Numbers:** `HubrisSettings`, "The first Hecatomb"; his deck is `aresTutorial` in `HubrisGods.cs`.
- **Test it:** in play mode `Controller.Instance.LoadTutorialNew()`, `SetRituals(new ZeusMajor(), new ZeusMinor())`, then
  `BeginEncounterFromOverworldNode` with the `TutorialCombat2` node. Real attacks go through
  `PreAttackWithFollowerAction`; `AttackWithFollowerAction` alone doesn't use up the attack.
