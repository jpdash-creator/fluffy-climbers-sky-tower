using System;
using System.Linq;
using System.Threading.Tasks;
using FluffyClimbers.Gameplay;

namespace FluffyClimbers.LeaderboardService.Tests
{
    /// <summary>
    /// ServerRig (TST-10): the one test rig for the leaderboard service. A fake clock, an in-memory store with the submit interval switched off and the API wired to both, plus the
    /// moves every server test makes: issue a ticket for an upload, send it, play a level or an Endless run with the bot and upload what the REAL RunSession recorded, build and
    /// sync breakdown slots. Hooks: the start time (constructor), the salt, and a subclass for a test class that needs its own helper (ResetRejoinTests). Another game copies this
    /// file and swaps Harness (its content and run session) and the API type.
    /// </summary>
    public class ServerRig
    {
        /// <summary>The default clock: a Thursday, week 2026-11-09.</summary>
        public static readonly DateTime DefaultNow = new DateTime(2026, 11, 12, 9, 0, 0, DateTimeKind.Utc);

        public InMemoryStore Store = new InMemoryStore();
        public DateTime Now;
        public LeaderboardApi Api;

        public ServerRig() : this(DefaultNow) { }

        public ServerRig(DateTime now, string salt = "test-salt")
        {
            Now = now;
            Store.LimitsValue.MinSubmitIntervalMs = 0;
            Api = new LeaderboardApi(Store, Harness.Repo, () => Now, salt);
        }

        public string Week { get { return WeekMath.WeekKey(Now); } }

        public long Unix(DateTime t) { return new DateTimeOffset(DateTime.SpecifyKind(t, DateTimeKind.Utc)).ToUnixTimeSeconds(); }

        // ------------------------------------------------------------------ tickets and uploads

        /// <summary>The slot target of an upload: the level id, or the region id for Endless and Time Attack.</summary>
        public static string Target(RunSubmission s) { return s.Kind == Kinds.Level ? s.LevelId : s.RegionId; }

        /// <summary>The ticket /start-run would have issued for this upload (the test chose the seed itself).</summary>
        public string TicketFor(string uid, RunSubmission s, int minutes = 120) { return Api.Tickets.Issue(uid, s.Kind, Target(s), s.Mode, s.Seed, minutes); }

        /// <summary>Submit with a fresh valid ticket.</summary>
        public Task<ApiResult> Send(string uid, RunSubmission s) { s.Ticket = TicketFor(uid, s); return Api.SubmitRunAsync(uid, s); }

        /// <summary>The bot plays a level on setting 2 and the upload carries a fresh ticket (not yet sent).</summary>
        public RunSubmission LevelUpload(string uid, string level, int seed)
        {
            RunSession s = Harness.NewLevelSession(level, 2, seed);
            Harness.Play(s, Harness.BotTrace(s, s.State));
            RunSubmission sub = Harness.Upload(s, Kinds.Level, seed);
            sub.Ticket = Api.Tickets.Issue(uid, sub.Kind, sub.LevelId, sub.Mode, sub.Seed, 120);
            return sub;
        }

        /// <summary>The bot plays an Endless run of one region to targetRows floors on setting 2 and the upload carries a fresh ticket (not yet sent).</summary>
        public RunSubmission EndlessUpload(string uid, string regionId, int seed, int targetRows = 40, string name = null, string avatar = null)
        {
            RunSession e = Harness.NewEndlessSession(regionId, 2, seed, false);
            Harness.Play(e, Harness.BotTrace(e, e.State, targetRows));
            RunSubmission sub = Harness.Upload(e, Kinds.Endless, seed);
            sub.Ticket = Api.Tickets.Issue(uid, sub.Kind, sub.RegionId, sub.Mode, sub.Seed, 120);
            sub.DisplayName = name; sub.AvatarUrl = avatar;
            return sub;
        }

        /// <summary>Play a level with the bot and submit it.</summary>
        public Task<ApiResult> Play(string uid, string level, int seed) { return Api.SubmitRunAsync(uid, LevelUpload(uid, level, seed)); }

        // ------------------------------------------------------------------ breakdown

        public static LeaderboardApi.BreakdownSlotIn Slot(string id, int floors, int score, long at, int[] chains = null, long crown = 0)
        {
            return new LeaderboardApi.BreakdownSlotIn { Id = id, Floors = floors, Score = score, At = at, Chains = chains, Crown = crown };
        }

        public Task<ApiResult> Sync(string uid, params LeaderboardApi.BreakdownSlotIn[] slots)
        {
            return Api.SyncBreakdownAsync(uid, new LeaderboardApi.BreakdownRequest { WeekKey = Week, Slots = slots.ToList() });
        }
    }
}
