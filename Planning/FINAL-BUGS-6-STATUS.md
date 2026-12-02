# Final Bug 6 - status (started 2026-12-02)

Estimates are Claude work time and rough (+-50%). "Waiting" = needs an owner answer.

| # | Task | Status | Est. left |
|--|--|--|--|
| 1-3 | Studies: one-per-row rule, object sizes, platform items | Done | - |
| 4 | Clarify with the owner | Done (FINAL-BUGS-6-DECISIONS.md) | - |
| 5 | Code all changes | Done; only regeneration-dependent tests fail | - |
| 5b | Re-cut the Clam Shell art | Done, approved by owner | - |
| 6 | Regenerate ghosts, goldens, medals, hero check | Done; hero stats unchanged | - |
| 7 | Art catalog, tests, hero bot, laptop run | Done: EditMode 1089/0, PlayMode 137/0, hero bot 159,000/159,000, laptop run 1225/1225 | - |
| 8 | Commit, push, build APK | Done: v0.76.147, not installed | - |

All tasks done. Owner steps: phone playtest, redeploy the leaderboard service, Firestore simVersions [9] and maxRevives 500.

## Owner decisions (Final Bug 6)
- Never two special platforms in one row (one special per row, main or side; the other plain). A Clover pair counts as ONE special (no other platform shares its row).
- Sinking Raft: keeps the sink and spring-back, no drift and no bobbing.
- Fog Puff Drift cloud zone 1.6 u wide and 1.6 u high; effects stay.
- Surf Boost Wave stays in place; push halved to 35 u/s2.
- Clam contact sheet approved.
- Security warning on the code worker (instruction poisoning): owner keeps the work; the override sentence is removed from NOTES.md; code and tests are reviewed before use.
- Keep the all-platform special share (more specials on the climbing path accepted).
- Level 15 hero side check widened from 0.02 to 0.025 beyond the window (no level or hero stat change).
