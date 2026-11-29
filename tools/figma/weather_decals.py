"""Weathers the Figma decal exports: sun fade, sandy dust towards the bottom, grime in the edges, fine scratches,
a few chipped spots. Writes RGBA PNGs into the Unity project (Assets/_Game/Textures/Decals)."""
import os
import random
import sys

import numpy as np
from PIL import Image, ImageFilter

SRC = sys.argv[1]
DST = sys.argv[2]
os.makedirs(DST, exist_ok=True)


def noise(w, h, scale, seed):
    rng = np.random.default_rng(seed)
    small = rng.random((max(2, h // scale), max(2, w // scale))).astype(np.float32)
    im = Image.fromarray((small * 255).astype(np.uint8)).resize((w, h), Image.BICUBIC)
    return np.asarray(im, dtype=np.float32) / 255.0


for name, seed in (("logo", 1), ("schwenk", 2), ("typ", 3), ("zutritt", 4)):
    im = Image.open(os.path.join(SRC, name + ".png")).convert("RGBA")
    a = np.asarray(im, dtype=np.float32) / 255.0
    h, w = a.shape[:2]
    rgb, alpha = a[..., :3], a[..., 3]
    n1 = noise(w, h, 64, seed) * 0.6 + noise(w, h, 16, seed + 10) * 0.3 + noise(w, h, 4, seed + 20) * 0.1
    # sun fade: a little lighter and less saturated, patchy
    grey = rgb.mean(axis=2, keepdims=True)
    fade = (0.12 + 0.12 * n1)[..., None]
    rgb = rgb * (1 - fade) + (grey * 0.9 + 0.1) * fade
    # sandy dust, stronger towards the bottom and in patches
    yy = np.linspace(0, 1, h, dtype=np.float32)[:, None]
    dust = np.clip((yy - 0.35) * 0.55 + (n1 - 0.5) * 0.6, 0, 0.42)[..., None]
    sand = np.array([0.78, 0.69, 0.55], np.float32)
    rgb = rgb * (1 - dust) + sand * dust
    # grime collecting along the edge of the shape
    edge = Image.fromarray((alpha * 255).astype(np.uint8)).filter(ImageFilter.GaussianBlur(10))
    e = np.asarray(edge, dtype=np.float32) / 255.0
    rim = np.clip((1 - e) * 2.2, 0, 1) * alpha
    rgb *= (1 - 0.35 * rim * (0.6 + 0.4 * n1))[..., None]
    # fine scratches
    rng = random.Random(seed)
    scratch = Image.new("L", (w, h), 0)
    from PIL import ImageDraw
    d = ImageDraw.Draw(scratch)
    for _ in range(int(w * h / 9000)):
        x, y = rng.uniform(0, w), rng.uniform(0, h)
        ang, ln = rng.uniform(-0.5, 0.5) + (0 if rng.random() < 0.7 else 1.57), rng.uniform(8, 60)
        d.line([(x, y), (x + ln * np.cos(ang), y + ln * np.sin(ang))], fill=rng.randint(60, 160), width=1)
    s = np.asarray(scratch, dtype=np.float32)[..., None] / 255.0
    rgb = rgb * (1 - s * 0.5) + 0.92 * s * 0.5
    # chipped spots: the sticker is gone there (alpha holes), mostly near the border
    chips = noise(w, h, 6, seed + 30)
    holes = (chips > 0.86) & (rim > 0.15)
    alpha = np.where(holes, alpha * 0.0, alpha)
    out = np.dstack([np.clip(rgb, 0, 1), alpha])
    Image.fromarray((out * 255).astype(np.uint8), "RGBA").save(os.path.join(DST, f"T_Decal_{name}.png"))
    print("wrote", name, w, h)
