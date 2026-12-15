"""Copies the economy tables the game reads at run time from Content/economy/ (the editable source) to Assets/Resources/Content/economy/ (what Resources.Load sees).

    python Tools/content_cli/sync_economy.py          # copy (and write the .meta files Unity needs)
    python Tools/content_cli/sync_economy.py --check  # exit 1 when a copy is missing or differs (content.py validate runs this)

The list below is THE list of runtime economy files; add a name here when a new table is read through ContentTexts (Assets/_Game/Economy/Catalog.cs).
Generated files (gen_bundles.py writes its own copy of bundles.json) are not in this list.
"""
import hashlib
import os
import shutil
import sys

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
SRC = os.path.join(ROOT, "Content", "economy")
DST = os.path.join(ROOT, "Assets", "Resources", "Content", "economy")

RUNTIME_FILES = [
    "powerups", "subscriptions", "rewards", "region_goals",
    "chests", "hero_prices", "bundle_cards",
    "gem_packs", "coin_packs",
]

TEXT_META = "fileFormatVersion: 2\nguid: %s\nTextScriptImporter:\n  externalObjects: {}\n  userData: \n  assetBundleName: \n  assetBundleVariant: \n"
FOLDER_META = "fileFormatVersion: 2\nguid: %s\nfolderAsset: yes\nDefaultImporter:\n  externalObjects: {}\n  userData: \n  assetBundleName: \n  assetBundleVariant: \n"


def guid(name):
    return hashlib.md5(("fluffy-economy-resource:" + name).encode("utf-8")).hexdigest()


def read_bytes(path):
    with open(path, "rb") as f:
        return f.read()


def problems():
    """Names of the copies that are missing or differ from the source."""
    bad = []
    for name in RUNTIME_FILES:
        src = os.path.join(SRC, name + ".json")
        dst = os.path.join(DST, name + ".json")
        if not os.path.exists(src):
            bad.append("%s: source Content/economy/%s.json is missing" % (name, name))
        elif not os.path.exists(dst):
            bad.append("%s: copy Assets/Resources/Content/economy/%s.json is missing (run sync_economy.py)" % (name, name))
        elif read_bytes(src) != read_bytes(dst):
            bad.append("%s: copy Assets/Resources/Content/economy/%s.json differs from the source (run sync_economy.py)" % (name, name))
        elif not os.path.exists(dst + ".meta"):
            bad.append("%s: %s.json.meta is missing (run sync_economy.py)" % (name, name))
    return bad


def sync():
    os.makedirs(DST, exist_ok=True)
    folder_meta = DST + ".meta"
    if not os.path.exists(folder_meta):
        with open(folder_meta, "w", newline="\n") as f:
            f.write(FOLDER_META % guid("folder"))
    for name in RUNTIME_FILES:
        shutil.copyfile(os.path.join(SRC, name + ".json"), os.path.join(DST, name + ".json"))
        meta = os.path.join(DST, name + ".json.meta")
        if not os.path.exists(meta):
            with open(meta, "w", newline="\n") as f:
                f.write(TEXT_META % guid(name))
    print("synced %d economy files to %s" % (len(RUNTIME_FILES), os.path.relpath(DST, ROOT)))


if __name__ == "__main__":
    if "--check" in sys.argv:
        bad = problems()
        for b in bad:
            print("ERROR", b)
        sys.exit(1 if bad else 0)
    sync()
