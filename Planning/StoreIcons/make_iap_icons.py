"""Play Console one-time product icons (512x512, no text) from the game's own art."""
from pathlib import Path
from PIL import Image, ImageDraw

ROOT = Path(__file__).resolve().parents[2]
UI = ROOT / "Assets/Resources/Art/Ui"
OUT = Path(__file__).resolve().parent / "iap"
SIZE = 512

def background(top, bottom):
    img = Image.new("RGB", (SIZE, SIZE))
    draw = ImageDraw.Draw(img)
    for y in range(SIZE):
        t = y / (SIZE - 1)
        draw.line([(0, y), (SIZE, y)], fill=tuple(round(a + (b - a) * t) for a, b in zip(top, bottom)))
    return img.convert("RGBA")

def make(source, name, top, bottom):
    art = Image.open(UI / source).convert("RGBA")
    print(source, art.size)
    art = art.crop(art.getbbox())
    scale = SIZE * 0.82 / max(art.size)          # same factor on both axes
    art = art.resize((round(art.width * scale), round(art.height * scale)), Image.LANCZOS)
    img = background(top, bottom)
    img.alpha_composite(art, ((SIZE - art.width) // 2, (SIZE - art.height) // 2))
    img.save(OUT / name)

for gems in (50, 100, 200, 500, 1000, 2000, 5000, 10000, 15000):
    make(f"gem_pile_{gems}.png", f"gems_{gems}.png", (223, 244, 255), (150, 205, 245))
make("icon_no_ads.png", "remove_ads.png", (255, 244, 214), (255, 205, 140))
