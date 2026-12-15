# Bake manifest: which script owns which shipped picture

Written 2026-12-15 (refactor audit TOOL-4). Re-running an old baker by accident can silently undo shipped art: several bakers write the same
`tiles/<kind>_widths` folders, and later scripts replace or patch what earlier ones baked. Machine-readable copy: `bake_manifest.py`
(`python Tools/art_pipeline/bake_manifest.py --check | --owner <script or kind> | --list`). Add a new baker to BOTH files in the same change.

## The guard

Every baker that writes into `Assets/` refuses to run unless the command line has `--i-know-this-overwrites-shipped-art`
(`bake_guard.require_ack`, exit code 2, nothing is touched). With the flag it behaves exactly as before; the flag is removed from `sys.argv`, so
positional arguments keep their places. `patch_clam_widths.py` and `even_widths.py` need no flag when you give them a review folder as argument
(they write copies there, not into Assets).

    python Tools/art_pipeline/bake_fc9_platforms.py --i-know-this-overwrites-shipped-art [kind ...]

## Platform pieces (Assets/Art/Regions/region_00N_*/tiles)

Order matters. Newer scripts win; a re-run of an earlier one restores older art.

| Order | Script | Owns | Notes |
|---|---|---|---|
| 1 | `slice_width_sheet.py` | plain width slabs `reg00N_widths` | then `even_widths.py` for regions 2, 3, 5 (run it again after any re-slice of 2 or 3) |
| 2 | `bake_specials.py` | crumble, moving, bounce | built on the plain slabs |
| 3 | `bake_region1..5_new_platforms.py` | the seven level kinds of each region | R1 `seesaw`, R5 `bambooflick`, `koistone` 2 u pieces come from `narrow_fb4.py` (a library, called by these bakers) |
| 4 | `bake_region1..5_fc6_platforms.py`, `bake_region1_fc6b_platforms.py` | Final Change 6 kinds (below) | also bake kinds that step 5 replaces |
| 5 | `bake_fc9_platforms.py` | `dragonflydart`, `fogpuffdrift`, `moonjellychain`, `undertowpad`, `splittingpier`, `sugarglassledge` | the LAST word for these six; never run step 4 for them afterwards |
| 6 | `bake_pinwheel_wheel.py` | R4 `pinwheelgust` frame B and `Art/Fc6/r4/pinwheel_wheel.png` | run after `bake_region4_new_platforms.py` |
| 6 | `patch_clam_widths.py` | R3 `clamshellpad` w3 and w4 | never re-run `bake_region3_new_platforms.py clamshellpad` afterwards |

Kind owners (region: script): R1 hivelift, dandelion, thornbush, ladybug, seesaw, windpetal, snapdaisy = new_platforms; dewdropmirrorleaf = fc6; cloverswap = fc6b;
dragonflydart = fc9. R2 the seven new kinds = new_platforms; teetercap = fc6; fogpuffdrift = fc9. R3 surfboostwave, sandcastlestep, sinkingraft, turtleshuttle,
kelptangle, pufferfishpad = new_platforms; clamshellpad = new_platforms then patch_clam_widths; seafoampad = fc6; moonjellychain, undertowpad, splittingpier = fc9.
R4 candybowl, flossglide, fizzvent, licoricebelt, taffystretch, jellywobble = new_platforms; pinwheelgust = new_platforms then bake_pinwheel_wheel; meltingscoop,
caramelmagnet, soursprinklercannon = fc6; sugarglassledge = fc9. R5 the seven new kinds = new_platforms; waterbambootipper, prayerscrollrunner, toriilintel,
incensemistbank = fc6.

## Other pictures from bakers

| Script | Writes |
|---|---|
| `bake_fc6_parts.py` | `Assets/Resources/Art/Fc6/r<N>/` overlay parts |
| `bake_fc6_batch7.py` | `Art/Fc6/rings`, `Art/Fc6/shelter`, `Art/Ui/icon_rival_*` |
| `bake_fc6b_icons.py` | `icon_special_{nowall,nopowerups,onelife,keepmoving}` |
| `bake_fc9_icons.py` | `icon_special_{skyhoops,sprintrest,rivalrace}`, `icon_reset`, `icon_restore`, `icon_help_again`, `icon_help` |

## Single-source pictures (never delete these scripts as "dead")

These scripts are not guarded (they are small or write to one named place) but each is the only source of a shipped picture.

| Picture | Script |
|---|---|
| `Art/Ui/gameplay_<mode>.png` (owner pick, set B) | `finish_gameplay_icons_b.py --install` |
| `Art/Ui/lb_*.png`, `lb_frame_top`, `lb_frame_body` | `process_leaderboard_ui.py`, then `split_lb_frame.py` |
| `Art/Ui/help_frame_tall.png` | `make_help_frame_tall.py` |
| `Art/PowerUps/pw_*.png` | `slice_powerup_icons.py` |
| `Art/Power/flight_wings.png` | `key_flight_wings.py` |
| `Assets/Art/UI/ui_close_icon`, `ui_popup_frame` | `process_close_icon.py`, `process_popup_frame.py` |
| `Art/HeroSheet/*` | `process_hero_sheet.py` |
| hero parts `Resources/Characters/*` | `cut_region1_heroes.py`, `cut_polygon_character.py` |
| world map | `build_world_map.py`, `map_seam.py` |
| Tier 1 art and the general UI kit | `process_art.py`, `cut_icon.py` |
| notification icons | `make_notification_icons.py` |
| menu loop `loop.wav`, region music and sfx | `Tools/music_gen/compose_menu_themes.py`, `Tools/audio_gen/make_music.py` |

## Every guarded script (full names)

| Script | What it writes |
|---|---|
| `bake_fc6_batch7.py` | Art/Fc6 rings, shelter roofs, Art/Ui icon_rival_* |
| `bake_fc6_parts.py` | Assets/Resources/Art/Fc6/r<N>/ overlay parts |
| `bake_fc6b_icons.py` | Art/Ui icon_special_{nowall,nopowerups,onelife,keepmoving} |
| `bake_fc9_icons.py` | Art/Ui icon_special_{skyhoops,sprintrest,rivalrace,...}, icon_reset/restore/help_again/help |
| `bake_fc9_platforms.py` | Final Change 6 batch 9 re-picks, the LAST word for six kinds (see KIND_OWNERS) |
| `bake_pinwheel_wheel.py` | R4 pinwheelgust frame B and Art/Fc6/r4/pinwheel_wheel.png; run after bake_region4_new_platforms.py |
| `bake_region1_fc6_platforms.py` | R1 Final Change 6: dewdropmirrorleaf (+ a dragonflydart that fc9 replaces) |
| `bake_region1_fc6b_platforms.py` | R1 Final Change 6: cloverswap |
| `bake_region1_new_platforms.py` | R1 level platforms (seven kinds), tiles/<kind>_widths |
| `bake_region2_fc6_platforms.py` | R2 Final Change 6: teetercap (+ a fogpuffdrift that fc9 replaces) |
| `bake_region2_new_platforms.py` | R2 level platforms (seven kinds) |
| `bake_region3_fc6_platforms.py` | R3 Final Change 6: seafoampad (+ moonjellychain, splittingpier, undertowpad that fc9 replaces) |
| `bake_region3_new_platforms.py` | R3 level platforms (seven kinds); clamshellpad is patched afterwards by patch_clam_widths.py |
| `bake_region4_fc6_platforms.py` | R4 Final Change 6: meltingscoop, caramelmagnet, soursprinklercannon (+ a sugarglassledge that fc9 replaces) |
| `bake_region4_new_platforms.py` | R4 level platforms (seven kinds); pinwheelgust frame B is overwritten, re-run bake_pinwheel_wheel.py after |
| `bake_region5_fc6_platforms.py` | R5 Final Change 6: waterbambootipper, prayerscrollrunner, toriilintel, incensemistbank |
| `bake_region5_new_platforms.py` | R5 level platforms (seven kinds) |
| `bake_specials.py` | crumble / moving / bounce platforms from the plain width slabs plus overlay parts |
| `even_widths.py` | regular widths of regions 2, 3, 5 (equal slab thickness); run again after slice_width_sheet.py for region 2 or 3 |
| `patch_clam_widths.py` | R3 clamshellpad w3/w4 pieces (shorter than the baked ones); never re-run bake_region3_new_platforms.py clamshellpad after it |
| `slice_width_sheet.py` | regular (plain) platform widths of a region, tiles/reg00N_widths |

## Shared libraries of the bakers (refactor Phase 3, 2026-12-15)

Not bakers (they write nothing into Assets by themselves); the bakers above call them. Output of every baker was proven byte-identical (SHA-256 of every PNG and json, run in a scratch copy of the repo, never in Assets) before and after the refactor.

| Module | What it is |
|---|---|
| `Tools/toolpaths.py` | repo paths (ROOT, Assets/Art, Resources/Art, Art/_candidates), `use_pylibs()` (E:/pylibs or `FLUFFY_PYLIBS`), `PLATFORM_PPU` 167, region registry (`region_dir(n)`, `reg_prefix(n)` zero-padded to 3 digits, so region 10 and up work) |
| `bake_harness.py` | contact sheet, art QA and the bake-or-reuse main loop of the region bakers; per-region look is passed in |
| `platform_pieces.py` | the one piece writer: file names, padded centred piece, `platform_set.json`, clearing a kind folder |
| `sheet_clean.py` | halo removal, number-label / divider / speck removal and row splitting of generated sheets, thresholds as arguments |
| `art_cut.py` | border / corner key colour, trim, resample, disk, colour bleed |
