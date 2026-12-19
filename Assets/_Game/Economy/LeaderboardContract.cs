using System;
using System.IO;
using System.IO.Compression;
using System.Security.Cryptography;
using System.Text;

namespace FluffyClimbers.Economy
{
    /// <summary>
    /// GENERIC CORE shared by the game client and the leaderboard service (the service project links this file, never copies it): everything that has to be identical on both sides of the wire. The board ids, the run
    /// kinds, the slot id format, the rules version, the paid ranks and prize counts, and the save backup packing (format number, size limits, gzip, SHA-256). The week key lives in <see cref="WeekKeys"/>, also shared.
    /// Hooks: none; a game with other boards changes the constants and the prize table here once. Wire formats and values are unchanged by the move (the old per-side copies now forward here). Pure, no Unity types.
    /// </summary>
    public static class LeaderboardContract
    {
        /// <summary>
        /// Rules version of the simulation this build runs; the service replays only versions it knows. Bump with the simulation, then redeploy the service with the same number. 3 = owner Final Change 2 (2026-11-23): hero stat bands,
        /// per-copy rolled powers and the region penalty; 4 = Final Changes 5 and 6; 5 = Region 3 funnel removed (2026-11-27); 6 = hero rules and level layouts of 2026-11-28; 7 = revive rules, platform behaviour and the width and gap ramp
        /// of 2026-11-30; 8 = Final Bug 5; 9 = Final Bug 6 (2026-12-02); 10 = Quick Fixes 1 (2026-12-04); 11 = Quick Fixes 2 (2026-12-06); 12 = Quick Fixes 3 (2026-12-10): pagoda ridge, dragonfly dart, mirror leaf from 3 u; 13 = SIM-15 (2026-12-16); 14 = slower Rival Race ghost, 32/37/42/60/70 (2026-12-17).
        /// </summary>
        public const int SimVersion = 15;

        /// <summary>First rules version whose failed (goal not reached) level runs count on the weekly boards (owner 2026-12-19). 15 = failed level runs count; the replay itself is unchanged from 14.</summary>
        public const int FailedLevelRunsFromVersion = 15;

        // ---- boards and run kinds ----

        public const string BoardOverall = "overall", BoardLevels = "levels", BoardEndless = "endless";
        public static readonly string[] BoardIds = { BoardOverall, BoardLevels, BoardEndless };
        public static bool IsBoard(string b) { return b == BoardOverall || b == BoardLevels || b == BoardEndless; }

        public const string KindLevel = "level", KindEndless = "endless", KindTimeAttack = "timeattack";

        /// <summary>The board a run kind counts on: campaign levels on Levels, Endless and Time Attack on Endless.</summary>
        public static string BoardOfKind(string kind) { return kind == KindLevel ? BoardLevels : BoardEndless; }

        // ---- slot ids: the unit whose best crown of the week counts ----

        public static string LevelSlot(string levelId, int mode) { return "c." + levelId + "." + mode; }
        public static string EndlessSlot(string regionId, int mode) { return "e." + regionId + "." + mode; }
        public static string TimeAttackSlot(string regionId, int mode) { return "t." + regionId + "." + mode; }

        // ---- weekly prizes (owner decision 2026-11-12; the service decides what is really paid, the game shows the same table) ----

        /// <summary>Ranks 1 to this number win a prize.</summary>
        public const int PaidRanks = 10;

        /// <summary>Item counts of one weekly prize.</summary>
        public struct PrizeCounts
        {
            public int Bundles, GoldChests, IronChests, PowerUps, Coins;
        }

        /// <summary>Prize of a board and rank (1-based), ignoring eligibility. Ranks outside 1..PaidRanks get nothing.</summary>
        public static PrizeCounts PrizeFor(string board, int rank)
        {
            var p = new PrizeCounts();
            if (rank < 1 || rank > PaidRanks) return p;
            if (board == BoardOverall)
            {
                if (rank == 1) { p.Bundles = 1; p.GoldChests = 1; }
                else if (rank == 2) { p.Bundles = 1; p.IronChests = 1; }
                else if (rank == 3) p.GoldChests = 1;
                else { p.IronChests = 1; p.PowerUps = 2; }
                return p;
            }
            if (rank == 1) { p.GoldChests = 1; p.PowerUps = 3; }
            else if (rank == 2) p.GoldChests = 1;
            else if (rank == 3) { p.IronChests = 1; p.PowerUps = 2; }
            else { p.Coins = 4500; p.PowerUps = 1; }   // owner 2026-12-19: coins x1.5 (was 3000)
            return p;
        }
    }

    /// <summary>
    /// GENERIC CORE shared by the game and the service: how a save backup is packed on the wire (format 1 = gzip of the UTF-8 save envelope, a lowercase hex SHA-256 of the gzip, size limits). The game packs and checks with
    /// these functions before it uploads; the service checks the same limits and the same checksum before it stores. Pure, no Unity types.
    /// </summary>
    public static class SaveBackupFormat
    {
        /// <summary>Layout of the stored bytes: 1 = gzip of the UTF-8 SaveEnvelope JSON (the very bytes SaveSync.Serialize writes to Play Games).</summary>
        public const int Format = 1;
        /// <summary>The service refuses a larger gzip (a Firestore document is at most 1 MiB, other fields included).</summary>
        public const int MaxGzBytes = 900000;
        /// <summary>Largest save that is unpacked (zip-bomb guard, the same on both sides).</summary>
        public const int MaxJsonBytes = 16 * 1024 * 1024;

        /// <summary>gzip of the envelope bytes; null when empty.</summary>
        public static byte[] Gzip(byte[] envelopeBytes)
        {
            if (envelopeBytes == null || envelopeBytes.Length == 0) return null;
            using (var ms = new MemoryStream())
            {
                using (var z = new GZipStream(ms, CompressionMode.Compress, true)) z.Write(envelopeBytes, 0, envelopeBytes.Length);
                return ms.ToArray();
            }
        }

        /// <summary>The unpacked envelope bytes, or null for empty, corrupt or too large data (never throws).</summary>
        public static byte[] Gunzip(byte[] gz)
        {
            if (gz == null || gz.Length == 0) return null;
            try
            {
                using (var src = new MemoryStream(gz))
                using (var z = new GZipStream(src, CompressionMode.Decompress))
                using (var dst = new MemoryStream())
                {
                    var buf = new byte[16384];
                    int n;
                    while ((n = z.Read(buf, 0, buf.Length)) > 0)
                    {
                        if (dst.Length + n > MaxJsonBytes) return null;
                        dst.Write(buf, 0, n);
                    }
                    return dst.Length == 0 ? null : dst.ToArray();
                }
            }
            catch (Exception) { return null; }
        }

        /// <summary>Lowercase hex SHA-256.</summary>
        public static string Sha256Hex(byte[] bytes)
        {
            using (var h = SHA256.Create())
            {
                byte[] d = h.ComputeHash(bytes);
                var sb = new StringBuilder(d.Length * 2);
                for (int i = 0; i < d.Length; i++) sb.Append(d[i].ToString("x2"));
                return sb.ToString();
            }
        }

        /// <summary>True when the gzip fits the service limit.</summary>
        public static bool FitsLimit(byte[] gz) { return gz != null && gz.Length > 0 && gz.Length <= MaxGzBytes; }
    }
}
