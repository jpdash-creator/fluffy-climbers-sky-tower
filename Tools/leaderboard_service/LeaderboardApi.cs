using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using FluffyClimbers.Content;
using FluffyClimbers.Economy;

namespace FluffyClimbers.LeaderboardService
{
    /// <summary>A transport-free result: HTTP status and a JSON-serialisable body. Program.cs turns it into an HTTP response; the tests call the API directly.</summary>
    public sealed class ApiResult
    {
        public int Status;
        public object Body;
        public static ApiResult Ok(object body) { return new ApiResult { Status = 200, Body = body }; }
        public static ApiResult Fail(int status, string error, string detail = null) { return new ApiResult { Status = status, Body = new { error, detail } }; }
    }

    public sealed class RankInfo { public string Board { get; set; } public long Crowns { get; set; } public int Rank { get; set; } public long EntryLimit { get; set; } public bool ReachedLimit { get; set; } }

    /// <summary>Request handlers. uid always comes from the verified Firebase token, never from the body.</summary>
    public sealed class LeaderboardApi
    {
        readonly ILeaderboardStore store;
        readonly RunReplayer replayer;
        readonly Func<DateTime> now;
        readonly string pidSalt;
        readonly SemaphoreSlim replaySlots = new SemaphoreSlim(Math.Max(1, Environment.ProcessorCount), Math.Max(1, Environment.ProcessorCount));
        readonly ConcurrentDictionary<string, long> lastSeenMs = new ConcurrentDictionary<string, long>();
        Limits limits = new Limits();
        DateTime limitsAt = DateTime.MinValue;

        public readonly TicketService Tickets;

        public LeaderboardApi(ILeaderboardStore store, ContentRepository repo, Func<DateTime> now, string pidSalt)
        {
            this.store = store; this.replayer = new RunReplayer(repo); this.now = now; this.pidSalt = pidSalt ?? "";
            Tickets = new TicketService(this.pidSalt, now);
        }

        public sealed class StartRunRequest { public string Kind { get; set; } public string LevelId { get; set; } public string RegionId { get; set; } public int Mode { get; set; } }

        // ------------------------------------------------------------------ POST /start-run

        /// <summary>Picks the seed on the server and returns it with a signed single-use ticket bound to uid, level or region and setting.</summary>
        public async Task<ApiResult> StartRunAsync(string uid, StartRunRequest req)
        {
            Limits lim = await LimitsAsync();
            string target;
            if (req == null || req.Mode < 0 || req.Mode >= TimeRecords.ModeCount || !replayer.TargetExists(req.Kind, req.LevelId, req.RegionId, lim.MaxRegion, out target)) return ApiResult.Fail(400, "bad_request");
            long ms = now().Ticks / TimeSpan.TicksPerMillisecond;
            long prev;
            bool had = lastStartMs.TryGetValue(uid, out prev);
            lastStartMs[uid] = ms;
            if (had && ms - prev < 500) return ApiResult.Fail(429, "rate_limited");
            if (lastStartMs.Count > 50000) lastStartMs.Clear();
            int seed = TicketService.NewSeed();
            string ticket = Tickets.Issue(uid, req.Kind, target, req.Mode, seed, lim.TicketMinutes);
            return ApiResult.Ok(new { ticket, seed, expiresAt = now().AddMinutes(lim.TicketMinutes) });
        }

        readonly ConcurrentDictionary<string, long> lastStartMs = new ConcurrentDictionary<string, long>();

        async Task<Limits> LimitsAsync()
        {
            if ((now() - limitsAt).TotalSeconds > 60) { limits = await store.GetLimitsAsync(); limitsAt = now(); }
            return limits;
        }

        /// <summary>The public id of a player on boards: HMAC-SHA256(salt, uid), first 8 bytes in hex.</summary>
        public string PidOf(string uid)
        {
            using (var h = new HMACSHA256(Encoding.UTF8.GetBytes(pidSalt)))
            {
                byte[] d = h.ComputeHash(Encoding.UTF8.GetBytes(uid));
                var sb = new StringBuilder(16);
                for (int i = 0; i < 8; i++) sb.Append(d[i].ToString("x2"));
                return sb.ToString();
            }
        }

        // ------------------------------------------------------------------ POST /submit-run

        public async Task<ApiResult> SubmitRunAsync(string uid, RunSubmission sub)
        {
            Limits lim = await LimitsAsync();
            // cheap in-process throttle first, so a flood never reaches the replay (the durable per-player limit is inside the transaction)
            long ms = now().Ticks / TimeSpan.TicksPerMillisecond;   // the injected clock (tests move it)
            long prev;
            bool had = lastSeenMs.TryGetValue(uid, out prev);
            lastSeenMs[uid] = ms;
            if (had && ms - prev < lim.MinSubmitIntervalMs / 2) return ApiResult.Fail(429, "rate_limited");
            if (lastSeenMs.Count > 50000) lastSeenMs.Clear();

            if (sub == null) return ApiResult.Fail(400, "bad_request");
            // ---- ticket: signature, expiry, binding to uid / level or region / setting / seed (single use is checked after the replay) ----
            TicketInfo tk;
            string terr = Tickets.Parse(sub.Ticket, out tk);
            if (terr != null) return ApiResult.Fail(terr == "ticket_expired" ? 410 : 403, terr);
            string target = sub.Kind == Kinds.Level ? sub.LevelId : sub.RegionId;
            if (tk.Uid != uid || tk.Kind != sub.Kind || tk.Target != target || tk.Mode != sub.Mode || tk.Seed != sub.Seed) return ApiResult.Fail(403, "ticket_mismatch");

            ReplayResult rr;
            await replaySlots.WaitAsync();
            try { rr = replayer.Replay(sub, lim); }
            finally { replaySlots.Release(); }
            if (!rr.Ok) return ApiResult.Fail(rr.Error == "unsupported_version" ? 426 : 422, rr.Error, rr.Detail);
            string mismatch = RunReplayer.CompareClaim(sub, rr);
            if (mismatch != null) return ApiResult.Fail(422, "mismatch", mismatch);

            // The durable per-player interval is looked at BEFORE the ticket is burned (the transaction below checks it again): since 2026-11-22 several runs of one Endless / Time Attack slot count, so a phone
            // that comes back online sends them one after the other, and a run answered "rate_limited" must still be sendable with its ticket a moment later.
            if (lim.MinSubmitIntervalMs > 0)
            {
                PlayerDoc seen = await store.GetPlayerAsync(uid);
                if (seen != null && seen.LastSubmitAt > Epoch.Utc && (now() - seen.LastSubmitAt).TotalMilliseconds < lim.MinSubmitIntervalMs) return ApiResult.Fail(429, "rate_limited");
            }

            // single use: the ticket is burned once the run is accepted as a valid replay (a run that does not replay leaves it usable)
            if (!await store.ConsumeTicketAsync(tk.Id, uid, tk.ExpiresAt.AddDays(1))) return ApiResult.Fail(409, "ticket_used");

            // rules version 15 (owner 2026-12-19): a level run that ends without the goal counts its crown too (best crown of the slot, failed or completed); older clients never send those, so below 15 they stay refused
            if (sub.Kind == Kinds.Level && !rr.GoalReached && sub.SimVersion < LeaderboardContract.FailedLevelRunsFromVersion)
                return ApiResult.Ok(new { accepted = true, improved = false, counted = false, reason = "level_not_completed", crown = rr.Crown, floors = rr.Floors });

            DateTime t = now();
            string weekKey = WeekMath.WeekKey(t);
            ApplyOutcome o = await store.ApplyRunAsync(new ApplyInput { Uid = uid, Pid = PidOf(uid), WeekKey = weekKey, Run = sub, Replay = rr, Now = t, Limits = lim, DisplayName = sub.DisplayName, AvatarUrl = sub.AvatarUrl });
            if (!o.Accepted) return ApiResult.Fail(o.Error == "rate_limited" ? 429 : 422, o.Error);

            // a player whose profile or weekly row was removed (Reset progress, a clean-up, a manual delete) is back on the boards with this run, even when the run itself adds no crowns (an Endless run of 0, a lower repeat)
            if (!o.Improved && (o.ProfileCreated || o.Totals == null))
            {
                PlayerDoc pl = await store.GetPlayerAsync(uid);
                if (pl != null && !string.IsNullOrWhiteSpace(pl.DisplayName))
                    await store.EnsureTotalsAsync(weekKey, uid, PidOf(uid), pl.DisplayName, pl.AvatarUrl, t, WeekMath.WeekEndUtc(t).AddDays(lim.RetentionDays));
            }

            if (o.Improved) await MaybeRebuildAsync(weekKey, o, lim, t);
            // previousCrown / slotCrown are what the slot counts: the best crown of a level slot, the sum of the three best runs of an Endless / Time Attack slot (slotRuns = how many it holds now)
            return ApiResult.Ok(new
            {
                accepted = true, counted = true, improved = o.Improved, weekKey, slotId = rr.SlotId, crown = rr.Crown, previousCrown = o.PreviousCrown, slotCrown = o.SlotCrown, slotRuns = o.SlotRuns, duplicate = o.Duplicate,
                floors = rr.Floors, ticks = rr.Ticks,
                totals = o.Totals == null ? null : new { overall = o.Totals.Overall, levels = o.Totals.Levels, endless = o.Totals.Endless }
            });
        }

        /// <summary>Refreshes a board's materialised top 100 when the new total can be in it (below the 100th entry it cannot) and the last rebuild is older than BoardRebuildSeconds.</summary>
        async Task MaybeRebuildAsync(string weekKey, ApplyOutcome o, Limits lim, DateTime t)
        {
            foreach (string board in o.GrownBoards)
            {
                BoardDoc b = await store.GetBoardAsync(weekKey, board);
                long mine = o.Totals.Get(board);
                bool canEnter = b == null || b.Entries == null || b.Entries.Count < lim.BoardSize || mine >= b.Cutoff;
                bool stale = b == null || (t - b.RebuiltAt).TotalSeconds >= lim.BoardRebuildSeconds;
                if (canEnter && stale) await store.RebuildBoardAsync(weekKey, board, lim, t, false);
            }
        }

        // ------------------------------------------------------------------ POST /register-me

        readonly ConcurrentDictionary<string, long> lastRegisterMs = new ConcurrentDictionary<string, long>();

        /// <summary>
        /// POST /register-me (owner 2026-11-24): a signed-in player with a profile (players/{uid}) is on ALL THREE boards of the current week, with 0 crowns when they have not scored: ranked below every scorer, zero rows
        /// ordered by join time. Creates the week's totals row only when none exists; an existing row (any score) is never lowered, only its name and avatar refreshed. Zero rows win no prize (crowns below the entry limit).
        /// uid from the token only. Idempotent.
        /// </summary>
        public async Task<ApiResult> RegisterMeAsync(string uid)
        {
            if (string.IsNullOrEmpty(uid)) return ApiResult.Fail(401, "unauthorized");
            DateTime t = now();
            long ms = t.Ticks / TimeSpan.TicksPerMillisecond;
            long prev;
            bool had = lastRegisterMs.TryGetValue(uid, out prev);
            lastRegisterMs[uid] = ms;
            if (had && ms - prev < 1000) return ApiResult.Fail(429, "rate_limited");
            if (lastRegisterMs.Count > 50000) lastRegisterMs.Clear();

            PlayerDoc p = await store.GetPlayerAsync(uid);
            if (p == null || string.IsNullOrWhiteSpace(p.DisplayName)) return ApiResult.Fail(404, "no_profile");
            Limits lim = await LimitsAsync();
            string wk = WeekMath.WeekKey(t);
            bool created = await store.EnsureTotalsAsync(wk, uid, PidOf(uid), p.DisplayName, p.AvatarUrl, t, WeekMath.WeekEndUtc(t).AddDays(lim.RetentionDays));
            if (created)
                foreach (string board in Boards.All)
                {
                    BoardDoc b = await store.GetBoardAsync(wk, board);
                    bool room = b == null || b.Entries == null || b.Entries.Count < lim.BoardSize;   // a full board has 100 scorers or better ahead of a zero row
                    bool stale = b == null || (t - b.RebuiltAt).TotalSeconds >= lim.BoardRebuildSeconds;
                    if (room && stale) await store.RebuildBoardAsync(wk, board, lim, t, false);
                }
            return ApiResult.Ok(new { registered = true, created, weekKey = wk, pid = PidOf(uid) });
        }

        // ------------------------------------------------------------------ GET /my-week

        public async Task<ApiResult> MyWeekAsync(string uid, bool withSlots, bool withPrizes)
        {
            Limits lim = await LimitsAsync();
            DateTime t = now();
            string weekKey = WeekMath.WeekKey(t);
            PlayerWeek w = await store.GetPlayerWeekAsync(weekKey, uid, withSlots);
            object breakdown = withSlots ? await BreakdownViewAsync(weekKey, uid, w) : null;
            var ranks = new List<RankInfo>();
            foreach (string board in Boards.All)
            {
                long crowns = w.Totals == null ? 0 : w.Totals.Get(board);
                int rank = 0;
                if (w.Totals != null) rank =(int)(1 + await store.CountAheadAsync(weekKey, board, crowns, w.Totals.At(board)));
                ranks.Add(new RankInfo { Board = board, Crowns = crowns, Rank = rank, EntryLimit = lim.EntryLimit(board), ReachedLimit = crowns >= lim.EntryLimit(board) });
            }
            List<object> pending = withPrizes ? await PendingPrizesAsync(uid, lim, t) : null;
            return ApiResult.Ok(new
            {
                weekKey, pid = PidOf(uid), weekEndsAt = WeekMath.WeekEndUtc(t), serverTime = t,
                totals = w.Totals == null ? new { overall = 0L, levels = 0L, endless = 0L } : new { overall = w.Totals.Overall, levels = w.Totals.Levels, endless = w.Totals.Endless },
                ranks,
                // Crown of an Endless / Time Attack slot is the SUM of its counted runs, listed in "runs" (best first; null for a level slot); floors, hero and score are those of the best run
                slots = withSlots ? w.Slots.ConvertAll(s => (object)new { s.SlotId, s.Crown, s.Floors, s.HeroId, s.Mode, s.Score, at = ToUnix(s.At), runs = RunsView(s) }) : null,
                breakdown,
                pendingPrizes = pending
            });
        }

        static long ToUnix(DateTime t) { return new DateTimeOffset(DateTime.SpecifyKind(t, DateTimeKind.Utc)).ToUnixTimeSeconds(); }

        /// <summary>The counted runs of an Endless / Time Attack slot for GET /my-week (an old document without a list is one run); null for a level slot.</summary>
        static List<object> RunsView(SlotDoc s)
        {
            if (!SlotMath.CountsTopRuns(s.Board)) return null;
            return SlotMath.RunsOf(s).ConvertAll(r => (object)new { crown = r.Crown, floors = r.Floors, score = r.Score, heroId = r.HeroId ?? "", at = ToUnix(r.At) });
        }

        /// <summary>A replay-verified slot as a display slot: an Endless / Time Attack slot carries its counted runs as parts (crown = their sum).</summary>
        static WeekSlotInfo VerifiedSlot(SlotDoc s)
        {
            var v = new WeekSlotInfo { SlotId = s.SlotId, Crown = s.Crown, Floors = s.Floors, Mode = s.Mode, HeroId = s.HeroId ?? "", Score = s.Score, At = ToUnix(s.At), ReceivedAt = ToUnix(s.At), Verified = true };
            if (SlotMath.CountsTopRuns(s.Board))
                v.Parts = SlotMath.RunsOf(s).ConvertAll(r => new WeekSlotPart { Crown = r.Crown, Floors = r.Floors, Score = r.Score, At = ToUnix(r.At), HeroId = string.IsNullOrEmpty(r.HeroId) ? null : r.HeroId });
            return v;
        }

        static object Project(WeekSlotInfo s)
        {
            return new
            {
                id = s.SlotId, crown = s.Crown, floors = s.Floors, mode = s.Mode, hero = s.HeroId ?? "", score = s.Score, combo = s.Combo, chains = s.Chains, at = s.At, ra = s.ReceivedAt, verified = s.Verified,
                parts = s.Parts == null ? null : s.Parts.ConvertAll(p => (object)new { crown = p.Crown, floors = p.Floors, score = p.Score, combo = p.Combo, chains = p.Chains, at = p.At })
            };
        }

        // ------------------------------------------------------------------ crown calculation (breakdown): display only, owner 2026-11-17

        /// <summary>
        /// What GET /my-week?slots=1 shows as the player's calculation: the display list the phone uploaded, with the service's own replay results laid over it (the service's numbers win for every slot that has one; a slot
        /// without a replay result keeps the uploaded numbers, the newer version having won when the upload was merged). Reads ranking data, writes nothing.
        /// </summary>
        async Task<object> BreakdownViewAsync(string weekKey, string uid, PlayerWeek w)
        {
            BreakdownDoc doc = await store.GetBreakdownAsync(weekKey, uid);
            var verified = new List<WeekSlotInfo>(w.Slots.Count);
            foreach (SlotDoc s in w.Slots) verified.Add(VerifiedSlot(s));
            List<WeekSlotInfo> merged = BreakdownMerge.ApplyVerified(BreakdownCodec.Read(doc == null ? null : doc.SlotsJson), verified);
            return new { weekKey, receivedAt = doc == null ? 0L : ToUnix(doc.ReceivedAt), slots = merged.ConvertAll(Project) };
        }

        /// <summary>One counted run of an uploaded Endless / Time Attack slot (owner 2026-11-22: up to three per slot).</summary>
        public sealed class BreakdownPartIn { public long Crown { get; set; } public int Floors { get; set; } public int Score { get; set; } public int Combo { get; set; } public int[] Chains { get; set; } public long At { get; set; } }
        public sealed class BreakdownSlotIn
        {
            public string Id { get; set; } public long Crown { get; set; } public int Floors { get; set; } public int Score { get; set; } public int Combo { get; set; } public int[] Chains { get; set; } public long At { get; set; }
            /// <summary>Endless / Time Attack slots: the counted runs (the slot's own numbers are then ignored). Missing = the slot is one run (an app from before the top-3 rule).</summary>
            public List<BreakdownPartIn> Parts { get; set; }
        }
        public sealed class BreakdownRequest { public string WeekKey { get; set; } public List<BreakdownSlotIn> Slots { get; set; } }

        readonly ConcurrentDictionary<string, long> lastBreakdownMs = new ConcurrentDictionary<string, long>();

        /// <summary>
        /// POST /sync-breakdown: the phone uploads its own crown calculation of the CURRENT week (per slot: floors, score = floors + chain squares, chains, crown, time) and gets the merged cloud version back, so both sides hold the
        /// latest. Per slot the newer version wins; the phone's clock is not trusted (times are clamped to [week start, now], the crown is recomputed from the score, the service stamps its own receipt time).
        /// DISPLAY ONLY: this call reads and writes only weeks/{week}/breakdowns/{uid}; ranks, totals, boards, entry limits and prizes never use it (they come from the replay-verified slots). uid from the token only. Idempotent.
        /// </summary>
        public async Task<ApiResult> SyncBreakdownAsync(string uid, BreakdownRequest req)
        {
            if (string.IsNullOrEmpty(uid)) return ApiResult.Fail(401, "unauthorized");
            DateTime t = now();
            string wk = WeekMath.WeekKey(t);
            if (req == null || string.IsNullOrEmpty(req.WeekKey)) return ApiResult.Fail(400, "bad_request");
            if (req.WeekKey != wk) return ApiResult.Fail(409, "week_mismatch", wk);
            if (req.Slots != null && req.Slots.Count > BreakdownMerge.MaxSlots) return ApiResult.Fail(400, "too_many_slots");
            long ms = t.Ticks / TimeSpan.TicksPerMillisecond;
            long prev;
            bool had = lastBreakdownMs.TryGetValue(uid, out prev);
            lastBreakdownMs[uid] = ms;
            if (had && ms - prev < 1000) return ApiResult.Fail(429, "rate_limited");
            if (lastBreakdownMs.Count > 50000) lastBreakdownMs.Clear();

            Limits lim = await LimitsAsync();
            var raw = new List<WeekSlotInfo>(req.Slots == null ? 0 : req.Slots.Count);
            if (req.Slots != null)
                foreach (BreakdownSlotIn s in req.Slots)
                {
                    if (s == null) continue;
                    var slot = new WeekSlotInfo { SlotId = s.Id, Crown = s.Crown, Floors = s.Floors, Score = s.Score, Combo = s.Combo, Chains = s.Chains, At = s.At };
                    if (s.Parts != null && s.Parts.Count > 0)
                    {
                        slot.Parts = new List<WeekSlotPart>(Math.Min(s.Parts.Count, BreakdownMerge.MaxPartsRead));
                        foreach (BreakdownPartIn p in s.Parts)
                        {
                            if (slot.Parts.Count >= BreakdownMerge.MaxPartsRead) break;   // Sanitize keeps the best three of what it reads
                            if (p != null) slot.Parts.Add(new WeekSlotPart { Crown = p.Crown, Floors = p.Floors, Score = p.Score, Combo = p.Combo, Chains = p.Chains, At = p.At });
                        }
                    }
                    raw.Add(slot);
                }
            List<WeekSlotInfo> upload = BreakdownMerge.Sanitize(raw, ToUnix(t), ToUnix(WeekMath.WeekStartUtc(t)), true);
            BreakdownDoc doc = await store.MergeBreakdownAsync(wk, uid, upload, t, WeekMath.WeekEndUtc(t).AddDays(lim.RetentionDays));
            List<WeekSlotInfo> slots = BreakdownCodec.Read(doc.SlotsJson);
            return ApiResult.Ok(new { weekKey = wk, receivedAt = ToUnix(t), count = slots.Count, slots = slots.ConvertAll(Project) });
        }

        // ------------------------------------------------------------------ prizes

        /// <summary>Closed weeks inside the claim window where the player has a paid rank: the board is frozen (final) on first look.</summary>
        async Task<List<object>> PendingPrizesAsync(string uid, Limits lim, DateTime t)
        {
            var result = new List<object>();
            string pid = PidOf(uid);
            DateTime start = WeekMath.WeekStartUtc(t);
            int weeks = (lim.ClaimWindowDays + 6) / 7;
            for (int back = 1; back <= weeks; back++)
            {
                string wk = WeekMath.WeekKey(start.AddDays(-7 * back));
                foreach (string board in Boards.All)
                {
                    BoardDoc b = await store.RebuildBoardAsync(wk, board, lim, t, true);   // no-op when already final
                    BoardEntry e = b.Entries == null ? null : b.Entries.Find(x => x.Pid == pid);
                    if (e == null) continue;
                    PrizeItems p = ResolveFrozen(b, e);
                    if (p.IsEmpty) continue;
                    ClaimDoc c = await store.GetClaimAsync(ClaimIds.Make(wk, board, uid));
                    result.Add(new { weekKey = wk, board, rank = e.Rank, crowns = e.Crowns, prize = p, state = c == null ? "open" : c.State });
                }
            }
            return result;
        }

        /// <summary>Prize with the limits that were frozen into the board when it closed (a later config change never changes a past week).</summary>
        static PrizeItems ResolveFrozen(BoardDoc b, BoardEntry e)
        {
            var frozen = new Limits { TopThreeFactorPercent = b.TopThreeFactorPercent == 0 ? 150 : b.TopThreeFactorPercent };
            if (b.Board == Boards.Overall) frozen.OverallEntryLimit = b.LimitUsed;
            else if (b.Board == Boards.Levels) frozen.LevelsEntryLimit = b.LimitUsed;
            else frozen.EndlessEntryLimit = b.LimitUsed;
            return Prizes.Resolve(frozen, b.Board, e.Rank, e.Crowns);
        }

        public sealed class ClaimRequest { public string WeekKey { get; set; } public string Board { get; set; } public bool Ack { get; set; } }

        /// <summary>
        /// POST /claim-prize. First call (Ack false): verifies the closed week, the player's frozen rank and the entry limits, creates prizeClaims/{weekKey}_{board}_{uid} in one transaction and returns the prize
        /// (grant true). Repeating the call while the claim is still "issued" returns the same prize again (the app may have crashed before saving it). With Ack true the app confirms it saved the prize and the claim
        /// becomes "granted"; from then on every call returns grant false. One claim per (week, board, player), ever.
        /// </summary>
        public async Task<ApiResult> ClaimPrizeAsync(string uid, ClaimRequest req)
        {
            Limits lim = await LimitsAsync();
            DateTime t = now();
            DateTime start;
            if (req == null || !Boards.IsValid(req.Board) || !WeekMath.TryStartOf(req.WeekKey, out start)) return ApiResult.Fail(400, "bad_request");
            string claimId = ClaimIds.Make(req.WeekKey, req.Board, uid);

            if (req.Ack)
            {
                ClaimDoc a = await store.AckClaimAsync(claimId, uid, t);
                return a == null ? ApiResult.Fail(404, "no_claim") : ApiResult.Ok(new { state = a.State, grant = false });
            }
            if (start.AddDays(7) > t) return ApiResult.Fail(409, "week_open");
            if (start.AddDays(7 + lim.ClaimWindowDays) < t) return ApiResult.Fail(410, "claim_window_closed");

            BoardDoc b = await store.RebuildBoardAsync(req.WeekKey, req.Board, lim, t, true);   // freezes the board on the first look
            string pid = PidOf(uid);
            BoardEntry e = b.Entries == null ? null : b.Entries.Find(x => x.Pid == pid);
            if (e == null) return ApiResult.Fail(403, "not_ranked");
            PrizeItems p = ResolveFrozen(b, e);
            if (p.IsEmpty) return ApiResult.Fail(403, "not_eligible", "rank " + e.Rank + ", crowns " + e.Crowns);

            ClaimDoc claim = await store.CreateClaimIfAbsentAsync(new ClaimDoc
            {
                Uid = uid, WeekKey = req.WeekKey, Board = req.Board, Rank = e.Rank, Crowns = e.Crowns, State = "issued", CreatedAt = t,
                Bundles = p.Bundles, GoldChests = p.GoldChests, IronChests = p.IronChests, PowerUps = p.PowerUps, Coins = p.Coins,
                ExpireAt = start.AddDays(7).AddDays(lim.RetentionDays)
            });
            return ApiResult.Ok(new { claimId, state = claim.State, grant = claim.State == "issued", rank = claim.Rank, crowns = claim.Crowns, prize = claim.Items });
        }

        // ------------------------------------------------------------------ POST /delete-my-entries

        /// <summary>
        /// "Reset progress" in the app: removes every score of the caller (their slots, weekly totals and uploaded crown calculation in all weeks) and takes them out of the open weeks' boards (rebuilt without them).
        /// Closed (final) boards are frozen for prizes and stay as they are until their retention expires; the profile name and prize claims are kept. Idempotent: a second call deletes nothing.
        /// uid comes from the verified token only, so a player can only delete their own entries.
        /// </summary>
        public async Task<ApiResult> DeleteMyEntriesAsync(string uid)
        {
            if (string.IsNullOrEmpty(uid)) return ApiResult.Fail(401, "unauthorized");
            Limits lim = await LimitsAsync();
            DateTime t = now();
            DeletedEntries d = await store.DeletePlayerEntriesAsync(uid);
            foreach (string wk in d.WeekKeys)
                foreach (string board in Boards.All)
                    await store.RebuildBoardAsync(wk, board, lim, t, false);   // a final board is returned unchanged by the store
            return ApiResult.Ok(new { deleted = true, slots = d.Slots, totals = d.Totals, breakdowns = d.Breakdowns, weeks = d.WeekKeys.Count });
        }

        // ------------------------------------------------------------------ admin (Cloud Scheduler, X-Admin-Key)

        /// <summary>Rebuilds the current week's three boards (safety net behind the on-write rebuild) and freezes last week's.</summary>
        public async Task<ApiResult> AdminTickAsync()
        {
            Limits lim = await LimitsAsync();
            DateTime t = now();
            string cur = WeekMath.WeekKey(t), prev = WeekMath.WeekKey(WeekMath.WeekStartUtc(t).AddDays(-7));
            foreach (string board in Boards.All)
            {
                await store.RebuildBoardAsync(cur, board, lim, t, false);
                await store.RebuildBoardAsync(prev, board, lim, t, true);
            }
            return ApiResult.Ok(new { rebuilt = cur, finalized = prev });
        }
    }
}
