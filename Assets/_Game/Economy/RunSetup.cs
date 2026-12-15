using FluffyClimbers.Simulation;

namespace FluffyClimbers.Economy
{
    /// <summary>
    /// GENERIC CORE shared by the game and the replay server (the service project links this file): how a run's simulation config and hero powers are built from the player's choices, so a replay builds exactly
    /// what the live run built. Hooks: the Gameplay setting index, the hero (stats of the chosen copy, powers of the chosen copy) and the region being played (for the region penalty, <see cref="HeroRegionPenalty"/>).
    /// The game's <c>GameSession.ApplyDifficulty / BuildRunCfg</c> and <c>RunSession.ApplyHeroPowers</c> and the server's <c>RunReplayer</c> all call these functions; there is no second copy of the lines. Pure, integer maths, no Unity types.
    /// </summary>
    public static class RunSetup
    {
        /// <summary>
        /// Copies a Gameplay setting into a simulation config: the scroll step in percent of the start speed (10/20/30/40/50; owner Final Change 1, 2026-11-22), its top value, the gem chance and the Rival Race pace.
        /// The step interval (30 s) and the step count (8) are the SimConfig defaults on both sides.
        /// </summary>
        public static void ApplyDifficulty(SimConfig cfg, int mode)
        {
            cfg.ScrollStepPercent = SimConfig.DifficultyStepPercent[mode];
            cfg.GemSpotPermille = SimConfig.DifficultyGemPermille[mode];
            cfg.RivalPacePercent = RivalRace.PaceForMode(mode);   // Rival Race levels: the ghost's pace of the setting (65/75/85/90/95)
            cfg.ScrollStepCapPercent = SimConfig.TopSpeedUpPercent(mode);   // the top speed-up of a setting is step x 8 (80/160/240/320/400 percent), no global percent cap
        }

        /// <summary>A new config of a Gameplay setting (the server's starting point; the game keeps one shared config and clones it per run).</summary>
        public static SimConfig ConfigFor(int mode)
        {
            var cfg = new SimConfig();
            ApplyDifficulty(cfg, mode);
            return cfg;
        }

        /// <summary>
        /// Writes the hero's physics into <paramref name="run"/>: the stats of the chosen copy, cut by the region penalty when the hero is away from its home region (<paramref name="playRegion"/> 0 = no penalty:
        /// sweeps and tools). <paramref name="hero"/> may be null (the default hero's stats are then used as given).
        /// </summary>
        public static void ApplyHero(SimConfig run, CharacterSpec hero, CharacterStats stats, int playRegion)
        {
            stats = stats ?? CharacterStats.Default;
            if (playRegion > 0) stats = HeroRegionPenalty.StatsIn(hero, stats, playRegion);
            stats.ApplyTo(run);
        }

        /// <summary>
        /// The hero powers that work in the region being played: the hero's own list, or, away from home, the list after the penalty (Rare and Elite lose their power, a Legendary loses one drawn from the run seed).
        /// <paramref name="disabledIndex"/> is the index into the hero's list of the power the penalty drew (-1 when nothing was switched off).
        /// </summary>
        public static PowerUp[] PowersIn(CharacterSpec hero, int playRegion, int runSeed, out int disabledIndex)
        {
            disabledIndex = -1;
            if (!HeroRegionPenalty.IsPenalised(hero, playRegion)) return hero.Powers;
            return HeroRegionPenalty.FilterPowers(hero.Powers, hero.Rarity, runSeed, hero.Id, out disabledIndex);
        }
    }
}
