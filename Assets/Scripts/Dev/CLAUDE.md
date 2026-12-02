# Dev tools (editor and dev builds only)

Everything here is wrapped in `#if UNITY_EDITOR || DEVELOPMENT_BUILD`, so release builds don't contain it.

## Soak bot (`SoakBot.cs`)

- **Start:** in play mode on the main menu, either Tools → Soak Bot, or MCP `execute_code`: `SoakBot.Begin(runs, seed, timeScale, immortal)`.
  - `SoakBot.Summary()` returns the live report; `SoakBot.End()` stops and writes it.
  - The report is `Claude/Soak/soak_report.md`, rewritten every 30 s.
- **What it does:** plays whole runs unattended.
  - **Combat:** the human side picks random legal moves (followers at random positions, spells and rituals on random targets, attacks), sometimes discards its hand or ends early, and executes them through `Player.DoDecision`, the AI's own execution path.
  - **Other screens:** driven through the same methods their buttons call: starter bundle, Styx trinket select, map (`OverworldMapController.TryEnterNode` on a random `CanMoveTo` node), card rewards, ritual rewards (keeps current rituals), trinket rewards, trinket unlock, temple (tribute or refuse, so Archiereus fights happen), shop (buys 0–2), events (random option; copy-card picks go through the deck picker's `Finish`), Styx (cross, keep nothing), Game Over / Success (`RestartGame`, a scene reload; the bot is `DontDestroyOnLoad`).
- **What it records:**
  - every Error/Exception/Assert log, deduped by message plus first stack line, with the screen and enemy it first happened on;
  - stalls: no progress for 45 s real time, logged with the combat state, then the bot restarts the game;
  - fights won/lost per enemy;
  - AI planning times, timeouts and greedy fallbacks (parsed from the AI's own logs);
  - screen visit counts.
- **Immortal** (default on): once the human drops below 100 health, they're topped back up to 200 at the start of their turn, so random play reaches later floors and bosses. Win rates then measure coverage, not difficulty. Half the time an attack on the enemy player is taken when one exists, so fights end.

## Capture mode (`CaptureMode.cs`, `CapturePushIn.cs`) and showcase boards (`ShowcaseSetups.cs`)

- **Keys** (anywhere, via `Controller.HandleDevHotkeys`):
  - **F7** cycles the UI: everything, then no buttons (every `ButtonFeedback` object hidden and re-hidden every 15 frames while the mode is on), then no screen-space canvases. 3D things (hand, dials, altars) always stay.
  - **F6** cycles time: 1, 0.5, 0.25, 0. Card flares run on unscaled time and won't slow.
  - **F8** saves a 2x still (**Shift+F8**: 4x) to `Claude/Captures` (builds: `persistentDataPath/Captures`).
  - **F5** eases the Main Camera forward over 6 s (its children, including UICamera, come along); press again to ease back. The exact start position is restored.
- **From code:** `CaptureMode.SetLevel(...)`, `CaptureMode.Capture(superSize)`, `CapturePushIn.Toggle()`.
- **Showcase moments:** **N** / **M** in the test chamber step through `ShowcaseSetups.Setups`. They use the cue bench loader (`CueTestSetups`, L / K) with extra optional `Setup` fields:
  - `Board`, `MinorRitual`/`MajorRitual` (class names);
  - `HumanHealth`/`AiHealth`;
  - `AiPortrait` (the chamber's enemy portrait is blank otherwise);
  - `OfferingAmount` (Gold goes to `GoldPerTurn`, so the dials don't read "10/3");
  - `NoChariot`.
  - Each `Hint` says what to do for the shot.
  - Loading waits for the player's turn with nothing animating, the same as L / K.
  - Contact sheet of all eight: `Claude/Captures/showcase_contact_sheet.png`.
- **Forced finish:** after 20 of the bot's turns in one fight, the enemy is set to 1 health and hit with a Dev Kill, retried every 3 turns. It goes through the normal victory path and is listed in the report with the enemy's health at the time. Random spells on enemy followers next to Asclepius can heal the enemy into the hundreds; that's a bot artefact.
- **Stalls** record:
  - the view's turn flags (`IsHumansTurn`, `TurnIsEnding`, `DoingEndOfTurnActions`, `WaitingForTurnBanner`) and both players' health, hand and row;
  - the bot's last 8 actions and the last 20 console lines;
  - a screenshot (`Claude/Soak/stall_N_time.png`).
  - Then the bot restarts two frames later.
- **Open lead (2026-11-30):** one stall in a Delphi fight. It was the human's turn with nothing queued, but `View.IsInteractible` was false. Suspect: the end-turn chain (`TryEndTurnAction` sets `DoingEndOfTurnActions`; `StartEndTurnAnimation` sets `TurnIsEnding`; the next turn banner clears both). If that animation is lost, the turn never passes. Not reproduced yet.
- **Shortcut gotcha:** calling `StartGame` or encounter starters straight after `RestartGame` runs on a half-initialised controller (no `ProgressionHandler`), so the shop shows an empty sky. Go through `OnNewRun` → starter bundle `Continue` → Styx select `Continue` as the bot does.
- **Speed:** timeScale 8 is fine. AI planning runs on real time (5 s cap). The card flares run on unscaled time.
- **Gaps (not exercised):** ritual swaps on the reward screen (drag and drop), choosing Styx rituals, Styx trinket picks at run start, the tutorial, pause/options, the Library/Compendium.
- **First catch (2026-11-30):** `EverDeeperTrinketEffectDef.DeepCopy` cast to the wrong class. Every AI plan threw, so the Labyrinth enemy passed every turn once Ever Deeper was in play. Run `Assets/Scripts`-wide checks for `(OtherClass)MemberwiseClone()` when adding effects (a quick regex finds them).

## Card-look prototype (`CardLookPrototype.cs`, 2026-12-01)

- A study of card frame directions; results and the pick list are in `Claude/CardLook/README.md`.
- **Keys** (anywhere, play mode): **J** / **H** next / previous look, **U** mist / rim glow, **Y** cycles the card-art grade (off / vignette 0.4–2.0 / gentle / medium; `CardLookPrototype.SetGrade`; past ~1.16 the corners clip to black). Look 0 is the shipped card; a label at the bottom left names the look. Looks F–H (round 2) are the "Refined, edged" variants; I / J / I2 (round 3) dim the edge, keep green off the card, and (`Look.RimLightsEdge`) let the glow light the card's own edge via a `ProtoRimEdge` sprite on CardLayer 0. K / K2 (`Look.KeepCard`) leave the shipped card as is and only swap the glow. `CaptureGrades(prefix, look, grades)` shoots one look at several grades back to back (the real mouse can hover things on the board between separate calls).
- Directions in `card_frames.py` whose `DIRECTIONS` entry ends in `True` use the game's own layouts (`Layout(full_art=True)`): followers with no summary icon keep the Stats layout's full art with stat notches, and the cost notch only shows with the cost (it mirrors `ViewCard.ApplyArtLayout`).
- It lays a `ProtoFrame` sprite over every face-up `ViewCard` (CardLayer -1: above the art at -2, below all text), swaps the card body's texture for a flat edge colour, lifts the Default-layer summary icon / arrows onto CardLayer, hides `StatDivider`, recolours name / rules / printed stats, and can replace the mist glow with a `ProtoRim` sprite behind the card (wide halo for Target / Choice). Nothing is saved; look 0 restores the cards.
- Frames are PNGs read at runtime from `Claude/CardLook/frames/<Look>/<layout>.png`, not assets. Layout key: `F_board` / `F_desc` (followers), `S_full` / `S_desc` (spells), plus `_icon` (follower has a summary icon) and `_cost` (cost shown). Regenerate with `python Tools/Cards/card_frames.py [Direction]`, then `CardLookPrototype.Reload()`.
- `CardLookPrototype.CaptureAll(prefix, rim, grade, superSize, only)` steps through the looks and saves stills to `Claude/CardLook/shots/`; `Claude/CardLook/compare.py <prefix>` builds the comparison sheets.
- Card face geometry (CardHolder space): body 5.54 x 7.58; name plate y 3.79 → 2.76, stat bar -2.73 → -3.79, descriptive text box from -0.31; cost digit centred near (-2.2, 3.1). The `CardBasic` mesh UVs are skewed and flipped, so a face texture on the mesh itself can't hold fine detail; an overlay sprite can.
- Sorting layers run Background < Default < CardLayer, so anything on the Default layer on a card face (summary icon, arrows) draws under a CardLayer frame.
- Remove the script and the J / H / U / Y lines in `Controller.HandleDevHotkeys` once a direction is built for real.
