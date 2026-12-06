using System.Linq;
using FluffyClimbers.Simulation;
using Xunit;

namespace FluffyClimbers.Simulation.Tests
{
    /// <summary>Quick Fixes 2 (owner 2026-12-06): Dizzy Spores, Spore Pop and Pinwheel Gust only from 3 u; Wind Petal, Thorn Bush, Sandcastle Step and Jelly Wobble also at 2 u.</summary>
    public class QuickFixes2Tests
    {
        [Theory]
        [InlineData(PlatformKind.DizzySpores)]
        [InlineData(PlatformKind.SporePop)]
        [InlineData(PlatformKind.PinwheelGust)]
        public void ThreeUAndAboveOnly(PlatformKind kind)
        {
            SimConfig cfg = new SimConfig();
            Assert.Equal(Fx.FromInt(3), SpecialPlatforms.BuiltWidth(cfg, kind, Fx.FromInt(2)));
            Assert.False(SpecialPlatforms.FitsRow(cfg, kind, Fx.FromInt(2)));
            Assert.True(SpecialPlatforms.FitsRow(cfg, kind, Fx.FromInt(3)));
        }

        [Theory]
        [InlineData(PlatformKind.WindPetal)]
        [InlineData(PlatformKind.ThornBush)]
        public void WindAndThornAreTwoUOnlyOnLevelsOneToEight(PlatformKind kind)
        {
            SimConfig cfg = new SimConfig();
            Assert.Equal(Fx.FromInt(2), SpecialPlatforms.BuiltWidth(cfg, kind, Fx.FromInt(2), 8));
            Assert.Equal(Fx.FromInt(3), SpecialPlatforms.BuiltWidth(cfg, kind, Fx.FromInt(2), 9));
            Assert.False(SpecialPlatforms.FitsRow(cfg, kind, Fx.FromInt(2), 9));
        }

        [Theory]
        [InlineData(PlatformKind.JellyWobble)]
        public void NowAlsoAtTwoU(PlatformKind kind)
        {
            SimConfig cfg = new SimConfig();
            Assert.Equal(Fx.FromInt(2), SpecialPlatforms.BuiltWidth(cfg, kind, Fx.FromInt(2)));
            Assert.True(SpecialPlatforms.FitsRow(cfg, kind, Fx.FromInt(2)));
        }

        [Fact]
        public void SandcastleIsTwoUUpToLevel23()
        {
            SimConfig cfg = new SimConfig();
            Assert.Equal(Fx.FromInt(2), SpecialPlatforms.BuiltWidth(cfg, PlatformKind.SandcastleStep, Fx.FromInt(2), 23));
            Assert.Equal(Fx.FromInt(3), SpecialPlatforms.BuiltWidth(cfg, PlatformKind.SandcastleStep, Fx.FromInt(2), 24));
        }

        [Fact]
        public void JellyShakeAtTwoUIsSixtyPercent()
        {
            SimConfig cfg = new SimConfig();
            Assert.InRange(Movers.JellyShake(cfg, Fx.FromInt(2)).Raw - Fx.FromRatio(36, 100).Raw, -3, 3);
        }
    }
}
