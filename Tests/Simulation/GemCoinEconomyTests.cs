using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;
using Xunit;
using Xunit.Abstractions;

namespace FluffyClimbers.Simulation.Tests
{
    /// <summary>
    /// Economy review 2026-11-13 (owner), levels: NO gem pickups on the rows (every gem spot share is 0), gems only as collectible pickups (levels 5/10/15/20: 2 gems with a seeded 50 percent chance, level 25: 4; Bug List 4 item 9, 2026-11-16),
    /// campaign coin payout 56 + 48 per star + 4 per combo step (times the region factor), replays of a 3-star level pay 25 percent, and the coin income of a perfect player.
    /// Category: Economy.
    /// </summary>
    public class GemCoinEconomyTests
    {
        const int Regions = 5;
        // Region coin factor (owner Final Change 1, 2026-11-22): region 1 = 1.00, regions 2 to 5 = 1.05 (CoinPayoutRules.RegionFactorPercentOf; 6 to 15 = 1.10, 16 to 25 = 1.15, 26 to 30 = 1.20).
        static readonly double[] RegionFactor = { 1.0, 1.05, 1.05, 1.05, 1.05 };

        readonly ITestOutputHelper output;
        public GemCoinEconomyTests(ITestOutputHelper output) { this.output = output; }

        static double D(Fx f) { return f.Raw / 65536.0; }

        /// <summary>The gem pickups the real LevelBuilder places in the 25 levels of a region at the given gem spot share (0 = the shipped setting).</summary>
        static int PlacedGemPickups(int region, int permille)
        {
            string root = ContentLoader.FindRoot();
            SimConfig cfg = new SimConfig();
            cfg.GemSpotPermille = permille;
            int count = 0;
            foreach (LoadedLevel ll in ContentLoader.LoadRegions(root, region, region))
                foreach (Pickup p in LevelBuilder.Build(cfg, ll.Spec).Pickups)
                    if (p.Kind == PickupKind.Gem) count++;
            return count;
        }

        /// <summary>The gems the level JSON pays on the first clear, per level index (0 where it pays none).</summary>
        static int[] JsonGemsPerLevel(int region)
        {
            string root = ContentLoader.FindRoot();
            string file = Directory.GetFiles(Path.Combine(root, "Content", "levels"), "region_" + region.ToString("D3") + "_*_levels.json")[0];
            int[] gems = new int[26];
            using (JsonDocument doc = JsonDocument.Parse(File.ReadAllText(file)))
                foreach (JsonElement lv in doc.RootElement.EnumerateArray())
                {
                    JsonElement g, v;
                    if (!lv.GetProperty("rewards").TryGetProperty("gems", out g)) continue;
                    gems[lv.GetProperty("index").GetInt32()] = g.TryGetProperty("firstClearGuaranteed", out v) ? v.GetInt32() : 0;
                }
            return gems;
        }

        // ---------------------------------------------------------------- gems

        [Fact]
        [Trait("Category", "Economy")]
        public void NoGemSpotShareAnywhereAndOnlyTheCollectibleGemsArePlaced()
        {
            Assert.Equal(5, SimConfig.DifficultyGemPermille.Length);
            foreach (int share in SimConfig.DifficultyGemPermille) Assert.Equal(0, share);
            Assert.Equal(0, new SimConfig().GemSpotPermille);
            for (int g = 1; g <= Regions; g++)
            {
                int want = 0;
                foreach (LoadedLevel ll in ContentLoader.LoadRegions(ContentLoader.FindRoot(), g, g)) want += GemLevels.GemsInLevel(ll.Spec.LevelIndex, ll.Spec.Seed);
                Assert.Equal(want, PlacedGemPickups(g, SimConfig.DifficultyGemPermille[4]));
            }
        }

        [Fact]
        [Trait("Category", "Economy")]
        public void RarityTiersAndValuesAreUnchanged()
        {
            Assert.Equal(new[] { 1, 2, 5, 10 }, new SimConfig().GemValues);
            Assert.Equal(new[] { 70, 22, 7, 1 }, new SimConfig().GemRarityPercent);
            SimConfig cfg = new SimConfig();
            const int N = 100000;
            int[] tier = new int[4];
            for (int i = 0; i < N; i++) tier[LevelBuilder.GemTierAt(cfg, i)]++;
            double[] want = { 70, 22, 7, 1 }, tol = { 0.5, 0.5, 0.3, 0.2 };
            for (int t = 0; t < 4; t++) Assert.InRange(tier[t] * 100.0 / N, want[t] - tol[t], want[t] + tol[t]);
        }

        [Fact]
        [Trait("Category", "Economy")]
        public void CollectibleGemsAreSeededTwoOrThreeOnLevels5To25AndFixedGemsAre1_2_2_3_4()
        {
            int rolls = 0;
            for (int g = 1; g <= Regions; g++)
            {
                int[] json = JsonGemsPerLevel(g);
                foreach (LoadedLevel ll in ContentLoader.LoadRegions(ContentLoader.FindRoot(), g, g))
                {
                    int idx = ll.Spec.LevelIndex;
                    Assert.Equal(0, json[idx]);   // no fixed gem reward in the level JSON any more
                    int n = GemLevels.GemsInLevel(idx, ll.Spec.Seed);
                    Assert.Equal(n, GemLevels.GemsInLevel(idx, ll.Spec.Seed));   // deterministic
                    if (idx % 5 == 0) { Assert.True(n == 0 || n == 2 || n == 3, ll.Id); rolls++; }
                    else Assert.Equal(0, n);
                    // the builder places exactly that many gem pickups (value 1 each)
                    LevelData d = LevelBuilder.Build(new SimConfig(), ll.Spec);
                    int placed = 0;
                    foreach (Pickup p in d.Pickups)
                    {
                        if (p.Kind != PickupKind.Gem) continue;
                        placed++;
                        Assert.Equal(0, p.Tag);
                    }
                    Assert.Equal(n, placed);
                }
            }
            Assert.Equal(25, rolls);
            // The roll is a fair coin over many seeds (the 20 shipped rolls are too few to measure).
            int many = 0;
            int twos = 0, threes = 0;
            for (int seed = 1; seed <= 4000; seed++)
            {
                int c = GemLevels.GemsInLevel(5, seed * 7919);
                if (c > 0) many++;
                if (c == 2) twos++;
                if (c == 3) threes++;
                Assert.True(c == 0 || c == 2 || c == 3);
            }
            Assert.InRange(many, 1800, 2200);
            Assert.InRange(twos, 800, 1200);
            Assert.InRange(threes, 800, 1200);
            Assert.Equal(new[] { 0, 1, 2, 2, 3, 4, 0 }, new[] { GemLevels.FixedFirstClearGems(1), GemLevels.FixedFirstClearGems(5), GemLevels.FixedFirstClearGems(10), GemLevels.FixedFirstClearGems(15), GemLevels.FixedFirstClearGems(20), GemLevels.FixedFirstClearGems(25), GemLevels.FixedFirstClearGems(30) });
            int tops = 0;
            for (int seed = 1; seed <= 1000; seed++) if (GemLevels.GemsInLevel(25, seed * 104729) > 0) tops++;
            Assert.InRange(tops, 400, 600);   // level 25 is a 50 percent roll too, not always 4
            Assert.Equal(0, GemLevels.GemsInLevel(8, 1));
            Assert.Equal(0, GemLevels.GemsInLevel(0, 1));
        }

        [Fact]
        [Trait("Category", "Economy")]
        public void GemsNeverSitOnTopOfAStarOrEachOther()
        {
            for (int region = 1; region <= 5; region++) GemsNeverSitOnTopOfAStarOrEachOtherIn(region);
        }

        private static void GemsNeverSitOnTopOfAStarOrEachOtherIn(int region)
        {
            // Regression for the Q16.16 overflow in the pickup distance test: far pairs (more than 181 u apart) were reported as touching.
            SimConfig cfg = new SimConfig();
            cfg.GemSpotPermille = 32;   // not shipped (0 since 2026-11-13); the separation code must still hold if gems ever come back
            string root = ContentLoader.FindRoot();
            Assert.NotNull(root);
            foreach (LoadedLevel ll in ContentLoader.LoadRegions(root, region, region))
            {
                Pickup[] ps = LevelBuilder.Build(cfg, ll.Spec).Pickups;
                for (int i = 0; i < ps.Length; i++)
                    for (int j = i + 1; j < ps.Length; j++)
                    {
                        if (ps[i].Kind == PickupKind.Coin || ps[j].Kind == PickupKind.Coin) continue;
                        double dx = D(ps[i].X) - D(ps[j].X), dy = D(ps[i].Y) - D(ps[j].Y);
                        Assert.True(Math.Sqrt(dx * dx + dy * dy) >= 1.0, ll.Id + ": pickups " + i + " and " + j + " overlap");
                    }
            }
        }

        // ---------------------------------------------------------------- point 6: coins

        [Fact]
        [Trait("Category", "Economy")]
        public void ClearPayoutIs56Plus48PerStarBeforeComboAndFactor()
        {
            Assert.Equal(56, CoinPayoutRules.BaseCoins(0));
            Assert.Equal(104, CoinPayoutRules.BaseCoins(1));
            Assert.Equal(152, CoinPayoutRules.BaseCoins(2));
            Assert.Equal(200, CoinPayoutRules.BaseCoins(3));
            Assert.Equal(4, CoinPayoutRules.ComboStepCoins);
            Assert.Equal(new SimConfig().ComboLandingCoins, CoinPayoutRules.SimComboStepCoins);   // the sim still counts 5 per combo step (Endless pays them unchanged)
            Assert.Equal(8, CoinPayoutRules.ComboCoins(10));
            Assert.Equal(0, CoinPayoutRules.ComboCoins(0));
        }

        [Theory]
        [Trait("Category", "Economy")]
        [InlineData(1, 1.00)]
        [InlineData(2, 1.05)]
        [InlineData(3, 1.05)]
        [InlineData(4, 1.05)]
        [InlineData(5, 1.05)]
        [InlineData(6, 1.10)]
        [InlineData(15, 1.10)]
        [InlineData(16, 1.15)]
        [InlineData(25, 1.15)]
        [InlineData(26, 1.20)]
        [InlineData(30, 1.20)]
        public void PayoutFormulaForZeroToThreeStarsAndComboInEveryRegion(int region, double factor)
        {
            Assert.Equal(CoinPayoutRules.RegionFactor(region), factor);   // the ONE table: 30 regions
            Assert.Equal((int)Math.Round(factor * 100), CoinPayoutRules.RegionFactorPercentOf(region));
            Assert.Equal(CoinPayoutRules.RegionFactorPercentOf(region), CoinPayoutRules.RegionFactorPercent[region - 1]);
            if (region <= Regions) Assert.Equal(RegionFactor[region - 1], factor);
            for (int stars = 0; stars <= 3; stars++)
                foreach (int comboSteps in new[] { 0, 1, 7, 40 })
                {
                    int simCoins = comboSteps * CoinPayoutRules.SimComboStepCoins;
                    int combo = comboSteps * CoinPayoutRules.ComboStepCoins;
                    long gross = (long)Math.Round((56 + 48 * stars) * factor, MidpointRounding.AwayFromZero) + (long)Math.Round(combo * factor, MidpointRounding.AwayFromZero);
                    Assert.Equal(gross, CoinPayoutRules.Gross(stars, simCoins, factor));
                    int expected = (int)(Math.Round(gross * 2.25m / 10m, MidpointRounding.AwayFromZero) * 10m);   // x2.25 (50 percent more, then the owner x1.5 of 2026-12-19), nearest 10, half up
                    Assert.Equal(expected, CoinPayoutRules.Payout(stars, simCoins, factor, false));
                }
        }

        [Fact]
        [Trait("Category", "Economy")]
        public void PayoutMatchesTheOwnerSpotValues()
        {
            // owner 2026-12-19 (all coin rewards x1.5 on top of Final Bugs 3): region 1 pays 130 / 230 / 340 / 450 for 0 to 3 stars
            Assert.Equal(130, CoinPayoutRules.Payout(0, 0, 1.0, false));
            Assert.Equal(230, CoinPayoutRules.Payout(1, 0, 1.0, false));
            Assert.Equal(340, CoinPayoutRules.Payout(2, 0, 1.0, false));
            Assert.Equal(450, CoinPayoutRules.Payout(3, 0, 1.0, false));
            Assert.Equal(560, CoinPayoutRules.Payout(3, 60, 1.0, false));   // 12 combo steps = 48 level coins: 248 x 2.25 = 558
            Assert.Equal(470, CoinPayoutRules.Payout(3, 0, 1.05, false));   // regions 2 to 5: 210 x 2.25 = 472.5
            Assert.Equal(540, CoinPayoutRules.Payout(3, 0, 1.20, false));   // regions 26 to 30
        }

        [Fact]
        [Trait("Category", "Economy")]
        public void BoostAndRoundingAreHalfUpToTheNearestTen()
        {
            Assert.Equal(225, CoinPayoutRules.PayoutBoostPercent);
            Assert.Equal(0, CoinPayoutRules.Boost(0));
            Assert.Equal(0, CoinPayoutRules.Boost(-9));
            Assert.Equal(0, CoinPayoutRules.Boost(2));    // 4.5
            Assert.Equal(10, CoinPayoutRules.Boost(3));   // 6.75
            Assert.Equal(20, CoinPayoutRules.Boost(7));   // 15.75
            Assert.Equal(110, CoinPayoutRules.Boost(50));  // 112.5 -> 110
            Assert.Equal(int.MaxValue, CoinPayoutRules.Boost(long.MaxValue));
            Assert.Equal(80, CoinPayoutRules.RoundToTen(75));
            Assert.Equal(70, CoinPayoutRules.RoundToTen(74));
            Assert.Equal(0, CoinPayoutRules.RoundToTen(4));
            Assert.Equal(110, CoinPayoutRules.ReplayCut(450));
        }

        [Fact]
        [Trait("Category", "Economy")]
        public void ReplayPaysAQuarterOfTheRaisedPayoutOnlyOnceTheLevelHasThreeStars()
        {
            Assert.False(CoinPayoutRules.IsReducedReplay(0));
            Assert.False(CoinPayoutRules.IsReducedReplay(1));
            Assert.False(CoinPayoutRules.IsReducedReplay(2));
            Assert.True(CoinPayoutRules.IsReducedReplay(3));
            Assert.Equal(25, CoinPayoutRules.ReplayPercent);
            for (int stars = 0; stars <= 3; stars++)
                for (int mode = 0; mode < 5; mode++)
                {
                    int full = CoinPayoutRules.Payout(stars, 20, 1.0, false, mode), reduced = CoinPayoutRules.Payout(stars, 20, 1.0, true, mode);
                    Assert.Equal((int)(Math.Round(full * 0.25m / 10m, MidpointRounding.AwayFromZero) * 10m), reduced);
                    Assert.Equal(0, full % 10);
                    Assert.Equal(0, reduced % 10);
                }
            Assert.Equal(110, CoinPayoutRules.Payout(3, 0, 1.0, true));   // 450 / 4 = 112.5
            Assert.Equal(60, CoinPayoutRules.Payout(1, 0, 1.0, true));   // 230 / 4 = 57.5
        }

        [Fact]
        [Trait("Category", "Economy")]
        public void TheRaiseAndTheReplayCutComeAfterTheRegionFactorAndTheSettingBonus()
        {
            // level coins = (base + combo) x region factor, x (1 + setting bonus 0/5/10/15/25 percent) half up, x 2.25 to the nearest 10; the replay is 25 percent of that, nearest 10.
            // Economy/Rewards.cs calls the same function (RewardResult.PayoutCoins + SettingBonusCoins); the hero milestone coins get neither.
            int[] threeStars = { 450, 470, 500, 520, 560 };      // 200, 210, 220, 230, 250
            int[] oneStar = { 230, 250, 260, 270, 290 };         // 104, 109, 114, 120, 130
            int[] reducedReplay = { 110, 120, 130, 130, 140 };       // a quarter of the three star row
            for (int mode = 0; mode < 5; mode++)
            {
                Assert.Equal(threeStars[mode], CoinPayoutRules.Payout(3, 0, 1.0, false, mode));
                Assert.Equal(oneStar[mode], CoinPayoutRules.Payout(1, 0, 1.0, false, mode));
                Assert.Equal(reducedReplay[mode], CoinPayoutRules.Payout(3, 0, 1.0, true, mode));
            }
            Assert.Equal(270, CoinPayoutRules.Payout(1, 0, 1.05, false, 2));   // region 3: 109, Normal 120, x 2.25 = 270
            Assert.Equal(650, CoinPayoutRules.Payout(3, 40, 1.0, false, 4));   // 232, Insane 290, x 2.25 = 652.5 -> 650
        }

        [Fact]
        [Trait("Category", "Economy")]
        public void PerfectPlayerEarnsAbout11250CoinsPerRegion()
        {
            string root = ContentLoader.FindRoot();
            SimConfig cfg = new SimConfig();
            for (int g = 1; g <= Regions; g++)
            {
                double factor = RegionFactor[g - 1];
                long total = 0, noCombo = 0; int levels = 0;
                foreach (LoadedLevel ll in ContentLoader.LoadRegions(root, g, g))
                {
                    LevelData data = LevelBuilder.Build(cfg, ll.Spec);
                    Sim sim = new Sim(cfg, data, ll.Spec);
                    BotResult br = new LevelBot(sim, ll.Spec, data, 20000 * Math.Max(1, ll.Spec.RowsFor() / 60)).Solve();
                    total += CoinPayoutRules.Payout(3, br.Solved ? br.Coins : 0, factor, false);   // a perfect player: 3 stars every level, the bot's combo line
                    noCombo += CoinPayoutRules.Payout(3, 0, factor, false);
                    levels++;
                }
                double normalised = total / factor;
                output.WriteLine("region " + g + ": " + levels + " levels, " + total + " coins (" + noCombo + " without combo), " + normalised.ToString("F0") + " at factor 1.00");
                Assert.Equal(25, levels);
                Assert.InRange(normalised, 11250 * 0.9, 11250 * 1.1);   // 25 levels x about 450 coins (x2.25 since 2026-12-19)
            }
        }

        // ---------------------------------------------------------------- hero milestone bonus (owner 2026-11-13)

        [Fact]
        [Trait("Category", "Economy")]
        public void HeroMilestoneBonusTableAndTheSeededExtraGem()
        {
            Assert.Equal(new[] { 75, 150, 300, 450, 750 }, CoinPayoutRules.HeroBonusCoinsByRarity);
            Assert.Equal(new[] { 0, 1, 2, 3, 5 }, CoinPayoutRules.HeroBonusGemsByRarity);
            for (int r = 0; r <= 4; r++) Assert.Equal(CoinPayoutRules.HeroBonusCoinsByRarity[r], CoinPayoutRules.HeroBonusCoins(r));
            // Common never rolls an extra gem: always 0
            for (int seed = 1; seed < 500; seed++) Assert.Equal(0, CoinPayoutRules.HeroBonusGems(0, seed, "momo"));
            // the others pay the sure gems, or one more; the roll is deterministic and hits about half the time
            for (int r = 1; r <= 4; r++)
            {
                int hits = 0;
                const int N = 2000;
                for (int seed = 1; seed <= N; seed++)
                {
                    int g = CoinPayoutRules.HeroBonusGems(r, seed * 7919, "hero_r" + r);
                    Assert.True(g == CoinPayoutRules.HeroBonusGemsByRarity[r] || g == CoinPayoutRules.HeroBonusGemsByRarity[r] + 1, "rarity " + r + " paid " + g);
                    Assert.Equal(g, CoinPayoutRules.HeroBonusGems(r, seed * 7919, "hero_r" + r));
                    if (g > CoinPayoutRules.HeroBonusGemsByRarity[r]) hits++;
                }
                Assert.InRange(hits * 100.0 / N, 45, 55);
            }
            // out of range rarities clamp; the hash is fixed
            Assert.Equal(CoinPayoutRules.HeroBonusCoins(4), CoinPayoutRules.HeroBonusCoins(9));
            Assert.Equal(CoinPayoutRules.HeroBonusCoins(0), CoinPayoutRules.HeroBonusCoins(-3));
            Assert.NotEqual(CoinPayoutRules.StableHash("momo"), CoinPayoutRules.StableHash("monk"));
            Assert.Equal(CoinPayoutRules.StableHash("momo"), CoinPayoutRules.StableHash("momo"));
        }
    }
}
