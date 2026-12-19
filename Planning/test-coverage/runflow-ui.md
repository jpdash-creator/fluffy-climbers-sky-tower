# Failed level run: test coverage (run flow and UI), 2026-12-19

## Matrix: rule x existing test x new test

| Rule | Existing | New |
|---|---|---|
| Paid once on leaving, not at the fall | `FailedLevelRunTests.AFailedLevelRunIsNotPaid...` (stars 0, 12 floors only) | `FailedLevelFlowMatrixTests.FallingWithZeroToThreeStars...` (stars 0..3 x floors 3, 12), `FloorBoundaries...` (4/5/10/11) |
| Percent table (first / cleared) | `FailedLevelSettlementTests` (0 stars floors 7/11, 3 stars) | `FailedLevelSettlementMatrixTests.PreviewPercentAndCoins...` (stars x floors 0/4/5/10/11 x cleared), pinned region-1 coins, all 5 settings |
| Too short = no coins, no paid run | `ZeroStarsUnderFiveFloors...`, `AFallUnderFiveFloors...` | `ATooShortRunIsNoPaidRun...`, flow `ThePopupOfAShortZeroStarRun...` |
| Exit paths | Retry via StartRun, scene destroy not covered | Retry (Hud.OnRetry), Home (Hud.OnMenu), back key (rc.Back), OnApplicationQuit (reflection), scene destroy, double retry, quit twice then destroy |
| Shop does not settle | none | `TheShopOpensInsideTheRunAndDoesNotSettle` |
| Revive | revive then complete | + revive then fail again (once, final stars), leave from the Get-ready pause after a revive, revive then complete |
| Special types (7) x regions | none | one test per type, regions 1, 2, 3, 5 with stars 3/2/0/1 |
| Regions 2 and 5 regular | none | `RegularLevelsOfRegionsTwoAndFive...` |
| Clear, next level, next region | none | EditMode (2 stars clears, 1 does not, per setting, last level opens region 2, gem level first clear gems once) + flow last-level test |
| 10 paid runs a day | economy tests only | settlement (11th pays 0, per setting and per level) + flow limit note in the real pop-up |
| Stash: damaged / partial / old / unknown / locked / overwrite / idempotent / discard | damaged JSON, one round trip | `FailedLevelSettlementMatrixTests` (12 garbage strings, partial, extra fields, unknown level, 3 locked levels, region 2, two stashes, null progress) |
| Stash survives restart | EditMode only | flow `TheStashOfAFallSurvivesARestart...` |
| NoteText wording | 4 cases | every stars x percent 15/25/50/75 x clear x gained combination exact, limit, too short, both |
| Preview mapping | partial | every FailedRunInfo field |
| Endless / Time Attack unaffected | `EndlessSettlement` tests | no failed-level stash, own stash used, coins settle as before |
| Layout | `CriticalUxLayoutTests.FailedLevel` (a few infos) | `CriticalUxLayoutTests.FailedLevelMatrix.cs`: 32 text variants x 4 aspects x {100, 130 percent} x {right, left hand}, note text equals `NoteText(info)` |
| SafeExit | 3 tests | `SafeExitMatrixTests`: no progress, throwing device, twice, flag set before Terminate, Reset, stash untouched |

## Gaps left
- The real `SafeExit.EndProcess` (Application.Quit / Android kill) is not run in tests; only the Terminate seam is.
- `GameSession.Reset + EnsureInit` recovery uses the file save store, so it is not run in a test (would touch the real save); the restart is simulated with a fresh `ProgressService` plus `Recover`.
- The leaderboard upload and the run record of a failed 2+ star run (RecordRun with `Failed = true`) are not asserted in PlayMode.
- Ad interstitial counting on the Retry / Home exits is not asserted here.
- Server-side replay of failed runs is outside these files.

## Suspected bugs / things to watch when the suites run
- `FailedLevelSettlement.Recover(null)` keeps the stash (intended); `Recover` for an unknown or locked level returns true with nothing paid (asserted as no-throw, no coins, stash forgotten).
- If RoundToTen(225) / (115) do not round half up the pinned coin test `RegionOneCoinsArePinnedForTheFourStarCounts` will say so (expected 120 and 230).
- Not run (Unity run in progress): all expectations are from reading the code.
