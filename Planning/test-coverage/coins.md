# Coin payout test coverage (2026-12-19, final table)

Rules under test: `RunPayRates`, `FailedRunRules`, `ProgressService.FailedRuns.cs` (ApplyFailedRun / PreviewFailedRun / pay limit), `ProgressService.ApplyRun`, `RewardCalculator.Compute`, `CoinPayoutRules`.
Tests were written without a Unity run (a run was in progress): verified by reading against the real APIs only. Run `Tools/unity_tests.ps1 -Platform EditMode` (filter `CoinPayoutMatrixTests`).

## Existing tests (audit)

| File | What it covers |
|---|---|
| `Tests/EditMode/FailedRunTests.cs` (42) | Percent table by hand, region 1 Relaxed values only, floors 0/4/5/10/11 on level 1, too-short not a paid run, 10-run limit (failed, mixed with completed), next-day limit, stars OR-ed, clear at 2 stars, gems once, crown best-of, counters, region unlock at level 25 per setting (kinds 0..3) |
| `Tests/EditMode/FailedLevelSettlementTests.cs` (10) | Preview text/popup, short-run note, preview equals settlement (region 1) |
| `Tests/EditMode/EconomyTests.cs` | Completed first/repeat region 1, `Compute` for regions 1-5 first clear, wallet saturation, hero bonus (milestone) |
| `Tests/Simulation/GemCoinEconomyTests.cs`, `SettingBonusTests.cs`, `GemLevelAndRegionFactorTests.cs` | `CoinPayoutRules` arithmetic (factor, setting bonus, x1.5, rounding), setting bonus table |
| `GameplaySettingTests`, `RegionGoalTests`, `HeroPurchaseTests` | incidental (counters, bonus table) |

## Matrix: scenario x test

Legend: E = existing, N = new in `CoinPayoutMatrixTests`.

| Scenario | Covered by |
|---|---|
| Percent table, every cell (completed/failed x 0..3 stars x cleared x floors), star clamp | E `RateTableEveryRow` (partial), N `RatePercentTableEveryCellAndClamps` |
| Completed first/repeat, stars 0..3, settings 0..4, regions 1..5, levels 1/5/25 | N `CompletedRunMatrix_*` (E region 1 Relaxed only) |
| Failed first/repeat, same dimensions + Preview == Apply | N `FailedRunMatrix_*` (E region 1 only) |
| Cleared in another setting = first time here | N `ClearedInAnotherSetting...` (E one case) |
| Combo steps 0,1,5,50,1000 x every percent x settings x regions | N `ComboStepsAcrossEveryPercentAndSetting`, `ComboStepsAre4CoinsEachBeforeFactors` (E one case) |
| Floors 0,4,5,6,9,10,11,12, negative, huge (0-star failed) | N `ZeroStarFailedRunByFloors_Boundaries`, `ZeroStarFloorsAt5_10_...` (E 0/4/5/10/11 Relaxed) |
| Stars 1-3 and completed runs ignore floors | N `StarsOneToThreeIgnoreFloors...` (E partial) |
| Rounding half up to 10 at 15/25/50/75 and odd amounts | N `ApplyRoundsHalfUp...`, `ApplyKnownRoundingValues`, huge amounts |
| 0-1 star completion = clear at 25, then repeat 50 | N `ZeroAndOneStarCompletion...` (E none) |
| Owner sequence F2, F3, C3, C2 | N `OwnerSequence...` |
| Gem levels 5/10/15/20/25 x regions 1-5, once per level, 0-1 star failed pays none | N `GemLevelsPayFixedGems...` (E level 5 region 1) |
| Region unlock at level 25 (failed 2/3, completed any), region 5 -> nothing | N matrix (`UnlockedRegionId`), `LimitReachedRun...`; E kinds in FailedRunTests |
| Paid limit at 9/10/11/12, interleaved kinds, preview flag | N `LimitBoundaryWithInterleavedRunKinds` (E failed-only and one mixed) |
| Limit per level / per setting / per region, not shared | N `LimitIsPerLevelAndPerSetting...`, `...AnotherRegion` |
| Reward-day rollover: 23:59:59.999 -> 00:00:00, month, year, leap day, 9 runs then next day, clock moved back | N `LimitResetsExactlyAtLocalMidnight`, `ARunBeforeMidnight...`, `MovingTheClockBackwards...` (E one +1 day) |
| Too-short runs do not count; 15 percent runs do count; short run at the limit | N `TooShortRunsDoNotCount...`, `FifteenPercentRunsAreStillPaidRuns` |
| 0-coin limit run still saves stars, crown, clear, gems, next level, region | N `LimitReachedRunStillSaves...` (E stars+crown only) |
| Mode out of range (clamped, also for the limit) | N `ModeOutOfRange...` |
| Negative floors/combo/score, mask > 7, negative mask, non-contiguous masks | N `StarMaskBeyondThreeBits...`, `NegativeFloors...` |
| Int32 saturation of the wallet, huge combo/floors/score | N `WalletSaturatesAtInt32...`, `HugeCombo...` |
| Locked level (ApplyRun throws, failed returns empty), locked per setting, locked region | N `LockedLevels_*`, `LevelOpenInOneSetting...` |
| Unknown / null / empty level id | N `UnknownOrEmptyLevelIds` |
| API misuse (Completed flag into the failed API and back), not a paid run | N `CompletedFlagAndTheFailedApiMismatch...` |
| Preview side-effect free | N `PreviewHasNoSideEffects` (E partial) |
| Invariants: failed <= completed (first and repeat), monotone in stars, harder setting never pays less, <= full formula | N `FailingNeverPaysMore...`, `ARunNeverPaysMoreThanTheFullFormula...` |
| Content: region coin factors 100/105 x4, 25 levels per region, level order | N `ContentRegionsHaveThePinnedCoinFactors...` |

## Remaining gaps (not covered here)

- Hero milestone bonus coins with a non-Common hero on failed clears (only Common assumed; `HeroBonusCoins` is only checked as 0 or >= 0).
- `ApplyRun` plus `RecordRun` records/pace after a failed clear and the weekly leaderboard slot (partly in FailedRunTests).
- Reward counters (daily/weekly tasks) for every combination (FailedRunTests checks coins/stars only).
- x2 rewarded-ad doubling and the results/failed pop-up text for every percent (UI tests, PlayMode).
- Server replay/leaderboard coin parity (`Tests/LeaderboardService`).
- Regions 6-30 (not playable; factor table covered by `GemLevelAndRegionFactorTests`).

## Suspected production issues found while writing

1. `RewardCalculator.Compute` adds the fixed hero milestone coins to a payout saturated at int.MaxValue: `RewardResult.TotalCoins` is an unchecked int sum and wraps negative (test `HugeComboOnAMilestoneLevelFirstClearKeepsTotalCoinsNonNegative`; absurd input only).
2. `RewardResult.ComboCoins`/`StarBonusCoins` cast a long to int unchecked (informational fields; only with absurd combos).
