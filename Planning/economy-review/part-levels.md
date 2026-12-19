# Level economy: coins, gems, stars, crowns per level, setting and region (regions 1-5)

Date 2026-12-19. Read-only calculation from the real code (RunPayRates, CoinPayoutRules with `PayoutBoostPercent` 225, FailedRunRules, GemLevels incl. the real xoshiro roll on each level seed). Full table: `levels_625.csv` (625 rows = 5 regions x 25 levels x 5 settings; columns explained below).

## Legend and assumptions

- **Full amount** = ((56 + 48 x stars) x region factor [R1 100%, R2-5 105%] + combo part) x setting bonus (Relaxed 0, Easy 5, Normal 10, Hard 15, Insane 25%) x 2.25, rounded to 10. `full_Nstar` = N stars, no combo. `full_3star_combo10` = 3 stars + a typical combo of 10 steps (50 sim coins = 40 coins at 4 per step, x factor).
- **Run kinds (percent of the full amount, `RunPayRates`)**: completed 3 stars first clear 100; completed 2 stars first 75; completed 0-1 star 25 (always); completed repeat (level already cleared in this setting) 50 for 2-3 stars; failed 3 stars first 75 (counts as clear); failed 2 stars first 50 (clear); failed 0-1 star first 25 (no clear; 0 stars: under 5 floors 0, 5-10 floors 15, 11+ 25); failed on an already cleared level 25 whatever the stars. Percent rounded half up to 10 (`RunPayRates.Apply`). The CSV run columns use combo 0 (no combo).
- CSV run columns: `completed_3star_first`, `completed_2star_first`, `completed_1star`, `completed_0star`, `completed_repeat_3star` (also the value for 2 stars), `failed_3star_first_clear`, `failed_2star_first_clear`, `failed_1star_first`, `failed_0star_11plus_floors`, `failed_repeat_3star` (25%), `failed_0star_5to10_floors` (15%).
- **Daily cap**: 10 paid runs per level per setting per reward day, the 11th pays 0 coins (stars, clear, crown, gems unaffected). `daily_max_first_day` = first clear at 3 stars (100%) + 9 completed 3-star repeats (50% each). `daily_max_steady_repeat` = 10 completed repeats (level cleared already). `daily_worst_failed_repeats` = 10 failed repeats at 25% (3 stars collected).
- **Gems** are paid once per LEVEL on the first clear in ANY setting (not per setting): fixed 1/2/2/3/4 on levels 5/10/15/20/25; collectible gems 2 or 3 on a seeded half of these levels (computed with the real `GemLevels.GemsInLevel` on the level seed, ported to Python; the roll is the same on all five settings). `gems_first_clear_max` = fixed + collectible (all picked up), before the hero bonus. In the region totals below gems are counted ONCE per level, not x5.
- **Hero milestone bonus** (first clear of levels 5/10/15/20/25 only, hero selected for the run, fixed: no factor, no setting bonus, no x2.25): coins 75/150/300/450/750 and sure gems 0/1/2/3/5 for Common/Uncommon/Rare/Elite/Legendary, plus 1 more gem at 50% for the four upper tiers. Once per level (any setting). A failed 2+ star clear pays it too. Region totals below use a COMMON hero unless said.
- **Stars**: 3 per level per setting (75 per region per setting, 375 per region over all five settings).
- **Special level type**: from `SPECIAL_PLACEMENT` (same for all five settings); everything else is a Regular Run. Gem levels 5/10/15/20/25 are Regular Runs.
- **Crown** = (floors + chain squares) x 5 x (1 + setting bonus), half up. `crown_clean_chain12` = floors = the level's target rows (60/75/90/105/120/150 for levels 1 / 2-5 / 6-10 / 11-15 / 16-20 / 21-25) plus ONE chain of 12 landings (144). `crown_failed_55pct` = 55% of the floors (half up) plus the same 144 chain. These are assumptions, not measured bot values.
- Not computed here (other parts): Endless, Time Attack, weekly rewards. Hero milestone coins are NOT inside the level amounts.

## Headline: total coins to first-clear all 25 levels of a region (no combo, no hero bonus)

### A) every level cleared by a COMPLETED run with 3 stars (100%)

| Region | Relaxed | Easy | Normal | Hard | Insane |
|---|---:|---:|---:|---:|---:|
| R1 | 11,250 | 11,750 | 12,500 | 13,000 | 14,000 |
| R2 | 11,750 | 12,500 | 13,000 | 13,500 | 14,750 |
| R3 | 11,750 | 12,500 | 13,000 | 13,500 | 14,750 |
| R4 | 11,750 | 12,500 | 13,000 | 13,500 | 14,750 |
| R5 | 11,750 | 12,500 | 13,000 | 13,500 | 14,750 |
| **All 5 regions** | 58,250 | 61,750 | 64,500 | 67,000 | 73,000 |

### B) every level cleared by a FAILED run with exactly 2 stars (50%, the cheapest clear)

| Region | Relaxed | Easy | Normal | Hard | Insane |
|---|---:|---:|---:|---:|---:|
| R1 | 4,250 | 4,500 | 4,750 | 5,000 | 5,500 |
| R2 | 4,500 | 4,750 | 5,000 | 5,250 | 5,750 |
| R3 | 4,500 | 4,750 | 5,000 | 5,250 | 5,750 |
| R4 | 4,500 | 4,750 | 5,000 | 5,250 | 5,750 |
| R5 | 4,500 | 4,750 | 5,000 | 5,250 | 5,750 |
| **All 5 regions** | 22,250 | 23,500 | 24,750 | 26,000 | 28,500 |

### C) completed first clear at 3 stars WITH a combo of 10 steps on every level (100% of `full_3star_combo10`)

| Region | Relaxed | Easy | Normal | Hard | Insane |
|---|---:|---:|---:|---:|---:|
| R1 | 13,500 | 14,250 | 14,750 | 15,500 | 17,000 |
| R2 | 14,250 | 15,000 | 15,500 | 16,250 | 17,750 |
| R3 | 14,250 | 15,000 | 15,500 | 16,250 | 17,750 |
| R4 | 14,250 | 15,000 | 15,500 | 16,250 | 17,750 |
| R5 | 14,250 | 15,000 | 15,500 | 16,250 | 17,750 |

All 125 levels x 5 settings, completed 3-star first clears: **324,500 coins**; as failed 2-star clears: **125,000 coins** (39% of it).

## Gems and hero bonus: first clear of the whole region (counted once, not per setting)

| Region | Fixed gems | Collectible gems on levels (all picked up) | Levels with collectible gems | Total gems max (Common hero) | Hero bonus coins Common (5 levels) |
|---|---:|---:|---|---:|---:|
| R1 | 12 | 2 | L25(2) | 14 | 375 |
| R2 | 12 | 10 | L5(2), L10(3), L20(3), L25(2) | 22 | 375 |
| R3 | 12 | 8 | L5(3), L15(3), L25(2) | 20 | 375 |
| R4 | 12 | 7 | L5(2), L10(3), L15(2) | 19 | 375 |
| R5 | 12 | 0 | - | 12 | 375 |

All 5 regions: 87 gems at most from levels (12 fixed per region = 60, plus the collectible rolls). With a Legendary hero add 5 sure gems + 50% of 1 on each of the 25 milestone levels (125 sure + about 12.5 expected = about 137 gems) and 750 coins each time (18,750 coins in total over the 25 levels); Elite 3 sure; Rare 2; Uncommon 1.

Hero bonus coins per region (5 milestone levels): Common 375, Uncommon 750, Rare 1,500, Elite 2,250, Legendary 3,750.

## Per-region, per-setting summaries (averages over the 25 levels unless stated)

### Region 1 (coin factor 100%)

| Setting | Full 3-star | Full 3-star + combo10 | Completed 3-star first | Completed 2-star first | Completed repeat | Failed 3-star clear | Failed 2-star clear | Failed repeat | Daily max day 1 (avg/level) | Daily max steady (avg) | Daily worst failed (avg) | First-clear total 25 lvls (3-star) | Stars (per setting) | Typical crown avg | Failed-run crown avg |
|---|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|
| Relaxed | 450 | 540 | 450 | 260 | 230 | 340 | 170 | 110 | 2,520 | 2,300 | 1,100 | 11,250 | 75 | 1,257 | 1,016 |
| Easy | 470 | 570 | 470 | 270 | 240 | 350 | 180 | 120 | 2,630 | 2,400 | 1,200 | 11,750 | 75 | 1,320 | 1,068 |
| Normal | 500 | 590 | 500 | 290 | 250 | 380 | 190 | 130 | 2,750 | 2,500 | 1,300 | 12,500 | 75 | 1,383 | 1,118 |
| Hard | 520 | 620 | 520 | 290 | 260 | 390 | 200 | 130 | 2,860 | 2,600 | 1,300 | 13,000 | 75 | 1,446 | 1,169 |
| Insane | 560 | 680 | 560 | 320 | 280 | 420 | 220 | 140 | 3,080 | 2,800 | 1,400 | 14,000 | 75 | 1,571 | 1,271 |

### Region 2 (coin factor 105%)

| Setting | Full 3-star | Full 3-star + combo10 | Completed 3-star first | Completed 2-star first | Completed repeat | Failed 3-star clear | Failed 2-star clear | Failed repeat | Daily max day 1 (avg/level) | Daily max steady (avg) | Daily worst failed (avg) | First-clear total 25 lvls (3-star) | Stars (per setting) | Typical crown avg | Failed-run crown avg |
|---|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|
| Relaxed | 470 | 570 | 470 | 270 | 240 | 350 | 180 | 120 | 2,630 | 2,400 | 1,200 | 11,750 | 75 | 1,257 | 1,016 |
| Easy | 500 | 600 | 500 | 290 | 250 | 380 | 190 | 130 | 2,750 | 2,500 | 1,300 | 12,500 | 75 | 1,320 | 1,068 |
| Normal | 520 | 620 | 520 | 300 | 260 | 390 | 200 | 130 | 2,860 | 2,600 | 1,300 | 13,000 | 75 | 1,383 | 1,118 |
| Hard | 540 | 650 | 540 | 310 | 270 | 410 | 210 | 140 | 2,970 | 2,700 | 1,400 | 13,500 | 75 | 1,446 | 1,169 |
| Insane | 590 | 710 | 590 | 340 | 300 | 440 | 230 | 150 | 3,290 | 3,000 | 1,500 | 14,750 | 75 | 1,571 | 1,271 |

### Region 3 (coin factor 105%)

| Setting | Full 3-star | Full 3-star + combo10 | Completed 3-star first | Completed 2-star first | Completed repeat | Failed 3-star clear | Failed 2-star clear | Failed repeat | Daily max day 1 (avg/level) | Daily max steady (avg) | Daily worst failed (avg) | First-clear total 25 lvls (3-star) | Stars (per setting) | Typical crown avg | Failed-run crown avg |
|---|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|
| Relaxed | 470 | 570 | 470 | 270 | 240 | 350 | 180 | 120 | 2,630 | 2,400 | 1,200 | 11,750 | 75 | 1,257 | 1,016 |
| Easy | 500 | 600 | 500 | 290 | 250 | 380 | 190 | 130 | 2,750 | 2,500 | 1,300 | 12,500 | 75 | 1,320 | 1,068 |
| Normal | 520 | 620 | 520 | 300 | 260 | 390 | 200 | 130 | 2,860 | 2,600 | 1,300 | 13,000 | 75 | 1,383 | 1,118 |
| Hard | 540 | 650 | 540 | 310 | 270 | 410 | 210 | 140 | 2,970 | 2,700 | 1,400 | 13,500 | 75 | 1,446 | 1,169 |
| Insane | 590 | 710 | 590 | 340 | 300 | 440 | 230 | 150 | 3,290 | 3,000 | 1,500 | 14,750 | 75 | 1,571 | 1,271 |

### Region 4 (coin factor 105%)

| Setting | Full 3-star | Full 3-star + combo10 | Completed 3-star first | Completed 2-star first | Completed repeat | Failed 3-star clear | Failed 2-star clear | Failed repeat | Daily max day 1 (avg/level) | Daily max steady (avg) | Daily worst failed (avg) | First-clear total 25 lvls (3-star) | Stars (per setting) | Typical crown avg | Failed-run crown avg |
|---|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|
| Relaxed | 470 | 570 | 470 | 270 | 240 | 350 | 180 | 120 | 2,630 | 2,400 | 1,200 | 11,750 | 75 | 1,257 | 1,016 |
| Easy | 500 | 600 | 500 | 290 | 250 | 380 | 190 | 130 | 2,750 | 2,500 | 1,300 | 12,500 | 75 | 1,320 | 1,068 |
| Normal | 520 | 620 | 520 | 300 | 260 | 390 | 200 | 130 | 2,860 | 2,600 | 1,300 | 13,000 | 75 | 1,383 | 1,118 |
| Hard | 540 | 650 | 540 | 310 | 270 | 410 | 210 | 140 | 2,970 | 2,700 | 1,400 | 13,500 | 75 | 1,446 | 1,169 |
| Insane | 590 | 710 | 590 | 340 | 300 | 440 | 230 | 150 | 3,290 | 3,000 | 1,500 | 14,750 | 75 | 1,571 | 1,271 |

### Region 5 (coin factor 105%)

| Setting | Full 3-star | Full 3-star + combo10 | Completed 3-star first | Completed 2-star first | Completed repeat | Failed 3-star clear | Failed 2-star clear | Failed repeat | Daily max day 1 (avg/level) | Daily max steady (avg) | Daily worst failed (avg) | First-clear total 25 lvls (3-star) | Stars (per setting) | Typical crown avg | Failed-run crown avg |
|---|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|
| Relaxed | 470 | 570 | 470 | 270 | 240 | 350 | 180 | 120 | 2,630 | 2,400 | 1,200 | 11,750 | 75 | 1,257 | 1,016 |
| Easy | 500 | 600 | 500 | 290 | 250 | 380 | 190 | 130 | 2,750 | 2,500 | 1,300 | 12,500 | 75 | 1,320 | 1,068 |
| Normal | 520 | 620 | 520 | 300 | 260 | 390 | 200 | 130 | 2,860 | 2,600 | 1,300 | 13,000 | 75 | 1,383 | 1,118 |
| Hard | 540 | 650 | 540 | 310 | 270 | 410 | 210 | 140 | 2,970 | 2,700 | 1,400 | 13,500 | 75 | 1,446 | 1,169 |
| Insane | 590 | 710 | 590 | 340 | 300 | 440 | 230 | 150 | 3,290 | 3,000 | 1,500 | 14,750 | 75 | 1,571 | 1,271 |

Daily cap totals if a player replays EVERY level of a region the maximum 10 times in one day (not realistic, a ceiling): sum over 25 levels of the steady-state value.

| Region | Relaxed | Easy | Normal | Hard | Insane |
|---|---:|---:|---:|---:|---:|
| R1 steady 10 completed repeats x 25 levels | 57,500 | 60,000 | 62,500 | 65,000 | 70,000 |
| R2 steady 10 completed repeats x 25 levels | 60,000 | 62,500 | 65,000 | 67,500 | 75,000 |
| R3 steady 10 completed repeats x 25 levels | 60,000 | 62,500 | 65,000 | 67,500 | 75,000 |
| R4 steady 10 completed repeats x 25 levels | 60,000 | 62,500 | 65,000 | 67,500 | 75,000 |
| R5 steady 10 completed repeats x 25 levels | 60,000 | 62,500 | 65,000 | 67,500 | 75,000 |
| R1 worst: 10 failed repeats x 25 levels | 27,500 | 30,000 | 32,500 | 32,500 | 35,000 |
| R2 worst: 10 failed repeats x 25 levels | 30,000 | 32,500 | 32,500 | 35,000 | 37,500 |
| R3 worst: 10 failed repeats x 25 levels | 30,000 | 32,500 | 32,500 | 35,000 | 37,500 |
| R4 worst: 10 failed repeats x 25 levels | 30,000 | 32,500 | 32,500 | 35,000 | 37,500 |
| R5 worst: 10 failed repeats x 25 levels | 30,000 | 32,500 | 32,500 | 35,000 | 37,500 |

## Region 1 detail: milestone and special levels (Relaxed / Insane)

`3-star first` = completed first clear, no combo. Gems = fixed + collectible (all picked up).

| Lvl | Type | Rows | 3-star first Relaxed | 3-star first Insane | Failed 2-star clear Relaxed | Failed 2-star clear Insane | Repeat 3-star Relaxed | Repeat Insane | Gems (fixed+coll.) | Hero bonus coins (C) | Crown clean R/I |
|---|---|---:|---:|---:|---:|---:|---:|---:|---|---:|---|
| 5 | Regular Run (gem level) | 75 | 450 | 560 | 170 | 220 | 230 | 280 | 1+0 | 75 | 1,095 / 1,369 |
| 6 | No Wall Touch | 90 | 450 | 560 | 170 | 220 | 230 | 280 | - | 0 | 1,170 / 1,463 |
| 8 | Sky Hoops | 90 | 450 | 560 | 170 | 220 | 230 | 280 | - | 0 | 1,170 / 1,463 |
| 9 | One Life | 90 | 450 | 560 | 170 | 220 | 230 | 280 | - | 0 | 1,170 / 1,463 |
| 10 | Regular Run (gem level) | 90 | 450 | 560 | 170 | 220 | 230 | 280 | 2+0 | 75 | 1,170 / 1,463 |
| 12 | Rival Race | 105 | 450 | 560 | 170 | 220 | 230 | 280 | - | 0 | 1,245 / 1,556 |
| 14 | No Power-ups | 105 | 450 | 560 | 170 | 220 | 230 | 280 | - | 0 | 1,245 / 1,556 |
| 15 | Regular Run (gem level) | 105 | 450 | 560 | 170 | 220 | 230 | 280 | 2+0 | 75 | 1,245 / 1,556 |
| 16 | Keep Moving | 120 | 450 | 560 | 170 | 220 | 230 | 280 | - | 0 | 1,320 / 1,650 |
| 20 | Regular Run (gem level) | 120 | 450 | 560 | 170 | 220 | 230 | 280 | 3+0 | 75 | 1,320 / 1,650 |
| 21 | Sprint and Rest | 150 | 450 | 560 | 170 | 220 | 230 | 280 | - | 0 | 1,470 / 1,838 |
| 24 | Sky Hoops | 150 | 450 | 560 | 170 | 220 | 230 | 280 | - | 0 | 1,470 / 1,838 |
| 25 | Regular Run (gem level) | 150 | 450 | 560 | 170 | 220 | 230 | 280 | 4+2 | 75 | 1,470 / 1,838 |

Regular levels of region 1 not listed pay the same as the first row of that setting (the amount does not depend on the level inside a region, only the crown does through the row count). The level only changes gems and the hero bonus.

## Region x special type: how many of each (same in every setting)

| Region | Special levels |
|---|---|
| R1 | 6 No Wall Touch, 8 Sky Hoops, 9 One Life, 12 Rival Race, 14 No Power-ups, 16 Keep Moving, 21 Sprint and Rest, 24 Sky Hoops |
| R2 | 4 No Wall Touch, 7 One Life, 9 Sky Hoops, 12 Rival Race, 13 No Power-ups, 16 Sky Hoops, 18 Keep Moving, 23 Sprint and Rest |
| R3 | 4 Sprint and Rest, 6 One Life, 8 Sky Hoops, 11 No Power-ups, 13 Rival Race, 17 Sky Hoops, 21 No Wall Touch, 23 Keep Moving |
| R4 | 4 No Power-ups, 6 Keep Moving, 7 Sky Hoops, 11 Sky Hoops, 13 Rival Race, 19 No Wall Touch, 22 Sprint and Rest, 24 One Life |
| R5 | 4 No Wall Touch, 6 Sprint and Rest, 9 Keep Moving, 12 Sky Hoops, 14 Sky Hoops, 18 One Life, 21 Rival Race, 24 No Power-ups |

## Checks

- Failed first-clear amounts never exceed finishing (3 star 75 vs 100, 2 star 50 vs 75), failed repeat 25 vs completed repeat 50, ordering 5-10 floors < 11+ floors < 1 star < 2 star < 3 star failed, worst daily <= steady <= day-1 maximum: **OK on all 625 rows**.
- Setting monotonic (Insane >= Hard >= ... >= Relaxed) on every level: **OK**. Region 2-5 pay 5% above region 1 on the same setting (rounding to 10 aside).
- The amount is identical for all 25 levels of a region (the formula has no level term), so the only per-level differences are gems, hero bonus and crown. Level length does NOT raise coins: the 150-row level 25 pays the same as the 60-row level 1.
- Repeat limit: 10 paid runs per level per setting per day. Best day-1 case for one Relaxed R1 level = 2520 coins (450 + 9 x 230); a failed 3-star clear + 9 completed repeats = 2410. Failing on purpose never pays more than finishing.
- Farm check, Relaxed R1: a failed 3-star run (needs the 3 stars, so about the whole climb) pays 110 on a cleared level vs 230 for finishing; 0-star fails past 10 floors pay 30 each, up to 10 a day = 300 per level and setting (no clear, no stars needed). With 25 levels x 5 settings that is a ceiling of 37,500 coins a day per region on Relaxed-R1 numbers; worth a look (a 0-star fail at 11 floors is a few seconds of play).
- Gem rolls: Python port of the xoshiro128** roll reproduces 27 collectible gems over the 25 gem levels of regions 1-5, expectation 31.25; the exact roll is shown per level in the CSV. Not cross-checked against a C# run (no tests run, by instruction).
