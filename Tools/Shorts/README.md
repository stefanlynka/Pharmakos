# Shorts pipeline

Vertical short-form videos (TikTok, YouTube Shorts, Instagram Reels) made from real gameplay, end to end:
record scripted takes in the editor, then render them into a finished 1080x1920 MP4 with captions, music,
camera moves, loudness mastering and an end card. Built so an agent can make a whole short from one prompt
("make a short about Poseidon's ritual"); the `make-short` skill (`.claude/skills/make-short/SKILL.md`) is
that procedure step by step.

```
prompt ──> story (hook, beats, payoff) ──> footage: library recording, or a new take (ShortsScript)
       ──> spec (JSON) ──> make_short.py ──> review (sheet, frames, render.txt) ──> Claude/Shorts/<name>/
```

| File | What it is |
|---|---|
| `make_short.py` | The renderer (9:16 shorts, or 16:9 trailers with `"format": "landscape"`), plus helpers: `--plan`, `--list`, `--info`, `--sheet`, `--music`, `--beats` |
| `review.py` | A strip of chosen frames from any video, for checking a render |
| `build_assets.py` | Builds `assets/title.png` (title strip) and `assets/keyart.png` from the key art (git-ignored; the renderer builds them on first use, rerun if the key art changes) |

**Brand images:** the old key art behind `title.png` / `keyart.png` is a one-shot AI image the developer considers outdated: don't use it for new material. The real logo is the carved HECATOMB on the main-menu altar; `Claude/Marketing/Brand/` has it cut out as a wordmark (terracotta, bone, black), copied to `assets/wordmark.png` and `wordmark_clay.png` for `"end": {"image": "wordmark.png"}`. For trailers, end on the menu flight instead (see Landscape below).
| `specs/*.json` | One spec per short (the finished examples are good starting points); `specs/v2/` are the hook-led shorts, `specs/trailer/` the 16:9 trailer and teaser |
| `takes/*.take` | Reusable takes: scripted fights that record footage (`library.take` records them all) |
| `Research.md` | Platform specs, what works for indie game shorts, sources (December 2026) |
| `Assets/Scripts/Dev/ShortsScript.cs` | The take language (runs in the editor) |
| `Assets/Scripts/Dev/ClipDirector.cs` | Records frames, sound, pointer track and markers |

Output and recordings are git-ignored: recordings in `Claude/Clips/<name>/`, shorts in `Claude/Shorts/<name>/`.

Needs Python 3 with `numpy`, `Pillow` and `imageio-ffmpeg` (`pip install numpy pillow imageio-ffmpeg`; or set
`FFMPEG` to an ffmpeg binary).

## 1. Footage

### The library

Recorded at 3840x2160 with the game's music muted (the edit adds music). `make_short.py --list` shows every
recording with its markers. Re-record any of them with its take (section 2).

| Recording | Showcase | What happens | Markers |
|---|---|---|---|
| `poseidon_flood` | 1 Cliffs | Poseidon's Minor ritual on your portrait: a wave, and the three weakest enemies (Sheep, Prey, Sheep) die. Hector then kills the Rat | `@ritual minor` (release; wave ~0.3 s later, deaths +1 to +2.3 s), `@flooded`, `@attack Hector` |
| `old_ones_rise` | 2 The Gate | Old Ones' Minor ritual summons Typhon and Echidna (with Sprint) onto your row; Zeus' Major ritual strikes the Minotaur for 4 (it survives) | `@ritual minor`, `@risen`, `@ritual major` (strike +0.2 to +1.3 s), `@struck` |
| `aphrodite_betrayal` | 3 | Aphrodite's Major ritual turns an enemy follower to your side; Paris attacks | `@ritual major`, `@turned`, `@attack Paris` |
| `chain_of_deaths` | 4 Hunt | Lightning hits the whole enemy row; on-death effects set each other off, the enemy gains gold and refills its row. Messy story: check before using | `@cast Lightning`, `@chain`, `@attack Typhon` |
| `price_of` | 5 | The three Price Of spells, each sacrificing one of your followers: Reprisal (damage), Knowledge (draw 2), Legacy (Peltasts) | `@cast PriceOfReprisal`, `@reprisal`, `@cast PriceOfKnowledge`, `@knowledge`, `@cast PriceOfLegacy`, `@legacy` |
| `clash_of_heroes` | 6 | Three attacks: Achilles into the Hydra, Cerberus into the Minotaur, Hector into the Gorgon | `@attack Achilles`, `@hydra`, `@attack Cerberus`, `@minotaur`, `@attack Hector`, `@gorgon` |
| `twist_of_fate` | 7 Fates | The enemy casts Twist of Fate as the fight loads: a golden strike and buffs revealed (2.1-3.6 s) | `@start`, `@loaded` |
| `hades_returns` | 8 Throne | Achilles and the Cyclops trade; Hades' Minor ritual brings the last follower to die back on your side | `@attack Achilles`, `@traded`, `@ritual minor`, `@returned` |
| `enemy_turn` | 6 | An attack, then a whole enemy turn (attacks, plays) | `@attack Hippeis`, `@end turn`, `@enemy turn`, `@my turn` |

Older 1080p recordings (`combat_*`, `menu_*`, `shop_buy`, `styx_cross`, `temple_*`, `event_pandora`, `map_event`,
`ritual_*`, `card_reward`) are the Steam GIF takes (`Tools/Clips`): fine for wide shots (zoom 0.5 or less), soft
when cropped to 9:16.

A marker labelled `cast X` / `attack X` / `ritual minor` is the moment the drag is **released**; the effect plays
after it, and the next marker is when everything has settled.

### Look before you cut

Never write a caption from a take's description alone: check what is on screen.

- `python Tools/Shorts/make_short.py --sheet REC [every] [start] [end]` makes `Claude/Clips/REC_sheet.jpg`, a
  contact sheet with times and markers. Use 0.25-0.35 s steps around the moment you want.
- Say only what the footage shows (the flood kills three, not six; Zeus' strike damages, doesn't kill).

## 2. Recording a new take

Needs the editor (take the Unity lock, root `CLAUDE.md`). In play mode, from MCP `execute_code`:

```csharp
GameViewSize.Set(3840, 2160);                              // once: record at 4K, the crop stays sharp
ShortsScript.Run("Tools/Shorts/takes/NAME.take");          // or the script text itself
ShortsScript.Status                                        // poll until it starts with "done" (or "failed")
ShortsScript.Check("Tools/Shorts/takes/NAME.take")         // parse only
ShortsScript.Describe()                                    // the staged fight as targets (see below)
```

4K records at ~40 fps with no dropped frames or sound gaps, about 1 GB per 15 s (JPGs). Delete recordings you're
done with from `Claude/Clips`. Warnings (an illegal target, a missing card) appear in `Status` and the console as
`ClipDirector: warning: ...` and list the legal targets: fix the take and record again.

### Writing a take

Start from a showcase board (`showcase N`, the `ShowcaseSetups` list) or stage your own (`row`, `hand`,
`rituals`... then `load`). Then call `ShortsScript.Describe()` once to list each follower's attack targets, your
hand with costs and legal targets, and your altars' targets, and write the moves from that.

Takes follow one pattern (copy `takes/poseidon_flood.take`):

```
chamber                     # start the test chamber if needed, wait for your turn
showcase 1                  # load a showcase board
ui nobuttons                # hide buttons for the recording
music off                   # record without music (the edit adds it)
teleport pt:0.62,0.62       # park the pointer
record poseidon_flood       # start recording to Claude/Clips/poseidon_flood
wait 0.8
mark start
ritual minor player:human away
mark flooded
wait 0.6
attack Hector ai:Rat away
wait 0.6
move pt:0.74,0.58 0.6
wait 0.8
stop
music on
ui all
```

### The take language

One command per line, `#` comments.

| Command | Does |
|---|---|
| `chamber` | Start the test chamber (if not in it) and wait for your turn |
| `showcase N` / `bench N` | Load showcase N (`ShowcaseSetups`) or cue bench N (`CueTestSetups`), wait for your turn |
| `board X`, `portrait X`, `rituals Minor Major`, `health H A`, `offerings N`, `chariot on\|off`, `row human\|ai A, B`, `hand human\|ai A, B`, `trinkets A, B` | Stage a custom fight (class names) |
| `load` | Build the staged fight, wait for your turn (defaults: no Chariot, offerings 4, health 20/24) |
| `ui all\|nobuttons\|none` | Capture mode's UI level |
| `cursor on\|off` | Draw the stand-in cursor or not |
| `music on\|off` | Unmute / mute the game's music |
| `timescale X` | Time.timeScale |
| `record NAME` / `stop` | Start / stop recording |
| `mark LABEL` | A named marker (`@LABEL` in specs) |
| `focus TARGET\|pointer\|none` | What the camera should follow in the edit (default: the pointer) |
| `teleport T`, `move T [s]`, `hover T [s]`, `press`, `release`, `click T [s]`, `drag A B [s]` | Pointer moves |
| `play Card [slot N] [away]` | Drag a follower from your hand onto your row; marker `played Card` |
| `cast Spell TARGET [away]` | Drag a spell onto a target; marker `cast Spell` |
| `attack Follower TARGET [away]` | Drag your follower onto a target; marker `attack Follower` |
| `ritual minor\|major TARGET [away]` | Drag from your altar onto a target; marker `ritual minor` |
| `endturn [timeout]` | End the turn and wait out the enemy's; markers `end turn`, `enemy turn`, `my turn` |
| `cam cut X,Y,Z look X,Y,Z [fov F] [roll R]` | Put the board camera there, looking at that point (world positions, below) |
| `cam move X,Y,Z look X,Y,Z [fov F] [roll R] over S [linear]` | Glide there from wherever it is, over S seconds |
| `cam home` | Back to the game's own camera (also happens by itself when the take ends) |
| `now cast Spell T`, `now attack Follower T`, `now ritual minor\|major T` | Make the move at once, without the pointer: for shots where the camera isn't at home |
| `wait s`, `idle [timeout]`, `myturn [timeout]` | Waits (idle: nothing animating or queued) |
| `call Type.Member.Method(args)` | Call any static method by reflection |
| `log text` | A note in the take log |

`away` eases the pointer off the target after the release, so the target's hover popup (large at 9:16) doesn't
cover the payoff, and holds the edit's camera on the release point until the action settles (it would otherwise
follow the pointer off). Use it on payoff moves.

**Low cinematic angles** (`cam`): the game's camera sits at (0, -19.5, -33.8). The rows are at y 8 (yours) and y 16.8
(the enemy's), both x -19 to 19; your portrait is at (0, -6.9, 31), the enemy's portrait or a god's temple at
(0, 28.4, 31.6). A slow push-in from low and to one side looks best, for example
`cam cut -8,-13,-2 look -1,15,32 fov 46 roll 3` then `cam move -1,-7,0 look 0,17,32 fov 46 over 2.6`. The pointer can't
reach the hand or the altars from there, so use `now`, and park it at `pt:1.6,1.6` to keep popups away.

Targets: `hand:Card` (`hand:Card.2` the second one, `hand:#N` by index), `human:Follower`, `ai:Follower`,
`slot:human:N|end`, `player:human|ai`, `altar:minor|major`, `discard`, `ui:Label` (a button's text),
`go:GameObjectName`, `pt:x,y` (screen fractions from the top left).

## 3. The spec

A JSON file (lines starting with `//` are comments) in `specs/`. Times in shots, punches, shakes and keys can be
seconds or markers: `"@ritual minor+0.4"` is 0.4 s after that marker in the shot's recording; `"end"` is the
recording's end; an `out` of `"+2.5"` is 2.5 s after `in`.

```jsonc
{
  "name": "poseidon_wave",                 // output folder and file name
  "layout": "band",                        // optional: "band" (board lower, text band on top) or "full"
  "music": {"track": "SeasideCliffs", "start": 184, "db": -4, "fade_in": 0.3},
  "game_audio_db": 0,                      // optional: the recordings' sound
  "shot_defaults": {"clip": "poseidon_flood", "zoom": 1.0},
  "shots": [
    {"in": "@ritual minor-1.2", "out": "@flooded-0.1", "zoom": 0.8, "y": 0.75, "punch": ["@ritual minor+0.4"]},
    {"in": "@attack Hector-0.9", "out": "end", "zoom": 0.9, "transition": "flash"}
  ],
  "texts": [
    {"text": "Poseidon drowns the *weak*.", "style": "hook", "at": 0, "until": 4.25},
    {"text": "Then Hector takes the *Rat*", "style": "caption", "shot": 1, "at": 0.2, "for": 2.0, "anim": "words", "y": 1210}
  ],
  "sfx": [{"file": "Assets/.../hit.wav", "at": 3.2, "db": -3}],
  "end": {"duration": 3.0, "style": "overlay", "lines": ["Wishlist on Steam", {"text": "Free demo out now", "style": "small"}]},
  "post": {"title": "...", "caption": "...", "hashtags": ["deckbuilder", "roguelike"], "notes": "..."}
}
```

**Shots** (each key can also go in `shot_defaults`):

| Key | Default | Meaning |
|---|---|---|
| `clip` | | Recording name in `Claude/Clips` |
| `in`, `out` | 0, `"end"` | Recording time (seconds, `@marker±s`, `+s`, `end`) |
| `speed` | 1 | Playback speed; below 0.75 blends frames for smooth slow motion |
| `ramps` | | `[{"from": "@a", "to": "@b", "speed": 1.6}]`: speed changes inside the shot (recording times) |
| `zoom` | 1 | 1: the recording's full height fills 1920 px (a 9:16 slice of the 16:9 game). Above 1 closer; below 1 wider, with blurred fill above and below (0.32 shows the whole frame) |
| `y` | 0.5 | Where the picture sits when zoom < 1: 0.75 pushes the board down, leaving a top band for text |
| `focus` | `"track"` | What the frame follows: `track` (the take's `focus`, else the pointer), `pointer`, `center`, or `[x, y]` fractions |
| `follow`, `follow_amount`, `follow_center` | 0.45, 0.75, [0.5, 0.45] | Smoothing time (s), how far toward the pointer the frame swings (0 = fixed), and the point it swings from |
| `keys` | | `[{"at": 1.0, "zoom": 1.3, "focus": [0.5, 0.3], "ease": 0.6}]`: camera keyframes (`at` in shot seconds or `@marker`) |
| `punch` | | Short zoom bumps for hits: `["@attack X+0.35", {"at": 1.2, "amount": 0.12, "length": 0.3}]` |
| `shake` | | `[{"at": "@x+0.5", "length": 0.35, "amount": 10}]` (output pixels) |
| `transition` | `"cut"` | Into this shot: `cut`, `flash` (a quick bone-white flash) or `fade` (up from black) |
| `background` | `"blur"` | Fill behind a wide shot: `blur` (of the frame itself) or `black`; `background_dim` 0.32 |
| `audio`, `audio_db` | true, 0 | Use / trim this shot's game sound |
| `grade` | true | The house vignette |
| `hold`, `hold_dim` | 0, 0.35 | Freeze the shot's last frame for `hold` seconds (a "what happens next" beat, or a logo held under the end lines); the frozen frame slowly desaturates and dims by `hold_dim`. The recording's sound runs on past the freeze and fades out |
| `fade_in`, `fade_out` | 8 frames, 0 | Length of a `fade` transition in; `fade_out` dips this shot to black over its last seconds |
| `card` | | `{"card": 2.3}` is a shot with no recording: black, or `"still": {"clip", "at", "dim", "blur"}` for a dimmed, blurred frame behind a title |

**Texts**: `text` (markup: `*word*` terracotta, `_word_` gold, `~word~` blood red, low contrast on the dark band: prefer terracotta there), `style`, `at`, `until` or `for`
(default 0.3 s a word + 0.6, at least 1.2), `shot` (makes `at`/`until` relative to that shot, and lets them be
`@markers`), `anim` (`pop` default, `fade`, `words` word by word, `slide`), `y`/`x` (centre, output pixels),
`scrim` (dark band behind; on by default for hooks), `colour` ([r, g, b]). A text at 0 is fully visible on frame 0.
Text is kept inside the safe zone automatically, and long hooks shrink to three lines.

| Style | Font | Size | Default y | Use |
|---|---|---|---|---|
| `hook` | Cinzel Bold | 96 | 420 | The headline, frame 0, 3-7 words |
| `caption` | Alegreya Sans Bold | 72 | 1120 | Beats and labels |
| `label` | Alegreya Sans Bold | 56 | 1180 | Small labels |
| `big` | Cinzel Bold | 130 | 760 | A number or one word |
| `cta` | Alegreya Sans Bold | 64 | 1060 | End card lines |
| `small` | Alegreya Sans Bold | 48 | 1230 | Fine print |

**Music**: `track` (a file name in `Assets/Resources/Audio/Music` without `.mp3`) or `file`; `start` (s); `db` is
the music's average level relative to the game sound's (default -3; the tracks differ by 15 dB, so this keeps the
balance the same whichever you pick; `gain_db` applies a raw gain instead); `fade_in`, `fade_out` (1.2);
`duck_db` (5): how far it dips under loud game moments. `--music TRACK [step]` prints a track's loudness over
time, to start where it has energy (for example Caves 96-150 s, SeasideCliffs 184-220 s, Bacchanalia, Hades).

**Music edits**: instead of one `track`, `"segments": [{"track", "start", "at", "length", "xfade", "fade_out"}]` lays
pieces of one or more tracks end to end (`at` in output seconds; later pieces crossfade in over `xfade`, 0.25 s;
`fade_out` ends a piece, e.g. 0.1 s for a hard cut into silence before a logo). `--beats TRACK [start] [end]` prints
a track's tempo, beat times and strongest hits, to land cuts and impacts on them.

**Sound effects**: `"sfx": [{"file": "Tools/Shorts/assets/logo_hit.wav", "at": 67.5, "db": -3}]` (output seconds).
`logo_hit.wav` is a low timpani + bass drum + tuba + horn hit with a long tail, built from the game's own instrument
samples, for a logo landing after silence.

**Landscape (trailers)**: `"format": "landscape"` renders 1920x1080 with its own text styles (`title` for full-screen
cards, `hook` at the top, `caption` low, `kicker`), safe zone and end card. A 4K recording at zoom 1.0 fills the
frame; up to ~1.5 stays sharp. The trailer ends on the main menu flight (`menu_flight_4k`, 11.6-13.25 s, held):
the carved HECATOMB on the altar is the logo, so the end card uses `"image": "none"` and only draws its lines
from `lines_y`.

**End card**: the last `duration` seconds blur and dim the gameplay behind the title strip and `lines`. `style`
`overlay` (default, gameplay stays faintly visible) or `card` (full key art). `blur`, `dim`, `logo_y`.

**Post**: written to `post.md` with the title, caption and hashtags for each platform.

### Layouts that work

- **Band** (`"layout": "band"`, or zoom 0.8 + y 0.74): the board sits lower with a blurred band above. The hook
  (y 380-420) and labels (y 470-600) live in the band, so text never covers the enemy row, where most payoffs
  happen. The default choice.
- **Full** (zoom 1.0): the board fills the frame and follows the action. More immersive; put text low
  (captions at y 1210, over your portrait) and keep the hook short.
- Zoom above 1.1 makes hover popups and card art huge; above ~1.5 the 4K source upscales (soft).

## 4. Render and review

```
python Tools/Shorts/make_short.py --plan Tools/Shorts/specs/NAME.json      # timeline + safe-zone warnings, instant
python Tools/Shorts/make_short.py Tools/Shorts/specs/NAME.json --preview   # half size, fast
python Tools/Shorts/make_short.py Tools/Shorts/specs/NAME.json             # final (~10-15 s for a 10 s short)
python Tools/Shorts/review.py Claude/Shorts/NAME/NAME.mp4 0 1.5 3.2 ...    # chosen frames side by side
```

`Claude/Shorts/NAME/` then holds `NAME.mp4` (1080x1920, 30 fps, H.264 High, AAC 320k, -14 LUFS, -1.5 dBTP),
`cover.jpg` (frame 0), `sheet.jpg` (a frame every 0.5 s), `frames/`, `post.md` and `render.txt` (duration, loudness,
shots, warnings).

Check every render, frame by frame on the sheet, before calling it done:

- frame 0 reads as the hook on its own (text plus the moment);
- no text over the action, no text cut off, nothing in the bottom-right button column;
- the payoff is on screen long enough and not under the end card or a popup;
- every claim in the text is what the footage shows;
- `render.txt`: loudness about -14 LUFS, no warnings.

## 5. What makes a good short (from `Research.md`)

- **Hook on frame 0**: the payoff image plus a 3-7 word headline. No logo, no fade-in. Lead with what isn't
  generic: gods, rituals, sacrifice, offerings, the Styx; not "a roguelike deckbuilder".
- **Length**: payoff loops 8-15 s, most videos 12-30 s, never over 59 s.
- **Pacing**: something changes every 1.5-3 s (a cut, punch, text or VFX hit). Speed up the slow parts (1.3-2x),
  play the payoff at 1x.
- **Text**: assume sound off. Hold text at least 1 s (about 0.3 s a word + 0.5). Keep it in x 120-888, y 288-1248.
- **Sound**: only the game's own music and sound (no trending audio, no Content ID trouble).
- **CTA**: name + "Wishlist on Steam" for the last 2.5-3 s, overlaid on gameplay. A question in the caption
  drives comments ("Which god would you sacrifice to?").
- **Formats** that work for indie games: payoff loop, "this card is broken", ritual showcase, montage
  ("Legends collide"), myth explainer ("In myth... so in Hecatomb..."), before/after polish, reply to a comment,
  devlog "I'm making a game where..." (needs the developer's voice or face: not automatable).
- **Words**: giving things to the Styx is *tribute*, killing your own follower is *sacrifice*; Gold is not an
  offering (root `CLAUDE.md`).
- **Posting** (by hand, the developer's call): the same clean master to TikTok, Shorts and Reels, a day apart,
  2-3 a week around big beats (demo updates, Next Fest, launch). Expect 0.1-0.5% view-to-wishlist and mostly
  flops; judge a format after 8-10 posts.

## 6. Gotchas

- **Sound**: recordings tap the final mix after the master limiter, so they sound like the game. A take with
  `music off` has clean board sound for the edit's own music.
- **GC pauses drop audio**: ClipDirector reads frames into pooled native arrays and encodes them off the main
  thread; allocating big managed arrays per frame made the GC stall the audio thread (0.5 s lost in a 13 s take).
  Keep it that way.
- **MCP right after entering play mode**: the first `execute_code` can come back as an empty failure while the
  game starts; call it again.
- **First-time hitches**: the editor stalls the first time some effects play; record twice or cut around it.
- **Hover popups**: the pointer hovering the target after a drag shows its card popup; use `away`.
- **Chain reactions** can tell a different story than intended (the enemy's on-death effects); always check the
  sheet.
- **Fonts**: Cinzel is a variable font; the renderer picks its Bold instance.
- **Brand art**: there is no transparent logo; `build_assets.py` cuts a feathered title strip from the key art.
