"""Vertical share card: Momo (app icon art) on top, Play Store QR code below.

Needs Pillow and segno (pip install pillow segno). Run: python Planning/ShareCard/make_qr_card.py
"""
from pathlib import Path

import segno
from PIL import Image, ImageDraw, ImageFont

ROOT = Path(__file__).resolve().parents[2]
OUT = Path(__file__).resolve().parent
URL = "https://play.google.com/store/apps/details?id=com.jdlabs.fluffyclimbers"
W, H = 1200, 1800          # 4 x 6 inches at 300 dpi
RADIUS = 110
NAVY = (36, 24, 74)


def background(art_size, art_y):
    """The icon art on top, its own gradient colour carried down behind the QR code."""
    art = Image.open(ROOT / "Assets/Art/AppIcon/icon_ios_1024.png").convert("RGB")
    art = art.resize((art_size, art_size), Image.LANCZOS)   # uniform scale only
    x = (W - art_size) // 2
    # one row of the art's bottom edge, averaged to a flat colour for the lower part
    bottom = art.crop((0, art_size - 4, art_size, art_size)).resize((1, 1), Image.BOX).getpixel((0, 0))
    card = Image.new("RGB", (W, H), bottom)
    fade = 100
    mask = Image.new("L", art.size, 255)
    draw = ImageDraw.Draw(mask)
    for i in range(fade):
        draw.line([(0, art_size - fade + i), (art_size, art_size - fade + i)], fill=round(255 * (1 - (i + 1) / fade)))
    card.paste(art, (x, art_y), mask)
    return card


def qr_panel(size):
    """White rounded square with the QR code, crisp whole-pixel modules and a 4 module quiet zone."""
    qr = segno.make(URL, error="q", micro=False)
    matrix = [[bool(v) for v in row] for row in qr.matrix]
    n = len(matrix)
    module = size // (n + 8)
    panel = Image.new("RGBA", (size, size), (0, 0, 0, 0))
    draw = ImageDraw.Draw(panel)
    draw.rounded_rectangle([0, 0, size - 1, size - 1], radius=48, fill=(255, 255, 255, 255))
    start = (size - module * n) // 2
    for r, row in enumerate(matrix):
        for c, on in enumerate(row):
            if on:
                px, py = start + c * module, start + r * module
                draw.rectangle([px, py, px + module - 1, py + module - 1], fill=NAVY + (255,))
    return panel


def rounded(card):
    scale = 4
    mask = Image.new("L", (W * scale, H * scale), 0)
    draw = ImageDraw.Draw(mask)
    draw.rounded_rectangle([0, 0, W * scale - 1, H * scale - 1], radius=RADIUS * scale, fill=255)
    border = Image.new("RGBA", mask.size, (0, 0, 0, 0))
    ImageDraw.Draw(border).rounded_rectangle(
        [18 * scale, 18 * scale, (W - 18) * scale, (H - 18) * scale],
        radius=(RADIUS - 18) * scale, outline=(255, 255, 255, 235), width=12 * scale)
    out = card.convert("RGBA")
    out.alpha_composite(border.resize((W, H), Image.LANCZOS))
    out.putalpha(mask.resize((W, H), Image.LANCZOS))
    return out


def build(name, titled):
    if titled:
        card = background(W, -60)
        draw = ImageDraw.Draw(card)
        font = ImageFont.truetype(str(ROOT / "Assets/Resources/Fonts/LilitaOne-Regular.ttf"), 112)
        draw.text((W // 2, 1112), "Fluffy Climbers", font=font, fill="white", anchor="mm",
                  stroke_width=8, stroke_fill=NAVY)
        size, y = 540, 1190
    else:
        card = background(W, 0)
        size, y = 570, 1155
    panel = qr_panel(size)
    card.paste(panel, ((W - size) // 2, y), panel)
    rounded(card).save(OUT / name, dpi=(300, 300))


if __name__ == "__main__":
    build("fluffy_climbers_card.png", titled=False)
    build("fluffy_climbers_card_titled.png", titled=True)
