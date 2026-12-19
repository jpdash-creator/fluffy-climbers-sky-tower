# Test coverage: crown, weekly board and reward counters of failed level runs (2026-12-19)

Rules: crown = (floors + sum chain^2) x 5 x (1 + setting bonus 0/5/10/15/25 %), half up, for every level run (failed or completed); best crown per (level, setting) slot per week
(Monday 00:00 UTC reset); failed level runs upload with rules version 15 (server accepts [12..15]; failed level run below 15 = `level_not_completed`); Endless / Time Attack unchanged (top 3 per
setting per region, summed); failed-run coins and stars feed the reward counters, never the "levels completed" counters; level counters take at most 10 replays a day.

## Matrix (before this change -> now)

| Scenario | Existing tests | New tests |
|---|---|---|
| Crown formula, half up, Insane example 14,900 | `CrownScoreTests`, `CrownWeekTests.OneRunGivesTheSameCrown...` | `CrownFormulaCasesHalfUp...`, `HugeChainListsSaturate...` |
| Failed crown per setting (5) | `FailedRunTests.CrownKeepsTheBestOfTheSlot...` (one setting) | `AFailedRunCrownIsRecordedInEverySettingWithItsBonus` x5 |
| Failed crown per region (5) x setting (5) | none | `AFailedRunCrownIsRecordedInEveryRegionAndEverySetting` x5 |
| Best-of-slot (lower after higher, higher after lower, equal) | `FailedRunTests` (partial) | `ALowerFailed...`, `AHigherFailed...`, `AnEqualFailed...`, two-slot test |
| Week rollover Sun 23:59:59 / Mon 00:00:00 (injected clock) | `CrownWeekTests` (completed runs) | two failed-run rollover tests |
| 0 score, huge score, null / long chains | none | edge tests |
| 0 stars under 5 floors: crown yes, coins 0, no paid run | `FailedLevelSettlementTests` (coins only) | `ZeroStarsUnderFiveFloors...` |
| Reward counters coins/stars/region coins vs level counters | `FailedRunTests.CountersTakeCoinsAndStarsButNotLevelCompletions` (3 stars, daily) | stars 0..3, daily + weekly + per setting + region coins + Replays/Stars3/Settings/Special/HardClears untouched |
| Special level counter not marked by a failed run | none | `AFailedRunOnASpecialLevel...` |
| Stars count when pay limit used up | `TenPaidRunsOfAnyKind...` (stars saved) | counter side added |
| 10 replays/day cap unaffected by failed runs | none | two tests |
| Glue Build for failed level run (kind, setting, rules 15, revive ticks) | `LeaderboardTests.TheUploadIsBuiltFromTheFreshRecord...` (completed) | 5 settings + revived + refusals |
| Glue Upload: ticket / consent / sign-in / feature off | none for Upload | one test, four cases |
| Queue: max 12, char caps, dup run id, slot best-of, Endless top 3 | `LeaderboardTests` (completed runs) | same with failed runs |
| Server: v15 counts per setting; 12/13/14 refused; lower failed vs completed; higher failed; duplicate; ticket single use; totals; Endless/TA | `ApiTests` (3 tests, setting 2 only) | `FailedLevelRunApiTests` (28 cases) |

## Gaps left
- Reward TABLES (Daily 500 points / Weekly 40 tasks / Main 75 goals per region) are covered by `RewardsTests`; no new test ties a failed run to a specific task completion or to the Daily point track.
- `LeaderboardHub` pump/backoff after a failed-run upload is covered only through the completed-run tests.
- PlayMode: the failed pop-up path to `LeaderboardRunGlue.Upload` (RunController) has UX tests only (`CriticalUxLayoutTests.FailedLevel`), no end-to-end upload test.
- EditMode tests were written without a Unity run (Unity busy): compile and run them before commit.

## Suspected bug
- `CrownScore.FromFloorsChains(floors, int[] chains, mode)` with chain lengths near `int.MaxValue`: `FromScore(long)` multiplies the base by 5 x 12,500 in `long` and can wrap before the int saturation check
  (test `HugeChainListsSaturateTheLiteralFormulaToo`). Unreachable from a real run (the sim score is an int) but the saturation promise is not held for the long overload.
