# Economy price inventory (2026-12-19, read-only audit)

Goal: every place the coin/gem relation (now 1 gem = 20 coins) or a coin/gem price or reward is defined, before the owner moves to 1 gem = 50 coins, higher hero prices and +50 percent power-up prices. Nothing was edited. Runtime JSON lives twice: `Content/economy/*.json` (source) and `Assets/Resources/Content/economy/*.json` (copy made by `python Tools/content_cli/sync_economy.py`; `content.py validate` checks it). Hand-maintained mirrors exist in Python generators (see section 1).

## 1. Where the rate 20 is written (the exchange rate itself)

| # | Place | Value | Used for | Pinned by |
|---|---|---|---|---|
| 1 | `Content/config/remote_config.json` `economy.coinsPerGem` (+ copy in `Assets/Resources/Content/content_manifest.json`, built into the leaderboard service manifest) | 20 | read into `Models.cs` `EconomyConfig.CoinsPerGem`; the code itself does not use it for pricing (only tests and the doc generator) | `ContentRepositoryTests` (Assert 20), dotnet `EconomyTests` (prints it into doc 27 tables), content tests |
| 2 | `Tools/content_cli/gen_content.py` line ~199 `"coinsPerGem": 20` | 20 | regenerates remote_config.json (overwrites a hand edit) | content tests |
| 3 | `Assets/_Game/Economy/ChestCards.cs` `ChestRolls.CoinsPerGem` const | 20 | chest worth: `WorthMultiplier` = (avg coins / 20 + power-ups x avg gem price + expected card gems) / chest price | `ChestTests`, `ChestCardTests`, `HeroPurchaseRulesTests` (asserts `CoinPrice == GemPrice x ChestRolls.CoinsPerGem` for every tier) |
| 4 | `Assets/_Game/Economy/SubscriptionCatalog.cs` `CoinsPerGem` const | 20 | subscription worth: daily coins / 20 | `SubscriptionTests` |
| 5 | `Assets/_Game/Economy/Bundles.cs` line ~40 literal `Coins / 20.0` (`BundleWorth`, visible-content value) | 20 (literal, not a const) | bundle worth | `BundleTests`, `EconomyContentTests` |
| 6 | `Tools/content_cli/gen_bundles.py` `COINS_PER_GEM = 20`, `worth_gems`, coin rounding `* COINS_PER_GEM` | 20 | GENERATES `bundles.json` (2,000 bundles): coins field is derived from the worth target. Changing the rate means regenerating all 2,000 bundles | `Tests/content/test_bundles.py` |
| 7 | `coin_packs.json` `coins` vs `gemsList` (no constant; the ratio is the data) | 20 to 25 | packs buy coins for gems | `ShopEconomyTests.CoinsPerGemNeverDropAsPacksGrow` (expected 20,20,20,20,22.2,22.7,25.0 hard-coded) |
| 8 | `hero_prices.json` and `powerups.json`: gem price = coin price / 20 by hand | 20 | both prices are independent numbers in the file; the link is only a test | `HeroPurchaseRulesTests` (hero), see 2 for power-ups |
| 9 | Docs: `docs/22`, `docs/27` ("1 gem = 20 coins (fixed, doc 22)"), `docs/26`, `docs/37`, `docs/39`, `docs/05/13/14/15` (older, lose to 22/27), `docs/28`, `docs/50`, `CLAUDE.md` (Key numbers), `Assets/_Game/Economy/NOTES.md`, `Planning/ECONOMY-29-DAY-2026-12-19.md`, `ECONOMY-ANALYSIS-2026-12-19.md` | 20 | text | none (doc 27 numbers come from `dotnet test` `EconomyTests`) |

No code converts coins to gems or gems to coins at runtime except the shop's coin packs (gems -> coins, data driven) and the worth/analysis maths above. Revive, ad, leaderboard and reward paths do not use the rate.

## 2. Hero cards (Shop Heroes section, `HeroPurchase`, `hero_prices.json`)

| Tier | Coins | Gems | Coins per gem | Source |
|---|---|---|---|---|
| Common | 8,000 | 400 | 20 | `Content/economy/hero_prices.json` (read by `HeroPurchase.CoinPrices/GemPrices`) |
| Uncommon | 24,000 | 1,200 | 20 | same |
| Rare | 72,000 | 3,600 | 20 | same |
| Elite (Epic) | 200,000 | 10,000 | 20 | same |
| Legendary | 500,000 | 25,000 | 20 | same |

The gem column is ALSO the gem value of a card in every worth number: `ChestRolls.CardGems` (= `HeroPurchase.GemPrices`), `BundleCards.TierGems` (derived, Common/Uncommon/Rare = 400/1,200/3,600), `ChestRolls.ExpectedCardGems` (Iron 1,280, Gold 7,660), `BundleCards.ExpectedGems` (1,040), and the mirror `CARD_TIERS` in `gen_bundles.py` (hard-coded 400/1200/3600; a content test compares weights, `BundleTests` line ~95 pins `{400,1200,3600}`).
Merge: 3 copies to the next tier (`MergeRules.CopiesNeeded`), NO coin or gem cost. No hero sell or refund exists (duplicates are just copies, `docs/37`, TERMS section 5).
Tests pinning the prices: `EconomyContentTests` (lines ~83-84, both arrays), `HeroPurchaseTests` (~48-57, ~225), `HeroPurchaseRulesTests` (dotnet, rate link), `ChestTests` (CardGems 400/3600/25000 ~85-89), `ChestCardTests`, `BundleCardTests`, `BundleTests`, `CriticalUxLayoutTests.Shop` (card layout with price text length).
Text: `TERMS.md` section 5 table lists all ten prices and the chest/bundle odds; CLAUDE.md "Shop prices"; docs 22, 26, 27, 37.

## 3. Power-ups (`Content/economy/powerups.json`, read by `PowerUpCatalog`)

| Power-up | Coins | Gems | Coins per gem |
|---|---|---|---|
| Wall Stick, Shield, Wide Platforms | 2,000 | 100 | 20 |
| Safety Net, Double Jump, Glide Cape, Slow Time | 3,000 | 150 | 20 |
| Flight, Rocket | 4,000 | 200 | 20 |
| Spring Boots, Coin Doubler, Star Seeker (`implemented: false`, gems 0) | 1,000 / 120 / 800 | 0 | n/a (unused, not sold) |

Both prices are typed separately in the JSON (gem = coin / 20 by convention only). Derived value: mean gem price of the 9 implemented types = 144.44 (`ChestRolls.AveragePowerUpGems`, `SubscriptionCatalog.PowerUpGems`, computed from the catalog, not typed). It feeds chest worth, bundle worth (`BundleWorth` uses each power-up's own gem price) and subscription worth, so a +50 percent price raises the value of every power-up in every chest, bundle and plan.
The same price is charged for in-run buys and the shop (`ProgressService.TryBuyPowerUp`, `ShopScreen`); the leaderboard replay caps bought units (`maxBoughtUnitsPerTypePerRun` 8) but holds no price.
Tests: `PowerUpTests`, `CatalogTests`, `EconomyContentTests`, `EconomyJsonParityTests` (JSON vs built-in catalog `PowerUpCatalog.BuiltIn()`, which ALSO holds a code copy of the prices: check it), `ShopEconomyTests`, `BundleTests`, `ChestTests`, `SubscriptionTests`, `HeroPurchaseTests`.

## 4. Packs (money and gems)

| Item | Now | File | Tests |
|---|---|---|---|
| Coin packs (gems -> coins), 7 | 1,000c/50g, 2,000/100, 5,000/250, 10,000/500 (all 20 c/g); 20,000/900 (22.2), 50,000/2,200 (22.7), 100,000/4,000 (25.0); promo gems = half | `coin_packs.json` (`coins`, `gemsList`, `gemsPromo`) | `ShopEconomyTests` (rates hard-coded, never fall as packs grow, promo <= list), `ShopTests`, `PurchaseLedgerTests`, `EconomyContentTests`, `CriticalUxLayoutTests.Shop` |
| Gem packs (money -> gems), 9 | 50g $0.79 (promo $0.49), 100 $1.49, 200 $2.49, 500 $5.99, 1,000 $10.99, 2,000 $20.99, 5,000 $49.99, 10,000 $89.99, 15,000 $119.99; first-purchase double on 50-1,000 | `gem_packs.json` (also Google Play SKUs `com.jdlabs.fluffyclimbers.gems.pack_N`) | `ShopEconomyTests`, `ShopTests`, `StorePurchaseTests`, `GrantAtomicityTests`, `PurchaseLedgerTests`, `ServicesTests`, `AdminSettingsTests`, `ContentRepositoryTests` |

Dollar anchor in code: one gem about $0.011 (`SubscriptionCatalog` worth text, doc 22). With 1 gem = 50 coins a gem buys 2.5 times more coins, so a gem is worth more while the pack DOLLAR prices stay: gem packs ($) do not need to change for the new rate, but their purchasing power in coins/heroes does (a $119.99 pack of 15,000 gems = 300,000 coins at 20, 750,000 at 50; Legendary 25,000 gems today is 1.67 packs of 15,000). Play Console prices are an owner step; changing a gem COUNT in a pack changes the product's content, not its SKU.

## 5. Chests (`chests.json`, `ChestRolls`)

| Chest | Gems (1 / open 10) | Coins | Power-ups | Hero card odds | Worth now |
|---|---|---|---|---|---|
| Iron | 400 / 4,000 | 800 to 1,200 | 1 | Common 50, Uncommon 30, Rare 20 | x3.7 |
| Gold | 1,500 / 15,000 | 3,000 to 4,200 | 3 | Rare 60, Elite 30, Legendary 10 | x5.5 |

Worth = (avg coins / 20 + count x 144.44 + expected card gems) / price; band `worthMin 2.0` to `worthMax 6.0` in the JSON. Dominated by the hero card (Iron 1,280 of 1,477 gems; Gold 7,660 of about 8,200). At rate 50 the coin part shrinks (Iron 50 coins/gem: 20 gems instead of 50). Pinned by `ChestTests.WorthIsBetween2And6ForEveryChest`, `ChestCardTests` (dotnet), `CharacterRigTests`, `EconomyContentTests`, `CriticalUxLayoutTests.Shop`. Chests are also given by subscription (Iron on Weekly Plus claim 1, Gold on Monthly Premium claims 1 and 16) and by leaderboard prizes, so both inherit the new contents.

## 6. Bundles (`bundles.json`, 2,000 rows; `Bundles.cs`, `BundleCards.cs`, `BundleSchedule.cs`)

- Price 200 to 1,000 gems, step 10; contents: coins (steps of 50, min 500 or none, average 19,384) + 0 to 4 power-up types (1 to 10 units) + ONE hidden hero card (Common 50 / Uncommon 40 / Rare 10, `bundle_cards.json`, expected 1,040 gems).
- Worth 3.0 to 6.0 for every bundle (avg 4.54): `BundleWorth.Multiplier` = (coins / 20 + power-up gem prices + 1,040) / gems paid. Generated by `Tools/content_cli/gen_bundles.py` (constants `COINS_PER_GEM`, `CARD_TIERS`, `PRICE_MIN/MAX`, power-up prices read from powerups.json). A new rate, new hero gem prices or new power-up prices all break every row: regenerate the file (and bump `BundleCatalog.PoolVersion`, now 5, so saves re-draw). The hidden card alone (1,040 gems) is already x5.2 of a 200-gem bundle, so higher hero gem prices push cheap bundles above x6 unless PRICE_MIN/MAX move.
- Daily offer: one per day for 60 minutes, 30/40/50 percent off (`BundleSchedule.PercentOff`, 40/30/30 chance): independent of the rate, but the discount applies to the (new) gem price.
- Tests: `BundleTests` (worth band, TierGems, price range, pool), `BundleCardTests`, `BundleScheduleTests`, `CriticalUxLayoutTests.Bundles`, `NotificationPlannerTests`, `Tests/content/test_bundles.py`, `EconomyContentTests`.

## 7. Subscriptions (`subscriptions.json`, `SubscriptionCatalog`)

| Plan | USD | Days | Instant gems | Daily gems / coins | Power-up | Chests | Worth now |
|---|---|---|---|---|---|---|---|
| Weekly Starter | 1.99 | 7 | 100 | 15 / 600 | claim 4 | none | x3.1 |
| Weekly Plus | 4.99 | 7 | 250 | 20 / 1,000 | every 2nd claim | Iron claim 1 | x3.5 |
| Monthly Standard | 6.99 | 30 | 200 | 15 / 600 | every 5th claim | none | x3.8 |
| Monthly Premium | 14.99 | 30 | 300 | 20 / 1,000 | every 5th claim | Gold claims 1, 16 | x4.6 |

Measure = instant gems + daily gems x days + daily coins x days / 20 + power-ups x 144.44 + chests (worth); value = measure x $0.011 / price; band `WorthMin 3.0`, `WorthMax 6.0`. The rate (const 20), power-up prices and chest contents all enter. Tests: `SubscriptionTests`, `ShopEconomyTests`, `EconomyContentTests`. Play Console prices of the 4 products are an open owner step (`CLAUDE.md`).

## 8. Revive, ads, leaderboard, level and Endless payouts (mostly independent of the rate)

| Item | Value | File / key | Rate link | Tests |
|---|---|---|---|---|
| Revive by gems | 5 first, 10 later (unlimited), ad revives max 3 | `Gameplay/RevivePolicy.cs` `FirstGemCost/LaterGemCost` | none (a pure gem price; at 50 coins/gem a revive is worth 250/500 coins) | `RevivePolicyTests`, `ReplayTests` (service) |
| Level coins | (56 + 48 per star + 4 per combo step) x region factor x setting bonus x 1.5, round 10; pay rate table `RunPayRates` (first clear 100/75/25 by stars, repeat 50, failed 25 etc., 0 under 5 floors, 15 percent 5-10 floors) | `Simulation/CoinPayoutRules.cs` (ClearCoins 56, StarCoins 48, PayoutBoostPercent 150, region factors 100/105/110/115/120), `Economy/RunPayRates.cs`, `Rewards.cs` | none (coins only) | `CoinPayoutMatrixTests`, `FailedRunTests`, `GemCoinEconomyTests`, `GemLevelAndRegionFactorTests`, `EconomyTests`, `StarClearUnlockMatrixTests` |
| Endless / Time Attack coins | floors/2 + 50 per 100 floors, x region factor, setting bonus, 3 full runs a day then x0.5, x1.5 round 10 | `Rewards.cs` (`FloorsPerCoin` 2, `HundredFloorBonus` 50), `ProgressService.cs` | none | `EndlessTests`, `EndlessSettlementTests`, `EconomyTests` |
| Gem levels (5/10/15/20/25) | fixed 1/2/2/3/4 gems on first clear + 2 or 3 collectible gems (value 1) | `GemLevels`, `RewardCalculator.MilestoneGemsOf` | none (gems only, one-off) | `GemLevelAndRegionFactorTests`, `GemCoinEconomyTests`, `SpecialLevelTests` |
| Hero milestone bonus (first clear of levels 5..25, by chosen hero rarity) | coins 50/100/200/300/500 (no region factor), gems 0/1/2/3/5 sure + 50 percent chance of 1 more | `CoinPayoutRules.HeroBonusCoinsByRarity/HeroBonusGemsByRarity/HeroBonusChanceGemByRarity` | none | `HeroPurchaseTests`, `HeroSheetTests`, `CoinPayoutMatrixTests` |
| Ads | "Double the coins" = the run's coins once more; daily free power-up; revive; Remove Ads $2.99 | `ProgressService.AdRewards.cs` (`DoubleCoinsAmount`), docs/33 | none (follows level coins) | `AdFeatureTests`, `EconomyTests` |
| Leaderboard prizes (weekly, ranks 1-10) | Overall: 1 = bundle + Gold chest, 2 = bundle + Iron chest, 3 = Gold chest, 4-10 = Iron chest + 2 power-ups; Levels/Endless: 1 = Gold + 3 power-ups, 2 = Gold, 3 = Iron + 2 power-ups, 4-10 = 3,000 coins + 1 power-up. Entry limits Overall 250k, Levels 100k, Endless 150k crowns, top 3 need 1.5x | `Economy/LeaderboardContract.cs` `PrizeFor` (game shows it, service pays; both must match), `Tools/leaderboard_service/config.default.json`, Firestore `config/leaderboard`, `Tools/leaderboard_service/LeaderboardApi.cs` | indirect: chests and bundles are paid at the NEW contents; 3,000 coins fixed | `Tests/LeaderboardService/ApiTests.cs`, `ReplayTests.cs` |
| Hero cards (heroes) in prizes | none directly (via chest/bundle) | | | |
| Starter / welcome / promo grants | none found in Economy code (a first-purchase DOUBLE exists on gem packs 50-1,000, `ShopCatalog.FirstPurchaseMaxGems`, `FirstPurchaseDoubleActive`) | `gem_packs.json` `firstPurchaseDouble` | none | `ShopEconomyTests.FirstPurchaseFlagIsOnPacks50To1000Only` |

## 9. Rewards (Daily / Weekly / Main; `RewardTables.cs`, `RegionGoals.cs`, `rewards.json`, `region_goals.json`, ids `d2_ dp2_ w2_ g2_`)

| Track | Coins | Gems | Other | Notes | Tests |
|---|---|---|---|---|---|
| Daily (30 tasks = 500 points) | 8,000 (`DailyTotalCoins`) | 80 | 1 ad power-up | gifts at 100/200/300/400/500 points: 500c; 1,000c; 1,500c + 10g; 2,000c + 20g; 3,000c + 50g | `RewardTablesTests`, `RewardsTests`, `EconomyContentTests` |
| Weekly (40 tasks) | 40,000 | 200 | 5 power-ups, 5 random Common hero cards | | same |
| Main goals per region (75 goals) | 50,000 region 1; 52,500 regions 2-5 (region factor via `CoinPayoutRules.RegionFactorPercentOf`, rounded to 10) | 500 | 15 power-ups, 10 cards of the region Common hero | amounts typed in `region_goals.json` as region-1 amounts | `RegionGoalTests`, `GemLevelAndRegionFactorTests`, `RewardsTests`, `AuditGapTests`, `ActiveHeroesTests`, `RegionHeroTests`, `TimedGoalsEditTests`, `AdminSettingsTests` |

Daily, Weekly and Main totals are literal constants (`DailyTotalCoins/Gems`, `WeeklyTotal*`) checked against the sum of the rows (`RewardsTests`, `rewards.json` must equal `RewardCatalog.BuiltIn()`). If hero or power-up prices rise, the free power-ups and Common cards in these tracks gain value automatically (they are counts, not prices) but earning pace vs. prices (days to a hero) shifts: see `Planning/ECONOMY-29-DAY-2026-12-19.md`. If rewards are re-scaled, the rows AND the constants AND `docs/27/39` change together.

## 10. What must change

(a) Rate 20 -> 50
- Edit: `remote_config.json` + `gen_content.py` (coinsPerGem), `ChestRolls.CoinsPerGem`, `SubscriptionCatalog.CoinsPerGem`, the literal in `Bundles.cs` (make it use one constant), `gen_bundles.py COINS_PER_GEM`, `coin_packs.json` (coins per gem now 50: 1,000 coins would cost 20 gems; repack or reprice), every gem price that was "coins / 20" (hero_prices.json gems, powerups.json gems), bundles.json regenerated (2,000 rows), `BundleCatalog.PoolVersion` bump.
- Tests to update: `ContentRepositoryTests`, `ShopEconomyTests.CoinsPerGemNeverDropAsPacksGrow` (hard-coded rates), `HeroPurchaseRulesTests`, `ChestTests`, `ChestCardTests`, `SubscriptionTests`, `BundleTests`, `EconomyContentTests`, `Tests/content/test_bundles.py`, `test_economy_tables.py`, `test_content.py`, dotnet `EconomyTests` (regenerates doc 27).
- Worth effect: coins shrink inside every worth number (chests, bundles, subscriptions), so the band checks (2 to 6, 3 to 6) may fail; the coin part of a bundle (average 19,384 coins = 969 gems now, 388 gems at 50) must be re-rolled or contents rescaled.
- Docs: 22, 27, 26, 37, 39, 28, CLAUDE.md, `Economy/NOTES.md`, `TERMS.md` (section 5 table, text "coins or gems" prices).

(b) Hero prices up
- `hero_prices.json` coins and gems (gem = coin / 50 if parity is kept). Gem values feed `CardGems`, `BundleCards.TierGems`, `gen_bundles.py CARD_TIERS` (mirror), `ExpectedCardGems`, so chests, bundles (all 2,000) and subscriptions with chests change worth. Check Iron/Gold worth (card is 87 to 93 percent of it), `bundles` band (card alone vs price 200 to 1,000), `HeroPurchaseTests`, `EconomyContentTests`, `ChestTests`, `BundleTests` (pins `{400,1200,3600}`), `BundleCardTests`, `TERMS.md`, store text, "1 in N" odds popup, leaderboard-prize Gold/Iron value.

(c) Power-ups +50 percent
- `powerups.json` (and `PowerUpCatalog.BuiltIn()` code copy, `EconomyJsonParityTests`): coins 3,000 / 4,500 / 6,000, gems follow the chosen rate. The mean gem price (144.44) moves, so chest, bundle (regenerate), subscription worth move. Free power-ups in rewards, chests, ad rewards, prizes become worth more without any change.

Money-priced content: gem packs ($) can stay as they are, but their buying power in coins and in hero prices moves (section 4); subscriptions' dollar price vs worth changes through the rate and power-up price; Play Console prices, store texts, `POLICY.md` (does not list prices, only product kinds) need no edit; `TERMS.md` section 5 does. Leaderboard service needs a redeploy only if `PrizeFor` changes (rules version); price tables are not in the service.
