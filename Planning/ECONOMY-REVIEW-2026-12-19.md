# Economy review, 2026-12-19 (for owner approval before testing, APK, AAB and deploy)

Status: **nothing has been tested, built or deployed.** All changes below are in the working copy only (uncommitted). Every number is MODELLED from stated assumptions, not measured from players.

## 0. What changed in v1.5 (the rules this review is based on)

| Area | Rule |
|--|--|
| Exchange rate | 1 gem = 50 coins (was 20). Gem prices and gem rewards unchanged |
| Hero prices | Gems 400 / 1,200 / 3,600 / 10,000 / 25,000 unchanged; coins x2.5: 20,000 / 60,000 / 180,000 / 500,000 / 1,250,000 |
| Power-ups | Gems 100 / 150 / 200 unchanged; coins 5,000 / 7,500 / 10,000 |
| Coin packs | Same gem price, coins x2.5 (2,500 to 250,000) |
| Coin rewards | All coin sources x1.5 (level boost 1.5 to 2.25, Daily, Weekly, Main, hero milestone, Endless, Time Attack, prizes) |
| Chests | Same gem price, coins inside x2.5; worth x3.69 (Iron), x5.52 (Gold) |
| Bundles | Regenerated: rate 50, coins x2, PoolVersion 6; worth 3.005 to 5.89, average 4.25 (was 4.54) |
| Subscriptions | Daily coin claims x2.5 (1,500 / 2,500); worth x3.1 / 3.5 / 3.8 / 4.6 unchanged |
| Failed level runs | Pay coins by the rate table: not cleared yet: failed 0-1 star 25 (0 stars: under 5 floors 0 and not a paid run, 5-10 floors 15, 11+ 25), failed 2 stars 50 (clear), failed 3 stars 75 (clear), completed 3 stars 100, completed 2 stars 75, completed 0-1 star 25; cleared: completed 50, failed any stars 25. 10 paid runs per level per setting per day, then 0 coins. A failed run with 2+ stars is a clear (unlock, first-clear gems) |
| Crowns | Failed runs count (best per level and setting per week); needs leaderboard rules version 15 on the server (NOT deployed) |
| Leaderboard limits | Overall 85k, Regions 75k, Endless 11k, ranks 1-3 need 1.5x (config change, NOT deployed) |
| Exit | Exit and Close game end the process safely (crash fix for Android 16) |

## 1. Headline numbers

* Level coins first-clear all 125 levels x 5 settings: 324,500 coins as 3-star completions, 125,000 as 2-star failed clears only.
* Coins do not depend on the level inside a region (all 25 levels pay the same); only gems, hero bonus and crown differ per level.
* Monthly coins per player group: 330k (casual 1h) to 3.09M (hardcore 3h); gems 836 to 4,663.
* Hero prices rose x2.5 against income x1.5, so every hero takes 1.67 times longer to reach than before.
* Shop worth: no item below 1.00 or above 6.00 on the game's own definition; Monthly Premium is 14.5 if its chests are counted at expected card value.

## 2. Open points for the owner (also asked in chat)

See section 2 of the chat summary: the dying-on-purpose loops, how long casual players wait for Elite and Legendary heroes, Monthly Premium, the four smallest coin packs, coins not varying per level, the bundle average.

## Addendum: Elite 400,000 and Legendary 1,000,000 coins (owner 2026-12-19, final; supersedes the old Elite/Legendary buy-time rows)

Decision: hero COIN prices of the top two tiers are x2 instead of x2.5 against the old prices: **Elite 400,000 coins (was 500,000 here), Legendary 1,000,000 coins (was 1,250,000)**. Gems stay 10,000 / 25,000; Common 20,000, Uncommon 60,000, Rare 180,000 coins and all card gem values and worth numbers are unchanged. The rule "coins = gems x 50" now holds only for Common, Uncommon and Rare. The validator and tests were relaxed for Elite and Legendary only.

**Superseded in this file and in the part files:** every Elite and Legendary COIN row or cell that uses 500,000 / 1,250,000 (section 0 hero price row, section 4.1 and "late" days, section 6 T8/T9 Elite and Legendary columns, the "46 / 114 days" reading, the `Legendary 1.25M` side-effect note, the shop table rows in section 3 DOLLARS). Gem rows are unaffected. Old tables are left as they were.

### A. Day on which ONE Elite / Legendary is affordable with coins (all coins saved, no coin spent on anything else)
Source: cumulative coins per day (`Planning/economy-review/players_daily.csv`, 30 days, linear step inside the day). A day above 30 is EXTRAPOLATED with the average of days 24-30 (marked "ext.").

| Cohort | Elite 400,000 | Legendary 1,000,000 | 30-day coins |
|---|---|---|---|
| casual 1h | day 38.3 (ext.) | day 109 (ext.) | 329,882 |
| casual 2h | day 19.6 | day 54.8 (ext.) | 577,726 |
| casual 3h | day 14.7 | day 39.0 (ext.) | 770,669 |
| regular 1h | day 26.1 | day 75.7 (ext.) | 446,371 |
| regular 2h | day 14.0 | day 40.3 (ext.) | 763,584 |
| regular 3h | day 9.7 | day 27.2 | 1,104,535 |
| average 1h | day 16.8 | day 49.6 (ext.) | 651,157 |
| average 2h | day 9.2 | day 27.4 | 1,083,949 |
| average 3h | day 6.3 | day 19.0 | 1,573,802 |
| dedicated 1h | day 12.0 | day 35.3 (ext.) | 873,350 |
| dedicated 2h | day 6.5 | day 19.5 | 1,499,551 |
| dedicated 3h | day 4.5 | day 13.6 | 2,151,546 |
| hardcore 1h | day 8.1 | day 23.1 | 1,238,502 |
| hardcore 2h | day 4.5 | day 13.0 | 2,134,629 |
| hardcore 3h | day 3.2 | day 9.0 | 3,093,463 |

Inside the month: Elite for 14 of 15 cohorts (only casual 1h misses it, day 38); Legendary for 8 of 15 (all of hardcore, dedicated 2h/3h, average 2h/3h, regular 3h). Compared with the superseded 500,000 / 1,250,000 table the waits are 20 percent shorter.

### B. Days of play (month-average income, coins x1.5), replaces the Elite/Legendary coin rows of section 4.1
casual 1h about 37 days (Elite) and 91 days (Legendary); casual 2h 21 / 52; casual 3h 15.5 / 39; average 1h 18.4 / 46; average 2h 11 / 28; average 3h 7.6 / 19; hardcore 1h 9.7 / 24; hardcore 2h 5.6 / 14; hardcore 3h 3.8 / 9.7 (= old value x 0.8).

### C. Shop consequences (arbitrage)
Coin packs are bought with gems (50 to 4,000 gems) and pay 1.00 to 1.25 coins-worth per gem (50 coins = 1 gem; the 250,000-coin pack costs 4,000 gems = 62.5 coins per gem). With Elite and Legendary at x2 the cheapest way to a card is now: buy coin packs with gems, then pay the hero in coins.

| Item | Direct, gems | Via coin packs, gems | Saving | Packs used |
|---|---|---|---|---|
| Elite (400,000 coins) | 10,000 | 6,700 | -33 percent | 250,000 (4,000) + 125,000 (2,200) + 25,000 (500), exactly 400,000 |
| Legendary (1,000,000 coins) | 25,000 | 16,000 | -36 percent | 4 x 250,000 (4,000 each), exactly 1,000,000 |

Pure best-pack rate (62.5 coins per gem): Elite 6,400 gems, Legendary 16,000 gems. So the gem button of Elite and Legendary is dominated (worth 1.00 direct versus 1.49 and 1.56 through packs); the Elite/Legendary rows of the "payout ratio" are 1.00 direct but 1.49 / 1.56 effective. Common to Rare were already arbitraged by the 250,000 pack (1.25): a card costs 320 / 960 / 2,880 gems via that rate against 400 / 1,200 / 3,600 direct (-20 percent); that is not new, only Elite and Legendary became cheaper (-33 / -36 percent). Options if the owner dislikes this: raise the 250,000-coin pack price, drop its bonus (pack 4,000 gems for 200,000 coins), price Elite 500,000 / Legendary 1,250,000 again, or accept it (hero cards from the shop stay far below chest/bundle worth 3.7 to 5.5, so direct and pack routes remain the weaker routes anyway).

Card gem values (chests, bundles, worth numbers) read the GEM prices and are unchanged: Elite 10,000, Legendary 25,000.

---

# PART A. Per level, per setting, per region
(detail: levels_625.csv, 625 rows)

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


---

# PART B. Daily, weekly and monthly gains for 15 player groups
(detail: players_daily.csv, 450 rows; players_summary.csv)

# Players part: coin, gem, star and crown income of 15 cohorts, final code values (2026-12-19)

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


---

# PART C. Shop payout ratios (worth, dollars, days of play)
(detail: shop_items.csv)

# Shop payout review (part-shop), 2026-12-19

Read-only analysis of the FINAL shop content (files changed today). Numbers recomputed from `Assets/Resources/Content/economy/*.json`, `bundles.json` (2,000 bundles) and the game's own worth formulas (`ChestRolls.WorthMultiplier`, `BundleWorth`, `SubscriptionCatalog.TotalGemValue`). Rows for every item (incl. all 2,000 bundles): `shop_items.csv`. Script: scratchpad `shop.py`.

## 0. Inputs and definitions
- Rate 1 gem = 50 coins. Gem value of a hero card = its shop gem price: Common 400, Uncommon 1,200, Rare 3,600, Elite 10,000, Legendary 25,000. Mean power-up = 144.44 gems (9 implemented: 3 x 100, 4 x 150, 2 x 200; the 3 extra `pw_springboots/coindoubler/starseeker` have no gem price and appear in no bundle).
- **WORTH** = (coins/50 + power-ups x gem price + expected card gems) / gems paid. Bundle card EV 1,040 gems (50/40/10 of 400/1,200/3,600). Iron card EV 1,280, Gold card EV 7,660. Subscriptions: the game's own number (`TotalGemValue` x $0.011 / price) counts chests at their gem PRICE (no card luck); I also give a variant with chests at their EV.
- **DOLLARS**: list prices (launch promo is OFF by default, `LaunchPromoActive`). Item $ = cheapest gem-pack combination that covers the gem price (exact DP). Value per $ = value gems / that $ (coins = x50). First-purchase double (packs 50-1,000, once) is shown separately and NOT in the item $.
- **DAYS OF PLAY**: baseline `ECONOMY-FINAL-2026-12-19.md` / `economy_final_summary.csv` (30-day month incl. one-off Main/Weekly/gem levels, daily = month / 30). **Coins x1.5 on every coin source (level, Endless/TA, Daily, Weekly, Main, hero milestone, ad x2)**, gems unchanged. Subscription coins excluded as in the baseline. Coins and gems are NOT convertible by play, so "days to buy" uses the item's own currency (coin items: coin income; gem items: gem income). "Value days" = item value in gems / (coins/50 + gems income), i.e. how many days of play produce the same total value. Late = week 4 rate (the month figure is higher because of one-offs).

| Cohort | coins/day (x1.5) | gems/day | gem-equiv/day (coins/50+gems) | wk4 coins/day | wk4 gems/day |
|---|---|---|---|---|---|
| cas1h | 10,984 | 27.9 | 248 | 8,874 | 8.7 |
| cas2h | 19,270 | 42.0 | 427 | 17,204 | 34.1 |
| cas3h | 25,718 | 56.2 | 571 | 24,889 | 57.6 |
| ave1h | 21,704 | 40.5 | 475 | 18,509 | 25.1 |
| ave2h | 36,164 | 73.3 | 797 | 32,159 | 81.0 |
| ave3h | 52,540 | 99.3 | 1,150 | 52,597 | 55.6 |
| har1h | 41,340 | 59.5 | 886 | 34,615 | 32.0 |
| har2h | 71,250 | 101.8 | 1,527 | 69,348 | 53.3 |
| har3h | 103,270 | 155.4 | 2,221 | 102,585 | 107.0 |
(cas = casual, ave = average, har = hardcore)

## 1. Summary: payout ratio per category

| Category | Worth min / avg / max | Value per $ (gems, cheapest cover) | Verdict |
|---|---|---|---|
| Bundles (2,000, 200-1,000 gems) | 3.00 / 4.25 / 5.89 | 214 / 330 / 494 | inside 3-6; none below 3.0 |
| Chest Iron (400 g) | 3.686 (card luck 1.46-9.51) | 296 | inside 2-6 |
| Chest Gold (1,500 g) | 5.516 (card luck 2.79-17.10) | 487 | inside 2-6, single pull can reach 17 |
| Sub Weekly Starter ($1.99) | 3.09 (chests at EV 3.09) | 281 | inside 3-6 |
| Sub Weekly Plus ($4.99) | 3.47 (chests at EV 5.84) | 315 | inside 3-6 |
| Sub Monthly Standard ($6.99) | 3.80 (chests at EV 3.80) | 346 | inside 3-6 |
| Sub Monthly Premium ($14.99) | 4.60 (chests at EV 14.54) | 418 | above 6 if chest luck counted |
| Coin packs (7, gems to coins) | 1.00 / 1.07 / 1.25 | n/a (gem-priced) | none below 1; four packs are exactly 1.00 |
| Power-ups (coins vs gems) | 1.00 exactly (coins = gems x 50) | n/a | by definition |
| Heroes (coins vs gems) | 1.00 exactly (all 5 rarities) | n/a | by definition |
| Revive 5 / 10 gems | 1.00 (reference, 250 / 500 coins) | n/a | reference |

Best ratios: the cheapest bundles (210-g bundle 5.89, 200-tier avg 5.35), Gold chest (5.52), then Monthly Premium (4.60 by the game's count). Gold x10 shows 689 gems/$ only because the 15,000 cover is the cheap 15k pack; its worth is still 5.52. Worst: direct hero / power-up / coin-pack purchases (1.0-1.25) and the 600-1000-gem bundles at the low end (3.0).

## 2. WORTH in detail
### 2.1 Bundles by price tier (nearest 100 gems; worth uses card EV 1,040)

| Tier | n | Worth min | avg | max | mean price | mean value (gems) | mean coins | visible-only worth avg | worth if Common / Rare card (avg) |
|---|---|---|---|---|---|---|---|---|---|
| 200 | 97 | 4.24 | 5.35 | 5.89 | 225 | 1,203 | 5,104 | 0.71 | 2.49 / 16.76 |
| 300 | 191 | 3.44 | 4.73 | 5.75 | 303 | 1,429 | 11,445 | 1.27 | 2.60 / 13.25 |
| 400 | 318 | 3.01 | 4.35 | 5.68 | 403 | 1,745 | 19,327 | 1.75 | 2.75 / 10.74 |
| 500 | 236 | 3.01 | 4.15 | 5.63 | 503 | 2,087 | 27,572 | 2.07 | 2.87 / 9.26 |
| 600 | 286 | 3.00 | 4.13 | 5.56 | 602 | 2,484 | 37,101 | 2.40 | 3.06 / 8.39 |
| 700 | 241 | 3.01 | 4.06 | 5.49 | 699 | 2,835 | 45,561 | 2.57 | 3.14 / 7.73 |
| 800 | 282 | 3.00 | 4.04 | 5.55 | 800 | 3,234 | 56,293 | 2.74 | 3.24 / 7.25 |
| 900 | 223 | 3.01 | 4.09 | 5.52 | 903 | 3,695 | 69,972 | 2.94 | 3.38 / 6.93 |
| 1000 | 126 | 3.01 | 4.05 | 5.48 | 971 | 3,936 | 73,440 | 2.98 | 3.39 / 6.69 |

All 2,000: min 3.005, avg 4.253, max 5.886. 170 bundles are below 3.05 and 78 above 5.5. Small bundles are richer than big ones (200-tier avg 5.35 vs 1000-tier 4.05). Card = 48% of bundle value on average. 216 bundles (11%, all priced up to about 500) have visible content below 1.0x of the price; the hidden card carries them, but even with the worst card (Common) no bundle is below 1.38.

### 2.2 Chests (open 10 = ten chests, same worth)

| Chest | Price | Coins (avg) | Power-ups | Card EV | Value (gems) | Worth | Card share | Worth at worst card+coins / best | Card SD |
|---|---|---|---|---|---|---|---|---|---|
| Iron | 400 | 2,000-3,000 (2,500 = 50 g) | 1 x 144.4 = 144 g | 1,280 | 1,474 | 3.69 | 87% | 1.46 / 9.51 | 1,211 |
| Gold | 1500 | 7,500-10,500 (9,000 = 180 g) | 3 x 144.4 = 433 g | 7,660 | 8,273 | 5.52 | 93% | 2.79 / 17.10 | 6,450 |

### 2.3 Subscriptions (total over the plan length)

| Plan | $ | Days | Instant g | Daily g total | Daily coins total (g) | Power-ups | Chests | Value (g) | Worth (game) | Worth, chests at EV |
|---|---|---|---|---|---|---|---|---|---|---|
| Weekly Starter | 1.99 | 7 | 100 | 105 | 10,500 (210) | 1 (144) | 0 | 559 | 3.09 | 3.09 |
| Weekly Plus | 4.99 | 7 | 250 | 140 | 17,500 (350) | 3 (433) | 1 Iron | 1,573 | 3.47 | 5.84 |
| Monthly Standard | 6.99 | 30 | 200 | 450 | 45,000 (900) | 6 (867) | 0 | 2,417 | 3.80 | 3.80 |
| Monthly Premium | 14.99 | 30 | 300 | 600 | 75,000 (1,500) | 6 (867) | 2 Gold | 6,267 | 4.60 | 14.54 |

### 2.4 Coin packs (gems to coins), list gem price

| Pack coins | Gems | Coins per gem | Worth (coins/50 / gems) | Worth vs 50 rate |
|---|---|---|---|---|
| 2500 | 50 | 50.0 | 1.000 | break-even |
| 5000 | 100 | 50.0 | 1.000 | break-even |
| 12500 | 250 | 50.0 | 1.000 | break-even |
| 25000 | 500 | 50.0 | 1.000 | break-even |
| 50000 | 900 | 55.6 | 1.111 | +11.1% |
| 125000 | 2200 | 56.8 | 1.136 | +13.6% |
| 250000 | 4000 | 62.5 | 1.250 | +25.0% |

### 2.5 Direct purchases and revive

| Item | Coin price | Gem price | coins/50 vs gems |
|---|---|---|---|
| Hero Common | 20,000 | 400 | 1.00 |
| Hero Uncommon | 60,000 | 1,200 | 1.00 |
| Hero Rare | 180,000 | 3,600 | 1.00 |
| Hero Elite | 500,000 | 10,000 | 1.00 |
| Hero Legendary | 1,250,000 | 25,000 | 1.00 |
| Power-up Wall Stick, Shield, Wide Platforms | 5,000 | 100 | 1.00 |
| Power-up Safety Net, Double Jump, Glide Cape, Slow Time | 7,500 | 150 | 1.00 |
| Power-up Flight, Rocket | 10,000 | 200 | 1.00 |
| Revive 1 / 2 (gems only) | (250 / 500 reference) | 5 / 10 | 1.00 |

### 2.6 Hero card inside chests and bundles (expected value per purchase)

| Source | Card odds (value in gems) | EV (g) | SD (g) | Share of item value | Chance card value < price |
|---|---|---|---|---|---|
| Bundle | Common 50% (400) / Uncommon 40% (1,200) / Rare 10% (3,600) | 1,040 | 1,048 | avg 48% | n/a (card alone 400-3,600 vs price 200-1,000) |
| Iron chest | Common 50% / Uncommon 30% / Rare 20% | 1,280 | 1,211 | 87% | 0% (lowest card, Common 400 = price) |
| Gold chest | Rare 60% (3,600) / Elite 30% (10,000) / Legendary 10% (25,000) | 7,660 | 6,450 | 93% | 0% (Rare 3,600 > 1,500) |
Gold chest card value per 1,500 g: Rare 2.4x, Elite 6.7x, Legendary 16.7x of the price in card value alone. Expected cost to get one Legendary card from Gold chests: 10 chests = 15,000 gems = $119.99 at the 15,000 pack rate list price (direct buy 25,000 gems = $209.98).

## 3. DOLLARS
### 3.1 Gem packs (list prices)

| Pack gems | $ | Gems per $ | $ per gem | First-purchase double (50-1,000 only): gems per $ |
|---|---|---|---|---|
| 50 | 0.79 | 63.3 | 0.0158 | 126.6 |
| 100 | 1.49 | 67.1 | 0.0149 | 134.2 |
| 200 | 2.49 | 80.3 | 0.0125 | 160.6 |
| 500 | 5.99 | 83.5 | 0.0120 | 166.9 |
| 1,000 | 10.99 | 91.0 | 0.0110 | 182.0 |
| 2,000 | 20.99 | 95.3 | 0.0105 | - |
| 5,000 | 49.99 | 100.0 | 0.0100 | - |
| 10,000 | 89.99 | 111.1 | 0.0090 | - |
| 15,000 | 119.99 | 125.0 | 0.0080 | - |
Best rate 125 gems/$ (15,000 pack), worst 63 (50 pack): a 2.0x spread. The game's worth text uses $0.011/gem (the 1,000 pack, 91 gems/$).

### 3.2 Item price in $ (cheapest pack cover) and value per $

| Item | Gem price | $ (cover) | Value (gems) | Value / $ gems | Value / $ coins |
|---|---|---|---|---|---|
| Common hero (direct) | 400 | 4.98 | 400 | 80 | 4,016 |
| Uncommon hero (direct) | 1,200 | 13.48 | 1,200 | 89 | 4,451 |
| Rare hero (direct) | 3,600 | 39.45 | 3,600 | 91 | 4,563 |
| Elite hero (direct) | 10,000 | 89.99 | 10,000 | 111 | 5,556 |
| Legendary hero (direct) | 25,000 | 209.98 | 25,000 | 119 | 5,953 |
| Power-up 100 g (direct) | 100 | 1.49 | 100 | 67 | 3,356 |
| Power-up 150 g (direct) | 150 | 2.28 | 150 | 66 | 3,289 |
| Power-up 200 g (direct) | 200 | 2.49 | 200 | 80 | 4,016 |
| Coin pack 2500 | 50 | 0.79 | 50 | 63 | 3,165 |
| Coin pack 5000 | 100 | 1.49 | 100 | 67 | 3,356 |
| Coin pack 12500 | 250 | 3.28 | 250 | 76 | 3,811 |
| Coin pack 25000 | 500 | 5.99 | 500 | 83 | 4,174 |
| Coin pack 50000 | 900 | 10.97 | 1,000 | 91 | 4,558 |
| Coin pack 125000 | 2200 | 23.48 | 2,500 | 106 | 5,324 |
| Coin pack 250000 | 4000 | 41.98 | 5,000 | 119 | 5,955 |
| Chest iron x1 | 400 | 4.98 | 1,474 | 296 | 14,804 |
| Chest iron x10 | 4000 | 41.98 | 14,744 | 351 | 17,561 |
| Chest gold x1 | 1500 | 16.98 | 8,273 | 487 | 24,362 |
| Chest gold x10 | 15000 | 119.99 | 82,733 | 690 | 34,475 |
| Bundle tier 200 (avg) | 225 | 3.17 | 1,203 | 379 | 18,957 |
| Bundle tier 300 (avg) | 303 | 4.38 | 1,429 | 326 | 16,312 |
| Bundle tier 400 (avg) | 403 | 5.34 | 1,745 | 327 | 16,341 |
| Bundle tier 500 (avg) | 503 | 6.37 | 2,087 | 328 | 16,376 |
| Bundle tier 600 (avg) | 602 | 7.80 | 2,484 | 318 | 15,916 |
| Bundle tier 700 (avg) | 699 | 8.81 | 2,835 | 322 | 16,083 |
| Bundle tier 800 (avg) | 800 | 10.24 | 3,234 | 316 | 15,792 |
| Bundle tier 900 (avg) | 903 | 10.98 | 3,695 | 337 | 16,828 |
| Bundle tier 1000 (avg) | 971 | 10.99 | 3,936 | 358 | 17,906 |
| Sub Weekly Starter | - | 1.99 | 559 | 281 | 14,056 |
| Sub Weekly Plus | - | 4.99 | 1,573 | 315 | 15,765 |
| Sub Monthly Standard | - | 6.99 | 2,417 | 346 | 17,287 |
| Sub Monthly Premium | - | 14.99 | 6,267 | 418 | 20,903 |
Subscriptions give 2.2x to 3.3x more value per $ than the best gem pack (125 gems/$); Premium counts 2 Gold chests at their price only, with chest EV it is far higher (section 2.3).

### 3.3 Effective $ per hero rarity (bought with gems, cheapest pack combination) and monthly-subscription equivalent

| Hero | Gems | $ | Pack combination | Days of Monthly Premium ($0.50/day) | Days of Monthly Standard ($0.233/day) |
|---|---|---|---|---|---|
| Common | 400 | 4.98 | 2x200 | 10 | 21 |
| Uncommon | 1,200 | 13.48 | 1x1000 + 1x200 | 27 | 58 |
| Rare | 3,600 | 39.45 | 1x2000 + 1x1000 + 3x200 | 79 | 169 |
| Elite | 10,000 | 89.99 | 1x10000 | 180 | 386 |
| Legendary | 25,000 | 209.98 | 1x15000 + 1x10000 | 420 | 901 |
Via a Gold chest instead: one pull costs $16.98 (1,500 g) and its card averages 7,660 g (about $85 at direct-buy prices), so card value per $ is about 5x higher than buying cards directly.

## 4. DAYS OF PLAY (free play, coins x1.5, gems unchanged)
### 4.1 Days to afford the item in its OWN currency (month average income)

| Item | cas1h | cas2h | cas3h | ave1h | ave2h | ave3h | har1h | har2h | har3h |
|---|---|---|---|---|---|---|---|---|---|
| Hero Common, coins | 1.8 | 1.0 | 0.8 | 0.9 | 0.6 | 0.4 | 0.5 | 0.3 | 0.2 |
| Hero Uncommon, coins | 5.5 | 3.1 | 2.3 | 2.8 | 1.7 | 1.1 | 1.4 | 0.8 | 0.6 |
| Hero Rare, coins | 16.4 | 9.3 | 7.0 | 8.3 | 5.0 | 3.4 | 4.3 | 2.5 | 1.7 |
| Hero Elite, coins | 45.5 | 25.9 | 19.4 | 23.0 | 13.8 | 9.5 | 12.1 | 7.0 | 4.8 |
| Hero Legendary, coins | 114 | 64.9 | 48.6 | 57.6 | 34.6 | 23.8 | 30.2 | 17.5 | 12.1 |
| Hero Common, gems | 14.3 | 9.5 | 7.1 | 9.9 | 5.5 | 4.0 | 6.7 | 3.9 | 2.6 |
| Hero Uncommon, gems | 43.1 | 28.6 | 21.4 | 29.6 | 16.4 | 12.1 | 20.2 | 11.8 | 7.7 |
| Hero Rare, gems | 129 | 85.8 | 64.1 | 88.9 | 49.1 | 36.3 | 60.5 | 35.4 | 23.2 |
| Hero Elite, gems | 359 | 238 | 178 | 247 | 136 | 101 | 168 | 98.2 | 64.3 |
| Hero Legendary, gems | 897 | 596 | 445 | 617 | 341 | 252 | 420 | 246 | 161 |
| Power-up 5,000 coins | 0.5 | 0.3 | 0.2 | 0.2 | 0.1 | 0.1 | 0.1 | 0.1 | 0.1 |
| Power-up 7,500 coins | 0.7 | 0.4 | 0.3 | 0.3 | 0.2 | 0.1 | 0.2 | 0.1 | 0.1 |
| Power-up 10,000 coins | 0.9 | 0.5 | 0.4 | 0.5 | 0.3 | 0.2 | 0.2 | 0.1 | 0.1 |
| Power-up 200 gems | 7.2 | 4.8 | 3.6 | 4.9 | 2.7 | 2.0 | 3.4 | 2.0 | 1.3 |
| Coin pack 50 g (2,500 c) | 1.8 | 1.2 | 0.9 | 1.2 | 0.7 | 0.5 | 0.8 | 0.5 | 0.3 |
| Coin pack 4,000 g (250k c) | 144 | 95.3 | 71.2 | 98.8 | 54.5 | 40.3 | 67.3 | 39.3 | 25.7 |
| Iron chest 400 g | 14.3 | 9.5 | 7.1 | 9.9 | 5.5 | 4.0 | 6.7 | 3.9 | 2.6 |
| Gold chest 1,500 g | 53.8 | 35.7 | 26.7 | 37.0 | 20.4 | 15.1 | 25.2 | 14.7 | 9.7 |
| Gold x10 15,000 g | 538 | 357 | 267 | 370 | 205 | 151 | 252 | 147 | 96.5 |

Late (week 4 income) days for the key items (own currency):

| Item | cas1h | cas2h | cas3h | ave1h | ave2h | ave3h | har1h | har2h | har3h |
|---|---|---|---|---|---|---|---|---|---|
| Hero Common, coins | 2.2 | 1.2 | 0.8 | 1.1 | 0.6 | 0.4 | 0.6 | 0.3 | 0.2 |
| Hero Elite, coins | 56.3 | 29.1 | 20.1 | 27.0 | 15.6 | 9.5 | 14.4 | 7.2 | 4.9 |
| Hero Legendary, coins | 141 | 72.7 | 50.2 | 67.5 | 38.9 | 23.8 | 36.1 | 18.0 | 12.2 |
| Iron chest, gems | 45.9 | 11.7 | 7.0 | 15.9 | 4.9 | 7.2 | 12.5 | 7.5 | 3.7 |
| Gold chest, gems | 172 | 43.9 | 26.1 | 59.7 | 18.5 | 27.0 | 46.9 | 28.1 | 14.0 |

### 4.2 Value days: days of free play (coins/50 + gems) that produce the item's VALUE, and days for its subscription/bundle content

| Item | cas1h | cas2h | cas3h | ave1h | ave2h | ave3h | har1h | har2h | har3h |
|---|---|---|---|---|---|---|---|---|---|
| Iron chest value (1,474 g) | 6.0 | 3.5 | 2.6 | 3.1 | 1.9 | 1.3 | 1.7 | 1.0 | 0.7 |
| Gold chest value (8,273 g) | 33.4 | 19.4 | 14.5 | 17.4 | 10.4 | 7.2 | 9.3 | 5.4 | 3.7 |
| Bundle 200 tier value (1,203 g) | 4.86 | 2.82 | 2.11 | 2.54 | 1.51 | 1.05 | 1.36 | 0.79 | 0.54 |
| Bundle 500 tier value (2,087 g) | 8.43 | 4.88 | 3.66 | 4.40 | 2.62 | 1.81 | 2.35 | 1.37 | 0.94 |
| Bundle 1000 tier value (3,936 g) | 15.90 | 9.21 | 6.90 | 8.29 | 4.94 | 3.42 | 4.44 | 2.58 | 1.77 |
| Sub Weekly Starter (559 g) | 2.26 | 1.31 | 0.98 | 1.18 | 0.70 | 0.49 | 0.63 | 0.37 | 0.25 |
| Sub Weekly Plus (1,573 g) | 6.36 | 3.68 | 2.76 | 3.32 | 1.98 | 1.37 | 1.78 | 1.03 | 0.71 |
| Sub Monthly Standard (2,417 g) | 9.76 | 5.65 | 4.24 | 5.09 | 3.03 | 2.10 | 2.73 | 1.58 | 1.09 |
| Sub Monthly Premium (6,267 g) | 25.32 | 14.66 | 10.98 | 13.20 | 7.87 | 5.45 | 7.07 | 4.10 | 2.82 |
| Coin pack 250k c (5,000 g) | 20.2 | 11.7 | 8.8 | 10.5 | 6.3 | 4.3 | 5.6 | 3.3 | 2.2 |
| Hero Common value | 1.6 | 0.9 | 0.7 | 0.8 | 0.5 | 0.3 | 0.5 | 0.3 | 0.2 |
| Hero Uncommon value | 4.8 | 2.8 | 2.1 | 2.5 | 1.5 | 1.0 | 1.4 | 0.8 | 0.5 |
| Hero Rare value | 14.5 | 8.4 | 6.3 | 7.6 | 4.5 | 3.1 | 4.1 | 2.4 | 1.6 |
| Hero Elite value | 40.4 | 23.4 | 17.5 | 21.1 | 12.6 | 8.7 | 11.3 | 6.5 | 4.5 |
| Hero Legendary value | 101 | 58.5 | 43.8 | 52.7 | 31.4 | 21.7 | 28.2 | 16.4 | 11.3 |

Reading: a casual 1 h player (about 11k coins and 28 gems a day) buys a Common hero with coins in 1.8 days, a Rare in 16, an Elite in 46 and a Legendary in 114; a hardcore 3 h player needs 0.2 / 1.7 / 4.8 / 12 days. With GEMS alone (gem income is small and mostly one-off) an Iron chest takes 14 days (casual 1 h) to 2.6 days (hardcore 3 h), a Gold chest 54 to 9.6 days, so gem purchases push players toward the real-money packs, coin purchases do not.

## 5. Best, worst, flags
- **Below worth 1:** none. Exactly 1.00 (break-even, no margin): hero and power-up coin-vs-gem prices (by design), the 4 smallest coin packs (2,500c/50g to 25,000c/500g); others 1.11, 1.14, 1.25.
- **Above worth 6 (ratio of the game's own definition):** none for bundles (max 5.89), chests (3.69, 5.52) or the game's subscription numbers (3.09 - 4.60). But with card luck counted, **Monthly Premium = 14.5** (2 Gold chests at EV 8,273 g instead of their 1,500 g price) and **Weekly Plus = 5.8** (1 Iron chest at EV 1,474 g). Single Gold pulls range 2.8x to 17.1x. Decide whether the 3-6 band should include chest card luck (then Premium breaks the band) or stay price-based (as now).
- **Lowest bundle worth 3.005** (bnd with 600 g, 763 g visible); highest 5.886 (210 g). The 3-6 band holds for all 2,000 (computed here with the game's formula; the test suites were not run).
- **Gap between purchase routes:** per gem spent the card value is 1.0x (direct), 3.7x/5.5x (chests, also carrying coins and power-ups), 4.25x (bundles). Direct hero purchase is dominated by chests for Rare-Legendary; direct purchase is the only certain route.
- **Coin economy side effect (x1.5 coins, rate 50):** Common hero costs 1.8 casual days in coins; coins no longer gate Common/Uncommon/Rare (16 days Rare casual 1 h). Legendary 1.25M coins is the only coin sink beyond a month for casual 1-2 h (114 and 65 days).
- **Gem scarcity:** free gems per day are 28-155 (month average, front-loaded); a 400-g Common hero by gems alone is 14 days for casual 1 h at the month average and 46 days at the week-4 rate (8.7 gems/day). Gems cannot be earned from coins, so gem items are the monetisation route.

## 6. Caveats
- Coin x1.5 applied as a flat factor on month and week-4 coin totals from the 12-19 model (modelled, not measured); the ad x2 share (25%) was already inside. Subscription daily claims are not added to the cohort income.
- "Own currency" days divide the item price by that currency's income only; income is front-loaded (Main, Weekly, gem levels), so late-month days are longer (see the Late table).
- Item $ uses a one-time cheapest pack combination at list price; the first purchase double, regional prices and the promo (half price) are not applied. With the promo ON all dollar costs halve and the coin packs' gem prices halve (worth x2 for packs).
- Bundles in the file all have a hidden card (`hiddenCard` true for 2,000); `bundles.json` coin values are the single source (no gems inside).

