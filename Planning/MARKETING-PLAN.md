# Fluffy Climbers: marketing plan

Prepared 2026-12-14. Owner decisions that day: about **$300 a month**; US, UK, India, English-speaking markets, Europe and low-cost markets; Facebook **without the Meta SDK**; a basic Google Ads account exists, nothing on Meta yet.

## 1. What covers what

| Your goal | How you get it |
|---|---|
| Google Ads | One **App campaign for installs** |
| Ads that appear between games | The same App campaign (Google places it in other apps and games, and on Play, Search, YouTube and Discover; you cannot pick only one of these) |
| Google Play Games | No separate ad to buy that we found. Free Play features instead (section 7) |
| Facebook | Meta **Traffic** campaign to the Play Store (section 5) |

## 2. Do this before spending anything

1. **Fix the store description** (**done**: new text confirmed on the public US page 2026-12-14). The live listing says ads are "optional rewarded video ads that you only watch when you choose to". The game also shows full-screen ads between runs, so this is wrong and can get the listing or ads rejected. In Play Console > Grow users > Store listings, replace the FREE TO PLAY paragraph with:

   > Fluffy Climbers: Tower Jump is free to download. It shows optional rewarded video ads and, between some runs, full-screen ads. A one-time Remove Ads purchase turns ads off. It also offers optional in-app purchases (gem packs and subscriptions); gems can be spent on chests with randomised rewards.

2. **Upload the trailer** (`Assets/Art/Marketing/StoreListing/video/`) to your YouTube channel (public or unlisted). Google App campaigns take videos from YouTube.
3. Keep the audience **13+**. Do not write ads that speak to children; the art is cute, so this matters.

## 3. Budget and order of countries

$300 cannot run every region at once. Run them in turns:

| Month | Countries | Google per day | Facebook per day | Why |
|---|---|---|---|---|
| 1 | India, Philippines, Indonesia, Vietnam, Brazil, Mexico | $7 | $3 (India only) | Cheap installs; learn which pictures and videos work |
| 2 | US, UK, Canada, Australia, New Zealand, Ireland, Singapore | $10 | $0 | Higher ad and purchase income per player |
| 3 | Germany, France, Spain, Italy, Netherlands, or repeat the best of 1 and 2 | $7 | $3 | Decide from the results |

If US and UK matter more to you than cheap learning, swap months 1 and 2.

**Rough expectations (estimates, not promises):** an install may cost $0.05 to $0.40 in the low-cost markets (about 500 to 4,000 installs from the Google share) and $1.50 to $5 in the US and UK (about 60 to 200 installs a month). Published benchmarks disagree widely. Expect this money to buy learning and early players, not to pay itself back.

An Indian billing account is likely to add 18 percent GST on top of the spend; check the billing page.

## 4. Google Ads setup (your steps)

1. Finish billing and advertiser verification.
2. Link Play: Google Ads > Tools > Data manager > Google Play > link `com.jdlabs.fluffyclimbers`; approve in Play Console if asked.
3. Goals > Conversions: check that Google Play **installs** (and in-app purchases) appear. No code change is needed for installs.
4. New campaign > **App promotion** > App installs > Android > pick the game.
5. Locations: the month's countries. Language: English.
6. Budget: the daily figure above. Bidding: install volume, with a target cost per install. Start at $0.20 (month 1) or $2.00 (month 2). Google advises a daily budget many times the target (about 50x for installs); $10 a day at $2 is far below that, so month 2 will learn slowly.
7. Add the assets in section 6. Answer "No" to the EU political advertising question.
8. Do not change budget or target more than once a week, and by no more than about 20 percent.

## 5. Facebook setup (your steps)

1. Create a Facebook Page "Fluffy Climbers: Tower Jump", then a business portfolio at business.facebook.com and an ad account (the currency cannot be changed later). Instagram is optional.
2. Ads Manager > Create > objective **Traffic** > destination website.
3. Countries: India. Age: 18+. Placements: automatic (Facebook, Instagram, and ads inside other apps).
4. Ad link (the tag lets Play Console tell these players apart):

   `https://play.google.com/store/apps/details?id=com.jdlabs.fluffyclimbers&referrer=utm_source%3Dfacebook%26utm_medium%3Dpaid%26utm_campaign%3Dm1_india`

5. Europe (month 3) also asks who benefits from and pays for the ad: your name.

Limit: without the SDK, Meta counts clicks, not installs, and optimises for people who click. If Facebook looks promising after month 1, adding the SDK is a separate decision (new release, POLICY.md, TERMS.md, Data safety form).

## 6. Ad text and pictures

**Google headlines (30 characters max)**
- Bounce Up the Sky
- Climb Floating Towers
- Cute Jumping Arcade Game
- 125 Levels to Climb
- Join Momo and Fluffy Friends

**Google descriptions (90 characters max)**
- Hop up floating towers with Momo. 125 levels in 5 bright regions. Free to play!
- Collect stars, unlock heroes and merge them into stronger ones. Free to play.
- Five speeds from Relaxed to Insane. How high can your fluffy climber get?
- Steer with one thumb, jump with the other. Easy to start, tricky to master.
- Endless Tower and Time Attack: chase your best floor again and again.

**Facebook primary text**
1. Bounce your way up a sky full of floating platforms! 125 levels, endless tower and a family of fluffy heroes. Free to play.
2. How high can you climb? Hop, collect stars and unlock new heroes in Fluffy Climbers. Free to play, with ads and in-app purchases.

**Facebook headlines:** "Climb the sky, one bounce at a time" and "Can you reach the top?"

**Pictures and video**
- Have: icon, feature graphic, 8 screenshots (1080x1920), a 60 second silent gameplay video.
- Need: 15 and 30 second videos with sound, in portrait, square and landscape; still images at 1200x628, 1200x1200 and 1200x1500. All can be cut from what exists, with no OpenArt credits.

## 7. Free promotion on Google Play

- Play Console > Grow users: see whether **Promotional content** is available; if so, post events (new heroes, bundle deals).
- Look at the **Google Play Games Level Up** program (free to join, has experience guidelines to meet) for placement on the Play "You" tab.
- Run a store listing experiment on the icon and the first screenshot.
- Share the QR card in `Planning/ShareCard/` and post short clips on YouTube Shorts and Instagram.

## 8. Weekly check (10 minutes)

| Look at | Where |
|---|---|
| Spend, installs, cost per install by country | Google Ads |
| Facebook visitors and installs (`utm_source=facebook`) | Play Console, store performance by traffic source |
| Uninstalls, ratings, crashes and freezes | Play Console |
| Ad and purchase income by country | AdMob and Play Console financial reports |

Pause a country whose cost per install stays above twice the target for two weeks. Replace the weakest picture or video every two weeks. Stop all spending if crashes or one-star reviews jump.

The game has its own analytics switched off, so you cannot follow what a paid player does inside the game. Judge by cost per install, uninstalls, ratings and income.

## Sources

- [Set up an App campaign for installs](https://support.google.com/google-ads/answer/12575501?hl=en)
- [Measure app conversions with Google Play](https://support.google.com/google-ads/answer/6255257?hl=en)
- [Promotional content guide (third party)](https://asomobile.net/en/blog/google-play-promotional-content-2026/)
- [Google Play Games Level Up program](https://android-developers.googleblog.com/2025/09/introducing-google-play-games-level-up.html)
- [Meta app campaign guide (third party)](https://www.newpublicmedia.company/blog/mobile-app-install-campaigns-on-meta)
- [AppsFlyer gaming benchmarks Q3 2026](https://www.appsflyer.com/?p=549948)

Menu names in Google Ads, Meta and Play Console change often; if a screen differs, follow the screen.
