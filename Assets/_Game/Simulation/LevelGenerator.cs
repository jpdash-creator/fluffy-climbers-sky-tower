namespace FluffyClimbers.Simulation
{
    /// <summary>
    /// What is left of the old random generator (its Generate path was only reachable from tests and was removed with DEL-3):
    /// the shared constant of the easy opening rows and the region-offset formula. Real levels come from <see cref="LevelBuilder"/>
    /// and <see cref="EndlessTower"/>.
    /// </summary>
    public static class LevelGenerator
    {
        /// <summary>Rows at the start that always use the easy ladder (owner: the first few platforms are fixed).</summary>
        public const int FixedRows = 4;

        /// <summary>Combines a level's base d with the region offset: d + offset * (1 - d) (doc 08).</summary>
        public static Fx EffectiveDifficulty(Fx baseD, Fx regionOffset)
        {
            return baseD + regionOffset * (Fx.One - baseD);
        }
    }
}
