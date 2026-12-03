"""Painted hall graphics (design pass 03.12.): the KIESELWERK wordmark for the north gable and an atlas of zone
letters A-H for the long walls. Painted look: slightly worn edges, flaked spots, faint drips. Output is a
transparent PNG in Assets/_Game/Resources/Decals (decal materials are made by SliceBuilder).

    python tools/textures/hall_graphics.py
"""
import os, random
import numpy as np
from PIL import Image, ImageDraw, ImageFont, ImageFilter, ImageChops

ROOT = os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
OUT = os.path.join(ROOT, "Assets", "_Game", "Resources", "Decals")
FONT = os.path.join(ROOT, "Assets", "_Game", "UI", "Fonts", "ArchivoBlack-Regular.ttf")
random.seed(7)


def wear(mask, strength=1.0, seed=0):
    """Flaked paint: subtract blotchy noise from the mask, plus a few downward drips."""
    rnd = random.Random(seed)
    w, h = mask.size
    # flakes = the top few percent of a soft noise field (percentile, so the amount is predictable)
    rng = np.random.default_rng(seed)
    coarse = Image.fromarray((rng.random((max(4, h // 24), max(4, w // 24))) * 255).astype("uint8")).resize((w, h), Image.BICUBIC)
    c = np.asarray(coarse.filter(ImageFilter.GaussianBlur(3)), dtype=np.float32)
    flakes = (c > np.percentile(c, 100 - 4 * strength)).astype(np.uint8) * 255
    fine = (rng.random((h, w)) > 1 - 0.004 * strength).astype(np.uint8) * 255
    hole = Image.fromarray(np.maximum(flakes, fine)).filter(ImageFilter.GaussianBlur(0.8))
    m = ImageChops.subtract(mask, hole)
    d = ImageDraw.Draw(m)
    px = mask.load()
    for _ in range(int(40 * strength)):
        x = rnd.randrange(w)
        ys = [y for y in range(0, h, 4) if px[x, y] > 128]
        if not ys:
            continue
        y0 = max(ys)
        d.line([(x, y0), (x, y0 + rnd.randrange(8, int(h * 0.12) + 9))], fill=170, width=rnd.choice([1, 2, 2, 3]))
    return m.filter(ImageFilter.GaussianBlur(0.6))


def paint(mask, rgb):
    img = Image.new("RGBA", mask.size, rgb + (0,))
    img.putalpha(mask)
    return img


def wordmark():
    w, h = 4096, 900
    mask = Image.new("L", (w, h), 0)
    d = ImageDraw.Draw(mask)
    f = ImageFont.truetype(FONT, 560)
    text = "KIESELWERK"
    bb = d.textbbox((0, 0), text, font=f)
    tw = bb[2] - bb[0]
    x = (w - tw) // 2 - bb[0]
    d.text((x, 60 - bb[1]), text, font=f, fill=255)
    # underline bar with the slogan cut out of it
    bar_y = 60 + (bb[3] - bb[1]) + 70
    d.rectangle([(w - tw) // 2, bar_y, (w + tw) // 2, bar_y + 170], fill=255)
    fs = ImageFont.truetype(FONT, 120)
    s = "KIES  ·  SAND  ·  SPLITT  ·  SEIT 1987"
    sb = d.textbbox((0, 0), s, font=fs)
    d.text(((w - (sb[2] - sb[0])) // 2 - sb[0], bar_y + 85 - (sb[3] + sb[1]) // 2), s, font=fs, fill=0)
    m = wear(mask, 1.0, 1)
    img = paint(m, (246, 240, 228))
    img.save(os.path.join(OUT, "T_Decal_wordmark.png"))


def zones():
    cell = 512
    letters = "ABCDEFGH"
    w, h = cell * len(letters), cell
    mask = Image.new("L", (w, h), 0)
    d = ImageDraw.Draw(mask)
    f = ImageFont.truetype(FONT, 400)
    for i, ch in enumerate(letters):
        # white rounded square frame with the letter cut out (stencil look)
        x0, y0 = i * cell + 24, 24
        d.rounded_rectangle([x0, y0, x0 + cell - 48, y0 + cell - 48], radius=40, fill=255)
        bb = d.textbbox((0, 0), ch, font=f)
        cx = i * cell + cell // 2 - (bb[0] + bb[2]) // 2
        cy = cell // 2 - (bb[1] + bb[3]) // 2
        d.text((cx, cy), ch, font=f, fill=0)
    m = wear(mask, 0.7, 2)
    paint(m, (244, 238, 226)).save(os.path.join(OUT, "T_Decal_zones.png"))


def chevrons():
    """Yellow/black hazard band (tileable along x)."""
    w, h = 512, 128
    img = Image.new("RGBA", (w, h), (250, 190, 20, 255))
    d = ImageDraw.Draw(img)
    for x in range(-h, w + h, 128):
        d.polygon([(x, h), (x + 64, h), (x + 64 + h, 0), (x + h, 0)], fill=(22, 22, 22, 255))
    a = wear(Image.new("L", (w, h), 255), 0.5, 3)
    img.putalpha(a)
    img.save(os.path.join(OUT, "T_Decal_chevron.png"))


if __name__ == "__main__":
    wordmark()
    zones()
    chevrons()
    print("ok", OUT)
