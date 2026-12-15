using System;
using System.Collections.Generic;

namespace FluffyClimbers.Economy
{
    /// <summary>
    /// GENERIC CORE: helpers for data kept once per Gameplay setting (an array of <see cref="TimeRecords.ModeCount"/> slots). Hook: the element type and, for keyed data, the dictionary.
    /// Both helpers copy what is already there, so a save written with another length keeps its values. Pure, no Unity types.
    /// </summary>
    public static class PerSetting
    {
        /// <summary>The array when it is at least <paramref name="count"/> long, else a new array of that length holding the old values (a null array gives an empty one).</summary>
        public static T[] Grow<T>(T[] arr, int count)
        {
            if (arr != null && arr.Length >= count) return arr;
            var fresh = new T[count];
            if (arr != null) Array.Copy(arr, fresh, arr.Length);
            return fresh;
        }

        /// <summary>A new array of exactly <paramref name="count"/> slots holding the old values as far as they fit (also shortens).</summary>
        public static T[] Resize<T>(T[] arr, int count)
        {
            var fresh = new T[count];
            if (arr != null) Array.Copy(arr, fresh, Math.Min(arr.Length, count));
            return fresh;
        }

        /// <summary>The per-setting array stored under <paramref name="key"/>: created and stored when missing or of another length (old values are copied as far as they fit).</summary>
        public static T[] OfKey<T>(Dictionary<string, T[]> map, string key) where T : class
        {
            T[] arr;
            if (map.TryGetValue(key, out arr) && arr != null && arr.Length == TimeRecords.ModeCount) return arr;
            var fresh = new T[TimeRecords.ModeCount];
            if (arr != null) Array.Copy(arr, fresh, Math.Min(arr.Length, fresh.Length));
            map[key] = fresh;
            return fresh;
        }
    }

    /// <summary>What the "keep the best N runs" rule says about a new run.</summary>
    public enum TopRunVerdict { Add, Duplicate, TooLow }

    /// <summary>
    /// GENERIC CORE shared by the game save and the leaderboard server (the server links this file): the rule "a slot keeps its N best runs and counts their sum". Hooks: how to read a run's score,
    /// whether two runs are the same run, and how runs are ordered best first. Same order of checks on both sides: the same run is never listed twice, then a run that does not beat the lowest
    /// of a full list changes nothing, then the run is added, the list sorted best first and trimmed to N. Pure, no Unity types.
    /// </summary>
    public static class TopRunList
    {
        /// <summary>Asks whether a run with score <paramref name="score"/> would enter <paramref name="runs"/> (best first, nothing is changed).</summary>
        public static TopRunVerdict Check<T>(List<T> runs, int cap, long score, Func<T, long> scoreOf, Func<T, bool> isSame)
        {
            foreach (T have in runs)
                if (isSame(have)) return TopRunVerdict.Duplicate;
            if (runs.Count >= cap && score <= scoreOf(runs[runs.Count - 1])) return TopRunVerdict.TooLow;
            return TopRunVerdict.Add;
        }

        /// <summary>Adds the run, sorts best first with <paramref name="bestFirst"/> and drops everything past <paramref name="cap"/>.</summary>
        public static void Insert<T>(List<T> runs, int cap, T run, Comparison<T> bestFirst)
        {
            runs.Add(run);
            runs.Sort(bestFirst);
            if (runs.Count > cap) runs.RemoveRange(cap, runs.Count - cap);
        }
    }
}
