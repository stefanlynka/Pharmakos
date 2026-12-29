# Combat boards

Every encounter's combat board (the ground under everything plus the two lanes) is painted by a script, not tiled
from stock textures. Each board is a composed picture: the arena (both lanes and the gap) stays worn and calm, the
story lives in the margins (bones, vines, shields, statues, the maze), and the lanes are quiet so cards read on them.

## How it fits together

| Piece | Where |
|---|---|
| Painter | `Tools/Boards/boards.py` (runner), `boardgen.py` (noise, shapes, normals, output), `boardkit.py` (arena distance, scattering, bones, rocks, leaves, prints, flagstones, marble, Greek key), one recipe per board in `Tools/Boards/recipes/` |
| Textures | `Assets/Resources/Content/Boards/<Name>/` `Ground_*` and `Lane_*` (Albedo, Normal, Mask = smoothness in A, optional Emission) |
| Look asset | `BoardStyle` at `Resources/Content/Boards/<Name>/<Name>.asset`: Ground, PlayerLane, EnemyLane materials, plus Flicker for glowing boards |
| Materials | `<Name>_Ground`, `<Name>_Lane`, `<Name>_EnemyLane` (URP Lit), made by **Tools → Boards → Build Board Styles** |
| Runtime | `View.ShowBoard(name)`: uses the BoardStyle when there is one, otherwise the old `Images/Backgrounds/Materials/<Name>_1/_2` pair; bosses with neither fall back to Underworld. `BoardAmbience` makes emission flicker. |

Board names come from `View.backgroundNamesByDeckName`. A name with no BoardStyle and no old material falls back to
Underworld.

## Boards

| Board | Encounter | Ground | Lanes |
|---|---|---|---|
| Underworld | test enemy | cracked basalt and ash, skeletons and bone piles, embers in the far cracks, asphodel | worn slate slabs |
| Cyclops | Cyclops | dry hillside grass and grit (generated tile), scree at the hill's foot | the same ground, calmer |
| Labyrinth | Labyrinth | a chamber of worn paving seen from inside (generated tile), a few old stains | the same paving, calmer |
| Bacchanalia | Bacchanalia | forest floor of fallen leaves (generated tile, graded to umber), wine stains soaked in | the same litter, trodden calmer |
| Caves | Caves (the Gorgon) | damp worn limestone (generated tile), slime in the margins; no puddles | the same floor, calmer |
| Hunt | Hunt (Artemis) | moss and leaf litter, roots from the edges, ferns, an antler, spent arrows | muddy game trail, deer slots |
| Troy | Troy | wind-rippled sand (generated tiles), faint chariot ruts, old blood, fallen blocks at the wall's foot; **3D back edge:** the walls of Troy | the same sand, packed calmer |
| Trials | Trials (the labours) | trodden arena framed by a Doric frieze laid in the ground: twelve carved metopes, one per labour of Heracles, in order anticlockwise from the bottom left, on worn blue paint | the same earth, smoothed |
| Cliffs | Seaside Cliffs (Sirens) | a shelf of sea-worn rock (generated tile); a jagged cliff edge with coves dropping to the sea, rocks and stacks in the surf, fading to black | the same rock, calmer |
| Temple | Delphi | aged marble slabs, an inlaid Greek key round the arena, tripod scorches, laurel | pale marble runners |
| Archiereus | Archiereus | black marble veined red, blood channel and gutters, carved dedication, candles | dark basalt slabs |
| Throne | Hades (boss) | polished obsidian, gold-inlaid Greek key, pomegranate seeds, old stains where supplicants knelt (no bones) | black basalt |
| Fates | the Moirai (boss) | dark stone; a warp-weighted loom laid along the far edge (cloth, warp threads in bundles to clay weights, some red, a few cut), spindles, wool | dark wood planks |
| TheGate | the Gate (boss) | ancient black paving, heaved, cracked, broken and missing in places; Cerberus' claw marks, chains, obols, the glowing Styx along the far edge | wet black flagstones |

### The launch encounters

Painted 2026-12-27 with `launchkit.py`: one hue, one floor, **one signature motif drawn large in the margins** and a back
edge each. The recipe's docstring tells the story behind each one.

| Board | Hue | Signature motif | Back edge |
|---|---|---|---|
| Serpent (boss) | olive | the serpent itself, lying right round the arena in pressed grass | bank of standing grass and thorn |
| Argus (boss) | teal | a ring of mosaic peacock eyes, all turned on the fight | precinct wall with an eye in every bay |
| Judges (boss) | cold grey | the court is a balance: beam between the rows, a pan of votes at either end | three empty high seats |
| Thanatos (boss) | bruise violet | Death's wings carved in the floor, spread to both sides | a street of tombs |
| Eidolon (boss) | blue-black | still water with rings spreading from the fight | pale veils |
| Argonauts | weathered wood | the deck of the Argo: gunwales, oars, black water | the Clashing Rocks |
| Calydon | straw | the ploughed scar where the boar charged round the field | standing wheat, and the hole it came through |
| Colchis | red-brown | furrows sown with bronze spear points; the Golden Fleece at the top right | black oaks |
| Gorgons | grey-green | a whirl of scales, as on the Medusa floors of Athens and Rome | ruined colonnade |
| Aeaea | violet | footprints round the hall that turn into trotters | Circe's house, door open, roses |
| Asphodel | ashen | white flowers, and trails that never meet | tall pale stalks |
| Tartarus | iron black | the groove worn by Sisyphus' boulder, the boulder at the top left, chains | the wall of the pit |
| Furies | dried blood | three barbed scourges, one for each sister | a wall of thorns |
| HouseOfSleep | indigo | one great cloth, its border of poppies and stars | curtains behind curtains |
| Elysium | gold-green | a victor's laurel wreath round the arena | white poplars |
| Lethe | milky green | a gravel bar with the river sliding past on both sides | reeds and willow |
| Phlegethon | black and ember | the skinned-over river of fire at both sides | basalt wall with threads of fire |
| Crossroads | blue-grey | three roads meeting; Hecate's wheel in ash, and her supper | bare trees |
| Garden | dark green | overgrown box hedge lattice, split pomegranates | rose hedge |
| HundredHanders | bronze-grey | giant handprints pressed into the slabs, all reaching in | Poseidon's bronze wall |

- **`launchkit.Board`** holds the shared steps (`floor`, `lanes`, `put`, `shade`, `foot`, `save`); `ring` / `along` give
  distance off a line and along it, so a pattern can be laid out straight and comes out bent round the arena.
- **Tiles** come from FLUX.2 Klein on the local ComfyUI server: prompts in `tiles.json`, made by `gen_tiles.py`, the
  chosen ones committed in `gen/`.
- **Things standing at the far edge get lost** (only about 2.5 units of height show at y 36, in the dark). A motif that
  has to be read (the Fleece, Hecate's wheel, the boulder) is painted on the ground at y 26-28, clear of the enemy's cards.

The three boss boards are painted by one recipe: `python Tools/Boards/boards.py Bosses`.

## Changing a board

1. Edit the recipe (or `boardkit.py` for something shared) and run
   `python Tools/Boards/boards.py <Name> --preview` (plain Python 3 with numpy and Pillow; about a minute per board;
   `--preview` writes a flat lit preview to `Claude/Boards/preview/`). No argument paints all boards.
2. In Unity, refresh (the textures' import settings are applied on import by `BoardTexturePostprocessor`), then
   **Tools → Boards → Build Board Styles** with GameScene open. It only rewrites textures and UV tiling on existing
   materials, so colours and smoothness tuned in the inspector are kept.
3. In the test chamber, pick the legend's **Board** row (3, or Up / Down) and press **Right** for the next board, **Left** for the previous one.

Things to know:
- Everything is laid out in board world units (lanes 60 x 10; player lane y -0.65..9.35, enemy lane 11.92..21.92). The
  ground canvas covers x -68..68, y -24..44: all the board plane the combat camera can see.
- The ground plane's UVs run toward -x/-y, so the painter saves the ground turned 180 degrees (normals flipped to
  match) and the builder works out the tiling from the Background mesh. If NewBackgroundHolder moves or the lane
  mesh changes, rebuild the styles (the lane mesh isn't Read/Write, so its UV square is recorded in the builder).
- Albedos are painted dark and lifted by `GROUND_GAIN` / `LANE_GAIN` in `boardkit.finish`, because the combat lights
  are dim and warm. Raise or lower those to brighten or darken every board at once.
- Ground normals are saved at half size: fine relief barely shows at board distance and it keeps the repo light.
- Import sizes are capped by `BoardTexturePostprocessor.MaxSize`: 4096 for the ground's colour and glow, 2048 for the rest,
  1024 for lane and back-edge glows. That's 19-52 MB of texture per board (it was 62-67 MB), with no visible difference in game.
- Emission (embers, torches, candles, the sea's glimmer) flickers by the BoardStyle's Flicker and FlickerSpeed.

## Back edges (3D)

Every board stands a 3D piece along its far edge (`BoardStyle.BackEdge`, a prefab whose mesh is in board world space;
View.ShowBoard instantiates it at the world origin under GameField and swaps it when the board changes).

| Board | Back edge |
|---|---|
| Troy | battered base of huge irregular limestone ashlar (stepped beds, Troy VI's sawtooth offsets) carved into the mesh, rising out of frame (its top must never show); fallen blocks in the sand; lit at the foot, fading upward |
| Temple (Delphi) | three-stepped stylobate, Doric colonnade rising out of frame, shadowed cella wall |
| Archiereus | two black marble steps, red-veined black marble wall with pilasters, candle clusters on the ledge |
| Trials | the wall the beasts are kept behind: pale ashlar (genkit.AshlarWall) with barred gates |
| Throne | obsidian dais edged in gold, gold-banded obsidian pillars, braziers |
| Labyrinth | dark ashlar maze walls (genkit.AshlarWall) stepping back and forth, black passages leading off |
| Fates | the warp-weighted loom standing: posts, cloth with a red meander, warp threads to clay weights (a few red, a few cut) |
| TheGate | massive black pillars, bronze gates rising out of frame, walls running off to either side |
| Cliffs | sea stacks in the surf below the cliff edge, headlands at the far corners (generated rock, lit at their feet) |
| Caves | wet cave wall carved from a generated rock tile (genkit.RockFace), fallen rocks at its foot |
| Underworld | jagged basalt ridge with embers glowing in its cracks |
| Cyclops | rocky hillside (genkit.RockFace) with grassy patches, the cave mouth sunk into it, the great boulder |
| Hunt | bank of earth and roots, old trunks rising out of frame |
| Bacchanalia | old trunks rising out of frame (generated bark) before a dark wooded bank |

How it's made:
- Each recipe's `back_edge()` (bosses: `throne_edge`, `fates_edge`, `gate_edge`) builds the mesh from primitives in
  `Tools/Boards/backedge.py` (box, lathe, relief, strand) and helpers in `bekit.py`, and paints one texture set per
  material (`BE_<Material>_*` in the board folder) with `bepaint.py`. `boards.py` runs them with the boards; to rerun
  only the back edges: `python Tools/Boards/backedges.py troy:back_edge temple:back_edge ...`.
- The mesh goes to `Claude/Boards/backedge_json/<Name>.json` (regenerated, gitignored: run the painter before building on a fresh clone); **Tools → Boards → Build Back
  Edges** turns it into `<Name>_BackEdge_Mesh.asset`, `BE_<Material>.mat` and `<Name>_BackEdge.prefab` and sets the
  BoardStyle. Materials keep inspector tweaks; only textures and keywords are rewritten.
- **Height budget:** the camera looks almost straight down, so height climbs the screen fast (about 0.016 of the
  screen per unit). Things at the front line (y ~34) show about 6 units before leaving the frame; taller things leave
  the frame on purpose. Keep clear of the enemy portrait (x -9..9) and its offerings (x 8..29) at y below ~34.5.
- **Light:** back edges stand outside the spotlights, so every material emits a share of its own albedo
  (`self_light` per material, times `SELF_LIGHT_GAIN` in backedge.py). Brighten one in Unity with its material's
  Emission colour.
- **Generated art (prototype: Troy).** Source images made with fal.ai (FLUX 2 Pro, through MCP for Unity's
  `generate_image`; it saves into `Assets/`, so move the file to `Tools/Boards/gen/` and delete the copy) are committed
  in `Tools/Boards/gen/`. Ask for *surfaces* (a flat stone face, sand), not scenes or block layouts: the model bakes in
  shadows and its own joints, which then fight the geometry. Floors: `make_tileable` + `sample_tiled` (boardgen.py) mix
  a tile at two or three scales and angles through noise so no repeat reads; the recipe adds its own large tone, wear,
  shadows and the edge fade to black. Back edges: real geometry lit by the scene, with the layout procedural (Troy:
  `_wall_layout` courses and joints, one height map carved into the mesh through `relief` and also used for the normal
  map) and the generated tile as the surface, sampled at a different spot per block.
- **Carved figures (Trials).** `gen_labours.py` makes flat black-figure silhouettes on the local ComfyUI; the recipe's
  `carve` turns the black into rounded relief and the white lines into cuts, so the scene lights real carving and
  nothing is baked in. Keep figures in the board's own stone and value: the earlier scrub tile's golden clumps read
  as honeycomb round the arena.
- **genkit.py** holds the shared pieces for this style: `tile`/`two_scale`/`norm_lum` (floors from a generated tile at
  a target brightness), `tile_lanes`, `edge_fade` (corners to black), `falloff` (back-edge light: only the foot glows,
  darker upward and to the sides), `RockFace` (a natural rock wall carved from a rock tile, with optional recesses such
  as a cave mouth), `AshlarWall` (Troy's masonry generalised, with openings for passages) and `boulder`. Redone with
  it so far: Troy, Cyclops, Labyrinth, Bacchanalia, Caves, Trials, Cliffs, Underworld.
- **Older back edges** (Hunt, Temple, Archiereus, the bosses) keep their primitive geometry, but `save_material` now
  fades every self-lit material's glow with height (`backedge.FALL_TOP`, per material `fall_top`) and toward the sides,
  and darkens it upward, so every board meets the top-fade rule. Lower `fall_top` for things the spotlights catch high
  up (Temple's marble, Hunt's trunks).
- **Painted backdrops don't work.** A flat painting at the far edge (tried for Troy) reads as a pasted picture: its baked
  light and perspective don't match the scene's and it meets the floor along a hard line. Keep back edges as geometry.
- **Light falloff on a back edge:** instead of uniform self-light, pass an `emission` map to `save_material` that falls off
  with height and toward the sides (Troy: `lit * side`), with `self_light=0`. The foot catches light, the rest sinks into
  darkness and the corners stay black.
- **Layout that made room for them:** the enemy lane and card row moved down 2 units, the enemy portrait was scaled
  from 2 to 1.4, and its resources and altars moved down (in GameScene).

## Keeping boards on spec

The board spec lives in `Docs/StyleGuide.md` ("Board spec"). Two tools enforce it:
- **Grades:** `GRADES` in `boardkit.py` darkens, desaturates or re-tints a whole board (ground, lanes and back edge) in
  one place, and `SMOOTH_CAP` keeps every board matte. Graded today: Troy, Temple, Cyclops, Labyrinth.
- **Check:** capture the boards in game (1920x1080, one `<Board>.png` per board), then
  `python Tools/Boards/check.py <folder>` reports the gap's brightness, spread and saturation, the margin's
  brightness and the top strip's fade to black, and flags anything over the spec's limits. The regions assume the test chamber's layout; an enemy altar
  or card over a region skews it. The top strip is measured right of the enemy's hand.
- Static flame geometry is off (`FLAMES = False` in `bekit.py`) until there is an animated flame VFX.
