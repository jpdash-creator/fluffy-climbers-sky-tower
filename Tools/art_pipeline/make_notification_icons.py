"""Builds the notification icons (androidlib drawables) from existing art. Run from the repo root."""
from pathlib import Path
from PIL import Image

LIB = Path("Assets/Plugins/Android/FluffyNotifications.androidlib")


def square(src, size, pad):
    im = Image.open(src).convert("RGBA")
    im = im.crop(im.getchannel("A").getbbox())
    inner = size - 2 * pad
    k = inner / max(im.size)
    im = im.resize((max(1, round(im.width * k)), max(1, round(im.height * k))), Image.LANCZOS)
    out = Image.new("RGBA", (size, size), (0, 0, 0, 0))
    out.alpha_composite(im, ((size - im.width) // 2, (size - im.height) // 2))
    return out


def save(img, folder, name):
    d = LIB / "res" / folder
    d.mkdir(parents=True, exist_ok=True)
    img.save(d / (name + ".png"), optimize=True)


# small icon: white silhouette, only the alpha counts
for folder, size in (("drawable-mdpi", 24), ("drawable-hdpi", 36), ("drawable-xhdpi", 48), ("drawable-xxhdpi", 72), ("drawable-xxxhdpi", 96)):
    a = square("Assets/Art/AppIcon/icon_adaptive_monochrome.png", size, max(1, size // 24)).getchannel("A")
    white = Image.new("RGBA", (size, size), (255, 255, 255, 255))
    white.putalpha(a)
    save(white, folder, "ic_fluffy_small")

for name, art in (("momo", "icon_heroes"), ("bundle", "lb_icon_gift"), ("vip", "icon_crown"), ("power", "icon_bolt"), ("tasks", "icon_daily")):
    save(square("Assets/Resources/Art/Ui/%s.png" % art, 192, 12), "drawable-xxhdpi", "ic_fluffy_" + name)
