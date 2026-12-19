# Ads review 2026-12-19 (AdMob, first week after the 12 Dec release)

## What the AdMob data showed (12 to 18 Dec)
| Unit | Requests | Impressions | Match rate | Show rate | eCPM | Earnings |
|---|---|---|---|---|---|---|
| restart_interstitial | 323 | 44 | 100% | 13.6% | $4.62 | $0.20 |
| revive | 294 | 9 | 100% | 3.1% | $6.53 | $0.06 |
| daily_powerup | 290 | 2 | 100% | 0.7% | $10.23 | $0.02 |
x2 coins (double_reward) had no impressions. About 55 impressions and $0.28 for the week. Demand and eCPM are fine (match rate 100%); the lever is impressions per player. The earlier eCPM spike (about $38 in November) was a handful of test impressions.

## Findings in the code and what changed
1. Expired ads stayed in their slot and answered "not ready" until the app restarted: now destroyed and reloaded (`AdFreshness`, `AdMobAdService`).
2. Every app start requested all ads: loading is lazy now (revive and x2 at run start, interstitial only when the next exit is due, daily and shop ads when their card is drawn).
3. The revive ad button was an icon alone: it reads FREE now.
4. The daily ad lived on a Rewards tab: Home shows a "Free power-up" shortcut while today's is unclaimed.
5. Exit interstitial every 5th exit: every 3rd (`ads_config.json` `interstitialEveryNthExit`, shipped in the app like all content config; a true remote value would need Firebase Remote Config and a policy update). Watch D1 and D7 retention in Play Console and set it back to 4 or 5 if retention drops.
6. New placement: "Free gems" card on the Daily rewards tab (2 gems per ad, 3 a day, `ShopAdRewards`). Economics: one gem costs about $0.016 in the smallest pack, one ad earns about $0.005, so keep the reward small.
7. The `default` rewarded unit is now a placeholder so no placement silently shares the revive unit.

## Owner steps (AdMob console)
1. Create a rewarded ad unit named `shop_free_gems` and put its id in `Assets/Resources/Services/ads_config.json` (`rewardedAdUnitIds.shop_free_gems`). Until then the Free gems card on the Daily rewards tab is hidden in a release build (development builds use Google's sample unit).
2. Optional: create a rewarded unit for the revive offer under a new name if you want it apart from `default` in reports (the existing `revive` unit keeps working).
3. Check that app-ads.txt is verified (AdMob > Apps > this app).
4. Add a country breakdown view; the marketing plan targets low-eCPM countries first.
5. Not now: mediation, floors, banners (about 8 impressions a day).

## Play Console warnings (same day)
- Resource shrinking: `Assets/Plugins/Android/launcherTemplate.gradle` (copy of Unity's template with `shrinkResources` following `minifyEnabled`); the notification icons and the Play Games id string are kept. Proven only by the next release AAB: check the size, the mapping line and the smoke test (notifications icon, sign-in, ads, IAP, cloud save).
- Edge-to-edge and the cutout flag: advisory only. The game targets SDK 36 and already uses the safe area. `cj0.q` decodes (mapping of 1.5.185) to an R8 synthetic wrapper for `WindowManager.LayoutParams` inside a library (androidx, ads or GameActivity), not our code. Left as is; re-check after the next ads plugin or Unity update.

## Crash review (Android vitals, all clusters on old builds)
See the crash section of the status ticker: cloud-save guard on pause and quit, avatar cache safety and lazy world map loading were approved; the causes are hypotheses until stack traces are read.

## Popup buttons and new icons
All 27 popups were decided one by one (owner answers of 2026-12-19). New icons ordered from OpenArt (packet `Content/assets/approvals/popup-icons_2026-12-19.md`): exit door, update arrow, cloud, phone, privacy shield, terms document, sign-in key, merge.
