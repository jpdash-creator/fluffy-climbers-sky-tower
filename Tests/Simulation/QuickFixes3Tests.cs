using FluffyClimbers.Simulation;
using Xunit;

namespace FluffyClimbers.Simulation.Tests
{
    /// <summary>Quick Fixes 3 (owner 2026-12-10): Pagoda Ridge, Pinwheel Gust, Dragonfly Dart and Dewdrop Mirror Leaf exist only from 3 u.</summary>
    public class QuickFixes3Tests
    {
        [Theory]
        [InlineData(PlatformKind.PagodaRidge)]
        [InlineData(PlatformKind.PinwheelGust)]
        [InlineData(PlatformKind.DragonflyDart)]
        [InlineData(PlatformKind.DewdropMirrorLeaf)]
        public void NeverAtTwoU(PlatformKind kind)
        {
            SimConfig cfg = new SimConfig();
            foreach (int level in new[] { 1, 8, 25 })
            {
                Assert.Equal(Fx.FromInt(3), SpecialPlatforms.BuiltWidth(cfg, kind, Fx.FromInt(2), level));
                Assert.False(SpecialPlatforms.FitsRow(cfg, kind, Fx.FromInt(2), level));
                Assert.True(SpecialPlatforms.FitsRow(cfg, kind, Fx.FromInt(3), level));
            }
        }
    }
}
