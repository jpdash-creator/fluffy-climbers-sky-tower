# Status ticker: Free gems move to Daily Rewards, Home buttons, then tests, APK, AAB (2026-12-20)

Format (owner): heading "Status at HH:MM" (local time), table columns `#`, `Task`, `Status`, `Est. time left`; owner-only steps show "n/a". Update after every step.

| # | Task | Status | Est. time left |
|---|---|---|---|
| 0 | Earlier work (ads fixes, popup redesign, crash guards, resource shrinking, tests, APK v1.6.186, phone smoke test) | Done; committed in 520c3483 (local, not pushed); APK v1.6.186 built and passed on the phone | 0 min |
| 1 | Clarify the new Home and Daily Rewards layout with you | Done (your answers recorded) | 0 min |
| 2 | Home: Free power-up far left on the Settings row, Free gems above it, bundle timer above Settings | Done, layout tests pass | 0 min |
| 3 | Daily Rewards: Free power-up and Free gems side by side, whole card tappable, lower, bold headers, smaller italic text | Done, layout tests pass | 0 min |
| 4 | Shop: remove the Free gems section completely | Done (code, tests and docs updated; compile and layout run pending) | 0 min |
| 5 | Tests and layout checks for the changed screens | Done: EditMode 1509 of 1510 (1 explicit skip), CriticalUX 142 of 142 | 0 min |
| 6 | Screenshots for your approval: the whole Shop page, Daily Rewards, Home | Done: all sent (Home, Daily rewards, 4 Shop tabs top to bottom) | 0 min |
| 7 | Your approval of the screenshots | Done: approved | 0 min |
| 8 | Commit, end-to-end tests, APK v1.6.187, install and smoke test on the phone | Tests done: content, Python 30, .NET simulation 1346 of 1347 (known load-sensitive test passes alone), leaderboard service 156, EditMode 1509 of 1510, PlayMode 198 of 198. APK build running | 35 min |
| 9 | AAB build and leaderboard service deploy (as needed) | After the APK, only with your OK | 45 min |
