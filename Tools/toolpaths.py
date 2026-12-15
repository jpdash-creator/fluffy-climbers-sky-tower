"""Shared paths and constants of every script under Tools/ (audit TOOL-8). Stdlib only.

Generic piece: knows the repo layout (Assets/Art, Assets/Resources/Art, Art/_candidates, Content, Tools) and nothing about the game's art
or content. Hooks (all optional, environment variables): FLUFFY_PYLIBS = extra site-packages folder for numpy/scipy/Pillow
(default E:/pylibs when that folder exists, where SciPy lives on the owner's machine); every path derives from this file's location, so the
scripts work from any checkout or worktree.

    sys.path.insert(0, <Tools dir>)    # scripts below Tools/ add their parent once; scripts in Tools/ itself need nothing
    import toolpaths
    toolpaths.use_pylibs()             # BEFORE importing numpy/scipy/PIL
    toolpaths.ROOT, toolpaths.ART_ASSETS, toolpaths.CANDIDATES, toolpaths.region_dir(3), toolpaths.reg_prefix(3)
"""
import glob
import os
import sys

TOOLS = os.path.dirname(os.path.abspath(__file__))
ROOT = os.path.dirname(TOOLS)                                   # the repo (checkout) root
ASSETS = os.path.join(ROOT, "Assets")
ART_ASSETS = os.path.join(ASSETS, "Art")                        # source art built into Addressables
RESOURCES_ART = os.path.join(ASSETS, "Resources", "Art")        # art loaded through Resources
REGIONS_ART = os.path.join(ART_ASSETS, "Regions")
CANDIDATES = os.path.join(ROOT, "Art", "_candidates")           # raw sheets (outside Unity)
CONTENT = os.path.join(ROOT, "Content")

PLATFORM_PPU = 167.0   # pixels per world unit of every baked platform piece (the width slabs; one value for all bakers)

PYLIBS_DEFAULT = "E:/pylibs"


def use_pylibs():
    """Puts the extra library folder first on sys.path (once). Call before importing numpy, scipy or PIL."""
    p = os.environ.get("FLUFFY_PYLIBS") or PYLIBS_DEFAULT
    if p not in sys.path and os.path.isdir(p):
        sys.path.insert(0, p)


# ---- region registry: file names carry the region number zero-padded to 3 digits (region_001_..., reg001_...), so region 10 and up work ----
def region_prefix(n):
    """'region_003' for region 3 (the art folder prefix)."""
    return "region_%03d" % n


def reg_prefix(n):
    """'reg003' for region 3 (the file prefix of baked pieces)."""
    return "reg%03d" % n


def region_dir_name(n):
    """Folder name under Assets/Art/Regions of region n (for example 'region_003_sunny_beach'); KeyError when none exists."""
    hits = sorted(glob.glob(os.path.join(REGIONS_ART, region_prefix(n) + "_*")))
    hits = [h for h in hits if os.path.isdir(h)]
    if not hits:
        raise KeyError("no folder %s_* under %s" % (region_prefix(n), REGIONS_ART))
    return os.path.basename(hits[0])


def region_dir(n):
    """Full path of the art folder of region n."""
    return os.path.join(REGIONS_ART, region_dir_name(n))


def region_tiles_dir(n):
    return os.path.join(region_dir(n), "tiles")
