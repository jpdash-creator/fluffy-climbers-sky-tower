using System.Collections.Generic;
using FluffyClimbers.Simulation;
using Newtonsoft.Json.Linq;

namespace FluffyClimbers.Economy
{
    /// <summary>
    /// Counter names of the reward tracking (per local day and per week, see ProgressService.Rewards.cs). A task names its counter in <see cref="RewardEntry.Stat"/>.
    /// Owner Final Change 1 (2026-11-22): most level counters also exist per Gameplay setting (stored as "name.0" .. "name.4"); a task that reads
    /// "name@N" gets the settings N and harder added up (or their best value for the floor counters), so "levels@2" = levels cleared on Normal, Hard or Insane.
    /// </summary>
    public static class RewardStat
    {
        public const string Login = "login";            // day: 0/1
        public const string LoginDays = "loginDays";    // week: days of this week with a login (derived from a bit mask)
        public const string LoginMask = "loginMask";    // week: bit 0 = Monday ... bit 6 = Sunday
        public const string PlaySeconds = "playSec";
        public const string PlayMinutes = "playMin";    // derived: PlaySeconds / 60
        public const string PowerUps = "powerups";      // power-up units used
        public const string CoinsEarned = "coinsEarned";    // coins paid by level clears and Endless / Time Attack runs
        public const string Combos = "combos";          // combo chains that reached 3 or more landings
        public const string BestCombo = "bestCombo";    // best chain of the period
        public const string Jumps = "jumps";            // jumps made (kept as a statistic; no task reads it since 2026-11-22)
        public const string PaidRuns = "paidRuns";   // day, key "paidRuns:<levelId>:<mode>": paid level runs (completed or failed, any stars); FailedRunRules.MaxPaidRunsPerLevelPerDay; no task reads it
        public const string Replays = "replays";        // day: replays of levels already cleared in the run's setting that were counted (at most MaxCountedReplaysPerDay)

        // Level counters. Every one also exists per Gameplay setting (see PerMode / AtLeast).
        public const string Levels = "levels";              // completed level runs (first clears, and replays under the daily limit)
        public const string StarsEarned = "starsEarned";    // stars of those runs added up
        public const string Stars3 = "stars3";              // those runs that finished with 3 stars
        public const string Medals = "medals";              // medals earned: a level medal that is new or higher in its setting
        public const string Gold = "gold";                  // gold medals earned (per setting only: "gold.0" .. "gold.4"); read through GoldMedals
        public const string EndlessFloor = "endlessFloor";  // best floor of one Endless run in the period
        /// <summary>Derived: how many different Gameplay settings have at least one counted level clear in the period (0..5).</summary>
        public const string Settings = "settings";

        public const string EndlessRuns = "endlessRuns";    // Endless runs finished with at least MinRunFloors floors
        public const string TimeAttackRuns = "taRuns";      // Time Attack runs finished with at least MinRunFloors floors
        public const string TimeAttackRun = "taRun";        // day: best floors of one Time Attack run today
        public const string TimeAttackFloors = "taFloors";  // week: best floors of one Time Attack run this week (TimedCounters)
        public const string GoldMedals = "goldMedals";      // week: gold medals earned (TimedCounters); "goldMedals@N" adds up the settings N and harder

        // Special levels (the six types of SpecialLevels). Derived from the special level clears of the period (RewardPeriod.Special).
        /// <summary>Different special levels cleared (any region, any type, any setting); "special@N" counts the ones cleared on setting N or harder.</summary>
        public const string Special = "special";
        /// <summary>Different special level TYPES cleared (0..6).</summary>
        public const string SpecialTypes = "specialTypes";
        /// <summary>Prefix of "a level of this type was cleared" (0 or 1): "specialType.1" = No Wall Touch ... "specialType.6" = Keep Moving. Use <see cref="SpecialTypeStat"/>.</summary>
        public const string SpecialTypePrefix = "specialType.";

        // Timed counters of doc 46 (kept and still counted by ProgressService.Records.cs; no task reads them since 2026-11-22).
        public const string PaceClears = "paceClears";          // day: level clears at 0.6 plat/s or more
        public const string Floor100In3 = "floor100in3";        // day: 1 when endless reached floor 100 within 3:00 today
        public const string BestPaceLevels = "bestPaceLevels";  // week: distinct levels with a new best Pace

        /// <summary>Hard starts at this Gameplay setting (0 Relaxed, 1 Easy, 2 Normal, 3 Hard, 4 Insane): "on Hard or Insane" = this setting or harder.</summary>
        public const int HardDifficulty = 3;

        /// <summary>An Endless or Time Attack run counts for the "finish N runs" tasks from this many floors (an instant fall is not a run).</summary>
        public const int MinRunFloors = 10;
        /// <summary>Older name of <see cref="MinRunFloors"/> (Endless).</summary>
        public const int MinEndlessRunFloors = MinRunFloors;

        /// <summary>Owner rule: every first clear (judged in the setting of the run) counts; replays of levels already cleared in that setting count for at most this many per day in total.</summary>
        public const int MaxCountedReplaysPerDay = 10;

        /// <summary>Gameplay settings 0..4 = Relaxed, Easy, Normal, Hard, Insane.</summary>
        public const int ModeCount = TimeRecords.ModeCount;

        static readonly Dictionary<string, string[]> perMode = new Dictionary<string, string[]>();

        /// <summary>The stored counter of one Gameplay setting: "levels" and 3 give "levels.3". Cached (no string building after the first call for a name).</summary>
        public static string PerMode(string stat, int mode)
        {
            if (mode < 0) mode = 0; else if (mode >= ModeCount) mode = ModeCount - 1;
            string[] keys;
            lock (perMode)
            {
                if (!perMode.TryGetValue(stat, out keys))
                {
                    keys = new string[ModeCount];
                    for (int m = 0; m < ModeCount; m++) keys[m] = stat + "." + m;
                    perMode[stat] = keys;
                }
            }
            return keys[mode];
        }

        /// <summary>The task counter "this setting or harder": "levels" and 2 give "levels@2" (Normal, Hard and Insane together).</summary>
        public static string AtLeast(string stat, int minMode) { return stat + "@" + minMode; }

        /// <summary>The task counter "a level of this special type was cleared" (0 or 1).</summary>
        public static string SpecialTypeStat(SpecialLevelType type) { return SpecialTypePrefix + (int)type; }

        /// <summary>
        /// Splits a task counter name: "levels@2" gives the base "levels" and the lowest setting 2; a name without "@" gives itself and 0. False for a malformed name.
        /// </summary>
        public static bool TrySplit(string stat, out string baseStat, out int minMode)
        {
            baseStat = stat;
            minMode = 0;
            if (stat == null) return false;
            int at = stat.IndexOf('@');
            if (at < 0) return true;
            if (at == 0 || at != stat.Length - 2) return false;
            int d = stat[at + 1] - '0';
            if (d < 0 || d >= ModeCount) return false;
            baseStat = stat.Substring(0, at);
            minMode = d;
            return true;
        }

        /// <summary>The special type of a "specialType.N" counter name; None for any other name.</summary>
        public static SpecialLevelType SpecialTypeOf(string stat)
        {
            if (stat == null || stat.Length < SpecialTypePrefix.Length + 1 || stat.Length > SpecialTypePrefix.Length + 2 || string.CompareOrdinal(stat, 0, SpecialTypePrefix, 0, SpecialTypePrefix.Length) != 0) return SpecialLevelType.None;
            int d = 0;
            for (int i = SpecialTypePrefix.Length; i < stat.Length; i++)
            {
                int digit = stat[i] - '0';
                if (digit < 0 || digit > 9) return SpecialLevelType.None;
                d = d * 10 + digit;
            }
            // only an active type decodes (a counter name of a retired type reads as None)
            SpecialLevelType type = d >= 1 && d <= (int)SpecialLevelType.RivalRace ? (SpecialLevelType)d : SpecialLevelType.None;
            return SpecialLevels.IsActive(type) ? type : SpecialLevelType.None;
        }
    }

    /// <summary>
    /// THE Daily and Weekly reward tables (titles, targets and points: owner Final Change 1, 2026-11-22; coins, gems, power-ups and hero cards: owner Final Bugs 3,
    /// 2026-11-28, split over the same tasks in proportion). Pure data: RewardCatalog.BuiltIn() is built from here and the dotnet tests read it directly.
    /// Content/economy/rewards.json is the SOURCE of the rows since ECO-2b (the C# copy is gone; the rows are read through <see cref="ContentTexts"/> into a <see cref="Catalog{T}"/> once, and every call returns fresh copies). A hero card of a row is a random Common hero of the player's open regions.
    /// Ids: this is the second generation of the tables, so every id starts with "d2_" (daily task), "dp2_" (daily points gift) or "w2_" (weekly task); the ids of the older
    /// tables (d_, dp_, w_) are never reused, so a claim stored under an old id is simply ignored.
    /// </summary>
    public static class RewardTables
    {
        /// <summary>Daily: 30 tasks worth exactly 500 points; five gifts every 100 points paying 12,000 coins and 80 gems in all (owner 2026-12-19: coins x1.5).</summary>
        public const int DailyTaskCount = 30, DailyTotalPoints = 500, DailyMilestoneCount = 5, DailyTotalCoins = 12000, DailyTotalGems = 80;
        /// <summary>Weekly: 40 tasks paying 60,000 coins (owner 2026-12-19: coins x1.5), 200 gems, 5 power-ups and 5 Common hero cards.</summary>
        public const int WeeklyTaskCount = 40, WeeklyTotalCoins = 60000, WeeklyTotalGems = 200, WeeklyTotalPowerUps = 5, WeeklyTotalHeroCards = 5;

        public const string ContentName = "economy/rewards";

        /// <summary>Reads one row of rewards.json (also used by <see cref="RewardCatalog.FromJson"/>).</summary>
        public static RewardEntry ParseEntry(JToken t)
        {
            return new RewardEntry
            {
                Id = (string)t["id"], Title = (string)t["title"], Stat = (string)t["stat"], Target = (int?)t["target"] ?? 0,
                Points = (int?)t["points"] ?? 0, Gems = (int?)t["gems"] ?? 0, Coins = (int?)t["coins"] ?? 0, PowerUps = (int?)t["powerups"] ?? 0, HeroCards = (int?)t["herocards"] ?? 0,
                Group = RewardGroups.FromId((string)t["group"])
            };
        }

        static string IdOf(RewardEntry e) { return e.Id; }

        sealed class Tables
        {
            public Catalog<RewardEntry> Daily, Milestones, Weekly;
        }

        static readonly CatalogSource<Tables> tables = new CatalogSource<Tables>(() =>
        {
            string json = ContentTexts.Get(ContentName);
            return new Tables
            {
                Daily = Catalog<RewardEntry>.FromJson("rewards.dailyActions", json, ParseEntry, IdOf, null, null, false, "dailyActions"),
                Milestones = Catalog<RewardEntry>.FromJson("rewards.dailyMilestones", json, ParseEntry, IdOf, null, null, false, "dailyMilestones"),
                Weekly = Catalog<RewardEntry>.FromJson("rewards.weekly", json, ParseEntry, IdOf, null, null, false, "weekly")
            };
        });

        static List<RewardEntry> Fresh(Catalog<RewardEntry> c)
        {
            var list = new List<RewardEntry>(c.Count);
            foreach (RewardEntry e in c.All)
                list.Add(new RewardEntry { Id = e.Id, Title = e.Title, Stat = e.Stat, Target = e.Target, Points = e.Points, Gems = e.Gems, Coins = e.Coins, PowerUps = e.PowerUps, HeroCards = e.HeroCards, Group = e.Group });
            return list;
        }

        /// <summary>The thirty daily tasks in the order of the owner table (a fresh list of fresh rows on every call).</summary>
        public static List<RewardEntry> DailyTasks() { return Fresh(tables.Value.Daily); }

        /// <summary>Id of the daily gift at a points threshold ("dp2_100" .. "dp2_500").</summary>
        public static string DailyMilestoneId(int points) { return "dp2_" + points; }

        /// <summary>The five daily points gifts (Target = points): 100, 200, 300, 400, 500 points = 750 / 1,500 / 2,250 + 10 gems / 3,000 + 20 gems / 4,500 + 50 gems (12,000 coins and 80 gems a day).</summary>
        public static List<RewardEntry> DailyMilestones() { return Fresh(tables.Value.Milestones); }

        /// <summary>Id token of a special type in the weekly and Main ids (stable).</summary>
        public static string SpecialToken(SpecialLevelType type)
        {
            switch (type)
            {
                case SpecialLevelType.NoWallTouch: return "nowall";
                case SpecialLevelType.NoPowerUps: return "nopowerups";
                case SpecialLevelType.OneLife: return "onelife";
                case SpecialLevelType.KeepMoving: return "keepmoving";
                case SpecialLevelType.SkyHoops: return "skyhoops";
                case SpecialLevelType.SprintRest: return "sprintrest";
                case SpecialLevelType.RivalRace: return "rivalrace";
                default: return "none";
            }
        }

        /// <summary>"Clear the No Wall Touch level" (the name comes from the one special level lookup).</summary>
        public static string SpecialClearTitle(SpecialLevelType type) { return "Clear the " + SpecialLevels.Name(type) + " level"; }

        /// <summary>The forty weekly tasks in the order of the owner table (a fresh list of fresh rows on every call). The six special-type rows follow <see cref="SpecialLevels.RewardTypes"/> (ids "w2_special_" + <see cref="SpecialToken"/>).</summary>
        public static List<RewardEntry> WeeklyTasks() { return Fresh(tables.Value.Weekly); }
    }
}
