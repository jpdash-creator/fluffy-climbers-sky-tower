using System;
using System.Linq;
using System.Threading.Tasks;
using FluffyClimbers.Gameplay;
using FluffyClimbers.Simulation;
using Xunit;

using Rig = FluffyClimbers.LeaderboardService.Tests.ServerRig;

namespace FluffyClimbers.LeaderboardService.Tests
{
    /// <summary>
    /// Failed LEVEL runs on the weekly board (owner 2026-12-19, rules version 15; the service accepts [12,13,14,15]): a level run that ends without the goal counts its crown from version 15,
    /// is refused as "level_not_completed" below, keeps the best crown of its (level, setting) slot, and leaves Endless and Time Attack unchanged. Planning/test-coverage/crown-board-rewards.md.
    /// </summary>
    public class FailedLevelRunApiTests
    {
        const string Level = "lvl_001_02";
        const string Meadow = "region_001_meadow_springs";

        static dynamic Body(ApiResult r) { return Newtonsoft.Json.Linq.JObject.FromObject(r.Body); }

        static Rig NewRig()
        {
            var rig = new Rig();
            rig.Store.LimitsValue.SimVersions = new[] { 12, 13, 14, 15 };
            return rig;
        }

        /// <summary>The bot line played to 1/fraction of its inputs: alive, goal not reached (the replay prefix of a failed run). fraction 0 = the whole line (completed).</summary>
        static RunSubmission BotRun(string level, int mode, int seed, int fraction = 0)
        {
            RunSession s = Harness.NewLevelSession(level, mode, seed);
            int[] trace = Harness.BotTrace(s, s.State);
            if (fraction > 0) Harness.Play(s, trace, 0, trace.Length / fraction); else Harness.Play(s, trace);
            return Harness.Upload(s, Kinds.Level, seed);
        }

        /// <summary>The bot line to 1/fraction of its inputs, then no more input until the run is over (the tower scrolls the player off the bottom: a real death).</summary>
        static RunSubmission DiedRun(string level, int mode, int seed, int fraction)
        {
            RunSession s = Harness.NewLevelSession(level, mode, seed);
            int[] trace = Harness.BotTrace(s, s.State);
            Harness.Play(s, trace, 0, trace.Length / fraction);
            for (int i = 0; i < 40000 && !s.Over; i++) s.Step(0);
            return Harness.Upload(s, Kinds.Level, seed);
        }

        // ---------------- counted at version 15, every setting ----------------

        [Theory]
        [InlineData(0)]
        [InlineData(1)]
        [InlineData(2)]
        [InlineData(3)]
        [InlineData(4)]
        public async Task AFailedLevelRunCountsAtVersion15InEverySetting(int mode)
        {
            Rig rig = NewRig();
            RunSubmission failed = BotRun(Level, mode, 100 + mode, 2);
            Assert.Equal(15, failed.SimVersion);
            Assert.True(failed.Claimed.Crown > 0);
            Assert.Equal(CrownScoreOf(failed), failed.Claimed.Crown);   // the crown is the formula of the setting
            ApiResult r = await rig.Send("pat", failed);
            Assert.Equal(200, r.Status);
            Assert.True((bool)Body(r).counted);
            Assert.True((bool)Body(r).improved);
            Assert.Equal("c." + Level + "." + mode, (string)Body(r).slotId);
            Assert.Equal(failed.Claimed.Crown, (long)Body(r).slotCrown);
            Assert.Equal(failed.Claimed.Crown, (long)Body(r).totals.levels);
            Assert.Equal(failed.Claimed.Crown, (long)Body(r).totals.overall);
            Assert.Equal(0L, (long)Body(r).totals.endless);
        }

        static long CrownScoreOf(RunSubmission s) { return FluffyClimbers.Economy.CrownScore.FromScore(s.Claimed.Score, s.Mode); }

        [Fact]
        public async Task ARunThatDiedWithoutTheGoalCountsToo()
        {
            Rig rig = NewRig();
            RunSubmission died = DiedRun(Level, 2, 300, 2);
            ReplayResult rr = Harness.Replayer.Replay(died, Harness.Lim);
            Assert.True(rr.Ok, rr.Error + " " + rr.Detail);
            Assert.False(rr.GoalReached);
            Assert.True(rr.Dead, "the bottom edge killed the run");
            ApiResult r = await rig.Send("dora", died);
            Assert.True((bool)Body(r).counted);
            Assert.Equal(died.Claimed.Crown, (long)Body(r).slotCrown);
        }

        [Fact]
        public async Task TheReplayPrefixThatIsStillAliveAtTheEndOfTheInputsCounts()
        {
            Rig rig = NewRig();
            RunSubmission prefix = BotRun(Level, 2, 310, 3);
            ReplayResult rr = Harness.Replayer.Replay(prefix, Harness.Lim);
            Assert.True(rr.Ok, rr.Error + " " + rr.Detail);
            Assert.False(rr.GoalReached);
            Assert.False(rr.Dead, "alive when the inputs end");
            Assert.True(rr.Floors > 0);
            ApiResult r = await rig.Send("pia", prefix);
            Assert.True((bool)Body(r).counted);
            Assert.Equal(prefix.Claimed.Crown, (long)Body(r).totals.levels);
        }

        // ---------------- refused below 15 ----------------

        [Theory]
        [InlineData(12)]
        [InlineData(13)]
        [InlineData(14)]
        public async Task AFailedLevelRunOfAnOlderVersionIsRefusedAsLevelNotCompleted(int version)
        {
            Rig rig = NewRig();
            RunSubmission failed = BotRun(Level, 2, 100, 2);
            failed.SimVersion = version;
            ApiResult r = await rig.Send("ola", failed);
            Assert.Equal(200, r.Status);
            Assert.True((bool)Body(r).accepted);
            Assert.False((bool)Body(r).counted);
            Assert.False((bool)Body(r).improved);
            Assert.Equal("level_not_completed", (string)Body(r).reason);
            Assert.Null((await rig.Store.GetPlayerWeekAsync(rig.Week, "ola", true)).Totals);
        }

        [Theory]
        [InlineData(14)]
        [InlineData(15)]
        public async Task ACompletedLevelRunCountsAtOldAndNewVersions(int version)
        {
            Rig rig = NewRig();
            RunSubmission done = BotRun(Level, 2, 100);
            done.SimVersion = version;
            ApiResult r = await rig.Send("cam", done);
            Assert.True((bool)Body(r).counted);
            Assert.Equal(done.Claimed.Crown, (long)Body(r).totals.levels);
        }

        [Fact]
        public async Task AVersionTheServerDoesNotListIsStillToldToUpdate()
        {
            var rig = new Rig();   // the default list is [15] only
            RunSubmission failed = BotRun(Level, 2, 100, 2);
            failed.SimVersion = 12;
            ApiResult r = await rig.Send("upd", failed);
            Assert.Equal(426, r.Status);
        }

        // ---------------- best crown of the slot ----------------

        [Theory]
        [InlineData(0)]
        [InlineData(2)]
        [InlineData(4)]
        public async Task ALowerFailedRunNeverReplacesAHigherCompletedCrownInAnySetting(int mode)
        {
            Rig rig = NewRig();
            RunSubmission done = BotRun(Level, mode, 100);
            RunSubmission low = BotRun(Level, mode, 100, 3);
            Assert.True(low.Claimed.Crown < done.Claimed.Crown);
            Assert.True((bool)Body(await rig.Send("pat", done)).improved);
            ApiResult r = await rig.Send("pat", low);
            Assert.True((bool)Body(r).counted);
            Assert.False((bool)Body(r).improved);
            Assert.Equal(done.Claimed.Crown, (long)Body(r).slotCrown);
            PlayerWeek w = await rig.Store.GetPlayerWeekAsync(rig.Week, "pat", false);
            Assert.Equal(done.Claimed.Crown, w.Totals.Levels);
            Assert.Equal(done.Claimed.Crown, w.Totals.Overall);
        }

        [Fact]
        public async Task AHigherFailedRunReplacesALowerCompletedCrownOfTheSlotWhenItScoresMore()
        {
            // a completed run of a short bot line can be lower than a failed run that climbed far on a longer line only across levels; inside one slot the completed line is the longest,
            // so the replacement is shown with two failed runs and the completed run last (the completed one wins again)
            Rig rig = NewRig();
            RunSubmission low = BotRun(Level, 3, 100, 4), mid = BotRun(Level, 3, 100, 2), done = BotRun(Level, 3, 100);
            Assert.True((bool)Body(await rig.Send("quin", low)).improved);
            ApiResult b = await rig.Send("quin", mid);
            Assert.True((bool)Body(b).improved);
            Assert.Equal(low.Claimed.Crown, (long)Body(b).previousCrown);
            Assert.Equal(mid.Claimed.Crown, (long)Body(b).totals.levels);
            Assert.True((bool)Body(await rig.Send("quin", done)).improved);
            Assert.Equal(done.Claimed.Crown, (await rig.Store.GetPlayerWeekAsync(rig.Week, "quin", false)).Totals.Levels);
        }

        [Fact]
        public async Task AnEqualFailedCrownChangesNothing()
        {
            Rig rig = NewRig();
            RunSubmission a = BotRun(Level, 1, 100, 2);
            await rig.Send("eq", a);
            RunSubmission again = BotRun(Level, 1, 100, 2);   // the same run, a new id
            ApiResult r = await rig.Send("eq", again);
            Assert.False((bool)Body(r).improved);
            Assert.Equal(a.Claimed.Crown, (long)Body(r).slotCrown);
        }

        // ---------------- duplicates and tickets ----------------

        [Fact]
        public async Task TheSameFailedRunSubmittedTwiceIsAccepted_ButNotCountedAgain()
        {
            Rig rig = NewRig();
            RunSubmission a = BotRun(Level, 2, 100, 2);
            ApiResult first = await rig.Send("dup", a);
            Assert.True((bool)Body(first).improved);
            ApiResult second = await rig.Send("dup", a);   // same run id, fresh ticket
            Assert.True((bool)Body(second).accepted);
            Assert.False((bool)Body(second).improved);
            Assert.Equal(a.Claimed.Crown, (long)Body(second).totals.levels);
            PlayerWeek w = await rig.Store.GetPlayerWeekAsync(rig.Week, "dup", false);
            Assert.Equal(a.Claimed.Crown, w.Totals.Overall);
            Assert.Equal(1, w.Totals.SlotCount);
        }

        [Fact]
        public async Task ATicketIsSingleUseAfterACountedFailedRun()
        {
            Rig rig = NewRig();
            RunSubmission a = BotRun(Level, 2, 100, 2);
            Assert.True((bool)Body(await rig.Send("tic", a)).counted);
            ApiResult used = await rig.Api.SubmitRunAsync("tic", a);   // the same ticket again
            Assert.Equal(409, used.Status);
            Assert.Equal("ticket_used", (string)Body(used).error);
        }

        [Fact]
        public async Task ATicketIsBurnedEvenWhenTheOldVersionFailedRunIsRefused()
        {
            Rig rig = NewRig();
            RunSubmission a = BotRun(Level, 2, 100, 2);
            a.SimVersion = 14;
            a.Ticket = rig.TicketFor("bur", a);
            Assert.False((bool)Body(await rig.Api.SubmitRunAsync("bur", a)).counted);
            ApiResult again = await rig.Api.SubmitRunAsync("bur", a);
            Assert.Equal(409, again.Status);
        }

        [Fact]
        public async Task AFailedRunNeedsItsOwnTicketBoundToTheSettingAndTheSeed()
        {
            Rig rig = NewRig();
            RunSubmission a = BotRun(Level, 2, 100, 2);
            a.Ticket = rig.Api.Tickets.Issue("bind", a.Kind, a.LevelId, 3, a.Seed, 120);   // another setting
            ApiResult r = await rig.Api.SubmitRunAsync("bind", a);
            Assert.Equal(403, r.Status);
            Assert.Equal("ticket_mismatch", (string)Body(r).error);
        }

        // ---------------- weekly totals ----------------

        [Fact]
        public async Task WeeklyTotalsAddUpFailedRunsOfAllFiveSettingsAsFiveSlots()
        {
            Rig rig = NewRig();
            long levels = 0;
            for (int m = 0; m < 5; m++)
            {
                RunSubmission f = BotRun(Level, m, 100 + m, 2);
                ApiResult r = await rig.Send("tot", f);
                Assert.True((bool)Body(r).counted, "setting " + m);
                levels += f.Claimed.Crown;
                Assert.Equal(levels, (long)Body(r).totals.levels);
                Assert.Equal(levels, (long)Body(r).totals.overall);
            }
            PlayerWeek w = await rig.Store.GetPlayerWeekAsync(rig.Week, "tot", true);
            Assert.Equal(5, w.Slots.Count);
            Assert.Equal(5, w.Totals.SlotCount);
            Assert.Equal(Enumerable.Range(0, 5).Select(m => "c." + Level + "." + m).OrderBy(x => x), w.Slots.Select(s => s.SlotId).OrderBy(x => x));
            Assert.Equal(levels, w.Totals.Levels);
            Assert.Equal(0L, w.Totals.Endless);
        }

        [Fact]
        public async Task FailedRunsOfTwoLevelsAreTwoSlotsAndAFailedPlusACompletedLevelAddUp()
        {
            Rig rig = NewRig();
            RunSubmission f1 = BotRun("lvl_001_01", 2, 7, 2), d2 = BotRun("lvl_001_02", 2, 7);
            await rig.Send("two", f1);
            ApiResult r = await rig.Send("two", d2);
            Assert.Equal(f1.Claimed.Crown + d2.Claimed.Crown, (long)Body(r).totals.levels);
            Assert.Equal(2, (await rig.Store.GetPlayerWeekAsync(rig.Week, "two", true)).Slots.Count);
        }

        [Fact]
        public async Task TheNewWeekStartsEmptyAndAFailedRunCountsAgainInIt()
        {
            Rig rig = NewRig();
            RunSubmission f = BotRun(Level, 2, 100, 2);
            await rig.Send("wk", f);
            rig.Now = new DateTime(2026, 11, 15, 23, 59, 59, DateTimeKind.Utc);
            Assert.Equal((await rig.Store.GetPlayerWeekAsync("2026-11-09", "wk", false)).Totals.Levels, f.Claimed.Crown);
            rig.Now = new DateTime(2026, 11, 16, 0, 0, 0, DateTimeKind.Utc);
            ApiResult r = await rig.Send("wk", f);
            Assert.True((bool)Body(r).improved);
            Assert.Equal("2026-11-16", (string)Body(r).weekKey);
            Assert.Equal(f.Claimed.Crown, (long)Body(r).totals.overall);
        }

        // ---------------- Endless and Time Attack unchanged ----------------

        [Theory]
        [InlineData(14)]
        [InlineData(15)]
        public async Task EndlessAndTimeAttackCountAtEveryListedVersionAndNeverNeedTheGoal(int version)
        {
            Rig rig = NewRig();
            RunSession e = Harness.NewEndlessSession(Meadow, 2, 55, false);
            Harness.Play(e, Harness.BotTrace(e, e.State, 40));
            RunSubmission end = Harness.Upload(e, Kinds.Endless, 55);
            end.SimVersion = version;
            RunSession t = Harness.NewEndlessSession(Meadow, 2, 56, true);
            Harness.Play(t, Harness.BotTrace(t, t.State, 40));
            RunSubmission ta = Harness.Upload(t, Kinds.TimeAttack, 56);
            ta.SimVersion = version;
            ApiResult re = await rig.Send("end", end), rt = await rig.Send("end", ta);
            Assert.True((bool)Body(re).counted);
            Assert.True((bool)Body(rt).counted);
            Assert.Equal(end.Claimed.Crown + ta.Claimed.Crown, (long)Body(rt).totals.endless);
            Assert.Equal(0L, (long)Body(rt).totals.levels);
        }

        [Fact]
        public async Task AFailedLevelRunNeverTouchesTheEndlessTotalAndEndlessTop3StillSums()
        {
            Rig rig = NewRig();
            RunSubmission f = BotRun(Level, 2, 100, 2);
            await rig.Send("mix", f);
            long endless = 0;
            for (int i = 0; i < 4; i++)
            {
                RunSession e = Harness.NewEndlessSession(Meadow, 2, 600 + i, false);
                Harness.Play(e, Harness.BotTrace(e, e.State, 20 + i * 15));
                RunSubmission s = Harness.Upload(e, Kinds.Endless, 600 + i);
                await rig.Send("mix", s);
                if (i > 0) endless += s.Claimed.Crown;   // the three longest runs are the three best
            }
            PlayerWeek w = await rig.Store.GetPlayerWeekAsync(rig.Week, "mix", true);
            Assert.Equal(f.Claimed.Crown, w.Totals.Levels);
            Assert.Equal(endless, w.Totals.Endless);
            Assert.Equal(w.Totals.Levels + w.Totals.Endless, w.Totals.Overall);
        }
    }
}
