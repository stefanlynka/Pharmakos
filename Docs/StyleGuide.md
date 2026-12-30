# Visual Style Guide

The standard every visual change is checked against. Goal: one visual language across every screen, so the game reads as a finished, professional release.

**Direction:** *Dark and grand: a real place, lit by fire.* Hecatomb is a card game played at an altar in an ancient sanctuary, in the dark. Making a card game 3D costs a lot; what it buys is the feeling of being somewhere real, so the world carries as much as it can and UI is kept to what must be UI. Everything is ancient and hand-made, nothing machine-precise.

### Colour identity

The game's colours are those of Greek **black- and red-figure pottery: Kiln Black and terracotta**, with firelight as their light. On any screen they should be the first colours a player would name. They live on the pottery objects and the UI; stone and ground stay out of the terracotta hue (umber, grey, olive, bone) so the pottery and the fire own it, and carry the identity only through what's on them (fired-clay red and black in carvings and ornament) and through the warm light falling on them.

**Gold is a resource, not the look.** It marks Gold the resource and things that are precious (costs, counters, the heartstrings dial, the carved logo): rare and small. The offering colours carry their meaning only (see Palette).

### The five layers

Everything on screen belongs to one layer. Each layer is made one way and has one place in the value order: the pictures lead, the stage recedes. This is the combat screen's structure, and every other screen follows it.

| Layer | What | Made as | Rules | Benchmarks |
|---|---|---|---|---|
| **Pictures** | Card art and portraits, and the painted VFX that move in the same brush language | Oil paint | The only painted images in the game, and the brightest, most saturated, most detailed things on screen (cards average ~0.47 luminance). Nothing else is a painting: no painted backdrops, no painted world surfaces (`Docs/Boards.md`: a painted back edge read as a pasted picture). VFX rules below ("Living paint, real light") | The card art; the brazier flame |
| **Objects** | Things in the world the player reads or uses: portrait frames, resource holders, discard bowl, deck piles, ritual altars, the main-menu altar | Sculpted 3D models (Meshy), lit by the scene | Pottery (black glaze, fired terracotta) or carved stone (altars: one stone per god, `Docs/AltarKit.md`). Matte, mid value, worn and irregular; real carved relief, not flat decals. No metal (the scene has no reflections, so metal reads as mud or needs cheats that look wrong). Text that belongs to an object is carved or painted on it in its material (the HECATOMB logo cut into the menu altar, rules text on altars, DISCARD on the bowl) | The terracotta portrait frame; the ritual altars |
| **Stage** | What the objects stand on and in: combat boards and back edges, the menu's floor, the Styx | Real geometry with surfaces from generated tiles, composed by script (`Docs/Boards.md`) | Low value, calm, one hue family per scene, fading to black at the edges and top. The board spec below applies to every stage | Hunt, Archiereus and TheGate boards; Troy's back edge |
| **UI** | Flat graphics over the scene: buttons, plaques, popups | Pottery graphics | Terracotta = touchable, black plaque = read; Cinzel and Alegreya Sans (UI components below). Only what must be UI: anything that can live in the world does (the menu is cards dropped on an altar, counts sit on the resource holders, discard is a bowl) | Buttons and plaques |
| **Light** | Fire in darkness | Scene lights from fires in or just outside the frame; painted fire that lights the world | One warm pool of light per scene, black beyond. Mood comes from light colour and temperature, not texture. Glow means something (ready, target, fire, a god's ritual) and nothing glows for decoration. **One exception: the River Styx**, where a cold, muted teal light comes off the river behind the altar (Charon's water), so the one cold light in the game means the dead's river; the warm pool still lights the cards | The braziers; the combat board's pool of light |

**Rules across the layers:**
- **Value order:** pictures > objects and UI > stage. Check with the squint test: blur a greyscale capture of the full frame; the cards (or the menu cards) must still lead.
- **Hand-made at every scale.** Edges chip, carving wanders, hollows are cut by hand. Extruded primitives and ruler-straight cuts read as computer-made (the main-menu slab prototypes, 2026-12: an extruded block with a perfect rectangular groove, gilded letters in real metal, every surface evenly lit; rejected as clean, shiny and bright).
- **Surfaces are never stacked procedural noise.** Layered noise (flakes, pits, grime, speckle) reads mottled and amateur. Surfaces come from generated tiles; what's drawn on top is a few deliberate, clean marks.
- **Judged in a full frame**, in game, with cards, UI and objects present. A piece that looks good alone can still fail in the frame.

### Checking a screen

For any screen or new visual: name the layer of every element; check each is made the way its layer is made; check the value order (squint test) and that the stage meets the board numbers; check the colour identity (black and terracotta first, gold small); check what could move from UI into the world. Audit (2026-12-09, captures and numbers in `Claude/ArtAudit/`): combat is the reference and the overworld is close. The rest fall short in three ways: **mats that fill the frame** (Styx, the reward screens, market, starter bundles: the pottery bands are the combat pieces' own language, but printed edge to edge they leave no object and no place, up to 17.5% of the frame terracotta against combat's 4.7%), **pale marble slabs** (temple, the trinket and starter surrounds: 3.5× combat's brightness) and **painted backdrops** (events). The fix is an object standing in a place, not a bare floor: a dark textured plane with a pool of light was tried on every reward screen and reverted, because an empty floor is not a place. The shared object is the **reward altar** (`Assets/MeshyImports/RewardAltar`), a Meshy sculpt made from a concept generated with the combat pieces as the style reference: a Kiln Black body, a raised terracotta key band, rosette corners, clean and stylised like the deck boxes (photoreal stone, cracks and grime don't belong). It stands on the board of the fight just won, or on the Temple board for screens that don't follow a fight (`RewardGround`); the River Styx stands on The Gate's bank, the river along the far edge. Done: card, ritual and trinket rewards, temple, market, Styx (the starting devotion has its own shrines since 2026-12-27). Still to do: main menu. Events are done: an event's myth is painted in red-figure round a **krater** standing on the reward altar in front of an ashlar temple wall, lit by a brazier and fading to black upward. Its choices are terracotta **tablets** in black-glaze stands, made as the UI button (Button3's terracotta face and black key, so players read them as buttons: an exception to the key being UI-only), and the hovered choice's reward stands beside the krater as the real thing (card, trinket puck, ritual altar, gold heartstring cord) (`Assets/Events/CLAUDE.md`). The frieze is ornament on an object, painted in the pottery's own black and terracotta, so it belongs to the Objects layer, not Pictures: flat figures, no shading, no oil paint. The glaze is worn, not new: thin brownish brushing, fine scratches, specks and lip chips of bare clay, a reserved clay foot edge, glossy black against matte terracotta; stylised, never cracked or grimy.

**One altar, a different place each time** (agreed 2026-12-10). The reward altar is the constant; what makes a screen its own place is around and on it, cheapest first: the light (colour, source, movement), the altar's band (`AltarKeyBand` draws whatever band texture the altar's material holds: the key by default, a running wave at the Styx), one big shape fading into the black behind, the ground, two or three props on the altar, and one slow ambient motion plus a low sound bed. Built so far: the **Styx** is Charon's landing (wave band, cold river light, river mist, mooring post); the **temple** and ritual reward are a sanctuary (laurel band, braziers burning in frame either side of the altar so the light comes from fire you can see, a faint gold incense haze on the floor); the **starting devotion** breaks from the altar too (2026-12-27): it's a dark hall with a stone shrine for each god offered, the god's black-glaze and terracotta statue behind a brazier, the offer on the stone in front. **Its fires are its interaction states**: burning low while it waits, full on the chosen shrine, embers on the ones passed over, so the choice reads across the room before any outline does (`Assets/Scripts/Rewards/CLAUDE.md`); **card and trinket rewards** are the fight's aftermath (drifting battle smoke, rising embers, the fires turned down); the **market** breaks from the altar on purpose (2026-12-11): it's the Fates' loom seen straight on, the stock hanging on threads in front of a half-woven carpet whose warp rises into the dark, a card on one thread and a trinket on two (one per heartstring), the hovered item's threads lit like the lyre's strings, and its title at the bottom so the threads keep the top of the frame (`Assets/Scripts/Shop/CLAUDE.md`). Each place also has its own quiet sound bed. **A place is atmosphere, not props**: its light source and a slow layer of motion across the floor (mist, haze, fog, smoke) change the whole frame, where one small object at the edge looks lost. Layers stay low and under the altar top, so they never cross the cards.

**Everything the player sees outside the game follows the same layers** (Steam capsules, library art, trailers): the game's own place, fire in darkness, the pottery's black and terracotta. In-engine scenes are the natural source. The older inked key art (`Images/Misc/HecatombOnlyTitle.png`) is off-direction and due to be remade. The HECATOMB logo should exist once as a vector master that every use (store art, the carving in the menu altar, splash, end cards) is made from, and must read at Steam's small capsule size (184 × 69).

Status: **draft**. Values marked *(TBD)* get locked as each step lands. Locked so far: typography, buttons, plaques, interaction states.

---

## Palette

Use these, not ad-hoc colours. Hex values are starting points sampled by eye from the current game; refine in-engine, then update here.

| Role | Name | Hex | Use |
|---|---|---|---|
| Ground | Kiln Black | `#141110` | Plaques, panels, card text boxes, button lettering |
| Accent | Terracotta | `#D9733F` | Button fill (the only terracotta *fill*), plaque key borders, pattern bands |
| Accent dark | Fired Clay | `#8A3F1E` | Pressed states, shadows on terracotta |
| Light | Bone | `#E8DCC2` | Body text on dark, parchment, stone highlights |
| Precious | Votive Gold | `#D9B45A` | Costs, counters, rare/important emphasis. Use sparingly |
| Offering | Blood | `#9E1B22` | Blood offering only |
| Offering | Bone (offering) | `#D8D4CC` | Bone offering only |
| Offering | Crop | `#2F6B3A` | Crop offering only |
| Offering | Scroll | `#2E5C8A` | Scroll offering only |

Rules:
- Offering colours mean their offering **and its theme**, and should carry that meaning wherever it applies: Bone white = bones and death (the death skull is Kiln Black and Bone white), Blood red = blood and life change (damage, healing), Crop green = crops and followers, Scroll blue = scrolls and spells. Don't reuse them for unrelated UI states. Terracotta stays the UI accent (touchable), not a default for gameplay meaning.
- No cyan, no neon green, no default Unity grey anywhere.
- Text is Bone on dark, or Kiln Black on terracotta/parchment. Never pure white `#FFFFFF` on large areas.

## Typography

Two typefaces only (plus the HECATOMB logo, which is artwork, not a font).

| Role | Face | Use |
|---|---|---|
| Display | **Cinzel** (`Assets/Fonts/Cinzel/Cinzel SDF`) | Screen titles, buttons, card names, numbers, short labels |
| Text | **Alegreya Sans** (`Assets/Fonts/AlegreyaSans/AlegreyaSans-Regular SDF`, Bold wired as its bold weight) | Card rules text, ritual tablet text, descriptions, event prose, tooltips, tutorial text |

Both are SIL Open Font License (licence files alongside the fonts). Cinzel is all small-caps, so keep it to short phrases; anything that wraps onto several lines uses Alegreya Sans.

Rules:
- Never ship LiberationSans or Red Rose. TMP's default font is set to Alegreya Sans; text created from code should take its font from `GameFonts.DisplayFont` / `GameFonts.TextFont` (`Assets/Resources/GameFonts.asset`).
- Alegreya Sans is narrower than Red Rose was: don't use negative character or word spacing with it (it swallows spaces).
- The font assets are **Static** (pre-baked: ASCII, Latin-1, typographic punctuation and every character in the game's text). If new text uses a character outside that set, add it with `TMP_FontAsset.TryAddCharacters` (switch to Dynamic, add, switch back to Static) or it will render from the LiberationSans fallback.
- Card rules text uses **fixed sizes in tiers**, not auto-size: Normal (most cards) and Compact (long text). Auto-size is allowed only as a last-resort floor.
- Keyword names (Sprint, Taunt, Frenzy...) are bold in rules text.
- Popups (keyword reminders, text and ritual popups) set their body in Alegreya Sans with the title in Cinzel. A trinket's popup is titled with its name. Reminder strings stay `<b>Title</b>
Body`; `GameFonts.WithDisplayTitle` turns the leading bold title into Cinzel, and `GameFonts.InDisplayFont` wraps any other Cinzel run inside Alegreya text.
- Title case for titles and buttons; sentence case for rules and prose.

## Interaction states

**(Locked.)** Glow *colour* says what kind of thing it is; glow *behaviour* says what you can do with it. Code: `HighlightState` + `Assets/Resources/Content/HighlightSettings/HighlightPalette.asset` (alongside its presets). Cards use `ViewCard.SetHighlight(bool, HighlightState)`, which picks the preset from the palette by state. Everything else plays the preset assigned in its inspector. Tune glows by editing the preset assets, never per-prefab colour fields.

| State | Meaning | Treatment |
|---|---|---|
| **Ready** | Can act now: playable card, follower that can attack | Steady glow in the card's **offering colour**: followers = Crop green, spells = Scroll blue (they produce those offerings when played). Sampled from `OfferingHandler.GetOfferingColor`. |
| **Selected** | Currently picked (e.g. the attacking follower) | Its Ready colour at 1.45× intensity |
| **Target** | Valid target while aiming an attack, spell or ritual | **Slowly pulsing ember** (`Target`, `TargetMesh` for portraits; 0.3 Hz, the same rate as the Ready glow), whatever the kind. Ember is deliberately not an offering colour. |
| **Choice** | A pick outside combat: rewards, shop, temple, deck selection, starter bundles, trinkets | Steady ember (`Choice`). Large framed picks (starter bundles) use `ChoiceLarge`: same colours, 1.45× intensity and a widened band, or the thin edge gets lost at that size. |
| Ritual usable | Ritual on the altar can be used | Fire (`Altar` preset), unchanged |
| Hover | Mouse over | Brighten + lift; no colour change of its own |
| Unavailable | Can't use | No glow |
| Can't afford *(proposed)* | You tried to use something you can't pay for | What's missing answers: the counters you're short of shake and flush red for 0.6 s. A card's own cost flushes and swells with them, so the two numbers read as one sum; the rest of the card doesn't react. On a card it shows when you pick it up (silent) and when you let go anywhere but the discard bowl. In the market the item swings on its thread. All with one low lyre string. |
| Triggered *(proposed)* | A card's triggered ability just fired (On Death, On Attack, start of turn...) | Brief **Votive Gold** flare (`Triggered` preset, ~0.45 s) with a small scale pulse, then back to its state's glow. Never stays lit. Static/passive abilities never flash. See `Assets/Scripts/Cues/CLAUDE.md`. |

Use the five offering colours (Gold, Blood, Bone, Crop, Scroll) only for offerings, the Ready glow of what produces them, and their themes (see Palette rules); never for interaction states.

**Card glow (proposed, 2026-12-01):** cards glow as a tight **rim**, not a mist: a thin bright line hugging the card edge with a short soft halo, and the card's own outer edge lit in the same colour (`CardRimGlow` on `CardView.prefab`, sprites from `Tools/Cards/card_rim_glow.py`). It breathes at the preset's pulse rate: the halo between 40% and 100%, the lit edge between 75% and 100% so it still reads at the bottom of a breath. Target and Choice use a wider halo so ember still reads against warm surroundings. Selected burns brighter, and a trigger flare whitens it briefly. Colour and pulse rate still come from the presets. Lighting the edge is what makes a card that can act read apart, at a glance, from one that can't. Trinkets and starter bundles keep the mist.

**Cards (proposed, 2026-12-01):** dark minimalism. The shipped black card body with a thin offering-colour line round the art (Crop green for followers, Scroll blue for spells), which ties followers to Crops and spells to Scrolls. No ornament and no sockets round cost or stat digits. Followers with no abilities keep their full art down to the bottom. Every painting gets a vignette (`Resources/Content/CardArtGrade.asset`, strength 1.0, colours untouched), so the art sits in the card like a lit painting; saturation cuts washed it out next to the offering icons and portraits. Card popups render offscreen under neutral light, so their body uses `FollowerMaterialPopup` / `SpellMaterialPopup` (no environment reflection, warm tint) to match the combat black. The study that led here: `Claude/CardLook/README.md`.

Overworld: reachable hexes get an **amber** outline (Choice ember brightened to read on terracotta tiles), the current hex a **warm bone** outline (`Assets/Outlines/Free Outline Settings.asset`, rendering layers 2 and 4). The legend icon sheets (`Images/Overworld/2.png`, `3.png`) are baked screenshots; if outline colours change, recolour their rings too.

Targeting arrows are black with orange edges; the edges glow ember (emission masked by the arrow's own texture, `Models/Materials/3DArrow.mat`) so they read on the dark board and match the Target glow. The spell being aimed stays in hand in the Selected state.

## UI components

**Core rule: terracotta is touchable.** Buttons are terracotta with a black Greek key; plaques (anything you read but don't click) are black with a terracotta Greek key. They are mirror images of each other, like red-figure and black-figure pottery. Nothing non-clickable gets a terracotta fill.

- **Button (locked):** sprite `Assets/Resources/Images/UI/Button3.png` (terracotta fill, black key; 9-slice border 230/227/212/200), Image type **Tiled**.
  - The sprite is a weathered fired-clay tile, generated by `Tools/UI/weather_button.py` from the flat original `Tools/UI/Button3_source.png`: a deeper, redder fill than the palette Terracotta (about `#C76538` in the middle), a convex falloff and top-lit rim bevel inside the border band, soft clay mottling, worn brown patches in the black glaze and sparse pits near the edges. Edit the script's constants and rerun it rather than painting the PNG. Shading lives only in the border band and the noise repeats with the tiled centre, so wide buttons tile without seams; keep features above ~20 source px (the sprite draws at about 1/8 scale with no mipmaps).
  - Label: Cinzel, Kiln Black `#141110`, material preset `Assets/Fonts/Cinzel/Cinzel SDF - Button Label` (a faint warm underlay 0.35 below the letters, so they read as cut into the clay), TMP margins inset inside the key border (≈ `230/ppum × 0.85` horizontal, `210/ppum × 0.55` vertical). Set on the `ViewButton` prefab; any new button label uses the same preset.
  - Readability floor: Kiln Black label on the normal-state fill stays at or above 3.5:1 contrast (now about 3.6:1; 4.8:1 on hover). Don't darken the fill further without lightening something else.
  - States (Button Color Tint, multiplier **1**; UI colours clamp at 1, so a multiplier above 1 can't brighten): normal `0.85`, highlighted white, pressed `0.7`, disabled `0.5` at 60% alpha. Don't tint buttons with hue colours in code; dim/brighten only (e.g. tabs: inactive `0.64` grey with a Bone label at 70%, active white with the usual Kiln Black one; `ButtonFeedback.PaintTab`).
  - Every button has a `ButtonFeedback` component: on hover the label eases to the `LabelHoverColor` set on the `ViewButton` prefab (currently `#FFDCA7`) and the button scales to 1.04 (one component per button; duplicates fight over the label); on press it dips to 0.97. It also blocks double-clicks (`InputGuard`). Add it to any new button. If code recolours a label at runtime, call `ButtonFeedback.CaptureLabelColors()` afterwards.
  - **Nudge (proposed):** to point the player at a button (e.g. Return, when they click a node in the view-only map; End Turn, once a turn, when nothing is left to play, attack with or offer), `ButtonFeedback.PlayNudge()` pulses it twice in 0.7 s: each pulse is the hover look (clay to highlighted, label to `LabelHoverColor`) plus a grow to 1.12. Brighten only, no hue; settings on the `ViewButton` prefab.
- **Plaque (locked):** one style for all non-clickable framed info, large or small: screen titles, subheadings, the overworld legend, tutorial popups, text popups. Sprite `Assets/Resources/Images/UI/BlackUIElement.png` (black fill, terracotta key), Image type **Tiled**, colour white. Text in Bone `#E8DCC2`: Cinzel for titles and labels, Alegreya Sans for prose. Size, typeface and position carry the hierarchy, not a different frame. No soft/blurred black boxes.
- **Screen title (proposed, 2026-12-28):** one plaque on every screen: 124 px tall, 16 px from the top, centred, Cinzel 52 pt at normal weight with no autosizing, about 65 px of padding at each side of the text. Keep the line short enough to clear the Status button (at most about 1170 px wide). Labels under a title are clearly smaller (84 px tall, 34 pt), so they don't compete with it.
- **Run recap (2026-12-27):** the Game Over and Success screens (`Prefabs/RunRecap`, nested in both). Black ground. The left side is the painting of whoever ended the run, full height, melting into the black on every side, with "You fell to" / "You overcame" in Alegreya Sans and the name in large Cinzel, both Bone. The right side is a key-bordered plaque: Descent and floor in Cinzel, the run's numbers in Votive Gold Cinzel over Alegreya Sans labels, the deck as small paintings (one per card, ×2 for copies, edged Crop green or Scroll blue), then rituals and trinkets. Numbers that are zero aren't shown. The painting comes up out of the dark and the cards are dealt in. Only the buttons are terracotta-filled: New Run, then Main Menu, side by side under the plaque and as wide as it together.
- **Frozen backdrop (proposed, 2026-12-28):** menus that open over the game (Pause, Options) sit on the game as the player left it, blurred, drained and dimmed (`FrozenBackdrop`, `Content/EndScreens/PauseBackdrop`), never on plain black.
- **Damage number (proposed, 2026-12-28):** Bone on a Blood brush stroke (`DamageIcon.prefab`), never black: black on red disappears at board size.
- **Counter frames (2026-12-29, picked by the developer):** the Gold counter sits in a wreath of beaten gold laurel, open at the top (`Icons/Offerings/Frames/Gold`); player health sits in a ring of tight red cord, the thread of life, kin to the heartstrings beside it (`Misc/HealthSeal`). Both are painted, round a plain black disc. Health no longer borrows the Blood offering's frame, so red spikes always mean Blood. New counter frames follow suit: one painted ancient object, no glossy or vector metal.
- **Gold token (proposed, 2026-12-29):** Gold flies like the four offerings, as rings of the counter's own laurel, nested the way the Crop token nests its leaves (`Icons/Offerings/Tokens/Gold`). What a trinket or buff makes leaves from its icon.
- **Protected (proposed, 2026-12-29):** a follower that can't be damaged or destroyed (Pallas's Shield) wears Athena's owl on the top right corner of its card: bone on black glaze, small, still (`Resources/Hubris/ProtectedMark`). Not a shield: that's the Shield stat's icon.
- **Enemy portraits:** the picture is 5.7 units wide whatever its pixels, or it covers its meander frame (`ArtImportDefaults` sets this on a new file). The health ring hides the bottom middle, so keep the subject in the upper two thirds.
- **Gold gain (proposed, 2026-12-29):** whenever a player gains Gold, a small "+X" in Cinzel, pale Votive Gold `#F2D078`, lifts off the top of their Gold counter and fades in 1.5 s, as the number changes. It starts above the ring, never over the number.
- **Viewer table (proposed, 2026-12-28):** full-screen card viewers (deck, Status, Library, play history) lay their cards on dark glaze with a painted wave band at the sides (`Tools/Viewers/glaze_table.py`), quiet enough that only the cards are bright. The Styx tab multiplies it cold.
- **Slider (proposed):** first used on the Options screen. A recessed Kiln Black groove with a Fired Clay rim (`Images/UI/Slider/SliderTrack.png`, Sliced, 22 px tall), a fill of fired clay warming toward terracotta (`SliderFill.png`), and a terracotta knob with a Kiln Black ring and a clay centre pip (`SliderHandle.png`, 44 px): the knob is the touchable part, so it carries the terracotta. A thin Bone tick marks the default value; the knob covers it when the slider is at the default. Knob states follow the button tint (normal `0.85`, highlighted/selected white, pressed `0.7`, disabled `0.5` at 60% alpha). The row sits on a plaque: Cinzel label in Bone on the left, live value (e.g. `80%`) in Bone Cinzel on the right. Sprites from `Tools/Icons/slider_parts.py`.
- **Selector (proposed):** the Options screen's "‹ value ›" rows (`OptionSelector`). Two terracotta knobs with a Kiln Black chevron (`Images/UI/Selector/SelectorArrowLeft/Right.png`, the slider knob's disc, from `Tools/Icons/slider_parts.py`) either side of a recessed well (the slider track sprite, Sliced) holding the value in Bone Cinzel. Knobs use the slider knob's tint states; an arrow at the end of its list goes to the disabled tint; a disabled row (e.g. Frame Limit while VSync is on) fades to 40%. Labels sit on the plaque like slider rows: Cinzel 34 Bone, left.
- **Confirm dialog (proposed):** a plaque (same sprite and key thickness as the screen title) over a 90% black dimmer: Cinzel title, one or two lines of Alegreya Sans prose, Cancel on the left and the action on the right, both standard buttons. Escape cancels.
- **Choice in the world (proposed, 2026-12-29):** a big choice is a place, not a menu: the starting devotion's shrines, and the Descents' landings on the stair under the menu altar (`Assets/Scripts/Descents/CLAUDE.md`). Fire is the state: low while a choice waits, high under the pointer, none when it's locked. Names are Bone Cinzel on a black-glaze panel with a terracotta line, laid in the stone, with a line or two of Alegreya Sans. A locked choice keeps its place in the dark, its words dim but readable, and says what opens it. The surroundings stay near black, so the fires carry the picture. Back is the standard button, bottom centre; Escape goes back too.
- **Text field (proposed):** first used in the Report a Bug panel (`Prefabs/BugReportDialog`). The selector's recessed well (slider track sprite, Sliced, colour white) holding Alegreya Sans 30 in Bone, padded 24 × 14 px. The placeholder is the same face in italic Bone at 45%. The caret is terracotta, 2 px; selection is terracotta at 35%. The field's label sits above it in Cinzel 32 Bone, left-aligned. Rich text is off, so typed `<tags>` show as written.
- **Map name plaque (proposed):** first used by The Watchman on the overworld map. The slider track pill (`Images/UI/Slider/SliderTrack.png`) behind a Cinzel name in Bone, one per hex, facing the camera and standing on the hex's lower edge. The pill is scaled to the text's height, never stretched upwards (the sprite has no middle). It stays inside its hex, because the move border draws over everything, so "The" is left out and long names take two lines.
- **Help button (proposed):** a small ? that opens the compendium at the page about what's on screen. The slider knob's terracotta disc with a Kiln Black ring (`Images/UI/Help/HelpKnob.png`, from `Tools/Icons/slider_parts.py`), a Kiln Black Cinzel "?", 60 px (30 on the 2×-scaled map legend), knob tint states and `ButtonFeedback` (hover 1.08). Prefab `Resources/Prefabs/UI/Buttons/HelpButton.prefab` with a `CompendiumLink`. It sits with the corner buttons, never over cards, altars or anything targetable.
- **Save indicator (proposed):** a Greek wax tablet being written on, beside the Status button for 2 s after each run save (`SaveIcon`, in `StatusButtonScreen.prefab`). Fired Clay wooden frame lit Terracotta on its top and left edges (no cord hole: it read as a modern tablet's button), dark wax, the writing as Bone Greek capitals cut into the wax with no word spaces (the Iliad's first line; never cursive squiggles, which the Greeks didn't write), a bone stylus with a point and a flat spatula end; Kiln Black outlines like the other small icons. The stylus finishes line three, lifts back to the margin and writes line four, then rests (40 frames at 20 fps, 0.2 s fade in and out, unscaled time). Frames `Images/Misc/SaveTablet/` from `Tools/Icons/save_tablet.py`, 128 px with mipmaps, shown at 64.
- **Compendium (proposed):** a full-screen book over a black ground: a Cinzel title plaque, a contents plaque on the left and the page plaque on the right, the standard Back button below. Contents entries are terracotta text (touchable) that warm to the button-label hover colour; the open chapter/page is Bone with a terracotta diamond. Page: chapter name in dim Bone Cinzel, page title in Cinzel, a faded terracotta rule, then Alegreya Sans prose in Bone with Cinzel subheadings. Pictures sit in a 3 px Fired Clay frame with an italic caption. In-text links are terracotta and warm on hover. Paging is two selector knobs either side of "n / total". Text fades into the plaque at the scroll edges.
- **Combat banner (proposed, 2026-12-24):** turn and fight titles are a wide brush stroke dragged across the board, not a ribbon or plaque: ragged where the brush lands, solid under the lettering, running dry at the far end, with clay showing between the bristles. Cinzel in Bone comes up in the brush's wake; the paint chars away the way it came. **Your turn**: black glaze with terracotta bristles, painted from the left over your row, with the lyre from your card back. **Enemy turn**: black glaze with ash-grey bristles, painted from the right over their row, with their helmet. It leaves the row's attack and health readable. **Fight title** (and a god descending or relenting): bigger, the same paint as your turn with the board's slightly lifted black glaze (`#1E1714`) so it reads on black, no emblem. The terracotta edges and dry end carry its shape; a clay-coloured body was tried and dropped (dark, it's mud; bright, it doesn't belong). The three are `FightBanner`s on `GameScreen.prefab` (CanvasGroup at 0 at rest; raise it to edit); colours are the materials in `Images/CombatBanner`, the stroke is built by `Tools/VFX/build_banner_stroke.py`.
- **Menu cards (proposed):** the main menu's options are cards in the real card frame, edged in **Terracotta** instead of a follower's green or a spell's blue (terracotta is touchable, and the offering colours would claim a meaning). Title in Cinzel over full-height art, no body text (the options are self-explanatory). Dropped (or clicked) into the altar's groove, which glows like every drop target (Target ember, DropGlow timing), they burn with the sacrifice fire. See `Assets/Scripts/MainMenu/CLAUDE.md`.
- **The Greek key (meander) belongs to the UI.** It marks buttons and plaques only. Board objects and 3D props use other pottery motifs (wave scroll, laurel, egg-and-dart, tongues, rosettes).
- **Greek key thickness (locked):** the same *on-screen* thickness on every button and plaque, about 28 px at 1080p. Because canvases are scaled differently, set `Pixels Per Unit Multiplier = 8.2 × (element scale ÷ root-canvas scale)`, and never less than `230 / (0.4 × smaller side)` so the key can't swallow a small element. Most elements end up at 8.2; the 2×-scaled overworld legend is 16.4.
- **Prose box** (event story, long descriptions): a plaque with generous inner padding, never an unframed or blurred black box. Framed boxes must sit fully on screen (≥16px from the edges) and never under buttons.

## Combat board

- **Ground and lanes:** each encounter's board is composed by script from generated tiles and drawn marks (`Docs/Boards.md`). It follows the board spec below.

### Board spec: the board is the stage, not an actor

The game is dark and grand, and the board must never compete with what the player reads and acts on. References: Hearthstone (a calm, uniform play surface; all ornament pushed to the frame and corners; everything communicates clearly) and Inscryption (one dominant hue per scene, a pool of light on the table, darkness all around, cards and world sharing one palette). Boards judged good in game (2026-11): Hunt, Archiereus, TheGate as wholes; Temple (Delphi) for its floor pattern only, as a whole frame it is too bright.

1. **Hierarchy.** Cards and anything targetable > altars, the pottery frames and resource holders, UI > board. The board is never the brightest or most saturated thing near the arena. Check with the squint test: blur a greyscale capture; the cards must still lead.
2. **Three zones.**
   - **Arena** (both lanes and the gap between them): uniform, low-frequency, worn, with no props and no pattern that reads at board distance. Brightness variation in the gap stays small (in-frame luminance spread ≤ ~0.05).
   - **Margins:** texture and story are allowed, but only in the board's own value family. Detail can grow away from the arena and must fade into darkness toward the screen edges, where the light pool falls off.
   - **Back edge:** real geometry lit by the scene (never a painted backdrop), kept dark, never detail that competes with the enemy portrait. It runs out of the top of the frame (its top never shows) and its light falls off with height, so the frame fades to black at the top; the reference is Troy (2026-11).
3. **Value.** In-frame luminance of the gap is about 0.08–0.20 (the liked boards sit at 0.12–0.16; Delphi at 0.33 and Trials at 0.32 read too bright as a whole). Margins are ≤ ~0.12. The top 3% of the frame (middle half of its width) is ≤ ~0.025: every combat board fades to black at the top the same way. Cards average ~0.47, so the board stays well below them: dark and grand comes from the board receding.
4. **Colour.**
   - One dominant hue family per board; this is the encounter's identity.
   - Saturation scales with brightness: a mid-value ground stays muted (gap saturation ≤ ~0.40 when its luminance is above ~0.18; darker grounds can carry more). Don't drain colour by reflex: a board whose story is colour (Bacchanalia's summer excess, Cyclops' pasture) should carry it, mostly in the margins, with the arena calmer so the cards still lead. Keep greens under the lanes olive or yellow-green, so the bright green glow on playable cards still stands out.
   - Earth grounds go umber, olive or grey, never the terracotta orange of the pottery and the buttons. That orange is the accent hue, and a ground in it swallows the frames. Move a ground off it by changing its hue (toward green, olive or umber), not by draining its saturation.
   - Accents (blood, embers, gold, wine) are small, deliberate and matte.
5. **Props.** Few, large, dark, and sitting in the surface: half-buried, in the ground's value family, with a contact shadow. No small bright isolated objects. Bones, shields, statues and bright leaves all proved distracting. Leaf litter in the ground's own value (Hunt) is fine.
6. **Materials.** Matte (smoothness ≤ ~0.35). Wet or polished looks only at low contrast; no glossy liquids (Archiereus' blood reads too glossy).
7. **Light and motion.** Nothing on the board pulls the eye by moving or glowing.
   - Flames are either properly animated (VFX or flipbook) or absent; never static flame geometry.
   - Emission stays low and far from the arena.
   - Mood per board comes from light colour and temperature rather than from more texture.
8. **Process.** Every board change is checked in a full in-game frame (cards, UI, altars, pottery), with a colour capture, the squint test and the numbers above. A board that passes in isolation can still fail in the frame.
- **Lane edge (locked):** a carved-slab edge on every lane: soft drop shadow on the ground, dark lip, bone bevel, faint inner shade. `LaneEdge` component on each lane, look in `Images/Backgrounds/LaneEdge/LaneEdge.mat` (profile texture `LaneEdgeSlab.png`). No meander on lanes. While a playable follower is held, the player lane's bevel is the drop target: pulsing ember (Target colour), steady and brighter under the cursor. No flat overlays on lanes.
- **Board objects:** one family, black-figure pottery. Black glaze (≈ `#1E1714`, a soft sheen, never mirror-glossy) for bodies and grounds, fired terracotta (darker and redder than the UI's Terracotta, matte) for rims and raised motifs, bone limestone (≈ `#CDBFA3`) only for ritual altars. The sheen/matte split comes from a smoothness map built from the albedo; the material's Smoothness scales it (keep it low: strong gloss draws the eye to frames). No metal; the board has no reflections, so metal reads as mud. The heartstrings dial is the only gold.
  - **Portrait frame (locked):** the Meshy terracotta wave-scroll frame (`Models/Meshes/PortraitFrameTerracotta.fbx`, material `PortraitFrame_Terracotta`, base colour tinted to (0.60, 0.40, 0.31) to darken Meshy's pale clay).
  - **Hubris counter (proposed, 2026-12-24):** a black-glaze dish with a clay wave rim (kin to the discard bowl), a Bone ox skull and a ring of inlaid segments in the offering colours. No text; hover explains it.
  - **God holder (proposed, 2026-12-24):** mortals sit in clay, gods in marble. A god's portrait stands in a temple front (`Resources/Hubris/GodStage`): veined marble steps, fluted columns and pediment, black glaze behind, thin gold trim, a gold key band and the god's sigil. It is wider than any enemy's holder, and the enemy's things move aside for it.
  - **God fight (proposed, 2026-12-24):** the one time the board leaves its warm light. Each god has his own light, edges and ground: Zeus a cold blue storm; Ares ember orange with black smoke, sparks and planted bronze spears; Apollo pale-gold noon with sun shafts, ochre haze and golden arrows (ember, not Blood red; ochre, not Crop green). Always clouds in Ink strokes at the edges (each rim darker than its cloud; smoke and haze have soft edges, fire and Zeus's storm crisp ones), the broken clay holder lying about, and one warm light on the god. No normal fight may use this combination: it's how a screenshot says "a god is here".
  - **Resource holder (locked):** the matching Meshy wave-scroll set (`Models/Meshes/ResourceHolderTerracotta.fbx`, material `ResourceHolder_Terracotta`, same tint and smoothness as the frame), in `Offerings/Resources4.prefab` (both players). Enemies collect only Gold, so theirs is the Gold tile alone (`Models/Meshes/ResourceHolderGoldOnly.asset`, cut from the same mesh, set on the enemy's instance in the scene).
  - **Discard bowl (locked):** a black-glaze phiale with the wave scroll on its rim (`Models/Meshes/DiscardBowl.fbx`, material `DiscardBowl_Terracotta`, same tint and smoothness), prefab `Prefabs/View/DiscardBowl.prefab` under `Player Discard`. "DISCARD" arches over the top of its floor in Cinzel Bold, terracotta, via `CurvedText` (only the top arc, so it never reads upside-down). It has its own small spot light, like the offering slots, because that corner of the board is unlit.
  - **Deck piles and card backs (proposed):** each player's draw pile sits left of their portrait as a stack of face-down cards, the same size and shape as the cards. Card backs are black-figure pottery: black-glaze ground, a fired-terracotta border with a running wave crest and corner rosettes, egg-and-dart friezes, and a terracotta tondo ringed with tongues holding the owner's emblem in black glaze with bone incisions (yours: a lyre; the enemy's: a Corinthian helmet). Stack edges are dark warm card stock, never white, so the pile doesn't glare. The count is Votive Gold Cinzel on the lane side. Hover = lift and brighten. Generated by `Tools/Icons/card_back.py`.
  - **Ritual altars:** the one board object that breaks the pottery family on purpose. Each god's altar is dressed in that god's stone and ornament (Poseidon teal marble and bronze waves, Zeus storm slate and gold lightning, Aphrodite rose marble and rosettes), so a ritual's god reads at a glance. Same altar shape for all. What keeps them one set: one material per altar (the text panel is a calmer version of the same stone); muted, matte, weathered stone with soot and old libation stains (never polished or clean); borders carved rather than painted, with faded, flaking pigment and hand-cut irregularity, still coloured enough to be the god's main signal at board distance; warm stones, with cool gods' colour muted; warm spotlight and a soft contact shadow. Nothing on an altar should look like a clean UI decal. See `Docs/AltarKit.md` ("Board-wide rules").
  - **Drop glow for every board drop target** (lanes, Discard): an ember line on the edge (`LaneEdgeGlow.mat`, Target preset colour and pulse speed), pulsing while a valid card is held and steady and brighter on hover, always opening mid-pulse and rising (`DropGlow`). The Discard label also brightens on hover.
  - **Meshy imports:** export through `Tools/Blender/meshy_decimate.py` before use (full detail or decimated) (it keeps Meshy's smoothed normals; see the script header for Unity import settings). Raw exports stay in `Assets/MeshyImports`.

## Art cohesion

- Card art and event art share one colour grade *(TBD)*: warm, slightly desaturated, lifted blacks toward Kiln Black.
- **A card's art is as grand as the card.** Basic followers (Peltast, Hoplite, Hippeis, Myrmidon) are plain: one figure, a simple pose, a soft white and blue sky, brown ground. Drama, dark scenes and strong colour are for the cards that matter.
- **A spell's art isn't a person.** Show the thing, the place or the force, so a glance tells a spell from a follower.
- **Sprint is yellow** (a clear lemon yellow, not gold, which is money): Ekdromos, the Chariot and Diomedes' mares stand on it. Nobody rides the Chariot.
- **Matte, not shiny** (Stefan, 29 Dec): soft edges, dry paint, muted lights. No wet highlights, no crisp or photographic detail; fruit and eyes slip into it first. Finish drafts with `board.py finish --matte`.
- **People look Greek** (Stefan, 29 Dec): himations and chitons, wreaths or a plain gold band, sandals, staffs. No spiked crowns, collars, corsets or armour from other times.
- **Boss boons wear the boss's portrait**, filling the ring with a thin gold line (`Tools/Art/boon_icons.py`). Every other trinket is an object on white marble.
- 3D props (trinkets, braziers, lyre) are lit warm from firelight; avoid cool rim light and glossy plastic specular.
- Effects (VFX) follow their own rules: see *Effects (VFX)* below.
- Nothing important is cut off by the screen edge.
- **Post-processing (proposed):** grade the world, never the UI. UI keeps its palette exactly (combat UI on a post-free overlay camera); the world gets Neutral tonemapping (not ACES: it crushes the dark board), a midtone lift so the board's carving reads, a gentle vignette and fine grain. Gameplay pulses (damage, ritual) may tint the edges briefly. Options and reasoning: `Docs/PostProcessing.md`.

## Effects (VFX)

**Status: approved (2026-12-04).** Every effect that happens in the world (burns, floods, cues, projectiles, deaths,
rituals, ambient fire) is checked against this section. Card highlights, drop glows and other interaction feedback are
UI: they follow *Interaction states* above, not these rules.

**Identity: *Living paint, real light.*** Effects are hand-painted brush marks that move by flowing, in the same oil
paint as the card art. What they give off into the 3D world (light, embers, ash, smoke) is physical. The tone benchmark
is the painted brazier flame: brush-torn tongues in three values, always moving, lighting the bowl.

### The rules

1. **Painted from the library.** Every visible mark comes from our painted stroke sets (`Resources/Images/Particles`:
   Fire, FireEmber/FireFlame/FireCore, Water, Sea, Blood, Ink, Gold, Growth, and the god ramps) or a texture built from them
   (`Tools/VFX/build_stroke_sets.py`, `build_flame_brush.py`). New looks get a new set built the same way, never a stock
   sprite.
   - *On style:* the tribute burn; the brazier tongues torn by `PaintedFlameBrush`; Twist of Fate's gold strokes.
   - *Off style:* soft round glow sprites, smoke puffs, sparkle stars, generic particle-pack textures (the old Hovl
     smoke flames), flat-colour discs and rings.
2. **Three values.** Every effect has a dark contour, a body and a small light heart (the element ramps below). The dark
   contour keeps it readable on the pale temple slab and the dark board alike, and it's what ties paint to black-figure
   pottery: a dark silhouette is that style's whole idea. The light heart is small: a fifth of the effect or less.
   - *On style:* the brazier flame (oxblood edge, orange body, pale-gold heart low down).
   - *Off style:* one flat mid-value colour (torn coloured paper); mostly pale effects that bloom to white.
   - **Exception, drifting air:** smoke, fog, incense and mist that hang in a place have soft edges and no outline. Their
     rim is a darker shade of their own colour, never another hue, and they need no light heart. Still painted strokes,
     not smoke-puff sprites. Fire, water, embers and quick bursts keep the crisp contour, and so does Zeus's storm.
3. **One ramp per element.** Fire, water, blood, ink, gold, bone and growth each have one ramp (below), used everywhere
   that element appears. A god's own colour appears only in its ritual, muted like its altar, never neon, never cyan.
   Offering colours keep their meaning (red life and blood, white bone and death, green crops and followers, blue
   scrolls and spells).
   - *Off style:* the near-neon green heal wash; cobalt-to-sky-blue water; a ritual that blooms to pure white.
4. **Paint flows, never pops.** Motion is continuous: rising, streaming, tearing, pooling, as paint moving through a
   shape. Nothing appears or vanishes in one frame. Timing is **gather → strike → linger**: a short build, one clear
   hit, then a smoulder, drip, settle or drift of embers. The linger is what puts the effect in the world.
   - *On style:* the brazier (paint scrolls up through each tongue); the death skull dropping, the dust settling.
   - *Off style:* stamps that paint in, hold still and wipe out; effects that simply end.
5. **Paint is flat; its light is real.** Painted marks are unlit (paint doesn't catch light, it *is* the light). An
   effect that would glow casts real light on the world around it (`FireGlow`: a soft flickering point light) and
   throws physical particles in 3D (embers, ash) that outlive it by a moment. Bloom belongs to the light heart only;
   the body and contour sit below the bloom threshold.
   - *Off style:* fire that lights nothing; additive layers stacked until everything blooms.
6. **Faces the viewer like a painting.** Painted marks are upright on screen (camera-plane facing) or lie in the plane
   of the painting they're on (cards, portraits). No visible quad edges, no hard clipping against geometry, no flat
   stage-prop cards standing in the world.
7. **Loudness follows importance.** Size, brightness, contrast and screen time scale with how much the moment matters,
   in four tiers (below), sized relative to the cards (`CueVfxUtil.Unit`). The effect lands on its target and the
   target stays readable through it: nothing covers the card or number the player needs at the moment it changes.
   Ambient effects are slow and low-contrast, and nothing at rest on the board pulls the eye.

### Element ramps

Contour → body → heart. Each is a three-stop gradient through the painted value of the strokes
(`build_stroke_sets.py` `SETS`), so the bristle texture survives.

| Element | Contour (dark) | Body | Heart (small, light) | Meaning |
|---|---|---|---|---|
| Fire | Oxblood `#5A0E07` | Orange `#E8611A` | Pale gold `#FFE6B0` | Burning, tribute, Hephaestus, Chimera |
| Water | Abyss `#0B1E33` | Scroll blue `#2E5C8A` | Foam bone `#D8E0DA` | Floods, the Styx, Siren, Poseidon |
| Blood | Clot `#290305` | Blood `#9E1B22` | Wet coral `#E04C3D` | Life change (damage *and* healing a player), sacrifice |
| Ink | Kiln Black `#141110` | Ash grey `#524A42` | Bone `#E8DCC2` | Shades, fear, curses, the Furies |
| Gold | Fired umber `#5C3812` | Votive Gold `#D9B45A` | Pale cream `#FFF0BD` | Fate, the gods' favour, gold |
| Bone | Kiln Black `#141110` | Bone (offering) `#D8D4CC` | Bone `#E8DCC2` | Death, bones, the skull, dust |
| Growth | Dark olive `#1C3318` | Crop `#2F6B3A` | Young leaf `#A9C47A` | Crops, followers, summoning, a follower's stats going up |

Embers and sparks are always pale Votive Gold cooling through Terracotta to Fired Clay.

**God ramps (proposed, 2026-12-04): ritual invocations only.** A god's own colour, muted like its altar (rule 3), for
gods no element ramp fits. Same three values; the light heart is kept to the brightest streaks.

| God | Ramp | Contour (dark) | Body | Heart |
|---|---|---|---|---|
| Aphrodite | Rose | `#330912` | Rose `#B33D52` | Blush `#F7CCBD` |
| Dionysus | Wine | `#1A0512` | Wine `#6B1745` | Pale mauve `#D99EB3` |
| Athena | Olive | `#171C12` | Grey olive `#667352` | Silver `#E0E3C7` |
| Hera | Lapis | `#0A0D29` | Lapis `#3D4A99` | Gold vein `#EBD699` |
| Hermes | Sky | `#141C2B` | Sky slate `#6E85A3` | Cream feather `#F2EBD6` |
| Old Ones | Verdigris | `#0F140F` | Verdigris `#387061` | Pale patina `#B8D6B3` |

The other gods use element ramps: Poseidon Water (Sea), Hephaestus and Hestia Fire, Hades Ink, Ares Blood, Demeter
Growth, Zeus, Apollo, the Muse and Default Gold.

### Loudness tiers

| Tier | What | Size | Brightness | Time |
|---|---|---|---|---|
| Ambient | Braziers, altar fire, idle embers | Under a card | Heart only just blooms; low contrast | Loops, slow |
| Feedback | Trigger flares, stat changes, small cues, projectiles | About a card | Body below bloom | ≤ 0.5 s |
| Event | Spells, deaths, burns, floods | One to three cards | Heart blooms | 1–2 s |
| Climax | Ritual invocations | The arena | The only full-strength bloom, and the board dims first | ≤ 1 s to the strike, then linger |

### Checking a new effect

Capture it in game, in the frame where it plays, and check: Are all its marks painted (1)? Squint: can you see a dark
contour, a body and a small heart (2)? Are its colours on its element's ramp (3)? Film it: does it flow and linger
rather than pop (4)? Does it light anything (5)? Any quad edge or clip (6)? Is it as loud as its tier, no louder, and is
the target still readable at the strike (7)?

### Effect notes

- **Combat cue VFX (proposed):** painted brushstrokes, like the fire and water flurries: projectiles and bursts in Water (Siren), Fire, Blood (Hera, Gnaw, the Price Of... sacrifices; the offering's red for life and blood), Ink (ash grey with bone streaks: shades, fear, the Furies) and Gold (Twist of Fate, the gods' favour). Sized relative to the cards (`CueVfxUtil.Unit`). Particles must be large enough to read at 1080p.
- **Painted spell casts (proposed, 2026-12-04):** a spell is an Event-tier echo of a ritual, in the same order: strokes gather onto the cast card, a painted comet flies to the target, and the spell's motion (the rituals' shared vocabulary: ward, dash, slash, sprout, spiral, ash...) strikes there inside a small enso on the board with a short flare of real light; the spell's effect lands after the strike. Spells cost Gold, so their colour comes from what they mean on the element ramps (gold for the gods' gifts, blood for wounds, growth for healing a follower, sea/scroll blue for knowledge, ink for death), never a god ramp. The enso is translucent (it frames the target, never covers its numbers); spells aimed at their caster strike on their own card, spells that hit everyone strike between the rows, and summons strike on the row they fill. Every spell is painted this way except the few whose own effect is the event (Smite, Lightning, Throw Stone, Gnaw, Roar, the Price Of heartbeats, Twist of Fate); Panic and Drown keep their own effects after the comet. Fire for burning (First Flame) and forges (Contraption), petals for dreams and filth alike, Ash for death and mourning.
- **Painted triggers (proposed, 2026-12-04):** the third tier of the painted language, after rituals (Major Event) and spells (Event): when a follower's ability, a trinket or a ritual buff fires, votive-gold strokes chase once round its card's edge (or round a trinket's puck) and char away. Small and quick (a sweep of 0.16 s, gone in about half a second), no ring, motion or light, because triggers come in chains; repeats in a chain paint lighter. Gold whatever the ability does: the trigger says *this acted*, and what it did shows in its own effect. It replaces the rim glow flash (`HighlightPalette.TriggerFlash` can bring the glow back, or play both).
- **The River Styx flood (proposed, 2026-12-10):** the one effect that covers a whole screen, so it's sized like a Climax and lasts longer than any (about 4 s; it is the crossing itself, not a beat in a fight). A wave of foam breaks across the altar from the river's side with spray flung ahead of it, deep water fills in behind it, and the whole frame stays drowned (no board showing through) for about a second and a half while its surface keeps drifting; then it drains the way it was going, leaving foam on the trailing edge. On the Water ramp split into three sets: Abyss for the body (mostly the dark, Scroll blue in the streaks), Sea for the drifting surface, Foam for the crest, spray and lace (Scroll blue with bone only in the brightest streaks). Long, flat strokes along the flow read as current; short ones read as cobbles. Its sound is a dread event and sits low: a roar and the river's low voice (tuba and contrabass on D, a trombone a tritone up) rising into the crash (with a camera shake and a low gong), a muffled heaving bed under water with the contrabass grinding against cellos a semitone up, then a deep rush pulled away as the low voice sinks. No hiss, spray tails or drips: they read as small and dry.
- **Heartstring wave (proposed, 2026-12-29):** when a heartstring breaks, a wave of gold rolls out from the player's portrait and off every edge of the screen in about a second. Climax tier: it's the player's life being spent, and rare (a few times a run). Gold ramp, split by layer: a light crest lying along the front, long deep-gold streaks behind it, flecks thrown ahead and a few left hanging in its wake. It covers the board only as it passes; the portrait and its health are clear again within half a second. A gold light flares over the portrait (scaled by the Screen Flashes option). Its sound is the heartstring strum with a low golden rush under it (cellos and horn in the strum's C major): it swells as the front crosses and never covers the pluck.
- **Painted effects light the world (proposed, 2026-12-03):** effects on paintings (cards, portraits) are paint; what they give off into the 3D world is physical. A painted fire casts a soft flickering warm light on what's around it and throws ember sparks that rise in 3D and outlive the flames by a moment (`FireGlow`), so the strokes sit in the scene instead of on top of it.
- **Braziers (proposed, 2026-12-03):** black-glaze vessels like the other board objects (matte, no metal: the old
  full-metallic map is off), holding a bed of dark coals whose seams glow in the fire's bands, with painted flames rising
  off it: the painted fire strokes, oxblood edges, orange body, pale-gold heart low down, pointing up the screen like a
  painting. Sparks are pale gold cooling through terracotta. See `Assets/Scripts/VFX/CLAUDE.md`.
- **Painted fire has a value range (proposed, 2026-12-03):** never one flat orange-red. Burns paint a pale-gold heart low in the fire, an orange body and oxblood tips, and cool to an oxblood smoulder as they die (`FireCore` / `FireFlame` / `FireEmber` stroke sets).
- **Ritual invocations (painted, 2026-12-04):** the one place a god's own colour is used as paint and as light. Each god
  paints in its ramp (element or god ramp, above), set in its `RitualTheme` (`Resources/Content/RitualThemes`). Same
  rules as the altars: muted rather than neon, no cyan. Darkness first, light second: the board dims, an enso ring
  and a winding swirl paint in round an empty middle and the offerings stream into it as paint flecks in their offering
  colours. On the final note a stroke slams down and the god's sigil (its altar emblem in impasto inside a Kiln Black
  outline, in the light end of the ramp) appears in one blow, big, and snaps down to size; a splash is flung out, a
  real light in the god's colour flares, and the god's own motion
  plays (Poseidon a wave, Apollo rays, Hephaestus sparks, Hestia embers, Ares a spray from the caster, Aphrodite
  petals, Hades drips and ash, Hermes dashes, Hera a peacock fan, Athena a laurel wreath, Demeter sprouting stalks,
  Dionysus / the Muse / the Old Ones a spiral, Zeus a burst under his lightning). Everything then chars away. See
  `Assets/Scripts/VFX/Rituals/CLAUDE.md`.
