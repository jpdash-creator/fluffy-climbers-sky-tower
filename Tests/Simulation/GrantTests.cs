using FluffyClimbers.Economy;
using Xunit;

namespace FluffyClimbers.Simulation.Tests
{
    /// <summary>The pure Grant value (audit ECO-1): the builder keeps order and ignores empty ids; ApplyGrant itself is covered by the Unity EditMode GrantAtomicityTests.</summary>
    public class GrantTests
    {
        [Fact]
        public void BuilderKeepsCardOrderAndRepeatsPowerUps()
        {
            var g = new Grant { Gems = 5 };
            g.AddCard("a").AddCard("").AddCard("b").AddPowerUp("p", 3).AddPowerUp(null);
            Assert.Equal(new[] { "a", "b" }, g.Cards);
            Assert.Equal(3, g.PowerUps.Count);
            Assert.False(g.IsEmpty);
            Assert.True(new Grant().IsEmpty);
        }
    }
}
