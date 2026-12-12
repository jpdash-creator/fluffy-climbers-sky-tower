"""Subscription icons (512x512, no added text): the VIP ticket, plus the plan's chest where it has one."""
from pathlib import Path
from PIL import Image, ImageDraw

ROOT = Path(__file__).resolve().parents[2]
ART = ROOT / "Assets/Resources/Art"
OUT = Path(__file__).resolve().parent / "subs"
SIZE = 512

def load(rel, side):
    art = Image.open(ART / rel).convert("RGBA")
    art = art.crop(art.getbbox())
    scale = side / max(art.size)                  # same factor on both axes
    return art.resize((round(art.width * scale), round(art.height * scale)), Image.LANCZOS)

def make(name, ticket, chest, top, bottom):
    img = Image.new("RGB", (SIZE, SIZE))
    draw = ImageDraw.Draw(img)
    for y in range(SIZE):
        t = y / (SIZE - 1)
        draw.line([(0, y), (SIZE, y)], fill=tuple(round(a + (b - a) * t) for a, b in zip(top, bottom)))
    img = img.convert("RGBA")
    t_img = load(ticket, int(SIZE * (0.72 if chest else 0.84)))
    pos = (24, 36) if chest else ((SIZE - t_img.width) // 2, (SIZE - t_img.height) // 2)
    img.alpha_composite(t_img, pos)
    if chest:
        c = load(chest, int(SIZE * 0.55))
        img.alpha_composite(c, (SIZE - c.width - 24, SIZE - c.height - 28))
    OUT.mkdir(exist_ok=True)
    img.save(OUT / name)

make("weekly.png", "Ui/icon_ticket_weekly.png", None, (232, 250, 226), (170, 222, 160))
make("weekly_plus.png", "Ui/icon_ticket_weekly.png", "Chests/chest_iron.png", (224, 244, 252), (140, 200, 230))
make("monthly.png", "Ui/icon_ticket_monthly.png", None, (242, 232, 255), (200, 175, 245))
make("monthly_premium.png", "Ui/icon_ticket_monthly.png", "Chests/chest_golden.png", (255, 244, 214), (255, 200, 120))
