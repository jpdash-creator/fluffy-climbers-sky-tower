# Players part: coin, gem, star and crown income of 15 cohorts, final code values (2026-12-19)

> **SUPERSEDED (owner 2026-12-19, final):** Elite coin price is now 400,000 and Legendary 1,000,000 (x2). Every Elite/Legendary coin figure below that uses 500,000 / 1,250,000 is old; see 'Addendum: Elite 400,000 and Legendary 1,000,000 coins' in `Planning/ECONOMY-REVIEW-2026-12-19.md` (gem figures unchanged).

MODELLED, not measured. Read-only analysis, no game code touched. Model `D:\claude\temp\claude\s\120766201428\scratchpad\simp.py` (from `simf2.py`) + `modelp.py`; tables `postp.py`, `mdgen.py`; farm check `farmp.py`. Raw: `Planning/economy-review/players_daily.csv` (15 cohorts x 30 days, 31 columns: coins and gems by source, stars, crown, levels, regions, weekly board split) and `players_summary.csv` (15 rows: daily gains d1/2/3/7/14/30 and d15-30 average, weeks 1-4, month, buy days, old-model comparison).

## 1. Assumptions (same behaviour as `ECONOMY-FINAL-2026-12-19.md`)
5 skills (casual, regular, average, dedicated, hardcore) x 1/2/3 h = 15 cohorts, 40 seeded players each (same seeds as the previous run, so only the rules differ), days 1-30 (weeks = days 1-7, 8-14, 15-21, 22-28). Time split levels / Endless / Time Attack 80/12/8 (casual) to 60/20/20 (hardcore). Setting ladder: start Relaxed / Easy / Normal / Normal / Hard, final Easy / Normal / Hard / Hard / Insane (casual to hardcore), no back-fill; replay share 20-40 percent; star and failure odds from a skill logit; 25 percent of completed level runs take the x2 ad ("Ads" below, `coins_total_no_ads` in the CSV); collectible-gem pickup 40-80 percent; daily points 140-520, weekly task share 30-92 percent; hero milestone bonus with the selected hero ASSUMED Common (casual, regular), Uncommon (average), Rare (dedicated, hardcore). Not modelled: power-up and hero-card rewards, chests, bundles, subscriptions, purchases, leaderboard prizes.

## 2. Final values read from the code today
- `CoinPayoutRules.PayoutBoostPercent` 225 (x2.25 on the final run total, rounded to 10; checked 56 -> 130, 200 -> 450, so R1 Relaxed with no combo pays 130 / 230 / 340 / 450 for 0-3 stars). Region factor 100 (R1) / 105 (R2-5), setting bonus 0/5/10/15/25 before the boost. Endless and Time Attack: same boost after the x0.5 over-cap step, ONE shared counter of 3 full-rate paying runs (10+ floors) a day.
- `RunPayRates`: completed 3 stars 100 first / 50 repeat; completed 2 stars 75 / 50; completed 0-1 star 25; failed 3 stars 75 (clear) / 25; failed 2 stars 50 (clear) / 25; failed 0-1 star 25 first and repeat (a 0-star failure: under 5 floors 0 and not a paid run, 5-10 floors 15, 11+ 25). 10 paid runs per level per setting per day, then 0 coins.
- Daily track 750 / 1,500 / 2,250 + 10 g / 3,000 + 20 g / 4,500 + 50 g (12,000 coins + 80 gems at 500 points); Weekly 60,000 coins + 200 gems; Main `region_goals.json` R1 75,000 c + 500 g, R2-5 x1.05 = 78,750 + 500 g (real 75-goal table evaluated on the simulated state); hero milestone 75 / 150 / 300 / 450 / 750 coins (gems 0/1/2/3/5, +1 at 50 percent for non-Common) on first clears of levels 5/10/15/20/25; collectible gems unchanged. Gem income is unchanged by design.
- Prices for buy times: heroes coins 20,000 / 60,000 / 180,000 / 500,000 / 1,250,000, gems 400 / 1,200 / 3,600 / 10,000 / 25,000 (`hero_prices.json`); power-ups 5,000 c / 100 g, 7,500 / 150, 10,000 / 200 (`powerups.json`).
- Stars 3 per level per setting, 375 per region, 1,875 for 5 regions. Crown and weekly board as before (best crown per level-setting slot + top 3 Endless / TA per setting per region).

## 3. Month summary: 15 cohorts

| Cohort | Month coins (ads incl.) | Month gems | Stars (of 1,875) | All-time crown sum | Coins/day avg d1-30 | Coins/day avg d15-30 |
|---|---|---|---|---|---|---|
| casual 1h | 329,879 | 836 | 443 | 190,193 | 10,996 | 9,662 |
| casual 2h | 577,724 | 1,259 | 592 | 199,391 | 19,257 | 17,013 |
| casual 3h | 770,669 | 1,685 | 603 | 200,047 | 25,689 | 24,146 |
| regular 1h | 446,371 | 908 | 473 | 256,936 | 14,879 | 13,685 |
| regular 2h | 763,586 | 1,511 | 612 | 268,379 | 25,453 | 22,767 |
| regular 3h | 1,104,535 | 2,063 | 617 | 268,907 | 36,818 | 35,043 |
| average 1h | 651,158 | 1,215 | 504 | 383,421 | 21,705 | 19,750 |
| average 2h | 1,083,949 | 2,200 | 627 | 398,132 | 36,132 | 32,312 |
| average 3h | 1,573,802 | 2,978 | 629 | 400,774 | 52,460 | 50,361 |
| dedicated 1h | 873,352 | 1,374 | 605 | 695,863 | 29,112 | 25,613 |
| dedicated 2h | 1,499,552 | 2,362 | 656 | 717,628 | 49,985 | 46,268 |
| dedicated 3h | 2,151,545 | 3,075 | 657 | 718,375 | 71,718 | 70,277 |
| hardcore 1h | 1,238,506 | 1,784 | 636 | 1,404,803 | 41,284 | 36,939 |
| hardcore 2h | 2,134,630 | 3,054 | 672 | 1,447,628 | 71,154 | 67,140 |
| hardcore 3h | 3,093,461 | 4,663 | 673 | 1,454,689 | 103,115 | 101,706 |

All cohorts clear all 125 levels (in their best setting) and open region 5: by day 7 for 2 h and 3 h, by day 14 for 1 h (casual 1 h: 3.4 regions on day 7). Levels and regions per day: CSV.

**T6 month: coins (ads incl.) by source percent**

| Cohort | Coins | Levels | End/TA | Daily | Weekly | Main | Hero bonus | Ads |
|---|---|---|---|---|---|---|---|---|
| casual 1h | 329,879 | 28.6% | 15.2% | 6.8% | 23.4% | 20.9% | 0.6% | 4.5% |
| casual 2h | 577,724 | 30.5% | 15.7% | 11.7% | 22.3% | 14.7% | 0.3% | 4.9% |
| casual 3h | 770,669 | 35.7% | 17.1% | 8.8% | 20.0% | 12.1% | 0.2% | 6.1% |
| regular 1h | 446,371 | 27.8% | 20.1% | 5.0% | 21.9% | 20.4% | 0.4% | 4.4% |
| regular 2h | 763,586 | 30.1% | 21.3% | 8.8% | 19.5% | 15.2% | 0.2% | 4.8% |
| regular 3h | 1,104,535 | 33.5% | 21.3% | 12.2% | 16.1% | 10.9% | 0.2% | 5.8% |
| average 1h | 651,158 | 25.5% | 22.7% | 10.4% | 17.8% | 19.1% | 0.6% | 4.0% |
| average 2h | 1,083,949 | 28.8% | 24.6% | 12.5% | 15.4% | 13.8% | 0.3% | 4.6% |
| average 3h | 1,573,802 | 32.7% | 24.6% | 14.3% | 12.7% | 9.6% | 0.2% | 5.8% |
| dedicated 1h | 873,352 | 28.6% | 26.4% | 7.7% | 14.7% | 16.5% | 0.9% | 5.2% |
| dedicated 2h | 1,499,552 | 33.4% | 27.5% | 9.0% | 12.5% | 10.6% | 0.5% | 6.4% |
| dedicated 3h | 2,151,545 | 36.6% | 27.6% | 10.5% | 10.3% | 7.3% | 0.3% | 7.4% |
| hardcore 1h | 1,238,506 | 29.1% | 27.9% | 10.9% | 11.4% | 14.7% | 0.6% | 5.4% |
| hardcore 2h | 2,134,630 | 34.2% | 29.3% | 10.5% | 9.6% | 9.2% | 0.4% | 6.8% |
| hardcore 3h | 3,093,461 | 37.3% | 29.3% | 11.6% | 7.6% | 6.2% | 0.2% | 7.7% |

**T7 month: gems by source, stars, crown, levels, regions**

| Cohort | Gems | levels | hero | daily | weekly | main | Stars (of 1,875) | Crown sum | Levels /125 | Regions |
|---|---|---|---|---|---|---|---|---|---|---|
| casual 1h | 836 | 72 | 0 | 0 | 258 | 506 | 443 | 190,193 | 125 | 5.0 |
| casual 2h | 1259 | 72 | 0 | 0 | 429 | 758 | 592 | 199,391 | 125 | 5.0 |
| casual 3h | 1685 | 72 | 0 | 0 | 513 | 1100 | 603 | 200,047 | 125 | 5.0 |
| regular 1h | 908 | 72 | 0 | 0 | 327 | 510 | 473 | 256,936 | 125 | 5.0 |
| regular 2h | 1511 | 72 | 0 | 0 | 498 | 942 | 612 | 268,379 | 125 | 5.0 |
| regular 3h | 2063 | 72 | 0 | 300 | 591 | 1100 | 617 | 268,907 | 125 | 5.0 |
| average 1h | 1215 | 72 | 38 | 0 | 387 | 719 | 504 | 383,421 | 125 | 5.0 |
| average 2h | 2200 | 72 | 38 | 300 | 558 | 1232 | 627 | 398,132 | 125 | 5.0 |
| average 3h | 2978 | 72 | 38 | 900 | 669 | 1300 | 629 | 400,774 | 125 | 5.0 |
| dedicated 1h | 1374 | 72 | 62 | 0 | 429 | 811 | 605 | 695,863 | 125 | 5.0 |
| dedicated 2h | 2362 | 72 | 62 | 300 | 627 | 1302 | 656 | 717,628 | 125 | 5.0 |
| dedicated 3h | 3075 | 72 | 62 | 900 | 738 | 1303 | 657 | 718,375 | 125 | 5.0 |
| hardcore 1h | 1784 | 84 | 63 | 300 | 471 | 866 | 636 | 1,404,803 | 125 | 5.0 |
| hardcore 2h | 3054 | 84 | 62 | 900 | 687 | 1322 | 672 | 1,447,628 | 125 | 5.0 |
| hardcore 3h | 4663 | 84 | 62 | 2400 | 789 | 1328 | 673 | 1,454,689 | 125 | 5.0 |

## 4. Daily gains (days 1, 2, 3, 7, 14, 30 and the d15-30 average; T2 = stars gained / crown gain / new levels cleared)

**T1 daily coins / gems**

| Cohort | d1 | d2 | d3 | d7 | d14 | d30 | d15-30 avg |
|---|---|---|---|---|---|---|---|
| casual 1h | 18,520 / 13 | 12,015 / 56 | 17,047 / 74 | 10,950 / 48 | 9,305 / 21 | 7,932 / 9 | 9,662 / 15 |
| casual 2h | 29,455 / 64 | 29,602 / 106 | 27,627 / 109 | 19,280 / 41 | 16,496 / 14 | 16,758 / 70 | 17,013 / 30 |
| casual 3h | 43,347 / 135 | 36,522 / 134 | 31,142 / 131 | 28,657 / 18 | 23,211 / 24 | 26,431 / 17 | 24,146 / 53 |
| regular 1h | 23,803 / 16 | 16,029 / 76 | 20,967 / 59 | 14,956 / 65 | 12,834 / 31 | 11,779 / 12 | 13,685 / 16 |
| regular 2h | 36,611 / 62 | 37,731 / 118 | 33,631 / 109 | 25,903 / 50 | 22,581 / 18 | 23,358 / 105 | 22,767 / 43 |
| regular 3h | 57,745 / 150 | 48,065 / 153 | 41,896 / 138 | 40,363 / 31 | 33,532 / 49 | 37,488 / 30 | 35,043 / 65 |
| average 1h | 34,057 / 23 | 23,685 / 92 | 30,373 / 55 | 22,685 / 81 | 21,049 / 52 | 17,478 / 15 | 19,750 / 30 |
| average 2h | 52,428 / 96 | 51,171 / 134 | 46,917 / 112 | 36,006 / 81 | 32,520 / 46 | 32,343 / 62 | 32,312 / 62 |
| average 3h | 79,727 / 184 | 68,551 / 189 | 60,342 / 166 | 55,791 / 100 | 47,050 / 76 | 52,909 / 52 | 50,361 / 85 |
| dedicated 1h | 45,156 / 27 | 36,279 / 115 | 38,600 / 48 | 33,639 / 66 | 30,413 / 52 | 24,173 / 31 | 25,613 / 30 |
| dedicated 2h | 74,525 / 144 | 70,867 / 170 | 60,300 / 120 | 59,461 / 139 | 43,308 / 49 | 48,602 / 32 | 46,268 / 63 |
| dedicated 3h | 108,068 / 212 | 91,393 / 234 | 79,776 / 177 | 67,354 / 107 | 63,492 / 191 | 70,753 / 55 | 70,277 / 59 |
| hardcore 1h | 62,353 / 76 | 51,400 / 136 | 52,380 / 101 | 46,479 / 96 | 45,387 / 34 | 34,480 / 37 | 36,939 / 32 |
| hardcore 2h | 99,118 / 217 | 96,588 / 229 | 85,195 / 211 | 81,690 / 109 | 62,152 / 85 | 69,957 / 53 | 67,140 / 82 |
| hardcore 3h | 144,439 / 336 | 125,445 / 353 | 112,837 / 302 | 98,403 / 119 | 99,717 / 147 | 102,370 / 106 | 101,706 / 107 |

**T2 daily stars gained / crown gain / new levels cleared (best setting)**

| Cohort | d1 | d2 | d3 | d7 | d14 | d30 | d15-30 avg |
|---|---|---|---|---|---|---|---|
| casual 1h | 35 / 12,567 / 16 | 16 / 8,331 / 9 | 28 / 10,393 / 14 | 12 / 6,199 / 7 | 8 / 3,964 / 4 | 8 / 3,198 / 0 | 14.0 / 5,652 / 0.25 |
| casual 2h | 51 / 19,604 / 25 | 44 / 18,649 / 23 | 38 / 15,799 / 21 | 18 / 8,735 / 9 | 20 / 8,499 / 0 | 4 / 171 / 0 | 10.0 / 1,079 / 0.0 |
| casual 3h | 78 / 28,411 / 39 | 52 / 23,787 / 30 | 41 / 18,711 / 22 | 55 / 21,389 / 0 | 18 / 778 / 0 | 0 / 214 / 0 | 5.0 / 295 / 0.0 |
| regular 1h | 37 / 17,925 / 17 | 19 / 12,456 / 9 | 27 / 13,893 / 15 | 14 / 8,908 / 7 | 10 / 6,204 / 4 | 9 / 3,271 / 0 | 15.0 / 7,365 / 0.19 |
| regular 2h | 53 / 26,628 / 25 | 49 / 24,758 / 24 | 38 / 21,854 / 20 | 23 / 13,694 / 10 | 21 / 10,171 / 0 | 3 / 235 / 0 | 10.0 / 1,311 / 0.0 |
| regular 3h | 85 / 39,583 / 41 | 56 / 31,893 / 29 | 43 / 25,850 / 23 | 53 / 26,843 / 0 | 17 / 1,190 / 0 | 0 / 319 / 0 | 4.0 / 516 / 0.0 |
| average 1h | 39 / 27,192 / 17 | 20 / 19,924 / 10 | 29 / 19,915 / 15 | 15 / 15,029 / 7 | 16 / 12,798 / 3 | 8 / 3,212 / 0 | 15.0 / 10,606 / 0.12 |
| average 2h | 58 / 40,466 / 26 | 49 / 37,021 / 23 | 40 / 31,223 / 20 | 24 / 20,210 / 9 | 22 / 14,846 / 0 | 1 / 613 / 0 | 9.0 / 1,864 / 0.0 |
| average 3h | 90 / 58,047 / 41 | 58 / 48,083 / 30 | 45 / 38,449 / 23 | 56 / 37,545 / 0 | 17 / 1,947 / 0 | 0 / 479 / 0 | 3.0 / 974 / 0.0 |
| dedicated 1h | 44 / 49,309 / 17 | 28 / 41,657 / 12 | 33 / 34,239 / 14 | 24 / 29,932 / 11 | 28 / 31,803 / 0 | 8 / 2,978 / 0 | 16.0 / 15,424 / 0.0 |
| dedicated 2h | 73 / 80,961 / 30 | 59 / 74,775 / 26 | 45 / 58,037 / 21 | 57 / 68,854 / 2 | 20 / 7,609 / 0 | 0 / 1,544 / 0 | 4.0 / 2,715 / 0.0 |
| dedicated 3h | 104 / 108,076 / 43 | 73 / 92,111 / 33 | 54 / 73,915 / 25 | 52 / 59,933 / 0 | 5 / 3,080 / 0 | 0 / 914 / 0 | 0.0 / 2,100 / 0.0 |
| hardcore 1h | 46 / 98,420 / 18 | 31 / 83,482 / 12 | 34 / 70,829 / 14 | 26 / 60,536 / 11 | 33 / 67,982 / 0 | 7 / 4,457 / 0 | 16.0 / 30,919 / 0.0 |
| hardcore 2h | 74 / 151,355 / 29 | 65 / 148,372 / 27 | 49 / 120,542 / 21 | 61 / 133,156 / 1 | 19 / 14,214 / 0 | 0 / 3,644 / 0 | 3.0 / 5,981 / 0.0 |
| hardcore 3h | 109 / 213,806 / 43 | 77 / 181,857 / 33 | 61 / 153,410 / 26 | 58 / 127,590 / 0 | 1 / 11,543 / 0 | 0 / 1,729 / 0 | 0.0 / 4,312 / 0.0 |

Reading: day 1 pays 1.3 to 1.7 times day 7 (first clears pay 100 percent, Main goals fall due); coins settle at 50 to 70 percent of day 1 by day 14. For 2-3 h players stars and new levels drop to 0-10 a day after week 2 (no back-fill of lower settings in the model, so this understates stars for patient players).

## 5. Weekly totals (T4 coins / gems / stars gained; T5 board total at week end = levels + Endless/TA)
**T4 weekly totals: coins | gems | stars gained**

| Cohort | W1 | W2 | W3 | W4 |
|---|---|---|---|---|
| casual 1h | 98,793 / 338 / 144 | 76,494 / 264 / 81 | 76,340 / 156 / 124 | 62,068 / 61 / 78 |
| casual 2h | 171,357 / 585 / 224 | 134,152 / 194 / 203 | 118,917 / 118 / 100 | 120,000 / 239 / 56 |
| casual 3h | 224,473 / 694 / 344 | 159,862 / 137 / 180 | 159,947 / 416 / 70 | 173,939 / 403 / 8 |
| regular 1h | 127,081 / 370 / 152 | 100,328 / 274 / 86 | 107,803 / 162 / 137 | 88,074 / 79 / 81 |
| regular 2h | 217,339 / 612 / 240 | 181,976 / 204 / 214 | 158,159 / 152 / 102 | 160,266 / 374 / 49 |
| regular 3h | 309,003 / 787 / 371 | 234,846 / 243 / 185 | 231,599 / 657 / 58 | 254,329 / 316 / 2 |
| average 1h | 184,033 / 420 / 160 | 151,118 / 317 / 98 | 152,371 / 270 / 143 | 129,049 / 176 / 87 |
| average 2h | 308,624 / 750 / 256 | 258,328 / 464 / 229 | 227,726 / 275 / 101 | 225,055 / 567 / 38 |
| average 3h | 437,646 / 1,103 / 398 | 330,381 / 518 / 188 | 332,379 / 864 / 42 | 367,402 / 389 / 0 |
| dedicated 1h | 256,171 / 494 / 203 | 207,378 / 407 / 143 | 193,516 / 232 / 158 | 168,238 / 186 / 84 |
| dedicated 2h | 427,973 / 913 / 343 | 331,288 / 441 / 243 | 310,243 / 695 / 68 | 333,400 / 251 / 1 |
| dedicated 3h | 587,273 / 1,223 / 496 | 439,841 / 904 / 159 | 485,539 / 454 / 2 | 497,043 / 384 / 0 |
| hardcore 1h | 355,150 / 750 / 216 | 292,332 / 522 / 157 | 279,795 / 211 / 166 | 241,756 / 224 / 82 |
| hardcore 2h | 586,276 / 1,264 / 368 | 474,120 / 471 / 250 | 449,024 / 838 / 54 | 484,651 / 373 / 0 |
| hardcore 3h | 818,401 / 1,673 / 533 | 647,757 / 1,277 / 140 | 705,496 / 751 / 0 | 716,975 / 749 / 0 |

**T5 weekly board total at week end: overall (levels + endless/TA)**

| Cohort | W1 | W2 | W3 | W4 |
|---|---|---|---|---|
| casual 1h | 60,871 = 49,281 + 11,590 | 51,489 = 42,753 + 8,736 | 57,124 = 50,440 + 6,685 | 48,853 = 44,216 + 4,637 |
| casual 2h | 98,655 = 81,128 + 17,527 | 88,602 = 82,530 + 6,071 | 77,423 = 72,189 + 5,235 | 66,278 = 60,877 + 5,401 |
| casual 3h | 145,867 = 125,907 + 19,960 | 86,717 = 81,216 + 5,502 | 73,525 = 67,787 + 5,738 | 87,632 = 81,791 + 5,841 |
| regular 1h | 85,966 = 65,129 + 20,837 | 74,172 = 58,792 + 15,380 | 78,865 = 68,109 + 10,757 | 68,941 = 60,697 + 8,244 |
| regular 2h | 137,067 = 105,812 + 31,255 | 118,938 = 108,620 + 10,318 | 102,273 = 93,178 + 9,095 | 81,751 = 72,521 + 9,230 |
| regular 3h | 199,853 = 165,704 + 34,150 | 114,770 = 105,298 + 9,471 | 97,564 = 87,786 + 9,777 | 122,967 = 112,770 + 10,198 |
| average 1h | 129,888 = 93,934 + 35,955 | 119,093 = 91,845 + 27,248 | 114,168 = 98,967 + 15,202 | 108,163 = 94,149 + 14,014 |
| average 2h | 205,841 = 153,814 + 52,027 | 175,715 = 159,685 + 16,030 | 152,576 = 136,927 + 15,649 | 120,714 = 104,935 + 15,779 |
| average 3h | 300,406 = 243,439 + 56,966 | 167,938 = 151,989 + 15,949 | 159,433 = 142,634 + 16,798 | 184,883 = 167,703 + 17,180 |
| dedicated 1h | 257,744 = 181,705 + 76,040 | 250,659 = 189,057 + 61,602 | 219,193 = 192,965 + 26,229 | 202,802 = 175,744 + 27,058 |
| dedicated 2h | 432,060 = 323,157 + 108,903 | 298,046 = 267,944 + 30,102 | 248,894 = 218,309 + 30,584 | 306,529 = 275,096 + 31,433 |
| dedicated 3h | 585,238 = 484,093 + 101,145 | 292,659 = 261,034 + 31,625 | 334,530 = 302,053 + 32,477 | 337,290 = 303,712 + 33,579 |
| hardcore 1h | 514,728 = 365,739 + 148,988 | 518,963 = 397,719 + 121,244 | 456,995 = 403,783 + 53,211 | 412,312 = 357,403 + 54,909 |
| hardcore 2h | 855,210 = 646,365 + 208,845 | 606,193 = 547,203 + 58,990 | 545,248 = 484,290 + 60,958 | 641,565 = 578,885 + 62,679 |
| hardcore 3h | 1,186,981 = 991,211 + 195,770 | 634,763 = 570,809 + 63,954 | 696,299 = 630,724 + 65,575 | 698,645 = 630,539 + 68,106 |

## 6. Time to buy
Assumption "all saved": every coin (or gem) is kept for ONE item; the day is read from the cumulative total with a linear step inside the day; gems = gems only (no packs bought). T9: coins again, but the first 80,000 coins first buy one Common (20,000) + one Uncommon (60,000).

**T8 Day on which ONE copy is affordable if all coins (c) or all gems (g) are saved; >30 = not within the month**

| Cohort | Common | Uncommon | Rare | Elite | Legendary |
|---|---|---|---|---|---|
| casual 1h | c 1.1 / g 8.0 | c 4.0 / g >30 | c 14.5 / g >30 | c >30 / g >30 | c >30 / g >30 |
| casual 2h | c 0.7 / g 4.1 | c 2.0 / g 29.2 | c 7.4 / g >30 | c 25.4 / g >30 | c >30 / g >30 |
| casual 3h | c 0.5 / g 3.0 | c 1.5 / g 20.6 | c 5.5 / g >30 | c 19.0 / g >30 | c >30 / g >30 |
| regular 1h | c 0.8 / g 7.5 | c 3.0 / g >30 | c 10.6 / g >30 | c >30 / g >30 | c >30 / g >30 |
| regular 2h | c 0.5 / g 3.9 | c 1.6 / g 26.1 | c 5.6 / g >30 | c 18.5 / g >30 | c >30 / g >30 |
| regular 3h | c 0.3 / g 2.7 | c 1.0 / g 16.5 | c 3.8 / g >30 | c 12.7 / g >30 | c >30 / g >30 |
| average 1h | c 0.6 / g 6.8 | c 2.1 / g 29.1 | c 6.8 / g >30 | c 21.6 / g >30 | c >30 / g >30 |
| average 2h | c 0.4 / g 3.4 | c 1.1 / g 13.7 | c 3.7 / g >30 | c 12.0 / g >30 | c >30 / g >30 |
| average 3h | c 0.3 / g 2.2 | c 0.8 / g 8.0 | c 2.5 / g >30 | c 8.3 / g >30 | c 23.9 / g >30 |
| dedicated 1h | c 0.4 / g 5.7 | c 1.4 / g 23.4 | c 4.7 / g >30 | c 15.1 / g >30 | c >30 / g >30 |
| dedicated 2h | c 0.3 / g 2.7 | c 0.8 / g 11.1 | c 2.6 / g >30 | c 8.3 / g >30 | c 24.8 / g >30 |
| dedicated 3h | c 0.2 / g 1.8 | c 0.6 / g 6.8 | c 1.8 / g >30 | c 5.7 / g >30 | c 17.3 / g >30 |
| hardcore 1h | c 0.3 / g 3.6 | c 1.0 / g 12.4 | c 3.3 / g >30 | c 10.6 / g >30 | c >30 / g >30 |
| hardcore 2h | c 0.2 / g 1.8 | c 0.6 / g 6.4 | c 1.8 / g >30 | c 5.9 / g >30 | c 17.0 / g >30 |
| hardcore 3h | c 0.1 / g 1.2 | c 0.4 / g 3.8 | c 1.3 / g 20.0 | c 4.1 / g >30 | c 11.8 / g >30 |

**T9 day to afford with coins if the first 80,000 coins went to 1 Common + 1 Uncommon**

| Cohort | Rare | Elite | Legendary |
|---|---|---|---|
| casual 1h | 21.9 | >30 | >30 |
| casual 2h | 11.3 | >30 | >30 |
| casual 3h | 8.5 | 22.5 | >30 |
| regular 1h | 16.1 | >30 | >30 |
| regular 2h | 8.5 | 22.0 | >30 |
| regular 3h | 5.8 | 15.1 | >30 |
| average 1h | 10.4 | 26.0 | >30 |
| average 2h | 5.7 | 14.4 | >30 |
| average 3h | 3.9 | 10.0 | 25.4 |
| dedicated 1h | 7.1 | 17.9 | >30 |
| dedicated 2h | 4.0 | 9.9 | 26.5 |
| dedicated 3h | 2.8 | 6.9 | 18.4 |
| hardcore 1h | 4.9 | 12.5 | >30 |
| hardcore 2h | 2.8 | 6.9 | 18.3 |
| hardcore 3h | 1.9 | 4.8 | 12.6 |

Reading: a power-up costs 0.0-0.5 days of coins for everyone (5,000 c: 0.0-0.3 days, 10,000 c: 0.1-0.5) and 0.3-4.2 days of gems (100 g: 0.3-2.4, 200 g: 0.6-4.2). Coins, all saved: Common day 0.1-1.1, Uncommon 0.4-4.0, Rare 1.3 (hardcore 3 h) to 14.5 (casual 1 h), Elite (500,000) day 4.1 (hardcore 3 h) to 25.4 (casual 2 h) and NOT inside the month for casual 1 h and regular 1 h, Legendary (1,250,000) inside the month only for hardcore 3 h (11.8), hardcore 2 h (17.0), dedicated 3 h (17.3), average 3 h (23.9) and dedicated 2 h (24.8). If the first 80,000 coins go to one Common + one Uncommon (T9) the Rare comes 1.9-21.9 days, the Elite 4.8-26.0 days (inside the month for 12 of 15 cohorts) and the Legendary 12.6-26.5 days for the same 5 cohorts. Gems alone: Common (400 g) day 1.2-8.0, Uncommon (1,200 g) day 3.8-29.2 (not in the month for casual 1 h, regular 1 h), Rare (3,600 g) only hardcore 3 h (day 20), Elite and Legendary never.

## 7. Comparison with the previous final model
**T11 coins per day previous final model vs now (with ads)**

| Cohort | d7 old | d7 new | x | d30 old | d30 new | x | month old | month new | x | month gems old/new |
|---|---|---|---|---|---|---|---|---|---|---|
| casual 1h | 7,299 | 10,950 | 1.50 | 5,302 | 7,932 | 1.50 | 219,674 | 329,879 | 1.50 | 836/836 |
| casual 2h | 12,926 | 19,280 | 1.49 | 11,199 | 16,758 | 1.50 | 385,402 | 577,724 | 1.50 | 1,259/1,259 |
| casual 3h | 19,080 | 28,657 | 1.50 | 17,650 | 26,431 | 1.50 | 514,353 | 770,669 | 1.50 | 1,685/1,685 |
| regular 1h | 9,940 | 14,956 | 1.50 | 7,879 | 11,779 | 1.49 | 296,718 | 446,371 | 1.50 | 908/908 |
| regular 2h | 17,260 | 25,903 | 1.50 | 15,558 | 23,358 | 1.50 | 509,137 | 763,586 | 1.50 | 1,511/1,511 |
| regular 3h | 26,913 | 40,363 | 1.50 | 25,070 | 37,488 | 1.50 | 736,986 | 1,104,535 | 1.50 | 2,063/2,063 |
| average 1h | 15,077 | 22,685 | 1.50 | 11,681 | 17,478 | 1.50 | 434,079 | 651,158 | 1.50 | 1,215/1,215 |
| average 2h | 24,080 | 36,006 | 1.50 | 21,565 | 32,343 | 1.50 | 723,281 | 1,083,949 | 1.50 | 2,200/2,200 |
| average 3h | 37,390 | 55,791 | 1.49 | 35,376 | 52,909 | 1.50 | 1,050,796 | 1,573,802 | 1.50 | 2,978/2,978 |
| dedicated 1h | 22,308 | 33,639 | 1.51 | 16,165 | 24,173 | 1.50 | 582,334 | 873,352 | 1.50 | 1,374/1,374 |
| dedicated 2h | 39,899 | 59,461 | 1.49 | 32,465 | 48,602 | 1.50 | 1,000,169 | 1,499,552 | 1.50 | 2,362/2,362 |
| dedicated 3h | 45,048 | 67,354 | 1.50 | 47,238 | 70,753 | 1.50 | 1,435,824 | 2,151,545 | 1.50 | 3,075/3,075 |
| hardcore 1h | 31,019 | 46,479 | 1.50 | 23,048 | 34,480 | 1.50 | 826,801 | 1,238,506 | 1.50 | 1,784/1,784 |
| hardcore 2h | 54,583 | 81,690 | 1.50 | 46,698 | 69,957 | 1.50 | 1,424,996 | 2,134,630 | 1.50 | 3,054/3,054 |
| hardcore 3h | 65,741 | 98,403 | 1.50 | 68,359 | 102,370 | 1.50 | 2,065,395 | 3,093,461 | 1.50 | 4,663/4,663 |

Coins per day source by source: Levels 8,990 -> 13,426 (x1.49), Endless/TA 6,935 -> 10,396 (1.50), Daily 2,900 -> 4,350 (1.50), Weekly 3,539 -> 5,308 (1.50), Main 2,986 -> 4,514 (1.51), hero bonus 100 -> 150, Ads 1,675 -> 2,506 (mean over 15 cohorts, days 1-30). Stars, crowns, gems and regions are IDENTICAL to the previous report (same seeds, same behaviour).

Why: (1) level and Endless/TA payouts went from x1.5 to x2.25 of the formula (factor 1.5); (2) Daily +50 percent, Weekly 40,000 -> 60,000, Main 50,000 -> 75,000, hero milestone coins +50 percent, so every coin source is x1.50 and the source shares do not change; (3) the new floors rule (0 coins under 5 floors, 15 percent at 5-10) moves honest level coins by under 1 percent, because honest failures seldom end under 11 floors. Prices went x2.5 (Common 8,000 -> 20,000, Elite 200,000 -> 500,000) against income x1.5, so every hero takes 1.67 times longer to reach than before.

## 8. Farming check under the final rules
Loops use the real formula (`CoinPayoutRules.Payout` x `RunPayRates`); the seconds per run are MY assumptions: 8 s menu to death under 5 floors, 11 s at 5-10 floors, 16 s at 11+ floors, 26 s take 2 stars then die, 60 s honest 2-star repeat, 80 s honest 3-star repeat with a 35 combo (hardcore).

| Loop | Setting (region) | coins/run | s/run | coins/h uncapped | slots/h needed (10 runs a day each) |
|---|---|---|---|---|---|
| A0 die at once, <5 floors, 0 stars | R1 Relaxed | 0 | 8 | 0 | 45 |
| A1 die at 5-10 floors, 0 stars | R1 Relaxed | 20 | 11 | 6,545 | 33 |
| A2 die at 11+ floors, 0 stars | R1 Relaxed | 30 | 16 | 6,750 | 22 |
| B take 2 stars (10 combo) then die, cleared level | R1 Relaxed | 110 | 26 | 15,231 | 14 |
| C1 honest repeat, 2 stars, 10 combo | R1 Relaxed | 220 | 60 | 13,200 | 6 |
| C3 honest repeat 3 stars, 35 combo (hardcore) | R1 Relaxed | 390 | 80 | 17,550 | 4 |
| D first clear 3 stars (one-off) | R1 Relaxed | 770 | 80 | 34,650 | 4 |
| A0 die at once, <5 floors, 0 stars | R1 Normal | 0 | 8 | 0 | 45 |
| A1 die at 5-10 floors, 0 stars | R1 Normal | 20 | 11 | 6,545 | 33 |
| A2 die at 11+ floors, 0 stars | R1 Normal | 40 | 16 | 9,000 | 22 |
| B take 2 stars (10 combo) then die, cleared level | R1 Normal | 120 | 26 | 16,615 | 14 |
| C1 honest repeat, 2 stars, 10 combo | R1 Normal | 240 | 60 | 14,400 | 6 |
| C3 honest repeat 3 stars, 35 combo (hardcore) | R1 Normal | 420 | 80 | 18,900 | 4 |
| D first clear 3 stars (one-off) | R1 Normal | 840 | 80 | 37,800 | 4 |
| A0 die at once, <5 floors, 0 stars | R1 Insane | 0 | 8 | 0 | 45 |
| A1 die at 5-10 floors, 0 stars | R1 Insane | 20 | 11 | 6,545 | 33 |
| A2 die at 11+ floors, 0 stars | R1 Insane | 40 | 16 | 9,000 | 22 |
| B take 2 stars (10 combo) then die, cleared level | R1 Insane | 140 | 26 | 19,385 | 14 |
| C1 honest repeat, 2 stars, 10 combo | R1 Insane | 270 | 60 | 16,200 | 6 |
| C3 honest repeat 3 stars, 35 combo (hardcore) | R1 Insane | 480 | 80 | 21,600 | 4 |
| D first clear 3 stars (one-off) | R1 Insane | 960 | 80 | 43,200 | 4 |
| A0 die at once, <5 floors, 0 stars | R5 Insane | 0 | 8 | 0 | 45 |
| A1 die at 5-10 floors, 0 stars | R5 Insane | 30 | 11 | 9,818 | 33 |
| A2 die at 11+ floors, 0 stars | R5 Insane | 40 | 16 | 9,000 | 22 |
| B take 2 stars (10 combo) then die, cleared level | R5 Insane | 140 | 26 | 19,385 | 14 |
| C1 honest repeat, 2 stars, 10 combo | R5 Insane | 290 | 60 | 17,400 | 6 |
| C3 honest repeat 3 stars, 35 combo (hardcore) | R5 Insane | 500 | 80 | 22,500 | 4 |
| D first clear 3 stars (one-off) | R5 Insane | 1000 | 80 | 45,000 | 4 |

Honest play (model, days 14-30) against the farm loops, level coins only:

| Cohort | honest LEVEL coins/h of level play (d14-30) | honest ALL coins/h played (no ads) | best farm loop B R5 Insane / honest level | A2 R5 Insane / honest level |
|---|---|---|---|---|
| casual 1h | 3,769 | 9,199 | 5.1x | 2.4x |
| casual 2h | 3,370 | 8,062 | 5.8x | 2.7x |
| casual 3h | 3,858 | 7,467 | 5.0x | 2.3x |
| regular 1h | 5,355 | 13,037 | 3.6x | 1.7x |
| regular 2h | 4,686 | 10,828 | 4.1x | 1.9x |
| regular 3h | 5,590 | 10,873 | 3.5x | 1.6x |
| average 1h | 7,759 | 19,029 | 2.5x | 1.2x |
| average 2h | 6,868 | 15,402 | 2.8x | 1.3x |
| average 3h | 8,554 | 15,590 | 2.3x | 1.1x |
| dedicated 1h | 12,213 | 24,519 | 1.6x | 0.7x |
| dedicated 2h | 12,708 | 21,379 | 1.5x | 0.7x |
| dedicated 3h | 14,485 | 21,257 | 1.3x | 0.6x |
| hardcore 1h | 19,166 | 35,405 | 1.0x | 0.5x |
| hardcore 2h | 20,383 | 30,893 | 1.0x | 0.4x |
| hardcore 3h | 23,104 | 30,817 | 0.8x | 0.4x |

Results:
- **A0 (dies at once, under 5 floors) pays 0** and is not a paid run: closed.
- **A1 (5-10 floors) 15 percent**: 20-30 coins a run, 6,500-9,800 coins/h; **A2 (dies at 11+ floors, 0 stars, 25 percent)** 30-40 coins a run, 6,750-9,000 coins/h, needs 22 slots an hour. A2 (9,000 at Insane) is 0.4-0.5x honest level coins for hardcore, 0.6-0.7x dedicated, 1.1-1.3x average, 1.6-1.9x regular, 2.3-2.7x casual. Against ALL honest income per hour (column 3 of the table above: 7,467 to 35,405) A2 is above casual 2 h and 3 h (8,062 and 7,467), about equal casual 1 h (9,199) and below every other cohort; a farmer also loses Daily, Weekly, Main, stars and crowns, so A2 beats honest play only for casual players who would otherwise earn mostly by playing, and only by 10-20 percent. Not closed for them, but not a large hole.
- **B (2 stars then die on an already cleared level, 25 percent)** 110-140 coins a run, 15,200-19,400 coins/h at 26 s a run (14 slots an hour). B is 11-20 percent above the honest 2-star repeat C1 (13,200-17,400 at 60 s, 50 percent) and 10-15 percent below the honest hardcore 3-star repeat C3 (17,550-22,500). Against the model's honest level coins B is 5x casual, 2.5x average, 1.3-1.6x dedicated and 0.8-1.0x hardcore, but taking 2 stars with 10 combo steps in 26 s needs dedicated or hardcore skill. The cap holds it: 10 paid runs per slot and day = 140,000 coins a day per 100 slots at R5 Insane (125 slots 175,000, 625 slots 875,000; the cap binds only after about 9 h a day at 125 slots). A 3 h session of B makes about 58,000 coins.
- So the "suicide beats finishing" hole is only half closed: B still beats an honest 2-star repeat by 11-20 percent of coins per hour. Options for the owner: pay a failed repeat 20 percent, or pay it only from 3 stars. Nothing was changed.
- Honest play meets the 10-run cap on average 0.16 slots a day per player (cohort-day maximum 1.48 slots).

## 9. Notes
- Daily 12,000 coins needs all 500 points; the model uses 140-520 points by cohort. Gems: month 836 (casual 1 h) to 4,663 (hardcore 3 h), so 25,000 gems for a Legendary takes about 5 months at best.
- Leaderboard entry limits are not tested here.
