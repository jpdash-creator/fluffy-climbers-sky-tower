using FluffyClimbers.Simulation;

namespace FluffyClimbers.Gameplay
{
    /// <summary>One rule that can end a run: it names the failure when it is the cause (null when it is not). Plain C# (no Unity types): the server replay compiles it with RunSession.</summary>
    public interface ILevelFailRule
    {
        /// <summary>Title of the game-over pop-up when this rule ended the run, otherwise null (null for a rule that only adds a reason line).</summary>
        string Title(RunSession s);
        /// <summary>One short line under the header when this rule ended the run, otherwise null.</summary>
        string Reason(RunSession s);
    }

    /// <summary>
    /// The failure texts of a level, as an ordered list of rules (the first rule that applies wins; no rule applying means a plain fall). A new special level that ends a run for its own reason
    /// adds ONE <see cref="ILevelFailRule"/> class here and one entry in <see cref="Rules"/>; RunSession.FailTitle and FailReason never change. Time up is not a rule: the clock is checked first.
    /// </summary>
    public static class LevelFailRules
    {
        /// <summary>Order matters like the old if-chain: a lost race, missed rings, a wall touch, a Keep Moving timeout, then the One Life note.</summary>
        static readonly ILevelFailRule[] Rules = { new RivalFail(), new RingsFail(), new WallFail(), new KeepMovingFail(), new OneLifeFail() };

        public static string Title(RunSession s)
        {
            for (int i = 0; i < Rules.Length; i++) { string t = Rules[i].Title(s); if (t != null) return t; }
            return null;
        }

        public static string Reason(RunSession s)
        {
            for (int i = 0; i < Rules.Length; i++) { string t = Rules[i].Reason(s); if (t != null) return t; }
            return null;
        }

        sealed class RivalFail : ILevelFailRule
        {
            public string Title(RunSession s) { return s.RivalWon ? RivalRace.LostText + "!" : null; }
            public string Reason(RunSession s) { return s.RivalWon ? "Your rival reached the top first." : null; }
        }

        sealed class RingsFail : ILevelFailRule
        {
            public string Title(RunSession s) { return s.RingsMissed ? "Rings missed!" : null; }
            public string Reason(RunSession s) { return s.RingsMissed ? "You need " + RingRules.Needed(s.Spec) + " of the " + RingRules.Total(s.Spec) + " rings." : null; }
        }

        sealed class WallFail : ILevelFailRule
        {
            public string Title(RunSession s) { return s.GoalLost ? "Wall touched!" : null; }
            public string Reason(RunSession s) { return s.GoalLost ? "This level fails on any wall touch." : null; }
        }

        sealed class KeepMovingFail : ILevelFailRule
        {
            public string Title(RunSession s) { return s.KeepMovingTimedOut ? "Too slow!" : null; }
            public string Reason(RunSession s) { return s.KeepMovingTimedOut ? "Over 3 seconds on one platform." : null; }
        }

        sealed class OneLifeFail : ILevelFailRule
        {
            public string Title(RunSession s) { return null; }
            public string Reason(RunSession s) { return !s.IsEndless && s.Spec.OneLife ? "One Life: no revive and no Safety Net." : null; }
        }
    }
}
