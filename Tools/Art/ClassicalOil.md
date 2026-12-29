# Classical Oil: the img87 card style on plain FLUX.2 Klein 4B

A card painting style written by prompt alone: no LoRA, no reference images. It comes from
`~/comfyui/ComfyUI/output/Hecatomb_Klein/img_00087_.png` (Stefan's pick, 20 Dec 2026) and holds across seeds
(img 103-106 are the same prompt on four new seeds). Everything here is about writing prompts that reproduce it on any
subject.

## What the style is

A heavily brushed, classical oil painting with **one strong subject lit against a darker world**:

- **Paint:** loose alla prima strokes everywhere, thick impasto only where the light hits, rough edges, visible canvas.
  Not smooth Romantic glazing, not palette-knife frosting.
- **Value:** deep velvety darks next to luminous lights. The brightest light touches or backlights the subject, never an
  empty corner.
- **Colour:** rich and deep, never neon or dusty. Built from three parts, each tied to something in the picture:
  1. **one jewel colour on the subject** (img87: rich emerald-green robes),
  2. **a deep colour in the surroundings** (deep teal waves),
  3. **a glowing light colour on a real light source** (glowing golden-ochre clouds behind his shoulders).
- **Energy:** the surroundings move (gale winds whip his curls, waves and seafoam surge). Still air reads as a studio
  portrait.
- **Scale:** the subject fills the tall frame. One read at card size.

## The prompt

Every prompt is one paragraph in five parts, about 90-110 words in all (img87 is 92). Parts 1 and 5 never change.

1. **Opening (fixed words):** `A dramatic, heavily brushed oil painting,`
2. **Framing:** how close and from where, ending in `filling the vertical frame, of`. img87: "tight waist-up
   centerpiece composition filling the vertical frame of". Pick a framing per card: waist-up, three-quarter figure,
   low angle, close view of an object. Always "filling the vertical frame".
3. **Subject:** who or what, **the jewel colour bound to the main mass** (robe, cloak, coat, liquid), one clear action
   with a job for each visible hand, and where the eyes go (off to the side, down, up: not into the lens).
4. **World and light:** one sentence of moving surroundings in the deep colour, then
   `with [glowing light source] [where it sits relative to the subject]`, saying what it lights.
5. **Ending (fixed words):** `Strong chiaroscuro contrast carves deep velvety shadows against luminous highlights.
   Rich, deep classical oil pigments, bold loose alla prima brushstrokes, thick impasto highlights, rough painterly
   edges on coarse canvas.`

Negative (fixed):

```
smooth blending, polished finish, glossy skin, airbrushed, soft sfumato, digital painting, 3d render, photograph,
yellowed varnish, sepia filter, chalky faded colors, dusty washed-out shadows, neon colors, fluorescent,
garish oversaturation, picture frame, signature, text
```

Settings: Klein **base** 4B (`flux-2-klein-base-4b`), `qwen_3_4b` text encoder, `flux2-vae`, no LoRA, cfg 4, euler,
Flux2Scheduler, 20 steps, 512x768. The negative goes through a real CLIPTextEncode (cfg > 1).

## Rules (each from a side-by-side, img 1-106)

- **Name a light source that glows, and place it.** Firelight, torches, a brazier, storm light breaking through cloud,
  moonlight, the glowing thing itself. Never "bright sun" or "daylight": it flattens the picture into a plein-air
  seascape (img 93-102).
- **Tie every colour to an object.** "Emerald-green robes", not "emerald and gold palette". Loose colour words spread
  over the whole picture.
- **No muting words:** restrained, muted, desaturated, dim, pale, aged varnish, umber underpainting. They brown the
  whole picture (img 84-86 against 87).
- **Ground the figure, or crop above the ground.** "Holding the mast of a ship" with no deck put the man standing in the
  sea (93-102). Either say what they stand on, or frame waist-up so no ground shows.
- **Greek things by name:** himation, chiton, laurel wreath, bronze circlet, crested bronze helmet, round bronze shield,
  kylix, brazier. "Crown" draws a medieval crown (87).
- **Expressions:** say where they look, not that they smile. "Clever smile" and "slight grin" give lens-facing grins
  (88, 93).
- **Keep the medium words where they are.** The opening and ending carry the paint; descriptive words in the middle
  are about the subject only. Don't add "palette knife", "chunky" or "unblended" (acrylic frosting, img 64) or
  "saturated" (neon, img 74).
- **One held prop, one clear action.** Klein 4B loses track of tools in hands (Atropos's shears in Style2).
- **Keep faces quiet.** Emotive words (wild-eyed, ecstatic, glaring, screaming, grin) come out as exaggerated cartoon
  faces that read as AI (the Korybant test, 21 Dec). Put the drama in the pose, the light and the surroundings; give
  faces a calm or set expression, or turn them away or into shadow.
- **No empty night.** "Deep blue night" with nothing in it became a flat ultramarine fill (Korybant, Moros). Give the
  dark something to hold: smoke, cloud, rock, trees, rigging.
- **Leaping figures float.** A jump with no ground under it hangs in space. Show what they push off or land on.
- **Don't upscale.** Repainting a pick at 832x1248 adds detail but smooths the paint away from the style, and cards
  are small on screen anyway (Stefan, 21 Dec). Finish at 512x768.

## Open

- **Saturation is a little high** (Stefan, 21 Dec). Colour tied to objects is what makes the cards pop at small size,
  so keep that; the next test should pull the overall saturation down (likely: one jewel colour only, earthier words
  for the surroundings, fewer "blazing"/"glowing" intensifiers). Untested.
