# Weekly leaderboard prize entry limits, re-measured 2026-12-19

Read-only analysis. No game or service file was changed. Rules version 15 (failed level runs add crowns to the weekly board).

## 1. Where the limits live and how they are used
| Place | What |
|---|---|
| `Tools/leaderboard_service/Logic/LeaderboardRules.cs`, class `Limits` | code defaults `OverallEntryLimit` 250000, `LevelsEntryLimit` 100000 (the "Regions" board), `EndlessEntryLimit` 150000, `TopThreeFactorPercent` 150, `PaidRanks` 10; `EntryLimit(board)` |
| `Tools/leaderboard_service/config.default.json` | keys `overallEntryLimit`, `levelsEntryLimit`, `endlessEntryLimit`, `topThreeFactorPercent` (fallback of the live config) |
| Firestore `config/leaderboard` | the LIVE values (owner writes them); a missing field falls back to the JSON, then to the code |
| `Prizes.Resolve` (same file) | eligible = rank 1-10 in the frozen top 100 AND crowns >= limit; ranks 1-3 also need crowns >= 1.5 x limit, otherwise they get the 4th-10th prize |
| `LeaderboardApi.cs` (rank info, `lim.EntryLimit`), `FirestoreStore.cs` / `InMemoryStore.cs` (`LimitUsed` frozen into the final board at week end) | the limit is sent to the app (`/my-week` ranks) and frozen per week, so a later change never alters a closed week |
| `Assets/_Game/Leaderboard/LeaderboardFake.cs` `EntryLimits` | offline fake used for UI/tests only |
| Tests `Tests/LeaderboardService` (`PrizeTablesAndEligibilityFollowTheOwnerDecision`, `ATopThreePlayerBetween...`) use the defaults |

The limits are prize-only and are not in the Firestore security rules, so changing them needs no rules deploy. The "Regions" limit is the `levels` board (sum of best crown per (level, setting) slot).

## 2. Method
The FINAL economy simulation (`simf.py`, the model behind `ECONOMY-FINAL-2026-12-19.md`) was re-run in a copy (`simlim.py`) with 150 simulated players per cohort, 28 days, 15 cohorts (5 skills x 1/2/3 h). Week total at the end of days 7/14/21/28 = sum of best crown per (level, setting) slot of that week, plus the top 3 Endless and top 3 Time Attack runs per setting per region. Two modes: WITH failed runs (final rules) and WITHOUT (a failed run writes no slot crown; completed runs only). Limit of the model: players inside a cohort are very alike (spread about +-5 percent), so shares passing are close to 0 or 100; real players spread much wider.

## 3. Weekly totals (thousand crowns, median / p90 / max), WITH failed runs
Overall = levels + Endless/TA. W1 is inflated by first clears; W4 is the steady state.

| Cohort | W1 Levels | W1 Endless | W1 Overall (med/p90) | W4 Levels | W4 Endless | W4 Overall (med/p90) |
|---|---|---|---|---|---|---|
| casual 1h | 49 / 53 / 59 | 11 / 14 / 14 | 60 / 66 | 45 / 49 / 55 | 5 / 5 / 6 | 49 / 54 |
| casual 2h | 80 / 84 / 92 | 18 / 19 / 22 | 97 / 102 | 61 / 66 / 71 | 5 / 6 / 6 | 67 / 72 |
| casual 3h | 126 / 133 / 138 | 20 / 21 / 23 | 147 / 152 | 82 / 87 / 89 | 6 / 6 / 7 | 88 / 93 |
| regular 1h | 64 / 70 / 77 | 21 / 24 / 27 | 86 / 93 | 61 / 67 / 73 | 8 / 9 / 10 | 70 / 75 |
| regular 2h | 105 / 113 / 128 | 31 / 34 / 39 | 134 / 147 | 73 / 79 / 86 | 9 / 10 / 11 | 82 / 89 |
| regular 3h | 166 / 173 / 184 | 34 / 36 / 38 | 201 / 207 | 113 / 115 / 118 | 10 / 11 / 12 | 123 / 125 |
| average 1h | 94 / 104 / 114 | 38 / 41 / 45 | 134 / 144 | 94 / 101 / 109 | 14 / 15 / 17 | 108 / 115 |
| average 2h | 151 / 164 / 179 | 53 / 59 / 65 | 201 / 221 | 103 / 119 / 137 | 16 / 17 / 18 | 118 / 135 |
| average 3h | 244 / 259 / 273 | 58 / 61 / 63 | 301 / 313 | 168 / 171 / 172 | 17 / 18 / 21 | 185 / 188 |
| dedicated 1h | 183 / 196 / 203 | 77 / 82 / 88 | 261 / 274 | 174 / 185 / 204 | 27 / 29 / 34 | 201 / 212 |
| dedicated 2h | 320 / 355 / 378 | 107 / 114 / 133 | 429 / 461 | 275 / 284 / 292 | 31 / 34 / 38 | 307 / 315 |
| dedicated 3h | 484 / 509 / 536 | 96 / 116 / 126 | 585 / 604 | 305 / 309 / 315 | 33 / 36 / 40 | 338 / 343 |
| hardcore 1h | 368 / 392 / 410 | 150 / 161 / 185 | 519 / 541 | 358 / 385 / 408 | 54 / 61 / 67 | 414 / 440 |
| hardcore 2h | 658 / 717 / 791 | 208 / 220 / 246 | 864 / 931 | 578 / 595 / 613 | 62 / 68 / 74 | 640 / 657 |
| hardcore 3h | 987 / 1033 / 1068 | 185 / 227 / 241 | 1178 / 1222 | 632 / 641 / 652 | 67 / 74 / 83 | 699 / 711 |

Per skill, all hours and weeks pooled (median / p90 / max, thousand): Overall casual 75/100/158, regular 100/140/214, average 154/216/326, dedicated 295/453/631, hardcore 615/909/1246. Levels casual 70/88/138, regular 91/115/184, average 138/171/273, dedicated 264/344/536, hardcore 553/699/1068. Endless casual 6/18/23, regular 10/32/39, average 17/54/65, dedicated 33/103/133, hardcore 65/195/246.

## 4. Effect of counting failed runs (median, W4, thousand)
Levels crown rises 8 to 20 percent: casual 1h 38 -> 45, regular 1h 51 -> 61, average 1h 77 -> 94, dedicated 1h 145 -> 174, hardcore 1h 303 -> 358 (hardcore 3h only +3 percent, dedicated 3h +3). Overall W4 average 1h 91 -> 108. Endless is not affected (failed Endless runs already counted). Casual to average players gain most, because they fail more and a failed run still adds floors.

## 5. Share passing the CURRENT limits (Overall 250k / Levels 100k / Endless 150k), percent
With failed runs, W1 -> W4. Without failed runs: W1 passes in brackets where different.

| Cohort | Overall | Levels | Endless |
|---|---|---|---|
| casual 1h, 2h | 0 all weeks | 0 | 0 |
| casual 3h | 0 | W1 100, W2-4 0 | 0 |
| regular 1h | 0 | 0 | 0 |
| regular 2h | 0 | W1 88 (no failed: 25), W2 96, W3 3, W4 0 | 0 |
| regular 3h | 0 | 100 / 99 / 7 / 99 | 0 |
| average 1h | 0 | 25 (1) / 11 / 45 / 15 (0) | 0 |
| average 2h | 0 | 100 / 100 / 100 / 64 (16) | 0 |
| average 3h | W1 99, then 0 | 100 | 0 |
| dedicated 1h | 80 (37) / 58 / 0 / 0 | 100 | 0 |
| dedicated 2h | 100 / 100 / 43 / 100 | 100 | 0 |
| dedicated 3h, hardcore | 100 | 100 | hardcore 1h 50, 2h 100, 3h 99 in W1 only; 0 in W2-4 |

Findings: Overall 250k is only for dedicated and hardcore players (more than 2/3 of the bottom 3 skills never qualify). Endless 150k is reachable only in week 1 by hardcore players, so the Endless prize board would be empty from week 2. The Levels limit of 100k is passed by regular 3h and above, and by average players depending on the week. Failed runs lift the Levels share mostly for regular/average players (regular 2h W1 25 -> 88 percent), so the old limits behave looser for them than intended.

## 6. Proposed rule and numbers
Rule: limit = 80 percent of the median WEEK-4 total of an "average 1h" player, with failed runs counted (steady state, no first-clear bonus; average 1h W4 medians: Overall 108k, Levels 94k, Endless 14k). Rounded to 5k, 5k and 1k:

| Key | Now | Proposed |
|---|---|---|
| `overallEntryLimit` | 250,000 | **85,000** |
| `levelsEntryLimit` (Regions) | 100,000 | **75,000** |
| `endlessEntryLimit` | 150,000 | **11,000** |
| `topThreeFactorPercent` | 150 | **150** (unchanged; ranks 1-3 need 127,500 / 112,500 / 16,500) |

Pass shares with the proposal (Overall/Levels/Endless, percent, W4 with failed runs): casual 1h-2h 0/0/0; casual 3h 70/83/0; regular 1h 0/0/0; regular 2h 35/39/1; regular 3h 100/100/10; average 1h-3h 100/99-100/100; dedicated and hardcore 100/100/100. In W1 casual 2h and all upper cohorts pass (first clears inflate week 1). Without failed runs the W4 shares drop (average 1h 79/59/100, casual 3h 25/47/0), which is the reason to measure WITH them.

Trade-offs:
- The proposal is a floor against idle and bot accounts, not a skill filter: the prize itself is for ranks 1-10, so a competitive player is far above it (the rank 10 of a real population will be a dedicated/hardcore player at 200k to 700k). A low limit only costs prizes when a board has fewer than 10 entries above the limit; an idle account with a few runs a day stays below 85k (casual 1h reaches 49k).
- Too high (the current numbers): Endless prizes vanish after week 1, and average players never see a prize chance. Too low (for example 40k): a casual 1 h player qualifies by playing daily, and farmed failed runs (dying at once with few floors is cheap) could reach the limit at little skill. 85k needs about 1.7 times casual 1h play.
- The 1.5x top-3 rule is kept: it only separates ranks 1-3 from the lower prize, and real top 3 will be 400k+, so it only bites on thin boards (weeks 1-2 after launch).
- Endless limit 11k is the weakest: the Endless/TA sum falls from 38k (average 1h, W1) to 14k (W4) because top-3-per-setting stops growing, so week 1 will always be easy. If a stricter board is wanted use 14k (the average-1h median) at the cost of casual/regular exclusion.
- The model has near-identical players per cohort; the shares are therefore steps. Re-check after the first live week (real spread is wider) and tune by Firestore `config/leaderboard` only (no app update needed).

## 7. Exact files and keys to change (NOT changed yet)
1. Firestore document `config/leaderboard`: `overallEntryLimit` 85000, `levelsEntryLimit` 75000, `endlessEntryLimit` 11000 (live values; frozen into each week's board at week end).
2. `Tools/leaderboard_service/config.default.json`: same three keys.
3. `Tools/leaderboard_service/Logic/LeaderboardRules.cs`, class `Limits`: `OverallEntryLimit = 85000, LevelsEntryLimit = 75000, EndlessEntryLimit = 11000`.
4. `Assets/_Game/Leaderboard/LeaderboardFake.cs` `EntryLimits = { 85000L, 75000L, 11000L }`; update tests that pin 250000/100000/150000 (`Assets/_Game/Tests/EditMode/LeaderboardBreakdownTests.cs` line about 322, `Tests/LeaderboardService` prize tests).
5. Docs: CLAUDE.md "Weekly leaderboard" bullet, `Planning/LEADERBOARD-DESIGN.md` section "Entry limits", `Planning/LEADERBOARD-DEPLOY-PLAN-v1.5.md` (note on re-measure), POLICY.md/TERMS.md only if they quote numbers.
6. Deploy together with the rules-15 service redeploy (owner decision: after testing the APK).
Scripts and raw data: `D:\claude\temp\claude\s\120766201428\scratchpad\simlim.py`, `wk_nofail0.json` (with failed runs), `wk_nofail1.json` (without).
