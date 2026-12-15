namespace FluffyClimbers.Gameplay
{
    /// <summary>
    /// The game's boot warm-up: the core theme sprites first, then the game-specific icon sets (they used to be called from inside Theme.Warmup).
    /// Same calls in the same order as before, so no first-use hitch moves into a run (CUX-1). Callers: BootLoader (a loading step), GameSession.EnsureInit.
    /// </summary>
    public static class GameWarmup
    {
        public static void Run()
        {
            Theme.Warmup();
            TimedIcons.Warmup();
            PenaltyUi.Warmup();
        }
    }
}
