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


def tile_noise(w, h, cell, seed, blur=2):
    """Soft value noise that tiles in both directions (grid wrapped 3x3, middle cropped)."""
    rng = np.random.default_rng(seed)
    g = rng.random((max(2, h // cell), max(2, w // cell)))
    big = Image.fromarray((np.tile(g, (3, 3)) * 255).astype("uint8")).resize((w * 3, h * 3), Image.BICUBIC)
    big = big.filter(ImageFilter.GaussianBlur(blur))
    return np.asarray(big.crop((w, h, 2 * w, 2 * h)), dtype=np.float32) / 255.0


def tracks():
    """Tyre tracks of a wheel loader, top view, tileable along v: two 0.6 m tread bands 2.8 m apart (512 px = 2.8 m).
    Dark, damp, compacted sand with V-shaped lugs; alpha-blended (soft) by its material."""
    w, h = 512, 1024
    a = np.zeros((h, w), np.float32)
    lug = Image.new("L", (w, h), 0)
    d = ImageDraw.Draw(lug)
    for cx in (85, 427):
        a[:, cx - 55:cx + 55] = 0.5
        for y in range(0, h + 46, 46):        # chevron lugs every 0.25 m
            d.polygon([(cx - 52, y), (cx - 6, y - 16), (cx - 6, y - 4), (cx - 52, y + 12)], fill=255)
            d.polygon([(cx + 52, y), (cx + 6, y - 16), (cx + 6, y - 4), (cx + 52, y + 12)], fill=255)
    a += np.asarray(lug.filter(ImageFilter.GaussianBlur(1.5)), np.float32) / 255 * 0.42
    # band edges soft, track fades in and out along its length (dust over older parts), grain
    a = np.asarray(Image.fromarray((a * 255).astype("uint8")).filter(ImageFilter.GaussianBlur(2.5)), np.float32) / 255
    a *= 0.62 + 0.55 * tile_noise(w, h, 128, 11, 6)
    a *= 0.75 + 0.35 * tile_noise(w, h, 6, 12, 0.6)
    a = np.clip(a, 0, 0.9)
    img = Image.new("RGBA", (w, h), (50, 40, 31, 0))
    img.putalpha(Image.fromarray((a * 255).astype("uint8")))
    img.save(os.path.join(OUT, "T_Decal_tracks.png"))


def line():
    """Sprayed yellow floor line, tileable along v (64 px = 0.15 m, 512 px = 1.2 m): ragged edges, flaked, dusty."""
    w, h = 64, 512
    edge = tile_noise(w, h, 8, 21, 1)
    x = np.abs(np.arange(w) - (w - 1) / 2)[None, :] / (w / 2)
    m = (x < 0.78 + (edge - 0.5) * 0.25).astype(np.float32)
    flakes = tile_noise(w, h, 10, 22, 1.2)
    m *= (flakes < np.percentile(flakes, 88)).astype(np.float32)
    m *= 0.75 + 0.25 * tile_noise(w, h, 4, 23, 0.5)
    img = Image.new("RGBA", (w, h), (236, 182, 30, 0))
    img.putalpha(Image.fromarray((np.clip(m, 0, 1) * 255).astype("uint8")).filter(ImageFilter.GaussianBlur(0.7)))
    img.save(os.path.join(OUT, "T_Decal_line.png"))


def road():
    """Compacted gravel road, top view, tileable along v (512 px = 8 m wide, 1024 px = 16 m): darker packed centre,
    two worn wheel lanes, soft ragged edges. Alpha-blended over the sand like the tyre tracks."""
    w, h = 512, 1024
    x = np.abs(np.arange(w) - (w - 1) / 2)[None, :] / (w / 2)
    edge = 0.86 + (tile_noise(w, h, 64, 31, 4) - 0.5) * 0.18
    a = np.clip((edge - x) / 0.14, 0, 1) * 0.5
    lanes = np.exp(-((x - 0.36) / 0.09) ** 2) * 0.22
    a = a + lanes * (a > 0)
    a *= 0.7 + 0.45 * tile_noise(w, h, 96, 32, 6)
    a *= 0.8 + 0.3 * tile_noise(w, h, 5, 33, 0.5)
    a = np.clip(a, 0, 0.85)
    img = Image.new("RGBA", (w, h), (92, 80, 66, 0))
    img.putalpha(Image.fromarray((a * 255).astype("uint8")))
    img.save(os.path.join(OUT, "T_Decal_road.png"))


def banners():
    """Hanging cloth banners over the yard, atlas of 4 cells (512 x 1376 = 2.6 x 7 m): KIES, SAND, SPLITT, KW 1987.
    Printed cloth: solid colours, soft vertical folds, a hem band with grommets on top, V-notch at the bottom."""
    cw, h = 512, 1376
    petrol, yellow, dark, white = (16, 92, 108), (250, 192, 24), (10, 40, 48), (244, 240, 230)
    specs = [("KIES", petrol, white, yellow), ("SAND", yellow, dark, petrol), ("SPLITT", petrol, white, yellow), ("KW", yellow, dark, petrol)]
    img = Image.new("RGBA", (cw * 4, h), (0, 0, 0, 0))
    for i, (word, bg, fg, hem) in enumerate(specs):
        cell = Image.new("RGBA", (cw, h), bg + (255,))
        d = ImageDraw.Draw(cell)
        d.rectangle([0, 0, cw, 110], fill=hem + (255,))
        for gx in (60, cw // 2, cw - 60):
            d.ellipse([gx - 16, 40, gx + 16, 72], fill=(60, 60, 60, 255), outline=(200, 200, 200, 255), width=5)
        d.rectangle([0, h - 230, cw, h - 200], fill=hem + (255,))
        if word == "KW":
            f = ImageFont.truetype(FONT, 330)
            for k, ch in enumerate("KW"):
                bb = d.textbbox((0, 0), ch, font=f)
                d.text(((cw - (bb[2] - bb[0])) // 2 - bb[0], 190 + k * 360 - bb[1]), ch, font=f, fill=fg + (255,))
            fs = ImageFont.truetype(FONT, 104)
            bb = d.textbbox((0, 0), "1987", font=fs)
            d.text(((cw - (bb[2] - bb[0])) // 2 - bb[0], 960 - bb[1]), "1987", font=fs, fill=fg + (255,))
        else:
            n = len(word)
            size = 250 if n <= 4 else 168
            step = (h - 230 - 150 - 60) / n
            f = ImageFont.truetype(FONT, size)
            for k, ch in enumerate(word):
                bb = d.textbbox((0, 0), ch, font=f)
                cy = 150 + step * (k + 0.5)
                d.text(((cw - (bb[2] - bb[0])) // 2 - bb[0], cy - (bb[1] + bb[3]) / 2), ch, font=f, fill=fg + (255,))
        # V-notch at the bottom (swallowtail)
        a = Image.new("L", (cw, h), 255)
        ImageDraw.Draw(a).polygon([(0, h), (cw // 2, h - 150), (cw, h), (cw, h + 1), (0, h + 1)], fill=0)
        # cloth folds + fine weave noise
        x = np.arange(cw, dtype=np.float32)
        fold = 1.0 + 0.07 * np.sin(x / cw * np.pi * 5.0 + i) + 0.03 * np.sin(x / cw * np.pi * 13.0 + 2 * i)
        rgb = np.asarray(cell.convert("RGB"), np.float32) * fold[None, :, None]
        rgb *= 0.96 + 0.08 * np.random.default_rng(40 + i).random((h, cw, 1)).astype(np.float32)
        out = Image.fromarray(np.clip(rgb, 0, 255).astype("uint8"))
        out.putalpha(a)
        img.paste(out, (i * cw, 0))
    img.save(os.path.join(OUT, "T_Decal_banners.png"))


if __name__ == "__main__":
    wordmark()
    zones()
    chevrons()
    tracks()
    line()
    road()
    banners()
    print("ok", OUT)
