# Style2: the Hecatomb style LoRA for FLUX.2 Klein 4B

A LoRA that makes FLUX.2 Klein 4B base paint like the loose, thick 19th-century oil painting the best card art has
(Dragon, Gnaw, Herald, Macabre Festivities, Pegasus, Phantasma, Roar). Use it through `Tools/Art/klein_paint.py` or
the **Hecatomb-Flux2-Style2** ComfyUI workflow.

## Why it exists, and why it's licence-clean

The house card recipe (Flux.1-dev + gopFLUX + impasto) can't make art for a commercial game: gopFLUX's Civitai licence
allows generating only on Civitai's own service and forbids selling the images (see `Claude/Art/style2/LICENCES.md`).
Style2 replaces it with parts that are all fine to sell with:

| Part | Licence |
|---|---|
| FLUX.2 Klein 4B base (model, Qwen3-4B text encoder, VAE) | Apache 2.0 |
| musubi-tuner (the trainer) | Apache 2.0 |
| Training images: 239 paintings from The Met, the National Gallery of Art, the Cleveland Museum of Art and the Art Institute of Chicago | CC0 (public domain); every one is listed with its source and the versions it was used in (`used_in`) in `data/sources.json` |

No AI-generated image, and nothing made with gopFLUX or Flux.1, went into the training data.

## Rebuilding it

Working folders live outside the repo in `~/lora-training/` (`cc0/` for the museum images, `data/` for the training
set, `out/` for checkpoints). The scripts here are copies of the ones used:

1. `fetch.py`, `fetch_cma.py`, `fetch2.py`, `fetch_nga.py`: candidates from the four museums' open-access APIs (only
   works marked public domain / CC0). `sheets.py` makes numbered contact sheets for picking.
2. `data/picks2.json`, `data/picks3.json`, `data/picks4.json`: the picks. `hires.py` / `hires3.py` / `hires4.py`
   download high-resolution copies.
3. `captions.py`, `captions3.py`, `captions4.py`: hand-written content captions ("A hcmb oil painting: <what's in it>").
4. `build_v3.py` (needs numpy: run it with `~/comfyui/comfyui_env/bin/python3`): trims frames, takes out part of the
   yellow varnish cast, lifts contrast and saturation, and writes each painting three times: whole, a 55% detail crop
   and a 35% crop at its busiest brushwork (so the strokes are as big as in the card art). v3 drops the 30 costume
   portraits v2 had (they pulled people into period dress) and adds 69 myth subjects and thick-paint works:
   239 paintings, 717 images.
5. `train_klein.sh hcmb_v3 hcmb_v3.toml 4 32 32 1e-4 --fp8_base --fp8_scaled`: musubi-tuner, LoRA dim 32 / alpha 32,
   lr 1e-4, 4 epochs (2868 steps), 512x768 buckets, about 85 minutes on the 7900 XTX. It saves state every epoch and
   resumes by itself if the trainer crashes (this machine has had memory faults). Copy the checkpoints to
   `~/comfyui/ComfyUI/models/loras/Klein/` as `hcmb_v3_e01` ... `hcmb_v3_efinal`. The tools use epoch 3
   (`hcmb_v3_e03`): the final epoch is a little hotter (over-gilded eagles).

The LoRA file (185 MB) isn't in git.

## How to prompt it

See "Style2" in `Tools/Art/README.md` (mottled coloured grounds, name the Greek clothes, objects by shape, `--rough`,
`--anatomy 7`). The side-by-side tests behind each rule are in `Claude/Art/style2/NOTES.md` (git-ignored working notes).

## If the gopFLUX question is ever settled

Training on your own favourite cards would be the most direct way to hit the house look. A research-only LoRA trained
that way (`Klein/research_v0_e5`, 54 house-recipe images) works and is visibly closer to the refs, but those images are
gopFLUX + Flux.1-dev outputs: gopFLUX's licence forbids selling its images and derivatives, and the FLUX.1-dev licence
forbids training a competing model on its outputs. Don't ship it or anything made with it unless both are cleared.
