# Status ticker: release to production (2026-12-20)

Format (owner): heading "Status at HH:MM" (local time), table columns `#`, `Task`, `Status`, `Est. time left`; owner-only steps show "n/a". Update after every step.

| # | Task | Status | Est. time left |
|---|---|---|---|
| 1 | Commit "Build v1.6.187" and push main to origin main | Done: main and origin/main both at d8f0dec4 | 0 min |
| 2 | Leaderboard service: is a redeploy needed? | Checked: NO. Simulation, hero tables, service code and the content manifest are unchanged since the last deploy (revision 00018-c2q stays live) | 0 min |
| 3 | Release AAB build (signed, R8 mapping, symbols, resource shrinking) | Running | 28 min |
| 4 | Check the AAB (mapping in bundle, symbols, size) and the restored project files | After 3 | 5 min |
| 5 | Release notes and the production release record (release_publish.py, private releases repo, tags in both repos) | After 4 | 15 min |
| 6 | Push both repos with the tag | After 5 | 5 min |
| 7 | Upload the AAB to Google Play, create the shop_free_gems AdMob unit, set Google approval status | You | n/a |
