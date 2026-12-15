using System.Collections.Generic;
using FluffyClimbers.Simulation;

namespace FluffyClimbers.Content
{
    /// <summary>
    /// Maps a content LevelDef (+ its RegionDef) to the Simulation's engine-agnostic LevelSpec.
    /// The dotnet tests link THIS file (Tests/Simulation/ContentLoader.cs deserializes the content JSON and calls Build), so the golden level hashes pin the real mapping.
    /// </summary>
    public static partial class LevelSpecFactory
    {
        public static int ClassFromName(string name)
        {
            switch (name)
            {
                case "simple": return 0;
                case "medium": return 1;
                case "hard": return 2;
                case "complex": return 3;
                case "highly_complex": return 4;
                default: throw new ContentException(name ?? "(null)", "Unknown level class '" + name + "'.");
            }
        }

        /// <summary>
        /// Spec of a campaign level. <paramref name="attemptSeed"/> 0 gives the level's own (base) layout, used by tests and the golden hashes; any other
        /// value mixes into the layout seed so that every attempt plays a different but equally hard and always solvable layout (difficulty, goal,
        /// star targets and pickup rules are the level's and never change).
        /// </summary>
        public static LevelSpec Build(LevelDef level, RegionDef region, int attemptSeed = 0)
        {
            if (level == null) throw new ContentException("(null)", "LevelDef is null.");
            if (region == null) throw new ContentException(level.Id, "RegionDef is null.");

            var spec = new LevelSpec();
            spec.Seed = level.Seed;
            spec.Difficulty = EffectiveDifficulty(level, region);
            spec.LevelIndex = level.Index;
            spec.Class = ClassFromName(level.LevelClass);
            spec.Signature = SignatureKinds.FromModuleId(region.Rules.SignatureModule);
            spec.LevelsInRegion = region.Levels.Count;

            var goal = new GoalSpec();
            goal.Type = GoalTypes.FromId(level.Goal.Type);
            goal.Value = level.Goal.Value ?? 0;
            goal.Count = level.Goal.Count ?? 0;
            goal.TimeSec = level.Goal.TimeSec ?? 0;
            spec.Goal = goal;

            // Rival Race (Final Change 6): the ghost path is baked on the level's own layout, so a rival level always plays that layout (a retry is a rematch on the same course); the server replay agrees.
            if (attemptSeed != 0 && goal.Type != GoalType.RivalRace) { spec.AttemptSeed = attemptSeed; spec.BaseSeed = level.Seed; spec.Seed = LevelSpec.MixAttemptSeed(level.Seed, attemptSeed); }

            spec.Layout = ToLayout(level);
            if (level.Overrides != null)
            {
                if (level.Overrides.Ramp.HasValue) spec.Ramp = level.Overrides.Ramp.Value;
                if (level.Overrides.Rows.HasValue) spec.Rows = level.Overrides.Rows.Value;
            }

            // Special level rule (owner Final Change 1, 2026-11-22). No silent default: an id the game does not know is a content error.
            if (!string.IsNullOrEmpty(level.Special))
            {
                spec.Special = SpecialLevels.RuleFromId(level.Special);
                if (spec.Special == SpecialLevelType.None) throw new ContentException(level.Id, "Unknown special level rule '" + level.Special + "'.");
                // Final Change 6: the rule of Sprint and Rest is a flag of the spec (the builder and the Sim read it).
                spec.SprintRestRule = spec.Special == SpecialLevelType.SprintRest;
            }
            if (level.GhostRowAtTick != null && level.GhostRowAtTick.Count > 0) spec.GhostRowAtTick = level.GhostRowAtTick.ToArray();   // Rival Race: the baked ghost path
            return spec;
        }

        /// <summary>d_eff = d + offset * (1 - d) in Fx; base d rounded to 1/1000, offset to 1/10000 (same as the shipped-level solvability test). ContentRepository.EffectiveDifficulty forwards here.</summary>
        public static Fx EffectiveDifficulty(LevelDef level, RegionDef region)
        {
            return LevelGenerator.EffectiveDifficulty(
                Fx.FromRatio((int)System.Math.Round(level.Difficulty * 1000), 1000),
                Fx.FromRatio((int)System.Math.Round(region.Rules.DifficultyOffset * 10000), 10000));
        }

        /// <summary>The level's layout targets in integer form (null when the level has none). Bad values are a content error.</summary>
        public static LayoutSpec ToLayout(LevelDef level)
        {
            LayoutDef d = level.Layout;
            if (d == null) return null;
            if (d.WidthPercent == null || d.WidthPercent.Count != 4) throw new ContentException(level.Id, "layout.widthPercent needs four numbers (widths 2, 3, 4, 6).");
            var l = new LayoutSpec();
            l.GapMinCenti = (int)System.Math.Round(d.GapMin * 100);
            l.GapMaxCenti = (int)System.Math.Round(d.GapMax * 100);
            l.OffsetPercent = d.OffsetPercent;
            if (d.GapMid.HasValue) l.GapMidCenti = (int)System.Math.Round(d.GapMid.Value * 100);
            if (d.SpecialPercent.HasValue) l.SpecialPercent = d.SpecialPercent.Value;
            l.Weight2 = d.WidthPercent[0]; l.Weight3 = d.WidthPercent[1]; l.Weight4 = d.WidthPercent[2]; l.Weight6 = d.WidthPercent[3];
            if (l.Weight2 < 0 || l.Weight3 < 0 || l.Weight4 < 0 || l.Weight6 < 0 || l.Weight2 + l.Weight3 + l.Weight4 + l.Weight6 != 100)
                throw new ContentException(level.Id, "layout.widthPercent must be four non-negative numbers with sum 100.");
            if (l.GapMinCenti < LayoutSpec.MinGapCenti || l.GapMaxCenti < l.GapMinCenti) throw new ContentException(level.Id, "layout gap range is invalid (gapMin at least 1.8, gapMax at least gapMin).");
            if (d.GapMid.HasValue && (l.GapMidCenti <= l.GapMinCenti || l.GapMidCenti >= l.GapMaxCenti)) throw new ContentException(level.Id, "layout.gapMid must lie between gapMin and gapMax.");
            if (d.SpecialPercent.HasValue && (l.SpecialPercent < 0 || l.SpecialPercent > 100)) throw new ContentException(level.Id, "layout.specialPercent must be 0 to 100.");
            if (d.LiftPercent.HasValue) l.LiftPercent = d.LiftPercent.Value;
            if (d.MaxGongs.HasValue) l.MaxGongs = d.MaxGongs.Value;
            if (l.MaxGongs < 0) throw new ContentException(level.Id, "layout.maxGongs must be 0 or more.");
            if (l.LiftPercent < 0 || l.LiftPercent > 100) throw new ContentException(level.Id, "layout.liftPercent must be 0 to 100.");
            if (l.OffsetPercent < 0 || l.OffsetPercent > 100) throw new ContentException(level.Id, "layout.offsetPercent must be 0 to 100.");
            return l;
        }

        /// <summary>
        /// Endless mode spec of a region: its signature and difficulty offset, the run's seed (kept with the run so a retry or a replay can
        /// rebuild the same tower) and the floor where the layout difficulty reaches 1 (remote config generator.endlessDifficultyFloors).
        /// </summary>
        public static LevelSpec BuildEndless(RegionDef region, int seed, int difficultyFloors, bool timeAttack = false)
        {
            if (region == null) throw new ContentException("(null)", "RegionDef is null.");
            Fx offset = Fx.FromRatio((int)System.Math.Round(region.Rules.DifficultyOffset * 10000), 10000);
            return EndlessTower.MakeSpec(seed, offset, SignatureKinds.FromModuleId(region.Rules.SignatureModule), difficultyFloors, region.Levels.Count, timeAttack, region.CycleLayouts);
        }
    }
}
