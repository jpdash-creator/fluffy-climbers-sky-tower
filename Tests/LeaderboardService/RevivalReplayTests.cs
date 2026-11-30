using System;
using System.Linq;
using FluffyClimbers.Economy;
using FluffyClimbers.Gameplay;
using FluffyClimbers.Simulation;
using Xunit;

namespace FluffyClimbers.LeaderboardService.Tests
{
    /// <summary>
    /// Owner 2026-11-30: every game over except One Life can be revived (ad or gems). The REAL RunSession is driven into each kind of end, revived, played on, and the
    /// server replay must reach exactly the same result: Wall touched (the rule stays on), Rings missed (back 10+ floors, rings return), Rival won (back about 10 floors, the
    /// ghost too), Endless and Time Attack falls (the clock is kept) and Time up (+30 s). One Life stays refused (SpecialLevelReplayTests).
    /// </summary>
    public class RevivalReplayTests
    {
        const string NoWall = "lvl_001_06", Hoops = "lvl_001_08", Rival = "lvl_001_12", Meadow = "region_001_meadow_springs";

        static void AssertReplayEquals(RunSession s, RunSubmission sub, ReplayResult r)
        {
            Assert.True(r.Ok, r.Error + " " + r.Detail);
            Assert.Equal(s.RunFloors, r.Floors);
            Assert.Equal(s.RunTicks, r.Ticks);
            Assert.Equal(s.State.Score, r.Score);
            Assert.Equal(s.State.RevivesUsed, r.Revives);
            Assert.Equal(s.GoalReached, r.GoalReached);
            Assert.Null(RunReplayer.CompareClaim(sub, r));
        }

        static void Revive(RunSession s)
        {
            var wallet = new ProgressService();
            Assert.True(s.CanReviveNow);
            Assert.True(s.TryRevive(wallet), "revive");
            Assert.False(s.Over);
            Assert.False(s.State.Dead);
        }

        [Fact]
        public void AWallTouchIsRevivedAndTheRuleStaysOn()
        {
            RunSession s = Harness.NewLevelSession(NoWall, 2, 51);
            int[] t = Harness.BotTrace(s, s.State);
            Harness.Play(s, t, 0, t.Length / 2);
            for (int i = 0; i < 600 && !s.Over; i++) s.Step(SimInput.Left | (i % 20 == 0 ? SimInput.Jump : 0));   // run into the wall
            Assert.True(s.GoalLost, "a wall touch loses the level");
            Assert.Equal("Wall touched!", s.FailTitle);
            int row = s.State.Row;
            Revive(s);
            Assert.False(s.GoalLost);
            Assert.Equal(0, s.State.WallBounces);
            Assert.Equal(row, s.State.Row);   // no rewind
            Harness.Play(s, Harness.BotTrace(s, s.State));
            Assert.True(s.GoalReached, "the level is still solvable after the revive");
            RunSubmission sub = Harness.Upload(s, Kinds.Level, 51);
            Assert.Single(sub.ReviveAt);
            AssertReplayEquals(s, sub, Harness.Replayer.Replay(sub, Harness.Lim));

            // the rule is still active afterwards
            RunSession again = Harness.NewLevelSession(NoWall, 2, 52);
            for (int i = 0; i < 600 && !again.Over; i++) again.Step(SimInput.Left | (i % 20 == 0 ? SimInput.Jump : 0));
            Assert.True(again.GoalLost || again.State.Dead);
            Revive(again);
            for (int i = 0; i < 600 && !again.Over; i++) again.Step(SimInput.Left | (i % 20 == 0 ? SimInput.Jump : 0));
            Assert.True(again.GoalLost || again.State.Dead);
        }

        [Theory]
        [InlineData(Hoops, 1)]
        [InlineData("lvl_001_24", 2)]
        public void MissedRingsAreRevivedByGoingBackAndTheLevelCanStillBeCleared(string levelId, int mode)
        {
            RunSession s = Harness.NewLevelSession(levelId, mode, 900);
            int[] t = Harness.BotTrace(s, s.State);
            // follow the bot, then stand still until the danger line has swallowed rings or killed the hero; a state with the goal lost is built from there
            Harness.Play(s, t, 0, t.Length * 2 / 3);
            Assert.False(s.Over);
            int needed = RingRules.Needed(s.Spec);
            int row = s.State.Row;
            // forget rings: as if the hero had flown past them (the replay cannot be told this, so this half only checks the revive rule)
            SimState lost = s.State.Clone();
            lost.Rings = Math.Min(lost.Rings, 2);
            var taken = lost.PickupTaken;
            int kept = 0;
            for (int i = 0; i < taken.Length; i++)
                if (s.Data.Pickups[i].Kind == PickupKind.Ring && taken[i] && ++kept > lost.Rings) taken[i] = false;
            lost.RingsGone = RingRules.Total(s.Spec) - needed + 1;
            Assert.True(GoalEvaluator.IsFailed(s.Spec, lost));
            Assert.True(Revival.Apply(s.Sim, s.Spec, ref lost, false));
            Assert.False(GoalEvaluator.IsFailed(s.Spec, lost));
            Assert.True(lost.Row <= row - Revival.RewindRows || lost.Row == 0, "back at least 10 floors: " + row + " -> " + lost.Row);
            Assert.Equal(PlatformKind.Normal, s.Sim.Platforms[lost.GroundId].Kind);
            int open = 0;
            for (int i = 0; i < taken.Length; i++)
                if (s.Data.Pickups[i].Kind == PickupKind.Ring && !lost.PickupTaken[i] && s.Data.Pickups[i].Y > s.Sim.Platforms[lost.GroundId].Y) open++;
            Assert.True(lost.Rings + open >= needed, "enough rings lie above the revive point");
            var bot = new LevelBot(s.Sim, s.Spec, s.Data, 600000);
            Assert.True(bot.SolveFrom(lost).Solved, "bot solves the level from the rewound state");
        }

        [Fact]
        public void ARunThatLosesTheRingsReplaysWithItsRevive()
        {
            // a bot that only wants the top row (it does not care about the rings) reaches it with too few of them
            RunSession s = null;
            int seed = 0;
            foreach (int candidate in new[] { 5, 6, 7, 8, 9, 10, 11, 12 })
            {
                s = Harness.NewLevelSession(Hoops, 1, candidate);
                var climber = new LevelBot(s.Sim, s.Spec.TargetRow(), 600000);
                climber.RecordInputs = true;
                Assert.True(climber.SolveFrom(s.State.Clone()).Solved);
                Harness.Play(s, climber.InputTrace);
                seed = candidate;
                if (s.RingsMissed) break;
            }
            Assert.True(s.RingsMissed, "rings " + s.State.Rings + ", row " + s.State.Row);
            Assert.Equal("Rings missed!", s.FailTitle);
            int row = s.State.Row;
            Revive(s);
            Assert.True(s.State.Row <= row - Revival.RewindRows);
            s.Step(0);
            Assert.False(s.GoalLost, "the goal is possible again");
            Harness.Play(s, Harness.BotTrace(s, s.State));
            Assert.True(s.GoalReached, "cleared after the revive with " + s.State.Rings + " rings");
            RunSubmission sub = Harness.Upload(s, Kinds.Level, seed);
            Assert.Single(sub.ReviveAt);
            AssertReplayEquals(s, sub, Harness.Replayer.Replay(sub, Harness.Lim));
        }

        [Theory]
        [InlineData(0)]
        [InlineData(4)]
        public void ALostRaceIsRevivedAboutTenFloorsBackWithTheRivalAndReplays(int mode)
        {
            RunSession s = Harness.NewLevelSession(Rival, mode, 0);
            int[] t = Harness.BotTrace(s, s.State);
            Harness.Play(s, t, 0, t.Length / 2);
            Assert.False(s.Over);
            for (int i = 0; i < 40000 && !s.Over; i++) s.Step(0);
            if (!s.RivalWon)
            {
                // the hero fell first (the danger line is faster than the ghost here): revive and wait for the ghost
                for (int guard = 0; guard < 200 && !s.RivalWon; guard++)
                {
                    if (s.Over) Assert.True(s.TryRevive(new ProgressService()));
                    for (int i = 0; i < 600 && !s.Over; i++) s.Step(0);
                }
            }
            Assert.True(s.RivalWon, "the ghost wins in the end");
            int row = s.State.Row, ghost = RivalRace.GhostRow(s.Sim, in s.State);
            Assert.Equal(s.Spec.TargetRow(), ghost);
            Revive(s);
            Assert.False(s.RivalWon);
            Assert.True(s.State.Row <= Math.Max(0, row - Revival.RewindRows));
            int back = Math.Max(Revival.RewindRows, row - s.State.Row);
            Assert.True(RivalRace.GhostRow(s.Sim, in s.State) <= s.Spec.TargetRow() - back, "the rival is moved back at least as far");
            Assert.True(s.State.GhostLag > 0);
            s.Step(0);
            Assert.False(s.GoalLost, "the race is on again");
            RunSubmission sub = Harness.Upload(s, Kinds.Level, 0);
            AssertReplayEquals(s, sub, Harness.Replayer.Replay(sub, Harness.Lim));
        }

        /// <summary>Owner 2026-11-30: the record the game stores (floors, time, pace) is the whole run, it counts, and it is what the server replays.</summary>
        static void AssertTheRevivedRunIsAFullRecord(RunSession s, RunSubmission sub)
        {
            RunRecord rec = s.BuildRunRecord("0.59.1");
            Assert.True(rec.Revived);
            Assert.True(rec.Counts);
            ReplayResult r = Harness.Replayer.Replay(sub, Harness.Lim);
            Assert.Equal(r.Ticks, rec.Ticks);
            Assert.Equal(r.Floors, rec.Floors);
            Assert.Equal(TimeRecords.PaceHundredths(r.Floors, r.Ticks), TimeRecords.PaceHundredths(rec.Floors, rec.Ticks));
        }

        [Theory]
        [InlineData(false)]
        [InlineData(true)]
        public async System.Threading.Tasks.Task TheServiceStoresARevivedEndlessRunWithItsTimeAndFloors(bool timeAttack)
        {
            RunSession s = Harness.NewEndlessSession(Meadow, 2, 515, timeAttack);
            Harness.Play(s, Harness.BotTrace(s, s.State, 30));
            for (int i = 0; i < 40000 && !s.State.Dead; i++) s.Step(0);
            Revive(s);
            Harness.Play(s, Harness.BotTrace(s, s.State, s.RunFloors + 20));
            RunSubmission sub = Harness.Upload(s, timeAttack ? Kinds.TimeAttack : Kinds.Endless, 515);
            var api = new LeaderboardApi(new InMemoryStore(), Harness.Repo, () => new DateTime(2026, 11, 30, 12, 0, 0, DateTimeKind.Utc), "test-salt");
            sub.Ticket = api.Tickets.Issue("kim", sub.Kind, sub.RegionId, sub.Mode, sub.Seed, 120);
            ApiResult res = await api.SubmitRunAsync("kim", sub);
            Assert.Equal(200, res.Status);
            var body = Newtonsoft.Json.Linq.JObject.FromObject(res.Body);
            Assert.True((bool)body["counted"], body.ToString());
            Assert.Equal(s.RunTicks, (int)body["ticks"]);
            Assert.Equal(s.RunFloors, (int)body["floors"]);
        }

        [Theory]
        [InlineData(false)]
        [InlineData(true)]
        public void AnEndlessOrTimeAttackFallIsRevivedAndTheClockIsKept(bool timeAttack)
        {
            RunSession s = Harness.NewEndlessSession(Meadow, 2, 4242, timeAttack);
            int[] first = Harness.BotTrace(s, s.State, 30);
            Harness.Play(s, first);
            for (int i = 0; i < 40000 && !s.State.Dead; i++) s.Step(0);
            Assert.True(s.State.Dead);
            Assert.False(s.TimeUp);
            int ticks = s.RunTicks, left = s.TimeAttackTicksLeft, floors = s.RunFloors;
            Revive(s);
            Assert.Equal(ticks, s.RunTicks);
            Assert.Equal(left, s.TimeAttackTicksLeft);
            Harness.Play(s, Harness.BotTrace(s, s.State, floors + 30));
            Assert.True(s.RunFloors > floors);
            string kind = timeAttack ? Kinds.TimeAttack : Kinds.Endless;
            RunSubmission sub = Harness.Upload(s, kind, 4242);
            Assert.Single(sub.ReviveAt);
            AssertReplayEquals(s, sub, Harness.Replayer.Replay(sub, Harness.Lim));
            AssertTheRevivedRunIsAFullRecord(s, sub);
        }

        [Fact]
        public void TimeUpIsRevivedWithThirtyMoreSecondsAndReplays()
        {
            // climb with the bot, and whenever the line runs out follow a fresh line, until the 3:00 are over
            RunSession s = Harness.NewEndlessSession(Meadow, 0, 77, true);
            int guard = 0;
            while (!s.TimeUp && guard++ < 200)
            {
                if (s.State.Dead) Assert.True(s.TryRevive(new ProgressService()) || s.TimeUp);
                if (s.State.Grounded)
                {
                    int[] line;
                    try { line = Harness.BotTrace(s, s.State, s.RunFloors + 20); }
                    catch (InvalidOperationException) { line = new int[600]; }
                    Harness.Play(s, line);
                }
                for (int i = 0; i < 120 && !s.Over && !s.State.Grounded; i++) s.Step(0);
            }
            Assert.True(s.TimeUp, "the clock ran out (ticks " + s.RunTicks + ")");
            Assert.Equal("Time up!", s.FailTitle);
            Assert.Equal(0, s.TimeAttackTicksLeft);
            int revivesBefore = s.State.RevivesUsed;
            var wallet = new ProgressService();
            Assert.True(s.TryRevive(wallet));
            Assert.Equal(revivesBefore + 1, s.State.RevivesUsed);
            Assert.False(s.TimeUp);
            Assert.Equal(Revival.ExtraTimeTicks, s.TimeAttackTicksLeft);   // exactly 30 s on the clock again
            for (int i = 0; i < 4000 && !s.Over; i++) s.Step(0);
            Assert.True(s.Over);
            RunSubmission sub = Harness.Upload(s, Kinds.TimeAttack, 77);
            AssertReplayEquals(s, sub, Harness.Replayer.Replay(sub, Harness.Lim));
            AssertTheRevivedRunIsAFullRecord(s, sub);
            Assert.True(s.RunTicks >= TimeRecords.TimeAttackTicks, "the record holds the whole time, before and after the revive");

            // without the revive the stream goes on after the end
            sub.ReviveAt = sub.ReviveAt.Take(sub.ReviveAt.Length - 1).ToArray();
            Assert.Equal("inputs_after_end", Harness.Replayer.Replay(sub, Harness.Lim).Error);
        }
    }
}
