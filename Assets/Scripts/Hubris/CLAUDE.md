# Hubris (prototype)

The design is in `Docs/Hubris.md`; its last section says what the prototype builds and how it is switched. The system
is **Hubris**; the moment a turn crosses the line is a **Hecatomb** (the player-facing word), so the classes for that
moment keep the name (`HecatombCrossAction`, `HecatombMomentAnimation`, `QueueHecatombMoment`).

It is on in every run in the editor and dev builds, off in the test chamber until its row switches it on, and off in
release builds unless `HubrisSettings.InReleaseBuilds` is ticked. The demo always has it (`ActSettings.IsDemo`), with only Zeus,
Ares and Apollo unless `ActSettings.DemoHasNewGods` is ticked (`NewGodsOn`, read by `ComingFor` and the Library).

## Files

| File | Role |
|---|---|
| `HubrisSettings.cs` | ScriptableObject with every number (line, step, god health, sting volumes, on in runs / release). Asset: `Resources/Content/Hubris/HubrisSettings.asset`. `Get()` loads it (main thread only). |
| `HubrisRules.cs` | Static rules and state: the count, line, sated gods, Ire, arrival, who comes (`ComingFor`), god colours; run start, save and fight-end hooks. |
| `HubrisActions.cs` | `HecatombCrossAction`, `GodStrikesAction`, `GodSweepAction`, `GodArrivesAction`. |
| `HubrisAnimations.cs` | Their animations, the shared banner, `HubrisSounds`, and `TogetherAnimation`. |
| `HubrisGods.cs` | God decks, entering followers, opening hands and Twist of Fate buffs for Zeus, Ares, Apollo, Poseidon and Aphrodite, three tiers each (`NoMajor` leaves an altar empty); `Dress` turns the enemy into the god and adds its rule (`GodRule`); portraits. Public `DeckCards` / `EnteringFollowers` / `OpeningHand` / `TwistBuffs` / `TwistInterval` / `MinorRitual` / `MajorRitual` / `GodRule` feed `DuelSim.God`. |
| `ZeusCards.cs` | Zeus's god-only cards (Docs/Design/HubrisContent.md Z2) and `ZeusTargeting` (`Tallest`; `Struck`: the N tallest, ties rightmost). Each borrows an existing painting (`IPlaceholderArt`). |
| `ZeusTallestTree.cs` | His rule: `TallestTreeEffectDef` (a start-of-turn delayed action on the god; `Bolts(god)` = 1 + his Gathering Storms) and `TallestTreeStrikeAction`, which picks its targets when it runs (`ZeusTargeting.Struck`). Also `GatheringStormTrinket`, his only Twist of Fate buff (+1 bolt, no state of its own). |
| `GodRules.cs` | `GodEffect` (base of a god's rule or Twist effect, own icon with a borrowed fallback) and `GodTwistTrinket<T>`. New Twist trinkets go in `LibrarySettings.ExcludedTrinkets`. |
| `Ares.cs` | Bloodlust, Drums of War, Eris, Dragon of Ares, and `Discord` (the quarrel Eris shares with The Golden Apple). |
| `Apollo.cs` | **Sick** (`Sickness`, `FallSickAction`, `SicknessBurnsAction`, called from `Player.StartTurn` before that player's own start-of-turn effects), the Far-Shooter, Nine Days, Chryses, Arrows of Smintheus. |
| `PoseidonAndAphrodite.cs` | The Tide and Spring Tide, Eyes Only for Her and The Girdle (Docs/Design/StoryAndActs.md section 5). Both rules implement `IMarksFollowers`, so `Acts/RuleMarks` hangs their icon over whoever they take next. Their cards (Hippocamp, Triton, Helen, Anteros) are in `Acts/ActCards.cs`. |
| `TideWater.cs` | The painted water on Poseidon's stage: reads the Tide's height and deepens or drains (view only). |
| `FallSickAnimation.cs`, `SickHaze.cs`, `ErisApple.cs` | The marks on the board (view only). Prefabs of the same names in `Resources/Hubris`. |
| `ZeusStormMarker.cs` | The storm clouds, one over each follower (or the player) the next bolts will hit (view only), and `TallestTreeStrikeVfx` (each bolt falls from its cloud). `Instance` is the first cloud and spawns one more from the prefab per extra bolt. Prefab `Resources/Hubris/ZeusStorm` (Ink cloud, Gold glints, a glint light; material `Resources/Hubris/BrushStrokeStorm`), loaded by `HubrisHud.Ensure`. |
| `GodStage.cs` | The place a god brings (view only): the board's light and storm in the Ire and the god fight, the strike, the shattering of the old holder, the descent of the god's. Prefab `Resources/Hubris/GodStage`. |
| `GodSet.cs`, `Missiles.cs`, `RowSmoulder.cs` | A god's own dressing on the stage prefab ("Ares Set", "Apollo Set"): the volley that kills the enemy, what is planted round the board, air layers, lights, sounds. Every spear and arrow is an object standing where it lands; `Missiles.Fly` brings it in along its own shaft. `Missiles.ShootArrow` is the single arrow (prefab `GodStage/GodArrow`). `RowSmoulder` burns by the Attack shown above base on the enemy's row. |
| `HubrisMoment.cs` | HECATOMB (falling letters, the eye pools) and the arrival title; the `Moment` object on the HubrisHUD prefab. |
| `HubrisHud.cs` | The counter and the Ire tint. Prefab `Resources/Hubris/HubrisHUD`, loaded by `Ensure()`. |
| `HubrisLog.cs` | Dev-only CSV of every player turn and Hubris event at `Claude/Hubris/hubris_log.csv`. |
| `Rewards/` | Beating a god: `GodRewards` (what a win offers, beaten gods, the "relents" banner), `HubrisTrinket<T>` / `HubrisRewardEffect` (built favours, blessings, anathemas), `RewardEffects.cs`, `RewardActions.cs` (The Boulder, `PutCardOnDeckAction`, `WheelTurnAction`). See "God rewards" below. |
| `Content/` | Every other item from `Docs/Design/HubrisContent.md` (all built since 24 Dec 2026). `DraftContent.cs` has the bases (`DraftFollower`, `DraftSpell`, `DraftRitual` (can't be used), `DraftTrinket` for favours, blessings, anathemas and trinkets) and the markers `IHubrisContent` / `IDraftContent` / `IReferencesCards`. `AcolyteCards.cs`, `HubrisCards.cs` (cards, tokens, companions), `HubrisRituals.cs`, `HubrisRewards.cs`. |

Editor: `Tools > Hubris > Build God Stage` / `Add Moment To HUD` (`Editor/GodStageBuilder.cs`) made the stage prefab, its
meshes and the moment. Running them again overwrites hand edits to those objects (materials are kept), so prefer
editing the prefabs. Textures: `Tools/Hubris/make_god_stage.py`.
`Build God Sets (Ares, Apollo)` (`Editor/GodSetBuilder.cs`) made the two sets, the arrow prefab and the Sick flecks; it
replaces only those. `Build God Stage` drops the sets and the per-god `Look`s, so avoid it.
`Build God Sets (Poseidon, Aphrodite)` (`GodSetBuilder.SeaAndRose.cs`) makes the other two and adds their `Look`s if
they're missing. A dense `AmbientStrokes` layer takes one sorting order per stroke, so paint on the ground must start
far below zero and set `LieFlat`, or it draws over the cards.

Tools: `Tools/Hubris/hubris_report.py` (summarises the log), `Tools/Hubris/make_sprites.py` (skull, pip and vignette
sprites), `Tools/Audio/build_hubris_sounds.py` (the stings, with a synthesised formant choir; `--no-choir` builds
plain brass versions, `--only Bronze SourLyre` just the named ones).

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
- **`GodArrivesAction`:** a god with an `OpeningHand` (Zeus: Lightning) gets those cards instead of its first draw.
- **The tutorial's first Hecatomb** is `Tutorial/TutorialHecatomb.cs` (notes in that folder's `CLAUDE.md`). While it is
  `Armed`, `HubrisRules` uses its line, always sends Zeus at `HubrisGods.TutorialTier` (-1), and counts no crossing, sated
  god or beaten god.
- **`Controller.HandleDevHotkeys`:** Ctrl+Shift+H. **`TestChamberControls`:** the Hubris row; the expanded legend moves
  right of the counter while Hubris is on.

## Gotchas

- **`GodStage` borrows scene objects and must give them back.** It changes the board's lights, hides the clay frame and the
  board's back edge, and moves the enemy's deck, offerings, hand and buffs aside. `HubrisRules.ResetFight` calls
  `GodStage.ResetFight`, which restores everything. Anything new it touches must be restored in `Restore()`. It runs after
  `TorchFlickerLight` (execution order), which rewrites its light every frame.
- **The god's portrait has its own frame** (`Holder/Picture Frame` on the GodStage prefab), apart from the temple. The board's
  portraits lean toward the camera, so the frame leans with them: an upright one is cut through by the picture. `GodStage.HoldPicture`
  keeps the frame on the portrait every frame and at its size, so both grow when the god is aimed at. `Picture Size` fixes how
  large a god is painted (mortal portraits come in several sizes); `Picture Scale` / `Picture Offset` stand it between the
  columns. Tools > Hubris > Rebuild Picture Frame remakes only the frame.
- **The pediment only fits because the back edge is hidden:** that wall overhangs the board from y 34 up. The screen's top
  is about 10 units above the holder's centre.

- **Player2 is reused, not replaced.** `HubrisGods.Dress` does the following to the same `Player`, then loads the
  god's details and deck:
  - unapplies its effects and clears its delayed actions;
  - removes its hand, deck, graveyard and ritual IDs from `TargetsByID`.

  Anything that adds per-player state must be reset there too, or the god inherits the old enemy's.
- **The rules run ahead of the animations.** By the time the strike animation plays, `GodFight` is already true and the
  god's turn may be underway in the model. The HUD follows the animations, not the rules: `ireShown`, `godShown` and
  `descending` are set by `OnHecatomb`, `OnGodDescends` and `OnGodArrived`. Do the same for any new arrival visual.
- **Settings are read on the main thread only.** `HubrisRules` caches `Lines`, `GodHealth` and `GodHealthStep` at
  run start and on load, because simulation (AI planning, DuelSim) runs on worker threads and must not load assets.
- **Changing the settings asset in play mode changes the asset.** It's a ScriptableObject: a value set from code in
  play mode stays after play mode ends. Set it back.
- **A won god fight gives the god's reward, then the enemy's own** (see "God rewards" below). `CurrentEnemy` never
  changes, so anything else keyed on the enemy (the Throne, the boss check) still sees the original one.
- **The sweep is not a death.** `GodSweepAction` removes followers like an elopement: no On Death effects, no Bone, no
  death counts.
- **`TogetherAnimation` plays its children directly, not through the queue.** The queue moves on after `handOver`
  seconds even while they finish. Don't put animations that must block in it.
- **Who comes** is `HubrisRules.ComingFor`: the pair of offerings the crossing ritual's printed cost leaves out, minus
  beaten gods, and never a god whose ritual counted toward the line that turn (a beaten god comes back first).
  `HubrisSettings.WhoComes` can force one god; in the test chamber the God row wins.
- **A MonoBehaviour that goes in a prefab needs a file of its own name.** In a shared file it compiles and `AddComponent`
  works, but the saved prefab has no component (the board marks first shipped empty that way).
- **A god other than Zeus gets a `Look` on the `GodStage` prefab** (light, clouds, cloud outline, fight mood, far sound); its
  holder takes the stone of its `AltarStyle`. Thunder and bolts are Zeus's only; the others have a `GodSet`, which
  `GodStage` finds by its God field and clears in `Restore()`.
- **`BrushStrokeReveal`'s colours are HDR, so they're read as linear light:** a contour typed as (0.16, 0.06, 0.03) shows
  as terracotta, not near-black. Keep a rim darker than its paint. `_PaintSoftness` (a `Look`'s Cloud Softness) melts the
  edge for smoke; 0 leaves the crisp cut that fire and Zeus's storm use.
- **A start-of-turn action that an effect's `Apply` adds must have a null `DeepCopy`**, or every AI copy gets it twice.
- **God rules go on in `Dress` without `View.UpdatePlayerBuffs`** (the model runs ahead of the arrival); the arrival
  animation refreshes the buff icons. A rule must reset with the god: `Dress` clears `PlayerEffects` and the delayed
  actions first.
- **The storm clouds read the model, so they only gather and retarget on the player's turn with the animation queue
  empty** (`PlayersTurnSettled`). On Zeus's turn they hold still, or they would jump to the next targets before the
  bolts are drawn. They show only once his arrival has played (`HubrisHud.GodShown`), not during the Ire: a cloud
  before he was on screen read as a mystery. The Tallest Tree does nothing on his first turn (`TurnNumber` 1), so every
  bolt has a cloud first.
- **Extra clouds are spawned from the prefab, not cloned from a live cloud:** `AmbientStrokes` paints its strokes as
  runtime children, which `Instantiate(liveCloud)` would copy as orphans. They're kept for the fight and fade when
  there are fewer targets.
- **Zeus's storm gathers through the plain Twist of Fate card:** his `TwistOfFateBuffs` hold only a
  `GatheringStormTrinket` and his interval is 2 at the first Hecatomb, then 1 (`HubrisGods`); `Player.TwistOfFateFirstTurn` keeps it off his first
  turn. The strike resolves before that turn's Twist. So the AI plays it first, as always.
- **Hubris content is in the Library only where Hubris can be on.** Zeus's cards, his storm buff and every draft
  implement `IHubrisContent`; `LibraryCatalog` drops them unless `HubrisContent.ShownInThisBuild` (editor, dev builds,
  or `InReleaseBuilds`). The Library's Side (cards, trinkets) and God (rituals) filters get a last option, **Hubris**,
  that shows them alone. Mark any new Hubris class the same way.
- **Drafts never reach a run:** card, ritual and trinket pools are explicit lists, and no draft is in one. To build a
  draft, give it real behaviour and drop the Draft base, **keeping the class name** (saves store content by class
  name). Draft rituals take their god from the class name like any ritual; Artemis, Prometheus and Hecate have
  their own `AltarStyle` and ritual theme, like Pan. Draft class names (`HestiaMajor`, `HeraMinor`, `Echo`, `Hound`...)
  are taken: don't add another class with the same name.
- **Thunderbolts are tokens:** made by Brontes, never in a deck blueprint, so `RefreshDeck` drops them after use.
- **The counter's layout:** the dish sits above the upper altar because popups open to the right of followers and
  altars; on the right side, the end followers' popups covered it. The ring is one sprite (`CounterRing`) cut by
  radial-filled Images, one per offering; the channel in `CounterDisc` is drawn to the same radii (`make_sprites.py`).
  The canvas takes no raycasts, so the dish reads its own hover, and its popup hangs from a `ScreenRectAnchor`:
  `PopupScreenHandler` projects anchors as world positions, which puts an overlay canvas's off screen.
- **The Hecatomb's dark is one UI Image** (`HubrisEyes.shader`, on its own canvas at order 50, over the combat UI): it
  darkens everything but the eye pools, and a second pass brightens what the pools fall on. The Ire's storm starts
  just before the light comes back (`onIre`); any earlier and the pools fall on a board that's already dark.

## Testing

- **Cross:** in play mode, `Controller.Instance.StartTestChamber()`, then `HubrisRules.SetEnabled(true, 8)` and set
  Player1's four offerings to 10. Cast `Player1.MajorRitual.Play(Player2.BattleRow.Followers[0])` twice: Zeus costs 4,
  so the second cast crosses.
- **A god's fight:** set `HubrisRules.ChamberGod` ("Ares") and `ChamberTier` (0–2) before crossing, or use the God row; left
  alone, the cross above gets Zeus (a mixed cost). A Hydra heals itself, so it's a poor subject for Sick. `Controller.BlitzMode` is on, so hands
  refill to 6 rather than draw 5. The test chamber's human has almost no
  health, so set `Player1.StartingHealth` and `Health` to 40 first (the portrait keeps counting from its old number,
  a staging artefact), and summon a follower or two with `SummonFollowerAction` so the Tallest Tree has a choice. End
  the turn with `Controller.Instance.TryEndTurn()`. The cloud's private `glintAge` / `nextGlint` can be set by
  reflection to hold a glint for a still.
- **Weigh a god headless:** `DuelSim.God("Zeus", crossingsBefore, withRule)` is the god as it comes down; matchups
  against the archetype decks are in `Claude/Design/Sim/07_zeus_*`.
- **The kill path:** make the second cast `MajorRitual.Play(Player2)`. The test enemy has 1 health.
- **A lower line in runs:** set `ProgressionHandler.HUBRIS_OVERRIDE` (offerings spent in one turn, -1 = off). It
  replaces the first of `HubrisSettings.Lines` at run start and on Continue; the line still rises by the same gaps after each
  Hecatomb. The test chamber row keeps its own line. The Steam pre-flight fails while it's set.
- **A run:** `Controller.Instance.StartGame()` gives line 10; enter a node with
  `BeginEncounterFromOverworldNode(node)` (find a `Combat` node at `R == 1`). The counter is hidden until you have a
  ritual.
- **The soak bot** logs as mode `soak`. To make it cross, set `HUBRIS_OVERRIDE` to about 8 (or lower
  the first of `HubrisSettings.Lines` and set it back to 10 afterwards).
- **Film an arrival frame by frame** with `Time.captureFramerate = 30` and an `EditorApplication.update` hook that captures
  every Nth frame: game time then steps evenly however slowly the editor renders. Set it back to 0 after.
- **Time animations from `View.Instance.AnimationHandler.AnimationActionQueue` transitions.** A loop of
  `ScreenCapture.CaptureScreenshot` calls runs well behind its `WaitForSecondsRealtime`, so contact sheets overstate
  the gaps.
- **Don't restart the test chamber while the god (or any AI) is mid-turn.** Its leftover animations throw in
  `ViewHandHandler.RemoveCard`. Wait for your turn, or restart play mode.

## Built content and Hubris pools (first slice)

- **Built vs draft.** `DraftContent.cs` also has `BuiltFollower` / `BuiltSpell` (real behaviour, borrowed painting,
  `IHubrisContent` but not `IDraftContent`) and `Content/BuiltTrinkets.cs` has `BuiltTrinket<T>`. Turning a draft into
  a built card keeps its class name (saves). Everything with
  art was built by 24 Dec 2026; no class is a draft now. Acolytes are `BuiltAcolyte`: one
  `MakeTrigger` registered for both On Enter and On Death).
- **"One more" offerings:** the four places that make offerings add `OneMore.Extra(player, type)` (`OfferingBonus.cs`).
  It sums `Player.OfferingBonus[type]` (a counter player effects raise in Apply and lower in Unapply; not deep-copied,
  because copies reapply effects), player effects that implement `IOneMoreOffering`, and followers in the row that do
  (the multipliers, read live so a stolen one helps its new owner). Offerings go to the player whose turn it is, so
  only that player's bonuses count.
- **Paying life:** use `LifeCost.Pay(owner, n)`; its source is the player, because a follower as the source of a loss
  counts as dealing that damage (On Damage, On Draw Blood, Life Siphon). "When you lose life on your turn" is
  `EffectTrigger.OnOwnerLosesLife`. A lethal payment takes a heartstring and fires no life-change event.
- **Discard triggers:** `GameState.CardDiscarded` for effects, `EffectTrigger.OnOwnerDiscards` for followers. A trigger
  that takes the card itself (Keys of Hades) removes it from the graveyard and runs its action at once;
  `DiscardCardAction` then skips the fly-to-discard animation.
- **"5x per turn":** a `PerTurnCap` struct field (on the card or the effect) keyed on `GameState.TurnIndex`, which
  `Player.DoEndOfTurnActions` increments and the GameState copy constructors copy. Being a struct field, it rides
  along with `MemberwiseClone` into the AI's copies. Text: write `PerTurnCap.Text` in the description; in a fight a card
  in play (`GetText() => Cap.TextOf(this)`) and a trinket or buff's hover (`TurnCap => cap`) read "(5x per turn. 4 left)".
- **Doomed** dies through an On Enter `KillFollowerAction`, so "when a follower enters" effects see it before it dies.
  `Doomed.Summon(owner, sourceEffect)` puts one at the end of the row (it fails quietly when the row is full).
- **`HubrisPools`** changes what a run offers, only while `HubrisRules.Enabled` (release builds draw exactly as before,
  RNG calls included): cuts, homes for built cards, the general pool (built Acolytes), extra trinkets, temple rituals, and rarity
  (`IRareCard`: the Acolytes, the four "one more time" cards, Erinyes; weighted by `HubrisSettings.RareCardWeight` in every draw through `PickIndex`). Add a card there when it's built; never add a draft.
  `CanOffer` decides whether a built card counts as "Yours" in the Library.
- **`CustomRandom.NextDouble` is broken** (a 31-bit value over `long.MaxValue`, so always about 0). Use `Next` with
  whole-number weights, as `HubrisPools.PickIndex` does.

- **"One more time"** (Eosphorus, Hesperus, Eileithyia, Persephone, Echo of the Pipes, Laurel of Delphi): `OneMoreTime`
  in `OfferingBonus.cs` counts the extra times. An action that must not repeat overrides `GameAction.CanRepeat`.
- **Until end of turn:** mark the player effect `IThisTurnEffect`; `Player.RemoveThisTurnEffects` takes it off.
- **Ripening** (`IRipens`), Pithos storing and Hera Minor's keep all run before the offerings are zeroed.
- **`Card.StateKey`:** give a card one if it carries hidden state (Ripeness, what the Pithos holds), so the AI's
  `StateSignature` tells two boards apart.
- **`StaticEffect.Protected`** (Athena Minor) stops damage and `Die()`, but not a sacrifice. `ProtectedMarks` puts an owl
  (`Resources/Hubris/ProtectedMark`) on the corner of every Protected card, read from the model once the player's turn has settled.
- **Rule checks:** in play mode, `Controller.Instance.StartTestChamber(); return HubrisContentTests.Run();` (72 checks, in
  `Assets/Scripts/Editor/HubrisContentTests*.cs`). Add one with each new piece. Test chamber setups: "One more time",
  "Ripening and hoarding", "Companions", "Anathemas", "Life as a cost", "Discarding". Load a setup a few seconds after
  `StartTestChamber`, not in the same call, or the starting hand is dealt over it.

## God rewards (beating a god)

- **Flow.** `HubrisRules.OnFightEnded(won)` in a god fight calls `GodRewards.OnGodFightWon(god, FedGod, FedOfferings)`,
  which marks the god beaten and rolls `GodRewards.Pending` on `MetaRNG`: a favour (one of the fed ritual's non-Gold
  offerings, recorded in `Cross`), up to 3 blessings of the fed god (none built → Zeus's) and 2 anathemas, all unowned.
  `Controller.BeginOpponentDefeatFade` plays "{God} relents" (`GodRewards.PlayRelents`, no altar drop) and
  `ApplyPostEncounterProgressionCore` sends a Pending reward to `GoToGodReward` first.
- **The screen is the trinket reward screen in stages.** `TrinketRewardHandler.LoadStages` shows one stage per pick
  (empty stages skipped); the title label and the three title formats (`FavourTitle`, `BlessingTitle`,
  `AnathemaTitle`) are inspector fields; 1 trinket sits in the middle slot, 2 in the outer slots. `Load()`/`Hide()`
  put the authored title back.
- **Favours, blessings and anathemas are trinkets** (`Rewards/HubrisTrinket.cs`): `HubrisTrinket<T>` keeps the draft's
  kind/sort key/source/text (`IHubrisTrinket`, which the Library sorts by) and its effect derives from
  `HubrisRewardEffect` (`OnApply`/`Subscribe`/`StartOfTurn`/`OnFightStart`/`OnFirstTurn`, helpers `Gain`, `Queue`,
  `RandomEnemy`). `ApplyEffect` sets the effect's name and icon before queueing `ApplyTrinketAction`, because the
  board's buff icon is read when that action runs. Favours repeat, so they stack. Aetos Dios's Eagle and The Hearth land
  at the first turn (after the fight banner, after start-of-turn effects), not as the trinket applies. Effects are in `Rewards/RewardEffects.cs`; The Boulder,
  `PutCardOnDeckAction` and `WheelTurnAction` in `Rewards/RewardActions.cs`.
- **Hooks they use:** GameState events `OfferingMade`, `PlayerHealthChanged`, `RitualCast` (fired by
  `PlayRitualAction` before its effect), `FollowerPlayed`, `FollowerSwitchedSides`, `FollowerEloped` (fired by `FollowerElopesAction` once both have left) and
  `TurnEnding` (fired in
  `Player.DoEndOfTurnActions` before gold banking and the Blitz refill, so The Rope's discard is refilled).
  `Player.AttackCap` (The Aloadae) caps `Follower.GetCurrentAttack` through `CapAttack`, and `ViewFollower` shows its
  attack text through it (the view keeps the raw number, since stat animations add deltas). Icarus and Pytho override
  `GetCurrentAttack` in `CardList.cs` and skip the cap.
- **First-turn and start-of-turn work goes through `HubrisTurnHookAction`**, a delayed action whose `DeepCopy` is null:
  the effect's own `Apply` adds a fresh one on every copy, so a copied hook would fire twice.
- **Beaten gods** are saved as `RunSaveData.hubrisBeatenGods`; `HubrisPools.AdjustShop` adds their card pools
  (`GodRewards.cardPools`, Zeus's seven, not his Acolyte) and `CanOffer` counts them for the Library.
- **After the reward** `ContinueFromGodReward` clears Pending and goes back through `ApplyPostEncounterProgressionCore` for
  the fight's own reward (cards; the Archiereus's heartstring, trinket and rituals). After a boss, which has none left, it
  calls `StartNextLevel()` like the card reward does (its own transition; wrapping it in a second one left the board dark). In the test chamber `ShowNextLevel` takes the reward screen down
  and lifts the darkness itself, because the test chamber has no fight banner to do it.
- **Test it:** cross in the test chamber as above and end the turn; on your turn in Zeus's fight queue
  `new ChangePlayerHealthAction(AI, Human, -AI.Health)` (`CanonGameState.Human` / `.AI`). Then call
  `FindObjectOfType<TrinketRewardHandler>().Continue()` once per stage; the next test fight has the picks. To test one
  effect without the god, `new XBlessing().ApplyEffect(human, false)` mid-fight: `OnFightStart` runs at once, the
  first-turn hook at your next turn. A second Hecatomb with the same rituals won't cross: a sated god's rituals stop
  counting.
- **Catching the banner on screen:** the editor out of focus runs a few frames a second (game time steps 0.33 s), so
  timed captures miss it. Hook `Application.onBeforeRender` and capture when the fight banner's text says "relents".
