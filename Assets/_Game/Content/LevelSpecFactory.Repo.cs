using FluffyClimbers.Simulation;

namespace FluffyClimbers.Content
{
    /// <summary>The part of the factory that needs the loaded repository (not linked into the dotnet tests, which only use the pure mapping in LevelSpecFactory.cs).</summary>
    public static partial class LevelSpecFactory
    {
        /// <summary>Convenience: spec for a level id using a loaded repository.</summary>
        public static LevelSpec Build(ContentRepository repo, string levelId)
        {
            LevelDef level = repo.GetLevel(levelId);
            return Build(level, repo.GetRegion(level.Region));
        }
    }
}
