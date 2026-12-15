using System.Collections.Generic;
using System.IO;
using FluffyClimbers.Economy;
using Newtonsoft.Json.Linq;
using Xunit;

namespace FluffyClimbers.Simulation.Tests
{
    /// <summary>
    /// ECO-2b: Content/economy/powerups.json and rewards.json hold the same numbers as the C# tables the game used before they became the source.
    /// Written BEFORE the switch (the C# tables were the reference), kept afterwards as the guard that the data files still read back to the pinned values.
    /// </summary>
    public class EconomyJsonParityTests
    {
        static string Read(string file) { return File.ReadAllText(Path.Combine(ContentLoader.FindRoot(), "Content", "economy", file)); }

        [Fact]
        public void PowerUpsJsonEqualsTheBuiltInTable()
        {
            PowerUpCatalog table = PowerUpCatalog.BuiltIn();
            PowerUpCatalog json = PowerUpCatalog.FromJson(Read("powerups.json"));
            Assert.Equal(table.All.Count, json.All.Count);
            for (int i = 0; i < table.All.Count; i++)
            {
                PowerUpDef a = table.All[i], b = json.All[i];
                Assert.Equal(a.Id, b.Id); Assert.Equal(a.Type, b.Type); Assert.Equal(a.Order, b.Order);
                Assert.Equal(a.Name, b.Name); Assert.Equal(a.Description, b.Description); Assert.Equal(a.Trigger, b.Trigger);
                Assert.Equal(a.DurationSec, b.DurationSec); Assert.Equal(a.Uses, b.Uses);
                Assert.Equal(a.CoinPrice, b.CoinPrice); Assert.Equal(a.GemPrice, b.GemPrice);
                Assert.Equal(a.UnlockRegion, b.UnlockRegion); Assert.Equal(a.Implemented, b.Implemented); Assert.Equal(a.Icon, b.Icon);
            }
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
