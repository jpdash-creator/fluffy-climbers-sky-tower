# Fluffy Climbers: Tower Jump v1.6.188

Release date: 2026-12-20. Android version code 188. Leaderboard rules version 15 (unchanged, the live service revision 00018-c2q needs no redeploy).

## For players
- **Home:** a "Free power-up" button at the bottom left (and, when free gems are offered, "Free gems" above it) opens the Daily rewards; they disappear once the day's reward is taken. The offer button moved to the right, above Settings.
- **Daily rewards:** the free power-up card is lower and sits next to the new free-gems card; headers in bold, notes small and italic.
- **Revive:** the ad revive button now reads "FREE REVIVE". After a level win the "x2" button shows how many coins it adds.
- **Sleeker pop-ups:** round icon buttons with a short word instead of plain text buttons in the Exit, Update, Reset, Save progress, Choose your save, Privacy and Terms, leaderboard, shop, chest and bundle pop-ups; eight new painted icons (exit door, update arrow, cloud, phone, shield, document, key, merge).
- **Ads:** a full-screen ad now shows after every 3rd exit from a run (was every 5th); ads load only when they are about to be needed.
- **Stability:** fewer crashes and freezes around closing the app, the cloud save, the leaderboard photos and the world map.

## For developers
- Ads review (Planning/ADS-REVIEW-2026-12-19.md): expired ads are reloaded (`AdFreshness`), lazy loading (`AdGate.PreloadForRun`, `IAdPreload`, `InterstitialPolicy.NearDue`), `interstitialEveryNthExit` 3 in `ads_config.json`, `default` rewarded unit is a placeholder.
- Free gems (`shop_free_gems`, 2 gems, 3 a day, `ShopAdRewards`, `FreeGemsAd`) is built but **hidden in this release until the `shop_free_gems` rewarded unit id is set in `ads_config.json`** (owner step in AdMob); the Home "Free gems" button follows the same rule.
- Pop-up redesign: `ToyKit.PopupIconAction`, `PopupIconKit`, `Purchases.PriceButton`, `Tools/art_pipeline/slice_popup_icons.py`; approval packet `Content/assets/approvals/popup-icons_2026-12-19.md`.
- Crash guards (causes unproven, old builds 1.2.167 and 1.3.180): no cloud call starts on pause, callbacks ignored once shutdown starts (`AccountSync`, Play Games service); `AvatarCache` destroys sprites only after a grace period and when no Image shows them; the world map loads its pages lazily (`MapChunkStreamer`).
- Play Console: resource shrinking enabled through `Assets/Plugins/Android/launcherTemplate.gradle`; the edge-to-edge advisory (`cj0.q`, an R8 wrapper in a library) is left as is.
- Leaderboard service: no change, no redeploy (simulation, hero tables, service code and manifest unchanged since revision 00018-c2q).
- Tests: EditMode 1,510 (1 explicit skip), PlayMode 198, CriticalUX 142, Simulation 1,347 (the endless memory test is load-sensitive and passes alone), leaderboard service 156, content 30; all green on the build commit. Tested by hand on a OnePlus 13 (APK v1.6.187, same code).

Binaries (AAB, symbols, mapping) are kept in the private releases repository, never in this one.
