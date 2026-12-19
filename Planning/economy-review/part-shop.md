# Shop payout review (part-shop), 2026-12-19

> **SUPERSEDED (owner 2026-12-19, final):** Elite coin price is now 400,000 and Legendary 1,000,000 (x2). Every Elite/Legendary coin figure below that uses 500,000 / 1,250,000 is old; see 'Addendum: Elite 400,000 and Legendary 1,000,000 coins' in `Planning/ECONOMY-REVIEW-2026-12-19.md` (gem figures unchanged).

Read-only analysis of the FINAL shop content (files changed today). Numbers recomputed from `Assets/Resources/Content/economy/*.json`, `bundles.json` (2,000 bundles) and the game's own worth formulas (`ChestRolls.WorthMultiplier`, `BundleWorth`, `SubscriptionCatalog.TotalGemValue`). Rows for every item (incl. all 2,000 bundles): `shop_items.csv`. Script: scratchpad `shop.py`.

## 0. Inputs and definitions
- Rate 1 gem = 50 coins. Gem value of a hero card = its shop gem price: Common 400, Uncommon 1,200, Rare 3,600, Elite 10,000, Legendary 25,000. Mean power-up = 144.44 gems (9 implemented: 3 x 100, 4 x 150, 2 x 200; the 3 extra `pw_springboots/coindoubler/starseeker` have no gem price and appear in no bundle).
- **WORTH** = (coins/50 + power-ups x gem price + expected card gems) / gems paid. Bundle card EV 1,040 gems (50/40/10 of 400/1,200/3,600). Iron card EV 1,280, Gold card EV 7,660. Subscriptions: the game's own number (`TotalGemValue` x $0.011 / price) counts chests at their gem PRICE (no card luck); I also give a variant with chests at their EV.
- **DOLLARS**: list prices (launch promo is OFF by default, `LaunchPromoActive`). Item $ = cheapest gem-pack combination that covers the gem price (exact DP). Value per $ = value gems / that $ (coins = x50). First-purchase double (packs 50-1,000, once) is shown separately and NOT in the item $.
- **DAYS OF PLAY**: baseline `ECONOMY-FINAL-2026-12-19.md` / `economy_final_summary.csv` (30-day month incl. one-off Main/Weekly/gem levels, daily = month / 30). **Coins x1.5 on every coin source (level, Endless/TA, Daily, Weekly, Main, hero milestone, ad x2)**, gems unchanged. Subscription coins excluded as in the baseline. Coins and gems are NOT convertible by play, so "days to buy" uses the item's own currency (coin items: coin income; gem items: gem income). "Value days" = item value in gems / (coins/50 + gems income), i.e. how many days of play produce the same total value. Late = week 4 rate (the month figure is higher because of one-offs).

| Cohort | coins/day (x1.5) | gems/day | gem-equiv/day (coins/50+gems) | wk4 coins/day | wk4 gems/day |
|---|---|---|---|---|---|
| cas1h | 10,984 | 27.9 | 248 | 8,874 | 8.7 |
| cas2h | 19,270 | 42.0 | 427 | 17,204 | 34.1 |
| cas3h | 25,718 | 56.2 | 571 | 24,889 | 57.6 |
| ave1h | 21,704 | 40.5 | 475 | 18,509 | 25.1 |
| ave2h | 36,164 | 73.3 | 797 | 32,159 | 81.0 |
| ave3h | 52,540 | 99.3 | 1,150 | 52,597 | 55.6 |
| har1h | 41,340 | 59.5 | 886 | 34,615 | 32.0 |
| har2h | 71,250 | 101.8 | 1,527 | 69,348 | 53.3 |
| har3h | 103,270 | 155.4 | 2,221 | 102,585 | 107.0 |
(cas = casual, ave = average, har = hardcore)

## 1. Summary: payout ratio per category

| Category | Worth min / avg / max | Value per $ (gems, cheapest cover) | Verdict |
|---|---|---|---|
| Bundles (2,000, 200-1,000 gems) | 3.00 / 4.25 / 5.89 | 214 / 330 / 494 | inside 3-6; none below 3.0 |
| Chest Iron (400 g) | 3.686 (card luck 1.46-9.51) | 296 | inside 2-6 |
| Chest Gold (1,500 g) | 5.516 (card luck 2.79-17.10) | 487 | inside 2-6, single pull can reach 17 |
| Sub Weekly Starter ($1.99) | 3.09 (chests at EV 3.09) | 281 | inside 3-6 |
| Sub Weekly Plus ($4.99) | 3.47 (chests at EV 5.84) | 315 | inside 3-6 |
| Sub Monthly Standard ($6.99) | 3.80 (chests at EV 3.80) | 346 | inside 3-6 |
| Sub Monthly Premium ($14.99) | 4.60 (chests at EV 14.54) | 418 | above 6 if chest luck counted |
| Coin packs (7, gems to coins) | 1.00 / 1.07 / 1.25 | n/a (gem-priced) | none below 1; four packs are exactly 1.00 |
| Power-ups (coins vs gems) | 1.00 exactly (coins = gems x 50) | n/a | by definition |
| Heroes (coins vs gems) | 1.00 exactly (all 5 rarities) | n/a | by definition |
| Revive 5 / 10 gems | 1.00 (reference, 250 / 500 coins) | n/a | reference |

Best ratios: the cheapest bundles (210-g bundle 5.89, 200-tier avg 5.35), Gold chest (5.52), then Monthly Premium (4.60 by the game's count). Gold x10 shows 689 gems/$ only because the 15,000 cover is the cheap 15k pack; its worth is still 5.52. Worst: direct hero / power-up / coin-pack purchases (1.0-1.25) and the 600-1000-gem bundles at the low end (3.0).

## 2. WORTH in detail
### 2.1 Bundles by price tier (nearest 100 gems; worth uses card EV 1,040)

| Tier | n | Worth min | avg | max | mean price | mean value (gems) | mean coins | visible-only worth avg | worth if Common / Rare card (avg) |
|---|---|---|---|---|---|---|---|---|---|
| 200 | 97 | 4.24 | 5.35 | 5.89 | 225 | 1,203 | 5,104 | 0.71 | 2.49 / 16.76 |
| 300 | 191 | 3.44 | 4.73 | 5.75 | 303 | 1,429 | 11,445 | 1.27 | 2.60 / 13.25 |
| 400 | 318 | 3.01 | 4.35 | 5.68 | 403 | 1,745 | 19,327 | 1.75 | 2.75 / 10.74 |
| 500 | 236 | 3.01 | 4.15 | 5.63 | 503 | 2,087 | 27,572 | 2.07 | 2.87 / 9.26 |
| 600 | 286 | 3.00 | 4.13 | 5.56 | 602 | 2,484 | 37,101 | 2.40 | 3.06 / 8.39 |
| 700 | 241 | 3.01 | 4.06 | 5.49 | 699 | 2,835 | 45,561 | 2.57 | 3.14 / 7.73 |
| 800 | 282 | 3.00 | 4.04 | 5.55 | 800 | 3,234 | 56,293 | 2.74 | 3.24 / 7.25 |
| 900 | 223 | 3.01 | 4.09 | 5.52 | 903 | 3,695 | 69,972 | 2.94 | 3.38 / 6.93 |
| 1000 | 126 | 3.01 | 4.05 | 5.48 | 971 | 3,936 | 73,440 | 2.98 | 3.39 / 6.69 |

All 2,000: min 3.005, avg 4.253, max 5.886. 170 bundles are below 3.05 and 78 above 5.5. Small bundles are richer than big ones (200-tier avg 5.35 vs 1000-tier 4.05). Card = 48% of bundle value on average. 216 bundles (11%, all priced up to about 500) have visible content below 1.0x of the price; the hidden card carries them, but even with the worst card (Common) no bundle is below 1.38.

### 2.2 Chests (open 10 = ten chests, same worth)

| Chest | Price | Coins (avg) | Power-ups | Card EV | Value (gems) | Worth | Card share | Worth at worst card+coins / best | Card SD |
|---|---|---|---|---|---|---|---|---|---|
| Iron | 400 | 2,000-3,000 (2,500 = 50 g) | 1 x 144.4 = 144 g | 1,280 | 1,474 | 3.69 | 87% | 1.46 / 9.51 | 1,211 |
| Gold | 1500 | 7,500-10,500 (9,000 = 180 g) | 3 x 144.4 = 433 g | 7,660 | 8,273 | 5.52 | 93% | 2.79 / 17.10 | 6,450 |

### 2.3 Subscriptions (total over the plan length)

| Plan | $ | Days | Instant g | Daily g total | Daily coins total (g) | Power-ups | Chests | Value (g) | Worth (game) | Worth, chests at EV |
|---|---|---|---|---|---|---|---|---|---|---|
| Weekly Starter | 1.99 | 7 | 100 | 105 | 10,500 (210) | 1 (144) | 0 | 559 | 3.09 | 3.09 |
| Weekly Plus | 4.99 | 7 | 250 | 140 | 17,500 (350) | 3 (433) | 1 Iron | 1,573 | 3.47 | 5.84 |
| Monthly Standard | 6.99 | 30 | 200 | 450 | 45,000 (900) | 6 (867) | 0 | 2,417 | 3.80 | 3.80 |
| Monthly Premium | 14.99 | 30 | 300 | 600 | 75,000 (1,500) | 6 (867) | 2 Gold | 6,267 | 4.60 | 14.54 |

### 2.4 Coin packs (gems to coins), list gem price

| Pack coins | Gems | Coins per gem | Worth (coins/50 / gems) | Worth vs 50 rate |
|---|---|---|---|---|
| 2500 | 50 | 50.0 | 1.000 | break-even |
| 5000 | 100 | 50.0 | 1.000 | break-even |
| 12500 | 250 | 50.0 | 1.000 | break-even |
| 25000 | 500 | 50.0 | 1.000 | break-even |
| 50000 | 900 | 55.6 | 1.111 | +11.1% |
| 125000 | 2200 | 56.8 | 1.136 | +13.6% |
| 250000 | 4000 | 62.5 | 1.250 | +25.0% |

### 2.5 Direct purchases and revive

| Item | Coin price | Gem price | coins/50 vs gems |
|---|---|---|---|
| Hero Common | 20,000 | 400 | 1.00 |
| Hero Uncommon | 60,000 | 1,200 | 1.00 |
| Hero Rare | 180,000 | 3,600 | 1.00 |
| Hero Elite | 500,000 | 10,000 | 1.00 |
| Hero Legendary | 1,250,000 | 25,000 | 1.00 |
| Power-up Wall Stick, Shield, Wide Platforms | 5,000 | 100 | 1.00 |
| Power-up Safety Net, Double Jump, Glide Cape, Slow Time | 7,500 | 150 | 1.00 |
| Power-up Flight, Rocket | 10,000 | 200 | 1.00 |
| Revive 1 / 2 (gems only) | (250 / 500 reference) | 5 / 10 | 1.00 |

### 2.6 Hero card inside chests and bundles (expected value per purchase)

| Source | Card odds (value in gems) | EV (g) | SD (g) | Share of item value | Chance card value < price |
|---|---|---|---|---|---|
| Bundle | Common 50% (400) / Uncommon 40% (1,200) / Rare 10% (3,600) | 1,040 | 1,048 | avg 48% | n/a (card alone 400-3,600 vs price 200-1,000) |
| Iron chest | Common 50% / Uncommon 30% / Rare 20% | 1,280 | 1,211 | 87% | 0% (lowest card, Common 400 = price) |
| Gold chest | Rare 60% (3,600) / Elite 30% (10,000) / Legendary 10% (25,000) | 7,660 | 6,450 | 93% | 0% (Rare 3,600 > 1,500) |
Gold chest card value per 1,500 g: Rare 2.4x, Elite 6.7x, Legendary 16.7x of the price in card value alone. Expected cost to get one Legendary card from Gold chests: 10 chests = 15,000 gems = $119.99 at the 15,000 pack rate list price (direct buy 25,000 gems = $209.98).

## 3. DOLLARS
### 3.1 Gem packs (list prices)

| Pack gems | $ | Gems per $ | $ per gem | First-purchase double (50-1,000 only): gems per $ |
|---|---|---|---|---|
| 50 | 0.79 | 63.3 | 0.0158 | 126.6 |
| 100 | 1.49 | 67.1 | 0.0149 | 134.2 |
| 200 | 2.49 | 80.3 | 0.0125 | 160.6 |
| 500 | 5.99 | 83.5 | 0.0120 | 166.9 |
| 1,000 | 10.99 | 91.0 | 0.0110 | 182.0 |
| 2,000 | 20.99 | 95.3 | 0.0105 | - |
| 5,000 | 49.99 | 100.0 | 0.0100 | - |
| 10,000 | 89.99 | 111.1 | 0.0090 | - |
| 15,000 | 119.99 | 125.0 | 0.0080 | - |
Best rate 125 gems/$ (15,000 pack), worst 63 (50 pack): a 2.0x spread. The game's worth text uses $0.011/gem (the 1,000 pack, 91 gems/$).

### 3.2 Item price in $ (cheapest pack cover) and value per $

| Item | Gem price | $ (cover) | Value (gems) | Value / $ gems | Value / $ coins |
|---|---|---|---|---|---|
| Common hero (direct) | 400 | 4.98 | 400 | 80 | 4,016 |
| Uncommon hero (direct) | 1,200 | 13.48 | 1,200 | 89 | 4,451 |
| Rare hero (direct) | 3,600 | 39.45 | 3,600 | 91 | 4,563 |
| Elite hero (direct) | 10,000 | 89.99 | 10,000 | 111 | 5,556 |
| Legendary hero (direct) | 25,000 | 209.98 | 25,000 | 119 | 5,953 |
| Power-up 100 g (direct) | 100 | 1.49 | 100 | 67 | 3,356 |
| Power-up 150 g (direct) | 150 | 2.28 | 150 | 66 | 3,289 |
| Power-up 200 g (direct) | 200 | 2.49 | 200 | 80 | 4,016 |
| Coin pack 2500 | 50 | 0.79 | 50 | 63 | 3,165 |
| Coin pack 5000 | 100 | 1.49 | 100 | 67 | 3,356 |
| Coin pack 12500 | 250 | 3.28 | 250 | 76 | 3,811 |
| Coin pack 25000 | 500 | 5.99 | 500 | 83 | 4,174 |
| Coin pack 50000 | 900 | 10.97 | 1,000 | 91 | 4,558 |
| Coin pack 125000 | 2200 | 23.48 | 2,500 | 106 | 5,324 |
| Coin pack 250000 | 4000 | 41.98 | 5,000 | 119 | 5,955 |
| Chest iron x1 | 400 | 4.98 | 1,474 | 296 | 14,804 |
| Chest iron x10 | 4000 | 41.98 | 14,744 | 351 | 17,561 |
| Chest gold x1 | 1500 | 16.98 | 8,273 | 487 | 24,362 |
| Chest gold x10 | 15000 | 119.99 | 82,733 | 690 | 34,475 |
| Bundle tier 200 (avg) | 225 | 3.17 | 1,203 | 379 | 18,957 |
| Bundle tier 300 (avg) | 303 | 4.38 | 1,429 | 326 | 16,312 |
| Bundle tier 400 (avg) | 403 | 5.34 | 1,745 | 327 | 16,341 |
| Bundle tier 500 (avg) | 503 | 6.37 | 2,087 | 328 | 16,376 |
| Bundle tier 600 (avg) | 602 | 7.80 | 2,484 | 318 | 15,916 |
| Bundle tier 700 (avg) | 699 | 8.81 | 2,835 | 322 | 16,083 |
| Bundle tier 800 (avg) | 800 | 10.24 | 3,234 | 316 | 15,792 |
| Bundle tier 900 (avg) | 903 | 10.98 | 3,695 | 337 | 16,828 |
| Bundle tier 1000 (avg) | 971 | 10.99 | 3,936 | 358 | 17,906 |
| Sub Weekly Starter | - | 1.99 | 559 | 281 | 14,056 |
| Sub Weekly Plus | - | 4.99 | 1,573 | 315 | 15,765 |
| Sub Monthly Standard | - | 6.99 | 2,417 | 346 | 17,287 |
| Sub Monthly Premium | - | 14.99 | 6,267 | 418 | 20,903 |
Subscriptions give 2.2x to 3.3x more value per $ than the best gem pack (125 gems/$); Premium counts 2 Gold chests at their price only, with chest EV it is far higher (section 2.3).

### 3.3 Effective $ per hero rarity (bought with gems, cheapest pack combination) and monthly-subscription equivalent

| Hero | Gems | $ | Pack combination | Days of Monthly Premium ($0.50/day) | Days of Monthly Standard ($0.233/day) |
|---|---|---|---|---|---|
| Common | 400 | 4.98 | 2x200 | 10 | 21 |
| Uncommon | 1,200 | 13.48 | 1x1000 + 1x200 | 27 | 58 |
| Rare | 3,600 | 39.45 | 1x2000 + 1x1000 + 3x200 | 79 | 169 |
| Elite | 10,000 | 89.99 | 1x10000 | 180 | 386 |
| Legendary | 25,000 | 209.98 | 1x15000 + 1x10000 | 420 | 901 |
Via a Gold chest instead: one pull costs $16.98 (1,500 g) and its card averages 7,660 g (about $85 at direct-buy prices), so card value per $ is about 5x higher than buying cards directly.

## 4. DAYS OF PLAY (free play, coins x1.5, gems unchanged)
### 4.1 Days to afford the item in its OWN currency (month average income)

| Item | cas1h | cas2h | cas3h | ave1h | ave2h | ave3h | har1h | har2h | har3h |
|---|---|---|---|---|---|---|---|---|---|
| Hero Common, coins | 1.8 | 1.0 | 0.8 | 0.9 | 0.6 | 0.4 | 0.5 | 0.3 | 0.2 |
| Hero Uncommon, coins | 5.5 | 3.1 | 2.3 | 2.8 | 1.7 | 1.1 | 1.4 | 0.8 | 0.6 |
| Hero Rare, coins | 16.4 | 9.3 | 7.0 | 8.3 | 5.0 | 3.4 | 4.3 | 2.5 | 1.7 |
| Hero Elite, coins | 45.5 | 25.9 | 19.4 | 23.0 | 13.8 | 9.5 | 12.1 | 7.0 | 4.8 |
| Hero Legendary, coins | 114 | 64.9 | 48.6 | 57.6 | 34.6 | 23.8 | 30.2 | 17.5 | 12.1 |
| Hero Common, gems | 14.3 | 9.5 | 7.1 | 9.9 | 5.5 | 4.0 | 6.7 | 3.9 | 2.6 |
| Hero Uncommon, gems | 43.1 | 28.6 | 21.4 | 29.6 | 16.4 | 12.1 | 20.2 | 11.8 | 7.7 |
| Hero Rare, gems | 129 | 85.8 | 64.1 | 88.9 | 49.1 | 36.3 | 60.5 | 35.4 | 23.2 |
| Hero Elite, gems | 359 | 238 | 178 | 247 | 136 | 101 | 168 | 98.2 | 64.3 |
| Hero Legendary, gems | 897 | 596 | 445 | 617 | 341 | 252 | 420 | 246 | 161 |
| Power-up 5,000 coins | 0.5 | 0.3 | 0.2 | 0.2 | 0.1 | 0.1 | 0.1 | 0.1 | 0.1 |
| Power-up 7,500 coins | 0.7 | 0.4 | 0.3 | 0.3 | 0.2 | 0.1 | 0.2 | 0.1 | 0.1 |
| Power-up 10,000 coins | 0.9 | 0.5 | 0.4 | 0.5 | 0.3 | 0.2 | 0.2 | 0.1 | 0.1 |
| Power-up 200 gems | 7.2 | 4.8 | 3.6 | 4.9 | 2.7 | 2.0 | 3.4 | 2.0 | 1.3 |
| Coin pack 50 g (2,500 c) | 1.8 | 1.2 | 0.9 | 1.2 | 0.7 | 0.5 | 0.8 | 0.5 | 0.3 |
| Coin pack 4,000 g (250k c) | 144 | 95.3 | 71.2 | 98.8 | 54.5 | 40.3 | 67.3 | 39.3 | 25.7 |
| Iron chest 400 g | 14.3 | 9.5 | 7.1 | 9.9 | 5.5 | 4.0 | 6.7 | 3.9 | 2.6 |
| Gold chest 1,500 g | 53.8 | 35.7 | 26.7 | 37.0 | 20.4 | 15.1 | 25.2 | 14.7 | 9.7 |
| Gold x10 15,000 g | 538 | 357 | 267 | 370 | 205 | 151 | 252 | 147 | 96.5 |

Late (week 4 income) days for the key items (own currency):

| Item | cas1h | cas2h | cas3h | ave1h | ave2h | ave3h | har1h | har2h | har3h |
|---|---|---|---|---|---|---|---|---|---|
| Hero Common, coins | 2.2 | 1.2 | 0.8 | 1.1 | 0.6 | 0.4 | 0.6 | 0.3 | 0.2 |
| Hero Elite, coins | 56.3 | 29.1 | 20.1 | 27.0 | 15.6 | 9.5 | 14.4 | 7.2 | 4.9 |
| Hero Legendary, coins | 141 | 72.7 | 50.2 | 67.5 | 38.9 | 23.8 | 36.1 | 18.0 | 12.2 |
| Iron chest, gems | 45.9 | 11.7 | 7.0 | 15.9 | 4.9 | 7.2 | 12.5 | 7.5 | 3.7 |
| Gold chest, gems | 172 | 43.9 | 26.1 | 59.7 | 18.5 | 27.0 | 46.9 | 28.1 | 14.0 |

### 4.2 Value days: days of free play (coins/50 + gems) that produce the item's VALUE, and days for its subscription/bundle content

| Item | cas1h | cas2h | cas3h | ave1h | ave2h | ave3h | har1h | har2h | har3h |
|---|---|---|---|---|---|---|---|---|---|
| Iron chest value (1,474 g) | 6.0 | 3.5 | 2.6 | 3.1 | 1.9 | 1.3 | 1.7 | 1.0 | 0.7 |
| Gold chest value (8,273 g) | 33.4 | 19.4 | 14.5 | 17.4 | 10.4 | 7.2 | 9.3 | 5.4 | 3.7 |
| Bundle 200 tier value (1,203 g) | 4.86 | 2.82 | 2.11 | 2.54 | 1.51 | 1.05 | 1.36 | 0.79 | 0.54 |
| Bundle 500 tier value (2,087 g) | 8.43 | 4.88 | 3.66 | 4.40 | 2.62 | 1.81 | 2.35 | 1.37 | 0.94 |
| Bundle 1000 tier value (3,936 g) | 15.90 | 9.21 | 6.90 | 8.29 | 4.94 | 3.42 | 4.44 | 2.58 | 1.77 |
| Sub Weekly Starter (559 g) | 2.26 | 1.31 | 0.98 | 1.18 | 0.70 | 0.49 | 0.63 | 0.37 | 0.25 |
| Sub Weekly Plus (1,573 g) | 6.36 | 3.68 | 2.76 | 3.32 | 1.98 | 1.37 | 1.78 | 1.03 | 0.71 |
| Sub Monthly Standard (2,417 g) | 9.76 | 5.65 | 4.24 | 5.09 | 3.03 | 2.10 | 2.73 | 1.58 | 1.09 |
| Sub Monthly Premium (6,267 g) | 25.32 | 14.66 | 10.98 | 13.20 | 7.87 | 5.45 | 7.07 | 4.10 | 2.82 |
| Coin pack 250k c (5,000 g) | 20.2 | 11.7 | 8.8 | 10.5 | 6.3 | 4.3 | 5.6 | 3.3 | 2.2 |
| Hero Common value | 1.6 | 0.9 | 0.7 | 0.8 | 0.5 | 0.3 | 0.5 | 0.3 | 0.2 |
| Hero Uncommon value | 4.8 | 2.8 | 2.1 | 2.5 | 1.5 | 1.0 | 1.4 | 0.8 | 0.5 |
| Hero Rare value | 14.5 | 8.4 | 6.3 | 7.6 | 4.5 | 3.1 | 4.1 | 2.4 | 1.6 |
| Hero Elite value | 40.4 | 23.4 | 17.5 | 21.1 | 12.6 | 8.7 | 11.3 | 6.5 | 4.5 |
| Hero Legendary value | 101 | 58.5 | 43.8 | 52.7 | 31.4 | 21.7 | 28.2 | 16.4 | 11.3 |

Reading: a casual 1 h player (about 11k coins and 28 gems a day) buys a Common hero with coins in 1.8 days, a Rare in 16, an Elite in 46 and a Legendary in 114; a hardcore 3 h player needs 0.2 / 1.7 / 4.8 / 12 days. With GEMS alone (gem income is small and mostly one-off) an Iron chest takes 14 days (casual 1 h) to 2.6 days (hardcore 3 h), a Gold chest 54 to 9.6 days, so gem purchases push players toward the real-money packs, coin purchases do not.

## 5. Best, worst, flags
- **Below worth 1:** none. Exactly 1.00 (break-even, no margin): hero and power-up coin-vs-gem prices (by design), the 4 smallest coin packs (2,500c/50g to 25,000c/500g); others 1.11, 1.14, 1.25.
- **Above worth 6 (ratio of the game's own definition):** none for bundles (max 5.89), chests (3.69, 5.52) or the game's subscription numbers (3.09 - 4.60). But with card luck counted, **Monthly Premium = 14.5** (2 Gold chests at EV 8,273 g instead of their 1,500 g price) and **Weekly Plus = 5.8** (1 Iron chest at EV 1,474 g). Single Gold pulls range 2.8x to 17.1x. Decide whether the 3-6 band should include chest card luck (then Premium breaks the band) or stay price-based (as now).
- **Lowest bundle worth 3.005** (bnd with 600 g, 763 g visible); highest 5.886 (210 g). The 3-6 band holds for all 2,000 (computed here with the game's formula; the test suites were not run).
- **Gap between purchase routes:** per gem spent the card value is 1.0x (direct), 3.7x/5.5x (chests, also carrying coins and power-ups), 4.25x (bundles). Direct hero purchase is dominated by chests for Rare-Legendary; direct purchase is the only certain route.
- **Coin economy side effect (x1.5 coins, rate 50):** Common hero costs 1.8 casual days in coins; coins no longer gate Common/Uncommon/Rare (16 days Rare casual 1 h). Legendary 1.25M coins is the only coin sink beyond a month for casual 1-2 h (114 and 65 days).
- **Gem scarcity:** free gems per day are 28-155 (month average, front-loaded); a 400-g Common hero by gems alone is 14 days for casual 1 h at the month average and 46 days at the week-4 rate (8.7 gems/day). Gems cannot be earned from coins, so gem items are the monetisation route.

## 6. Caveats
- Coin x1.5 applied as a flat factor on month and week-4 coin totals from the 12-19 model (modelled, not measured); the ad x2 share (25%) was already inside. Subscription daily claims are not added to the cohort income.
- "Own currency" days divide the item price by that currency's income only; income is front-loaded (Main, Weekly, gem levels), so late-month days are longer (see the Late table).
- Item $ uses a one-time cheapest pack combination at list price; the first purchase double, regional prices and the promo (half price) are not applied. With the promo ON all dollar costs halve and the coin packs' gem prices halve (worth x2 for packs).
- Bundles in the file all have a hidden card (`hiddenCard` true for 2,000); `bundles.json` coin values are the single source (no gems inside).
