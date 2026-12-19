# Coverage: stars, clears, unlocks, gems (2026-12-19)

New file: `Assets/_Game/Tests/EditMode/StarClearUnlockMatrixTests.cs` (EditMode, written without a Unity run; compile and run still to do).
Rules under test: CLAUDE.md "Progress per Gameplay setting", "Gem levels", "Special level types"; code `ProgressService.FailedRuns.cs`, `SaveData.cs` (LevelProgress), `Rewards.cs`.

## Audit of the existing tests (before this file)

| Area | Existing tests | Gap |
|---|---|---|
| Star OR per setting, aggregate fields | `EconomyTests` (per-setting arrays, JSON strings, clamp), `FailedRunTests.StarsNeverAddTwiceAndStayWithinThree` | no order independence, no 30-run mix, no bits above 3, nothing on `AddStars` / `StarOnlyModes` (grep: zero hits in tests) |
| Failed 0-1 star = no clear, 2+ = clear | `FailedRunTests` (levels 1 and 5, setting 0) | no full 0..3 x failed/completed x cleared-before matrix, no non-contiguous masks (5, 6), no star-only flag checks |
| Next level unlock | `FailedRunTests.TwoStars...`, `EconomyTests.EverySettingHasItsOwnPath...` | not along all 24 transitions, not for each clear kind, not for completed 0-1 stars |
| Next region | `FailedRunTests` 25th level (region 1 -> 2 only), `EconomyTests` (completed runs) | pairs 2->3, 3->4, 4->5 missing; region 5 -> 6 missing; no hole / double unlock / preview-names-region per pair |
| Caps 75 / 375 / 1875 | `EconomyTests` partly (3 stars x few levels) | no full region x 5 settings, no all five regions |
| Gems | `EconomyTests` (level 5 of region 1, hero rarity) | only region 1 level 5; no failed-2-star gems, no per region/level matrix, no collectible-gem anti-tamper, no never-twice across kinds and settings |
| Hero milestone bonus | `EconomyTests` level 5 | not for failed clears, not levels 10..25, not other regions |
| Special level types | `GameplayTests` (placement), `SpecialLevelTests` (sim) | no economy/clear rule over real special levels |
| Save round trip / old saves / cloud | `EconomyTests` JSON strings, `AccountTests`, `CloudSaveCompletenessTests` | no `starOnly` round trip, no old-save cases, no fingerprint vs stars, no envelope with star-only |

## New tests (StarClearUnlockMatrixTests)

Stars: order independence (6 permutations), 30 mixed runs, bits above 3, failed-then-completed, completed-then-failed, mode clamp, LevelProgress state machine (`AddStars`/`AddClear`/`StarOnlyModes`, legacy aggregate), per-setting independence (5 settings, mixed result kinds).
Clear matrix: completed/failed x stars 0..3 x cleared-before (16 cases): clear flag, ClearsIn, stars, next level, star-only flag; all two-star masks.
Next level: all 24 transitions in region 1 for the 6 clearing kinds; 4 non-clearing masks never open; preview side-effect free.
Next region: pairs 1->2 .. 4->5 x 6 clearing kinds (24 cases); region 5 level 25 (6 kinds, no region 6, no throw); region 6 levels locked everywhere; negatives (masks 0/1/2/4 repeated, 24 in two settings, star-only 25th, hole at level 12, region already open by gems or another setting).
Caps: region 1 = 75 per setting, 375 over 5; five regions x 5 settings x 25 levels via failed 3-star runs = 1875, unlock chain, 4 unlocked regions.
Pills: n/25 excludes star-only levels, n/75, wallet and world-map sums after failed runs.
Gems: fixed gems per level 5/10/15/20/25 in each region for all 6 clear kinds x gems taken (0, all, more than held); 0/1-star failed pay none and a later completion still pays; once per level in every order and across settings; hero bonus once, Common on all milestone levels and non-milestone zero, every rarity on a failed clear; non-gem levels pay nothing.
Special levels: every real special level of regions 1-5 (40, all 7 types): failed 2 stars clears and opens next, failed 0/1 does not, completed clears.
Save: `starOnly` and per-setting arrays in the JSON and after reload (incl. removal of the flag), pre-12-19 save with stars and no `starOnly` (stars imply a clear), counts-only entry, damaged arrays, cloud envelope round trip and adoption, `SaveSync.Fingerprint` follows stars.

## Open gaps / suspected issues

1. **Legacy-only entries** (`stars`/`starMask`/`clears`, no per-setting arrays) hold NOTHING (documented in `SaveData.cs`; the task text says "old saves count as Relaxed"). Test `ALegacyOnlyEntryWithoutPerSettingArraysHoldsNothing` pins the code. If the owner wants a Relaxed migration, the code needs one.
2. `SaveSync.Fingerprint` counts stars only, not clears: a clear without new stars (e.g. completing with 0 stars in another setting) changes `Summarize.LevelsCleared` only if it is the level's first clear in ANY setting, so such a change is invisible to the sync check (minor).
3. A failed 0-1 star run drops the gems it picked up (no clear, nothing paid, nothing remembered); the level later still pays them on the first completion. Pinned as intended by the rules text ("failed with 0-1 star ... no gems").
4. Not covered here: Endless / Time Attack stars (no stars there), `RunPayRates` coin percents (other agents), UI pills in PlayMode.
