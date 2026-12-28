# Store art commission

Everything Hecatomb needs from one hired artist for the Steam page, the Steam library and marketing, and the brief to
send them. Status: **draft** (2026-12-23). Steam sizes were checked against Valve's own pages on that date
([store assets](https://partner.steamgames.com/doc/store/assets/standard),
[library assets](https://partner.steamgames.com/doc/store/assets/libraryassets),
[community icons](https://partner.steamgames.com/doc/store/assets/community),
[event assets](https://partner.steamgames.com/doc/store/assets/eventassets),
[rules](https://partner.steamgames.com/doc/store/assets/rules)). Social sizes change often: recheck them before export.

## What to commission

The artist paints **one key art painting and one logo**. Almost everything else is a crop, a resize or a layout of
those two, so the contract should buy the two masters with layered source files plus the Steam set; the rest can be
made in-house from the layers, or added to the quote if the artist prefers to lay them out.

### The two masters

| # | Deliverable | Spec | Why |
|---|---|---|---|
| 1 | **Key art, landscape master** | Painted at least 7680 × 2480 equivalent detail, with spare canvas on every side; layered PSD (sky, god, lightning, figure, altar and fire, ground, each separate) | Every wide asset crops from it: Library Hero (3.1 : 1), Main and Header (16 : 9, 2.1 : 1), event header, banners. Layers allow parallax in trailers and text overrides later |
| 2 | **Key art, vertical version** | Recomposed for 2 : 3, same layers | Library Capsule (600 × 900) and Vertical Capsule (748 × 896) can't be cropped from a wide painting without losing the scale contrast |
| 3 | **Logo (wordmark)** | Vector master (SVG or AI), plus the textured painted version as transparent PNG at 4000 px wide; single-colour versions (Bone, Kiln Black, Terracotta); a simplified version for tiny sizes | Valve: the logo must read at 120 × 45. The style guide wants one master that the store art, the menu altar carving, the splash and end cards all come from |
| 4 | **Logomark / icon** | One symbol that works alone at 32 px, vector + PNG | App and shortcut icons, social avatars, the game's .exe icon (stand-in until then: the ox skull from `Tools/Icons/app_icon.py`, set in Player Settings) |

**Logo decision (yours):** either the artist designs a new wordmark and the menu altar's carving is remade from it, or
the artist redraws the existing carved HECATOMB from the menu altar as the vector master. The current store lettering
(from the old key art) only reads on dark backgrounds and is off-direction.

### Steam store (required unless marked)

| Asset | Size | Text | Notes |
|---|---|---|---|
| Header Capsule | 920 × 430 | Logo only | Store page top, Recommended, Daily Deals. "Generally should not change" |
| Small Capsule | 462 × 174 | Logo only | Search and lists; Steam shrinks it to 184 × 69 and 120 × 45. **Its own composition**: the logo should nearly fill it |
| Main Capsule | 1232 × 706 | Logo only | Front-page carousel and wishlist emails |
| Vertical Capsule | 748 × 896 | Logo only | Front page during seasonal sales, sale pages |
| Page Background | 1438 × 810 | None | Optional. Ambient, dark, must not compete with the page (a blurred, darkened part of the key art) |
| Bundle Header | 707 × 232 | Logo | Only if a bundle is made (game + soundtrack, say) |

Base capsules may show only artwork, the game name and an official subtitle: no review scores, awards, discounts,
calls to action or other text. Breaking this limits visibility and featuring.

### Steam library (all required)

| Asset | Size | Text | Notes |
|---|---|---|---|
| Library Capsule | 600 × 900 | Logo | From master 2 |
| Library Header | 920 × 430 | Logo | Can be the store Header Capsule |
| Library Hero | 3840 × 1240 PNG | **None** | The god's face and the figure must sit inside the centred 860 × 380 safe area, which never crops |
| Library Logo | 1280 wide and/or 720 tall, transparent PNG | Logo only | Layered over the hero; we pick its position (bottom left, top, middle or bottom centre) in Steam's preview tool |

### Icons (required)

| Asset | Size | Notes |
|---|---|---|
| App Icon | 184 × 184 JPG | Library list, chat, notifications. From the logomark |
| Shortcut Icon | 512 × 512 PNG (or 256) | Steam makes the .ico; any transparency turns black in the derived app icon. Also make a Mac .icns and the Unity player icon from it |

### Steam events and updates

| Asset | Size | Notes |
|---|---|---|
| Event Cover | 800 × 450 | Every announcement (the Hubris update first). Text allowed |
| Event Header | 1920 × 622 | Top of the event page. Text allowed |
| Capsule overrides | Same sizes as the store capsules | The only allowed way to put "Major Update now Live!" on capsules, for up to 30 days (one Valve page says 14 for text), with the logo still the focal point and the text localised into every supported language. Made in-house from the layered files |

### Off Steam

| Asset | Size | Notes |
|---|---|---|
| Press kit key art | Full resolution, with and without logo | Press, festivals, the website |
| Trailer and Shorts end cards | 3840 × 2160 and 1080 × 1920 | From the layers, so the god, lightning and logo can move separately |
| X / Twitter header | 1500 × 500 | |
| Bluesky banner | 3000 × 1000 | |
| YouTube channel banner | 2560 × 1440, everything important in the centred 1546 × 423 | |
| Discord server banner and icon | 960 × 540, 512 × 512 | |
| Social avatar | 512 × 512 | The logomark |

If Hecatomb will sell on other stores (Epic, GOG, consoles), add their sets to the quote now: they ask for different
ratios (Epic wants a 2560 × 1440 landscape, a 1200 × 1600 portrait and a logo), which the layered masters cover if the
canvas has room.

## The brief

**The image.** A god looming over something small: a colossal sky god rising out of a storm, a bolt of lightning in his
raised fist, glaring down at a tiny hooded figure who stands at a small fire on an altar holding up a card. The scale
contrast is the hook: "look at that mighty foe, I want to beat him". The composition reference is the chosen draft in the
capsule concepts page (generated, for composition only, not to copy).

**What it must do** (from the research behind the concepts page):
- Read in half a second at 120 × 45: one subject, one mood, one silhouette.
- One bright focal point: the lightning. Steam's store is dark blue, so dark-on-dark art vanishes; the bolt and the
  firelight must carry the image.
- Say "card game": the card in the figure's hand stays, readable.
- Leave a calm dark area for the logo in every crop; the small capsule is composed separately around the logo.
- Be honest to the game: the store art is the best version of what players will see.

**Style.** Loose, dark oil painting with heavy, visible brushstrokes, matching the card art (send 4–6 favourites, such as
Ataphoi, Final Rites, Gnaw, Phantasma, Shade and Twist of Fate). Colours of Greek black- and red-figure pottery: Kiln Black
`#141110` and terracotta `#D9733F` / fired clay `#8A3F1E`, lit by firelight; Bone `#E8DCC2` for light, never pure white
on large areas. The lightning is the one cold, white accent. Gold `#D9B45A` only small, if at all.

**Logo.** Cinzel is the game's display face, but the logo should be hand-made and carved, in the spirit of the HECATOMB cut
into the main-menu altar (see the decision above).

**Rights and files.** Full commercial rights for all marketing and store use, the right to crop, resize, animate and add
text, the layered source files, and credit on the store page and in the game's credits. Hecatomb's card art is
AI-generated (disclosed on Steam): say so in the first message, and ask whether the artist works with AI references.

**Process.** Thumbnails → sketch → colour comp → final, with a check of the sketch at 120 × 45 and 184 × 69 before
painting starts.
