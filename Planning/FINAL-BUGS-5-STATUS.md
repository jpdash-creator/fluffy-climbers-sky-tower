# Final Bug 5 - status (started 2026-12-01)

Estimates are Claude work time and rough (+-50%). "Waiting" = needs an owner answer.

| # | Task | Status | Est. left |
|--|--|--|--|
| 1 | Clarify the new level table | Done | - |
| 2 | Code the level table | Done: all 125 levels pass the target test | - |
| 3 | Even out platform thickness (regions 2, 3, 5) | Done, approved by owner; art catalog rebuild comes with task 7 | - |
| 4 | Study the 16 platform behaviour reports | Done | - |
| 5 | Clarify behaviour changes with the owner | Done (see FINAL-BUGS-5-BEHAVIOUR.md) | - |
| 6 | Code the behaviour changes | Done | - |
| 7 | Regeneration and hero check | Done: simulation 1027/1027, hero stats unchanged | - |
| 8 | Final checks | Done: hero bot 79,500/79,500 home and away; laptop run 1224/1225 (lvl_002_12 Insane with Capi: owner ships and playtests) | - |
| 9 | Commit, push, build APK | Done: v0.75.146 (2026-12-02 00:03), not installed (owner installs it) | - |

All tasks done. Owner steps: phone playtest (incl. region 2 level 12 on Insane with Capi), redeploy the leaderboard service, Firestore simVersions [8] and maxRevives 500, legal review.
Level targets and decisions: `Planning/FINAL-BUGS-5-TABLE.md`.

## Owner decisions (Final Bug 5)
- Importance numbers: 1 is the most important (row share first, typical width last).
- Gap grows on a curve (every row bigger, fast first, slower near the top) so first, top and typical gaps all hold.
- REGULAR = only the plain painted platform; moving, crumbling, bounce and every themed kind count as special.
- Type share is counted on every platform (side platforms included).
- Endless: floors 1-100 = level 1 ... up to level 25, then loop levels 16-25 for ever (replaces the 300/1500/2500 floors). Time Attack follows.
- A 2 u row picks a special kind that exists at 2 u; a 3 u special only when none fits. No new art.
- Per-level percentages within 5 points per build.
- Level 1 keeps no hazard platforms.
- Special levels follow the same table by level number.
- Difficulty score: computed afterwards and shown, nothing tuned to it.

- Side platforms can be non-moving specials; five types split equally; Others = everyday plus air-zone kinds; 2 u gap limit may rise to 3.7 u.
- Region 2 thickness: rebuild 4-10 u from the 3 u art; also even out regions 3 and 5 (contact sheet to approve).
- Contact sheets approved for regions 2 and 3; region 5 keeps its thin look, only the standing height fix.
- Fog/Mist keep jump height; Kelp as coded; lone clover travel randomized short..whole row; pinwheel 0.5 turn/s.
- Hero side check: change region 1 level 15 (no hero stat change).
