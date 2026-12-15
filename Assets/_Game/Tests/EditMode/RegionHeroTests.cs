using System.Collections.Generic;
using System.Linq;
using FluffyClimbers.Content;
using FluffyClimbers.Economy;
using FluffyClimbers.Gameplay;
using FluffyClimbers.Simulation;
using NUnit.Framework;

namespace FluffyClimbers.Tests
{
    /// <summary>
    /// One row per region for the hero-line contract (generic test kit piece: copy the class, replace the table).
    /// Each region has ONE ACTIVE hero line at five rarity tiers (Common to Legendary, owner Bug List 6, 2026-11-09); the other Common lines of
    /// the region and their tiers are INACTIVE ALWAYS (physics rows stay as data in HeroTable, art in Art/_inactive_heroes). The hooks are the
    /// <see cref="RegionHeroRow"/> fields: the line id, the display name, the inactive line ids, the Common spec, and the few per-region quirks
    /// (reveal pop-up, art canvas, body part name, depth of the tier-row check, goals test). Replaces Region1HeroTests to Region5HeroTests.
    /// </summary>
    public sealed class RegionHeroRow
    {
        public int Region;
        public string Line;
        public string Name;
        public string[] Inactive;
        public CharacterSpec Common;
        /// <summary>Region 1 hero Momo is always visible, the others keep the one-time "New hero joins you" reveal.</summary>
        public bool NeedsReveal = true;
        /// <summary>Rig canvas size the art must have; 0 = width only (1365) is checked.</summary>
        public float CanvasH;
        /// <summary>Part every hero of the line must have besides the head (Momo keeps his nine original parts: torso).</summary>
        public string BodyPart = "body";
        /// <summary>Region 1 only: also check the run bonus, the shown stats and that the parts assemble.</summary>
        public bool DeepChecks;
        /// <summary>Regions 2 to 5: the coin find of the Common carries over to every tier.</summary>
        public bool CoinFindKept = true;
        /// <summary>Regions 2 to 5: claiming every goal of the region pays cards of its Common hero only and draws need the region open.</summary>
        public bool RegionGated = true;

        public string[] AllIds { get { return RegionHeroTests.Suffix.Select(s => Line + s).ToArray(); } }
        public override string ToString() { return "Region" + Region + "_" + Line; }
    }

    public class RegionHeroTests
    {
        internal static readonly string[] Suffix = { "", "_u", "_r", "_e", "_l" };
        static readonly CharacterRarity[] Ladder = { CharacterRarity.Common, CharacterRarity.Uncommon, CharacterRarity.Rare, CharacterRarity.Epic, CharacterRarity.Legendary };

        public static IEnumerable<RegionHeroRow> Rows()
        {
            yield return new RegionHeroRow { Region = 1, Line = "momo", Name = "Momo", Inactive = new[] { "bumble", "ribbi", "dandy", "pip" }, Common = CharacterDefs.Momo, NeedsReveal = false, CanvasH = 1649f, BodyPart = "torso", DeepChecks = true, CoinFindKept = false, RegionGated = false };
            yield return new RegionHeroRow { Region = 2, Line = "forestgirl", Name = "Capi", Inactive = new[] { "nib", "spike", "moss", "fenn" }, Common = CharacterDefs.ForestGirl };
            yield return new RegionHeroRow { Region = 3, Line = "beachotter", Name = "Otto", Inactive = new[] { "pinch", "shelly", "bloop", "coco" }, Common = CharacterDefs.BeachOtter };
            yield return new RegionHeroRow { Region = 4, Line = "candygirl", Name = "Bonbon", Inactive = new[] { "gummi", "choco", "marsh", "cookie" }, Common = CharacterDefs.CandyGirl };
            yield return new RegionHeroRow { Region = 5, Line = "monk", Name = "Bao", Inactive = new[] { "sprout", "tora", "rusu", "ryu" }, Common = CharacterDefs.Monk };
        }

        static IEnumerable<RegionHeroRow> GatedRows() { return Rows().Where(r => r.RegionGated); }

        internal static ulong Mix(ref ulong s)
        {
            unchecked
            {
                s += 0x9E3779B97F4A7C15UL;
                ulong z = s;
                z = (z ^ (z >> 30)) * 0xBF58476D1CE4E5B9UL;
                z = (z ^ (z >> 27)) * 0x94D049BB133111EBUL;
                return z ^ (z >> 31);
            }
        }

        [TestCaseSource(nameof(Rows))]
        public void AllFiveHeroesExistWithTheRightRarityLineAndRegion(RegionHeroRow r)
        {
            for (int i = 0; i < 5; i++)
            {
                string id = r.Line + Suffix[i];
                CharacterSpec c = CharacterDefs.Get(id);
                Assert.IsNotNull(c, id);
                Assert.AreEqual(Ladder[i], c.Rarity, id);
                Assert.AreEqual(r.Line, c.LineId, id);
                Assert.AreEqual(r.Region, BundleCards.RegionOf(c, CharacterDefs.All), id + " belongs to Region " + r.Region);
                Assert.AreEqual(CharacterDefs.PowerCount[i], c.Powers.Length, id + " power count follows the tier");
                Assert.IsNull(c.Stats.ValidateTier(), id);
            }
            Assert.AreEqual(r.Name, CharacterDefs.Get(r.Line).Name);
            Assert.IsTrue(r.Common.RegionStarter, r.Line);
            Assert.AreEqual(r.NeedsReveal, r.Common.NeedsReveal, r.Line + (r.NeedsReveal ? " keeps the region reveal" : " is always visible"));
            Assert.IsTrue(r.Common.IsRegionHero, r.Line);
            Assert.IsNull(r.Common.Stats.Validate(), r.Line);
            Assert.AreEqual(1, CharacterDefs.All.Count(c => c.Region == r.Region), "one Common hero per region");
        }

        [TestCaseSource(nameof(Rows))]
        public void TheExtraCommonHeroesAreInactiveAndNeverExistAtRuntime(RegionHeroRow r)
        {
            foreach (string line in r.Inactive)
                foreach (string s in Suffix)
                {
                    string id = line + s;
                    Assert.IsNull(CharacterDefs.Get(id), id + " is inactive always and never exists at runtime");
                    HeroRow row = HeroTable.Find(id);
                    Assert.IsNotNull(row, id + " keeps its generated physics row as data");
                    Assert.IsFalse(row.Active, id);
                    Assert.IsNotNull(CharacterDefs.GetIncludingInactive(id), id + " is reachable by the data accessor");
                    Assert.IsFalse(CharacterInventory.Exists(id), id);
                    Assert.AreSame(CharacterCatalog.Momo, CharacterCatalog.Get(id), id + " has no catalog entry and falls back to Momo");
                }
        }

        [TestCaseSource(nameof(Rows))]
        public void EveryHeroOfTheLineHasItsOwnArtThatLoads(RegionHeroRow r)
        {
            foreach (string id in r.AllIds)
            {
                CharacterDef def = CharacterCatalog.Get(id);
                Assert.AreEqual(id, def.Id);
                Assert.IsFalse(def.UsesPlaceholderArt, id + " has its own Resources/Characters/" + id + "/rig.json");
                CharacterRig rig = def.Rig;
                Assert.GreaterOrEqual(rig.Order.Length, 6, id);
                Assert.AreEqual(1365f, rig.CanvasW, id);
                if (r.CanvasH > 0f) Assert.AreEqual(r.CanvasH, rig.CanvasH, id);
                foreach (string part in rig.Order) Assert.IsNotNull(def.PartSprite(part), id + "/" + part + " loads as a sprite");
                Assert.IsNotNull(def.PartSprite("head"), id);
                // Common Momo keeps his nine original parts (torso); every other hero of every line has a body
                Assert.IsNotNull(def.PartSprite(id == "momo" ? r.BodyPart : "body"), id);
                if (r.DeepChecks) Assert.IsNotEmpty(PartsAssembler.Build(def, null), id);
            }
        }

        [TestCaseSource(nameof(Rows))]
        public void TheMergeChainIsCompleteCommonToLegendaryAndLegendaryEndsIt(RegionHeroRow r)
        {
            CharacterSpec cur = CharacterDefs.Get(r.Line);
            for (int i = 1; i < 5; i++)
            {
                CharacterSpec next = MergeRules.NextTier(cur);
                Assert.IsNotNull(next, cur.Id + " has a next tier");
                Assert.AreEqual(r.Line + Suffix[i], next.Id);
                Assert.AreSame(cur, MergeRules.PreviousTier(next));
                Assert.AreEqual(3, MergeRules.CopiesNeeded);
                cur = next;
            }
            Assert.IsNull(MergeRules.NextTier(cur), r.Line + " Legendary does not merge");
        }

        [TestCaseSource(nameof(Rows))]
        public void TierRowsFollowTheTableAndThePowerPools(RegionHeroRow r)
        {
            CharacterSpec common = CharacterDefs.Get(r.Line);
            for (int i = 1; i < 5; i++)
            {
                TierRow row = MergeTierDefs.Rows.First(x => x.Id == r.Line + Suffix[i]);
                HeroRow hr = HeroTable.Find(row.Id);
                CharacterSpec spec = CharacterDefs.Get(row.Id);
                Assert.AreEqual(Ladder[i], row.Rarity);
                Assert.IsNull(TierRules.Validate(row), row.Id);
                Assert.IsNotNull(hr, row.Id + " has an absolute row in the hero table");
                Assert.IsTrue(hr.Active, row.Id);
                Assert.IsNull(TierRules.ValidatePowers(r.Line, row.Rarity, spec.Powers), row.Id);
                Assert.AreEqual(CharacterDefs.CooldownSeconds[i], TierRules.RuleFor(row.Rarity).CooldownSeconds);
                Assert.IsNull(spec.Stats.ValidatePhysics(), row.Id + " plays inside the limits");
                Assert.AreEqual(hr.LaunchTenths, spec.Stats.LaunchTenths, row.Id + " plays its hero table row");
                if (r.DeepChecks)
                {
                    Assert.AreEqual(hr.Speed, spec.Stats.MaxSpeed, row.Id);
                    Assert.AreEqual(hr.Control, spec.Stats.Control, row.Id);
                    Assert.AreEqual(hr.Wall, spec.Stats.WallBoostHundredths, row.Id);
                    Assert.AreEqual(common.Stats.RunBonusCoins + row.RunCoinsAdd, spec.Stats.RunBonusCoins, row.Id);
                    Assert.AreEqual(common.Stats.RunBonusGems + row.RunGemsAdd, spec.Stats.RunBonusGems, row.Id);
                    ShownStats shown = ShownStats.From(spec.Stats, new SimConfig());
                    Assert.AreEqual(shown.Speed, spec.ShownValues().Speed, row.Id + " shows its own absolute speed");
                    Assert.AreEqual(shown.Jump, spec.ShownValues().Jump, row.Id);
                }
                if (r.CoinFindKept) Assert.AreEqual(common.Stats.CoinFind, spec.Stats.CoinFind, row.Id + " keeps the coin find");
            }
        }

        [TestCaseSource(nameof(Rows))]
        public void TheCommonHeroFollowsTheForgivenessIndexRules(RegionHeroRow r)
        {
            // docs/44: every Common hero is a generated, measured draw inside the Common band (-3 to +3 percent of Momo on all four numbers)
            CharacterStats s = CharacterDefs.Get(r.Line).Stats;
            Assert.IsNull(s.Validate(), r.Line);
            if (r.DeepChecks)
                Assert.IsNull(HeroIndex.ValidateBands(0, new HeroPhysics(s.LaunchTenths, s.MaxSpeed, s.Control, s.WallBoostHundredths), HeroIndex.MomoCommon), r.Line);
        }

        [TestCaseSource(nameof(GatedRows))]
        public void GoalsGiveOnlyTheRegionsCommonHeroAndDrawsOnlyGiveActiveHeroes(RegionHeroRow r)
        {
            var svc = new ProgressService(ContentRepository.LoadFromResources(), new MemorySaveStore(), 5);
            foreach (string id in r.Inactive) Assert.IsFalse(svc.OwnsCharacter(id), id);
            // owner Final Bugs 3 (2026-11-28): the region's goals pay cards of its Common hero only; claiming all of them
            // (Admin switch: every goal reads as complete) adds those copies and no other hero, active or inactive.
            ProgressService.TestMainRewardsAllowed = true;
            try
            {
                Assert.IsTrue(svc.AdminSetMainRewardsReady(true));
                int copies = 0;
                foreach (CharacterSpec c in CharacterDefs.All) copies += svc.Copies(c.Id);
                RewardClaimOutcome res = svc.ClaimAllRegion(r.Region);
                Assert.AreEqual(RewardClaimResult.Ok, res.Result);
                Assert.AreEqual(RegionGoalTable.GoalsPerRegion, svc.RegionGoalsClaimedCount(r.Region));
                foreach (string hid in res.HeroIds) Assert.AreEqual(r.Line, hid, "the cards of region " + r.Region + " are its Common hero only");
                int after = 0;
                foreach (CharacterSpec c in CharacterDefs.All) after += svc.Copies(c.Id);
                Assert.AreEqual(RegionGoalTable.HeroCardsPerRegion, res.HeroIds.Count);
                Assert.AreEqual(copies + RegionGoalTable.HeroCardsPerRegion, after);
                foreach (string id in r.Inactive) Assert.IsFalse(svc.OwnsCharacter(id), id);
            }
            finally { ProgressService.TestMainRewardsAllowed = false; }
        }

        [TestCaseSource(nameof(GatedRows))]
        public void ChestsBundlesAndShopGiveTheRegionsHeroesOnlyWhenTheRegionIsOpen(RegionHeroRow r)
        {
            var own = new HashSet<string> { r.Line };
            for (int pass = 0; pass < 2; pass++)
            {
                bool open = pass == 1;
                var seenLines = new HashSet<string>();
                ulong s = 31;
                for (int i = 0; i < 6000; i++)
                {
                    CharacterSpec c = ChestRolls.DrawHero(i % 2 == 0 ? ChestKind.Iron : ChestKind.Golden, Mix(ref s), Mix(ref s), CharacterDefs.All, region => open && region == r.Region);
                    seenLines.Add(c.LineId);
                    CharacterSpec b = BundleCards.Draw(Mix(ref s), Mix(ref s), CharacterDefs.All, region => open && region == r.Region);
                    seenLines.Add(b.LineId);
                }
                Assert.AreEqual(open, seenLines.Contains(r.Line), r.Line + " open=" + open);
                if (!open) CollectionAssert.IsEmpty(seenLines.Intersect(own));
                CollectionAssert.IsEmpty(seenLines.Intersect(r.Inactive), "no inactive hero is ever drawn");
            }
            foreach (CharacterRarity rar in HeroPurchase.Tiers)
            {
                var got = new HashSet<string>();
                for (ulong roll = 0; roll < 400; roll++) got.Add(HeroPurchase.Pick(rar, CharacterDefs.All, region => region == r.Region, roll).LineId);
                Assert.IsTrue(got.Contains(r.Line), rar + ": the Region " + r.Region + " line can be bought when Region " + r.Region + " is open");
                CollectionAssert.IsEmpty(got.Intersect(r.Inactive));
            }
        }
    }

    /// <summary>
    /// Region 1 and whole-roster rules that do not repeat per region (they used to live in Region1HeroTests): the 25 active heroes, Momo the
    /// starter, saves that name an inactive hero, Region 1 chest, bundle and shop draws (Region 1 is always open), and the test-all-characters switch.
    /// </summary>
    public class RegionHeroRosterTests
    {
        static readonly string[] Suffix = RegionHeroTests.Suffix;
        static readonly CharacterRarity[] Ladder = { CharacterRarity.Common, CharacterRarity.Uncommon, CharacterRarity.Rare, CharacterRarity.Epic, CharacterRarity.Legendary };
        static RegionHeroRow Region1 { get { return RegionHeroTests.Rows().First(r => r.Region == 1); } }

        [Test]
        public void Region1HeroesAreMergeTiersWithRegionOnlyOnTheCommon()
        {
            RegionHeroRow r = Region1;
            Assert.AreEqual(5, r.AllIds.Length);
            for (int i = 0; i < 5; i++)
            {
                CharacterSpec c = CharacterDefs.Get(r.AllIds[i]);
                Assert.AreEqual(i > 0, c.IsMergeTier, c.Id);
                Assert.AreEqual(i == 0 ? 1 : 0, c.Region, c.Id);
                Assert.IsFalse(string.IsNullOrEmpty(c.Name), c.Id);
            }
        }

        [Test]
        public void ExactlyTheTwentyFiveActiveHeroesExistWithDistinctIdsAndNamesAndNoWings()
        {
            Assert.AreEqual(25, CharacterDefs.All.Length);
            Assert.AreEqual(CharacterDefs.All.Length, CharacterDefs.All.Select(c => c.Id).Distinct().Count());
            Assert.AreEqual(CharacterDefs.All.Length, CharacterDefs.All.Select(c => c.Name).Distinct().Count());
            foreach (CharacterSpec c in CharacterDefs.All) StringAssert.DoesNotContain("wing", c.Name.ToLowerInvariant(), "no wings on any hero");
        }

        [Test]
        public void TheTierRowsOfAllLinesStayAsData()
        {
            Assert.AreEqual(5 + 19 * 5, MergeTierDefs.Rows.Length, "the 100 tier rows of the inactive lines stay as data: 5 original Uncommon rows + 19 rows for each of Regions 1 to 5");
            Assert.AreEqual(20, CharacterDefs.All.Count(c => c.IsMergeTier), "5 lines x 4 tiers are real characters");
        }

        [Test]
        public void MomoIsTheRegion1StarterAndNeedsNoReveal()
        {
            Assert.IsTrue(CharacterDefs.Momo.RegionStarter);
            Assert.IsFalse(CharacterDefs.Momo.NeedsReveal);
            Assert.IsTrue(CharacterDefs.Momo.IsRegionHero);
            Assert.IsTrue(CharacterDefs.ForestGirl.NeedsReveal, "regions 2 to 5 keep their reveal");
            CharacterDefs.OfRarity(CharacterRarity.Common).ForEach(c => Assert.Fail("a Common hero is never in a chest pool list: " + c.Id));
        }

        [Test]
        public void ANewSaveOwnsMomoOnlyAndASaveNamingAnInactiveHeroDropsItWithoutCrashing()
        {
            RegionHeroRow r = Region1;
            var svc = new ProgressService(ContentRepository.LoadFromResources(), new MemorySaveStore(), 5);
            Assert.IsTrue(svc.OwnsCharacter("momo"));
            foreach (string id in r.AllIds.Where(i => i != "momo")) Assert.IsFalse(svc.OwnsCharacter(id), id + " is not free");
            foreach (string id in r.Inactive)
            {
                Assert.AreEqual(0, svc.AddCopies(id, 1), id + ": an inactive hero can never be granted");
                Assert.IsFalse(svc.OwnsCharacter(id), id);
                Assert.IsFalse(svc.IsCharacterVisible(id), id);
            }
            Assert.AreEqual(1, CharacterCatalog.OwnedCards(svc).Count, "one card: Momo");
            CollectionAssert.IsEmpty(svc.PendingHeroReveals());
        }

        [Test]
        public void LoadingASaveThatNamesAnInactiveHeroDropsItAndFallsBackToMomo()
        {
            var store = new MemorySaveStore();
            var old = new SaveData();
            old.Characters.Add("bumble"); old.Characters.Add("momo");
            old.Copies["bumble_u"] = 3; old.Copies["ryu"] = 2; old.Copies["momo"] = 1;
            old.HeroesRevealed.Add("pip");
            store.Save(old);
            var svc = new ProgressService(ContentRepository.LoadFromResources(), store, 5);   // must not throw
            CollectionAssert.DoesNotContain(svc.Data.Characters, "bumble");
            CollectionAssert.DoesNotContain(svc.Data.Copies.Keys, "bumble_u");
            CollectionAssert.DoesNotContain(svc.Data.Copies.Keys, "ryu");
            CollectionAssert.DoesNotContain(svc.Data.HeroesRevealed, "pip");
            Assert.IsFalse(svc.OwnsCharacter("bumble"));
            Assert.AreEqual(0, svc.Copies("ryu"));
            Assert.IsTrue(svc.OwnsCharacter("momo"));
            Assert.AreSame(CharacterCatalog.Momo, CharacterCatalog.Get("bumble"), "a hero id that is not active falls back to Momo");
        }

        [Test]
        public void ChestsAndDrawsGiveOnlyActiveHeroesFromOpenRegionsAndReachEveryMomoTier()
        {
            var region1Lines = new HashSet<string> { "momo" };
            foreach (ChestKind kind in new[] { ChestKind.Iron, ChestKind.Golden })
            {
                var seen = new HashSet<string>();
                ulong s = 77;
                for (int i = 0; i < 6000; i++)
                {
                    CharacterSpec c = ChestRolls.DrawHero(kind, RegionHeroTests.Mix(ref s), RegionHeroTests.Mix(ref s), CharacterDefs.All, region => false);   // only region 1 is open
                    Assert.IsTrue(region1Lines.Contains(c.LineId), c.Id + " is from a closed region");
                    Assert.IsTrue(kind == ChestKind.Golden || c.Rarity < CharacterRarity.Legendary, "only a Gold chest gives Legendary (owner 2026-11-13: Gold 60/30/10 Rare/Elite/Legendary)");
                    seen.Add(c.Id);
                }
                CharacterRarity[] tiers = ChestRolls.Tiers(kind);
                foreach (CharacterRarity t in tiers)
                    CollectionAssert.Contains(seen, "momo" + Suffix[System.Array.IndexOf(Ladder, t)], kind + " can give momo " + t);
            }
            // bundle hero cards (Common, Uncommon, Rare since Final Change 1, 2026-11-22; never Elite or Legendary)
            var cards = new HashSet<string>();
            ulong b = 5;
            for (int i = 0; i < 6000; i++)
            {
                CharacterSpec c = BundleCards.Draw(RegionHeroTests.Mix(ref b), RegionHeroTests.Mix(ref b), CharacterDefs.All, region => false);
                Assert.IsTrue(region1Lines.Contains(c.LineId), c.Id);
                cards.Add(c.Id);
            }
            foreach (int i in new[] { 0, 1, 2 }) CollectionAssert.Contains(cards, "momo" + Suffix[i]);
            foreach (int i in new[] { 3, 4 }) CollectionAssert.DoesNotContain(cards, "momo" + Suffix[i]);
            // with regions 2 and 3 open the pool grows by their ACTIVE lines only, never by regions 4 and 5 or by an inactive hero
            var wider = new HashSet<string>();
            ulong w = 9;
            for (int i = 0; i < 8000; i++) wider.Add(BundleCards.Draw(RegionHeroTests.Mix(ref w), RegionHeroTests.Mix(ref w), CharacterDefs.All, region => region <= 3).LineId);
            CollectionAssert.AreEquivalent(new[] { "momo", "forestgirl", "beachotter" }, wider);
        }

        [Test]
        public void ShopHeroCardsAreRandomRegion1HeroesOfTheBoughtTier()
        {
            foreach (CharacterRarity r in HeroPurchase.Tiers)
            {
                var got = new HashSet<string>();
                for (ulong roll = 0; roll < 200; roll++)
                {
                    CharacterSpec c = HeroPurchase.Pick(r, CharacterDefs.All, region => false, roll);
                    Assert.IsNotNull(c, r.ToString());
                    Assert.AreEqual(r, c.Rarity);
                    got.Add(c.Id);
                }
                Assert.AreEqual(1, got.Count, r + ": only Momo's tier hero is active in Region 1");
            }
        }

        [Test]
        public void CharacterTestOwnsTheFiveCommonsAndNoTier()
        {
            bool old = ProgressService.TestAllCharacters;
            try
            {
                ProgressService.TestAllCharacters = true;
                var svc = new ProgressService(ContentRepository.LoadFromResources(), new MemorySaveStore(), 5);
                foreach (CharacterSpec c in CharacterDefs.All) Assert.AreEqual(c.Rarity == CharacterRarity.Common, svc.OwnsCharacter(c.Id), c.Id);
            }
            finally { ProgressService.TestAllCharacters = old; }
        }
    }
}
