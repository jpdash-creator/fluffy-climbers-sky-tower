using System;
using System.Collections.Generic;
using System.Linq;
using FluffyClimbers.Economy;
using FluffyClimbers.Simulation;
using Xunit;

namespace FluffyClimbers.Simulation.Tests
{
    /// <summary>The pure rules of the Shop hero cards (Bug List 4 E2): the one price table, the pick among open-region heroes of the right rarity, repeatable rolls, the tier info lines.</summary>
    public class HeroPurchaseRulesTests
    {
        static CharacterSpec Base(string id, int region) { return new CharacterSpec { Id = id, Name = id, Rarity = CharacterRarity.Common, Region = region }; }
        static CharacterSpec Tier(string id, string line, CharacterRarity r) { return new CharacterSpec { Id = id, Name = id, Rarity = r, Line = line, IsMergeTier = true }; }

        [Fact]
        public void PriceTablesAreInCoinsAndInGemsAtTwentyToOne()
        {
            // owner Final Bugs 3 (2026-11-28): a card is sold for coins or for gems, the player chooses; gems = coins / 50
            Assert.Equal(new[] { 20000, 60000, 180000, 400000, 1000000 }, HeroPurchase.Tiers.Select(HeroPurchase.CoinPrice).ToArray());
            Assert.Equal(new[] { 400, 1200, 3600, 10000, 25000 }, HeroPurchase.Tiers.Select(HeroPurchase.GemPrice).ToArray());
            foreach (CharacterRarity r in HeroPurchase.Tiers) if (r != CharacterRarity.Epic && r != CharacterRarity.Legendary) Assert.Equal(HeroPurchase.CoinPrice(r), HeroPurchase.GemPrice(r) * ChestRolls.CoinsPerGem);   // owner 2026-12-19: Elite and Legendary coins are x2, not x2.5 (no parity)
            Assert.Equal(new[] { 400, 1200, 3600, 10000, 25000 }, HeroPurchase.Tiers.Select(r => ChestRolls.CardGems(r)).ToArray());   // card gem value = shop gem price (worth numbers unchanged)
            Assert.Equal(0, HeroPurchase.CoinPrice((CharacterRarity)99));
            Assert.Equal(0, HeroPurchase.GemPrice((CharacterRarity)99));
            Assert.Equal(new[] { "Common", "Uncommon", "Rare", "Elite", "Legendary" }, HeroPurchase.Tiers.Select(HeroPurchase.RarityName).ToArray());
        }

        [Fact]
        public void PickIsOfTheRightRarityFromOpenRegionsOnly()
        {
            var all = new List<CharacterSpec>
            {
                Base("b1", 1), Base("b2", 2), Base("b3", 3),
                Tier("r1", "b1", CharacterRarity.Rare), Tier("r2", "b2", CharacterRarity.Rare), Tier("r3", "b3", CharacterRarity.Rare),
                Tier("u2", "b2", CharacterRarity.Uncommon),
            };
            Func<int, bool> only2 = region => region == 2;
            var seen = new HashSet<string>();
            for (ulong roll = 0; roll < 200; roll++)
            {
                CharacterSpec c = HeroPurchase.Pick(CharacterRarity.Rare, all, only2, roll);
                Assert.Equal(CharacterRarity.Rare, c.Rarity);
                seen.Add(c.Id);
            }
            Assert.True(seen.SetEquals(new[] { "r1", "r2" }));
            Assert.Null(HeroPurchase.Pick(CharacterRarity.Legendary, all, only2, 1));
            Assert.Null(HeroPurchase.Pick(CharacterRarity.Epic, all, only2, 1));
        }

        [Fact]
        public void ACommonCardIsTheBaseHeroOfAnOpenRegion()
        {
            var all = new List<CharacterSpec> { Base("b1", 1), Base("b2", 2), Base("b3", 3), Tier("u2", "b2", CharacterRarity.Uncommon) };
            var seen = new HashSet<string>();
            for (ulong roll = 0; roll < 200; roll++) seen.Add(HeroPurchase.Pick(CharacterRarity.Common, all, region => region == 2, roll).Id);
            Assert.True(seen.SetEquals(new[] { "b1", "b2" }));   // region 1 always, region 2 open, region 3 closed, a merge tier is never a Common card
            Assert.Equal("b1", HeroPurchase.Pick(CharacterRarity.Common, all, region => false, 99).Id);
        }

        [Fact]
        public void RollIsRepeatableAndVaries()
        {
            Assert.Equal(HeroPurchase.Roll(9, 2, CharacterRarity.Rare), HeroPurchase.Roll(9, 2, CharacterRarity.Rare));
            Assert.NotEqual(HeroPurchase.Roll(9, 2, CharacterRarity.Rare), HeroPurchase.Roll(9, 3, CharacterRarity.Rare));
            Assert.NotEqual(HeroPurchase.Roll(9, 2, CharacterRarity.Rare), HeroPurchase.Roll(10, 2, CharacterRarity.Rare));
            Assert.NotEqual(HeroPurchase.Roll(9, 2, CharacterRarity.Rare), HeroPurchase.Roll(9, 2, CharacterRarity.Legendary));
        }

        [Fact]
        public void RegionOneHasOnlyMomosLineAtEveryTierWhileNothingElseIsOpen()
        {
            // owner 2026-11-09: only the five active lines exist; Region 1 is Momo's line at every tier (closed regions never count, inactive heroes never exist)
            foreach (CharacterRarity r in HeroPurchase.Tiers)
                Assert.Equal(new[] { "momo" }, ChestRolls.Pool(r, CharacterDefs.All, region => region <= 1).Select(c => c.LineId).OrderBy(x => x, System.StringComparer.Ordinal).ToArray());
        }

        [Fact]
        public void InfoLinesReadTheTierRules()
        {
            foreach (CharacterRarity r in HeroPurchase.Tiers.Where(t => t != CharacterRarity.Common))
            {
                TierRule rule = TierRules.RuleFor(r);
                List<string> lines = HeroPurchase.InfoLines(r);
                Assert.Equal(3, lines.Count);
                if (rule.PowerCount == 0) Assert.Contains("No hero power", lines[0]);   // owner Final Change 2: Uncommon has no power, Rare and Elite one, Legendary two
                else { Assert.Contains(rule.PowerCount.ToString(), lines[0]); Assert.Contains("free once per run", lines[0]); }
                Assert.Contains(TierRules.JumpBandText(r), lines[1]);
                Assert.Contains("Milestone bonus +" + CoinPayoutRules.HeroBonusCoins((int)r) + " coins", lines[2]);   // owner 2026-11-13: the rarity bonus on levels 5/10/15/20/25 replaced the run-bonus range
            }
            Assert.Equal(2, HeroPurchase.InfoLines(CharacterRarity.Common).Count);   // Common has no tier rule: two short lines
            Assert.Empty(HeroPurchase.InfoLines((CharacterRarity)99));
        }
    }
}
