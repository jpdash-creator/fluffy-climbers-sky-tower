"""Shared key-colour and cutting helpers of the art scripts (audit TOOL-5). Needs numpy and Pillow (scipy only inside bleed_colour).

Generic piece: image maths only, no game or region names. Used by process_art.py (sheet keying), cut_icon.py (icon cutting) and the platform bakers
(trim, resample, structuring element, colour bleed). Hooks: every function takes its thresholds as arguments, the callers keep their own numbers
(for example the alpha threshold 24 of the platform bakers and the corner size 30 of cut_icon).
"""
import numpy as np
from PIL import Image


def border_median(arr, strip=4):
    """Median colour of the outer `strip` pixel frame of an H x W x 3 array (the flat background of a generated sheet)."""
    border = np.concatenate([arr[:strip].reshape(-1, 3), arr[-strip:].reshape(-1, 3), arr[:, :strip].reshape(-1, 3), arr[:, -strip:].reshape(-1, 3)])
    return np.median(border, axis=0)


def corner_median(img, size=30):
    """Median colour of the four size x size corners of an H x W x 3 array (an icon painted on a flat background)."""
    corners = np.concatenate([img[:size, :size].reshape(-1, 3), img[:size, -size:].reshape(-1, 3), img[-size:, :size].reshape(-1, 3), img[-size:, -size:].reshape(-1, 3)])
    return np.median(corners, axis=0)


def resample(a, f):
    """RGBA array scaled by the factor f with Lanczos (at least 1 px each way)."""
    im = Image.fromarray(a)
    return np.asarray(im.resize((max(1, round(im.width * f)), max(1, round(im.height * f))), Image.LANCZOS))


def trim(a, thr=24):
    """Crops an RGBA array to the pixels whose alpha is above thr."""
    ys, xs = np.nonzero(a[:, :, 3] > thr)
    return a[ys.min():ys.max() + 1, xs.min():xs.max() + 1].copy()


def disk(r):
    """Round structuring element of radius r (for binary morphology)."""
    yy, xx = np.mgrid[-r:r + 1, -r:r + 1]
    return (xx * xx + yy * yy) <= r * r + r * 0.5


def bleed_colour(a, protect=None):
    """Transparent pixels take the colour of the nearest opaque pixel (no grey key colour left in the RGB, so the downscale cannot make a halo)."""
    from scipy import ndimage as ndi
    op = a[:, :, 3] >= 128
    if protect is not None:
        op = op & ~protect
    idx = ndi.distance_transform_edt(~op, return_distances=False, return_indices=True)
    out = a.copy()
    out[:, :, :3] = a[idx[0], idx[1], :3]
    out[op, :3] = a[op, :3]
    return out
