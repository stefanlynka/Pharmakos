#!/usr/bin/env python3
"""Matte finish: keep a picked draft's soft, matte paint, and take only a little brush structure from a light repaint.

Stefan (29 Dec 2026) kept choosing 6-step drafts over their finished versions: any repaint, even at denoise 0.2, adds
wet highlights and hard edges that read as shiny. So the draft stays the picture. Its weave (the 6-step grain) is
smoothed a little, and SHARE of the repaint's detail is mixed in, never brighter than the draft by more than LIFT.

    matte(draft, repaint, out)      called by board.py finish --matte
"""
import numpy as np
from PIL import Image, ImageFilter

SHARE, LIFT, WEAVE = 0.35, 10.0, 0.8


def matte(draft, repaint, out, share=SHARE):
    d = Image.open(draft).convert("RGB")
    r = Image.open(repaint).convert("RGB").resize(d.size, Image.LANCZOS)
    base = np.asarray(d.filter(ImageFilter.GaussianBlur(WEAVE)), float)
    mixed = base + (np.asarray(r, float) - base) * share
    light = np.array([0.299, 0.587, 0.114])
    over = np.maximum(0, (mixed - base) @ light - LIFT)[..., None]
    Image.fromarray(np.clip(mixed - over, 0, 255).astype("uint8")).save(out)
