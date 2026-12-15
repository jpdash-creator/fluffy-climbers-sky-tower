# Phase 5 (SIM-15) redeploy notes, 2026-12-16

Change: Endless and Time Attack (the tower) follow the level rules: `RowRules.Campaign` (Kelp reach limit, Moon Jelly chain spacing, Teeter reach, vanish phase) and the level gong conflict filter. Audit bug B9 is fixed. Level layouts and the 125 golden hashes are unchanged; only tower layouts change.

Before the next production build / leaderboard switch-on (NOT done by this change, no Firestore or Cloud Run action was taken):
- New simulation version: `LeaderboardContract.SimVersion` = 13 (client `LeaderboardConfig.SimVersion`), server `Limits.SimVersions` = { 13 }, `Tools/leaderboard_service/config.default.json` `simVersions` [13].
- Firestore document `config/leaderboard`: `simVersions` must become [13].
- The Cloud Run service `fluffy-leaderboard` must be redeployed from this code (it links the simulation).
- Prize limits (entry limits Overall / Regions / Endless, ranks 1-3 at 1.5x) must be re-measured: Endless and Time Attack layouts changed, so bot paces and reachable crowns changed.
- Old replays of version 12 stop validating (tower runs would differ; the server refuses version 12 as `unsupported_version`, clients on 12 are told to update).
- Also re-measure if wanted: Endless / Time Attack medal and pace numbers in Content (only if a test demands it; none was changed by this commit set).
