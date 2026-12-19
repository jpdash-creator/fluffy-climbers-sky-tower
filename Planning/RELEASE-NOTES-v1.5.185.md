# Fluffy Climbers: Tower Jump v1.5.185

Release date: 2026-12-19. Android version code 185. Leaderboard rules version 15.

## For players
- **Failed runs now count.** When the hero falls, the coins, stars and crown score of that run are kept.
  - Coins are paid when you leave the game-over pop-up: 25 percent for 0 or 1 star (under 5 floors pays nothing, 5 to 10 floors 15 percent), 50 or 75 percent for 2 or 3 stars on a level you have not cleared yet, 25 percent afterwards.
  - Collecting 2 or more stars on a failed run **clears the level**: the next level and region open and first-clear gems are paid, even without reaching the top.
  - A revived run that finishes pays only the normal finish reward.
- **Stars** are saved per setting and never counted twice (75 per region per setting).
- **Crown** scores of failed runs count on the weekly leaderboard (best per level and setting).
- **Daily limit:** at most 10 paid runs per level and setting per day, then no coins (stars, crown and clear still count).
- **New economy:** 1 gem = 50 coins. Hero prices in coins went up (Elite 400,000, Legendary 1,000,000; gem prices unchanged), power-ups cost 5,000 / 7,500 / 10,000 coins (or 100 / 150 / 200 gems), and every coin reward is 1.5 times larger (levels, Endless, Time Attack, Daily, Weekly, Main goals, prizes). Coin packs give 2.5 times more coins, chests and subscriptions carry more coins, and the 2,000 bundles were regenerated.
- **Leaderboard prize entry limits** lowered (Overall 85,000, Regions 75,000, Endless 11,000).
- **Fixes:** Exit and Close game now end the app safely (fixes a crash on Android 16); a 0-star run can no longer be farmed by dying at the start.

## For developers
- One rate table for level coins (`RunPayRates`), failed-run settlement and its device stash (`FailedLevelSettlement`), safe exit (`SafeExit`), cloud-save fingerprint counts clears.
- Leaderboard service: failed level runs counted from rules version 15; the service accepts versions 12 to 15; entry limits changed. **Deploy the service before rolling the app out** (`Planning/LEADERBOARD-DEPLOY-PLAN-v1.5.md`).
- Content: content hash `4ceeafe2098b634513fce53e75d38d2b3adce7d982af0da3a1392ccb185ba932`, bundle pool version 6.
- Tests: EditMode 1,482, PlayMode 197, Simulation 1,347, leaderboard service 156, content 30; all green on this commit.
- Analysis: `Planning/ECONOMY-REVIEW-2026-12-19.md`.

Binaries (AAB, symbols, mapping) are kept in the private releases repository, never in this one.
