using System;
using FluffyClimbers.Content;
using FluffyClimbers.Economy;
using Newtonsoft.Json;
using UnityEngine;

namespace FluffyClimbers.Gameplay
{
    /// <summary>A finished Endless or Time Attack run that is not paid and recorded yet.</summary>
    public sealed class PendingEndlessRun
    {
        public RunRecord Record;
        public string DayKey;
    }

    /// <summary>
    /// Since 2026-11-30 an Endless or Time Attack game over can be revived, so the run is settled (coins, records, weekly crowns, upload) ONCE, when the player leaves it, not at
    /// the fall; it counts like any other run, before and after its revives. Meanwhile the last game over (after a revive also the state at the latest pause) is kept on this device (PlayerPrefs, never in the cloud save): if the app is closed there, it is settled at the next start
    /// (without the leaderboard upload, whose ticket is gone). <see cref="Preview"/> runs the same settlement on a throwaway copy of the save for the numbers of the pop-up.
    /// </summary>
    public static class EndlessSettlement
    {
        public const string PrefKey = "fc.pendingEndlessRun";

        /// <summary>What settling <paramref name="record"/> now would pay and record; the real save is not touched. Pass a record of its own (the settlement writes into it).</summary>
        public static EndlessReward Preview(ProgressService progress, ContentRepository repo, RunRecord record, string dayKey, out RecordResult recorded)
        {
            var store = new MemorySaveStore();
            store.Save(progress.Data);
            var copy = new ProgressService(repo, store, progress.PlayableRegionLimit) { Clock = progress.Clock };
            return copy.FinishEndlessRun(record, dayKey, out recorded);
        }

        public static void Stash(PendingEndlessRun run)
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

        /// <summary>Pays and records the run and forgets the stashed copy.</summary>
        public static EndlessReward Settle(ProgressService progress, PendingEndlessRun run, out RecordResult recorded)
        {
            EndlessReward reward = progress.FinishEndlessRun(run.Record, run.DayKey, out recorded);
            Discard();
            return reward;
        }

        /// <summary>At app start: settles a run the app was closed on. True when there was one.</summary>
        public static bool Recover(ProgressService progress)
        {
            if (progress == null || !PlayerPrefs.HasKey(PrefKey)) return false;
            try
            {
                var run = JsonConvert.DeserializeObject<PendingEndlessRun>(PlayerPrefs.GetString(PrefKey));
                if (run == null || run.Record == null) { Discard(); return false; }
                RecordResult recorded;
                Settle(progress, run, out recorded);
                return true;
            }
            catch (Exception e)
            {
                Debug.LogWarning("Unfinished endless run could not be settled: " + e.Message);
                Discard();   // a damaged entry must never block the start (CUX-10)
                return false;
            }
        }
    }
}
