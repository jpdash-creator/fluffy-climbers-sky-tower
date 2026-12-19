using System;
using FluffyClimbers.Content;
using FluffyClimbers.Economy;
using Newtonsoft.Json;
using UnityEngine;

namespace FluffyClimbers.Gameplay
{
    /// <summary>A LEVEL run that ended without the goal and is not paid yet (any level type, any region).</summary>
    public sealed class PendingFailedLevel
    {
        public string LevelId;
        public RunOutcome Outcome;
    }

    /// <summary>What the failed pop-up shows (built once when it opens): the coins the settlement will pay, the stars and whether the run counts as a clear.</summary>
    public struct FailedRunInfo
    {
        public bool Valid;
        public int Coins, Percent;
        /// <summary>Star pickups of the run, and how many of them are new for this level and setting.</summary>
        public int StarsInRun, StarsGained;
        public bool CountsAsClear;
        /// <summary>10 paid runs of this level in this setting today: no coins (the pop-up says so).</summary>
        public bool DailyLimitReached;
        /// <summary>0 stars and under 5 floors: no coins and not a paid run (the pop-up says so).</summary>
        public bool TooShortForCoins;
    }

    /// <summary>
    /// Owner 2026-12-19: a level run that ends without the goal pays coins at the rate of the economy's rate table (25/50/75 percent by stars, less as a repeat), saves its stars and may count as a clear (ProgressService.ApplyFailedRun, one code path for every
    /// level type and region). A revive may still carry the run on, so it is settled ONCE, when the player leaves the failed pop-up (RunController.SettleFailedLevel). Meanwhile the
    /// pending attempt is kept on this device (PlayerPrefs, never in the cloud save), exactly like <see cref="EndlessSettlement"/>: if the app is closed there, it is settled at the
    /// next start (without the leaderboard upload, whose ticket is gone).
    /// </summary>
    public static class FailedLevelSettlement
    {
        public const string PrefKey = "fc.pendingFailedLevel";

        /// <summary>What settling the attempt now would pay; the save is not touched. This is the one place that reads the economy's preview type.</summary>
        public static FailedRunInfo Preview(ProgressService progress, string levelId, RunOutcome outcome)
        {
            if (progress == null || string.IsNullOrEmpty(levelId)) return default(FailedRunInfo);
            FailedRunPreview p = progress.PreviewFailedRun(levelId, outcome);
            if (!p.Valid) return default(FailedRunInfo);
            return new FailedRunInfo
            {
                Valid = true,
                Coins = p.Coins,
                Percent = p.Percent,
                StarsInRun = p.StarsInRun,
                StarsGained = p.StarsGained,
                CountsAsClear = p.CountsAsClear,
                DailyLimitReached = p.DailyLimitReached,
                TooShortForCoins = p.TooShortForCoins
            };
        }

        public static void Stash(PendingFailedLevel run)
        {
            PlayerPrefs.SetString(PrefKey, JsonConvert.SerializeObject(run));
            PlayerPrefs.Save();
        }

        public static void Discard()
        {
            if (!PlayerPrefs.HasKey(PrefKey)) return;
            PlayerPrefs.DeleteKey(PrefKey);
            PlayerPrefs.Save();
        }

        /// <summary>Pays and records the attempt and forgets the stashed copy.</summary>
        public static RewardResult Settle(ProgressService progress, PendingFailedLevel run)
        {
            RewardResult reward = progress.ApplyFailedRun(run.LevelId, run.Outcome);
            Discard();
            return reward;
        }

        /// <summary>At app start: settles an attempt the app was closed on. True when there was one.</summary>
        public static bool Recover(ProgressService progress)
        {
            if (progress == null || !PlayerPrefs.HasKey(PrefKey)) return false;
            try
            {
                var run = JsonConvert.DeserializeObject<PendingFailedLevel>(PlayerPrefs.GetString(PrefKey));
                if (run == null || string.IsNullOrEmpty(run.LevelId)) { Discard(); return false; }
                Settle(progress, run);
                return true;
            }
            catch (Exception e)
            {
                Debug.LogWarning("Unfinished failed level run could not be settled: " + e.Message);
                Discard();   // a damaged entry must never block the start (CUX-10)
                return false;
            }
        }

        /// <summary>The two lines of the pop-up note: what is paid, and the stars / clear line. Built once per opening.</summary>
        public static string NoteText(FailedRunInfo i)
        {
            string pay = i.TooShortForCoins ? RunHud.TooShortNote : i.DailyLimitReached ? RunHud.DailyLimitNote : "Paid when you leave: +" + i.Coins + " coins (" + i.Percent + "%)";
            string second;
            string gained = i.StarsGained > 0 ? "+" + i.StarsGained + (i.StarsGained == 1 ? " new star" : " new stars") + " saved" : null;
            if (i.CountsAsClear) second = "Level cleared!" + (gained != null ? " " + gained : "");
            else second = (gained != null ? gained + ". " : "") + "2 stars clear the level";
            return pay + "\n" + second;
        }
    }
}
