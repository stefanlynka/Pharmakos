"""The frame of darkness round the painting on the Success and Game Over screens (RunRecap prefab): black, clear in the
middle, so the painting comes up out of the black ground instead of sitting on it as a square.

    python3 Tools/UI/run_end_fade.py
"""
import os

import numpy as np
from PIL import Image

OUT = os.path.join(os.path.dirname(__file__), '..', '..', 'Assets', 'Resources', 'Images', 'UI', 'RunEnd', 'PaintingFade.png')
N = 512


def smooth(a, b, x):
    t = np.clip((x - a) / (b - a), 0, 1)
    return t * t * (3 - 2 * t)


y, x = np.mgrid[0:N, 0:N] / (N - 1)
light = smooth(0.0, 0.16, x) * smooth(1.0, 0.52, x)        # the right side goes a long way under the run's plaque
light *= smooth(0.0, 0.14, y) * smooth(1.0, 0.5, y) ** 0.8   # and the foot is dark enough to carry the name
rng = np.random.default_rng(3)
alpha = (1 - light) * 255 + rng.uniform(-0.5, 0.5, (N, N))   # a little noise, so the long ramp doesn't band
img = np.zeros((N, N, 4), np.uint8)
img[..., 3] = np.clip(alpha + 0.5, 0, 255)
os.makedirs(os.path.dirname(OUT), exist_ok=True)
Image.fromarray(img, 'RGBA').save(OUT)
