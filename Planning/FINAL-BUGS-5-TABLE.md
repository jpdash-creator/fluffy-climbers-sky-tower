# Final Bug 5: level platform targets (owner 2026-12-01, same for regions 1 to 5)

Importance (1 = most important, wins a clash): row share 1, two rows up 2, typical gap 3, type share 4, rows 2 u or narrower 5, gap first to top 6, typical width 7. Difficulty score is not a target: measure it afterwards.

| Level | Typical width (u) | Gap first -> top row (u) | Typical gap (u) | Two rows up possible | Row share 6/4/3/2 u | Rows 2 u or narrower | Regular / Special |
|--|--|--|--|--|--|--|--|
| 1 | 4-5 | 2.60 -> 3.00 | 2.7-2.8 | 90-100% | 30/40/20/10 | ~10% | 70/30 |
| 2 | 4-4.5 | 2.60 -> 3.00 | 2.7-2.8 | 80-90% | 30/40/20/10 | ~10% | 70/30 |
| 3 | 4-5 | 2.60 -> 3.00 | 2.7-2.8 | 80-90% | 30/40/20/10 | ~10% | 60/40 |
| 4 | 4 | 2.70 -> 3.10 | 2.8-3.0 | 70-80% | 10/50/30/10 | ~10% | 60/40 |
| 5 | 4 | 2.70 -> 3.10 | 2.8-3.0 | 70-80% | 10/50/30/10 | ~10% | 60/40 |
| 6 | 4 | 2.80 -> 3.3 | 3.0-3.1 | 60-70% | 0/50/30/20 | ~20% | 60/40 |
| 7 | 4 | 2.80 -> 3.3 | 3.0-3.1 | 50-60% | 0/50/30/20 | ~20% | 50/50 |
| 8 | 3-4 | 2.80 -> 3.3 | 3.0-3.1 | 50-60% | 0/50/30/20 | ~20% | 50/50 |
| 9 | 3-4 | 2.80 -> 3.3 | 3.1-3.2 | 40-50% | 0/50/30/20 | ~20% | 50/50 |
| 10 | 3-4 | 2.80 -> 3.3 | 3.1-3.2 | 40-50% | 0/50/30/20 | ~20% | 50/50 |
| 11 | 3-4 | 2.80 -> 3.3 | 3.1-3.2 | 30-40% | 0/40/30/30 | ~30% | 50/50 |
| 12 | 3 | 2.80 -> 3.3 | 3.2-3.3 | 30-40% | 0/40/30/30 | ~30% | 40/60 |
| 13 | 3 | 2.80 -> 3.3 | 3.2-3.3 | 30-40% | 0/40/30/30 | ~30% | 40/60 |
| 14 | 3 | 2.80 -> 3.3 | 3.2-3.3 | 30-40% | 0/40/30/30 | ~30% | 40/60 |
| 15 | 3 | 2.80 -> 3.3 | 3.2-3.3 | 30-40% | 0/30/40/30 | ~30% | 40/60 |
| 16 | 2-3 | 3.0 -> 3.6 | 3.3-3.4 | 20-30% | 0/30/40/30 | ~30% | 40/60 |
| 17 | 2-3 | 3.0 -> 3.6 | 3.3-3.4 | 20-30% | 0/20/40/40 | ~40% | 40/60 |
| 18 | 2-3 | 3.0 -> 3.6 | 3.3-3.4 | 20-30% | 0/20/40/40 | ~40% | 30/70 |
| 19 | 2-3 | 3.1 -> 3.7 | 3.4-3.5 | 20-30% | 0/20/40/40 | ~40% | 30/70 |
| 20 | 2-3 | 3.1 -> 3.7 | 3.4-3.5 | 20-30% | 0/20/40/40 | ~40% | 30/70 |
| 21 | 2-3 | 3.1 -> 3.7 | 3.4-3.5 | 10-20% | 0/10/40/50 | ~50% | 30/70 |
| 22 | 2-2.4 | 3.1 -> 3.7 | 3.4-3.5 | 10-20% | 0/10/40/50 | ~50% | 30/70 |
| 23 | 2 | 3.1 -> 3.7 | 3.5-3.6 | 10-20% | 0/10/40/50 | ~50% | 30/70 |
| 24 | 2 | 3.1 -> 3.7 | 3.5-3.6 | 10-20% | 0/10/40/50 | ~50% | 30/70 |
| 25 | 2 | 3.1 -> 3.7 | 3.5-3.6 | 10-20% | 0/10/40/50 | ~50% | 30/70 |

## Owner decisions
- Width only narrows going up and the gap grows every row; randomness only in x position, platform kind and the like (rule of 2026-11-30, still in force). Row share 6/4/3/2 = share of rows per width block, widest at the bottom.
- Gap ramp may be a curve (bigger every row, fast first, slower near the top) so first, top and typical gaps all hold.
- Regular = only the plain painted platform. Crumble, moving, bounce and every themed kind are Special.
- Type share is counted on EVERY platform (side platforms included). Side platforms may be special kinds that do not move (crumble, sticky, slippery and similar). Within 5 points per build, like the other percentages.
- Inside Special: equal split between the types the region and level allow: Helper, Launch, Demanding, Hazard, Others. Others = crumble, moving, vanishing, sticky, slippery and the air-zone kinds (fizz vent, pinwheel, magnet, sprinkler, fog, mist). Helper = lifts, wind, bowl and the like. Launch = springs, flick. Demanding = hard but fair. Hazard = knocks you. Safety rules may shift a few. Region 4 has no Launch kind.
- Level 1 has no hazard platforms.
- A 2 u row picks a special kind that exists at 2 u; a 3 u special only when the region and level have none at 2 u. No new art.
- The limit of gaps next to 2 u platforms may be raised to 3.7 u (laid-out levels and Endless); the bot must still solve every level.
- Special levels follow the same table by level number and keep their own rules.
- Endless: floors 1-100 play like level 1 and so on to level 25 (floor 2500), then levels 16-25 loop for ever (width, gap, type share, specials and hazards follow the level). Time Attack follows (starts at floor 901).
- Regions 6-30 are unchanged.
- (after coding) Lift kinds (Bamboo Flick, Lantern Lift, Bee Hive Lift) held to 60% of an equal share where needed: accepted. First and top gap may move to meet two-up and typical gap: accepted.
- Endless: scroll speed also loops with levels 16-25 above floor 2500.
- Region 5: at most 5 swinging gongs per attempt, as before.
