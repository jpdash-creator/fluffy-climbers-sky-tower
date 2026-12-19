"""Slices an OpenArt sheet of N separate icons in one row on a flat grey background into transparent square sprites (pop-up icons, owner 2026-12-19).

    PYTHONPATH=E:/pylibs python Tools/art_pipeline/slice_popup_icons.py <sheet.png> <out_dir> <name1,name2,...> [size] [--install]

Each icon is cut with the same keying as cut_icon.py (background colour sampled at the corners, biggest component, holes filled, soft alpha edge). The names become <out_dir>/<name>.png;
--install also copies them to Assets/Resources/Art/Ui/ (imported as Sprites by ArtImportPostprocessor.ApplyUiKit). Source sheets: Art/_candidates/popup_icons (packet Content/assets/approvals/popup-icons_2026-12-19.md).
"""
import os
import shutil
import sys

import cv2
import numpy as np

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import art_cut as ac  # noqa: E402

ROOT = os.path.abspath(os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", ".."))
UI = os.path.join(ROOT, "Assets", "Resources", "Art", "Ui")


def column_bands(mask, n, min_gap=40):
    cols = mask.any(axis=0)
    runs, start = [], None
    for i, v in enumerate(cols):
        if v and start is None:
            start = i
        if not v and start is not None:
            runs.append([start, i])
            start = None
    if start is not None:
        runs.append([start, len(cols)])
    merged = []
    for r in runs:
        if merged and r[0] - merged[-1][1] < min_gap:
            merged[-1][1] = r[1]
        else:
            merged.append(r)
    merged = [r for r in merged if r[1] - r[0] > 60]
    if len(merged) != n:
        raise SystemExit("expected %d icons, found %d column bands: %s" % (n, len(merged), merged))
    return merged


def cut(img, bg, size):
    h, w = img.shape[:2]
    d = np.abs(img.astype(np.int16) - bg.astype(np.int16)).max(axis=2)
    a = (d > 30).astype(np.uint8)
    a = cv2.morphologyEx(a, cv2.MORPH_OPEN, np.ones((5, 5), np.uint8))
    n, lab, st, _ = cv2.connectedComponentsWithStats(a, 8)
    big = 1 + int(np.argmax(st[1:, cv2.CC_STAT_AREA]))
    a = (lab == big).astype(np.uint8)
    ff = a.copy()
    m = np.zeros((h + 2, w + 2), np.uint8)
    cv2.floodFill(ff, m, (0, 0), 2)
    a = np.where(ff == 2, 0, 1).astype(np.uint8)
    a = cv2.morphologyEx(a, cv2.MORPH_CLOSE, np.ones((7, 7), np.uint8))
    alpha = cv2.GaussianBlur(a.astype(np.float32) * 255, (0, 0), 1.2).astype(np.uint8)
    ys, xs = np.where(a > 0)
    y0, y1, x0, x1 = ys.min(), ys.max(), xs.min(), xs.max()
    rgba = np.dstack([img, alpha])[y0:y1 + 1, x0:x1 + 1]
    s = max(rgba.shape[:2])
    canvas = np.zeros((s, s, 4), np.uint8)
    oy, ox = (s - rgba.shape[0]) // 2, (s - rgba.shape[1]) // 2
    canvas[oy:oy + rgba.shape[0], ox:ox + rgba.shape[1]] = rgba
    pad = int(s * 0.04)
    canvas = cv2.copyMakeBorder(canvas, pad, pad, pad, pad, cv2.BORDER_CONSTANT, value=(0, 0, 0, 0))
    return cv2.resize(canvas, (size, size), interpolation=cv2.INTER_AREA)


def main():
    args = [a for a in sys.argv[1:] if not a.startswith("--")]
    install = "--install" in sys.argv
    sheet, out_dir, names = args[0], args[1], args[2].split(",")
    size = int(args[3]) if len(args) > 3 else 256
    img = cv2.imread(sheet)
    bg = ac.corner_median(img, 30)
    d = np.abs(img.astype(np.int16) - bg.astype(np.int16)).max(axis=2)
    mask = d > 30
    mask = cv2.morphologyEx(mask.astype(np.uint8), cv2.MORPH_OPEN, np.ones((5, 5), np.uint8)) > 0
    os.makedirs(out_dir, exist_ok=True)
    for (x0, x1), name in zip(column_bands(mask, len(names)), names):
        pad = 20
        strip = img[:, max(0, x0 - pad):min(img.shape[1], x1 + pad)]
        out = os.path.join(out_dir, name + ".png")
        cv2.imwrite(out, cut(strip, bg, size))
        print("ok", out)
        if install:
            shutil.copyfile(out, os.path.join(UI, name + ".png"))
            print("installed", os.path.join(UI, name + ".png"))


if __name__ == "__main__":
    main()
