"""Prototype card frames for the card-look study (Claude/CardLook).

Each direction renders four face overlays, drawn over the card art by the dev-only CardLookPrototype:
    F_board  follower on the board / in hand: name plate, art window, stat bar
    F_desc   follower in descriptive mode: name plate, art window, rules text box, stat bar
    S_full   spell: name plate, art window down to the bottom border
    S_desc   spell in descriptive mode: name plate, art window, rules text box

The overlay covers the whole card face (5.54 x 7.58 units, the CardBasic mesh) and is transparent only in the art
window. Zones match the existing layout assets and text positions (name text, stats), in viewBox units 100 x 136.8
measured from the top.

    python Tools/Cards/card_frames.py            # all directions -> Claude/CardLook/frames/<Direction>/*.png
    python Tools/Cards/card_frames.py A_BlackFigure

SVG is rendered with headless Chrome/Edge (Tools/Icons/summary_mono.render); material texture (glaze grain, stone
mottling, soot) is added afterwards with numpy so it stays inside the opaque frame.
"""

import math
import os
import sys

import numpy as np
from PIL import Image, ImageFilter

sys.path.insert(0, os.path.join(os.path.dirname(os.path.dirname(os.path.abspath(__file__))), "Icons"))
import summary_mono  # noqa: E402

ROOT = summary_mono.ROOT
OUT_ROOT = os.path.join(ROOT, "Claude", "CardLook", "frames")
SVG_DIR = os.path.join(ROOT, "Claude", "CardLook", "svg")

W, H = 100.0, 136.8           # card face aspect (5.54 x 7.58)
PX_W = 900
PX_H = round(PX_W * H / W)
CORNER_R = 4.4                # the mesh's rounded corner

NAME_B = 18.6                 # bottom of the name plate (art layouts: MaxY 0.86)
STAT_T = 117.7                # top of the stat bar (Summary layout MinY 0.145)
DESC_T = 74.0                 # top of the rules text box (Descriptive layout MinY 0.46)
SPELL_B = 133.0               # bottom of a spell's art window
SIDE = 4.6                    # side border width (the art sprite stops 3.8 in from the card edge)
STAT_Y = 125.7                # stat number centres
COST_X, COST_Y = 10.5, 11.6   # cost number centre (over the art layouts' top-left cutout)
COST_R = 7.4
ATK_X, HP_X = 9.9, 89.4

# Palette (Docs/StyleGuide.md)
KILN = "#141110"
GLAZE = "#1E1714"
GLAZE_HI = "#2E231D"
CLAY = "#9C4A2A"              # board-object fired terracotta (darker, redder than UI terracotta)
CLAY_DARK = "#6E3219"
BONE = "#E8DCC2"
BONE_STONE = "#CDBFA3"
GOLD = "#D9B45A"
GOLD_DARK = "#8C6A2A"
CROP = "#2F6B3A"
SCROLL = "#2E5C8A"
CROP_LIFT = "#4E8C53"         # the offering colours lifted just enough to read as a line on a near-black ground
SCROLL_LIFT = "#4C7FB2"


def f(v):
    return f"{v:.3f}".rstrip("0").rstrip(".")


def rrect(x0, y0, x1, y1, r, **attrs):
    extra = " ".join(f'{k.replace("_", "-")}="{v}"' for k, v in attrs.items())
    return f'<rect x="{f(x0)}" y="{f(y0)}" width="{f(x1 - x0)}" height="{f(y1 - y0)}" rx="{f(r)}" {extra}/>'


def rrect_path(x0, y0, x1, y1, r):
    return (f"M{f(x0 + r)} {f(y0)} H{f(x1 - r)} A{f(r)} {f(r)} 0 0 1 {f(x1)} {f(y0 + r)} V{f(y1 - r)} "
            f"A{f(r)} {f(r)} 0 0 1 {f(x1 - r)} {f(y1)} H{f(x0 + r)} A{f(r)} {f(r)} 0 0 1 {f(x0)} {f(y1 - r)} "
            f"V{f(y0 + r)} A{f(r)} {f(r)} 0 0 1 {f(x0 + r)} {f(y0)} Z")


class Layout:
    def __init__(self, name, full_art=False):
        """full_art: keep the game's own layouts (Stats for followers with no summary icon: art down to the bottom with
        notches for the stat numbers; a notch for the cost when it shows) instead of one stat bar for everyone."""
        self.name = name
        self.full_art = full_art
        self.cost = "_cost" in name             # the cost is shown (hand, shop): a socket at the top-left corner
        self.icon = "_icon" in name             # follower with a summary icon in its stat bar
        name = name.replace("_cost", "").replace("_icon", "")
        self.follower = name.startswith("F")
        self.desc = name.endswith("desc")
        top = NAME_B
        if self.desc:
            bottom = DESC_T
        elif self.follower:
            bottom = STAT_T
        else:
            bottom = SPELL_B
        self.window = (SIDE, top, W - SIDE, bottom)
        # rules text box (descriptive only)
        if self.desc:
            self.textbox = (SIDE, DESC_T, W - SIDE, STAT_T if self.follower else SPELL_B)
        else:
            self.textbox = None
        self.has_stats = self.follower
        # Notches, as the game's CardArtLayoutAssets cut them (UV of the art sprite, which spans x 3.8 .. 96.2).
        self.stat_notch = None        # (right edge x of the left notch, top y) for full-art followers
        self.cost_notch = None        # (right edge x, bottom y) when the cost shows
        if full_art:
            if self.follower and not self.desc and not self.icon:
                self.window = (SIDE, top, W - SIDE, SPELL_B)
                self.stat_notch = (3.8 + 0.15 * 92.4, SPELL_B - 0.11 * H)
            if self.cost:
                self.cost_notch = (3.8 + 0.16 * 92.4, top + 0.03 * H)

    def window_points(self, grow=0.0):
        """The art window as a polygon (clockwise from top-left), grown outward by `grow`, notches included."""
        x0, y0, x1, y1 = self.window
        x0, y0, x1, y1 = x0 - grow, y0 - grow, x1 + grow, y1 + grow
        pts = []
        if self.cost_notch:
            nx, ny = self.cost_notch
            pts += [(x0, ny + grow), (nx + grow, ny + grow), (nx + grow, y0)]
        else:
            pts.append((x0, y0))
        pts.append((x1, y0))
        if self.stat_notch:
            nx, ny = self.stat_notch
            rx = W - nx
            pts += [(x1, ny - grow), (rx - grow, ny - grow), (rx - grow, y1), (nx + grow, y1), (nx + grow, ny - grow),
                    (x0, ny - grow)]
        else:
            pts += [(x1, y1), (x0, y1)]
        return pts

    def offering(self, lifted=True):
        if self.follower:
            return CROP_LIFT if lifted else CROP
        return SCROLL_LIFT if lifted else SCROLL


def frame_mask(lay, inset=0.0, r=1.4):
    """Path for the whole face minus the art window (even-odd)."""
    x0, y0, x1, y1 = lay.window
    return (rrect_path(0, 0, W, H, CORNER_R) + " " +
            rrect_path(x0 + inset, y0 + inset, x1 - inset, y1 - inset, r))


def rounded_poly(pts, r):
    """Closed path through pts with every corner (convex or concave) rounded by r."""
    n = len(pts)
    out = []
    for i in range(n):
        px, py = pts[i - 1]
        cx, cy = pts[i]
        nx, ny = pts[(i + 1) % n]
        din = math.hypot(cx - px, cy - py)
        dout = math.hypot(nx - cx, ny - cy)
        rr = min(r, din / 2, dout / 2)
        ax, ay = cx + (px - cx) * rr / din, cy + (py - cy) * rr / din
        bx, by = cx + (nx - cx) * rr / dout, cy + (ny - cy) * rr / dout
        out.append(("M" if i == 0 else "L") + f"{f(ax)} {f(ay)} Q{f(cx)} {f(cy)} {f(bx)} {f(by)}")
    return " ".join(out) + " Z"


def svg_wrap(body, defs=""):
    return (f'<svg xmlns="http://www.w3.org/2000/svg" width="{PX_W}" height="{PX_H}" viewBox="0 0 {f(W)} {f(H)}">'
            f"<defs>{defs}</defs>{body}</svg>")


# ---------------------------------------------------------------------------------------------------------------
# Shared motifs

def tongues_band(x0, x1, y0, y1, ground, tongue, count=None):
    """A row of rounded tongues (pottery frieze) between y0 and y1."""
    length = x1 - x0
    depth = y1 - y0
    if count is None:
        count = max(4, round(length / (depth * 0.95)))
    unit = length / count
    parts = [rrect(x0, y0, x1, y1, 0, fill=ground)]
    for i in range(count):
        cx = x0 + (i + 0.5) * unit
        w = unit * 0.34
        parts.append(f'<path d="M{f(cx - w)} {f(y0)} V{f(y1 - w)} A{f(w)} {f(w)} 0 0 0 {f(cx + w)} {f(y1 - w)} '
                     f'V{f(y0)} Z" fill="{tongue}"/>')
    return "".join(parts)


def egg_and_dart(x0, x1, y0, y1, egg, shade, count=None):
    depth = y1 - y0
    length = x1 - x0
    if count is None:
        count = max(4, round(length / (depth * 1.25)))
    unit = length / count
    parts = []
    for i in range(count):
        cx = x0 + (i + 0.5) * unit
        rx = unit * 0.32
        ry = depth * 0.42
        cy = y0 + depth * 0.5
        parts.append(f'<ellipse cx="{f(cx)}" cy="{f(cy)}" rx="{f(rx + 0.35)}" ry="{f(ry + 0.35)}" fill="{shade}"/>')
        parts.append(f'<ellipse cx="{f(cx)}" cy="{f(cy - 0.15)}" rx="{f(rx)}" ry="{f(ry)}" fill="{egg}"/>')
        dx = x0 + (i + 1) * unit
        if i < count - 1:
            parts.append(f'<path d="M{f(dx)} {f(y0 + depth * 0.15)} L{f(dx + 0.45)} {f(y0 + depth * 0.62)} '
                         f'L{f(dx)} {f(y1 - depth * 0.08)} L{f(dx - 0.45)} {f(y0 + depth * 0.62)} Z" fill="{shade}"/>')
    return "".join(parts)


def lozenge(cx, cy, r, fill, stroke=None, sw=0.3):
    s = f' stroke="{stroke}" stroke-width="{f(sw)}"' if stroke else ""
    return f'<path d="M{f(cx)} {f(cy - r)} L{f(cx + r)} {f(cy)} L{f(cx)} {f(cy + r)} L{f(cx - r)} {f(cy)} Z" fill="{fill}"{s}/>'


def palmette(cx, cy, size, fill, flip=False):
    """Small anthemion: five petals fanning up from a base (down when flipped)."""
    s = -1 if flip else 1
    parts = []
    for i, ang in enumerate([-60, -30, 0, 30, 60]):
        a = math.radians(ang)
        length = size * (1.0 if i == 2 else 0.82 if i in (1, 3) else 0.62)
        tx, ty = cx + math.sin(a) * length, cy - s * math.cos(a) * length
        w = size * 0.16
        nx, ny = math.cos(a) * w, s * math.sin(a) * w
        parts.append(f'<path d="M{f(cx)} {f(cy)} Q{f((cx + tx) / 2 + nx)} {f((cy + ty) / 2 + ny)} {f(tx)} {f(ty)} '
                     f'Q{f((cx + tx) / 2 - nx)} {f((cy + ty) / 2 - ny)} {f(cx)} {f(cy)} Z" fill="{fill}"/>')
    parts.append(f'<circle cx="{f(cx)}" cy="{f(cy)}" r="{f(size * 0.17)}" fill="{fill}"/>')
    return "".join(parts)


# ---------------------------------------------------------------------------------------------------------------
# A. Black-figure: the card face continues the card back. Black glaze, fired-terracotta keylines and a tongue
#    frieze under the name, offering-coloured rosettes at the art window's corners, stats on terracotta roundels.

def build_black_figure(lay):
    x0, y0, x1, y1 = lay.window
    defs = (f'<radialGradient id="sheen" cx="50%" cy="45%" r="70%"><stop offset="0" stop-color="{GLAZE_HI}"/>'
            f'<stop offset="1" stop-color="{GLAZE}"/></radialGradient>')
    b = [f'<path d="{frame_mask(lay)}" fill="url(#sheen)" fill-rule="evenodd"/>']
    # outer clay hairline
    b.append(rrect(1.5, 1.5, W - 1.5, H - 1.5, 3.2, fill="none", stroke=CLAY, stroke_width="0.8"))
    # tongue frieze under the name plate
    b.append(tongues_band(x0, x1, NAME_B - 3.6, NAME_B - 0.9, CLAY, GLAZE))
    # art window keyline
    b.append(rrect(x0 - 0.9, y0 - 0.9, x1 + 0.9, y1 + 0.9, 1.8, fill="none", stroke=CLAY, stroke_width="1.1"))
    if lay.textbox:
        tx0, ty0, tx1, ty1 = lay.textbox
        b.append(rrect(tx0 + 0.6, ty0 + 1.6, tx1 - 0.6, ty1 - 1.4, 1.6, fill="none", stroke=CLAY,
                       stroke_width="0.5"))
    if lay.has_stats:
        # frieze over the stat bar (same tongues, pointing up)
        b.append(f'<g transform="translate(0 {f(STAT_T + (STAT_T + 2.7))}) scale(1 -1)">'
                 + tongues_band(x0, x1, STAT_T, STAT_T + 2.7, CLAY, GLAZE) + "</g>")
        for cx in (ATK_X, HP_X):
            b.append(f'<circle cx="{f(cx)}" cy="{f(STAT_Y)}" r="7.7" fill="{CLAY}"/>')
            b.append(f'<circle cx="{f(cx)}" cy="{f(STAT_Y)}" r="6.5" fill="{GLAZE}"/>')
    if lay.cost:
        b.append(f'<circle cx="{f(COST_X)}" cy="{f(COST_Y)}" r="{f(COST_R + 0.9)}" fill="{GLAZE}"/>')
        b.append(f'<circle cx="{f(COST_X)}" cy="{f(COST_Y)}" r="{f(COST_R)}" fill="{CLAY}"/>')
        b.append(f'<circle cx="{f(COST_X)}" cy="{f(COST_Y)}" r="{f(COST_R - 1.2)}" fill="{GLAZE}"/>')
    # offering rosettes at the window's top corners (the follower / spell signal)
    for cx in ((x1 + 0.9,) if lay.cost else (x0 - 0.9, x1 + 0.9)):
        b.append(f'<circle cx="{f(cx)}" cy="{f(y0 - 0.9)}" r="2.9" fill="{lay.offering()}" stroke="{CLAY}" '
                 f'stroke-width="0.8"/>')
        b.append(f'<circle cx="{f(cx)}" cy="{f(y0 - 0.9)}" r="0.8" fill="{GLAZE}"/>')
    return svg_wrap("".join(b), defs)


# ---------------------------------------------------------------------------------------------------------------
# B. Votive stele: the card is a carved limestone stele, like the ritual altars. An architrave carries the name on
#    a dark inscription panel (pigment-filled, as Greek inscriptions were), an egg-and-dart moulding under it,
#    fluted pilaster sides, a plinth with dark stat roundels, and the art set into a recess ringed with a faded
#    painted line in the offering's colour. Lettering stays Bone on dark, so it reads as well as today.

STONE = "#B2A386"
STONE_LIGHT = "#CEC1A5"
STONE_DARK = "#6E6250"
STONE_SHADE = "#958870"
INSCRIPTION = "#1C1612"


def inset_panel(x0, y0, x1, y1, r, fill):
    """A dark panel cut into the stone: shadow on its top edge, a light lip along its bottom."""
    return (rrect(x0 - 0.45, y0 - 0.45, x1 + 0.45, y1 + 0.45, r + 0.4, fill=STONE_LIGHT, opacity="0.75")
            + rrect(x0 - 0.45, y0 - 0.45, x1 + 0.45, y1 - 0.2, r + 0.4, fill=STONE_DARK)
            + rrect(x0, y0, x1, y1, r, fill=fill))


def build_votive_stele(lay):
    x0, y0, x1, y1 = lay.window
    defs = (f'<linearGradient id="stone" x1="0" y1="0" x2="0" y2="1"><stop offset="0" stop-color="{STONE_LIGHT}"/>'
            f'<stop offset="0.45" stop-color="{STONE}"/><stop offset="1" stop-color="{STONE_SHADE}"/></linearGradient>')
    b = [f'<path d="{frame_mask(lay, r=1.0)}" fill="url(#stone)" fill-rule="evenodd"/>']
    # outer bevel: light top-left, dark bottom-right
    b.append(f'<path d="M1.2 {f(H - 5)} V5 A3.8 3.8 0 0 1 5 1.2 H{f(W - 5)}" fill="none" stroke="{STONE_LIGHT}" '
             f'stroke-width="0.9" opacity="0.9"/>')
    b.append(f'<path d="M{f(W - 1.2)} 5 V{f(H - 5)} A3.8 3.8 0 0 1 {f(W - 5)} {f(H - 1.2)} H5" fill="none" '
             f'stroke="{STONE_DARK}" stroke-width="0.9" opacity="0.8"/>')
    # architrave: the name's inscription panel, then the egg-and-dart moulding
    b.append(inset_panel(3.0, 2.8, W - 3.0, 14.4, 1.0, INSCRIPTION))
    b.append(egg_and_dart(3.4, W - 3.4, 15.0, 17.9, STONE_LIGHT, STONE_DARK))
    # fluted pilasters: three cut lines down each side of the window
    ybot = (STAT_T if lay.has_stats else H) - 2.6
    for side in (0, 1):
        for k in range(3):
            x = (0.95 + k * 1.15) if side == 0 else (W - 0.95 - k * 1.15)
            b.append(f'<line x1="{f(x)}" y1="{f(NAME_B + 1.6)}" x2="{f(x)}" y2="{f(ybot)}" stroke="{STONE_DARK}" '
                     f'stroke-width="0.34" stroke-linecap="round" opacity="0.6"/>')
            b.append(f'<line x1="{f(x + 0.32)}" y1="{f(NAME_B + 1.6)}" x2="{f(x + 0.32)}" y2="{f(ybot)}" '
                     f'stroke="{STONE_LIGHT}" stroke-width="0.2" stroke-linecap="round" opacity="0.6"/>')
    # recess round the art: dark inner shadow top/left, light lip bottom/right, then the painted line
    b.append(f'<path d="M{f(x0 - 0.5)} {f(y1 + 0.5)} V{f(y0 - 0.5)} H{f(x1 + 0.5)}" fill="none" stroke="{STONE_DARK}" '
             f'stroke-width="1.3"/>')
    b.append(f'<path d="M{f(x1 + 0.6)} {f(y0 - 0.6)} V{f(y1 + 0.6)} H{f(x0 - 0.6)}" fill="none" stroke="{STONE_LIGHT}" '
             f'stroke-width="1.1"/>')
    b.append(rrect(x0 - 2.1, y0 - 2.1, x1 + 2.1, y1 + 2.1, 1.6, fill="none", stroke=lay.offering(lifted=False),
                   stroke_width="1.0", opacity="0.9"))
    if lay.textbox:
        tx0, ty0, tx1, ty1 = lay.textbox
        b.append(inset_panel(tx0 + 0.6, ty0 + 1.8, tx1 - 0.6, ty1 - 1.6, 1.2, INSCRIPTION))
    if lay.has_stats:
        # plinth moulding, then dark roundels for the numbers
        b.append(rrect(1.6, STAT_T + 0.4, W - 1.6, STAT_T + 0.9, 0, fill=STONE_DARK, opacity="0.55"))
        b.append(rrect(1.6, STAT_T + 0.9, W - 1.6, STAT_T + 1.3, 0, fill=STONE_LIGHT, opacity="0.7"))
        for cx in (ATK_X, HP_X):
            b.append(f'<circle cx="{f(cx)}" cy="{f(STAT_Y)}" r="7.6" fill="{STONE_LIGHT}" opacity="0.75"/>')
            b.append(f'<circle cx="{f(cx)}" cy="{f(STAT_Y - 0.25)}" r="7.3" fill="{STONE_DARK}"/>')
            b.append(f'<circle cx="{f(cx)}" cy="{f(STAT_Y)}" r="6.8" fill="{INSCRIPTION}"/>')
        if lay.icon:
            # the summary icon sits on a small dark lozenge so its terracotta reads on stone
            b.append(lozenge(W / 2, STAT_Y, 6.4, STONE_DARK))
            b.append(lozenge(W / 2, STAT_Y, 5.8, INSCRIPTION))
    if lay.cost:
        b.append(f'<circle cx="{f(COST_X)}" cy="{f(COST_Y)}" r="{f(COST_R + 0.8)}" fill="{STONE_DARK}"/>')
        b.append(f'<circle cx="{f(COST_X)}" cy="{f(COST_Y)}" r="{f(COST_R + 0.3)}" fill="{STONE_LIGHT}"/>')
        b.append(f'<circle cx="{f(COST_X)}" cy="{f(COST_Y + 0.3)}" r="{f(COST_R - 0.9)}" fill="{STONE_DARK}"/>')
        b.append(f'<circle cx="{f(COST_X)}" cy="{f(COST_Y + 0.5)}" r="{f(COST_R - 1.3)}" fill="{INSCRIPTION}"/>')
    return svg_wrap("".join(b), defs)


# ---------------------------------------------------------------------------------------------------------------
# C. Kiln and gold leaf: Kiln Black with a fine double gold keyline, gold-leaf lozenges at the window corners
#    holding the offering colour, gold rings for the stats. The premium, "relic" read; gold stays thin.

def build_kiln_gold(lay):
    x0, y0, x1, y1 = lay.window
    defs = (f'<linearGradient id="kiln" x1="0" y1="0" x2="0" y2="1"><stop offset="0" stop-color="#1B1613"/>'
            f'<stop offset="1" stop-color="{KILN}"/></linearGradient>'
            f'<linearGradient id="leaf" x1="0" y1="0" x2="1" y2="1"><stop offset="0" stop-color="#DDB766"/>'
            f'<stop offset="0.55" stop-color="{GOLD}"/><stop offset="1" stop-color="#9A7433"/></linearGradient>')
    b = [f'<path d="{frame_mask(lay)}" fill="url(#kiln)" fill-rule="evenodd"/>']
    b.append(rrect(1.7, 1.7, W - 1.7, H - 1.7, 3.0, fill="none", stroke="url(#leaf)", stroke_width="0.75"))
    b.append(rrect(3.05, 3.05, W - 3.05, H - 3.05, 2.0, fill="none", stroke=GOLD_DARK, stroke_width="0.32"))
    b.append(rrect(x0 - 0.7, y0 - 0.7, x1 + 0.7, y1 + 0.7, 1.4, fill="none", stroke="url(#leaf)",
                   stroke_width="0.85"))
    # offering line just inside the gold
    b.append(rrect(x0 + 0.15, y0 + 0.15, x1 - 0.15, y1 - 0.15, 1.2, fill="none", stroke=lay.offering(),
                   stroke_width="0.55"))
    if lay.textbox:
        tx0, ty0, tx1, ty1 = lay.textbox
        b.append(f'<line x1="{f(tx0 + 8)}" y1="{f(ty1 - 0.9)}" x2="{f(tx1 - 8)}" y2="{f(ty1 - 0.9)}" '
                 f'stroke="{GOLD_DARK}" stroke-width="0.35"/>')
        b.append(lozenge(W / 2, ty1 - 0.9, 1.1, GOLD))
    corners = [(x0 - 0.7, y0 - 0.7), (x1 + 0.7, y0 - 0.7), (x0 - 0.7, y1 + 0.7), (x1 + 0.7, y1 + 0.7)]
    for cx, cy in corners:
        b.append(lozenge(cx, cy, 3.1, "url(#leaf)"))
        b.append(lozenge(cx, cy, 1.6, lay.offering()))
    # small palmettes centred on the name plate's top border and the bottom border
    b.append(palmette(W / 2, 3.9, 2.6, GOLD, flip=True) if False else "")
    if lay.has_stats:
        for cx in (ATK_X, HP_X):
            b.append(f'<circle cx="{f(cx)}" cy="{f(STAT_Y)}" r="7.1" fill="{KILN}" stroke="url(#leaf)" '
                     f'stroke-width="0.8"/>')
    if lay.cost:
        b.append(f'<circle cx="{f(COST_X)}" cy="{f(COST_Y)}" r="{f(COST_R + 0.6)}" fill="{KILN}"/>')
        b.append(f'<circle cx="{f(COST_X)}" cy="{f(COST_Y)}" r="{f(COST_R)}" fill="{KILN}" stroke="url(#leaf)" '
                 f'stroke-width="0.9"/>')
        b.append(f'<circle cx="{f(COST_X)}" cy="{f(COST_Y)}" r="{f(COST_R - 1.3)}" fill="none" stroke="{GOLD_DARK}" '
                 f'stroke-width="0.3"/>')
    return svg_wrap("".join(b), defs)


# ---------------------------------------------------------------------------------------------------------------
# D. Refined current: the existing structure (black card, coloured keyline), brought onto the palette. Warm black,
#    the keyline in the offering colour (not mint / ice blue), a faint bone hairline at the edge, and one stat bar
#    for every follower.

def build_refined(lay):
    x0, y0, x1, y1 = lay.window
    b = [f'<path d="{frame_mask(lay)}" fill="#18130F" fill-rule="evenodd"/>']
    b.append(rrect(1.0, 1.0, W - 1.0, H - 1.0, 3.6, fill="none", stroke=BONE, stroke_width="0.35", opacity="0.35"))
    b.append(rrect(x0 - 0.8, y0 - 0.8, x1 + 0.8, y1 + 0.8, 1.6, fill="none", stroke=lay.offering(),
                   stroke_width="1.0"))
    if lay.textbox:
        tx0, ty0, tx1, ty1 = lay.textbox
        b.append(f'<line x1="{f(tx0 + 2)}" y1="{f(ty1 - 0.6)}" x2="{f(tx1 - 2)}" y2="{f(ty1 - 0.6)}" '
                 f'stroke="{lay.offering()}" stroke-width="0.5" opacity="0.8"/>')
    if lay.cost:
        b.append(f'<circle cx="{f(COST_X)}" cy="{f(COST_Y)}" r="{f(COST_R)}" fill="#18130F" stroke="{lay.offering()}" '
                 f'stroke-width="1.0"/>')
    return svg_wrap("".join(b), defs="")


# ---------------------------------------------------------------------------------------------------------------
# E. Red-figure: the mirror of A. The frame is fired clay with black-glaze drawing (a running wave crest down the
#    sides, tongues under the name), the name and stats on black glaze plates. Warmest and boldest; the risk is that
#    it shares the portrait frame's and resource holders' colour, so cards no longer stand apart from the HUD.

CLAY_E = "#A0502C"
CLAY_E_LIGHT = "#B4623A"


def wave_crest_column(x0, x1, y0, y1, ink):
    """Black wave crests running down a narrow vertical band (red-figure border)."""
    width = x1 - x0
    count = max(3, round((y1 - y0) / (width * 1.6)))
    unit = (y1 - y0) / count
    parts = []
    for i in range(count):
        ya = y0 + i * unit
        # a crest: rises from the inner edge, curls toward the next one
        parts.append(f'<path d="M{f(x0)} {f(ya)} C{f(x0 + width * 0.9)} {f(ya)} {f(x0 + width * 0.95)} {f(ya + unit * 0.55)} '
                     f'{f(x0 + width * 0.45)} {f(ya + unit * 0.6)} C{f(x0 + width * 0.2)} {f(ya + unit * 0.62)} '
                     f'{f(x0 + width * 0.25)} {f(ya + unit * 0.35)} {f(x0 + width * 0.5)} {f(ya + unit * 0.4)} '
                     f'L{f(x0)} {f(ya + unit)} Z" fill="{ink}"/>')
    return "".join(parts)


def build_red_figure(lay):
    x0, y0, x1, y1 = lay.window
    defs = (f'<linearGradient id="clay" x1="0" y1="0" x2="1" y2="1"><stop offset="0" stop-color="{CLAY_E_LIGHT}"/>'
            f'<stop offset="1" stop-color="{CLAY_E}"/></linearGradient>')
    b = [f'<path d="{frame_mask(lay)}" fill="url(#clay)" fill-rule="evenodd"/>']
    b.append(rrect(0.9, 0.9, W - 0.9, H - 0.9, 3.8, fill="none", stroke=GLAZE, stroke_width="0.8"))
    # name on a black plate
    b.append(rrect(2.6, 2.4, W - 2.6, 14.6, 1.2, fill=GLAZE))
    b.append(tongues_band(x0, x1, 15.2, NAME_B - 0.7, CLAY_E, GLAZE))
    # side bands of wave crest
    ybot = (STAT_T if lay.has_stats else H) - 2.0
    b.append(f'<g>{wave_crest_column(0.9, x0 - 0.6, NAME_B, ybot, GLAZE)}</g>')
    b.append(f'<g transform="translate({f(W)} 0) scale(-1 1)">{wave_crest_column(0.9, x0 - 0.6, NAME_B, ybot, GLAZE)}</g>')
    b.append(rrect(x0 - 0.5, y0 - 0.5, x1 + 0.5, y1 + 0.5, 1.4, fill="none", stroke=GLAZE, stroke_width="1.0"))
    if lay.textbox:
        tx0, ty0, tx1, ty1 = lay.textbox
        b.append(rrect(tx0 + 0.4, ty0 + 1.4, tx1 - 0.4, ty1 - 1.2, 1.4, fill=GLAZE))
    if lay.has_stats:
        b.append(rrect(2.6, STAT_T + 1.4, W - 2.6, H - 2.4, 1.2, fill=GLAZE))
        for cx in (ATK_X, HP_X):
            b.append(f'<circle cx="{f(cx)}" cy="{f(STAT_Y)}" r="7.4" fill="{GLAZE}" stroke="{CLAY_E}" stroke-width="0.7"/>')
    if lay.cost:
        b.append(f'<circle cx="{f(COST_X)}" cy="{f(COST_Y)}" r="{f(COST_R + 0.4)}" fill="{GLAZE}" stroke="{CLAY_E}" '
                 f'stroke-width="0.8"/>')
    # offering dot at the top-right window corner
    b.append(f'<circle cx="{f(x1 + 0.5)}" cy="{f(y0 - 0.5)}" r="2.4" fill="{lay.offering()}" stroke="{GLAZE}" stroke-width="0.6"/>')
    return svg_wrap("".join(b), defs)


# ---------------------------------------------------------------------------------------------------------------
# F/G/H. Refined, edged (round 2, after Stefan's notes): today's card kept honest. A warm, still distinctly black
#    body; the art framed by a keyline in the offering colour; loose digits with no sockets; the game's own layouts
#    (full art down to the bottom for followers with no abilities, notches for stats and cost); no ornament. What's new
#    is an outer edge that catches a little light from above, so the card's silhouette reads on the dark board even
#    when it isn't glowing. The three variants differ only in that edge's colour.

BODY_TOP = "#1B1511"
BODY_BOTTOM = "#110D0A"
EDGES = {
    # (top colour, bottom colour): the light falls from above, so the bottom edge is the dimmer one
    "bronze": ("#C9A063", "#6A4C2C"),
    "bone": ("#E8DCC2", "#A89C84"),
    "offering": None,                 # follows the card type: Crop / Scroll, lifted at the top
    # round 3: the bronze edge read as a highlight of its own, so it's dimmer (a worn bronze, not a lit one)
    "bronze_dim": ("#9A7A4C", "#4A3622"),
}
OFFERING_EDGE = {True: ("#7DB57F", "#2F5F35"), False: ("#7FA9D6", "#2B5179")}


def build_edged(lay, edge, keyline=None, keyline_width=1.0):
    """keyline: the art window's line colour, or a function of the layout (None = the lifted offering colour)."""
    top, bottom = EDGES[edge] or OFFERING_EDGE[lay.follower]
    defs = (f'<linearGradient id="body" x1="0" y1="0" x2="0" y2="1"><stop offset="0" stop-color="{BODY_TOP}"/>'
            f'<stop offset="1" stop-color="{BODY_BOTTOM}"/></linearGradient>'
            f'<linearGradient id="edge" x1="0.2" y1="0" x2="0.8" y2="1"><stop offset="0" stop-color="{top}"/>'
            f'<stop offset="0.5" stop-color="{bottom}" stop-opacity="0.9"/><stop offset="1" stop-color="{bottom}"/>'
            f'</linearGradient>')
    window = rounded_poly(lay.window_points(), 1.4)
    b = [f'<path d="{rrect_path(0, 0, W, H, CORNER_R)} {window}" fill="url(#body)" fill-rule="evenodd"/>']
    # the outer edge (about 1.5 px at board size) and a dark line inside it so it stays crisp against the body
    b.append(rrect(0.85, 0.85, W - 0.85, H - 0.85, CORNER_R - 0.6, fill="none", stroke="url(#edge)",
                   stroke_width="1.5"))
    b.append(rrect(1.9, 1.9, W - 1.9, H - 1.9, CORNER_R - 1.4, fill="none", stroke="#080605", stroke_width="0.5",
                   opacity="0.8"))
    # art keyline in the offering colour, following the notches
    line = keyline(lay) if callable(keyline) else (keyline or lay.offering())
    b.append(f'<path d="{rounded_poly(lay.window_points(0.75), 1.8)}" fill="none" stroke="{line}" '
             f'stroke-width="{f(keyline_width)}"/>')
    return svg_wrap("".join(b), defs)


DIRECTIONS = {
    "A_BlackFigure": (build_black_figure, {"grain": 0.05, "mottle": 0.03, "soot": 0.12}),
    "B_VotiveStele": (build_votive_stele, {"grain": 0.05, "mottle": 0.035, "soot": 0.30}),
    "C_KilnGold": (build_kiln_gold, {"grain": 0.04, "mottle": 0.02, "soot": 0.10}),
    "D_Refined": (build_refined, {"grain": 0.03, "mottle": 0.0, "soot": 0.0}),
    "E_RedFigure": (build_red_figure, {"grain": 0.05, "mottle": 0.04, "soot": 0.18}),
    "F_EdgeBronze": (lambda lay: build_edged(lay, "bronze"), {"grain": 0.02, "mottle": 0.0, "soot": 0.0}, True),
    "G_EdgeBone": (lambda lay: build_edged(lay, "bone"), {"grain": 0.02, "mottle": 0.0, "soot": 0.0}, True),
    "H_EdgeOffering": (lambda lay: build_edged(lay, "offering"), {"grain": 0.02, "mottle": 0.0, "soot": 0.0}, True),
    # Round 3: green on the card itself competed with the green Ready glow, so these keep it off the card. I has a
    # dark bronze keyline (green / blue then only ever means "you can act"); J keeps the offering colour, unlifted
    # and thinner, so it's a hint rather than a line that reads as light.
    "I_BronzeKeyline": (lambda lay: build_edged(lay, "bronze_dim", keyline="#6E5233", keyline_width=0.9),
                        {"grain": 0.02, "mottle": 0.0, "soot": 0.0}, True),
    "J_DeepOffering": (lambda lay: build_edged(lay, "bronze_dim", keyline=lambda l: l.offering(lifted=False),
                                               keyline_width=0.75),
                       {"grain": 0.02, "mottle": 0.0, "soot": 0.0}, True),
}

LAYOUTS = [b + c for b in ["F_board", "F_board_icon", "F_desc", "F_desc_icon", "S_full", "S_desc"] for c in ["", "_cost"]]


def noise_field(shape, scale, seed):
    rng = np.random.default_rng(seed)
    h, w = shape
    small = rng.random((max(2, int(h / scale)), max(2, int(w / scale)))).astype(np.float32)
    img = Image.fromarray((small * 255).astype(np.uint8)).resize((w, h), Image.BICUBIC)
    img = img.filter(ImageFilter.GaussianBlur(scale * 0.25))
    a = np.asarray(img).astype(np.float32) / 255.0
    return (a - a.mean()) / (a.std() + 1e-6)


def add_material(path, grain, mottle, soot, seed):
    im = Image.open(path).convert("RGBA")
    a = np.asarray(im).astype(np.float32) / 255.0
    h, w = a.shape[:2]
    rgb, alpha = a[..., :3], a[..., 3:]
    lum = np.ones((h, w), np.float32)
    if grain:
        lum += noise_field((h, w), 1.5, seed) * grain
    if mottle:
        lum += (noise_field((h, w), 40, seed + 1) * 0.6 + noise_field((h, w), 12, seed + 2) * 0.4) * mottle
    if soot:
        yy, xx = np.mgrid[0:h, 0:w].astype(np.float32)
        dx = np.minimum(xx, w - 1 - xx) / w
        dy = np.minimum(yy, h - 1 - yy) / h
        edge = np.clip(1.0 - np.minimum(dx * 9.0, dy * 9.0 * h / w), 0, 1) ** 2
        blotch = np.clip(noise_field((h, w), 60, seed + 3) * 0.5 + 0.5, 0, 1)
        lum -= edge * soot * (0.5 + 0.5 * blotch)
    rgb = np.clip(rgb * lum[..., None], 0, 1)
    out = np.concatenate([rgb, alpha], axis=-1)
    Image.fromarray((out * 255).astype(np.uint8), "RGBA").save(path)


def main():
    only = sys.argv[1:]
    browser = summary_mono.find_browser()
    os.makedirs(SVG_DIR, exist_ok=True)
    for name, entry in DIRECTIONS.items():
        if only and name not in only:
            continue
        builder, mat = entry[0], entry[1]
        full_art = len(entry) > 2 and entry[2]
        out_dir = os.path.join(OUT_ROOT, name)
        os.makedirs(out_dir, exist_ok=True)
        for i, layout_name in enumerate(LAYOUTS):
            svg = builder(Layout(layout_name, full_art))
            svg_path = os.path.join(SVG_DIR, f"{name}_{layout_name}.svg")
            with open(svg_path, "w", encoding="utf-8") as fh:
                fh.write(svg)
            png = os.path.join(out_dir, layout_name + ".png")
            summary_mono.render(browser, svg_path, png, PX_W, PX_H)
            add_material(png, seed=11, **mat)
            print(png)


if __name__ == "__main__":
    main()
