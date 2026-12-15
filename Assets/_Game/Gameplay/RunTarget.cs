namespace FluffyClimbers.Gameplay
{
    /// <summary>What kind of run a <see cref="RunTarget"/> names.</summary>
    public enum RunTargetKind { Level, Endless, TimeAttack }

    /// <summary>
    /// WHAT a run plays, as one value: a campaign level (Id = level id), an Endless tower or a Time Attack tower (Id = region id). Generic: the run start path, the server-ticket lookup and the "start the
    /// same thing again" of a retry all take this one value instead of three parallel code paths. The hooks are the three things that differ per kind and are decided by the game, not here: the
    /// ticket kind string the server knows (<see cref="TicketKind"/>), how the session and its seed are made (GameSession.CreateSession, RunController.Start) and the default target of a fresh install
    /// (GameSession.SelectedTarget). Plain C#, no Unity types.
    /// </summary>
    public readonly struct RunTarget
    {
        public readonly RunTargetKind Kind;
        /// <summary>The level id (Level) or the region id (Endless, TimeAttack).</summary>
        public readonly string Id;

        public RunTarget(RunTargetKind kind, string id) { Kind = kind; Id = id; }

        public static RunTarget Level(string levelId) { return new RunTarget(RunTargetKind.Level, levelId); }
        public static RunTarget Endless(string regionId) { return new RunTarget(RunTargetKind.Endless, regionId); }
        public static RunTarget TimeAttack(string regionId) { return new RunTarget(RunTargetKind.TimeAttack, regionId); }

        public bool IsLevel { get { return Kind == RunTargetKind.Level; } }
        public bool IsTower { get { return Kind != RunTargetKind.Level; } }

        /// <summary>The kind string of the leaderboard seed ticket ("level", "endless", "timeattack").</summary>
        public string TicketKind { get { return Kind == RunTargetKind.TimeAttack ? "timeattack" : Kind == RunTargetKind.Endless ? "endless" : "level"; } }
    }
}
