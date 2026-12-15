"""Cuts the turning wheel out of the painted region 4 Pinwheel Gust piece (free, no image generation; owner 2026-12-01: the wheel really rotates).

    set PYTHONPATH=E:/pylibs
    python Tools/art_pipeline/bake_pinwheel_wheel.py

Reads the untouched whole pinwheel (frame A, tiles/pinwheelgust_widths/reg004_pinwheelgust_framea_w<2,3,4>.png) and writes
  - reg004_pinwheelgust_frameb_w<w>.png: the same platform WITHOUT the wheel, its candy stick continued up to the hub (pose 1, shown while the wheel is a sprite of its own), and the
    matching platform_set.json entries (metrics of frame A);
  - Assets/Resources/Art/Fc6/r4/pinwheel_wheel.png: the wheel alone on a square canvas centred on its hub (so it turns about the hub);
  - prints the hub position per width (pixels right of the piece centre, pixels above the walking surface) for SpecialPlatformFx.PinwheelHubPx.
Pixels are only copied and cleared, never scaled. Run again after bake_region4_new_platforms.py (which overwrites frame B). Then rebuild the art catalog in Unity.
"""
import json
import os
import sys

sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), ".."))
import toolpaths  # noqa: E402  (ROOT, pylibs, region registry: one place for every script)
toolpaths.use_pylibs()
import numpy as np  # noqa: E402
from PIL import Image, ImageDraw  # noqa: E402
from scipy import ndimage as ndi  # noqa: E402

ROOT = toolpaths.ROOT
SRC = os.path.join(toolpaths.region_tiles_dir(4), "pinwheelgust_widths")
WHEEL = os.path.join(ROOT, "Assets", "Resources", "Art", "Fc6", "r4", "pinwheel_wheel.png")
WIDTHS = (2, 3, 4)

# geometry in the pixels of the 2 u piece (the pinwheel is the same painting at every width, only shifted sideways)
HUB = (165.5, 92.5)
WHEEL_BOTTOM = 172           # no blade reaches below this row
# the visible candy stick between the two lower blades: everything inside stays with the platform
STICK = [(159.0, 147.5), (178.0, 133.2), (179.0, 136.2), (182.3, 142.5), (182.3, 175.0), (159.0, 175.0)]
STICK_X = (159, 183)         # columns of the stick including its outline
SAMPLE = (150, 196)          # rows of the plain visible stick used to continue it upward


def rgba(path):
    return np.array(Image.open(path).convert("RGBA"))


def offset_of(base, other):
    """Horizontal shift of the wheel in `other` against the 2 u piece (best alpha + colour match of the wheel box)."""
    x0, y0, x1, y1 = 82, 6, 252, 130
    tpl = base[y0:y1, x0:x1].astype(np.int32)
    best = None
    for dx in range(-x0, other.shape[1] - x1 + 1):
        diff = np.abs(other[y0:y1, x0 + dx:x1 + dx].astype(np.int32) - tpl).mean()
        if best is None or diff < best[0]:
            best = (diff, dx)
    return best[1], best[0]


def wheel_mask(img, dx):
    h, w = img.shape[:2]
    stick = Image.new("L", (w * 4, h * 4), 0)
    ImageDraw.Draw(stick).polygon([((x + dx) * 4, y * 4) for x, y in STICK], fill=255)
    stick = np.array(stick.resize((w, h), Image.BOX)) >= 128
    m = (img[:, :, 3] > 0) & ~stick
    m[WHEEL_BOTTOM:] = False
    lab, n = ndi.label(m, structure=np.ones((3, 3)))
    if n > 1:   # only the wheel itself (the biggest part)
        sizes = ndi.sum(m, lab, range(1, n + 1))
        m = lab == 1 + int(np.argmax(sizes))
    return m


def stripe_period(img, dx):
    col = img[SAMPLE[0]:SAMPLE[1] + 4, STICK_X[0] + dx + 5:STICK_X[1] + dx - 5, :3].astype(np.float32).mean(axis=1)
    scores = [(np.abs(col[p:] - col[:-p]).mean(), p) for p in range(10, 34)]
    return min(scores)[1]


def main():
    base2 = rgba(os.path.join(SRC, "reg004_pinwheelgust_framea_w2.png"))
    meta_path = os.path.join(SRC, "platform_set.json")
    with open(meta_path, encoding="utf-8") as fh:
        meta = json.load(fh)
    entries = {(int(p["width"]), p["pose"]): p for p in meta["pieces"]}
    wheel_done = False
    for width in WIDTHS:
        img = rgba(os.path.join(SRC, "reg004_pinwheelgust_framea_w%d.png" % width))
        dx, err = offset_of(base2, img)
        mask = wheel_mask(img, dx)
        hx, hy = HUB[0] + dx, HUB[1]
        surface = entries[(width, "framea")]["surfaceY"]
        print("w%d: hub %.1f px right of centre, %.1f px above the surface (shift %d, match %.2f)" % (width, hx - img.shape[1] / 2.0, surface - hy, dx, err))
        if not wheel_done:
            ys, xs = np.nonzero(mask)
            radius = int(np.ceil(np.sqrt(((xs + 0.5 - hx) ** 2 + (ys + 0.5 - hy) ** 2).max()))) + 2
            size = radius * 2
            canvas = np.zeros((size, size, 4), np.uint8)
            ox, oy = int(round(hx - radius)), int(round(hy - radius))
            for y, x in zip(ys, xs):
                canvas[y - oy, x - ox] = img[y, x]
            os.makedirs(os.path.dirname(WHEEL), exist_ok=True)
            Image.fromarray(canvas).save(WHEEL)
            print("wheel %d x %d px -> %s" % (size, size, os.path.relpath(WHEEL, ROOT)))
            wheel_done = True
        base = img.copy()
        grow = ndi.binary_dilation(mask, iterations=1)
        grow[WHEEL_BOTTOM:] = False
        stick_cols = slice(STICK_X[0] + dx, STICK_X[1] + dx)
        keep_stick = np.zeros(mask.shape, bool)
        keep_stick[150:, stick_cols] = True
        base[grow & ~keep_stick] = 0
        # continue the stick from the visible part up to the hub: whole stripe periods, copied
        period = stripe_period(img, dx)
        for y in range(SAMPLE[0] - 1, int(hy) - 1, -1):
            src = y
            while src < SAMPLE[0]:
                src += period
            base[y, stick_cols] = img[src, stick_cols]
        base[:int(hy), stick_cols] = 0
        Image.fromarray(base).save(os.path.join(SRC, "reg004_pinwheelgust_frameb_w%d.png" % width))
        a, b = entries[(width, "framea")], entries[(width, "frameb")]
        for key in ("w", "h", "bodyLeft", "bodyRight", "surfaceY", "bodyBottom"):
            b[key] = a[key]
    with open(meta_path, "w", encoding="utf-8", newline="\n") as fh:
        json.dump(meta, fh, indent=2)
        fh.write("\n")


if __name__ == "__main__":
    import bake_guard
    bake_guard.require_ack(__file__)
    main()
