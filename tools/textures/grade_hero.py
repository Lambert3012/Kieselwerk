"""Colour grade for the hero pebble albedos (run after tools/blender/build_hero_pebbles.py).

The baked albedos are neutral grey with a wide light/dark spread (basalt ~55, limestone ~118 of 255) and a cold,
blue-grey cast on flint and slate. Under the hall's warm light the loose bed then reads as "easter eggs" next to the
warm brown mountain (sat ~0.38). This grade pulls the seven everyday sorts towards the mountain palette:
  - warm tint (ochre) blended into the neutral greys,
  - light/dark spread compressed around a mid grey,
  - red sandstone a little less saturated, flint cortex a little less white.
The rare sorts (quarz, achat, ammonit) stay as they are: they must stand out in the bed.

Idempotent: a graded PNG carries the text chunk kw_graded=<version> and is skipped next time.
    python tools/textures/grade_hero.py            (repo root)
"""
import os
import sys

import numpy as np
from PIL import Image, PngImagePlugin

VERSION = "1"
DIR = os.path.join("Assets", "_Game", "Textures", "Generated", "Pebbles")
EVERYDAY = ("granit", "kalk", "sandstein", "basalt", "gneis", "flint", "schiefer")
WARM = np.array([1.16, 0.97, 0.80])   # ochre tint relative to grey (mountain average 125/99/78)
MID = 0.42                            # linear-ish mid the spread is compressed around (sRGB 0..1)
SETTINGS = {                          # warm blend, spread, saturation
    "granit": (0.45, 0.80, 1.0),
    "kalk": (0.40, 0.78, 1.0),
    "sandstein": (0.30, 0.85, 0.72),
    "basalt": (0.35, 0.80, 1.0),      # spread pulls it up from very dark
    "gneis": (0.45, 0.72, 1.0),
    "flint": (0.45, 0.62, 1.0),       # white cortex vs. dark core: the biggest jump
    "schiefer": (0.50, 0.80, 1.0),
}


def grade(rgb, warm_blend, spread, sat):
    lum = (rgb * np.array([0.2126, 0.7152, 0.0722])).sum(axis=2, keepdims=True)
    # saturation around the own grey
    rgb = lum + (rgb - lum) * sat
    # compress the light/dark spread
    new_lum = MID + (lum - MID) * spread
    rgb = rgb + (new_lum - lum)
    # warm tint: blend towards the warm-tinted grey of the same brightness
    warm = new_lum * WARM / (WARM * np.array([0.2126, 0.7152, 0.0722])).sum()
    rgb = rgb * (1 - warm_blend) + warm * warm_blend
    return np.clip(rgb, 0, 1)


def main():
    root = sys.argv[1] if len(sys.argv) > 1 else "."
    for sid in EVERYDAY:
        path = os.path.join(root, DIR, f"T_Hero_{sid}_Albedo.png")
        if not os.path.exists(path):
            print("missing", path)
            continue
        im = Image.open(path)
        if im.info.get("kw_graded") == VERSION:
            print("already graded", sid)
            continue
        mode = im.mode
        arr = np.asarray(im.convert("RGBA")).astype(np.float32) / 255.0
        rgb = grade(arr[..., :3], *SETTINGS[sid])
        out = np.concatenate([rgb, arr[..., 3:4]], axis=2)
        img = Image.fromarray((out * 255 + 0.5).astype(np.uint8), "RGBA")
        if mode == "RGB":
            img = img.convert("RGB")
        meta = PngImagePlugin.PngInfo()
        meta.add_text("kw_graded", VERSION)
        img.save(path, pnginfo=meta)
        m = (rgb.reshape(-1, 3).mean(axis=0) * 255).round().astype(int)
        print("graded", sid, "mean", tuple(m))


if __name__ == "__main__":
    main()
