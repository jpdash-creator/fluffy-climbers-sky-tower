using System.Collections.Generic;
using System.Linq;
using FluffyClimbers.Economy;
using Xunit;
using Xunit.Abstractions;

namespace FluffyClimbers.Simulation.Tests
{
    /// <summary>
    /// Owner rules of 2026-11-28: the Forgiveness Index window 0.95 to 1.05 holds for every upper tier at home AND away from home. Checked on the FINAL generated table and every roll-pool variant:
    /// the penalised numbers (<see cref="HeroRegionPenalty"/>, 7 / 5 / 10 / 10 points) are measured keys of the FI table and pass the same gate.
    /// </summary>
    public class HeroPenaltyFinalTableTests
    {
        private readonly ITestOutputHelper output;
        public HeroPenaltyFinalTableTests(ITestOutputHelper output) { this.output = output; }

        static CharacterStats S(HeroRow r) { return new CharacterStats { JumpLaunchTenths = r.LaunchTenths, MaxSpeed = r.Speed, Control = r.Control, WallBoostHundredths = r.Wall }; }

        static IEnumerable<HeroRow> AllActiveRows()
        {
            foreach (HeroRow r in HeroTable.Rows) if (r.Active && r.Tier > 0) yield return r;
            foreach (HeroRow r in HeroVariants.Rows) yield return r;
        }

        [Fact]
        public void EveryRowAndVariantAwayFromHomePassesTheSameFiGate()
        {
            FiTable table = FiTable.LoadRaw(FiTable.Path());
            var misses = new List<string>();
            var means = new Dictionary<int, List<double>>();
            foreach (HeroRow r in AllActiveRows())
            {
                HeroRow common = HeroTable.Of(r.Line, 0);
                CharacterStats p = HeroRegionPenalty.Apply(S(r), S(common), (CharacterRarity)r.Tier);
                Assert.True(p.LaunchTenths >= common.LaunchTenths && p.LaunchTenths < r.LaunchTenths, r.Id + " launch");
                Assert.True(p.MaxSpeed >= common.Speed && p.MaxSpeed <= r.Speed, r.Id + " speed");
                Assert.True(p.Control >= common.Control && p.Control < r.Control, r.Id + " control");
                Assert.True(p.WallBoostHundredths >= common.Wall && p.WallBoostHundredths < r.Wall, r.Id + " wall");
                string key = FiTable.KeyOf(p.LaunchTenths, p.MaxSpeed, p.Control, p.WallBoostHundredths);
                string why = table.CheckGate(key, r.Tier);
                if (why != null) misses.Add(r.Id + " away: " + why);
                else
                {
                    if (!means.ContainsKey(r.Tier)) means[r.Tier] = new List<double>();
                    means[r.Tier].Add(table.Fi(key).Average());
                }
            }
            foreach (var kv in means.OrderBy(k => k.Key)) output.WriteLine("tier " + kv.Key + " away mean FI " + kv.Value.Min().ToString("F3") + " .. " + kv.Value.Max().ToString("F3") + " over " + kv.Value.Count + " rows");
            foreach (string m in misses.Take(40)) output.WriteLine(m);
            Assert.Empty(misses);
        }
    }
}
