"""Renders the FPSMonitor logo (docs/logo.svg design) to icon.ico and logo.png.

Design on a 16-unit grid so it stays crisp at 16 px: a dark tile holding a
miniature of the overlay - three rows, each a coloured label and a light value bar.
Run: python docs/make_logo.py
"""
from pathlib import Path
from PIL import Image, ImageDraw

TILE = "#1B1F26"
VALUE = "#ECEFF3"
ROWS = [  # (label colour, value bar right edge) in grid units
    ("#8BD448", 13),  # GPU
    ("#4FC3F7", 11),  # CPU
    ("#FFD54F", 12),  # FPS
]

def render(size: int) -> Image.Image:
    ss = 8  # supersample, then downscale for clean anti-aliasing
    u = size * ss / 16
    img = Image.new("RGBA", (size * ss, size * ss), (0, 0, 0, 0))
    d = ImageDraw.Draw(img)
    d.rounded_rectangle([0, 0, size * ss - 1, size * ss - 1], radius=3.5 * u, fill=TILE)
    for i, (label, right) in enumerate(ROWS):
        top, bottom = (3 + 4 * i) * u, (5 + 4 * i) * u
        d.rounded_rectangle([3 * u, top, 6 * u - 1, bottom - 1], radius=0.5 * u, fill=label)
        d.rounded_rectangle([7 * u, top, right * u - 1, bottom - 1], radius=0.5 * u, fill=VALUE)
    return img.resize((size, size), Image.LANCZOS)

root = Path(__file__).resolve().parent.parent
sizes = [16, 20, 24, 32, 40, 48, 64, 128, 256]
images = [render(s) for s in sizes]
images[-1].save(root / "src/FPSMonitor/Assets/icon.ico", format="ICO",
                sizes=[(s, s) for s in sizes], append_images=images[:-1])
render(512).save(root / "docs/logo.png")
render(128).save(root / "src/FPSMonitor/Assets/logo.png")  # header image in the settings window
print("ok")
