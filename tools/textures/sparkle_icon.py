"""Finishing pass for the slot machine's diamond symbol (after tools/blender/build_slot_machine.py --icons-only).

The rendered glass brilliant comes out pale and flat (AgX compresses the facet highlights), and at reel size
(~64 px) it reads like a grey pebble. This pass makes it read as a gem: stronger facet contrast, an icy blue tint,
and three four-point glints on the crown. Idempotent: a finished PNG carries the text chunk kw_sparkle=<version>.
    python tools/textures/sparkle_icon.py            (repo root)
"""
import os
import sys

import numpy as np
from PIL import Image, ImageDraw, ImageFilter, PngImagePlugin

VERSION = "1"
PATH = os.path.join("Assets", "_Game", "Resources", "Slots", "diamant.png")


def glint(size, length, width):
    """A soft four-point star (white), as an alpha mask."""
    img = Image.new("L", (size, size), 0)
    d = ImageDraw.Draw(img)
    c = size / 2
    d.polygon([(c, c - length), (c + width, c), (c, c + length), (c - width, c)], fill=255)
    d.polygon([(c - length * 0.7, c), (c, c - width), (c + length * 0.7, c), (c, c + width)], fill=255)
    img = img.filter(ImageFilter.GaussianBlur(0.8))
    core = Image.new("L", (size, size), 0)
    ImageDraw.Draw(core).ellipse([c - width * 1.3, c - width * 1.3, c + width * 1.3, c + width * 1.3], fill=255)
    core = core.filter(ImageFilter.GaussianBlur(width))
    return Image.fromarray(np.maximum(np.asarray(img), np.asarray(core)))


def main():
    root = sys.argv[1] if len(sys.argv) > 1 else "."
    path = os.path.join(root, PATH)
    im = Image.open(path)
    if im.info.get("kw_sparkle") == VERSION:
        print("already finished")
        return
    arr = np.asarray(im.convert("RGBA")).astype(np.float32) / 255.0
    rgb, a = arr[..., :3], arr[..., 3:4]
    lum = (rgb * np.array([0.2126, 0.7152, 0.0722])).sum(axis=2, keepdims=True)
    m = (lum * a).sum() / max(1e-6, a.sum())
    lum2 = np.clip(0.5 + (lum - m) * 2.6, 0, 1)                # facet contrast around the mean
    ice = np.array([0.42, 0.76, 1.0])                         # icy blue in the shadows, white in the lights
    rgb2 = lum2 * (ice + (1 - ice) * lum2) + 0.08
    rgb2 = np.clip(rgb2, 0, 1)
    out = Image.fromarray((np.concatenate([rgb2, a], axis=2) * 255 + 0.5).astype(np.uint8), "RGBA")
    # glints on the crown (positions relative to the visible bounds)
    ys, xs = np.nonzero(a[..., 0] > 0.5)
    x0, x1, y0, y1 = xs.min(), xs.max(), ys.min(), ys.max()
    w, h = x1 - x0, y1 - y0
    for fx, fy, s in ((0.28, 0.12, 1.0), (0.70, 0.30, 0.7), (0.52, 0.86, 0.5)):
        g = glint(96, 40 * s, 3.2 * s)
        white = Image.new("RGBA", g.size, (255, 255, 255, 0))
        white.putalpha(g)
        out.alpha_composite(white, (int(x0 + fx * w - 48), int(y0 + fy * h - 48)))
    meta = PngImagePlugin.PngInfo()
    meta.add_text("kw_sparkle", VERSION)
    out.save(path, pnginfo=meta)
    print("finished", path)


if __name__ == "__main__":
    main()
