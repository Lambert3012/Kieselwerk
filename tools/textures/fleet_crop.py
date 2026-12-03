"""Fits the fleet portraits (AgentScripts/FleetPortraits.cs -> Assets/_Game/Resources/Fleet/*.png) into their card
frame: crop to the visible pixels, scale to fill 640 x 400 with a small margin, keep transparency, add a soft
contact shadow under the machine.

    python tools/textures/fleet_crop.py
"""
import glob, os
from PIL import Image, ImageFilter

ROOT = os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
W, H, PAD = 640, 400, 0.06

for f in glob.glob(os.path.join(ROOT, "Assets", "_Game", "Resources", "Fleet", "*.png")):
    im = Image.open(f).convert("RGBA")
    bb = im.getchannel("A").point(lambda a: 255 if a > 8 else 0).getbbox()
    if not bb:
        continue
    im = im.crop(bb)
    s = min(W * (1 - 2 * PAD) / im.width, H * (1 - 2 * PAD) / im.height)
    im = im.resize((max(1, round(im.width * s)), max(1, round(im.height * s))), Image.LANCZOS)
    out = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    x, y = (W - im.width) // 2, H - round(H * PAD) - im.height
    # contact shadow: the silhouette squashed flat at the bottom, blurred
    sh = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    a = im.getchannel("A").resize((im.width, max(1, im.height // 6)))
    blob = Image.new("RGBA", a.size, (0, 0, 0, 120))
    blob.putalpha(a.point(lambda v: v * 120 // 255))
    sh.alpha_composite(blob, (x, y + im.height - a.height // 2 - 2))
    out.alpha_composite(sh.filter(ImageFilter.GaussianBlur(10)))
    out.alpha_composite(im, (x, y))
    out.save(f)
print("ok")
