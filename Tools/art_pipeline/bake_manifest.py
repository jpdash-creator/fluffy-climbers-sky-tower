"""Bake manifest: which script OWNS each shipped picture family (stdlib only). Human version: BAKE_MANIFEST.md (same folder).

    python Tools/art_pipeline/bake_manifest.py --check             # consistency check, exit code 1 on a problem
    python Tools/art_pipeline/bake_manifest.py --owner <script|kind>   # who owns it, what to re-run afterwards
    python Tools/art_pipeline/bake_manifest.py --list

The check fails when (1) a baker script in this folder is not listed, (2) a listed script is missing, (3) a script listed as guarded does not call
bake_guard.require_ack, (4) two entries claim the same (region, kind) as owner, (5) BAKE_MANIFEST.md does not mention a listed script.
Add a new baker here AND in BAKE_MANIFEST.md in the same change.
"""
import glob
import os
import re
import sys

HERE = os.path.dirname(os.path.abspath(__file__))

# script -> (guarded, what it writes). guarded = refuses to run without bake_guard.FLAG.
SCRIPTS = {
    "bake_region1_new_platforms.py": (True, "R1 level platforms (seven kinds), tiles/<kind>_widths"),
    "bake_region2_new_platforms.py": (True, "R2 level platforms (seven kinds)"),
    "bake_region3_new_platforms.py": (True, "R3 level platforms (seven kinds); clamshellpad is patched afterwards by patch_clam_widths.py"),
    "bake_region4_new_platforms.py": (True, "R4 level platforms (seven kinds); pinwheelgust frame B is overwritten, re-run bake_pinwheel_wheel.py after"),
    "bake_region5_new_platforms.py": (True, "R5 level platforms (seven kinds)"),
    "bake_region1_fc6_platforms.py": (True, "R1 Final Change 6: dewdropmirrorleaf (+ a dragonflydart that fc9 replaces)"),
    "bake_region1_fc6b_platforms.py": (True, "R1 Final Change 6: cloverswap"),
    "bake_region2_fc6_platforms.py": (True, "R2 Final Change 6: teetercap (+ a fogpuffdrift that fc9 replaces)"),
    "bake_region3_fc6_platforms.py": (True, "R3 Final Change 6: seafoampad (+ moonjellychain, splittingpier, undertowpad that fc9 replaces)"),
    "bake_region4_fc6_platforms.py": (True, "R4 Final Change 6: meltingscoop, caramelmagnet, soursprinklercannon (+ a sugarglassledge that fc9 replaces)"),
    "bake_region5_fc6_platforms.py": (True, "R5 Final Change 6: waterbambootipper, prayerscrollrunner, toriilintel, incensemistbank"),
    "bake_fc9_platforms.py": (True, "Final Change 6 batch 9 re-picks, the LAST word for six kinds (see KIND_OWNERS)"),
    "bake_pinwheel_wheel.py": (True, "R4 pinwheelgust frame B and Art/Fc6/r4/pinwheel_wheel.png; run after bake_region4_new_platforms.py"),
    "patch_clam_widths.py": (True, "R3 clamshellpad w3/w4 pieces (shorter than the baked ones); never re-run bake_region3_new_platforms.py clamshellpad after it"),
    "even_widths.py": (True, "regular widths of regions 2, 3, 5 (equal slab thickness); run again after slice_width_sheet.py for region 2 or 3"),
    "slice_width_sheet.py": (True, "regular (plain) platform widths of a region, tiles/reg00N_widths"),
    "bake_specials.py": (True, "crumble / moving / bounce platforms from the plain width slabs plus overlay parts"),
    "bake_fc6_parts.py": (True, "Assets/Resources/Art/Fc6/r<N>/ overlay parts"),
    "bake_fc6_batch7.py": (True, "Art/Fc6 rings, shelter roofs, Art/Ui icon_rival_*"),
    "bake_fc6b_icons.py": (True, "Art/Ui icon_special_{nowall,nopowerups,onelife,keepmoving}"),
    "bake_fc9_icons.py": (True, "Art/Ui icon_special_{skyhoops,sprintrest,rivalrace,...}, icon_reset/restore/help_again/help"),
}

# Owners of a platform kind: (region, kind) -> script that has the last word. narrow_fb4.py is a library of the R1 and R5 bakers (2 u pieces), not a baker.
KIND_OWNERS = {}
for _r, _s, _kinds in (
    (1, "bake_region1_new_platforms.py", "hivelift dandelion thornbush ladybug seesaw windpetal snapdaisy"),
    (1, "bake_region1_fc6_platforms.py", "dewdropmirrorleaf"),
    (1, "bake_region1_fc6b_platforms.py", "cloverswap"),
    (1, "bake_fc9_platforms.py", "dragonflydart"),
    (2, "bake_region2_new_platforms.py", "squishcap sproutlift pufffloat fairyring orbitcap dizzyspores sporepop"),
    (2, "bake_region2_fc6_platforms.py", "teetercap"),
    (2, "bake_fc9_platforms.py", "fogpuffdrift"),
    (3, "bake_region3_new_platforms.py", "surfboostwave sandcastlestep sinkingraft turtleshuttle kelptangle pufferfishpad"),
    (3, "patch_clam_widths.py", "clamshellpad"),
    (3, "bake_region3_fc6_platforms.py", "seafoampad"),
    (3, "bake_fc9_platforms.py", "moonjellychain undertowpad splittingpier"),
    (4, "bake_region4_new_platforms.py", "candybowl flossglide fizzvent licoricebelt taffystretch jellywobble"),
    (4, "bake_pinwheel_wheel.py", "pinwheelgust"),
    (4, "bake_region4_fc6_platforms.py", "meltingscoop caramelmagnet soursprinklercannon"),
    (4, "bake_fc9_platforms.py", "sugarglassledge"),
    (5, "bake_region5_new_platforms.py", "bambooflick lanternlift koistone swingplank pagodaridge malletsmash rollinglog"),
    (5, "bake_region5_fc6_platforms.py", "waterbambootipper prayerscrollrunner toriilintel incensemistbank"),
):
    for _k in _kinds.split():
        assert (_r, _k) not in KIND_OWNERS, (_r, _k)
        KIND_OWNERS[(_r, _k)] = _s

# Pictures that are not made by a baker above but still have exactly one owner (so they are never deleted as dead).
OTHER_OWNERS = {
    "Assets/Resources/Art/Ui/gameplay_<mode>.png": "finish_gameplay_icons_b.py --install",
    "Assets/Resources/Art/Ui/lb_*.png": "process_leaderboard_ui.py, then split_lb_frame.py for lb_frame_top / lb_frame_body",
    "Assets/Resources/Art/Ui/help_frame_tall.png": "make_help_frame_tall.py",
    "Assets/Resources/Art/PowerUps/pw_*.png": "slice_powerup_icons.py",
    "Assets/Resources/Art/Power/flight_wings.png": "key_flight_wings.py",
    "Assets/Art/UI/ui_close_icon/ui_close_icon_01.png": "process_close_icon.py",
    "Assets/Art/UI/ui_popup_frame/ui_popup_frame_01.png": "process_popup_frame.py",
    "Assets/Resources/Art/HeroSheet/*": "process_hero_sheet.py",
    "Assets/Resources/Characters/*": "cut_region1_heroes.py, cut_polygon_character.py",
    "Art/Map segments -> world map pages": "build_world_map.py (map_seam.py scores seams)",
    "Assets/Resources/Art/* general (regions, props, UI kit, 66 Tier 1 assets)": "process_art.py",
    "Assets/Resources/Art/Ui/icon_* single icons": "cut_icon.py",
    "Assets/Plugins/Android/FluffyNotifications.androidlib drawables": "make_notification_icons.py",
    "Assets/Resources/Audio/music/loop.wav": "Tools/music_gen/compose_menu_themes.py (+ pitch_down_keep_tempo.py)",
    "Assets/Resources/Audio/music/region_N.ogg, sfx win/fail/fall": "Tools/audio_gen/make_music.py",
}


def scripts_on_disk():
    out = set()
    for pat in ("bake_*.py", "patch_*.py", "even_widths.py", "slice_width_sheet.py"):
        out.update(os.path.basename(p) for p in glob.glob(os.path.join(HERE, pat)))
    out -= {"bake_guard.py", "bake_manifest.py", "bake_harness.py"}   # libraries, not bakers
    return out


def check():
    errors = []
    disk = scripts_on_disk()
    for name in sorted(disk - set(SCRIPTS)):
        errors.append("baker not in the manifest: %s" % name)
    md_path = os.path.join(HERE, "BAKE_MANIFEST.md")
    md = open(md_path, encoding="utf-8").read() if os.path.exists(md_path) else ""
    if not md:
        errors.append("BAKE_MANIFEST.md is missing")
    for name, (guarded, _) in sorted(SCRIPTS.items()):
        path = os.path.join(HERE, name)
        if not os.path.exists(path):
            errors.append("listed but missing: %s" % name)
            continue
        src = open(path, encoding="utf-8").read()
        if guarded and not re.search(r"bake_guard\.require_ack\(", src):
            errors.append("not guarded (no bake_guard.require_ack call): %s" % name)
        if md and name not in md:
            errors.append("BAKE_MANIFEST.md does not mention %s" % name)
    for (region, kind), owner in sorted(KIND_OWNERS.items()):
        if owner not in SCRIPTS:
            errors.append("kind %s (region %d) is owned by an unlisted script %s" % (kind, region, owner))
    return errors


def owner(query):
    q = query.lower()
    lines = []
    for (region, kind), s in sorted(KIND_OWNERS.items()):
        if q == kind or q == s.lower():
            lines.append("region %d kind %-20s owner %s" % (region, kind, s))
    if q in {s.lower() for s in SCRIPTS}:
        guarded, what = SCRIPTS[[s for s in SCRIPTS if s.lower() == q][0]]
        lines.append("%s: %s (%s)" % (q, what, "guarded" if guarded else "not guarded"))
    for pic, o in OTHER_OWNERS.items():
        if q in o.lower() or q in pic.lower():
            lines.append("%s  <-  %s" % (pic, o))
    return lines or ["nothing known about %r" % query]


def main(argv):
    if "--check" in argv:
        errors = check()
        for e in errors:
            print("FAIL", e)
        print("bake manifest: %d scripts, %d platform kinds, %s" % (len(SCRIPTS), len(KIND_OWNERS), "OK" if not errors else "%d problem(s)" % len(errors)))
        return 1 if errors else 0
    if "--owner" in argv:
        print("\n".join(owner(argv[argv.index("--owner") + 1])))
        return 0
    if "--list" in argv:
        for name, (guarded, what) in sorted(SCRIPTS.items()):
            print("%-34s %-9s %s" % (name, "guarded" if guarded else "-", what))
        return 0
    print(__doc__)
    return 0


if __name__ == "__main__":
    sys.exit(main(sys.argv[1:]))
