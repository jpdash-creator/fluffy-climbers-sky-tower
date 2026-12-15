using FluffyClimbers.Economy;

namespace FluffyClimbers.Tests
{
    /// <summary>Test fixtures for save data: builds level entries the way the game writes them (per-setting arrays, never the legacy aggregate fields by hand).</summary>
    public static class TestSave
    {
        /// <summary>A level entry with one completed run in a Gameplay setting (mode 0 = Relaxed) and the given star bits (0..7). Optional best score and per-mode crowns.</summary>
        public static LevelProgress Cleared(int starMask = 1, int mode = 0, int bestScore = 0, int[] crowns = null)
        {
            var p = new LevelProgress { BestScore = bestScore, Crowns = crowns };
            p.AddClear(mode, starMask);
            return p;
        }
    }
}
