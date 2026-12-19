# Economy model, FINAL rules, 30 days (2026-12-19)

MODELLED, not measured. 5 skills (casual, regular, average, dedicated, hardcore) x 1/2/3 h a day = 15 cohorts, 40 seeded players each, days 1 to 30 (month = days 1-30; weeks = 1-7, 8-14, 15-21, 22-28; days 29-30 = a short week 5). Script `D:\claude\temp\claude\s\120766201428\scratchpad\simf.py` (final run), `simf2.py` (switch `FAILREP=40` for the comparison), `repf.py` (tables), `farm2.py` (section G). Per-day rows: `Planning/economy_final_daily.csv` (15 x 30 rows, 40 columns), `Planning/economy_final_summary.csv` (15 cohort rows). No game code, Unity or commit was touched. Reuses the previous model (`ECONOMY-29-DAY-2026-12-19.md`), with the changes in section 2.

## 1. Rules implemented (re-read from `RunPayRates.cs`, `ProgressService.FailedRuns.cs`, `Rewards.cs`, `FailedRunRules.cs`)

- Level coins = full formula `(56 + 48 per star + 4 per combo step) x region factor (R1 100, R2-5 105) x setting bonus (0/5/10/15/25) x1.5 rounded to 10`, times the `RunPayRates` percent, rounded half up to 10:

| Run | first time (level not cleared in that setting) | repeat (already cleared) |
|---|---|---|
| completed 3 stars | 100 | 50 |
| completed 2 stars | 75 | 50 |
| completed 0-1 star | 25 (clear) | 25 |
| failed 3 stars | 75 (clear) | **25** |
| failed 2 stars | 50 (clear) | **25** |
| failed 0-1 star | 25 (no clear) | 25 |

- Every paid run (completed or failed) counts toward 10 per level per setting per reward day; the 11th pays 0 coins (stars, clear, crown, gems unchanged). A failed run with 2+ stars is a clear: opens the next level, opens the next region when 25 levels are cleared in ONE setting, pays the first-clear gems (levels 5/10/15/20/25: 1/2/2/3/4, once per level in any setting) and the hero milestone bonus.
- Endless / Time Attack: `floors/2 + 50 per 100 floors + 5 per combo step` x region factor x setting bonus, ONE shared counter of 3 full-rate runs per UTC day (`Data.EndlessRunsToday`, counts only runs of 10+ floors), later runs x0.5, then x1.5 rounded to 10.
- Daily: 30 tasks = 500 points (tasks pay points only); the track pays 500 / 1,000 / 1,500 + 10 g / 2,000 + 20 g / 3,000 + 50 g at 100..500 points (8,000 coins + 80 gems a day if all 500 points) + 1 ad power-up. Weekly: 40 tasks = 40,000 coins + 200 gems + 5 power-ups + 5 Common hero cards, paid here pro rata by the share of tasks done, 1/7 a day. Main: the real 75-goal table (`Content/economy/region_goals.json`) evaluated on the simulated state, R1 50,000 c / 500 g, R2-5 x1.05, one-off per region. Gem levels: fixed first-clear gems + 2-3 collectible gems on a seeded half of those levels.
- Crown = (floors + sum of chain^2) x 5 x (1 + 0/5/10/15/25 percent), for EVERY level run (failed too). Weekly board = sum of the best crown per (level, setting) slot of the week + the top 3 Endless and top 3 Time Attack runs per setting per region. All-time = best ever per slot + top 3 Endless/TA per setting per region. Stars: 3 per level per setting, never twice; per region 375 over 5 settings.

## 2. What changed against the previous model (and one mistake fixed)

1. Failed run on a cleared level: 25 percent at every star count (was 40 percent at 2+ stars). Done in `pct()`.
2. 30 days (was 29), and per-day stars gained, best-crown gain, weekly board split (levels vs Endless/TA) and board entry-limit shares are recorded.
3. **Mistake fixed:** the previous model counted the 3 full-rate runs per day separately for Endless and for Time Attack, and also counted runs under 10 floors. The code has ONE counter shared by both and only paying runs count. Runs are now interleaved at random by time share. This lowers Endless/TA coins by about 4 to 8 percent at 2-3 h (it is most of the old-to-final difference in section F).
4. Added sources: hero milestone bonus (first clear of levels 5/10/15/20/25: 50/100/200/300/500 coins, 0/1/2/3/5 gems + a seeded 50 percent extra gem for non-Common) with the selected hero ASSUMED Common (casual, regular), Uncommon (average), Rare (dedicated, hardcore); and the x2 ad on level results, ASSUMED taken on 25 percent of completed level runs (doc 33: "double the coins after a level win"; failed pop-up and Endless/TA have no x2). "Coins (no ads)" columns exclude it.
5. Same behaviour assumptions as before (skill logit, human/bot time, share of time on levels / Endless / Time Attack 80/12/8 .. 60/20/20, replay share 20-40 percent, 40 to 80 percent collectible-gem pickup, daily points, weekly share, setting ladder, no back-fill of lower settings). Not modelled: power-up and hero-card rewards, chests, purchases, daily bundle (a purchase), subscriptions (excluded; per day Weekly Starter / Monthly Standard 600 coins + 15 gems, Weekly Plus / Monthly Premium 1,000 coins + 20 gems, plus 100-300 instant gems and chests, `subscriptions.json`).
6. Known limit: players stop at their highest setting (Relaxed-Easy casual ... Insane hardcore) and do not back-fill, so stars cap at 440 to 670 and star gain is about 0 after week 3 for 3 h players; real players with more patience keep gaining stars and level coins at lower settings.

## 3. Results

**A1: payout per day, coins / gems**

| Cohort | d1 | d2 | d3 | d7 | d14 | d30 |
|---|---|---|---|---|---|---|
| casual 1h | 12,163 / 13 | 8,040 / 56 | 11,250 / 74 | 7,299 / 48 | 6,244 / 21 | 5,302 / 9 |
| casual 2h | 19,534 / 64 | 19,671 / 106 | 18,351 / 109 | 12,926 / 41 | 11,002 / 14 | 11,199 / 70 |
| casual 3h | 28,753 / 135 | 24,299 / 134 | 20,718 / 131 | 19,080 / 18 | 15,530 / 24 | 17,650 / 17 |
| regular 1h | 15,607 / 16 | 10,605 / 76 | 13,816 / 59 | 9,940 / 65 | 8,569 / 31 | 7,879 / 12 |
| regular 2h | 24,083 / 62 | 24,931 / 118 | 22,262 / 109 | 17,260 / 50 | 15,081 / 18 | 15,558 / 105 |
| regular 3h | 38,085 / 150 | 31,785 / 153 | 27,763 / 138 | 26,913 / 31 | 22,483 / 49 | 25,070 / 30 |
| average 1h | 22,431 / 23 | 15,688 / 92 | 20,071 / 55 | 15,077 / 81 | 14,135 / 52 | 11,681 / 15 |
| average 2h | 34,659 / 96 | 33,893 / 134 | 31,082 / 112 | 24,080 / 81 | 21,785 / 46 | 21,565 / 62 |
| average 3h | 52,804 / 184 | 45,482 / 189 | 40,056 / 166 | 37,390 / 100 | 31,512 / 76 | 35,376 / 52 |
| dedicated 1h | 29,799 / 27 | 24,094 / 115 | 25,626 / 48 | 22,308 / 66 | 20,355 / 52 | 16,165 / 31 |
| dedicated 2h | 49,375 / 144 | 47,000 / 170 | 40,000 / 120 | 39,899 / 139 | 28,972 / 49 | 32,465 / 32 |
| dedicated 3h | 71,777 / 212 | 60,681 / 234 | 53,013 / 177 | 45,048 / 107 | 42,219 / 191 | 47,238 / 55 |
| hardcore 1h | 41,595 / 76 | 34,233 / 136 | 34,957 / 101 | 31,019 / 96 | 30,309 / 34 | 23,048 / 37 |
| hardcore 2h | 66,092 / 217 | 64,386 / 229 | 56,808 / 211 | 54,583 / 109 | 41,546 / 85 | 46,698 / 53 |
| hardcore 3h | 96,405 / 336 | 83,714 / 353 | 75,311 / 302 | 65,741 / 119 | 66,555 / 147 | 68,359 / 106 |

**A2: per day, stars gained / best-crown gain (all-time sum of best crowns per slot + Endless/TA top 3)**

| Cohort | d1 | d2 | d3 | d7 | d14 | d30 |
|---|---|---|---|---|---|---|
| casual 1h | 35 / 12,567 | 16 / 8,331 | 28 / 10,393 | 12 / 6,199 | 8 / 3,964 | 8 / 3,198 |
| casual 2h | 51 / 19,604 | 44 / 18,649 | 38 / 15,799 | 18 / 8,735 | 20 / 8,499 | 4 / 171 |
| casual 3h | 78 / 28,411 | 52 / 23,787 | 41 / 18,711 | 55 / 21,389 | 18 / 778 | 0 / 214 |
| regular 1h | 37 / 17,925 | 19 / 12,456 | 27 / 13,893 | 14 / 8,908 | 10 / 6,204 | 9 / 3,271 |
| regular 2h | 53 / 26,628 | 49 / 24,758 | 38 / 21,854 | 23 / 13,694 | 21 / 10,171 | 3 / 235 |
| regular 3h | 85 / 39,583 | 56 / 31,893 | 43 / 25,850 | 53 / 26,843 | 17 / 1,190 | 0 / 319 |
| average 1h | 39 / 27,192 | 20 / 19,924 | 29 / 19,915 | 15 / 15,029 | 16 / 12,798 | 8 / 3,212 |
| average 2h | 58 / 40,466 | 49 / 37,021 | 40 / 31,223 | 24 / 20,210 | 22 / 14,846 | 1 / 613 |
| average 3h | 90 / 58,047 | 58 / 48,083 | 45 / 38,449 | 56 / 37,545 | 17 / 1,947 | 0 / 479 |
| dedicated 1h | 44 / 49,309 | 28 / 41,657 | 33 / 34,239 | 24 / 29,932 | 28 / 31,803 | 8 / 2,978 |
| dedicated 2h | 73 / 80,961 | 59 / 74,775 | 45 / 58,037 | 57 / 68,854 | 20 / 7,609 | 0 / 1,544 |
| dedicated 3h | 104 / 108,076 | 73 / 92,111 | 54 / 73,915 | 52 / 59,933 | 5 / 3,080 | 0 / 914 |
| hardcore 1h | 46 / 98,420 | 31 / 83,482 | 34 / 70,829 | 26 / 60,536 | 33 / 67,982 | 7 / 4,457 |
| hardcore 2h | 74 / 151,355 | 65 / 148,372 | 49 / 120,542 | 61 / 133,156 | 19 / 14,214 | 0 / 3,644 |
| hardcore 3h | 109 / 213,806 | 77 / 181,857 | 61 / 153,410 | 58 / 127,590 | 1 / 11,543 | 0 / 1,729 |

**B1: weekly totals, coins | gems**

| Cohort | W1 coins | W2 coins | W3 coins | W4 coins | W1 gems | W2 gems | W3 gems | W4 gems |
|---|---|---|---|---|---|---|---|---|
| casual 1h | 65,535 | 51,004 | 50,909 | 41,413 | 338 | 264 | 156 | 61 |
| casual 2h | 113,955 | 89,481 | 79,435 | 80,287 | 585 | 194 | 118 | 239 |
| casual 3h | 149,432 | 106,761 | 106,982 | 116,149 | 694 | 137 | 416 | 403 |
| regular 1h | 83,949 | 66,633 | 71,934 | 58,775 | 370 | 274 | 162 | 79 |
| regular 2h | 143,897 | 121,446 | 105,894 | 107,329 | 612 | 204 | 152 | 374 |
| regular 3h | 205,048 | 157,058 | 154,913 | 169,984 | 787 | 243 | 657 | 316 |
| average 1h | 121,875 | 100,537 | 102,160 | 86,375 | 420 | 317 | 270 | 176 |
| average 2h | 204,747 | 173,180 | 152,500 | 150,075 | 750 | 464 | 275 | 567 |
| average 3h | 291,551 | 221,307 | 221,627 | 245,453 | 1,103 | 518 | 864 | 389 |
| dedicated 1h | 169,837 | 138,404 | 129,438 | 112,527 | 494 | 407 | 232 | 186 |
| dedicated 2h | 284,578 | 221,643 | 206,770 | 222,632 | 913 | 441 | 695 | 251 |
| dedicated 3h | 391,443 | 293,551 | 324,163 | 331,966 | 1,223 | 904 | 454 | 384 |
| hardcore 1h | 236,804 | 195,146 | 186,868 | 161,538 | 750 | 522 | 211 | 224 |
| hardcore 2h | 391,190 | 316,726 | 299,613 | 323,625 | 1,264 | 471 | 838 | 373 |
| hardcore 3h | 546,418 | 432,401 | 471,091 | 478,729 | 1,673 | 1,277 | 751 | 749 |

**B2: weekly stars gained | weekly crown board total (end of week: levels + Endless/TA top 3)**

| Cohort | W1 stars | W2 stars | W3 stars | W4 stars | W1 crown | W2 crown | W3 crown | W4 crown |
|---|---|---|---|---|---|---|---|---|
| casual 1h | 144 | 81 | 124 | 78 | 60,871 | 51,489 | 57,124 | 48,853 |
| casual 2h | 224 | 203 | 100 | 56 | 98,655 | 88,602 | 77,423 | 66,278 |
| casual 3h | 344 | 180 | 70 | 8 | 145,867 | 86,717 | 73,525 | 87,632 |
| regular 1h | 152 | 86 | 137 | 81 | 85,966 | 74,172 | 78,865 | 68,941 |
| regular 2h | 240 | 214 | 102 | 49 | 137,067 | 118,938 | 102,273 | 81,751 |
| regular 3h | 371 | 185 | 58 | 2 | 199,853 | 114,770 | 97,564 | 122,967 |
| average 1h | 160 | 98 | 143 | 87 | 129,888 | 119,093 | 114,168 | 108,163 |
| average 2h | 256 | 229 | 101 | 38 | 205,841 | 175,715 | 152,576 | 120,714 |
| average 3h | 398 | 188 | 42 | 0 | 300,406 | 167,938 | 159,433 | 184,883 |
| dedicated 1h | 203 | 143 | 158 | 84 | 257,744 | 250,659 | 219,193 | 202,802 |
| dedicated 2h | 343 | 243 | 68 | 1 | 432,060 | 298,046 | 248,894 | 306,529 |
| dedicated 3h | 496 | 159 | 2 | 0 | 585,238 | 292,659 | 334,530 | 337,290 |
| hardcore 1h | 216 | 157 | 166 | 82 | 514,728 | 518,963 | 456,995 | 412,312 |
| hardcore 2h | 368 | 250 | 54 | 0 | 855,210 | 606,193 | 545,248 | 641,565 |
| hardcore 3h | 533 | 140 | 0 | 0 | 1,186,981 | 634,763 | 696,299 | 698,645 |

**C1: month (days 1-30) totals, all rewards**

| Cohort | Coins (with ads) | Coins (no ads) | Gems | Stars (all settings) | All-time crown sum | Levels cleared (best setting, max 125) | Regions unlocked | Avg setting (0 Relaxed-4 Insane) |
|---|---|---|---|---|---|---|---|---|
| casual 1h | 219,674 | 209,800 | 836 | 443 | 190,193 | 125 | 5.0 | 1.0 |
| casual 2h | 385,402 | 366,574 | 1,259 | 592 | 199,391 | 125 | 5.0 | 1.0 |
| casual 3h | 514,353 | 482,870 | 1,685 | 603 | 200,047 | 125 | 5.0 | 1.0 |
| regular 1h | 296,718 | 283,715 | 908 | 473 | 256,936 | 125 | 5.0 | 2.0 |
| regular 2h | 509,137 | 484,706 | 1,511 | 612 | 268,379 | 125 | 5.0 | 2.0 |
| regular 3h | 736,986 | 693,997 | 2,063 | 617 | 268,907 | 125 | 5.0 | 2.0 |
| average 1h | 434,079 | 416,699 | 1,215 | 504 | 383,421 | 125 | 5.0 | 3.0 |
| average 2h | 723,281 | 690,091 | 2,200 | 627 | 398,132 | 125 | 5.0 | 3.0 |
| average 3h | 1,050,796 | 990,153 | 2,978 | 629 | 400,774 | 125 | 5.0 | 3.0 |
| dedicated 1h | 582,334 | 551,883 | 1,374 | 605 | 695,863 | 125 | 5.0 | 3.0 |
| dedicated 2h | 1,000,169 | 935,551 | 2,362 | 656 | 717,628 | 125 | 5.0 | 3.0 |
| dedicated 3h | 1,435,824 | 1,329,209 | 3,075 | 657 | 718,375 | 125 | 5.0 | 3.0 |
| hardcore 1h | 826,801 | 782,263 | 1,784 | 636 | 1,404,803 | 125 | 5.0 | 4.0 |
| hardcore 2h | 1,424,996 | 1,328,588 | 3,054 | 672 | 1,447,628 | 125 | 5.0 | 4.0 |
| hardcore 3h | 2,065,395 | 1,906,188 | 4,663 | 673 | 1,454,689 | 125 | 5.0 | 4.0 |

**C2: coin source split (percent of month coins) and gem split (month gems)**

| Cohort | Levels | End/TA | Daily | Weekly | Main | GemLv | Ads | Gems: levels (first-clear + pickups) | hero bonus | Daily | Weekly | Main |
|---|---|---|---|---|---|---|---|---|---|---|---|---|
| casual 1h | 29% | 15% | 7% | 23% | 21% | 1% | 4% | 72 | 0 | 0 | 258 | 506 |
| casual 2h | 31% | 16% | 12% | 22% | 15% | 0% | 5% | 72 | 0 | 0 | 429 | 758 |
| casual 3h | 36% | 17% | 9% | 20% | 12% | 0% | 6% | 72 | 0 | 0 | 513 | 1,100 |
| regular 1h | 28% | 20% | 5% | 22% | 20% | 0% | 4% | 72 | 0 | 0 | 327 | 510 |
| regular 2h | 30% | 21% | 9% | 20% | 15% | 0% | 5% | 72 | 0 | 0 | 498 | 942 |
| regular 3h | 34% | 21% | 12% | 16% | 11% | 0% | 6% | 72 | 0 | 300 | 591 | 1,100 |
| average 1h | 26% | 23% | 10% | 18% | 19% | 1% | 4% | 72 | 38 | 0 | 387 | 719 |
| average 2h | 29% | 25% | 12% | 15% | 14% | 0% | 5% | 72 | 38 | 300 | 558 | 1,232 |
| average 3h | 33% | 25% | 14% | 13% | 10% | 0% | 6% | 72 | 38 | 900 | 669 | 1,300 |
| dedicated 1h | 29% | 26% | 8% | 15% | 16% | 1% | 5% | 72 | 62 | 0 | 429 | 811 |
| dedicated 2h | 33% | 28% | 9% | 13% | 11% | 0% | 6% | 72 | 62 | 300 | 627 | 1,302 |
| dedicated 3h | 37% | 28% | 10% | 10% | 7% | 0% | 7% | 72 | 62 | 900 | 738 | 1,303 |
| hardcore 1h | 29% | 28% | 11% | 11% | 15% | 1% | 5% | 84 | 63 | 300 | 471 | 866 |
| hardcore 2h | 34% | 29% | 11% | 10% | 9% | 0% | 7% | 84 | 62 | 900 | 687 | 1,322 |
| hardcore 3h | 37% | 29% | 12% | 8% | 6% | 0% | 8% | 84 | 62 | 2,400 | 789 | 1,328 |

**D: average of the 5 skills by daily hours (month)**

| Hours/day | Coins/day avg (d1-30) | Month coins | Month gems | Stars d30 | Alltime crown | Levels | Regions | Coins d1 | Coins d7 | Coins d14 | Coins d30 |
|---|---|---|---|---|---|---|---|---|---|---|---|
| 1 h | 15,731 | 471,921 | 1,224 | 532 | 586,243 | 125 | 5.0 | 24,319 | 17,129 | 15,922 | 12,815 |
| 2 h | 26,953 | 808,597 | 2,077 | 632 | 606,232 | 125 | 5.0 | 38,749 | 29,750 | 23,677 | 25,497 |
| 3 h | 38,689 | 1,160,671 | 2,893 | 636 | 608,558 | 125 | 5.0 | 57,565 | 38,834 | 35,660 | 38,739 |

**E: purchases if ALL coins (or ALL gems) are saved: copies of one rarity (coins 8k/24k/72k/200k/500k; gems 400/1,200/3,600/10,000/25,000; Iron chest 400 g). Common = coins/8,000, Uncommon = coins/24,000 (multiply Rare by 3 / 9)**

| Cohort | Day 7 | Day 14 | Day 30 |
|---|---|---|---|
| casual 1h | 66k c, 338 g: Rare 0.9, Elite 0.3, Leg 0.1; by gems Elite 0.03, Iron 0.8 | 117k c, 602 g: Rare 1.6, Elite 0.6, Leg 0.2; by gems Elite 0.06, Iron 1.5 | 220k c, 836 g: Rare 3.1, Elite 1.1, Leg 0.4; by gems Elite 0.08, Iron 2.1 |
| casual 2h | 114k c, 585 g: Rare 1.6, Elite 0.6, Leg 0.2; by gems Elite 0.06, Iron 1.5 | 203k c, 779 g: Rare 2.8, Elite 1.0, Leg 0.4; by gems Elite 0.08, Iron 1.9 | 385k c, 1,259 g: Rare 5.4, Elite 1.9, Leg 0.8; by gems Elite 0.13, Iron 3.1 |
| casual 3h | 149k c, 694 g: Rare 2.1, Elite 0.7, Leg 0.3; by gems Elite 0.07, Iron 1.7 | 256k c, 832 g: Rare 3.6, Elite 1.3, Leg 0.5; by gems Elite 0.08, Iron 2.1 | 514k c, 1,686 g: Rare 7.1, Elite 2.6, Leg 1.0; by gems Elite 0.17, Iron 4.2 |
| regular 1h | 84k c, 370 g: Rare 1.2, Elite 0.4, Leg 0.2; by gems Elite 0.04, Iron 0.9 | 151k c, 645 g: Rare 2.1, Elite 0.8, Leg 0.3; by gems Elite 0.06, Iron 1.6 | 297k c, 908 g: Rare 4.1, Elite 1.5, Leg 0.6; by gems Elite 0.09, Iron 2.3 |
| regular 2h | 144k c, 612 g: Rare 2.0, Elite 0.7, Leg 0.3; by gems Elite 0.06, Iron 1.5 | 265k c, 816 g: Rare 3.7, Elite 1.3, Leg 0.5; by gems Elite 0.08, Iron 2.0 | 509k c, 1,511 g: Rare 7.1, Elite 2.5, Leg 1.0; by gems Elite 0.15, Iron 3.8 |
| regular 3h | 205k c, 787 g: Rare 2.8, Elite 1.0, Leg 0.4; by gems Elite 0.08, Iron 2.0 | 362k c, 1,030 g: Rare 5.0, Elite 1.8, Leg 0.7; by gems Elite 0.10, Iron 2.6 | 737k c, 2,063 g: Rare 10.2, Elite 3.7, Leg 1.5; by gems Elite 0.21, Iron 5.2 |
| average 1h | 122k c, 420 g: Rare 1.7, Elite 0.6, Leg 0.2; by gems Elite 0.04, Iron 1.1 | 222k c, 737 g: Rare 3.1, Elite 1.1, Leg 0.4; by gems Elite 0.07, Iron 1.8 | 434k c, 1,214 g: Rare 6.0, Elite 2.2, Leg 0.9; by gems Elite 0.12, Iron 3.0 |
| average 2h | 205k c, 750 g: Rare 2.8, Elite 1.0, Leg 0.4; by gems Elite 0.07, Iron 1.9 | 378k c, 1,214 g: Rare 5.2, Elite 1.9, Leg 0.8; by gems Elite 0.12, Iron 3.0 | 723k c, 2,199 g: Rare 10.0, Elite 3.6, Leg 1.4; by gems Elite 0.22, Iron 5.5 |
| average 3h | 292k c, 1,103 g: Rare 4.0, Elite 1.5, Leg 0.6; by gems Elite 0.11, Iron 2.8 | 513k c, 1,621 g: Rare 7.1, Elite 2.6, Leg 1.0; by gems Elite 0.16, Iron 4.1 | 1,051k c, 2,978 g: Rare 14.6, Elite 5.3, Leg 2.1; by gems Elite 0.30, Iron 7.4 |
| dedicated 1h | 170k c, 494 g: Rare 2.4, Elite 0.8, Leg 0.3; by gems Elite 0.05, Iron 1.2 | 308k c, 901 g: Rare 4.3, Elite 1.5, Leg 0.6; by gems Elite 0.09, Iron 2.3 | 582k c, 1,374 g: Rare 8.1, Elite 2.9, Leg 1.2; by gems Elite 0.14, Iron 3.4 |
| dedicated 2h | 285k c, 913 g: Rare 4.0, Elite 1.4, Leg 0.6; by gems Elite 0.09, Iron 2.3 | 506k c, 1,354 g: Rare 7.0, Elite 2.5, Leg 1.0; by gems Elite 0.14, Iron 3.4 | 1,000k c, 2,362 g: Rare 13.9, Elite 5.0, Leg 2.0; by gems Elite 0.24, Iron 5.9 |
| dedicated 3h | 391k c, 1,223 g: Rare 5.4, Elite 2.0, Leg 0.8; by gems Elite 0.12, Iron 3.1 | 685k c, 2,127 g: Rare 9.5, Elite 3.4, Leg 1.4; by gems Elite 0.21, Iron 5.3 | 1,436k c, 3,075 g: Rare 19.9, Elite 7.2, Leg 2.9; by gems Elite 0.31, Iron 7.7 |
| hardcore 1h | 237k c, 750 g: Rare 3.3, Elite 1.2, Leg 0.5; by gems Elite 0.07, Iron 1.9 | 432k c, 1,272 g: Rare 6.0, Elite 2.2, Leg 0.9; by gems Elite 0.13, Iron 3.2 | 827k c, 1,784 g: Rare 11.5, Elite 4.1, Leg 1.7; by gems Elite 0.18, Iron 4.5 |
| hardcore 2h | 391k c, 1,264 g: Rare 5.4, Elite 2.0, Leg 0.8; by gems Elite 0.13, Iron 3.2 | 708k c, 1,735 g: Rare 9.8, Elite 3.5, Leg 1.4; by gems Elite 0.17, Iron 4.3 | 1,425k c, 3,054 g: Rare 19.8, Elite 7.1, Leg 2.8; by gems Elite 0.31, Iron 7.6 |
| hardcore 3h | 546k c, 1,673 g: Rare 7.6, Elite 2.7, Leg 1.1; by gems Elite 0.17, Iron 4.2 | 979k c, 2,950 g: Rare 13.6, Elite 4.9, Leg 2.0; by gems Elite 0.29, Iron 7.4 | 2,065k c, 4,663 g: Rare 28.7, Elite 10.3, Leg 4.1; by gems Elite 0.47, Iron 11.7 |

**F: delta vs ECONOMY-29-DAY (coins/day, no ads: old model / same new model with failed repeat 40 / FINAL, and change old to final). Last two columns: LEVEL coins only, mean of days 6-8 and 27-29 (old / new-model-40 / final)**

| Cohort | d7 old | d7 mdl40 | d7 final | chg | d29 old | d29 mdl40 | d29 final | chg | Level coins d6-8 | Level coins d27-29 |
|---|---|---|---|---|---|---|---|---|---|---|
| casual 1h | 6,579 | 7,067 | 7,054 | +7% | 5,497 | 5,361 | 5,346 | -3% | 1,946 / 2,023 / 2,007 | 1,657 / 1,632 / 1,618 |
| casual 2h | 12,845 | 12,588 | 12,557 | -2% | 11,154 | 10,659 | 10,546 | -5% | 3,533 / 3,574 / 3,544 | 3,539 / 3,459 / 3,340 |
| casual 3h | 18,154 | 17,889 | 17,829 | -2% | 16,374 | 15,986 | 15,780 | -4% | 7,159 / 7,140 / 7,084 | 7,951 / 8,038 / 7,818 |
| regular 1h | 9,472 | 9,579 | 9,556 | +1% | 7,961 | 7,347 | 7,324 | -8% | 2,592 / 2,656 / 2,624 | 2,180 / 2,158 / 2,132 |
| regular 2h | 16,591 | 16,682 | 16,637 | +0% | 15,271 | 14,495 | 14,322 | -6% | 4,763 / 4,909 / 4,859 | 4,358 / 4,562 / 4,391 |
| regular 3h | 26,693 | 25,603 | 25,513 | -4% | 23,610 | 23,142 | 22,793 | -3% | 9,345 / 9,245 / 9,152 | 10,705 / 10,770 / 10,422 |
| average 1h | 14,289 | 14,599 | 14,554 | +2% | 11,651 | 11,166 | 11,086 | -5% | 3,544 / 3,513 / 3,467 | 2,925 / 3,010 / 2,946 |
| average 2h | 23,455 | 23,367 | 23,272 | -1% | 21,464 | 20,435 | 20,181 | -6% | 6,968 / 6,808 / 6,719 | 6,013 / 6,354 / 6,099 |
| average 3h | 36,564 | 35,762 | 35,579 | -3% | 33,527 | 33,080 | 32,566 | -3% | 12,390 / 12,308 / 12,145 | 14,541 / 14,706 / 14,192 |
| dedicated 1h | 21,913 | 21,296 | 21,208 | -3% | 16,510 | 15,284 | 15,081 | -9% | 5,168 / 5,173 / 5,092 | 5,096 / 5,119 / 4,908 |
| dedicated 2h | 38,092 | 37,321 | 37,144 | -2% | 30,925 | 29,718 | 29,330 | -5% | 12,573 / 12,637 / 12,474 | 13,260 / 13,277 / 12,876 |
| dedicated 3h | 44,177 | 42,929 | 42,700 | -3% | 44,802 | 43,803 | 43,149 | -4% | 15,757 / 16,119 / 15,864 | 20,252 / 20,353 / 19,729 |
| hardcore 1h | 28,707 | 29,492 | 29,376 | +2% | 23,986 | 22,386 | 22,075 | -8% | 7,287 / 7,354 / 7,237 | 7,367 / 7,259 / 6,950 |
| hardcore 2h | 53,532 | 50,787 | 50,503 | -6% | 45,155 | 43,548 | 42,961 | -5% | 18,429 / 18,097 / 17,828 | 19,136 / 19,249 / 18,652 |
| hardcore 3h | 64,037 | 62,451 | 62,050 | -3% | 64,605 | 62,941 | 62,100 | -4% | 23,593 / 23,344 / 22,928 | 29,248 / 29,113 / 28,290 |

**H: weekly boards at week end: levels crown / Endless+TA crown; share of players at or over the entry limit Overall 250k / Levels 100k / Endless 150k**

| Cohort | W1 | W4 |
|---|---|---|
| casual 1h | 49,281/11,590; 0/0/0% | 44,216/4,637; 0/0/0% |
| casual 2h | 81,128/17,527; 0/0/0% | 60,877/5,401; 0/0/0% |
| casual 3h | 125,907/19,960; 0/100/0% | 81,791/5,841; 0/0/0% |
| regular 1h | 65,129/20,837; 0/0/0% | 60,697/8,244; 0/0/0% |
| regular 2h | 105,812/31,255; 0/82/0% | 72,521/9,230; 0/0/0% |
| regular 3h | 165,704/34,150; 0/100/0% | 112,770/10,198; 0/100/0% |
| average 1h | 93,934/35,955; 0/20/0% | 94,149/14,014; 0/15/0% |
| average 2h | 153,814/52,027; 0/100/0% | 104,935/15,779; 0/60/0% |
| average 3h | 243,439/56,966; 100/100/0% | 167,703/17,180; 0/100/0% |
| dedicated 1h | 181,705/76,040; 82/100/0% | 175,744/27,058; 0/100/0% |
| dedicated 2h | 323,157/108,903; 100/100/0% | 275,096/31,433; 100/100/0% |
| dedicated 3h | 484,093/101,145; 100/100/0% | 303,712/33,579; 100/100/0% |
| hardcore 1h | 365,739/148,988; 100/100/48% | 357,403/54,909; 100/100/0% |
| hardcore 2h | 646,365/208,845; 100/100/100% | 578,885/62,679; 100/100/0% |
| hardcore 3h | 991,211/195,770; 100/100/98% | 630,539/68,106; 100/100/0% |


Reading A to D: day 1 is 1.5 to 2.1 times day 7 (first clears pay 100 percent, Main opens: day-1 Main is 6,000 to 17,000). Coins fall to 45 to 80 percent of day 1 by day 14 and stay flat. Gems are front-loaded: 15 to 350 a day in days 1-3 (gem levels, Main), 10 to 190 a day after week 2. Stars (4 to 109 on day 1, near 0 by week 4 for 3 h players) and best-crown gain drop for the same reason: the player runs out of new slots in the settings they play. Weekly crown board is driven by skill and setting (hardcore 3 h about 700,000 vs casual 1 h about 50,000, 14x), hours only 2x.

## G. Farming check, final rules (cap 10 paid runs per level, setting and day)

Loops from the real formulas (pay per run, seconds per run assumed): A = die at once with 0 stars (menu to menu about 12 s), B = take 2 stars (about 10 combo steps) then die at about 55 percent height on a CLEARED level (26 s), C = honest 3-star finish of a cleared level at hardcore skill (35 combo steps, 80 s), D = the one-off first clear.

| Loop | Region / setting | Pay per run | s per run | Runs/h | Coins/h uncapped | Slots needed per h 
|---|---|---|---|---|---|---|
| A die at once, 0 stars | R1 Relaxed | 20 | 12 | 300 | 6,000 | 30 |
| B 2 stars then die (~55% height), cleared level | R1 Relaxed | 70 | 26 | 138 | 9,692 | 14 |
| C honest 3-star finish, cleared level (hardcore, 35 combo) | R1 Relaxed | 260 | 80 | 45 | 11,700 | 4 |
| D first clear 3 stars (one-off) | R1 Relaxed | 510 | 80 | 45 | 22,950 | 4 |
| A die at once, 0 stars | R1 Insane | 30 | 12 | 300 | 9,000 | 30 |
| B 2 stars then die (~55% height), cleared level | R1 Insane | 90 | 26 | 138 | 12,462 | 14 |
| C honest 3-star finish, cleared level (hardcore, 35 combo) | R1 Insane | 320 | 80 | 45 | 14,400 | 4 |
| D first clear 3 stars (one-off) | R1 Insane | 640 | 80 | 45 | 28,800 | 4 |
| A die at once, 0 stars | R5 Insane | 30 | 12 | 300 | 9,000 | 30 |
| B 2 stars then die (~55% height), cleared level | R5 Insane | 100 | 26 | 138 | 13,846 | 14 |
| C honest 3-star finish, cleared level (hardcore, 35 combo) | R5 Insane | 340 | 80 | 45 | 15,300 | 4 |
| D first clear 3 stars (one-off) | R5 Insane | 670 | 80 | 45 | 30,150 | 4 |

G1. Result under the final rules:
- B (die after 2 stars on a cleared level) now pays 70 to 100 per run = 9,700 to 13,800 coins/h, BELOW honest C (11,700 to 15,300) in every row. Before (40 percent) it was 16,600 to 20,800, 35 percent ABOVE C. The "suicide beats finishing" hole is closed.
- A (0 stars, dies at once) is unchanged at 20 to 30 per run = 6,000 to 9,000 coins/h. It needs 30 slots an hour (cap 10 each); the cap limits it to 10 x slots x 20..30 a day (125 slots: 25,000 to 37,500 a day, never binding inside 3 h: 900 runs = 18,000 to 27,000).
- Honest play, G2 below (days 14-30): level coins per hour of level play are 2,300 to 2,600 (casual), 3,100 to 3,800 (regular), 4,600 to 5,700 (average), 8,200 to 9,700 (dedicated), 12,800 to 15,400 (hardcore); all sources per hour played 5,000 to 6,100 (casual) to 20,600 to 23,700 (hardcore). So A is BELOW honest only for dedicated and hardcore; it is 1.2 to 3.5 times the honest LEVEL income of casual to average players, and about equal to the whole honest income (all sources) of casual and regular 3 h players (18,000 to 27,000 vs 17,700 and 25,100 a day at day 30). A pure A farmer loses Weekly/Daily/Main, stars and crowns, so the total stays at or below honest play for every cohort but a casual 3 h one is break-even. Answer: B is below honest play now; A is NOT below honest play for casual to average players on level coins and is only about equal on total income.
- Honest play barely touches the cap: 0.01 to 0.33 slots a day, 0 to 2.1 zero-pay runs a day (G2), mostly casual to average 3 h players on a frontier level retried 10+ times.
- Dying for a clear: a first-time failed run with 2 stars pays 50 percent and counts as a clear (gems, unlock) at about 55 percent of the level time, 75 percent with 3 stars. This is a faster way through the 125 levels per setting for players who can take 2 stars, one-off per slot, not a repeatable farm.

**G2: honest play, days 14-30: LEVEL coins per hour of level play | all-source coins per hour played | capped slots per player-day | zero-pay runs per day**

| Cohort | Level coins/h | All coins/h | Capped slots/day | Zero-pay runs/day |
|---|---|---|---|---|
| casual 1h | 2,529 | 6,140 | 0.17 | 0.4 |
| casual 2h | 2,257 | 5,389 | 0.14 | 0.4 |
| casual 3h | 2,583 | 4,990 | 0.24 | 1.5 |
| regular 1h | 3,595 | 8,700 | 0.18 | 0.3 |
| regular 2h | 3,146 | 7,246 | 0.20 | 0.6 |
| regular 3h | 3,750 | 7,271 | 0.32 | 1.9 |
| average 1h | 5,208 | 12,748 | 0.17 | 0.3 |
| average 2h | 4,609 | 10,290 | 0.31 | 1.4 |
| average 3h | 5,734 | 10,408 | 0.33 | 2.1 |
| dedicated 1h | 8,179 | 16,401 | 0.05 | 0.1 |
| dedicated 2h | 8,505 | 14,265 | 0.08 | 0.4 |
| dedicated 3h | 9,690 | 14,190 | 0.10 | 0.6 |
| hardcore 1h | 12,824 | 23,653 | 0.02 | 0.0 |
| hardcore 2h | 13,632 | 20,622 | 0.10 | 0.4 |
| hardcore 3h | 15,449 | 20,575 | 0.01 | 0.1 |
## H2. Weekly leaderboard prizes (feature OFF in the app; separate optional line, items, not in the totals above)

Prizes (Planning/LEADERBOARD-DESIGN.md): Overall 1st Bundle + Gold chest, 2nd Bundle + Iron chest, 3rd Gold chest, 4th-10th Iron chest + 2 power-ups; Levels and Endless 1st Gold chest + 3 power-ups, 2nd Gold chest, 3rd Iron chest + 2 power-ups, 4th-10th 3,000 coins + 1 power-up. Entry limits Overall 250k / Levels 100k / Endless 150k, ranks 1-3 need 1.5x. The table above shows who reaches the limits: average 2 h and above clear the Levels limit every week, dedicated and above clear Overall, only hardcore 1-3 h clear the Endless limit and only in week 1. The coin part is at most 3,000 coins per board per week (6,000 for both), 1 to 14 percent of weekly income; the rest is chests (Iron 400 g, Gold 1,500 g) and power-ups. Actual rank depends on the player population, which the model does not have. Limits at the top are easy for skilled players (re-measure before switching on).

## Top 3 risks

1. **Day-1 spike and one-off sources.** Day 1 pays 12,000 (casual 1 h) to 96,000 (hardcore 3 h) coins, 1.5 to 2.1x day 7, and Main + Weekly + Daily are 37 to 51 percent of all coins for casual to average players (C2); gem income is mostly one-off (Main, gem levels) and halves after week 2. Players hit the first Elite (200,000 coins) on day 3 (hardcore 3 h) to day 27 (casual 1 h) and 0.4 (casual 1 h) to 4.1 (hardcore 3 h) Legendary copies' worth of coins by day 30; coin sinks above 500,000 are missing.
2. **Die-at-once farm A is not closed** for casual to average players (6,000 to 9,000 coins/h with no skill, break-even with honest play of casual 3 h). A minimum run length or a per-slot count of paid 0-1 star failures (for example 3 a day) would close it; the 10 a day cap only stops it on days 1 to 10.
3. **Star and crown inflation by failed runs, and board skew.** Every failed run feeds the crown board and a death with 2+ stars is a clear, so a skilled player on Hard/Insane gets 8 to 14x the board total of a casual one; the Endless limit (150k) is met only in week 1 and never later because the top-3-per-setting sums stop growing, so the Endless prize board would be almost empty after week 1 for everyone but hardcore.

All figures are modelled under section 2. Seeds: 1000 x hours + 17 x skill index x 31 + player; the run takes about 8 minutes.
