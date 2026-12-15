"""One piece writer for baked platform sets (audit TOOL-2). Needs numpy and Pillow (toolpaths.use_pylibs() first, as every art script does).

Generic piece: knows how a set of baked platform pictures is laid out on disk and nothing about any region's art. A set is the folder
<tiles>/<kind>_widths/ holding one PNG per (pose, width) named reg<NNN>_<kind>_[<pose>_]w<width>.png plus platform_set.json
(asset, kind, ppuBake, pieces[]; every piece: w, h, bodyLeft, bodyRight, surfaceY, bodyBottom, width, file, ppu, kind, dir, pose?).
Region numbers are written zero-padded to three digits (region 10 and up keep working).

Hooks, all passed in by the caller (the region bakers): body_extent(img, surf, bot) -> (left, right), measure(img, surf, bot) -> dict of the
metrics above, an optional post(img) -> img that edits the padded picture before it is saved, and the pixels per unit of the bake.
"""
import glob
import json
import os

import numpy as np
from PIL import Image


def wtag(w):
    """Width as it appears in a file name: 2 -> '2', 2.4 -> '2_4'."""
    return ("%g" % w).replace(".", "_")


def piece_file(region, kind, tag, width):
    """reg<NNN>_<kind>_<tag>w<width>.png; tag is '' or 'pose_' (with its trailing underscore)."""
    return "reg%03d_%s_%sw%s.png" % (region, kind, tag, wtag(width))


def clear_outdir(outdir):
    """Creates the folder and removes the old pieces and platform_set.json (a locked file is left alone)."""
    os.makedirs(outdir, exist_ok=True)
    for old in glob.glob(os.path.join(outdir, "*.png")) + glob.glob(os.path.join(outdir, "platform_set.json")):
        try:
            os.remove(old)
        except PermissionError:
            pass
    return outdir


def set_doc(kind, pieces, ppu, extra=None):
    """The platform_set.json content (key order: asset, kind, ppuBake, pieces, then the extra keys)."""
    doc = {"asset": kind + "_widths", "kind": kind, "ppuBake": ppu, "pieces": pieces}
    if extra:
        doc.update(extra)
    return doc


def write_set_doc(outdir, doc):
    with open(os.path.join(outdir, "platform_set.json"), "w", encoding="utf-8", newline="\n") as fh:
        json.dump(doc, fh, indent=2)
        fh.write("\n")
    return doc


def write_set(outdir, kind, pieces, ppu, extra=None):
    return write_set_doc(outdir, set_doc(kind, pieces, ppu, extra))


def center_pad(img, bl, br):
    """Transparent padding so the body centre is the image centre (the view puts the sprite centre on the platform centre)."""
    d = (img.shape[1] - 1 - br) - bl
    if d > 0:
        img = np.pad(img, ((0, 0), (d, 0), (0, 0)))
    elif d < 0:
        img = np.pad(img, ((0, 0), (0, -d), (0, 0)))
    return img


def emit_piece(region, kind, outdir, img, surf, bot, width, tag, extra, *, ppu, pad_px, body_extent, measure, post=None, name_w=40, show_surface=False):
    """Centres the body, pads a clear border, (post hook), saves the PNG and returns its platform_set entry (extra keys win over the defaults)."""
    bl, br = body_extent(img, surf, bot)
    img = center_pad(img, bl, br)
    img = np.pad(img, ((pad_px, pad_px), (pad_px, pad_px), (0, 0)))
    img = np.ascontiguousarray(img)
    if post is not None:
        img = post(img)
    name = piece_file(region, kind, tag, width)
    Image.fromarray(img).save(os.path.join(outdir, name))
    m = measure(img, surf + pad_px, bot + pad_px)
    m.update({"width": float(width), "file": name, "ppu": round((m["bodyRight"] - m["bodyLeft"]) / width, 3), "kind": kind, "dir": 0})
    m.update(extra)
    body = m["bodyRight"] - m["bodyLeft"]
    thick = (m["bodyBottom"] - m["surfaceY"]) / ppu
    if show_surface:
        print("   %-*s body %4d px = %.2f u (want %g)  surface %d bottom %d  thickness %.2f u  size %dx%d" % (
            name_w, name, body, body / ppu, width, m["surfaceY"], m["bodyBottom"], thick, m["w"], m["h"]))
    else:
        print("   %-*s body %4d px = %.2f u (want %g)  thickness %.2f u  size %dx%d" % (name_w, name, body, body / ppu, width, thick, m["w"], m["h"]))
    return m
