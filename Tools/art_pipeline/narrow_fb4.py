"""Final Bugs 4: the 2 u pieces that are not cut from the older, wider art but from the owner-picked generated sheets in Art/_candidates/narrow_fb4/
(image A of both sheets): Bamboo Flick rest / sprung and Koi Stone (r5_flick_koi_A.png rows 1-3), Seesaw Leaf (r1_seesaw_A.png row 2).
Called by bake_region1_new_platforms.py (seesaw) and bake_region5_new_platforms.py (bambooflick, koistone) at the end of those kinds, so a rebake keeps them.

Every row gets ONE uniform scale (the same slab thickness as the wider pieces of its kind); the 2 u width is reached by cutting (or, for the short koi stone,
repeating) a plain stretch of the middle. Nothing is stretched (CUX-9). The grey background, drop shadows and glows are removed by keeping only what lies
inside the dark outline.
"""
import os
import sys

sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), ".."))
import toolpaths  # noqa: E402  (ROOT, pylibs, region registry: one place for every script)
toolpaths.use_pylibs()
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import numpy as np  # noqa: E402
from PIL import Image  # noqa: E402
from scipy import ndimage as ndi  # noqa: E402
import cv2  # noqa: E402

import process_art as pa  # noqa: E402

CAND = os.path.join(pa.ROOT, "Art", "_candidates", "narrow_fb4")
PPU = toolpaths.PLATFORM_PPU

# y band of each object on its sheet (1728 x 2304 px)
BANDS = {"flick_rest": ("r5_flick_koi_A", 70, 300), "flick_sprung": ("r5_flick_koi_A", 258, 700), "koi": ("r5_flick_koi_A", 1500, 1820),
         "seesaw": ("r1_seesaw_A", 1050, 1290)}
# painted four-point sparkles: centre, the four ray tips (top, right, bottom, left), extra rays, slope dy/dx of the surface they sit on (sheet pixels)
SPARKLES = {"flick_rest": ((240, 169), [(244, 100), (292, 170), (235, 224), (173, 169)], [], 0.21),
            "flick_sprung": ((340, 596), [(347, 506), (415, 594), (340, 648), (270, 594)], [], 0.19),
            "koi": ((310, 1592), [(314, 1515), (368, 1590), (306, 1668), (244, 1592)], [], -0.06),
            "seesaw": ((249, 1108), [(250, 1048), (275, 1108), (245, 1140), (216, 1116)], [(306, 1078)], 0.2)}


def disk(r):
    yy, xx = np.mgrid[-r:r + 1, -r:r + 1]
    return (xx * xx + yy * yy) <= r * r + r * 0.5


def zp(origin, pts):
    """Points read on a 4x zoom of the sheet crop that starts at origin -> sheet pixels."""
    return np.array([(origin[0] + x / 4.0, origin[1] + y / 4.0) for x, y in pts]).round().astype(np.int32)


INK = (38, 14, 10)
# outlines and ring edges the sparkle sits on, redrawn after it is painted out: (points, colour, width), in drawing order
REDRAW = {
    "koi": [(zp((200, 1530), [(380, 100), (420, 82), (450, 86), (492, 74)]), INK, 7)],
    "flick_rest": [(zp((170, 100), [(520, 182), (420, 166), (300, 142), (220, 130), (160, 137), (108, 172), (76, 232), (68, 300), (80, 376), (118, 428), (180, 452), (262, 466), (330, 490)]), INK, 8)],
    "flick_sprung": [(zp((180, 500), [(300, 264), (450, 285), (600, 307), (700, 321), (800, 336), (900, 352)]), INK, 5),
                     (zp((180, 500), [(584, 330), (588, 460), (606, 560), (650, 640), (672, 630), (650, 550), (640, 460), (642, 330), (676, 268), (640, 262)]), (225, 70, 62), -1),
                     (zp((180, 500), [(640, 262), (590, 290), (584, 330), (588, 460), (604, 560), (648, 642)]), INK, 5),
                     (zp((180, 500), [(678, 266), (644, 330), (642, 460), (654, 550), (690, 626)]), INK, 5)],
    "seesaw": [(zp((180, 1050 - 344), [(40, 1512), (120, 1552), (225, 1580), (360, 1604), (480, 1613), (600, 1619), (760, 1621)]), (28, 30, 4), 5)],
}


def remove_sparkle(rgb, name):
    """The star shape (core and thin rays) is inpainted from its surroundings, then the outlines it covered are drawn again."""
    centre, tips, extra, _slope = SPARKLES[name]
    h, w = rgb.shape[:2]
    c = np.array(centre, float)
    m = np.zeros((h, w), np.uint8)
    star = []
    for i, tip in enumerate(tips):
        a0 = (i * 90 - 45) * np.pi / 180.0
        star.append(c + 17 * np.array((np.sin(a0), -np.cos(a0))))
        star.append(np.array(tip, float))
    cv2.fillPoly(m, [np.array(star).round().astype(np.int32)], 255)
    cv2.polylines(m, [np.array(star).round().astype(np.int32)], True, 255, 3)
    cv2.circle(m, centre, 17, 255, -1)
    for tip in extra:
        cv2.line(m, centre, tip, 255, 5)
        cv2.circle(m, tip, 7, 255, -1)
    if name.startswith("flick"):      # dark outline pixels next to the star are no source for the fill (they bled into the pole); they are redrawn below
        near = cv2.dilate(m, np.ones((13, 13), np.uint8)) > 0
        m[near & (rgb.max(axis=2) < 110)] = 255
    out = cv2.inpaint(np.ascontiguousarray(rgb), m, 6, cv2.INPAINT_TELEA)
    for pts, colour, width in REDRAW.get(name, []):
        if width < 0:
            cv2.fillPoly(out, [pts], colour, cv2.LINE_AA)
        else:
            cv2.polylines(out, [pts], False, colour, width, cv2.LINE_AA)
    return out


def load(name):
    """RGBA of one object: alpha = inside of its dark outline (background, shadow, glow and sparkle rays fall away)."""
    sheet, y0, y1 = BANDS[name]
    rgb = np.array(Image.open(os.path.join(CAND, sheet + ".png")).convert("RGB"))
    bg = np.median(np.concatenate([rgb[:8].reshape(-1, 3), rgb[-8:].reshape(-1, 3), rgb[:, :8].reshape(-1, 3)]), axis=0).astype(np.float32)
    if name in SPARKLES:
        rgb = remove_sparkle(rgb, name)
    crop = rgb[y0:y1]
    k = (crop.astype(np.float32) / bg[None, None, :]).mean(axis=2)
    dark = k < (0.60 if name == "seesaw" else 0.40)      # the leaf outline is a lighter olive-black
    closed = ndi.binary_closing(np.pad(dark, 20), structure=disk(4))
    if name == "seesaw":      # the leaf is saturated yellow-green; the soft glow around it is much duller
        c = crop.astype(int)
        leaf = (c[:, :, 1] > 135) & (c[:, :, 1] - c[:, :, 2] > 78)
        closed = ndi.binary_closing(np.pad(dark | leaf, 20), structure=disk(5))
    inside = ndi.binary_fill_holes(closed)[20:-20, 20:-20]
    inside = ndi.binary_opening(inside, structure=disk(3))
    lab, n = ndi.label(inside)
    sizes = ndi.sum(inside, lab, range(1, n + 1))
    inside = np.isin(lab, [i + 1 for i, s in enumerate(sizes) if s >= 0.15 * sizes.max()])
    if name.startswith("flick"):      # background / shadow seen between the poles, the bow loops and the plank
        dist = np.sqrt(((crop.astype(np.float32) - bg) ** 2).sum(axis=2))
        spread = (crop / bg[None, None, :]).max(axis=2) - (crop / bg[None, None, :]).min(axis=2)
        pocket = inside & ((dist < 22) | ((spread < 0.09) & (k > 0.62) & (k < 1.1)))
        pocket = ndi.binary_opening(pocket, structure=disk(2))
        plab, pn = ndi.label(pocket)
        psize = ndi.sum(pocket, plab, range(1, pn + 1))
        hole = np.isin(plab, [i + 1 for i, s in enumerate(psize) if s >= 60])
        inside &= ~ndi.binary_dilation(hole, iterations=1)
    rgba = np.dstack([crop, np.where(inside, 255, 0).astype(np.uint8)])
    idx = ndi.distance_transform_edt(~inside, return_distances=False, return_indices=True)
    rgba[:, :, :3] = rgba[idx[0], idx[1], :3]      # no background colour left under transparent pixels (no halo after the downscale)
    ys, xs = np.nonzero(inside)
    ox, oy = max(0, xs.min() - 8), max(0, ys.min() - 8)
    return rgba[oy:ys.max() + 9, ox:xs.max() + 9].copy(), ox, oy + y0


def resample(a, f):
    im = Image.fromarray(a)
    return np.array(im.resize((max(1, round(im.width * f)), max(1, round(im.height * f))), Image.LANCZOS))


def body(a, surf, bot):
    band = a[int(surf + 0.25 * (bot - surf)):int(bot - 0.1 * (bot - surf)), :, 3] > 128
    cols = np.nonzero(band.mean(axis=0) >= 0.3)[0]
    return int(cols.min()), int(cols.max())


def seam_change(a, delta, lo, hi, ov=14):
    """Width change by delta px inside [lo, hi) with min-error joins (bake_region3_new_platforms)."""
    import bake_region3_new_platforms as b3
    return b3.seam_fit(a, delta, lo, hi, ov)


def plank_join(a, delta, lo, hi, ov=18):
    """Removes -delta px of plank inside [lo, hi): the right part is moved up or down so the plank's lower edge runs straight on, then a min-error seam."""
    import bake_region3_new_platforms as b3
    al = a[:, :, 3] > 128
    under = np.array([np.nonzero(al[:, x])[0].max() if al[:, x].any() else 0 for x in range(a.shape[1])], float)
    rem = -delta
    best = None
    for p in range(lo, hi - rem - ov):
        q = p + rem
        dy = int(round(np.median(under[p:p + ov]) - np.median(under[q:q + ov])))
        moved = np.roll(a, dy, axis=0)
        pair = np.concatenate([a[:, p:p + ov], moved[:, q:q + ov]], axis=1)
        cost, seam = b3.seam_cost(pair, 0, ov, ov)
        if best is None or cost < best[0]:
            best = (cost, p, q, dy, seam)
    if best is None:
        raise ValueError("plank window %d..%d too small for %d px" % (lo, hi, rem))
    cost, p, q, dy, seam = best
    moved = np.roll(a, dy, axis=0)
    pair = np.concatenate([a[:, :p], np.concatenate([a[:, p:p + ov], moved[:, q:q + ov]], axis=1), moved[:, q + ov:]], axis=1)
    out = b3.seam_join(pair, p, p + ov, seam, ov)
    print("      plank cut %d px at %d, right part moved %d px, seam cost %.1f" % (rem, p, dy, cost))
    return out


def flick():
    """Rest and sprung share one factor (poles about as thick as on the 3 u piece); the plain plank between the left pole end and the bow is cut."""
    out = []
    f = 0.535
    delta = 0
    for name, pose, d in (("flick_rest", "rest", -1), ("flick_sprung", "sprung", 1)):
        a, ox, oy = load(name)
        a = resample(np.pad(a, ((16, 16), (0, 0), (0, 0))), f)
        al = a[:, :, 3] > 128
        left = al[:, 4:int(0.12 * a.shape[1])]
        ys = [np.nonzero(left[:, x])[0] for x in range(left.shape[1])]
        t = float(np.median([y.min() for y in ys if len(y)]))
        b = float(np.median([y.max() for y in ys if len(y)]))
        bot = int(round(b))
        surf = int(round(t + 0.12 * (b - t)))
        bl, br = body(a, surf, bot)
        lo, hi = int((528 - ox) * f), int((1018 - ox) * f)
        if pose == "rest":
            delta = int(round(2 * PPU)) - (br - bl)
        a = plank_join(a, delta, lo, hi)      # both poses lose the same stretch of plank, so pole and plank stay put when the pose swaps
        ys_, xs_ = np.nonzero(a[:, :, 3] > 24)
        cut = max(0, ys_.min() - 6)
        a = np.ascontiguousarray(a[cut:ys_.max() + 7])
        xs_ = np.nonzero((a[:, :, 3] > 128).any(axis=0))[0]
        left = int(xs_.min()) + (out[0]["inset"] if out else 0)
        if pose == "rest":
            bl = body(a, surf - cut, bot - cut)[0]
        else:      # the sprung arm and its foot reach further right than the plank: the body is the one of the rest pose, measured from the left end
            bl = left
        out.append(dict(img=a, surf=surf - cut, bot=bot - cut, width=2.0, tag=pose + "_", extra={"dir": d, "pose": pose},
                        bl=bl, br=bl + int(round(2 * PPU)), inset=bl - int(xs_.min())))
    return out


def koi():
    """The short stone, scaled like the wider stones (0.5 u surface to base), then the plain grey stretch right of the carp is repeated up to 2 u."""
    a, ox, oy = load("koi")
    al = a[:, :, 3] > 128
    w = a.shape[1]
    cols = [x for x in range(int(0.3 * w), int(0.7 * w)) if al[:, x].any()]
    t = float(np.median([np.nonzero(al[:, x])[0].min() for x in cols]))
    b = float(np.median([np.nonzero(al[:, x])[0].max() for x in cols]))
    f = 0.5 * PPU / ((1.0 - 0.30) * (b - t))
    f = max(f, 0.54)      # at least this large: less of the face has to be repeated
    ra = resample(a, f)
    bot = int(round(b * f))
    surf = int(round(bot - (b - t) * f * 0.70))
    bl, br = body(ra, surf, bot)
    lo, hi = int((500 - ox) * f), int((612 - ox) * f)
    delta = int(round(2 * PPU)) - (br - bl)
    if delta:
        ra = seam_change(ra, delta, lo, hi, 10)
    return [dict(img=ra, surf=surf, bot=bot, width=2.0, tag="", extra={"src": "narrow_fb4"})]


def seesaw():
    """Leaf of row 2 without its knob (the game keeps the existing knob sprite): the middle (with the knob) is cut out, the two ends are joined with the midrib
    lined up and the colour difference spread over the whole leaf, then the pale rim of the other widths is added."""
    a, ox, oy = load("seesaw")
    al = a[:, :, 3] > 128
    h, w = al.shape
    cols = list(range(int(0.2 * w), int(0.42 * w))) + list(range(int(0.58 * w), int(0.85 * w)))
    top = np.array([np.nonzero(al[:, x])[0].min() for x in cols])
    under = np.array([np.nonzero(al[:, x])[0].max() for x in cols])
    t, b = float(np.median(top)), float(np.median(under))
    f = 0.5 * PPU / ((1.0 - 0.10) * (b - t))
    ra = resample(np.pad(a, ((24, 24), (0, 0), (0, 0))), f)
    t, b = (t + 24) * f, (b + 24) * f
    surf, bot = int(round(t + 0.10 * (b - t))), int(round(b))
    al = ra[:, :, 3] > 128
    xs = np.nonzero(al.any(axis=0))[0]
    x0, x1 = int(xs.min()), int(xs.max())
    ov = 44
    total = int(round(2 * PPU)) + 21      # the pointed tips reach past the walkable body, like on the wider leaves

    def edges(x):
        """(top of the leaf, row of the pale midrib) in column x."""
        col = ra[:, x - 3:x + 4].astype(float).mean(axis=1)
        op = np.nonzero(col[:, 3] > 128)[0]
        y0, y1 = op.min(), op.max()
        lo, hi = int(y0 + 0.3 * (y1 - y0)), int(y0 + 0.75 * (y1 - y0))
        lum = col[:, 0] + col[:, 1]
        sharp = lum - ndi.uniform_filter1d(lum, 11)
        return y0, lo + int(np.argmax(sharp[lo:hi])), y1
    best = None
    for left_len in range(int(total * 0.28), int(total * 0.62)):
        tl, ml, ul = edges(x0 + left_len)
        tr, mr, ur = edges(x1 + 1 - (total - left_len))
        miss = abs((ml - tl) - (mr - tr)) + 0.7 * abs((ul - ml) - (ur - mr)) + 0.01 * abs(left_len - total // 2)
        if best is None or miss < best[0]:
            best = (miss, left_len, tl - tr)      # the walking surface stays one straight line
    _, left_len, dy = best
    right_len = total - left_len
    L = ra[:, x0:x0 + left_len + ov // 2].astype(np.float32)
    R = ra[:, x1 + 1 - right_len - ov // 2:x1 + 1].astype(np.float32)
    R = np.roll(R, dy, axis=0)
    # colour: per row difference of the strips at the join, half of it to each side, growing linearly towards the join (the leaf keeps one smooth gradient)
    def strip(img, sl):
        part = img[:, sl, :]
        m = (part[:, :, 3:] > 200) & (part[:, :, :3].max(axis=2, keepdims=True) > 70)      # not the outline
        n = m.sum(axis=1)
        return (part[:, :, :3] * m).sum(axis=1) / np.maximum(n, 1), n[:, 0]
    cl, nl = strip(L, slice(-70, None))
    cr, nr = strip(R, slice(0, 70))
    ok = (nl > 8) & (nr > 8)
    diff = np.where(ok[:, None], cr - cl, 0)
    weight = ndi.uniform_filter1d(ok.astype(np.float32), 9)
    diff = ndi.uniform_filter1d(diff, 9, axis=0) / np.maximum(weight, 1e-3)[:, None]
    diff[~ok] = 0
    for img, sign, ramp in ((L, 0.5, np.linspace(0, 1, L.shape[1])), (R, -0.5, np.linspace(1, 0, R.shape[1]))):
        paint = (img[:, :, :3].max(axis=2) > 70)
        img[:, :, :3] = np.clip(img[:, :, :3] + sign * diff[:, None, :] * (ramp[None, :, None] ** 1.3) * paint[:, :, None], 0, 255)
    t_ = np.clip(np.linspace(-0.4, 1.4, ov), 0, 1)[None, :, None]
    mid = L[:, -ov:] * (1 - t_) + R[:, :ov] * t_
    img = np.concatenate([L[:, :-ov], mid, R[:, ov:]], axis=1).round().astype(np.uint8)
    img[:, :, 3] = np.where(img[:, :, 3] >= 128, 255, 0)
    img = np.pad(img, ((8, 8), (8, 8), (0, 0)))
    surf, bot = surf + 8, bot + 8
    solid = img[:, :, 3] > 0
    ring = ndi.binary_dilation(solid, structure=disk(4)) & ~solid
    img[ring] = (196, 236, 180, 255)
    soft = ndi.gaussian_filter((solid | ring).astype(np.float32), 0.9)      # antialiased outer edge of the rim
    img[:, :, :3] = np.where((~solid)[:, :, None], np.array((196, 236, 180), np.uint8), img[:, :, :3])
    img[:, :, 3] = np.where(solid, 255, np.clip(soft * 255, 0, 255)).astype(np.uint8)
    ys, xs = np.nonzero(img[:, :, 3] > 24)
    cut_top = max(0, ys.min() - 6)
    img = img[cut_top:ys.max() + 7, max(0, xs.min() - 6):xs.max() + 7]
    return [dict(img=np.ascontiguousarray(img), surf=surf - cut_top, bot=bot - cut_top, width=2.0, tag="", extra={"src": "narrow_fb4"})]


KINDS = {"bambooflick": flick, "koistone": koi, "seesaw": seesaw}
PADPX = 6


def emit(region, kind, outdir):
    """Writes the 2 u pieces of a kind into its folder (body centre = image centre, 6 px clear border) and returns their platform_set entries."""
    out = []
    for p in pieces_for(kind):
        img = p["img"]
        bl, br = (p["bl"], p["br"]) if "bl" in p else body(img, p["surf"], p["bot"])
        d = (img.shape[1] - 1 - br) - bl
        img = np.pad(img, ((0, 0), (max(d, 0), max(-d, 0)), (0, 0)))
        bl, br = bl + max(d, 0), br + max(d, 0)
        img = np.ascontiguousarray(np.pad(img, ((PADPX, PADPX), (PADPX, PADPX), (0, 0))))
        name = "reg%03d_%s_%sw2.png" % (region, kind, p["tag"])
        Image.fromarray(img).save(os.path.join(outdir, name))
        m = {"w": int(img.shape[1]), "h": int(img.shape[0]), "bodyLeft": bl + PADPX, "bodyRight": br + PADPX, "surfaceY": int(p["surf"] + PADPX),
             "bodyBottom": int(p["bot"] + PADPX), "width": 2.0, "file": name, "ppu": round((br - bl) / 2.0, 3), "kind": kind, "dir": 0}
        m.update(p["extra"])
        out.append(m)
        print("   %-40s body %4d px = %.2f u (want 2, generated sheet)  size %dx%d" % (name, br - bl, (br - bl) / PPU, m["w"], m["h"]))
    return out


def pieces_for(kind):
    return KINDS[kind]() if kind in KINDS else []
