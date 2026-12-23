# Release notes v1.7.189

## Play Store "What's new"
New: get free gems by watching a short ad. Find the Free gems card under Rewards, Daily, or the shortcut on Home.
Also a small layout polish on the Daily rewards cards.

## Internal
- `shop_free_gems` rewarded unit id set in `ads_config.json` (2 gems per ad, 3 a day): the card and the Home button now show in release builds.
- FREE pill no longer sits on the Daily card edge (`RewardsScreen.FreeGems.cs`).
- Tests: EditMode 1509 passed, 1 skipped; PlayMode 198 passed. Not yet tried on a device as a release build.
- No simulation change (rules version unchanged, no leaderboard redeploy). No new data handling (POLICY.md and TERMS.md unchanged).
