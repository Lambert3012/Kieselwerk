"""Input glyphs for the HUD prompt key cap (mouse buttons, gamepad buttons, d-pad).

Same shapes and colours as the Figma board "Eingabe-Symbole (HUD-Prompts)" in the art direction file
(components input/*). Rendered to transparent PNGs with headless Chrome, so no Figma export is needed:

    python tools/ui/build_input_glyphs.py            -> Assets/_Game/Resources/UI/Input/<name>.png (128 px)
"""
import os
import subprocess
import sys
import tempfile

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
OUT = os.path.join(ROOT, "Assets", "_Game", "Resources", "UI", "Input")
FONT = os.path.join(ROOT, "Assets", "_Game", "UI", "Fonts", "ArchivoBlack-Regular.ttf").replace("\\", "/")
CHROME = next(p for p in (r"C:\Program Files\Google\Chrome\Application\chrome.exe",
                          r"C:\Program Files (x86)\Microsoft\Edge\Application\msedge.exe") if os.path.exists(p))
PX = 128
CREAM, EDGE, INK, GOLD = "#F6F3EC", "#8C8575", "#15161B", "#FFD24D"


def mouse(side):
    body = "M22 30 Q22 8 44 8 Q66 8 66 30 V60 Q66 82 44 82 Q22 82 22 60 Z"
    btn = "M44 9 V38 H23 V30 Q23 9 44 9 Z" if side == "L" else "M44 9 V38 H65 V30 Q65 9 44 9 Z"
    return (f'<path d="{body}" transform="translate(0 4)" fill="{EDGE}"/>'
            f'<path d="{body}" fill="{CREAM}" stroke="{INK}" stroke-opacity="0.25" stroke-width="1.5"/>'
            f'<path d="{btn}" fill="{GOLD}"/>'
            f'<path d="M44 9 V38 M23 38 H65" stroke="{INK}" stroke-opacity="0.55" stroke-width="2.5" stroke-linecap="round"/>'
            f'<rect x="41" y="17" width="6" height="12" rx="3" fill="{INK}" fill-opacity="0.65"/>')


def disc():
    return (f'<circle cx="44" cy="47" r="36" fill="{EDGE}"/>'
            f'<circle cx="44" cy="42" r="36" fill="{CREAM}" stroke="{INK}" stroke-opacity="0.2" stroke-width="1.5"/>')


def bumper():
    p = "M10 34 Q10 22 22 20 L66 20 Q78 22 78 34 V58 Q78 66 70 66 H18 Q10 66 10 58 Z"
    return (f'<path d="{p}" transform="translate(0 5)" fill="{EDGE}"/>'
            f'<path d="{p}" fill="{CREAM}" stroke="{INK}" stroke-opacity="0.2" stroke-width="1.5"/>')


def trigger():
    p = "M18 22 Q18 8 44 8 Q70 8 70 22 V68 Q70 78 60 78 H28 Q18 78 18 68 Z"
    return (f'<path d="{p}" transform="translate(0 5)" fill="{EDGE}"/>'
            f'<path d="{p}" fill="{CREAM}" stroke="{INK}" stroke-opacity="0.2" stroke-width="1.5"/>')


def dpad(rot=0):
    """D-pad with one arm highlighted: rot 0 = up, 90 = right, 180 = down, 270 = left."""
    p = "M32 8 H56 V32 H80 V56 H56 V80 H32 V56 H8 V32 H32 Z"
    arm = (f'<g transform="rotate({rot} 44 44)"><path d="M33 9 H55 V32 H33 Z" fill="{GOLD}"/>'
           f'<path d="M44 14 L52 26 H36 Z" fill="{INK}"/></g>')
    return (f'<path d="{p}" transform="translate(0 4)" fill="{EDGE}"/>'
            f'<path d="{p}" fill="{CREAM}" stroke="{INK}" stroke-opacity="0.25" stroke-width="1.5" stroke-linejoin="round"/>'
            + arm + f'<circle cx="44" cy="44" r="5" fill="{INK}" fill-opacity="0.25"/>')


def view_button():
    """Xbox View / Select: small pill with two overlapping windows."""
    return (disc() + f'<rect x="30" y="30" width="20" height="15" rx="3" stroke="{INK}" stroke-width="4" fill="none"/>'
            f'<rect x="38" y="38" width="20" height="15" rx="3" fill="{CREAM}" stroke="{INK}" stroke-width="4"/>')


def label(text, color, size, y):
    return (f'<text x="44" y="{y}" text-anchor="middle" dominant-baseline="central" font-family="AB" '
            f'font-size="{size}" fill="{color}">{text}</text>')


GLYPHS = {
    "mouse-left": mouse("L"), "mouse-right": mouse("R"),
    "pad-a": disc() + label("A", "#2FA84F", 38, 43), "pad-b": disc() + label("B", "#D8432F", 38, 43),
    "pad-x": disc() + label("X", "#2F6FD8", 38, 43), "pad-y": disc() + label("Y", "#D9A21B", 38, 43),
    "pad-rt": trigger() + label("RT", INK, 26, 44), "pad-lt": trigger() + label("LT", INK, 26, 44),
    "pad-rb": bumper() + label("RB", INK, 26, 43), "pad-lb": bumper() + label("LB", INK, 26, 43),
    "dpad-up": dpad(0), "dpad-right": dpad(90), "dpad-down": dpad(180), "dpad-left": dpad(270),
    "pad-view": view_button(),
}


def main():
    os.makedirs(OUT, exist_ok=True)
    tmp = tempfile.mkdtemp(prefix="kw_glyphs_")
    for name, body in GLYPHS.items():
        html = os.path.join(tmp, name + ".html")
        with open(html, "w", encoding="utf-8") as f:
            f.write(f"""<!doctype html><html><head><style>
@font-face {{ font-family: AB; src: url("file:///{FONT}"); }}
html, body {{ margin: 0; background: transparent; overflow: hidden; }}
</style></head><body><svg width="{PX}" height="{PX}" viewBox="0 0 88 88" xmlns="http://www.w3.org/2000/svg">{body}</svg></body></html>""")
        png = os.path.join(OUT, name + ".png")
        subprocess.run([CHROME, "--headless=new", "--disable-gpu", "--hide-scrollbars", "--force-device-scale-factor=1",
                        "--default-background-color=00000000", f"--window-size={PX},{PX}", "--virtual-time-budget=1500",
                        f"--screenshot={png}", "file:///" + html.replace("\\", "/")],
                       check=True, capture_output=True)
        print("wrote", os.path.relpath(png, ROOT))


if __name__ == "__main__":
    sys.exit(main())
