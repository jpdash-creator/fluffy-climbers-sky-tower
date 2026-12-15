"""Sheet cleaning and row splitting shared by the platform bakers (audit TOOL-3). Needs numpy and scipy (toolpaths.use_pylibs() first).

Generic piece: operates on the flat-background sheets the platform bakers cut their rows from, and knows no region, sheet name or kind. Each
function takes the thresholds that differ between regions as arguments (the per-region configuration lives in the baker that calls it).

  remove_halo      drop shadows and sticker halos connected to the keyed background (low colour spread, darker than the key), never coloured art
  remove_specks    number labels at the left margin, divider lines and tiny loose marks, by connected component
  split_rows       rows as big connected painted objects; smaller loose parts join the nearest row or are dropped

Hooks: remove_halo/remove_specks edit the RGBA array in place; split_rows gets `finish_row` (what the baker does with each cropped row).
"""
import numpy as np
from scipy import ndimage as ndi


def remove_halo(rgba, rgb, bg, *, spread_max=0.18, k_lo=0.24, k_hi=1.1, grow=1, keep_spread=0.30):
    """Clears alpha of shadow / halo pixels that touch the keyed background. bg is the key colour of the sheet. Returns (spread, k, clear) for callers
    that go on with the same measurements."""
    f = rgb.astype(np.float32)
    ratio = f / bg[None, None, :]
    k = ratio.mean(axis=2)
    spread = ratio.max(axis=2) - ratio.min(axis=2)
    clear = rgba[:, :, 3] == 0
    shadowish = (spread < spread_max) & (k > k_lo) & (k < k_hi)
    lab, _ = ndi.label(shadowish | clear)
    edge_labs = np.unique(lab[clear])
    edge_labs = edge_labs[edge_labs != 0]
    gone = np.isin(lab, edge_labs) & ~clear
    gone = ndi.binary_dilation(gone, iterations=grow)
    gone &= ~(spread > keep_spread)          # never remove coloured art
    rgba[gone, 3] = 0
    return spread, k, clear


def remove_specks(rgba, *, label_edge=150, label_area=8000, line_h=14, line_w=600, min_area=40):
    """Removes connected components that are number labels (right edge left of label_edge px, area below label_area), divider lines
    (height below line_h and width above line_w) or specks (area below min_area)."""
    op = rgba[:, :, 3] > 128
    lab2, n = ndi.label(op, structure=np.ones((3, 3)))
    for i, sl in enumerate(ndi.find_objects(lab2), start=1):
        h, w = sl[0].stop - sl[0].start, sl[1].stop - sl[1].start
        area = int((lab2[sl] == i).sum())
        kill = (sl[1].stop < label_edge and area < label_area) or (h < line_h and w > line_w) or area < min_area
        if kill:
            rgba[sl][lab2[sl] == i] = 0
    return rgba


def split_rows(rgba, finish_row, near=20, minmain=15000, report=False):
    """Rows as connected painted objects of at least minmain px (top to bottom); smaller parts (a hammer head, dust, bubbles) join the nearest row
    within `near` px, specks are dropped. finish_row(crop) is the baker's own last step for each row."""
    op = rgba[:, :, 3] > 128
    lab, n = ndi.label(ndi.binary_dilation(op, iterations=2), structure=np.ones((3, 3)))
    objs = ndi.find_objects(lab)
    area = ndi.sum(op, lab, range(1, n + 1))
    mains = [i for i in range(n) if area[i] >= minmain]
    mains.sort(key=lambda i: (objs[i][0].start + objs[i][0].stop) / 2)
    owner = {i: i for i in mains}
    for i in range(n):
        if i in owner or area[i] < 300:
            continue
        sl = objs[i]

        def gap(j):
            sj = objs[j]
            dy = max(0, sj[0].start - sl[0].stop, sl[0].start - sj[0].stop)
            dx = max(0, sj[1].start - sl[1].stop, sl[1].start - sj[1].stop)
            return dx * dx + dy * dy
        j = min(mains, key=gap)
        if gap(j) < near * near:
            owner[i] = j
        elif report:
            print("   (dropped loose part area %d at %s)" % (area[i], (sl[1].start, sl[0].start)))
    rows = []
    for m in mains:
        keep = np.isin(lab, [i + 1 for i, o in owner.items() if o == m]) & op
        a = rgba.copy()
        a[~keep, 3] = 0
        ys, xs = np.nonzero(keep)
        a = a[ys.min():ys.max() + 1, xs.min():xs.max() + 1]
        rows.append(finish_row(a))
    return rows
