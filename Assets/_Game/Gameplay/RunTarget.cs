namespace FluffyClimbers.Gameplay
{
    /// <summary>What kind of run a <see cref="RunTarget"/> names.</summary>
    public enum RunKind { Level, Endless, TimeAttack }

    /// <summary>
    /// WHAT a run plays, as one value: a campaign level (Id = level id), an Endless tower or a Time Attack tower (Id = region id). Generic: the run start path, the server-ticket lookup and the "start the
    /// same thing again" of a retry all take this one value instead of three parallel code paths. The hooks are the three things that differ per kind and are decided by the game, not here: the
    /// ticket kind string the server knows (<see cref="TicketKind"/>), how the session and its seed are made (GameSession.CreateSession, RunController.Start) and the default target of a fresh install
    /// (GameSession.SelectedTarget). Plain C#, no Unity types.
    /// </summary>
    public readonly struct RunTarget
    {
        public readonly RunKind Kind;
        /// <summary>The level id (Level) or the region id (Endless, TimeAttack).</summary>
        public readonly string Id;

        public RunTarget(RunKind kind, string id) { Kind = kind; Id = id; }

        public static RunTarget Level(string levelId) { return new RunTarget(RunKind.Level, levelId); }
        public static RunTarget Endless(string regionId) { return new RunTarget(RunKind.Endless, regionId); }
        public static RunTarget TimeAttack(string regionId) { return new RunTarget(RunKind.TimeAttack, regionId); }

        public bool IsLevel { get { return Kind == RunKind.Level; } }
        public bool IsTower { get { return Kind != RunKind.Level; } }

        /// <summary>The kind string of the leaderboard seed ticket ("level", "endless", "timeattack").</summary>
        public string TicketKind { get { return Kind == RunKind.TimeAttack ? "timeattack" : Kind == RunKind.Endless ? "endless" : "level"; } }
    }
}
