# Prod Bug Fixes 2: task status (updated every 5 minutes)

Last update: 2026-12-19 19:15. Times are estimates.

| # | Task | Status | Est. time left |
|--|--|--|--|
| 1-18 | Payout rules, settlement, economy, docs, review, tests | Done; all suites green; owner tested the APK (v1.5.184) | 0 min |
| 11a | Production AAB v1.5.185 (release build, R8 + symbols) | Building (16 min in; IL2CPP player build running, no AAB file yet) | 10 min |
| 11b | Verify the AAB (mapping, symbols, manifest flags) and summary | After the build | 5 min |
| 11c | Leaderboard deploy preparation | Done, nothing executed (staging folder, rollback target 00017-d68, new content hash 4ceeafe2..., plan updated) | 0 min |
| 11d | Release notes, legal pages | Notes drafted; docs/terms.html regenerated locally, not published | 0 min |
| - | Deploy: Firestore versions + limits, Cloud Run, then upload AAB to Play | Waiting for owner go-ahead (server first, app after) | n/a |
| - | Commit of the v1.5 work and release record | Not committed (owner has not asked) | n/a |

No agents running.
