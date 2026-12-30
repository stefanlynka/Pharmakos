# Art generation (ComfyUI)

`hecatomb_art.py` makes Hecatomb art on the local ComfyUI server (Ubuntu drive, `~/comfyui`) in the game's locked
style, and saves a sidecar JSON with every setting next to each image so any image can be remade exactly.

| File | What it is |
|---|---|
| `hecatomb_art.py` | The generator: `gen` (one subject), `batch` (a spec), `finish` (full render of picked drafts), `edit` (Kontext), `sheet` (contact sheet), `rerun` (remake from a PNG's metadata) |
| `styles.json` | The locked style: model, LoRAs, sampler, and one entry per kind of art (`god`, `card`, `event`, `particle`) |
| `specs/*.json` | Batch specs: `consistency` (first style test), `cardstyle` (June vs black-start card recipes), `speed` and `steps` (benchmarks) |

Output is git-ignored: `Claude/Art/<run>/<name>_<seed>.png` + `.json`. ComfyUI keeps a copy in
`output/Hecatomb_Claude/<run>/`. Images that already exist are skipped, so an interrupted batch just reruns.

```
python3 Tools/Art/hecatomb_art.py gen --kind god --name PanMinor --static "deep green" --count 4 \
    --subject "an ancient greek god, pan, he has curling goat horns ... the background is dark tangled trees"
python3 Tools/Art/hecatomb_art.py gen --kind card --name Thunderclap --no-guard --seeds 101,202 --subject "..."
python3 Tools/Art/hecatomb_art.py batch Tools/Art/specs/consistency.json
python3 Tools/Art/hecatomb_art.py sheet Claude/Art/consistency
python3 Tools/Art/hecatomb_art.py rerun Assets/Resources/Images/Rituals/AphroditeMinor.png
```

`--dry-run` prints the assembled prompts without queueing anything.

## Fast workflow: draft, pick, finish

```
python3 Tools/Art/hecatomb_art.py gen --kind card --name Shade2 --draft --count 12 --run shade --subject "..."
python3 Tools/Art/hecatomb_art.py sheet Claude/Art/shade
python3 Tools/Art/hecatomb_art.py finish Claude/Art/shade/Shade2_draft_<seed>.png [more drafts...]
```

- **Drafts** (`--draft`, on `gen` and `batch`): Flux Q8_0 at 6 steps, ~11 s a card (the full recipe takes 41 s).
  Composition is clear enough to pick from; detail is soft.
- **Finish** repaints the picked draft with the full recipe at denoise 0.55 (11 of the 20 steps, ~18 s), so the
  final keeps the composition you picked. `--fresh` re-renders the seed from scratch instead, which drifted to a
  different composition on 1 of 4 test seeds.
- Measured 2026-12-18 at 512x768 (`Claude/Art/speed*`, `steps`, `finish*`):

| Setup | Time | Notes |
|---|---|---|
| Q5, 20 steps (shipped recipe) | 41 s (2.0 s/step) | reproduces shipped art exactly |
| Q8, 20 steps | 32 s (1.57 s/step) | Q8 is *faster* than Q5 on ROCm, and closer to full Flux; same look, but not seed-identical to Q5 |
| Q8, 6 steps (draft) | 11 s | composition holds; 4 steps smears |
| EasyCache (`--cache 0.2`) | ~2x | adds grain; not worth it |
| finish (repaint 0.55, 11 steps) | 18 s | same quality as 20 steps |

- Tried and reverted: `--use-pytorch-cross-attention` + `TORCH_ROCM_AOTRITON_ENABLE_EXPERIMENTAL=1` in
  `~/comfyui/webui.sh`. No speed change at any size (cards, 768 gods, Kontext), and it broke exact reproduction.
- ComfyUI's `BasicScheduler` always runs `steps` steps even when denoise < 1, so a partial repaint needs fewer
  steps set explicitly (`finish` does this).

## Picking drafts: board and picker

For a big content push (the Hubris update), `board.py` drafts 8 options per item from specs in `specs/hubris/`
(`zeus`, `cards`, `acolytes`, `rituals`, `icons`) into `Claude/Art/hubris/<Name>/r<round>/`, and `picker.py` serves a
page (http://127.0.0.1:8765) showing them with the card text and the art in game now. Lock one in (1-8, Enter) or
flag a redraft with a note (R, Ctrl+Enter); arrows move between items. Decisions land in `Claude/Art/hubris/_picks.json`.

```
python3 Claude/Tools/picker.py &
python3 Tools/Art/board.py draft Tools/Art/specs/hubris/zeus.json   # draft what isn't drawn yet
python3 Tools/Art/board.py status                                   # locked / flagged / waiting
python3 Tools/Art/board.py finish --install                         # repaint picks at full quality, copy into Assets
```

- `finish --install` writes `<Name>.png`; where a card's art is still an older `<Name>.jpg` it re-encodes the pick over
  that file instead (JPEG quality 95), so Resources never holds two assets with one name and the `.meta` keeps its GUID.
- `--root Claude/Art/<board>` keeps a separate job on its own board (the December restyle of flagged in-game cards
  uses `Claude/Art/restyle`, specs in `specs/restyle/`: `make_spec.py` fills each card's text and current art from
  `Docs/Design/Catalogue.md`). An item's `variants` list gives one round two prompt angles (or two `init` denoise
  levels); the round's seeds take them in turn. `supervise_drafts.sh` passes `$BOARD_ARGS` on to every draft call.
- **Picking from a phone:** `Claude/Tools/remote_picker/build.py` turns a board into a private claude.ai page (index.html,
  items.json, JPEG drafts) whose picks live in the page's database (`picks/<Name>`); `build.py pull <db dump>` writes
  them back into the board's `_picks.json`, so `finish` works unchanged. Each round is one JPEG strip (its drafts side
  by side) because an artifact holds at most 512 files; one file per draft ran out at about 85 cards.
  Its "More drafts" button (or a blank redraft note) saves the note "More drafts, same prompt": draw a round that
  changes nothing but the seeds (for an init-based round, new inits made the same way). Older notes of "." or one stray
  letter meant the same.
- A redraft is a new entry in the item's `rounds` list in its spec (note + changed subject); `draft` then draws round 2.
  Each round inherits the round before it, except that a round giving a new `subject` drops an inherited `t5` and `variants`
  (both override the subject; before 21 Dec they silently kept old prompts or inits). `--only` and `--rounds` limit
  `draft` to some items and rounds; `finish --only` finishes some picks.
- A pick whose sidecar says `"finished": true` (a hand fix: `eyefix.py`, `staticband.py`, Kontext edits) is installed
  as it is, not repainted.
- **Gods' eye static: paint it, don't prompt it.** Prompted static comes out as a blindfold, bandage or blood.
  Draft the god with the face uncovered and no static in the prompt, in a spec round with `"full": true` (rendered at
  full quality, so no finish repaint), then `staticband.py <render> --eyes x,y --colour r,g,b --denoise 0.25` paints
  the static and repaints it, keeping the repaint only around the band. `--look strands` (default) is a skein of
  thread like DionysusMinor's; `--look tangle` is wiry curls (the repaint brushes them into a dark woven band); use
  `--core 50 --half-height 15` on a small face. Learned 21 Dec: crisp drawn shapes (scan lines) never look painted;
  above ~0.30 the repaint paints the eyes back or turns the band into a glossy streak or plank; prompting the static
  at full quality gives a blindfold; Kontext gives neon. (`--finish` still takes a 6-step draft, but the draft + 0.55
  finish route came out flatter and more orange than the shipped ritual paintings, which are full txt2img renders.)
- **Ritual paintings keep the sibling's palette:** the god's static colour as the background (Hephaestus a dark blue
  cave, Dionysus deep red vines), the robes from the sibling, and one warm accent. Firelit scenes ("lit by the glow of
  a forge", "in the firelight") wash the whole painting orange and stop matching the god's other painting.
- Shaped tools in hands (blades, hammers, shears) are unreliable; give the god something shapeless to hold (molten
  bronze) or put the object down (a glowing bar on the anvil).
- Installs go where the game looks: `Images/Cards/<Class>.png`, `Images/Rituals/<Class>.png`,
  `Images/Icons/Trinkets/<Class minus "Trinket">.png`. New PNGs there import as sprites (`Assets/Editor/ArtImportDefaults.cs`).
- Icons (`kind: icon`) are painted on white with the shipped icon recipe, then cut out and framed on the marble disc
  (`board.frame_icon`); the picker shows them framed, and `finish` repaints the raw painting and frames it again.

### Boards so far worth knowing

- `specs/december` (root `Claude/Art/december`): plain basic followers, yellow Sprint cards, spells without people, and the
  icons of the enemies' Twist of Fate gifts. The rules they follow are in `Docs/StyleGuide.md`, "Art cohesion".
- `specs/december/portraits.json` and `moros.json` (root `Claude/Art/portraits`): every new enemy portrait for review, the
  one in the game first, plus new Argonauts and Moros drafts. Portraits: keep the subject in the upper two thirds (the
  health ring covers the bottom middle), and say where the wind blows from, or a sail hangs any way it likes.
- **Finish with `--matte`** (`board.py finish --matte`, `matte.py`; run it with `~/comfyui/comfyui_env/bin/python`). Stefan kept
  choosing the soft 6-step drafts over their finished versions, which he called shiny and crisp. Any repaint does that, even at
  denoise 0.2, so the draft stays the picture and only a third of a light repaint's brushwork goes in, highlights held down.
- **Greek, not medieval:** "king" and "crown" bring spiked crowns, collars and halos. Name a himation, an olive wreath, a plain
  gold band, a wooden staff, doric columns. Fruit and eyes turn photographic: ask for rough dabs, or shadow over the eyes.
- **Many arms:** Flux paints two, whatever the prompt says. `arms_guide.py` draws a giant with a fan of arms to repaint from.
- **Hidden eyes:** asking for shadow or a hood isn't enough for a close-up. Repaint (0.68) from a guide that already has something across the eyes; Poseidon's came from a crop of his Minor ritual. Keep the guide crisp: a blurred one gives blurred drafts. Repainting doesn't cure the blur (sharpen instead), and make the guide 768 px: a 1024 px guide gives a 1024 px portrait, which draws a third too big in its frame.
- What fights the model: "nobody in the chariot" paints a driver, and winged sandals come out as birds. Describe the object
  as a still life and leave people out of the prompt altogether, even to deny them.
- **A card with text shows only a strip of its painting**: 14% to 55% from the top, the full width bar 5% each side. Put the
  subject there. If a good draft has it lower, give the item `"lift": 0.25` in its spec (and in the board's `_items.json`):
  `finish` slides the painting up by that share and stretches what's under it, which the text covers.
  That's the enlarged card on hover. On the board and in hand the card shows nearly the whole painting, so don't shrink the
  subject to fit the strip: put its telling part (a face, the chariot's body) there and let the rest fill the card.
- **Scale and focus** (`specs/december/ratchariot.json`): Flux draws any animal huge unless something of known size is beside
  it (the Rat stands on an amphora). For a vehicle, name its parts and give it one small horse; "ornate" draws Thai and
  Indian carriages, so name Greek parts instead (a pediment roof, thin columns).
- **Things Flux can't build: model them, then repaint.** `chariot_guide.py` draws a correct Greek chariot from any angle (needs
  numpy: run it with `~/comfyui/comfyui_env/bin/python`). Stand it on a painted landscape (`--back`; a plain backdrop repaints
  flat), then `gen --init` at denoise 0.36-0.43. At 0.48 and up it drifts back into a coach.
  `--horses 1` or `2` hitches horses to it in the same space, so both head the same way (painted horses pasted in never
  lined up). `--mask` tells them apart: horses want denoise ~0.52 to look alive, the chariot falls apart above ~0.36.
- **Boss boon icons** aren't painted: `boon_icons.py` crops the boss's portrait into the trinket ring.

## Editing: Flux Kontext (`edit`)

`edit <png> --name X -i "instruction"` changes an image by instruction (flux1-kontext-dev Q8_0, ~105 s at ~1 MP,
scaled back to the source's size). Good at local swaps: clothing (dressed a nude seed), held objects and robe
colours (Acolyte of Zeus to Demeter/Poseidon), recolouring paint. Bad at inventing stylised motifs: the god's eye
static came out as neon glow, a cyclops eye as a cartoon sticker. Whatever it repaints comes out smoother and more
realistic than the source, so composite the changed area back and/or repaint at low denoise (`gen --init`).

## The style (read from the shipped art's own metadata)

All shipped god and card art is **one text-to-image pass**: Flux-dev Q5_K_S GGUF (+ clip_l, T5 Q5 GGUF, Flux VAE),
LoRA `Flux/gopFLUX` 0.8/0.8, then `Pharmakos/impasto_flux_1` (model strength per kind, clip 0.5), Euler, simple,
20 steps. The "upscale" second pass in the old ComfyUI workflows was never wired up, so it never ran.

| Kind | Size | Guidance | Impasto (model) | Prompt shape |
|---|---|---|---|---|
| `god` (Rituals) | 768x768 | 3.0 | 0 | "an impasto oil painting of {subject}, {eyes hidden by static}, {clothing guard}, heavy thick brushstrokes" |
| `card` | 512x768 | 1.8 | 0.2 (shipped 0-0.4) | "{subject}, {guard}, {style}" |
| `event` | 768x512 (x2 in game) | 1.8 | 0 | "{style} {subject}" |
| `particle` | 256x256 on white | 2.7 | 0 | "{subject} on a white background" |

`{style}` = "oil painting, chiaroscuro, high renaissance, ancient greek, highly saturated color, impasto". The
CLIP-L prompt is the style plus the job's short `tags`.

- **Card prompts:** the target is Stefan's favourite cards (Ataphoi, FinalRites, Gnaw, Phantasma, Shade,
  TwistOfFate): dark, rough, not realistic, none of the usual AI gloss. Write one dark subject with few props and
  end with "dark background, dark scene" (`specs/cardstyle.json` has examples). Lit, detailed scenes drift to
  glossy realism. TwistOfFate itself started from a black frame (`--black-init`, impasto 0.5) for extra roughness.
- **Brightness follows the subject** (Stefan): dark is the default, but lit subjects (Herald, Pegasus, a dawn star)
  get bright skies.
- **Offering colours, sparingly** (Stefan, 18 Dec): white = Bone, red = Blood, green = Crop, blue = Scroll. Use the
  colour for a card strongly tied to one offering, or where a colour is arbitrary anyway (robes, an accessory), and
  above all for gods (their offerings: `Docs/Design/HubrisContent.md` §7; the shipped Hestia wears dark green, the
  Muse blue). Not on every prompt: not every figure in green robes, not every spell under a blue sky.
- **Clothing words that backfire:** "bodice", "chiton" and "armor" on goddesses drift to bra tops and bare midriffs,
  even with the guard. Spell out "covers her from neck to ankle" (and "her chest and stomach are covered").
- **Gods' eyes are always hidden**, usually by a band of static in the god's colour (`--static "deep green"`). If
  the subject hides them another way (blindfold, hand, back turned), pass `--no-eyes`.
- **Clothing guard:** Flux runs here without a negative prompt, so the only way to keep figures clothed is to say so.
  Seed 20261218 on the AphroditeMinor prompt came out topless without it. The guard sentence is on by default for
  `god`, `card` and `event`; `--no-guard` (or `"guard": false` in a spec) for beasts, objects and scenes.
- **Reproducible:** `rerun` of AphroditeMinor, and `gen` with its verbatim prompts and seed, both give a
  pixel-identical copy of the in-game image (checked 2026-12-18).

## Style2: card art you can sell (`klein_paint.py`)

**Use this for new card and god art.** FLUX.2 Klein 4B base + the Hecatomb style LoRA (`hcmb`), trained on 239
public-domain museum paintings. Every part is licensed for a commercial game (Apache 2.0 + CC0); the Flux.1 house
recipe isn't (gopFLUX's licence forbids selling its images, and ~68 shipped images trace to it: see
`Claude/Art/style2/LICENCES.md`). How the LoRA was made and how to rebuild it: `style2/README.md`.

```
python3 Tools/Art/klein_paint.py "the Greek god Hades, a stern dark-bearded king in a black Greek himation on a throne of bones, blue fire beside him, against a deep blue background" --seeds 1-8
python3 Tools/Art/klein_paint.py "..." --seeds 5 --steps 20 --name Hades      # finish the seed you picked
python3 Tools/Art/klein_paint.py "a black raven on a skull" --ground "blood red" --rough --seeds 1-8
python3 Tools/Art/klein_paint.py "Cerberus, one huge black dog with three heads on three necks from one body, ..." --anatomy 7
```

- **Settings:** Klein base, LoRA `Klein/hcmb_v3_e03` at 1.0, cfg 4, euler, 20 steps (12 for drafts: same picture),
  512x768 (`--god`: 768x768). About 14 s per image. Same recipe by hand: the **Hecatomb-Flux2-Style2** workflow.
- **Write prompts like this** (each rule came from a side-by-side test; notes in `Claude/Art/style2/NOTES.md`):
  - One subject filling the frame against a coloured ground. The tool turns "against a <colour> background" into a
    mottled, smoky ground of broken colour (`--flat` to keep it plain). Offering colours work well as grounds.
  - Name the Greek clothes ("a dark red Greek chiton and a gold diadem", "a bronze Corinthian helmet and a short
    tunic") and the god ("the Greek god Hades"). Without that, "oil painting" dresses people in 18th/19th-century
    costume. The negative also bans period dress.
  - Describe odd objects by shape ("a small round tortoise-shell sound box with two curved horn arms joined by a
    crossbar" for a lyre).
  - `--rough` adds crusty palette-knife paint: great for beasts and objects, but faces turn to plaster.
  - Composite monsters: spell out the anatomy and pass `--anatomy 7`. Klein 4B still can't draw a Greek sphinx, a
    manticore's face or a harpy's head reliably.
- **Known limits:** specific tools in hands (Atropos's shears) are hit and miss; bright, gentle subjects come out
  prettier and smoother than the dark cards; this machine's GPU faults now and then (ComfyUI restarts, the tool
  retries black or failed images).

## FLUX.2 Klein in the June-card style (`klein_draft.py`)

Found by prompt iteration on 19 Dec 2026 (working sheets and notes in `Claude/Art/klein-style/`).
- **Model and settings:** Klein 4B **base**, cfg 5, euler, Flux2Scheduler, 20 steps, 512x768 (768x768 for gods). Text-to-image only.
- **The distilled 4-step Klein won't do it.** It ignores the negative prompt, and the same prompt comes out as glossy comic art.
- **The prompt carries the style.** It's a prose description of the medium (palette knife, crusty impasto vs thin scraped
  areas, dirty colours mixed with black, ragged edges dissolving into the dark, an off-centre diagonal composition), the
  subject written as a sentence, and a smoky background in one colour per subject. The negative bans
  gloss/3d/illustration/neon/sepia/plaster statue/visible eyes. The exact text is `STYLE` / `NEG` in `klein_draft.py`.
- **Klein follows content far better than Flux.1.** It drew Atropos cutting a golden thread with shears, Dionysus's cup over
  his eyes, a static band over Hephaestus's eyes and Brontes with his face hidden. Say how a face is hidden rather than
  "no face".
- **Drafting:** 12 steps keeps the same composition as 20 on the same seed (about 6.5 s vs 11 s per image).
- **Things that didn't help:**
  - reference images through ReferenceLatent: they copy the reference's composition;
  - a black-frame start;
  - higher cfg (7) or 30 steps;
  - dpmpp_2m;
  - 640x960 (crisper, less like the cards);
  - asking for "pale" subjects (everything turns into a plaster statue);
  - "warm ruddy skin" (everything goes dark red).
- **The FLUX.2 VAE encode returns NaN (black images) on this ROCm setup** unless ComfyUI runs with `--fp32-vae`.
  Anything that encodes an image (img2img, reference latents) needs that flag; text-to-image doesn't.

## Style gallery (`style_gallery.py`)

`python3 Claude/Tools/style_gallery.py` copies every in-game card painting and every Hubris card draft (Zeus deck, Hubris
cards, Acolytes) into `Claude/Art/style-pick/`, and serves them as one zoomable grid at http://127.0.0.1:8766. Use it to
flag the paintings that match the ideal card style (the set we'd train a style LoRA on or aim a recipe at). Flags go to
`Claude/Art/style-pick/_flags.json`. Click flags, right-click or Space shows full size, Ctrl+wheel or +/- zooms (40-1400 px),
F cycles all / flagged / unflagged. A green dot marks a locked Hubris pick. Rerunning only copies new images.

## ComfyUI workflows for hand use (`workflows/`)

These scripts write UI workflows into ComfyUI's Workflows list (`~/comfyui/ComfyUI/user/default/workflows`).
make_klein_workflow.py skips workflows that already exist (pass --force to overwrite); make_tagger_workflow.py always overwrites.

- `make_klein_workflow.py` writes **Hecatomb Klein** (FLUX.2 Klein 4B distilled: 4 steps, cfg 1, about 5 s) and
  **Hecatomb Klein Base** (20 steps, cfg 5, the negative prompt works, about 36 s). Klein can't load the Flux.1
  LoRAs. On the Scheduler node, keep the width and height equal to the image size.
- `make_klein_workflow.py` also writes **Hecatomb-Flux2-Style2** (the `klein_paint.py` recipe: Klein base + the hcmb
  LoRA; edit only the subject) and **Hecatomb-Flux2-Style1**: the `klein_draft.py` recipe for hand use (edit only the
  subject and the background colour). The script leaves existing workflow files alone unless you pass `--force`.
- `make_tagger_workflow.py` writes **Hecatomb Tagger**. It runs an image through JoyCaption Beta One (GGUF Q4_K_M,
  descriptive sentences), shows the caption, then feeds the caption plus the house style line to Klein. Bypass the
  Klein group (Ctrl+B) to caption only. A caption takes about a minute on the CPU.
  - **Why the CPU:** the llama.cpp in `comfyui_env` is CPU-only, and the 16 GB bf16 JoyCaption (`JC` node) ran
    the machine out of RAM and got ComfyUI killed. On the CPU it never competes with Klein for VRAM.
  - **Two workarounds for the GGUF build not stopping** (after its answer it writes "###### ASSISTANT:" and repeats
    itself): `max_new_tokens` is capped at 320, and a RegexReplace node cuts everything from the first `###`.
  - The script reads node widget orders from the running server's `/object_info`, so ComfyUI must be up when you
    run it.
  - Klein's Qwen3 text encoder reads sentences, so Booru tag lists (the old `TaggerBooru`) are a poor fit. The old
    `TaggerFlux` uses Florence-2 nodes that aren't installed on this drive.

## Server etiquette

The tool finds the server at `$COMFYUI_URL`, `192.168.1.73:8188` (where `~/comfyui/webui.sh` listens), then
`127.0.0.1:8188`, and stops at once if none answers. It refuses to queue while ComfyUI has jobs queued or the GPU
is over 50% busy (median of five readings, because the open Unity editor alone spikes it to ~30%). `--allow-busy`
overrides that. Images take ~35-50 s each; the first one after the server starts takes longer while models load.

### Long draft runs: `supervise_drafts.sh`

`Tools/Art/supervise_drafts.sh <log> <spec>[+<spec>...] ...` drafts each step in turn and reruns a step
after a ComfyUI crash (drafting skips images that exist, so it resumes). ROCm sometimes aborts with
"Memory access fault by GPU"; `webui.sh` restarts ComfyUI after that, but an abort can also hang the
process, so after 3 silent minutes the supervisor kills it and starts `webui.sh` in the background
(log in `Claude/Art/comfyui.log`).
