"""Rebuilds the 3 u and 4 u Clam Shell Pad pieces (open, shut) from the 2 u pieces: same height, surface and slab, only longer (owner 2026-12-02).

    python Tools/art_pipeline/patch_clam_widths.py [outdir]      (default: the shipped folder)

No scaling of the whole piece. Flat middle columns on both sides of the centre (pearl / seam) are repeated, then whole scallop lobes (uniformly scaled
copies, within a few percent) are laid along the top and bottom edges, and the shut dome gets extra copies of its own rib. Touches only the four
w3 / w4 PNGs and their entries in platform_set.json. Do not re-run bake_region3_new_platforms.py for clamshellpad: it would restore the tall pieces.
"""
import json
import os
import sys

sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), ".."))
import toolpaths  # noqa: E402  (ROOT, pylibs, region registry: one place for every script)
toolpaths.use_pylibs()
import numpy as np
from PIL import Image, ImageDraw, ImageFilter

ROOT = toolpaths.ROOT
SRC = os.path.join(toolpaths.region_tiles_dir(3), "clamshellpad_widths")
PPU = toolpaths.PLATFORM_PPU

# columns / rows of the 2 u pieces
# flat = the two columns that are repeated; bands = scallop edges: lobe = source columns groove to groove, span = columns it replaces, rows, feather side
POSES = {
    "open": dict(flat=(142, 218), bands=[
        dict(lobe=(130, 222), span=(130, 222), rows=(0, 36), soft="bottom"),
        dict(lobe=(124, 192), span=(124, 254), rows=(170, 213), soft="top")]),
    "shut": dict(flat=(169, 192), bands=[
        dict(lobe=(135, 179), span=(135, 179), rows=(0, 15), soft="bottom"),
        dict(lobe=(179, 229), span=(179, 229), rows=(0, 18), soft="bottom"),
        dict(lobe=(131, 172), span=(100, 172), rows=(110, 137), soft="top"),
        dict(lobe=(185, 226), span=(185, 258), rows=(110, 137), soft="top")]),
}
# the shut dome's rib next to the seam on the right half (a slanted line, bottom to top); the left half uses its mirror image
RIB = [(195, 82), (213, 45), (225, 20)]


def extend(a, flat, add):
    """Repeats one flat column on each side of the centre."""
    cl, cr = flat
    nl, nr = add // 2, add - add // 2
    return np.concatenate([a[:, :cl], np.repeat(a[:, cl:cl + 1], nl, 1), a[:, cl:cr], np.repeat(a[:, cr:cr + 1], nr, 1), a[:, cr:]], axis=1), nl, nr


def moved(x, flat, nl, nr):
    return x + (nl if x > flat[0] else 0) + (nr if x > flat[1] else 0)


def level(src, band):
    """The source lobe with its two grooves brought to the same height (a small shear: columns only move up or down, nothing is scaled), at the
    height of the outline in the repeated column, so neighbouring copies and the flat run meet without a step."""
    lx0, lx1 = band["lobe"]
    y0, y1 = band["rows"]

    def edge(x):
        ys = np.nonzero(src[:, x, 3] > 128)[0]
        return float(ys.min() if band["soft"] == "bottom" else ys.max())
    left, right = edge(lx0), edge(lx1 - 1)
    target = (left + right) / 2.0
    im = Image.fromarray(np.ascontiguousarray(src[:, lx0:lx1])).convert("RGBa")
    slope = (right - left) / (lx1 - lx0 - 1)
    # output (x, y) reads input (x, y + slope * x + left - target)
    im = im.transform(im.size, Image.AFFINE, (1, 0, 0, slope, 1, left - target), resample=Image.BICUBIC)
    return np.array(im.convert("RGBA"))[y0:y1]


def lay_band(out, src, band, x0, x1):
    """Fills columns x0..x1 of the band rows with equal lobes (each a uniformly scaled copy of the source lobe, anchored at the inner edge)."""
    lx0, lx1 = band["lobe"]
    y0, y1 = band["rows"]
    lw, lh = lx1 - lx0, y1 - y0
    n = max(1, int(round((x1 - x0) / lw)))
    edges = np.round(np.linspace(x0, x1, n + 1)).astype(int)
    strip = np.zeros((lh, x1 - x0, 4), np.float32)
    lobe = Image.fromarray(level(src, band))
    for p, q in zip(edges[:-1], edges[1:]):
        f = (q - p) / lw
        im = np.asarray(lobe.resize((q - p, max(1, round(lh * f))), Image.LANCZOS), np.float32)
        cell = np.zeros((lh, q - p, 4), np.float32)
        h = min(lh, im.shape[0])
        if band["soft"] == "bottom":                      # anchored at the bottom (the rim side)
            cell[lh - h:] = im[im.shape[0] - h:]
        else:
            cell[:h] = im[:h]
        strip[:, p - x0:q - x0] = cell
    # feather into the flat run on the rim side and at both ends
    ys = np.ones(lh)
    ramp = np.linspace(0.0, 1.0, 5)
    if band["soft"] == "bottom":
        ys[-5:] = ramp[::-1]
    else:
        ys[:5] = ramp
    xs = np.minimum(1.0, np.minimum(np.arange(x1 - x0) + 1, np.arange(x1 - x0)[::-1] + 1) / 4.0)
    k = (ys[:, None] * xs[None, :])[:, :, None]
    old = out[y0:y1, x0:x1].astype(np.float32)
    po = old[:, :, :3] * old[:, :, 3:]
    pn = strip[:, :, :3] * strip[:, :, 3:]
    al = old[:, :, 3:] * (1 - k) + strip[:, :, 3:] * k
    rgb = np.where(al > 0, (po * (1 - k) + pn * k) / np.maximum(al, 1e-6), old[:, :, :3])
    out[y0:y1, x0:x1] = np.clip(np.round(np.concatenate([rgb, al], axis=2)), 0, 255).astype(np.uint8)


def add_ribs(out, src, flat, nl, nr):
    """Extra ribs in the widened middle of the shut dome: the painted rib line is lifted from the art and laid down again (mirrored on the left)."""
    mask = Image.new("L", (src.shape[1], src.shape[0]), 0)
    ImageDraw.Draw(mask).line(RIB, fill=255, width=11, joint="curve")
    m = np.asarray(mask.filter(ImageFilter.GaussianBlur(1.6)))
    x0, x1 = min(p[0] for p in RIB) - 9, max(p[0] for p in RIB) + 10
    piece = src[:, x0:x1].copy()
    piece[:, :, 3] = np.minimum(piece[:, :, 3], m[:, x0:x1])
    seam_l = 179 + nl                          # the centre seam after widening (between the two runs)
    base = Image.fromarray(np.ascontiguousarray(out))
    for side, run in ((1, nr), (-1, nl)):
        n = int(round(run / 42.0)) - 1
        for i in range(n):
            im = Image.fromarray(np.ascontiguousarray(piece if side > 0 else piece[:, ::-1]))
            near = 20 + i * (run / (n + 0.6))            # distance of the rib's lower end from the seam
            left = seam_l + int(round(near)) - (RIB[0][0] - x0) if side > 0 else seam_l - int(round(near)) - (x1 - 1 - RIB[0][0])
            base.alpha_composite(im, (left, 0))
    return np.array(base)


def build(a, pose, add):
    cfg = POSES[pose]
    flat = cfg["flat"]
    out, nl, nr = extend(a, flat, add)
    out = np.array(out)
    if pose == "shut":
        # the left column crosses a short highlight on the front rim, which would repeat as a hard-ended white streak: take the rim from the right run
        cl = flat[0]
        out[90:110, cl:cl + nl + 1] = a[90:110, flat[1]:flat[1] + 1]
        out = add_ribs(out, a, flat, nl, nr)
    for band in cfg["bands"]:
        sx0, sx1 = band["span"]
        lay_band(out, a, band, moved(sx0, flat, nl, nr), moved(sx1, flat, nl, nr))
    return out


def main():
    outdir = sys.argv[1] if len(sys.argv) > 1 else SRC
    path = os.path.join(SRC, "platform_set.json")
    doc = json.load(open(path, encoding="utf-8"))
    base = {p["pose"]: p for p in doc["pieces"] if p["width"] == 2.0}
    for i, piece in enumerate(doc["pieces"]):
        w, pose = piece["width"], piece["pose"]
        if w == 2.0:
            continue
        b = base[pose]
        a = np.array(Image.open(os.path.join(SRC, b["file"])).convert("RGBA"))
        body2 = b["bodyRight"] - b["bodyLeft"]
        add = int(round(w * PPU)) - body2
        img = build(a, pose, add)
        Image.fromarray(img).save(os.path.join(outdir, piece["file"]))
        right = b["bodyRight"] + add
        new = dict(piece)
        new.update(w=img.shape[1], h=img.shape[0], bodyLeft=b["bodyLeft"], bodyRight=right, surfaceY=b["surfaceY"], bodyBottom=b["bodyBottom"],
                   ppu=round((right - b["bodyLeft"]) / w, 3))
        doc["pieces"][i] = new
        print("%-36s %dx%d -> %dx%d  ppu %s" % (piece["file"], piece["w"], piece["h"], new["w"], new["h"], new["ppu"]))
    with open(os.path.join(outdir, "platform_set.json"), "w", encoding="utf-8", newline="\n") as fh:
        json.dump(doc, fh, indent=2)
        fh.write("\n")


if __name__ == "__main__":
    import bake_guard
    bake_guard.require_ack(__file__, safe=len(sys.argv) > 1 and bake_guard.FLAG not in sys.argv)   # a folder argument = review copies, not shipped art
    main()
