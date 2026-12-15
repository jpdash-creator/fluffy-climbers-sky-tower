using System;
using FluffyClimbers.Content;
using FluffyClimbers.Economy;

namespace FluffyClimbers.Tests
{
    /// <summary>
    /// Test fixtures for save data: builds level entries the way the game writes them (per-setting arrays, never the legacy aggregate fields by hand) and builds a
    /// <see cref="ProgressService"/> on an in-memory store, so a test states only what it varies (the store when it reloads, the region limit, the clocks).
    /// The generic piece is "service over a store with injectable clocks"; the game-specific hook is the type it builds.
    /// </summary>
    public static class TestSave
    {
        /// <summary>A level entry with one completed run in a Gameplay setting (mode 0 = Relaxed) and the given star bits (0..7). Optional best score and per-mode crowns.</summary>
        public static LevelProgress Cleared(int starMask = 1, int mode = 0, int bestScore = 0, int[] crowns = null)
        {
            var p = new LevelProgress { BestScore = bestScore, Crowns = crowns };
            p.AddClear(mode, starMask);
            return p;
        }

        /// <summary>
        /// A <see cref="ProgressService"/> over <paramref name="store"/> (default: a new <see cref="MemorySaveStore"/>), the first <paramref name="regionLimit"/> regions playable (default 5, as the game), with the
        /// reward clock and the week clock set when given. Passing the same store again is how a test "restarts the app" and reloads the save.
        /// </summary>
        public static ProgressService Service(ContentRepository repo, ISaveStore store = null, int regionLimit = 5, Func<DateTime> clock = null, Func<DateTime> weekClock = null)
        {
            var svc = new ProgressService(repo, store ?? new MemorySaveStore(), regionLimit);
            if (clock != null) svc.Clock = clock;
            if (weekClock != null) svc.WeekClock = weekClock;
            return svc;
        }

        /// <summary>Same, with the shipped content loaded from Resources (for tests that keep no repository field).</summary>
        public static ProgressService Service(ISaveStore store = null, int regionLimit = 5, Func<DateTime> clock = null, Func<DateTime> weekClock = null)
        {
            return Service(ContentRepository.LoadFromResources(), store, regionLimit, clock, weekClock);
        }
    }
}
