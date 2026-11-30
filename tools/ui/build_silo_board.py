"""Silo display board background (plan 16 step 1.7): dark steel plate with labels for two LED rows.

The digits themselves are 7-segment quads drawn by KW.Presentation.World.SiloBoard on top of the dark windows.
Rendered with headless Chrome (same pipeline as build_input_glyphs.py):

    python tools/ui/build_silo_board.py   -> Assets/_Game/Resources/UI/SiloBoard.png (1024 x 512)
"""
import os
import subprocess
import tempfile

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
OUT = os.path.join(ROOT, "Assets", "_Game", "Resources", "UI", "SiloBoard.png")
FONT = os.path.join(ROOT, "Assets", "_Game", "UI", "Fonts", "ArchivoBlack-Regular.ttf").replace("\\", "/")
FONT2 = os.path.join(ROOT, "Assets", "_Game", "UI", "Fonts", "Archivo.ttf").replace("\\", "/")
CHROME = next(p for p in (r"C:\Program Files\Google\Chrome\Application\chrome.exe",
                          r"C:\Program Files (x86)\Microsoft\Edge\Application\msedge.exe") if os.path.exists(p))

# windows for the LED digits (fractions of the board; SiloBoard.cs uses the same numbers)
ROWS = [("EURO / MIN", "€ per minute", 0.40), ("STEINE / MIN", "stones per minute", 0.74)]

HTML = f"""<!doctype html><html><head><style>
@font-face {{ font-family: AB; src: url("file:///{FONT}"); }}
@font-face {{ font-family: AR; src: url("file:///{FONT2}"); }}
html, body {{ margin: 0; width: 1024px; height: 512px; overflow: hidden; background: transparent; }}
.plate {{ position: absolute; inset: 8px; border-radius: 26px;
  background: linear-gradient(180deg, #3a3d42 0%, #2a2c30 55%, #222428 100%);
  box-shadow: inset 0 0 0 6px #4a4d53, inset 0 0 0 10px #1b1c1f, inset 0 12px 30px rgba(255,255,255,0.08); }}
.stripe {{ position: absolute; left: 8px; right: 8px; top: 8px; height: 54px; border-radius: 26px 26px 0 0;
  background: repeating-linear-gradient(-45deg, #f2b600 0 26px, #17181b 26px 52px); opacity: 0.95; }}
.title {{ position: absolute; left: 0; right: 0; top: 70px; text-align: center; font: 40px AB; color: #f6f3ec; letter-spacing: 6px; }}
.row {{ position: absolute; left: 46px; right: 46px; height: 120px; }}
.label {{ position: absolute; left: 0; top: 0; width: 330px; font: 34px AB; color: #ffd24d; letter-spacing: 2px; line-height: 120px; }}
.win {{ position: absolute; right: 0; top: 0; width: 560px; height: 120px; border-radius: 12px; background: #0c0d0f;
  box-shadow: inset 0 0 0 4px #000, inset 0 6px 16px rgba(0,0,0,0.8); }}
.bolt {{ position: absolute; width: 22px; height: 22px; border-radius: 50%; background: radial-gradient(circle at 35% 35%, #9aa0a8, #44474d 70%); }}
</style></head><body>
<div class="plate"></div><div class="stripe"></div>
<div class="title">KIESWERK · SILO</div>
{''.join(f'<div class="row" style="top:{int(y * 512 - 60)}px"><div class="label">{a}</div><div class="win"></div></div>' for a, _, y in ROWS)}
<div class="bolt" style="left:26px;top:76px"></div><div class="bolt" style="right:26px;top:76px"></div>
<div class="bolt" style="left:26px;bottom:26px"></div><div class="bolt" style="right:26px;bottom:26px"></div>
</body></html>"""


def main():
    os.makedirs(os.path.dirname(OUT), exist_ok=True)
    html = os.path.join(tempfile.mkdtemp(prefix="kw_board_"), "board.html")
    with open(html, "w", encoding="utf-8") as f:
        f.write(HTML)
    subprocess.run([CHROME, "--headless=new", "--disable-gpu", "--hide-scrollbars", "--force-device-scale-factor=1",
                    "--default-background-color=00000000", "--window-size=1024,512", "--virtual-time-budget=1500",
                    f"--screenshot={OUT}", "file:///" + html.replace("\\", "/")], check=True, capture_output=True)
    print("wrote", os.path.relpath(OUT, ROOT))


if __name__ == "__main__":
    main()
