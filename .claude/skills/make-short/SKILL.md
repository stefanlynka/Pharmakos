---
name: make-short
description: Make a finished vertical short-form video (TikTok / YouTube Shorts / Reels) of Hecatomb from one description - pick or record gameplay, write the edit spec, render with captions, music and end card, review it, deliver the MP4 and post copy. Use when the developer asks for a short, a TikTok, a Reel, a vertical clip or a social video of the game.
---

# Make a short

The developer describes a short ("a short about Poseidon's ritual", "a 'this card is broken' video about Price of
Legacy") and gets back a finished, reviewed MP4 plus post copy. Everything is in `Tools/Shorts/README.md`: read it
first (the take language, the spec format, layouts, the footage library and the review checklist). Background on
platforms and formats: `Tools/Shorts/Research.md`.

Never post or upload anything: the developer publishes by hand. Never change card text, stats or balance to get a
better shot. Commit only the spec and take files you added (`Tools/Shorts/specs`, `Tools/Shorts/takes`); renders
and recordings stay in the git-ignored `Claude/` folders.

## 1. Story first

Write down, before touching footage:
- **Hook** (frame 0): 3-7 words, about what isn't generic (a god, a ritual, sacrifice, a monster, the Styx).
- **Beats**: 2-4 moments, each 1.5-3 s, building to one **payoff**.
- **Length**: 8-15 s for a payoff loop, 12-30 s otherwise, never over 59 s.
- **CTA**: "Wishlist on Steam" (+ "Free demo out now" while the demo is live) for the last 2.4-3 s.
- Use the game's words: *tribute* (to the Styx), *sacrifice* (your own follower), offerings are Blood, Bone, Crop,
  Scroll (not Gold).

## 2. Footage

1. `python Tools/Shorts/make_short.py --list` shows the recordings and their markers; the README's library table
   says what each shows. If one fits, use it.
2. Otherwise record a take (needs the editor: take the Unity lock from the root `CLAUDE.md`, release it when done):
   - write `Tools/Shorts/takes/NAME.take` from the pattern in the README (showcase board or staged fight, `ui
     nobuttons`, `music off`, `record`, marks, actions with `away` on payoff moves, `stop`);
   - play mode, `GameViewSize.Set(3840, 2160)`, `ShortsScript.Describe()` after staging to pick legal targets,
     `ShortsScript.Run(...)`, poll `ShortsScript.Status` until `done`. The first `execute_code` right after
     entering play mode can fail empty: call it again;
   - a `ClipDirector: warning` means an illegal move: fix the take and record again.
3. **Look at it**: `--sheet REC 0.3 START END` around the moments you need, and read the image. Note what actually
   happens (who dies, what's damaged, what the enemy does). Captions must match it.

## 3. Spec

Write `Tools/Shorts/specs/NAME.json` (copy the closest example: `poseidon_wave.json` payoff loop, `old_ones.json`
ritual showcase, `legends_collide.json` montage). Defaults that work:
- `"layout": "band"` (board lower, hook and labels in the top band); hook `y` 380-420, labels/captions in the band
  at `y` 470-600, or low captions at `y` 1210;
- shots in and out on markers (`"@ritual minor-1.2"`); start a shot ~1 s before a drag is released so the move
  reads; `punch` on hits (`"@attack X+0.35"`), `flash` between shots;
- music: `--music TRACK 4` to find an energetic stretch; `db` -3 to -4;
- `post`: title (with #Shorts), a caption ending in the wishlist line or a question, 3-5 hashtags.

`python Tools/Shorts/make_short.py --plan SPEC` checks the timeline and safe zone instantly.

## 4. Render and review

- `python Tools/Shorts/make_short.py SPEC` (10-15 s per 10 s of video).
- Read `Claude/Shorts/NAME/sheet.jpg`, then `python Tools/Shorts/review.py VIDEO t1 t2 ...` at the hook, each
  beat, the payoff and the end card. Go through the README's checklist: frame 0 reads alone, no text over the
  action or under a popup, payoff visible before the end card, claims match the footage, `render.txt` at about
  -14 LUFS with no warnings.
- Fix and re-render until it passes. Two or three rounds is normal.

## 5. Deliver

- Send the MP4 (`SendUserFile`), with `cover.jpg` if useful, and paste `post.md`'s title and caption in the reply.
- Say what footage it used, any judgement calls (hook wording, cuts), and anything that needs the developer's eye.
- Commit the new spec and take (one commit, existing message style).
