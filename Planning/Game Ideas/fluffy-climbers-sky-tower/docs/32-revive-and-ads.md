# 32 Revive and ads (owner list 2026-11-02, item 4)

Supersedes the "5 then 10 gems, max 2 revives, one free ad" rule of doc 22 point 9. Owner 2026-11-28: 3 ad revives per run (was 2).

## Schedule (per run, resets on every new run; code: `RevivePolicy`)

| Event in the run | Ad option | Gem option |
|---|---|---|
| 1st fall | AD 30s (placement `revive_30`) | 5 gems |
| after 1 ad revive | AD 30s (`revive_30`) | still 5 gems (an ad never makes gems dearer) |
| after 2 ad revives | AD 1m (`revive_60`) | still 5 gems |
| after a gem revive | next ad as above | 10 gems |
| gem revives after the first | | 10 gems, stays 10 (no cap) |
| after 3 ad revives | none (button hidden) | gem price as above |

Ads and gems are counted separately. Charges happen only after the revive succeeded; a watched ad whose revive failed is kept (next tap revives for free). A run stops offering revives after 500 of them (`RevivePolicy.MaxRevivesPerRun`, the same number as the server limit `maxRevives`).

## Where a revive is offered (owner 2026-11-30; code: `Simulation/Revival.cs`)

Every game over of every mode offers the ad and gem revive, except on One Life levels. What the revive does follows from how the run ended; the game and the leaderboard replay use the same function (rules version `simVersion` 7).

| Game over | Revive |
|---|---|
| You fell, Too slow (Keep Moving), Endless fall, Time Attack fall | back on the highest platform landed on; the Time Attack clock keeps its remaining time |
| Wall touched (No Wall Touch) | same, the touch is cleared and the rule stays active |
| Rings missed (Sky Hoops) | back at least 10 floors (further if needed so that 8 rings are possible again); missed rings reappear |
| Rival won | back about 10 floors; the rival is moved back at least as far (ghost row = top row minus the floors gone back, never fewer than 10) |
| Time up! (Time Attack) | 30 seconds more |

An Endless or Time Attack run is paid, recorded and uploaded once, when the player leaves the game over (Retry, Home, Back, leaving the scene, app quit). Until then it is kept on the device (`EndlessSettlement`), and a run the app was closed on is settled at the next start (without upload). Owner 2026-11-30: a revived Endless or Time Attack run counts like any other run (best floors, Time and Pace records, splits, per-minute captures, Time Attack tasks, timed goals), with everything before and after its revives, recorded once. Leaving a revived run from the pause pop-up records the whole run up to that point.

## The one run pop-up (owner 2026-11-30; code: `Gameplay/RunHud.Popup.cs`)

Paused, Get ready and every game over are one component: header, reason line, floors (of the target, or floors and best) with progress bar, stars (levels) or score (Endless), coins, time, then the revive line (game over only) and the buttons. Paused: Resume, Retry, Shop, Home. Game over: Retry, Shop, Home. No close X: Android Back is Resume on a pause and Home on a game over. Coins on a level read as what a clear would pay now ("Coins are paid on a clear."). The Results (level clear) pop-up is separate and unchanged. When no ad is left, the gem button is centred and wider; a not-loaded ad leaves the button dimmed. Retry is never blocked.

## Interstitials (owner 2026-11-30, changed 2026-12-17; code: `InterstitialPolicy`)

Every exit of a paused or finished run (Retry, Shop, Home, Back, Play again, Next) counts on one shared counter. On the Nth exit an ad is due (N = 3 since 2026-12-19, config `interstitialEveryNthExit`; was 5); a shown ad sets the count back to 0, and the count is kept on the device across app restarts. It needs consent and a loaded ad (no minimum time between two ads); if blocked it stays pending and shows at the next exit that allows it, and a debug log line names the reason. Retry on every level type and mode goes through this rule. Remove Ads: unchanged.

## Ad service

`AdService.ShowRewarded(string placement, Action<bool> onDone)` (Gameplay/Ads) forwards to the active `IRewardedAds` provider and records `AdService.LastPlacement`. The 30 s / 60 s length is a display and placement value; the ad network decides the real ad.

## Tests

`RevivePolicyTests` (schedule), `ReviveTests` and `GameplayTests` (session behaviour), `Tests/LeaderboardService/RevivalReplayTests` (every kind of revive, client against server), `EndlessSettlementTests`, `AdFeatureTests` (interstitial rule), `CriticalUxTests` run pop-up screens (layout).
