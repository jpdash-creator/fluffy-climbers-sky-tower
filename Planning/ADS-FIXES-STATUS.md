# Status ticker: screenshots and final checks after commit b1391b9b (2026-12-19)

Format (owner, 2026-12-19): heading "Status at HH:MM" (local time), table columns `#`, `Task`, `Status`, `Est. time left`; owner-only steps show "n/a". Update after every step.

| # | Task | Status | Est. time left |
|---|---|---|---|
| 1-18 | Ads fixes 1 to 7, popup redesign (27 popups, 8 OpenArt icons), crash guards, Play Console resource shrinking, docs | Done and committed in b1391b9b (one commit, not pushed) | 0 min |
| 19 | Tests before the commit | EditMode 1509 of 1510 (1 explicit skip), PlayMode 197 of 197, Android-only code compiled | 0 min |
| 20 | Follow-up fixes after the commit (not committed yet): Collect popup height cap, hero-sheet caption colour, FREE REVIVE label, x2 button shows the amount, Free gems audit step | Written; CriticalUX layout run before the last two edits: 141 of 141 passed | 0 min |
| 21 | Final screenshot and layout run with all follow-up fixes | Running (Unity is rendering the screens) | 12 min |
| 22 | Send you the screenshots of all UI changes | After 21 | 5 min |
| 23 | Commit the follow-up fixes | After 22, with your OK | 2 min |
| 24 | End-to-end tests: content validate, Python tests, dotnet Simulation (all levels, bots), Unity EditMode and PlayMode, Autopilot | Starts after task 23 | 30 min |
| 25 | Bump minor version (rules: new feature build), then build the APK (E:/Unity/builds/fluffyclimbers_v<ver>.apk) | After 24 | 25 min |
| 26 | Phone smoke test of the APK (Tools/android_test/smoke_test.py) | Blocked: no phone is connected to adb | n/a |
| 27 | Build the release AAB (R8 mapping, symbols and resource shrinking checks) | After 25 | 25 min |
| — | Create AdMob unit shop_free_gems, add its id to ads_config.json | You | n/a |
| — | Release build, AAB upload, version bump | You | n/a |
