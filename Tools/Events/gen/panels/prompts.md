# Event frieze panels (fal-ai/flux-2-pro, 1536x688)

Each event's frieze is one panel for the scene (`<Event>_0`, `PandoraFrieze_A1` for Pandora) and one per option in option
order (`<Event>_1` = option 0, ...). `compose_frieze.py` places them round the pot.

Shared style: "Ancient Greek Attic red-figure vase painting, unrolled flat frieze panel. Terracotta-orange figures reserved against a solid pure black glaze background, fine black relief lines drawing anatomy, faces in profile and finely pleated drapery. Classical 5th century BC style of the Berlin Painter: elegant, sparse, two or three large figures filling the height, standing on a thin terracotta ground line at the bottom. Scene: ... Flat, no perspective, no shading, no border, no ornament band, no text, no letters, solid black background everywhere around the figures."

The traveller, the player in every frieze: "a young male traveller in a short cloak with a lyre slung on his back".
The prompts below are the scene each panel shows; several were regenerated with tighter wording (only one person,
"clean, undamaged", "no frame", "all figures clothed" and the traveller "wearing a belted tunic and short cloak") when
the first try came back framed, cracked, crowded or nude, or was refused by fal's moderation.

## Pandora
- A (scene): on the right a young woman sits on a stool, hunched over a small ornate lidded chest held in her lap, head bowed in grief, one hand on the lid. On the left the traveller approaches her, one hand raised gently.
- B (take the box): the traveller walks away carrying the closed chest under one arm; the woman, hands empty, lifts her head to watch him go, relieved.
- C (open the box): the traveller kneels and lifts the lid of a chest on the ground; a small winged maiden (Elpis, Hope) rises out of it; the seated woman looks up in wonder. (A stray signature at the bottom right is painted out by `--blackout 2:1440,630,1536,673`.)

## Belleraphon (Bellerophon)
- 0: a young hero in a short tunic and petasos hat stands beside a winged horse that has just landed, its great feathered wings half raised; the traveller greets him with a raised hand.
- 1 (join you): the traveller and the young hero walk side by side, the hero leading the winged horse by its bridle, both pointing ahead and upward.
- 2 (hear his tales): the traveller stands waving farewell as the young hero, mounted on the winged horse, leaps up and away into the air.

## Demeter
- 0: a stately goddess holding ears of wheat sits on a rock among flowers, looking across at a young woman and a bearded dark-robed king who sit side by side; the traveller stands behind the goddess, listening.
- 1 (Summer): the goddess, crowned with wheat, stands in tall ripe grain holding a sickle and an armful of wheat sheaves, a radiant sun disc above.
- 2 (Fall): the goddess gathers bunches of grapes from a vine into a basket, leaves falling around her.
- 3 (Winter): the goddess sits alone, veiled in mourning, beside a bare leafless tree, holding a torch.
- 4 (Spring): a young woman rises out of the ground holding a pomegranate, flowers sprouting at her feet; the goddess greets her with open arms.

## Leander
- 0: a young man swims through stylised wavy sea at night; on the right a tall tower with a torch burning on top; on the left the traveller stands on the shore watching.
- 1 (hope for his arrival): a young woman atop the tower holds the torch high; the swimmer reaches toward the tower; the traveller on the shore raises a hand in hope.
- 2 (how these stories end): the torch on the tower has gone out, a wisp of smoke rising; the swimmer sinks beneath stylised waves, one arm above the water; the young woman on the tower covers her face.

## Lynceus
- 0: a keen-eyed bearded hunter holding a spear shades his eyes, gazing into stylised trees; the traveller approaches him.
- 1 (the hunt): the hunter and the traveller with spears chase a huge wild boar between trees, a hunting dog leaping beside them.
- 2 (what lies beyond): the hunter and the traveller look toward a tree on which hangs a golden ram's fleece, a great serpent coiled round the trunk.

## Medusa
- 0: in a rocky cave, the traveller looks down at the stone statue of a young man lying on his back, one hand raised before his face; other stone statues of warriors stand behind; small snakes curl on the rocks.
- 1 (accepted his fate): a young man stands calmly with his eyes open, gazing into the face of a snake-haired Gorgon who faces him, unafraid.
- 2 (resolve failed): a young man falls backward, shielding his eyes with one hand, as a snake-haired Gorgon looms over him.

## Narcissus
- 0: a gaunt beautiful young man kneels at the edge of a pool, gazing lovingly at his own reflection in the water; the traveller watches from behind him.
- 1 (those that follow you): the traveller looks back fondly at his companions following him: a hoplite with a round shield, a satyr, and an old woman with a staff.
- 2 (your own reflection): the traveller kneels at the pool's edge and looks at his own reflection in the water, his lyre on his back.

## Penelope
- 0: a woman sits at a tall upright loom weaving, gazing away toward the sea; two suitors recline at a feast behind her, raising cups.
- 1 (he would not give up either): a weary bearded sailor steers a small ship with one square sail through stylised waves, gazing ahead toward a distant shore.
- 2 (strong enough to wait): at night the woman stands alone at her loom unpicking the weaving by the light of an oil lamp, resolute.

## Prometheus
- 0: a bearded titan chained to a rocky mountain crag at night, looking down and smiling at a tiny town with torches far below.
- 1 (fight off the eagle): the traveller swings a staff to drive off a great eagle swooping at the chained titan.
- 2 (listen to his tales): the traveller sits by a small campfire at the foot of the rock, listening to the chained titan who talks, gesturing toward the stars.
- 3 (leave): the traveller walks away down a mountain path, looking back once at the chained titan on the crag.

## Psyche
- 0: a beautiful veiled woman sits on a mountain peak holding a wide wine cup, speaking warmly to the traveller who stands before her.
- 1 (find courage): the traveller stands tall, one hand on his lyre, as the veiled woman rests a hand on his shoulder in encouragement.
- 2 (her trials): a young woman holds an oil lamp over a sleeping winged youth lying on a couch, leaning close to see his face.

## Pygmalion
- 0: a bearded sculptor sits on a stool with a chisel, gazing up at a standing marble statue of a woman who looks back at him with a faint smile; other statues stand around.
- 1 (who the sacrifice is for): the traveller plays his lyre before a young woman holding a flower, who listens with her head tilted.
- 2 (the beauty you've encountered): the bearded sculptor carves a statue of a fierce warrior with shield and spear, while the traveller stands beside it in the same pose.

## Tiresias
- 0: an old blind prophet with a staff sits among bushes beside a spring, facing the water with unseeing eyes; the traveller approaches.
- 1 (the past): a helmeted goddess with a round shield stands in a spring, turning in anger, as a young man stumbles back covering his eyes.
- 2 (the future): the old blind prophet raises his staff toward birds flying in the sky, reading the omens; the traveller looks up with him.

## Zeus
- 0: three villagers huddle together whispering, one pointing up at a huge eagle flying among clouds.
- 1 (know better): the traveller kneels before a small altar making an offering, head bowed, a thunderbolt emblem above the altar.
- 2 (this cannot stand): the traveller stands defiant, one fist raised toward a huge eagle in the clouds, a lightning bolt striking down.
- The eagle is Zeus, and a god's eyes are never seen: a black brush band is painted over them in all three panels
  (2026-12-29), like the one on the event's painting. A new eagle needs the same.

## The ten launch events (local, FLUX.2 Klein)
Actaeon, Semele, Gyges, Selene, the Graeae, Orion, Clytie, Laodamia, Alcestis and Aegeus were painted on this machine
instead of on fal: their scenes are in `Tools/Events/gen/panels.json`, and `python3 Tools/Events/gen_panels.py` adds the
same style description and drafts them in ComfyUI (`--pick Actaeon_0=2` keeps one).

## Composing
Pandora: `python Tools/Events/compose_frieze.py Assets/Resources/Images/Events/Friezes/Pandora.png Tools/Events/gen/panels/PandoraFrieze_A1.png:656 Tools/Events/gen/panels/PandoraFrieze_B1.png:663 Tools/Events/gen/panels/PandoraFrieze_C1.png:673 --blackout 2:1440,630,1536,673`

The others: `python Tools/Events/compose_all.py` (ground rows and blackouts per panel are listed there).
