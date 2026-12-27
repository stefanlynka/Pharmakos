# Acts (the launch content push, Dec 2026)

Fifteen encounters, the act bosses, the Throne's second fight and the underworld map. Design, reasons and status:
`Docs/Design/StoryAndActs.md`. The two gods of the same push are in `Assets/Scripts/Hubris/PoseidonAndAphrodite.cs`, the
ten events in `Resources/Content/Events` (`EventDefinition.LaunchContent`).

**Everything is behind `ActSettings`** (`Resources/Content/ActSettings`): one switch each for encounters, bosses, act two,
events, boons and Descents. **The demo has none of it** (`IsDemo`: the *Demo* box, or `Dev/PlaytestMode` in the editor), whatever
the switches say. "Editor And Dev Builds" is the shipping state until Stefan says otherwise; "Everywhere" ships it. Read when
a run starts or continues, main thread only.

| File | Role |
|---|---|
| `ActSettings.cs` | The switches and the bosses' health. Also `IActContent`: a card or trinket the Library hides while the content is off. |
| `ActCards.cs` | Every new card. `ActFollower` takes the text, icon and a borrowed picture (`Images/Cards/<Class>` wins when it exists). `ActTargeting` picks "the most / least Attack or Health" (ties: the rightmost) for every card and rule here. |
| `ActActions.cs` | Their `GameAction`s. |
| `ActEncounters.cs` | Partial `ProgressionHandler`: the fifteen enemies, and which enemies belong on a floor (`EnemiesForFloor`). |
| `ActBosses.cs` | Partial `ProgressionHandler`: the bosses' decks. `TryGetActBoss` maps map nodes to them. |
| `BossRules.cs` | One rule per boss, as a trinket + effect (`BossRuleTrinket<T>`, `GodEffect`), so it sits on the enemy's buff row and in the Compendium's "Starts With". |
| `BossPhases.cs` | The Throne falling and the Unseen rising in the same fight. |
| `RuleMarks.cs`, `RuleMark.cs` | The icon over each follower a rule will take next. A rule implements `IMarksFollowers`. Prefab `Resources/Acts/RuleMark`. |

## Things to know

- **Nothing strikes on a boss's first turn**, and what will be struck is marked a full turn ahead (Stefan's rule from
  Zeus). Keep `Marked` and `StartOfTurn` on the same picker, or the mark lies.
- **Lists and sets on an effect are replaced, never changed in place:** the AI's copies share them (`MemberwiseClone`).
- **The second phase works like a god's arrival:** `HoldsEnemyDeath` keeps the fight going at 0 Health, `EndTurnAction`
  asks `TryQueueArrival`, and a fresh `EndTurnAction` follows. On the Throne's own turn `AIPlayer` drops the rest of its
  plan first. `HubrisGods.DressAs` is shared with the gods.
- **Act two** is `OverworldMapController`'s `ActTwoObjects` (floors 12 to 26: act 2, the Styx, the last stops, the Throne)
  shown instead of `ShortMapObjects` (the old Styx, stops and Throne). Which part of it a run has: `Assets/Scripts/Descents`.
- **A test that starts a second run without reloading the scene lies:** nodes cleared in the first become ordinary ones,
  bosses included, and the old trinkets stay. The game reloads the scene for every run (`Controller.RestartGame`): any button
  that leaves a run must call that, not `GoToStartScreen` (the Success screen's did until 26 Dec 2026). Building a map twice also keeps the first one's node
  types, so a test over many maps must put every node back to its authored type first.
- **Four difficulty pools, by floor** (`Players/EnemyPools.cs`: `GetFightPool`): 1 = floors 1 to 5, 2 = 6 to 11, 3 = 12 to 16,
  4 = 17 on. Each pool has more Gold (3, 4, 5, 6), a better deck and row, and earlier Twists of Fate (turns 3 6 9, 2 4 6,
  1 3 5, every turn). Act 2 enemies only have pools 3 and 4 (`NearestPool` picks when a floor asks for one they lack).
  Bosses keep their own twist interval.
- **Enemies have no rituals and collect only Gold**, gods included: `Player.LoadDetails` skips both for anyone but the human,
  and `Player.Collects` drops the offerings. Twist of Fate is the only thing that makes them stronger as a fight goes on, so
  a new enemy's identity goes in its twist (`Acts/EnemyTwists.cs` has the ones made for enemies). The ritual data stays in
  the details for "become your last enemy". A trinket that only works with rituals needs `NeedsRituals => true`.
- **Encounter types and deck names are saved** (ints and strings): append, never rename or reorder.
- **Testing:** the test chamber's **Enemy** row loads any enemy or boss. Rule tests:
  `Editor/HubrisContentTests.Acts.cs` (`HubrisContentTests.Run()` in play mode, after starting the test chamber).
- **A new enemy goes in:** `DeckName` (append), `AddActEncounters`, `View.backgroundNamesByDeckName`, `EncounterRecord.Listed`,
  `DesignCatalogue.RunEnemies`, and a compendium page in `10_Enemies`. Its portrait is `Images/Portraits/<DeckName>`.
- **Art:** specs in `Tools/Art/specs/acts/` (`cards`, `portraits`, `icons`, and act 2's second five in `cards2`, `portraits2`),
  drafts and picks in `Claude/Art/acts` and `acts2`.
- **Boss boons** (`ActSettings.Boons`; needs the bosses on) are in `Assets/Scripts/Boons`, with their own notes.
