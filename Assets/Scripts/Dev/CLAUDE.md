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

## Test chamber controls (`TestChamberControls.cs`)

- One legend at the top left of the test chamber fight, one row per thing you can switch: **Setup** (cue benches, `Cues/CueTestSetups.cs`), **Showcase** (`ShowcaseSetups`), **Board**, **Rituals** (the human's two altars, a god's pair at a time, `RitualPairs`) and **Audio** (cue / cast volume). **Up / Down** or **1–5** pick a row, **Left / Right** change it, **F1** shows or hides the legend (a `PlayerPrefs` flag, so it stays as you left it). Each row shows its current value; the active setup's hint and the capture keys are listed under the rows.
- The keys work only in the test chamber, on the fight screen, with nothing over it (`HoverGate.WorldCovered`: pause, compendium, deck viewers), so the compendium's own arrow keys don't also step a row. Setup and Showcase loads wait for your turn with nothing animating (`Controller.LoadCueTestSetup`).
- Add a row: a `Row` value, its name in `RowNames`, a case in `HandleKeys` and in `Value`.

## Capture mode (`CaptureMode.cs`, `CapturePushIn.cs`) and showcase boards (`ShowcaseSetups.cs`)

- **Keys** (anywhere, via `Controller.HandleDevHotkeys`):
  - **F7** cycles the UI: everything, then no buttons (every `ButtonFeedback` object hidden and re-hidden every 15 frames while the mode is on), then no screen-space canvases. 3D things (hand, dials, altars) always stay.
  - **F6** cycles time: 1, 0.5, 0.25, 0. Card flares run on unscaled time and won't slow.
  - **F8** saves a 2x still (**Shift+F8**: 4x) to `Claude/Captures` (builds: `persistentDataPath/Captures`).
  - **F5** eases the Main Camera forward over 6 s (its children, including UICamera, come along); press again to ease back. The exact start position is restored.
- **From code:** `CaptureMode.SetLevel(...)`, `CaptureMode.Capture(superSize)`, `CapturePushIn.Toggle()`.
- **Showcase moments:** the test chamber legend's **Showcase** row steps through `ShowcaseSetups.Setups`. They use the cue bench loader (`CueTestSetups`, the Setup row) with extra optional `Setup` fields:
  - `Board`, `MinorRitual`/`MajorRitual` (class names);
  - `HumanHealth`/`AiHealth`;
  - `AiPortrait` (the chamber's enemy portrait is blank otherwise);
  - `OfferingAmount` (Gold goes to `GoldPerTurn`, so the dials don't read "10/3");
  - `NoChariot`.
  - Each `Hint` says what to do for the shot.
  - Loading waits for the player's turn with nothing animating, the same as the cue benches.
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
- **Gaps (not exercised):** krater events' tablet clicks, closing text and Continue (the bot calls `EventHandler.OnOptionSelected`, which still completes them), ritual swaps on the reward screen (drag and drop), choosing Styx rituals, Styx trinket picks at run start, the tutorial, pause/options, the Library/Compendium.
- **First catch (2026-11-30):** `EverDeeperTrinketEffectDef.DeepCopy` cast to the wrong class. Every AI plan threw, so the Labyrinth enemy passed every turn once Ever Deeper was in play. Run `Assets/Scripts`-wide checks for `(OtherClass)MemberwiseClone()` when adding effects (a quick regex finds them).

## Recording clips (`ClipDirector.cs`, `Tools/Clips/make_gifs.py`)

- **What it is:** scripted takes with a stand-in pointer, recorded to frames, for Steam GIFs and trailer bits. Game code reads the mouse through `Utility/PointerInput` (root `CLAUDE.md`), so a scripted pointer gets real hovers, drags, clicks and UI events (`PointerBaseInput` feeds the EventSystem). Unity's own `OnMouseEnter/Exit/Down/Up` only follow the real mouse, so `ClipDirector` sends them itself (the shop's trinkets and offering labels rely on them).
- **A take** (from MCP `execute_code`): `ClipDirector.Play(new ClipDirector.Take().Teleport(...).Record("name").MoveTo(transform, 0.9f).Press().MoveTo(...).Release().Wait(2f).StopRecording())`, then poll `ClipDirector.Status` or wait for `Claude/Clips/name/clip.txt`. `MoveTo` takes a screen point, a `Transform` (camera found by layer) or a `Func<Vector2>` re-read every frame; `WaitUntil(cond)` and `Do(action)` script the rest. Steps run on unscaled time. The drawn cursor matches the real one's size.
- **Recording** is real time: frames are read back asynchronously as JPGs with timestamps (`times.txt`), and `clip.txt` is written last. `Time.captureFramerate` is no use here: the game animates on unscaled time in many places, which it doesn't slow. Frames come out upside down on D3D (`flipped=1`); the encoder flips them.
- **While a take runs** the test chamber legend and other dev overlays hide (`CaptureMode.HideDevOverlays`).
- **Encoding:** list the cut in `CLIPS` in `Tools/Clips/make_gifs.py` (recording, start/end in recording seconds, speed, crop, `cut` to drop an editor hitch, `extra` for alternates) and run `python Tools/Clips/make_gifs.py`. It writes `Claude/SteamGifs/NN_name.gif` (780 px, the width of Steam's description column; 20 fps, 15 for busy clips) plus an MP4 twin at 1170 px (Valve's recommended width for that column), and warns about stalls inside the cut. Valve asks for under ~15 MB of GIFs and screenshots on a page, so keep each GIF near 3 MB (`HEAVY` in the script: 15 fps, more held pixels, 160 colours). `--sheet NAME [every] [start] [end]` makes a contact sheet of a raw recording for picking cuts. Needs `pip install imageio-ffmpeg` (or `FFMPEG=path`).
- **Size:** still pixels are held from frame to frame before encoding (lighting flicker and JPG noise otherwise change every pixel), which takes a combat GIF from ~25 MB to ~2 MB. Full-screen motion (the Styx flood) stays heavy: ~4 MB at 128 colours.
- **Gotchas:** the editor hitches the first time some effects play (the menu intro's flash, the first card burn): record a take twice or `cut` the stall. Krater event tablets are aimed at `Tablets[i].Hitbox`, not the tablet. A test chamber showcase is loaded with `Controller.Instance.LoadCueTestSetup(1, true)` on your turn, with nothing animating.

## Shorts (`ShortsScript.cs`, `Tools/Shorts`)

- **What it is:** vertical short-form videos from scripted takes. `ShortsScript` compiles a line-based take language (`Tools/Shorts/takes/*.take`) into `ClipDirector` steps: stage a test chamber fight (`showcase N` or `row`/`hand`/`rituals`... + `load`, via `Controller.LoadCustomSetup` and `CueTestSetups.Override`), then `play` / `cast` / `attack` / `ritual` / `endturn` with markers. `Tools/Shorts/make_short.py` renders a JSON spec into a 1080x1920 MP4. Full docs: `Tools/Shorts/README.md`; the one-shot procedure is the `make-short` skill.
- **Extra recording outputs:** `audio.wav` (the final mix, tapped by `ClipAudioTap` on the AudioListener after the MasterLimiter; each buffer placed at its Stopwatch arrival time, with silence where buffers were lost, so it stays in sync), `audio_offset` in `clip.txt`, `track.txt` (pointer and camera focus per frame, for the edit's camera), `markers.txt` (each step's start and named `Mark()`s).
- **GC pauses drop audio:** allocating a big managed array per frame (15 MB at 1440p) made the GC stall the audio callback, losing up to 120 ms of sound at a time. Frames are read back into pooled `NativeArray`s and encoded with `ImageConversion.EncodeNativeArrayToJPG` on a few below-normal threads (`EncodeThreads`, `MaxPendingFrames`). Keep per-frame managed allocations out of the capture loop.
- **4K:** `GameViewSize.Set(3840, 2160)` (editor only) records at ~40 fps with no drops, about 1 GB per 15 s; the 9:16 crop stays sharp.
- **Cinematic camera (`TakeCamera.cs`):** `cam cut|move|home` lines fly the board camera (applied in `Application.onBeforeRender`, black background; `ClipDirector` calls `TakeCamera.Home()` when a take ends or is cancelled), and `now cast|attack|ritual` makes a move through `Player.DoDecision` without the pointer. Useful positions are in `Tools/Shorts/README.md`.
- **60 fps footage:** set `ClipDirector.MaxCaptureRate = 62f` first (the default 50 gives an even 30 on a 60 Hz display). 2880x1620 records at 60 fps without drops.
- **A god fight:** `player:ai` drags miss the god (they land on the storm marker): drag to `pt:0.5,0.14`, or use `now`.
- **Checks:** `ShortsScript.Describe()` lists a staged fight's legal targets; `cast`/`attack`/`ritual` warn (`ClipDirector: warning: ...`) when a target isn't legal, listing the legal ones. A trailing `away` moves the pointer off the target after the release (hover popups are huge at 9:16) and holds the camera focus on the release point until the action settles.
- **Music:** takes say `music off` (mutes `AudioHandler.MusicSource`) so the edit lays its own track over clean board sound.
- **MCP:** the first `execute_code` right after entering play mode can come back as an empty failure; call it again.
- **Batches of takes:** concatenate the `.take` files' text into one `ShortsScript.Run(text)`. `chamber` only starts a test chamber if none is running, so a take that **wins the fight** (the enemy dies) leaves the reward screen up and spoils every take after it: put game-ending takes last, or stop and re-enter play mode before the next one.
- **Copies in hand:** `Card.2` means the second copy *currently* in hand. After the first copy is cast the other one is just `Card`.
- **Recheck old takes after balance changes:** a recording only shows what the rules did on the day it was made. `hades_returns` stopped showing a death once Achilles took no damage when attacking (Hades' ritual then summons nothing). Look at a contact sheet before reusing one.


## Fight simulator (`DuelSim.cs`) and design catalogue (`DesignCatalogue.cs`)

- **What it is:** headless combats with the real rules, cards and AI, for design questions ("what does this ritual add
  at floor 4?"). Results and how to read them: `Docs/Design/README.md`; the audit built on them: `Docs/Design/Audit.md`.
- **Run it** from MCP `execute_code` in play mode, after `Controller.Instance.StartTestChamber()` (it reads decks from
  the `ProgressionHandler`): build `DuelSim.Matchup`s from `DuelSim.Starter(fight)` (plus `.With(cards)`, `Minor`,
  `Major`, `Trinkets`) and `DuelSim.Enemy(deckName, floor)`, then `DuelSim.Start("batch", matchups, seed)`. Poll
  `DuelSim.Status`; `DuelSim.Stop()` ends it early. Output: `Claude/Design/Sim/<batch>_fights.csv`, `_turns.csv`,
  `_summary.md`; `python Tools/Design/sim_report.py <batch> --baseline "<variant>"` compares variants.
- **Speed:** about one fight a second (floor 1 fights are faster, ritual-heavy ones slower). The search allocates a
  `GameState` per option and Unity's GC stops every thread, so more threads barely help: 4 (the default) is about 1.3x
  one thread, and 14 is slower than one. `CopyCap` (state copies per plan, 2000) trades quality for speed.
- **Chaining batches:** subscribe an `EditorApplication.update` callback from `execute_code` that calls `Start` for the
  next batch when `!DuelSim.Busy`. Leaving play mode stops everything.
- **Gotchas:**
  - Matchup names must be `<variant> vs <enemy>` for `sim_report.py` to group them.
  - Seeds are paired by enemy label and fight index (`PairedSeeds`), so variants meet the same enemy draws; keep the
    same `Fights` count and seed across variants you compare.
  - Don't recompile or let Unity refresh during a batch: it reloads the domain and the batch is lost. Writing `.cs`
    files while one runs is safe only while the editor isn't focused.
  - A ritual in either slot works: `Minor` / `Major` are just the two altars.
- **Hubris gods:** `DuelSim.God("Zeus", crossingsBefore, withRule)` builds a god as it comes down (deck, entering row,
  rituals, health, 5 Gold) from `HubrisGods`. A side's `Rule` (a `Func<Player, StaticPlayerEffect>`) is put on its
  player when the fight is built, which is how the Tallest Tree runs headless.
- **`DesignCatalogue.Write()`** (same setup, or Tools → Design Catalogue in play mode) regenerates
  `Docs/Design/Catalogue.md` from the code: every card, ritual and trinket with where players get it and which enemies
  use it, then every enemy deck by pool. Run it after content changes.
