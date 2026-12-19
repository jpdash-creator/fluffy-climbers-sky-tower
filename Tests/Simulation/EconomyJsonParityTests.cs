using System.Collections.Generic;
using System.IO;
using FluffyClimbers.Economy;
using Newtonsoft.Json.Linq;
using Xunit;

namespace FluffyClimbers.Simulation.Tests
{
    /// <summary>
    /// ECO-2b / ECO-2c: the economy tables are Content/economy/*.json (ECO-2b: the C# copies are gone). First written as a comparison of the old C# tables with the files (it passed, commit "ECO-2b prep"),
    /// now the typed numbers below pin the files: any change of a price, odd or reward in the JSON fails here and must be an owner decision. Category: Economy.
    /// </summary>
    public class EconomyJsonParityTests
    {
        static string Read(string file) { return File.ReadAllText(Path.Combine(ContentLoader.FindRoot(), "Content", "economy", file)); }

        // id, coins, gems, duration s, uses, implemented (names and descriptions are checked against the file by PowerUpTests in Unity)
        static readonly object[][] PowerUpRows =
        {
            new object[] { "pw_flight", 10000, 200, 10, 1, true }, new object[] { "pw_rocket", 10000, 200, 4, 1, true }, new object[] { "pw_doublejump", 7500, 150, 20, 1, true },
            new object[] { "pw_wallstick", 5000, 100, 20, 1, true }, new object[] { "pw_shield", 5000, 100, 20, 1, true }, new object[] { "pw_safety_net", 7500, 150, 0, 1, true },
            new object[] { "pw_glide", 7500, 150, 20, 1, true }, new object[] { "pw_wide_platforms", 5000, 100, 20, 1, true }, new object[] { "pw_slowtime", 7500, 150, 30, 1, true },
            new object[] { "pw_springboots", 1000, 0, 0, 3, false }, new object[] { "pw_coindoubler", 120, 0, 0, 1, false }, new object[] { "pw_starseeker", 800, 0, 12, 1, false },
        };

        [Fact]
        public void PowerUpsAreTheOwnerPrices()
        {
            PowerUpCatalog table = PowerUpCatalog.BuiltIn();
            Assert.Equal(PowerUpRows.Length, table.All.Count);
            for (int i = 0; i < PowerUpRows.Length; i++)
            {
                PowerUpDef d = table.All[i];
                object[] r = PowerUpRows[i];
                Assert.Equal((string)r[0], d.Id); Assert.Equal(i + 1, d.Order);
                Assert.Equal((int)r[1], d.CoinPrice); Assert.Equal((int)r[2], d.GemPrice); Assert.Equal((int)r[3], d.DurationSec);
                Assert.Equal((int)r[4], d.Uses); Assert.Equal((bool)r[5], d.Implemented); Assert.Equal(1, d.UnlockRegion); Assert.Equal(d.Id, d.Icon);
                Assert.Equal("button", d.Trigger);
                Assert.False(string.IsNullOrEmpty(d.Name)); Assert.False(string.IsNullOrEmpty(d.Description));
            }
            Assert.Equal(9, table.Implemented.Count);
            Assert.Same(table, PowerUpCatalog.BuiltIn());   // cached
            Assert.Equal(table.All.Count, PowerUpCatalog.FromJson(Read("powerups.json")).All.Count);
        }

        static void SameEntries(List<RewardEntry> table, JArray json)
        {
            Assert.Equal(table.Count, json.Count);
            for (int i = 0; i < table.Count; i++)
            {
                RewardEntry a = table[i];
                JToken b = json[i];
                Assert.Equal(a.Id, (string)b["id"]); Assert.Equal(a.Title, (string)b["title"]); Assert.Equal(a.Stat, (string)b["stat"]);
                Assert.Equal(a.Target, (int?)b["target"] ?? 0); Assert.Equal(a.Points, (int?)b["points"] ?? 0);
                Assert.Equal(a.Gems, (int?)b["gems"] ?? 0); Assert.Equal(a.Coins, (int?)b["coins"] ?? 0);
                Assert.Equal(a.PowerUps, (int?)b["powerups"] ?? 0); Assert.Equal(a.HeroCards, (int?)b["herocards"] ?? 0);
                Assert.Equal(a.Group, RewardGroups.FromId((string)b["group"]));
            }
        }

        [Fact]
        public void RewardsJsonEqualsTheRewardTables()
        {
            JObject root = JObject.Parse(Read("rewards.json"));
            SameEntries(RewardTables.DailyTasks(), (JArray)root["dailyActions"]);
            SameEntries(RewardTables.DailyMilestones(), (JArray)root["dailyMilestones"]);
            SameEntries(RewardTables.WeeklyTasks(), (JArray)root["weekly"]);
        }
    }
}
