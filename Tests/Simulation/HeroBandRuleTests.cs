using Xunit;

namespace FluffyClimbers.Simulation.Tests
{
    /// <summary>The stat ranges of the owner's hero rules of 2026-11-28 (docs/44 section 13): one band per stat and rarity, and the Forgiveness Index windows.</summary>
    public class HeroBandRuleTests
    {
        static readonly HeroPhysics Momo = new HeroPhysics(192, 9, 29, 77);
        static readonly HeroPhysics Capi = new HeroPhysics(192, 9, 28, 75);

        static void Range(HeroStat stat, int tier, HeroPhysics reference, int lo, int hi)
        {
            int l, h;
            HeroIndex.BandRange(stat, tier, reference, out l, out h);
            Assert.Equal(lo, l);
            Assert.Equal(hi, h);
        }

        [Fact]
        public void TheFiWindowsAreTheOwnersNumbers()
        {
            Assert.Equal(new[] { 1.00, 0.95, 0.95, 0.95, 0.95 }, HeroIndex.FiWindowMin);
            Assert.Equal(new[] { 1.00, 1.05, 1.05, 1.05, 1.05 }, HeroIndex.FiWindowMax);       // the same upper end for every upper tier
            Assert.Equal(new[] { 1.00, 1.05, 1.05, 1.05, 1.05 }, HeroIndex.FiAwayWindowMax);
            double lo, hi;
            foreach (bool away in new[] { false, true })
            {
                HeroIndex.FiWindow(0, away, out lo, out hi);
                Assert.Equal(0.995, lo, 6);
                Assert.Equal(1.005, hi, 6);
                for (int t = 1; t < HeroIndex.Tiers; t++)
                {
                    HeroIndex.FiWindow(t, away, out lo, out hi);
                    Assert.Equal(0.95, lo, 6);
                    Assert.Equal(1.05, hi, 6);
                }
            }
        }

        [Fact]
        public void TheRangesOfEveryRarityAreTheOwnersNumbers()
        {
            // Common (other than Momo): -3 to +3 percent of Momo on all four numbers
            Range(HeroStat.Launch, 0, Momo, 186, 198); Range(HeroStat.Speed, 0, Momo, 9, 9); Range(HeroStat.Control, 0, Momo, 28, 30); Range(HeroStat.Wall, 0, Momo, 75, 79);
            // launch and speed are the same for every line
            foreach (HeroPhysics r in new[] { Momo, Capi })
            {
                Range(HeroStat.Launch, 1, r, 202, 211); Range(HeroStat.Launch, 2, r, 217, 221); Range(HeroStat.Launch, 3, r, 222, 230); Range(HeroStat.Launch, 4, r, 230, 230);
                Range(HeroStat.Speed, 1, r, 10, 10); Range(HeroStat.Speed, 2, r, 10, 10); Range(HeroStat.Speed, 3, r, 11, 11); Range(HeroStat.Speed, 4, r, 11, 11);
                Range(HeroStat.Control, 1, r, 30, 30); Range(HeroStat.Control, 2, r, 31, 31); Range(HeroStat.Control, 3, r, 33, 33);
            }
            Range(HeroStat.Control, 4, Momo, 35, 36);
            Range(HeroStat.Control, 4, Capi, 34, 35);
            // wall bounce is a percent over the line's Common: +5..10, +10..15, +15..20, +20..25
            Range(HeroStat.Wall, 1, Momo, 81, 85); Range(HeroStat.Wall, 2, Momo, 85, 89); Range(HeroStat.Wall, 3, Momo, 89, 92); Range(HeroStat.Wall, 4, Momo, 92, 96);
            Range(HeroStat.Wall, 1, Capi, 79, 83); Range(HeroStat.Wall, 4, Capi, 90, 94);
        }

        [Fact]
        public void TheOwnersMomoExampleIsLegal()
        {
            Assert.Null(HeroIndex.ValidateBands(1, new HeroPhysics(211, 10, 30, 83), Momo));
            Assert.Null(HeroIndex.ValidateBands(2, new HeroPhysics(219, 10, 31, 88), Momo));
            Assert.Null(HeroIndex.ValidateBands(3, new HeroPhysics(226, 11, 33, 91), Momo));
            Assert.Null(HeroIndex.ValidateBands(4, new HeroPhysics(230, 11, 35, 94), Momo));
        }

        [Fact]
        public void ValidateBandsAcceptsInsideAndNamesTheFirstNumberOutside()
        {
            Assert.Contains("launch", HeroIndex.ValidateBands(1, new HeroPhysics(212, 10, 30, 83), Momo));
            Assert.Contains("speed", HeroIndex.ValidateBands(2, new HeroPhysics(219, 11, 31, 88), Momo));
            Assert.Contains("control", HeroIndex.ValidateBands(4, new HeroPhysics(230, 11, 36, 91), Capi));   // 36 is Momo's line only
            Assert.Null(HeroIndex.ValidateBands(4, new HeroPhysics(230, 11, 36, 94), Momo));
            Assert.Contains("wall", HeroIndex.ValidateBands(3, new HeroPhysics(226, 11, 33, 80), Momo));
            Assert.Null(HeroIndex.ValidateBands(0, Momo, Momo));   // the anchor itself
        }
    }
}
