using FluffyClimbers.Simulation;
using Xunit;

namespace FluffyClimbers.Simulation.Tests
{
    /// <summary>Quick Fixes 1 (owner 2026-12-04): narrow Dragonfly, Mirror Leaf and Jelly are calmer.</summary>
    public class QuickFixes1Tests
    {
        private static Platform P(int widthTenths, int ampTenths) => new Platform { Width = Fx.FromRatio(widthTenths, 10), Amplitude = Fx.FromRatio(ampTenths, 10) };

        [Theory]
        [InlineData(20, 60)]   // 6 u at 6 u/s = 1 s
        [InlineData(30, 45)]   // 8 u/s
        [InlineData(40, 30)]   // 12 u/s, unchanged
        public void DartTicksFollowWidth(int width, int ticks)
        {
            var cfg = new SimConfig();
            Platform p = P(width, 60);
            Assert.InRange(Movers.DartOutTicks(cfg, in p), ticks - 1, ticks + 1);
            Assert.Equal(Movers.DartOutTicks(cfg, in p), Movers.DartBackTicks(cfg, in p));
        }

        [Theory]
        [InlineData(20, 30)]
        [InlineData(30, 26)]
        [InlineData(40, 23)]
        public void MirrorDashFollowsWidth(int width, int ticks)
        {
            Assert.Equal(ticks, Movers.WanderDashTicksFor(new SimConfig(), Fx.FromRatio(width, 10)));
        }

        [Theory]
        [InlineData(30, 42)]
        [InlineData(40, 48)]
        [InlineData(60, 54)]
        public void JellyShakeFollowsWidth(int width, int hundredths)
        {
            var cfg = new SimConfig();
            Assert.InRange(Movers.JellyShake(cfg, Fx.FromRatio(width, 10)).Raw - Fx.FromRatio(hundredths, 100).Raw, -3, 3);
        }
    }
}
