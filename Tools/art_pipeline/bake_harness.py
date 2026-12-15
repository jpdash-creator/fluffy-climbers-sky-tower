"""One bake harness for the region platform bakers (audit TOOL-1): contact sheet, art QA and the main loop. Needs numpy and Pillow.

Generic piece: no region or kind names inside. A baker keeps its own per-kind baking code and hands this module its kinds, its output folder and
its look (a per-region config: contact sheet background, label colour, scale, columns, label text, extra sprites such as a knob or a stem).

Hooks the baker passes in:
  kinds      dict kind -> config of the baker (any dict; the harness only iterates the keys and gives it back)
  bake_one   function kind -> (doc, outdir) that bakes one kind
  label_of   function (kind, piece) -> label text on the contact sheet
  extras_of  optional function (doc) -> list of (label, file) of extra sprites of that kind (seesaw knob, sprout stem, rolling log)
  key_of     function kind -> key colour or None for the QA
"""
import json
import os
import sys

import numpy as np  # noqa: F401  (kept for callers that import the harness before numpy)
from PIL import Image, ImageDraw


def load_existing(out_dir, kind):
    """(doc, folder) of an already baked kind, or None."""
    p = os.path.join(out_dir, kind + "_widths", "platform_set.json")
    if os.path.exists(p):
        return json.load(open(p)), os.path.dirname(p)
    return None


def bake_all(kinds, bake_one, out_dir, want=None):
    """Bakes the wanted kinds (default all; names from the command line) and reuses the baked json of the others. Returns {kind: (doc, outdir)}."""
    want = list(want) if want else list(kinds)
    docs = {}
    for kind in kinds:
        if kind in want:
            docs[kind] = bake_one(kind)
        else:
            old = load_existing(out_dir, kind)
            if old is not None:
                docs[kind] = old
    return docs


def contact_sheet(docs, out_path, *, ppu, game_ppu, cols, bg, ink, label_of, extras_of=None):
    """All baked pieces at game size (game_ppu pixels per unit) on a background colour, labelled, one PNG."""
    scale = game_ppu / ppu

    def small(im):
        return im.resize((max(1, round(im.width * scale)), max(1, round(im.height * scale))), Image.LANCZOS)
    items = []
    for kind, (doc, outdir) in docs.items():
        for piece in doc["pieces"]:
            items.append((label_of(kind, piece), small(Image.open(os.path.join(outdir, piece["file"])).convert("RGBA"))))
        if extras_of is not None:
            for label, fname in extras_of(doc):
                items.append((label, small(Image.open(os.path.join(outdir, fname)).convert("RGBA"))))
    cellw = max(i.width for _, i in items) + 20
    cellh = max(i.height for _, i in items) + 40
    nrows = (len(items) + cols - 1) // cols
    sheet = Image.new("RGBA", (cols * cellw, nrows * cellh), bg)
    d = ImageDraw.Draw(sheet)
    for n, (label, im) in enumerate(items):
        cx, cy = (n % cols) * cellw, (n // cols) * cellh
        d.text((cx + 8, cy + 4), label, fill=ink)
        sheet.alpha_composite(im, (cx + 10, cy + 24))
    sheet.convert("RGB").save(out_path)


def run_qa(docs, key_of, *, name_w=40, extras_of=None, ignore_extreme=False):
    """Art QA of every baked piece with qa_art.analyse (clipped / halo / tiny / extreme). key_of(kind) is the sheet's own background colour."""
    import qa_art
    bad = total = 0
    for kind, (doc, outdir) in docs.items():
        key = key_of(kind)
        files = [p["file"] for p in doc["pieces"]] + ([f for _, f in extras_of(doc)] if extras_of is not None else [])
        for f in files:
            _, issues, _ = qa_art.analyse(os.path.join(outdir, f), key)
            total += 1
            if ignore_extreme:      # long widths (6 and 8 u at 0.5 u thick) are meant to be that long
                issues = [i for i in issues if not i.startswith("extreme")]
            if issues:
                print("QA %-*s %s" % (name_w, f, ", ".join(issues)))
                bad += 1
    print("QA: %d pieces checked, %d with findings" % (total, bad))


def main(kinds, bake_one, out_dir, report, argv=None):
    """The shared main(): bake (named kinds from argv or all), then report(docs) = contact sheet + QA of the baker."""
    argv = sys.argv[1:] if argv is None else argv
    report(bake_all(kinds, bake_one, out_dir, argv))
