# Coin economy with the FINAL failed-run rule (analysis, 2026-12-19, second version)

Question (owner): what do coins look like for a player who plays 1, 2 or 3 hours a day under the final rule? This is a model, not a measurement. The formulas come from the code (`CoinPayoutRules`, `FailedRunRules`, `ProgressService.FailedRuns.cs`, `EndlessRewards`, `CrownScore`, `RewardTables`, `LevelBuilder.BuildPickups`); player behaviour is assumed (section 2). Scripts: `D:\claude\temp\claude\s\120766201428\scratchpad\model.py`, `model2.py`, `extra2.py`. No game code, Unity or commit was touched.

## 1. Rules modelled (re-read from the code)

| Rule | Value |
|---|---|
| Level coins | (56 + 48 per star + 4 per combo step) x region factor (R1 100, R5 105), x setting bonus (Normal +10), x1.5 rounded to 10 |
| Completed run | full below 3 stars in this setting, 25 percent at 3 stars |
| Failed run, 0 or 1 star | pays 0, does NOT use a paid run (stars and crown still saved, no clear) |
| Failed run, 2+ stars | 75 percent of the formula for what it collected (25 percent if the level is already 3-star in the setting), counts as a clear |
| Pay limit | 10 paid runs per level, per setting, per day, shared by completed and failed (2+ star) runs; the 11th pays 0 coins. The old rules had no limit on completed runs |
| Endless / Time Attack | unchanged: 3 full runs a day, then x0.5 |

Single run, Normal, no combo: R1 completed 0 / 1 / 2 / 3 stars = 90 / 170 / 250 / 330. Failed with 2 stars: 190 (60 once the level is 3-star); R5: 200 (70).
Combo check (answer to the coordinator): `Sim.cs` pays `LandingCoins` 0, `ExtraFloorCoins` 0 and `ComboLandingCoins` 5 only on a landing that continues a combo (`SimConfig.cs` lines 194 to 198). `RewardCalculator` and `PlanFailedRun` pass `CoinsCollected` to `CoinPayoutRules.ComboCoins` = coins x 4 / 5 = 4 per combo step. So `CoinsCollected` = 5 per combo step and nothing else; the earlier model was right and the "landing coins may be inside" risk is closed.

## 2. Assumptions (Normal, all three player types)

| Item | Casual | Average | Hardcore |
|---|---|---|---|
| Level time as multiple of bot time (bot: R1 54 s, R5 66 s average, from `medal_targets.json`) | 1.9 | 1.5 | 1.25 |
| Overhead per attempt | 25 s done, 20 s failed | same | same |
| Failed run lasts | half a level | half | half |
| Success rate day 1 / day 7 / steady | 55 / 61 / 67 percent | 75 / 81 / 87 | 90 / 96 / 97 |
| Stars on a completed run; combo steps | 1.5; 6 | 2.2; 15 | 2.8; 35 |
| Failed runs that take 2+ stars (see below) | 17 percent | 34 percent | 50 percent |
| Stars and combo steps of such a failed run | 2.2; 4 | 2.3; 10 | 2.4; 22 |
| Time share levels / Endless / Time Attack | 80 / 12 / 8 | 70 / 15 / 15 | 60 / 20 / 20 |
| Endless floors, combo steps; Time Attack floors | 45, 10; 40 | 110, 30; 80 | 220, 80; 140 |
| Daily points at 1 / 2 / 3 h | 140 / 210 / 260 | 240 / 340 / 420 | 340 / 440 / 520 |
| Weekly share of 40,000 at 1 / 2 / 3 h | 30 / 50 / 60 percent | 45 / 65 / 78 | 55 / 80 / 92 |

Star placement (real code, `LevelBuilder.BuildPickups`): the three stars sit at about 25, 55 and 85 percent of the level height, each on a risky spot (at the wall, or above the jump path). So 2 stars need a run that reaches 55 percent of the level, and 3 stars one that reaches 85 percent. Probability of a failed run taking 2+ stars = P(dying after 55 percent: casual 30, average 45, hardcore 55 percent) x P(both stars taken: 55 / 75 / 90 percent) = 17 / 34 / 50 percent. A failed run that dies after 85 percent often holds 3 stars; I count 30 percent of the 2+ runs as 3-star (average stars 2.2 to 2.4).
Level pool (levels x settings in play, cap = 10 runs each): day 1 = 10 / 15 / 25, day 7 = 25 / 50 / 100, steady = 50 / 125 / 250. Mastered share: day 1 = 0, day 7 = 35 percent, steady = 100 percent. R5 uses the same behaviour on longer levels (day 1 in R5 is a what-if, it needs R1 to R4).
Daily = track only (500 / 1,000 / 1,500 / 2,000 / 3,000 coins at 100 to 500 points, gems counted at 20 coins). Weekly = share per day. Main goals are one-off (section 6).

## 3. Total coins per day, region 1 (levels + Endless/TA + Daily + Weekly share)

"Final" is the owner rule of today. "Draft" = my first version (failed runs pay with any stars, every attempt uses a paid run). "Old" = failed pays 0, completed unlimited.

| Player | Hours | FINAL day 1 | FINAL day 7 | FINAL steady | OLD steady | DRAFT steady | OLD day 1 | DRAFT day 1 |
|---|---|---|---|---|---|---|---|---|
| Casual | 1 h | 7,734 | 6,745 | 4,563 | 4,453 | 4,784 | 7,257 | 8,571 |
| Casual | 2 h | 15,035 | 13,057 | 8,693 | 8,475 | 9,135 | 14,081 | 16,710 |
| Casual | 3 h | 20,767 | 17,800 | 11,254 | 10,926 | 11,917 | 19,336 | 23,280 |
| Average | 1 h | 15,564 | 13,683 | 9,839 | 9,743 | 9,906 | 14,982 | 16,044 |
| Average | 2 h | 28,821 | 25,058 | 17,369 | 17,178 | 17,505 | 27,655 | 29,781 |
| Average | 3 h | 42,376 | 36,732 | 25,199 | 24,912 | 25,402 | 40,628 | 43,816 |
| Hardcore | 1 h | 27,490 | 24,434 | 18,342 | 18,303 | 18,361 | 27,096 | 27,670 |
| Hardcore | 2 h | 49,644 | 43,534 | 31,348 | 31,272 | 31,388 | 48,857 | 50,004 |
| Hardcore | 3 h | 72,658 | 63,492 | 45,214 | 45,099 | 45,273 | 71,476 | 73,198 |

Gem-equivalent = coins / 20 (steady 1 h to 3 h: casual 228 to 563, average 492 to 1,260, hardcore 917 to 2,261).
Region 5: every cell within 1 to 9 percent of region 1 (average 2 h steady 17,095, hardcore 3 h steady 45,576, casual 1 h day 1 7,346). 5 percent more per level is cancelled by 22 percent longer levels.

Level-coin part, region 1, day 7 (shows where the difference sits):

| Player | Hours | Levels OLD | Levels DRAFT | Levels FINAL | Endless + TA | Daily | Weekly | Attempts / paid |
|---|---|---|---|---|---|---|---|---|
| Casual | 1 h | 3,044 | 3,902 | 3,351 | 1,180 | 500 | 1,714 | 27 / 18 |
| Casual | 3 h | 9,131 | 11,705 | 10,052 | 2,819 | 1,500 | 3,429 | 82 / 55 |
| Average | 1 h | 5,664 | 6,260 | 5,994 | 3,618 | 1,500 | 2,571 | 26 / 23 |
| Average | 3 h | 16,992 | 18,780 | 17,982 | 8,693 | 5,600 | 4,457 | 77 / 68 |
| Hardcore | 1 h | 9,126 | 9,298 | 9,243 | 8,848 | 3,200 | 3,143 | 24 / 23 |
| Hardcore | 3 h | 27,377 | 27,895 | 27,730 | 20,905 | 9,600 | 5,257 | 71 / 70 |

## 4. What the final rule adds

| Player | vs OLD, day 1 | vs OLD, steady | vs DRAFT |
|---|---|---|---|
| Casual | +6.6 percent (+480 to +1,430 a day) | +2.5 to +3 percent (+110 to +330) | day 1 about 10 percent lower, steady 5 percent lower |
| Average | +3.9 percent (+580 to +1,750) | +0.8 to +1.1 percent (+100 to +290) | day 1 3 percent lower |
| Hardcore | +1.4 to +1.7 percent | +0.1 percent | about 1 percent lower |

Reading: the 2-star minimum removes about 60 percent of the benefit I showed in the first draft, so the retention gift is small, about 1 to 2 extra Common-hero days a month for a casual player. Only 17 percent of a casual player's failed runs reach 2 stars. Better for casual players would be a lower bar (not asked). The 10-a-day limit never binds honest play: most paid runs in a day are 70 (hardcore 3 h) against a capacity of 250 to 1,000.
Day 1 vs steady stays the big effect: a casual 1 h player makes 7,734 on day 1 (a Common hero costs 8,000) and 4,563 once most levels are 3-star.

## 5. Days to buy (region 1; coins per day from section 3)

| Case | Coins/day | Power-up 2,000 | Common 8,000 | Uncommon 24,000 | Rare 72,000 | Elite 200,000 | Legendary 500,000 |
|---|---|---|---|---|---|---|---|
| Casual 1 h, day 1 | 7,734 | 0.3 d | 1.0 d | 3.1 d | 9.3 d | 26 d | 65 d |
| Casual 1 h, steady | 4,563 | 0.4 | 1.8 | 5.3 | 15.8 | 44 | 110 |
| Average 2 h, steady | 17,369 | 0.1 | 0.5 | 1.4 | 4.1 | 11.5 | 29 |
| Hardcore 3 h, steady | 45,214 | 0.0 | 0.2 | 0.5 | 1.6 | 4.4 | 11 |

Prices: heroes 8,000 / 24,000 / 72,000 / 200,000 / 500,000 coins, power-ups 2,000 to 4,000 (average 2,889), chests in gems (Iron 400, Gold 1,500 = 8,000 / 30,000 coins), 1 gem = 20 coins.

## 6. Sources and Main goals (steady, average 2 h = 17,369)

| Source | Coins | Share |
|---|---|---|
| Levels | 4,299 | 25 percent |
| Endless + Time Attack | 6,156 | 35 percent |
| Daily track (about 340 points) | 3,000 + 20 gems | 18 percent |
| Weekly share | 3,714 | 21 percent |

Main goals (one-off, not in the totals): region 1 = 50,000 coins + 500 gems + 15 power-ups + 10 cards; regions 2 to 5 = 52,500 each. Hardcore 3 h needs about 3 to 4 weeks per region, so about +1,700 a day per region if spread over 30 days.
Endless and Time Attack are 35 to 45 percent of the income of average and hardcore players and are untouched by this change; they come from combo steps (5 raw coins each). The combo assumption (10 / 30 / 80 steps per Endless run) is the least certain input: if real chains are half as long, that row halves.

## 7. Crowns (leaderboard)

Crown = (floors + sum of chain length squared) x 5 x setting factor (Normal 1.10). Typical completed run on Normal: casual 90 floors + chains 60 = 825; average 100 + 350 = 2,475; hardcore 110 + 1,800 = 10,505. A failed run that reached half the floors with 40 percent of the chain squares: 380 / 1,045 / 4,263. Failed runs of 0 or 1 star still count for the crown (best of the slot, never lower than a completed run), so the weekly board no longer shows a zero for a level the player only reached 70 percent of. One long chain decides the crowns, so skilled players still own the boards.

## 8. Fail-on-purpose and farming (re-checked under the 2-star minimum)

The 0-star "die after the first jump" loop is closed: it pays 0 and uses no paid run. A new loop replaces it: climb to the second star (55 percent of the level), then drop. The failed run pays 75 percent of 2 stars, and because it never reaches 3 stars the level stays "unmastered" in that setting, so it pays 75 percent every day.

| Loop (Normal, R1, 10 combo steps) | Cycle | Runs/h | Coins/h (uncapped) |
|---|---|---|---|
| Hardcore, shortest level (bot 23 s), die after star 2 | 31 s | 117 | 28,000 (pay 240 a run) |
| Average, same level | 34 s | 106 | 25,400 |
| Casual, same level | 39 s | 92 | 22,100 |
| Average, a 54 s level (typical) | 60 s | 60 | 14,500 |
| For comparison: honest completion of a 3-star level (25 percent, 140 with combo) | 54 s | 67 | 9,400 |
| For comparison: honest steady level income, average player | | | about 2,200 |

Reading: an early death after 2 stars pays about 45 percent more per second than completing a mastered level, and about 10 times the honest level income per hour. It is not a case for a very high skill: star 2 needs to be reached, which a casual player does in 30 to 40 percent of the tries. The failed run also counts as a clear, so it unlocks the next level and pays first-clear gems.
Cap math: 25 levels x 5 settings = 125 level-setting pairs per region, 625 over five regions, 10 paid runs each.

| Case | R1 per day (125 pairs) | 5 regions (625 pairs) |
|---|---|---|
| Honest steady, completed at 3 stars (80, 0 combo) | 107,500 (147,500 with 20 combo steps) | 500,000 |
| Loop: failed 2 stars, unmastered (190 to 240) | 237,000 to 300,000 | 1.2 to 1.5 million |
| Time-limited loop, 3 h, shortest levels | about 60,000 to 86,000 | |

The time limit, not the cap, ends the loop: 3 h is about 350 runs, which needs 35 pairs, and day 1 has 25 pairs (level 1 to 5 in five settings; every failed 2-star run opens the next level). A day-1 farmer can reach about 60,000 coins in about 2 hours, as much as a hardcore player makes in 2.5 hours of honest play. Region 1 shortest-level numbers; later regions need the earlier ones cleared, which the loop does by itself.
Other exploits: many settings (5 separate caps and star sets, covered above); suicide on Endless or Time Attack (not possible, they pay by floors, 3 full runs a day); a double settle of one failed pop-up (the code comment says call once per attempt; I did not run tests).

## 9. Risks

1. The 2-star loop (section 8): about 22,000 to 28,000 coins an hour and a never-mastered level, 10 to 12 times honest level income. Highest risk.
2. Day 1 spike: a casual 1 h player is at 7,734 on day 1 against 4,563 steady (a Common hero in one day, Uncommon in 3).
3. Endless and Time Attack dominate average and hardcore income and set the pace to Elite (4 to 11 days) and Legendary (11 to 29 days).
4. The pay limit only helps against single-level grinding: 625 pairs means 6,250 paid runs a day are allowed.
5. The retention gift is small for casual players (only 17 percent of their failed runs have 2 stars).

## 10. Recommendations (3, with numbers)

1. A failed run on a level that already has 2 or more stars in that setting pays at the mastered rate (25 percent), not 75 percent. A new 2-star level still pays 75 percent once. Loop: 240 falls to 80, 9,300 coins an hour at best, and a pair is worth 240 + 9 x 80 = 960 a day instead of 2,400. Honest players lose little: most of their 2-star failures happen on levels they have already completed.
2. At most 3 failed paid runs per level per setting per day (inside the 10; completed runs keep all 10). Together with 1 the loop is worth about 240 + 2 x 80 = 400 a pair, 25 pairs = 10,000 a day (a fifth of a hardcore player's day), instead of 60,000.
3. Soft ceiling on level coins per day: 100 percent up to 20,000, then 50 percent (Endless, Time Attack, Daily and Weekly unchanged). The model levels income never passes 20,000 except hardcore 3 h on day 1 to 7 (27,730 to 36,900), so honest play loses at most 15 to 20 percent for those cases, and any farm is halved after its first hour.
Measure before shipping: real combo steps per level and per Endless run, the real chance of a failed run reaching the 55 percent star, and the real cycle of the die-after-star-2 loop on a device; each is one line at the top of `model.py`.
