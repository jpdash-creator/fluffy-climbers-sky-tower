using System;
using System.Collections.Generic;
using FluffyClimbers.Economy;
using Xunit;

namespace FluffyClimbers.Simulation.Tests
{
    /// <summary>Pins the generic economy pieces (audit ECO-5, ECO-7, ECO-9): they must keep doing exactly what the copies they replaced did, because saved seeds, seeded draws and the leaderboard depend on it.</summary>
    public class EconomyKitTests
    {
        [Fact]
        public void SplitMix64IsTheStandardFunctionAndKeepsItsConstants()
        {
            Assert.Equal(0xE220A8397B1DCDAFUL, SplitMix64.Mix(0UL));   // the first output of splitmix64 seeded with 0
            for (ulong x = 1; x < 5000; x += 37) Assert.Equal(Reference(x * 0x1234567UL), SplitMix64.Mix(x * 0x1234567UL));
        }

        static ulong Reference(ulong z)
        {
            unchecked
            {
                z += 0x9E3779B97F4A7C15UL;
                z = (z ^ (z >> 30)) * 0xBF58476D1CE4E5B9UL;
                z = (z ^ (z >> 27)) * 0x94D049BB133111EBUL;
                return z ^ (z >> 31);
            }
        }

        [Fact]
        public void WeightedDrawWalksTheWeightsInOrder()
        {
            int[] w = { 50, 30, 20 };
            Assert.Equal(100, WeightedDraw.Total(w));
            Assert.Equal(0, WeightedDraw.Index(w, 49)); Assert.Equal(1, WeightedDraw.Index(w, 50)); Assert.Equal(1, WeightedDraw.Index(w, 79));
            Assert.Equal(2, WeightedDraw.Index(w, 80)); Assert.Equal(2, WeightedDraw.Index(w, 99)); Assert.Equal(0, WeightedDraw.Index(w, 100));
            Assert.Equal(30, WeightedDraw.Percent(w, 1)); Assert.Equal(0, WeightedDraw.Percent(w, 3));
            Assert.Equal(1280.0, WeightedDraw.Expected(w, i => new[] { 400, 1200, 3600 }[i]));
        }

        [Fact]
        public void TierFallbackPicksTheHighestLowerThenTheLowestHigher()
        {
            int r;
            Assert.True(WeightedDraw.Resolve(3, 5, i => i == 1 || i == 4, out r)); Assert.Equal(1, r);
            Assert.True(WeightedDraw.Resolve(2, 5, i => i == 4, out r)); Assert.Equal(4, r);
            Assert.True(WeightedDraw.Resolve(9, 5, i => i == 2, out r)); Assert.Equal(2, r);   // a start past the ladder counts as the top
            Assert.False(WeightedDraw.Resolve(2, 5, i => false, out r));
        }

        [Fact]
        public void DayKeysFormatsLikeTheRewardPeriods()
        {
            Assert.Equal("20261215", DayKeys.Key(new DateTime(2026, 12, 15, 23, 59, 59)));
            Assert.Equal(0, DayKeys.Number(new DateTime(1970, 1, 1, 12, 0, 0)));
            Assert.Equal(1, DayKeys.Number(new DateTime(1970, 1, 2)));
        }

        [Fact]
        public void PerSettingKeepsOldValuesWhenTheLengthChanges()
        {
            int[] a = PerSetting.Grow(new[] { 1, 2 }, 5);
            Assert.Equal(new[] { 1, 2, 0, 0, 0 }, a);
            Assert.Same(a, PerSetting.Grow(a, 5));
            Assert.Equal(new[] { 1, 2, 0 }, PerSetting.Resize(a, 3));
            var map = new Dictionary<string, string[]> { { "r", new[] { "x" } } };
            string[] s = PerSetting.OfKey(map, "r");
            Assert.Equal(TimeRecords.ModeCount, s.Length); Assert.Equal("x", s[0]); Assert.Same(s, map["r"]); Assert.Same(s, PerSetting.OfKey(map, "r"));
        }

        [Fact]
        public void TopRunListKeepsTheBestNAndRefusesDuplicatesAndLowRuns()
        {
            var runs = new List<int>();
            Comparison<int> best = (a, b) => b.CompareTo(a);
            foreach (int v in new[] { 10, 30, 20 }) { Assert.Equal(TopRunVerdict.Add, TopRunList.Check(runs, 3, v, x => x, x => false)); TopRunList.Insert(runs, 3, v, best); }
            Assert.Equal(new[] { 30, 20, 10 }, runs);
            Assert.Equal(TopRunVerdict.Duplicate, TopRunList.Check(runs, 3, 20, x => x, x => x == 20));
            Assert.Equal(TopRunVerdict.TooLow, TopRunList.Check(runs, 3, 10, x => x, x => false));   // equal to the lowest of a full list
            Assert.Equal(TopRunVerdict.Add, TopRunList.Check(runs, 3, 11, x => x, x => false));
            TopRunList.Insert(runs, 3, 11, best);
            Assert.Equal(new[] { 30, 20, 11 }, runs);
        }
    }
}
