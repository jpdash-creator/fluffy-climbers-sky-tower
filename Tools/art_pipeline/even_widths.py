"""Equal slab thickness for the regular platform widths of regions 2, 3 and 5 (2026-12-01). No generation, no scaling except the one uniform
0.5 shrink every width piece gets. Patches ONLY the files listed below and their platform_set.json entries; nothing is deleted.

    set PYTHONPATH=E:/pylibs
    python Tools/art_pipeline/even_widths.py            # writes into Assets/Art
    python Tools/art_pipeline/even_widths.py <folder>   # writes copies there instead (review)

Run it again after any rerun of slice_width_sheet.py for region 2 or 3 (the slicer picks the thick raw rows).

Region 2: 4, 6, 8, 10 u are built from the thin raw row 3 (the 3 u row). Region 3: 3, 6, 8, 10 u from raw row 3.
  Longer pieces run through a plain stretch forwards, backwards (mirrored) and forwards again; every turn is a column without decoration, so
  the join is pixel-continuous. Patches of the row's own grass / sand are then laid over the lengthened stretch so no mirror pattern is left,
  and single decorations of the same row fill long bare stretches. The 3 u beach piece has one plain stretch cut out.
Region 5: the painted slab is already equal at every width; only surfaceY of the 1.5 and 2 u pieces was too high (the lanterns fooled the
  measurement, the feet stood about 0.11 u above the slab).
The crumble / moving / bounce pieces baked on a changed slab are baked again with the code of bake_specials.py (region 1 overlay parts).
"""
import glob
import json
import os
import sys

sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), ".."))
import toolpaths  # noqa: E402  (ROOT, pylibs, region registry: one place for every script)
toolpaths.use_pylibs()
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
sys.dont_write_bytecode = True
import numpy as np  # noqa: E402
from PIL import Image, ImageDraw  # noqa: E402
from scipy import ndimage as ndi  # noqa: E402

import bake_specials as bs  # noqa: E402
import process_art as pa  # noqa: E402

# turn columns of the raw row: forward to p, mirrored back to q, forward again
TURNS = {2: {4: [(424, 372), (428, 376), (420, 365)], 6: [(874, 380)], 8: [(842, 400), (818, 432)], 10: [(818, 428), (818, 432), (818, 432)]},
         3: {6: [(408, 240), (496, 240)], 8: [(492, 264), (496, 232), (496, 232)],
             10: [(416, 232), (496, 300), (496, 264), (496, 232), (456, 240)]}}
CUT3 = (304, 459, 1, 40)      # region 3, 3 u: cross-fade column p into column q of the row, right part moved 1 row down, over 40 px
SHELLS = {6: [(560, 0)], 8: [(900, 1)], 10: [(640, 1), (1730, 0)]}      # region 3 extra shells: centre column, mirrored
# platform_set values (same as the thin pieces of the region that stay): surfaceY, bodyBottom, side margin of the body in the 0.5 picture
META = {2: (48, 131, 18, 19), 3: (45, 128, 12, 12)}
PAD = {2: 0, 3: 4}      # clear border in 2x pixels: the beach row is cropped so tight that its glow touched the picture edge
R5_SURFACE = {1.5: 60, 2.0: 59}
SPECIALS = {2: [4.0], 3: [3.0], 5: [2.0]}
PPU = toolpaths.PLATFORM_PPU


def raw_row(r):
    a = np.array(Image.open(os.path.join(pa.ROOT, "Art", "_candidates", "reg%03d_widths" % r, "raw", "row3.png")).convert("RGBA"))
    if r == 3:      # drop the loose palm leaf of the next sheet row that the crop caught under row 3
        op = a[:, :, 3] > 60
        lab, n = ndi.label(op)
        sizes = ndi.sum(op, lab, range(1, n + 1))
        keep = ndi.binary_dilation(lab == 1 + int(np.argmax(sizes)), iterations=3)
        a[:, :, 3] = np.where(keep, a[:, :, 3], 0)
    return a


def decor(r, a):
    """Mushrooms and sparkles (region 2) / water, shell and palm (region 3): never turned through, never painted over."""
    c = a[:, :, :3].astype(int)
    R, G, B = c[..., 0], c[..., 1], c[..., 2]
    op = a[:, :, 3] > 128
    if r == 2:
        m = op & (((B > G + 25) & (R > G + 5)) | ((R > 170) & (B > 150) & (R > G + 12)) | ((B > 170) & (G > 190) & (R < 190)))
    else:
        m = op & (((B > R + 40) & (B > 110)) | ((R > 200) & (G > 140) & (B > 150) & (R > G + 25))
                  | ((G > R + 30) & (B < 90) & (np.arange(a.shape[0])[:, None] < 150)))
    m[200:, :] = False
    return ndi.binary_opening(m, structure=np.ones((3, 3)))


def pingpong(a, turns):
    parts, joins, start, x = [], [], 0, 0
    for p, q in turns:
        parts.append(a[:, start:p])
        x += p - start
        joins.append(x)
        parts.append(a[:, q:p][:, ::-1])
        x += p - q
        joins.append(x)
        start = q
    parts.append(a[:, start:])
    return np.concatenate(parts, axis=1).copy(), joins


BAND = {2: (128, 190), 3: (74, 164)}      # rows of the plain surface
SRC = {2: (190, 940), 3: (130, 480)}      # columns the patches are taken from


def surface_mask(r, a):
    c = a[:, :, :3].astype(int)
    R, G, B = c[..., 0], c[..., 1], c[..., 2]
    op = a[:, :, 3] > 250
    if r == 2:
        return op & (G > B + 20) & (G >= R - 5) & (G > 55) & ~ndi.binary_dilation(decor(2, a), iterations=5)
    m = op & (R > 200) & (G > 135) & (B < 185) & (R > B + 45)
    return m & ~ndi.binary_dilation(ndi.binary_opening(decor(3, a), structure=np.ones((7, 7))), iterations=6)


def breakup(r, out, src, x0, x1, seed, pw=84, feather=14):
    """Lays patches of the row's own surface over [x0, x1) (1:1 pixels, colour matched) so no repeat or mirror pattern stays."""
    rng = np.random.default_rng(seed)
    y0, y1 = BAND[r]
    sm, dm = surface_mask(r, src), surface_mask(r, out)
    res = out.astype(np.float32)
    starts = [s for s in range(SRC[r][0], SRC[r][1] - pw, 3) if sm[y0 + 8:y1 - 8, s:s + pw].mean() > 0.55]

    def mean(a, m, s):
        mm = m[y0:y1, s:s + pw]
        return (a[y0:y1, s:s + pw, :3] * mm[:, :, None]).sum(axis=(0, 1)) / max(1, mm.sum())

    means = {s: mean(src.astype(np.float32), sm, s) for s in starts}
    last, x = [], x0
    while x < x1:
        want = mean(out.astype(np.float32), dm, x)
        order = sorted((s for s in starts if all(abs(s - u) > pw // 2 for u in last[-3:])),
                       key=lambda s: float(np.abs(means[s] - want).sum()) + float(rng.uniform(0, 14)))
        s = order[0]
        last.append(s)
        patch = src[y0:y1, s:s + pw].astype(np.float32)
        ok = (sm[y0:y1, s:s + pw] & dm[y0:y1, x:x + pw]).astype(np.float32)
        ok = ndi.uniform_filter(ok, 7) * ok
        ramp = np.minimum(1.0, np.minimum(np.arange(pw) + 1, np.arange(pw)[::-1] + 1) / float(feather))
        rampy = np.minimum(1.0, np.minimum(np.arange(y1 - y0) + 1, np.arange(y1 - y0)[::-1] + 1) / 6.0)
        w = (ok * ramp[None, :] * rampy[:, None])[:, :, None]
        shift = np.clip(want - means[s], -16, 16)
        res[y0:y1, x:x + pw, :3] = res[y0:y1, x:x + pw, :3] * (1 - w) + np.clip(patch[:, :, :3] + shift, 0, 255) * w
        x += pw - feather - int(rng.integers(0, 10))
    return np.clip(res, 0, 255).round().astype(np.uint8)


def drop_specks(img, x0, x1, ymax=125, big=260):
    """Removes small loose bits floating above the surface inside [x0, x1) (half sparkles left by a turn)."""
    lab, n = ndi.label(img[:, :, 3] > 24)
    sizes = ndi.sum(img[:, :, 3] > 24, lab, range(1, n + 1))
    for i, sl in enumerate(ndi.find_objects(lab)):
        if sizes[i] < big and sl[0].stop < ymax and sl[1].start >= x0 and sl[1].stop <= x1:
            img[lab == i + 1, 3] = 0
    return img


def mushroom(a, x0, x1, ymax, grow):
    """One mushroom of the row with its outline and glow: (rgba, y of its top)."""
    d = decor(2, a)
    d[ymax:] = False
    d[:, :x0] = False
    d[:, x1:] = False
    lab, n = ndi.label(ndi.binary_closing(d, structure=np.ones((9, 9))))
    sizes = ndi.sum(d, lab, range(1, n + 1))
    d = np.isin(lab, [i + 1 for i, s in enumerate(sizes) if s > 0.08 * sizes.max()])
    d = ndi.binary_fill_holes(ndi.binary_closing(d, structure=np.ones((11, 11))))
    d = ndi.binary_dilation(d, iterations=grow) & (a[:, :, 3] > 0)
    ys, xs = np.nonzero(d)
    box = a[ys.min():ys.max() + 1, xs.min():xs.max() + 1].copy()
    m = ndi.gaussian_filter(d[ys.min():ys.max() + 1, xs.min():xs.max() + 1].astype(np.float32), 1.6)
    box[:, :, 3] = np.round(box[:, :, 3] * np.clip(m * 1.15, 0, 1)).astype(np.uint8)
    return box, int(ys.min())


def shell(a):
    """The scallop shell of beach row 3, cut along its glow / outline (outline traced on a 6x zoom): (rgba, y of its top)."""
    left = [(200, 445), (205, 330), (270, 230), (370, 130), (500, 50), (600, 14), (740, 12), (900, 38), (1060, 98)]
    right = [(200, 68), (300, 150), (400, 300), (455, 430), (476, 570), (410, 595), (372, 645)]
    base = [(960, 645), (700, 600), (420, 595), (300, 565), (245, 500), (245, 445)]
    pts = [(490 + x / 6.0, y / 6.0) for x, y in left] + [(620 + x / 6.0, y / 6.0) for x, y in right] + [(490 + x / 6.0, y / 6.0) for x, y in base]
    m = Image.new("L", (a.shape[1] * 4, a.shape[0] * 4), 0)
    ImageDraw.Draw(m).polygon([(x * 4, y * 4) for x, y in pts], fill=255)
    m = np.array(m.resize((a.shape[1], a.shape[0]), Image.LANCZOS)).astype(np.float32) / 255.0
    ys, xs = np.nonzero(m > 0.02)
    box = a[ys.min():ys.max() + 1, xs.min():xs.max() + 1].copy()
    box[:, :, 3] = np.round(box[:, :, 3] * m[ys.min():ys.max() + 1, xs.min():xs.max() + 1]).astype(np.uint8)
    return box, int(ys.min())


def paste(img, box, y, cx):
    base = Image.fromarray(img)
    base.alpha_composite(Image.fromarray(box), (int(round(cx - box.shape[1] / 2)), y))
    return np.array(base)


def premul(a):
    f = a.astype(np.float32)
    return np.concatenate([f[:, :, :3] * (f[:, :, 3:] / 255.0), f[:, :, 3:]], axis=2)


def build(r, w, a):
    """The 2x picture of one rebuilt width."""
    if r == 3 and w == 3:
        p, q, dy, fade = CUT3
        right = np.roll(a, dy, axis=0)
        t = np.linspace(0.0, 1.0, fade)[None, :, None]
        mid = premul(a)[:, p:p + fade] * (1 - t) + premul(right)[:, q:q + fade] * t
        al = np.maximum(mid[:, :, 3:], 1e-3)
        mid = np.dstack([np.clip(mid[:, :, :3] * 255.0 / al, 0, 255), mid[:, :, 3]]).round().astype(np.uint8)
        img = np.concatenate([a[:, :p], mid, right[:, q + fade:]], axis=1)
        join = p + fade // 2
        return breakup(3, img, a, max(130, join - 90), join + 60, seed=3)
    turns = TURNS[r][w]
    img, joins = pingpong(a, turns)
    if r == 2:
        img = breakup(2, img, a, turns[0][1] - 40, joins[-1] + 40, seed=20 + w)
        img = drop_specks(img, turns[0][1] - 40, joins[-1] + 40)
        if w == 4:      # the bare stretch gets one mushroom (mirrored) and one small one
            big, by = mushroom(a, 480, 575, 150, 9)
            small, sy = mushroom(a, 866, 902, 150, 6)
            img = paste(img, big[:, ::-1].copy(), by + 4, 560)
            img = paste(img, small, sy, 668)
        return img
    img = breakup(3, img, a, 150, joins[-1] + 60, seed=30 + w)
    box, y = shell(a)
    for cx, flip in SHELLS[w]:
        img = paste(img, box[:, ::-1].copy() if flip else box, y, cx)
    return img


def main():
    review = sys.argv[1] if len(sys.argv) > 1 else None
    parts = {n: Image.open(os.path.join(pa.ROOT, "Art", "_candidates", "reg001_overlays", "parts", n + ".png")).convert("RGBA") for n in bs.NAMES}
    for r in (2, 3, 5):
        srcdir = os.path.join(toolpaths.region_tiles_dir(r), toolpaths.reg_prefix(r) + "_widths")
        outdir = os.path.join(review, "reg%03d_widths" % r) if review else srcdir
        os.makedirs(outdir, exist_ok=True)
        data = json.load(open(os.path.join(srcdir, "platform_set.json"), encoding="utf-8"))
        normal = {p["width"]: p for p in data["pieces"] if p.get("kind", "normal") == "normal"}
        slabs = {}
        if r in TURNS:
            a = raw_row(r)
            surf, bot, ml, mr = META[r]
            for w in sorted(set(TURNS[r]) | ({3} if r == 3 else set())):
                p = normal[float(w)]
                im = Image.fromarray(np.pad(build(r, w, a), ((PAD[r], PAD[r]), (PAD[r], PAD[r]), (0, 0))))
                im = im.resize((round(im.width * 0.5), round(im.height * 0.5)), Image.LANCZOS)
                im.save(os.path.join(outdir, p["file"]))
                body = im.width - ml - mr
                p.update({"w": im.width, "h": im.height, "bodyLeft": ml, "bodyRight": ml + body, "surfaceY": surf, "bodyBottom": bot,
                          "ppu": round(body / w, 3)})
                slabs[float(w)] = im
                print("%-16s %dx%d body %d px = %.3f u, slab %.3f u" % (p["file"], im.width, im.height, body, body / PPU, (bot - surf) / p["ppu"]))
        else:
            for w, surf in R5_SURFACE.items():
                normal[w]["surfaceY"] = surf
                slabs[w] = None
        for w in SPECIALS[r]:
            base = normal[w]
            slab = slabs.get(w) or Image.open(os.path.join(srcdir, base["file"])).convert("RGBA")
            for entry in data["pieces"]:
                if entry.get("kind") in ("crumble", "moving", "bounce") and entry["width"] == w:
                    canvas, new = bake_special(r, entry["kind"], base, slab.convert("RGBA"), parts)
                    canvas.save(os.path.join(outdir, entry["file"]))
                    entry.update(new)
                    print("%-26s %dx%d" % (entry["file"], canvas.width, canvas.height))
        with open(os.path.join(outdir, "platform_set.json"), "w", encoding="utf-8", newline="\n") as f:
            json.dump(data, f, indent=2)
            f.write("\n")


def bake_special(region, kind, base, slab, parts):
    """The per-piece body of bake_specials.main (that script deletes and rebakes every special of the region, so it is not run here)."""
    w = base["width"]
    if region == 3 and w == 3:
        slab = bs.main_piece(slab)
    padx, padb = 96, 260
    bl, br, sy, bb = base["bodyLeft"], base["bodyRight"], base["surfaceY"], base["bodyBottom"]
    bodyW, t = br - bl, bb - sy
    canvas = Image.new("RGBA", (slab.width + 2 * padx, slab.height + padb), (0, 0, 0, 0))
    if kind != "bounce":
        canvas.alpha_composite(slab, (padx, 0))
    L, R = bl + padx, br + padx
    if kind == "crumble":
        crack = bs.uniform(parts["crack_long" if w >= 3 else "crack_short"], height=0.62 * t)
        bs.paste(canvas, crack, L + bodyW * 0.5 - crack.width / 2, sy + 0.42 * t - crack.height / 2)
        chips = bs.uniform(parts["chips"], width=min(110, max(50, bodyW * 0.22)))
        bs.paste(canvas, chips, L + bodyW * 0.55, bb - 0.2 * t)
    elif kind == "moving":
        knob = bs.uniform(parts["knob_a"], height=0.9 * t)
        bs.paste(canvas, knob.transpose(Image.FLIP_LEFT_RIGHT), L - knob.width * 0.62, sy + 0.5 * t - knob.height / 2 + 0.1 * t)
        bs.paste(canvas, knob, R - knob.width * 0.38, sy + 0.5 * t - knob.height / 2 + 0.1 * t)
    else:
        spring = bs.uniform(parts["spring_tall"], height=2.6 * t)
        bs.paste(canvas, spring, L + bodyW / 2 - spring.width / 2, bb - 0.6 * t)      # first: the spring sits BEHIND the slab
        canvas.alpha_composite(slab, (padx, 0))
    return canvas, {"w": canvas.width, "h": canvas.height, "bodyLeft": L, "bodyRight": R, "surfaceY": sy, "bodyBottom": bb,
                    "ppu": round(bodyW / w, 3)}


if __name__ == "__main__":
    import bake_guard
    bake_guard.require_ack(__file__, safe=len(sys.argv) > 1 and bake_guard.FLAG not in sys.argv)   # a folder argument = review copies, not shipped art
    main()
