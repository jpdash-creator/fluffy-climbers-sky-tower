using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;
using Xunit;
using Xunit.Abstractions;

namespace FluffyClimbers.Simulation.Tests
{
    public class GeneratorTests
    {
        [Fact]
        public void EffectiveDifficultyCompressesTowardOne()
        {
            Fx d = LevelGenerator.EffectiveDifficulty(Fx.FromRatio(86, 100), Fx.FromRatio(25, 100));
            Assert.True(d < Fx.One);
            Assert.True(d > Fx.FromRatio(86, 100));
            Assert.Equal(Fx.One, LevelGenerator.EffectiveDifficulty(Fx.One, Fx.FromRatio(25, 100)));
        }

        [Fact]
        public void RampMatchesDocEight()
        {
            SimConfig cfg = new SimConfig();
            Assert.Equal(0, cfg.RampPercentAt(24));
            Assert.Equal(4, cfg.RampPercentAt(25));
            // Steps are discrete: floor 925 is step 37 (+148 percent), floor 950 is step 38 and hits the cap.
            Assert.Equal(148, cfg.RampPercentAt(937));
            Assert.Equal(150, cfg.RampPercentAt(950));
            Assert.Equal(150, cfg.RampPercentAt(5000));
        }
    }
}
