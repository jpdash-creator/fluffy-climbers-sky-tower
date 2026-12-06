using System.Collections.Generic;

namespace FluffyClimbers.Simulation
{
    /// <summary>
    /// Builds a complete campaign level (platforms, hazards, pickups) from a LevelSpec. Deterministic: the
    /// same spec and SimConfig give identical LevelData on every device. Three independent Rng streams
    /// (platforms, pickups, hazards) are derived from spec.Seed so changing coin density never moves a platform.
    /// Same row geometry as LevelGenerator (doc 08 section 4); see NOTES.md for the rules added on top.
    /// </summary>
    public static class LevelBuilder
    {
        private sealed class Ctx
        {
            public List<Platform> Plats;
            public Fx[] X, Y, W;
            public PlatformKind[] K;

            public void Add(int row, PlatformKind kind, Fx x, Fx y, Fx w, Fx amp, int period, int phase, int dir = 0)
            {
                Platform p = new Platform();
                p.Id = Plats.Count;
                p.Row = row;
                p.Kind = kind;
                p.X = x;
                p.Y = y;
                p.Width = w;
                p.Amplitude = amp;
                p.Period = period;
                p.Phase = phase;
                p.Dir = dir;
                Plats.Add(p);
                X[row] = x; Y[row] = y; W[row] = w; K[row] = kind;
            }
        }

        /// <summary>Rows kept free at the top for the final chunk when chunks are spliced at intervals.</summary>
        private const int ChunkEndReserve = 12;

        /// <summary>
        /// Balanced mode: the rows that carry the level's signature platform. Exactly round(share * free rows) of the generated rows (not chunk or
        /// hidden gem rows), picked by a seeded shuffle. Bounce kinds are never chained, so they take no row next to another bounce row or a chunk.
        /// </summary>
        private static bool[] PlanSignatureRows(LevelSpec spec, PlatformKind sigKind, int sigShare, int rows, bool[] locked, int gemRow)
        {
            Rng pr = new Rng(spec.Seed ^ 0x3C6EF372);
            List<int> cand = new List<int>(rows);
            for (int r = 1; r <= rows; r++) if (!locked[r] && r != gemRow) cand.Add(r);
            bool bounce = sigKind == PlatformKind.Bounce || sigKind == PlatformKind.BounceCap;
            // Bounce kinds are never chained, so the independent draws of a base layout end up at share / (1 + share), not at share: match that effective mix.
            int want = bounce ? (cand.Count * sigShare + (100 + sigShare) / 2) / (100 + sigShare) : (cand.Count * sigShare + 50) / 100;
            for (int i = cand.Count - 1; i > 0; i--)
            {
                int j = pr.Next(i + 1);
                int t = cand[i]; cand[i] = cand[j]; cand[j] = t;
            }
            bool[] pick = new bool[rows + 3];
            int got = 0;
            for (int i = 0; i < cand.Count && got < want; i++)
            {
                int r = cand[i];
                // Never in the last three rows: a bounce flight right below the goal row overshoots it (found by the random layout bot proof).
                // Nor within two rows of the hidden gem row: arriving on the gem platform from a bounce flight (bounce, gem, bounce) was unsolvable.
                if (bounce && (r > rows - 3 || (gemRow > 0 && r >= gemRow - 2 && r <= gemRow + 2) || pick[r - 1] || pick[r + 1] || locked[r - 1] || locked[r + 1])) continue;
                pick[r] = true;
                got++;
            }
            return pick;
        }

        private static int PercentLerp(int easy, int hard, Fx d)
        {
            return Fx.Lerp(Fx.FromInt(easy), Fx.FromInt(hard), d).FloorToInt();
        }

        private static bool Overlaps(bool[] locked, int from, int to)
        {
            for (int r = from; r <= to; r++) if (r >= 0 && r < locked.Length && locked[r]) return true;
            return false;
        }

        /// <summary>Largest allowed gap above or below a platform of width w: full jump height from 3.2 wide, shrinking to 55 percent at 1.5 wide.</summary>
        public static Fx SmallPlatformGapCap(Fx maxGap, Fx w)
        {
            Fx full = Fx.FromRatio(32, 10), tiny = Fx.FromRatio(15, 10);
            if (w >= full) return maxGap;
            if (w <= tiny) return maxGap * 55 / 100;
            Fx t = (w - tiny) / (full - tiny);              // 0..1
            return maxGap * (55 + (Fx.FromInt(45) * t).FloorToInt()) / 100;
        }

        /// <summary>SmallPlatformGapCap of a laid-out level or tower (owner 2026-12-01): next to a platform of 2 u or wider the cap is at least LayoutSpec.SmallGapCapCenti (3.7 u).</summary>
        public static Fx LayoutGapCap(Fx maxGap, Fx w)
        {
            Fx cap = SmallPlatformGapCap(maxGap, w);
            if (w < Fx.FromInt(2)) return cap;
            return Fx.Max(cap, Fx.Min(maxGap, Fx.FromRatio(LayoutSpec.SmallGapCapCenti, 100)));
        }

        /// <summary>
        /// Stack rule (owner report 2026-10-20): at most MaxPerWindow platforms (any x, any kind) with surfaces inside one WindowHeight tall
        /// window. The builder adds optional platforms (dense extras, second platform, hidden gem side platform) only while the window
        /// ending at the new platform holds at most MaxPerWindow - 2 others, which keeps one slot free for the next spine platform.
        /// </summary>
        public static readonly Fx WindowHeight = Fx.FromInt(3);
        public const int MaxPerWindow = 4;

        private static int CountInWindow(List<Platform> plats, Fx y)
        {
            int n = 0;
            for (int i = plats.Count - 1; i >= 0; i--)
            {
                Fx py = plats[i].Y;
                if (py < y - WindowHeight) { if (py < y - WindowHeight - Fx.FromInt(5)) break; continue; }
                if (py <= y) n++;
            }
            return n;
        }

        private static bool OptionalPlatformFits(List<Platform> plats, Fx y)
        {
            return CountInWindow(plats, y) <= MaxPerWindow - 2;
        }

        public static LevelData Build(SimConfig cfg, LevelSpec spec)
        {
            int rows = spec.RowsFor();
            Fx d = spec.EffectiveDifficulty(cfg);   // levels 3 to 15 ramp up in every region (doc 24)
            Fx screen = cfg.ScreenWidth;
            Fx half = cfg.PlayerHalfWidth;
            Fx maxGap = cfg.LayoutMaxJumpHeight() * 9 / 10;
            int idx = spec.LevelIndex;
            Rng rng = new Rng(spec.Seed);

            // ---- template: signature platform share by level (doc 08 section 6) ----
            PlatformKind sigKind = idx >= 3 ? SignatureKinds.PlatformFor(spec.Signature) : PlatformKind.Normal;
            int sigShare = 0;
            if (sigKind != PlatformKind.Normal)
            {
                if (idx == 3) sigShare = cfg.SignatureIntroPercent;
                else sigShare = PercentLerp(cfg.SignatureBasePercent, cfg.SignatureMaxPercent, d);
                if (sigShare > cfg.SignatureMaxPercent) sigShare = cfg.SignatureMaxPercent;
            }

            // ---- plan fixed-position elements: chunks, hidden gem, wave (the combo ladder and the Combo Gates ladders were removed 2026-11-26) ----
            bool[] locked = new bool[rows + 3];
            LevelData data = new LevelData();
            data.Rows = rows;

            // Sprint and Rest: every ShelterRows floors the spine platform is an 8 u shelter (a Normal platform of the shelter width; no special kind, no row mate).
            // Only on a level that carries the rule, so every other level keeps its layout and its golden hash bit for bit.
            bool sprintLevel = spec.SprintRest;
            if (sprintLevel) for (int r = 1; r <= rows; r++) if (SprintRestRules.IsShelterRow(cfg, r, rows)) locked[r] = true;

            int[] chunkAt = new int[rows + 3];
            for (int i = 0; i < chunkAt.Length; i++) chunkAt[i] = -1;
            List<Chunk> chunkList = new List<Chunk>();
            if (spec.FixedChunks != null && spec.FixedChunks.Length > 0)
            {
                int n = spec.FixedChunks.Length;
                int row = cfg.ChunkStartRow;
                int ci = 0;
                int lastEnd = 0;
                int guard = 0;
                while (guard++ < 64)
                {
                    Chunk ch = ChunkLibrary.Get(spec.FixedChunks[ci % n]);
                    ci++;
                    if (ch == null) { if (ci >= n && chunkList.Count == 0) break; continue; }
                    int len = ch.Rows.Length;
                    if (row + len > rows - ChunkEndReserve) break;
                    if (Overlaps(locked, row - 1, row + len))
                    {
                        row++;
                        ci--;
                        continue;
                    }
                    chunkAt[row] = chunkList.Count;
                    chunkList.Add(ch);
                    for (int r = row; r < row + len; r++) locked[r] = true;
                    lastEnd = row + len - 1;
                    row += len + cfg.ChunkInterval;
                }
                // plus one chunk at the end of the level ("final rows")
                Chunk fin = ChunkLibrary.Get(spec.FixedChunks[(ci > 0 ? ci - 1 : 0) % n]);
                if (fin != null)
                {
                    int start = rows - fin.Rows.Length + 1;
                    if (start > lastEnd + 3 && !Overlaps(locked, start - 1, rows + 1))
                    {
                        chunkAt[start] = chunkList.Count;
                        chunkList.Add(fin);
                        for (int r = start; r <= rows; r++) locked[r] = true;
                    }
                }
            }

            int gemRow = -1;
            // The hidden gem is the goal object of a FindHiddenGem level (economy review 2026-11-13: the level 8 bonus gem is gone).
            bool hiddenGemLevel = spec.Goal.Type == GoalType.FindHiddenGem;
            if (hiddenGemLevel)
            {
                gemRow = rows / 2;
                while (gemRow < rows - 3 && locked[gemRow]) gemRow++;
                if (locked[gemRow]) { gemRow = rows / 2; while (gemRow > 3 && locked[gemRow]) gemRow--; }
            }

            // Balanced mode (random attempt layouts, spec.AttemptSeed != 0): the SAME numbers as the level's own seed, but spread by a shuffle instead of
            // independent coin flips. The signature platforms (flowers, caps, drifters, gum) get exactly round(share * free rows) rows at random places,
            // and the layout patterns come out of a shuffled bag (every third block uses each pattern once), so two attempts of one level always hold
            // the same mix of special platforms and the same share of dense and zigzag stretches; only the places and sizes change.
            // Base layouts (AttemptSeed 0, golden hashes) keep the original independent draws, bit for bit.
            bool balanced = spec.AttemptSeed != 0;
            // Region special platforms (doc 24): when the region has a set of new platforms the level plans its special rows (the signature flower is
            // one of the options) with exact counts for the level, for the base layout and for every attempt seed.
            // Doc 25: every region with a signature (or a set of new platforms) ramps its special rows inside the level, from level 1 on.
            bool specials = !spec.Endless && (spec.Signature != SignatureKind.None || spec.ActiveNewPlatforms().Length > 0);
            PlatformKind[] specialPlan = specials ? SpecialPlatforms.Plan(cfg, spec, SignatureKinds.PlatformFor(spec.Signature), rows, locked, gemRow) : null;
            bool[] sigRow = !specials && balanced && sigShare > 0 ? PlanSignatureRows(spec, sigKind, sigShare, rows, locked, gemRow) : null;
            int prevDir = 0;
            Fx prevAmp = Fx.Zero;             // Final Change 6: the swing / dart length of the previous platform (Dragonfly Dart, Dewdrop Mirror Leaf)

            // Doc 25: 1.3 platforms per row = the spine platform of every row plus row mates on round(0.3 x rows) rows. The rows are drawn up front
            // (own Rng stream, so the count is the level's, whatever the attempt seed); a row mate that does not fit is carried to the next row.
            bool[] extraRow = new bool[rows + 3];
            int extraWanted = (rows * (cfg.PlatformsPerRowPercent - 100) + 50) / 100;
            {
                Rng er = new Rng(spec.Seed ^ 0x2545F491);
                List<int> cand = new List<int>(rows);
                for (int r = 2; r <= rows; r++) if (!locked[r] && r != gemRow) cand.Add(r);
                for (int i = cand.Count - 1; i > 0; i--) { int j = er.Next(i + 1); int t = cand[i]; cand[i] = cand[j]; cand[j] = t; }
                for (int i = 0; i < cand.Count && i < extraWanted; i++) extraRow[cand[i]] = true;
            }
            Rng exRng = new Rng(spec.Seed ^ 0x6C8E9CF5);
            int owed = 0;   // row mates still due: +1 on a planned row, -1 for every platform a row holds beside its spine (a clover twin and a mover's neighbour count too)
            int[] patternBag = new int[3];
            int patternBagPos = 3;

            bool wave = spec.Goal.Type == GoalType.SurviveWave;
            int waveStart = rows * cfg.WaveStartPercent / 100;
            int waveEnd = rows * cfg.WaveEndPercent / 100;
            if (wave) { data.WaveStartRow = waveStart; data.WaveEndRow = waveEnd; }

            // ---- platforms ----
            Ctx ctx = new Ctx();
            ctx.Plats = new List<Platform>(rows * 2 + 8);
            ctx.X = new Fx[rows + 1];
            ctx.Y = new Fx[rows + 1];
            ctx.W = new Fx[rows + 1];
            ctx.K = new PlatformKind[rows + 1];
            ctx.Add(0, PlatformKind.Normal, screen / 2, Fx.Zero, screen, Fx.Zero, 0, 0);

            Fx prevX = screen / 2, prevW = screen, y = Fx.Zero;
            PlatformKind prevKind = PlatformKind.Normal;

            Fx widthEasyLo = Fx.FromInt(6), widthEasyHi = Fx.FromInt(8);
            Fx widthHardLo = Fx.FromRatio(16, 10), widthHardHi = Fx.FromRatio(24, 10);
            Fx gapEasyLo = Fx.FromInt(2), gapEasyHi = Fx.FromInt(3);
            Fx gapHardLo = Fx.FromRatio(38, 10), gapHardHi = Fx.FromRatio(52, 10);
            Fx offEasyLo = Fx.Zero, offEasyHi = Fx.FromRatio(2, 5);
            Fx offHardLo = Fx.FromRatio(1, 5), offHardHi = Fx.FromRatio(9, 10);
            Fx jitterLo = Fx.FromRatio(85, 100), jitterHi = Fx.FromRatio(115, 100);
            Fx minWidth = Fx.FromRatio(14, 10);
            Fx maxWidth = Fx.FromRatio(95, 10);
            Fx hiddenGemX = Fx.Zero, hiddenGemY = Fx.Zero;
            bool hiddenGemPlaced = false;

            int rowNo = 1;
            int pattern = 0, patternLeft = 0;
            int jellyRun = -1;   // Final Change 6: position of the current row inside a Moon Jelly Chain (0 first pad, 1, 2), -1 when the row is no jelly pad
            while (rowNo <= rows)
            {
                // ---------- authored chunk ----------
                if (chunkAt[rowNo] >= 0)
                {
                    Chunk ch = chunkList[chunkAt[rowNo]];
                    bool flip = rng.Next(2) == 1;
                    Fx delta = Fx.Zero;
                    for (int i = 0; i < ch.Rows.Length; i++)
                    {
                        ChunkRow cr = ch.Rows[i];
                        Fx cgap = Fx.Min(Fx.FromRatio(cr.GapHundredths, 100), cfg.NormalGapMax);
                        if (spec.Layout != null) cgap = Fx.Min(spec.Layout.GapAt(rowNo + i, rows), cfg.NormalGapMax);   // a chunk keeps the level's ramp (only its positions and kinds are authored)
                        if (i == 0 && prevKind == PlatformKind.Sticky) cgap = Fx.Min(cgap, cfg.StickyNextGapMax);
                        bool cAfterBounce = i == 0 && PlatformKinds.IsBouncePad(prevKind);
                        if (cAfterBounce) cgap = Fx.Min(cgap, cfg.BounceNextGapMax);
                        Fx cw = Fx.FromRatio(cr.WidthTenths, 10);
                        if (spec.Layout != null) cw = spec.Layout.WidthAt(rowNo + i, rows);
                        Fx ax = Fx.FromRatio(cr.XPermille, 1000) * screen;
                        if (flip) ax = screen - ax;
                        Fx cx;
                        if (i == 0)
                        {
                            Fx jm1 = prevKind == PlatformKind.Sticky ? cfg.StickyJumpMultiplier : Fx.One;
                            Fx lim1 = cfg.LayoutMaxReachDx(cgap, jm1) * 6 / 10 + (prevW + cw) / 2 + half;
                            if (cAfterBounce) lim1 = Fx.Min(lim1, cfg.BounceNextDxMax + (prevW + cw) / 2);
                            cx = prevX + Fx.Clamp(ax - prevX, -lim1, lim1);
                            cx = Fx.Clamp(cx, cw / 2, screen - cw / 2);
                            delta = cx - ax;
                        }
                        else
                        {
                            cx = Fx.Clamp(ax + delta, cw / 2, screen - cw / 2);
                        }
                        y = y + cgap;
                        Fx camp = Fx.Zero;
                        int cper = 0, cph = 0;
                        if (cr.Kind == PlatformKind.Moving)
                        {
                            camp = Fx.Min(cfg.ChunkMovingAmplitude, Fx.Min(cx - cw / 2, screen - cw / 2 - cx));
                            if (camp < Fx.Zero) camp = Fx.Zero;
                            cper = cfg.ChunkMovingPeriod;
                            cph = (i * 47) % cper;
                        }
                        else if (cr.Kind == PlatformKind.Vanishing)
                        {
                            cph = (i * 53) % (cfg.VanishVisibleTicks + cfg.VanishHiddenTicks);
                        }
                        int chunkFrom = ctx.Plats.Count;
                        ctx.Add(rowNo + i, cr.Kind, cx, y, cw, camp, cper, cph);
                        SettleRow(cfg, ctx, chunkFrom, spec.Seed, cgap, false, Movers.AimsNextRow(prevKind), false, Fx.Zero);
                        prevX = ctx.X[rowNo + i]; prevW = cw; prevKind = cr.Kind;
                    }
                    rowNo += ch.Rows.Length;
                    continue;
                }

                // ---------- generated row ----------
                int row = rowNo;
                // Owner rules (2026-10-19): fixed easy ladder for the first rows, then the layout pattern changes every 6 to 10 rows
                // (about 15 seconds of climbing): ladder, dense patches of small platforms (some crumble), or a zigzag of mid-size ones.
                if (row > LevelGenerator.FixedRows && patternLeft <= 0)
                {
                    if (balanced)
                    {
                        if (patternBagPos >= 3)
                        {
                            patternBag[0] = 0; patternBag[1] = 1; patternBag[2] = 2;
                            for (int bi = 2; bi > 0; bi--) { int bj = rng.Next(bi + 1); int bt = patternBag[bi]; patternBag[bi] = patternBag[bj]; patternBag[bj] = bt; }
                            patternBagPos = 0;
                        }
                        pattern = patternBag[patternBagPos++];
                    }
                    else pattern = rng.Next(3);
                    patternLeft = rng.Range(6, 11);
                }
                patternLeft--;
                int rowPattern = row > LevelGenerator.FixedRows ? pattern : 0;
                Fx gap = rng.Range(Fx.Lerp(gapEasyLo, gapHardLo, d), Fx.Lerp(gapEasyHi, gapHardHi, d));
                if (spec.Layout != null) gap = spec.Layout.GapAt(row, rows);   // the level's ramp (the draw above stays, so the stream does not move)
                gap = Fx.Min(gap, cfg.NormalGapMax);
                if (prevKind == PlatformKind.Sticky) gap = Fx.Min(gap, cfg.StickyNextGapMax);
                bool afterBounce = PlatformKinds.IsBouncePad(prevKind) || prevKind == PlatformKind.MoonJellyChain;   // a jelly pad launches too: the row after it (and after the chain) stays close
                if (afterBounce) gap = Fx.Min(gap, cfg.BounceNextGapMax);

                PlatformKind kind = PlatformKind.Normal;
                if (specials) kind = specialPlan[row];
                else if (balanced) { if (sigRow != null && sigRow[row]) kind = sigKind; }
                else if (sigShare > 0 && row != gemRow && rng.Next(100) < sigShare) kind = sigKind;
                // Base layouts too (the balanced plan already has this rule): no bounce flight in the last three rows or around the hidden gem
                // (a bounce right below the goal row overshoots it; found by the bot proof when the level 3 to 15 ramp re-rolled lvl_002_06).
                if (!specials && !balanced && (kind == PlatformKind.Bounce || kind == PlatformKind.BounceCap) && SpecialPlatforms.Restricted(row, rows, gemRow)) kind = PlatformKind.Normal;
                // Bounce platforms are never chained: the landing speed on a bounce pad is set by the previous flight,
                // so two pads in a row would make the second one pure luck.
                if (afterBounce && PlatformKinds.IsBouncePad(kind)) kind = PlatformKind.Normal;
                bool shelterRow = sprintLevel && SprintRestRules.IsShelterRow(cfg, row, rows);
                if (shelterRow) kind = PlatformKind.Normal;

                Fx w = rng.Range(Fx.Lerp(widthEasyLo, widthHardLo, d), Fx.Lerp(widthEasyHi, widthHardHi, d));
                w = w * rng.Range(jitterLo, jitterHi);
                if (rowPattern == 1) w = rng.Range(Fx.Lerp(Fx.FromRatio(26, 10), Fx.FromRatio(15, 10), d), Fx.Lerp(Fx.FromRatio(32, 10), Fx.FromRatio(24, 10), d));
                else if (rowPattern == 2) w = rng.Range(Fx.FromRatio(28, 10), Fx.FromRatio(40, 10));
                w = Fx.Clamp(w, minWidth, maxWidth);
                if (spec.Layout != null) w = spec.Layout.WidthAt(row, rows);
                Fx plannedW = w;                                          // the width of the row's block: row mates take it too
                if (kind == PlatformKind.Moving && w > cfg.DriftMaxWidth) w = cfg.DriftMaxWidth;
                if (PlatformKinds.IsRegionNew(kind)) w = SpecialPlatforms.ConstrainWidth(cfg, kind, w, spec.LevelIndex);
                if (row == gemRow && w > Fx.FromRatio(35, 10)) w = Fx.FromRatio(35, 10);
                if (spec.Layout == null && extraRow[row] && w > Fx.FromInt(4) && kind != PlatformKind.FairyRing) w = Fx.FromInt(4);   // old draws only: a row with a mate keeps room for it. A ramped level never narrows its main path for a mate (owner 2026-11-30)
                if (shelterRow) w = cfg.ShelterWidth;                    // Sprint and Rest shelter: 8 u
                if (prevKind == PlatformKind.MoonJellyChain && kind != PlatformKind.MoonJellyChain && w < cfg.JellyExitMinWidth) w = cfg.JellyExitMinWidth;   // integration 2026-11-26: the landing after a chain's big flight is at least 3 u wide (a 2 u platform at a wall after the chain had no way on at the Insane setting)
                w = SnapWidth(w, kind);                                       // painted widths only; the final snap pass finds nothing left to change
                // Narrow platforms get smaller gaps so one jump always works (owner, 2026-10-20).
                gap = Fx.Min(gap, spec.Layout != null ? LayoutGapCap(maxGap, Fx.Min(w, prevW)) : SmallPlatformGapCap(maxGap, Fx.Min(w, prevW)));
                gap = SpecialPlatforms.ConstrainGap(cfg, kind, prevKind, gap);   // hive neighbours: room for the bob
                // Moon Jelly Chain (Final Change 6): the rows of pad 1 and pad 2 sit JellyGap1 (4.6 u) and JellyGap2 (5.8 u) above the pad below: only the stepped launches (x1.15, x1.30) reach them
                jellyRun = kind == PlatformKind.MoonJellyChain ? (prevKind == PlatformKind.MoonJellyChain ? jellyRun + 1 : 0) : -1;
                if (jellyRun >= 1) gap = jellyRun == 1 ? cfg.JellyGap1 : cfg.JellyGap2;
                else if (jellyRun == 0) gap = Fx.Min(gap, cfg.JellyEntryGapMax);
                y = y + gap;

                Fx jm = prevKind == PlatformKind.Sticky ? cfg.StickyJumpMultiplier : Fx.One;
                if (jellyRun >= 1) jm = cfg.JellyLaunchOf(jellyRun - 1);                  // the flight between two jelly pads is a launch
                if (prevKind == PlatformKind.UndertowPad) jm = cfg.UndertowReachFactor;   // layout rule only (Undertow Pad has no physics of its own since 2026-11-27; kept so layouts do not change)
                if (prevKind == PlatformKind.TeeterCap) jm = Fx.FromRatio(94, 100);   // Final Change 6: the fair jump from a Teeter Cap is x0.94 or better
                Fx offFrac = rng.Range(Fx.Lerp(offEasyLo, offHardLo, d), Fx.Lerp(offEasyHi, offHardHi, d));
                if (spec.Layout != null) offFrac = offFrac * spec.Layout.OffsetPercent / 100;
                Fx dx = offFrac * screen;
                Fx dxLimit = cfg.LayoutMaxReachDx(gap, jm) * 6 / 10 + (prevW + w) / 2 + half;
                if (afterBounce) dxLimit = Fx.Min(dxLimit, cfg.BounceNextDxMax + (prevW + w) / 2);
                if (prevKind == PlatformKind.MoonJellyChain) dxLimit = Fx.Min(dxLimit, cfg.JellyExitDxMax + (prevW + w) / 2);   // integration 2026-11-26: the flight after the last pad lands at most JellyExitDxMax beyond its edges (3.0 u layouts had no solution at the Insane setting)
                if (prevKind == PlatformKind.KelpTangle) dxLimit = Fx.Min(dxLimit, cfg.KelpNextDxMax + (prevW + w) / 2);   // integration 2026-11-25
                if (prevKind == PlatformKind.IncenseMistBank) dxLimit = Fx.Min(dxLimit, cfg.MistNextDxMax + (prevW + w) / 2);   // Final Change 6: a damped jump reaches less
                dx = Fx.Min(dx, dxLimit);
                if (jellyRun == 0) dx = Fx.Min(dx, cfg.JellyEntryDxMax);
                if (jellyRun >= 1) dx = Fx.Min(dx, cfg.JellyNextDxMax);   // chained pads sit close together: the stepped flight must land inside the chain window

                int dir = rng.Next(2) == 0 ? -1 : 1;
                Fx lo = w / 2, hi = screen - w / 2;
                if (rowPattern == 2)
                {
                    // Zigzag: sweep to the far side each row; the reach limit still bounds the distance.
                    dir = prevX < screen / 2 ? 1 : -1;
                    dx = Fx.Max(dx, spec.Layout != null ? screen / 3 * spec.Layout.OffsetPercent / 100 : screen / 3);
                    dx = Fx.Min(dx, dxLimit);
                }
                if (jellyRun >= 1) dx = Fx.Min(dx, cfg.JellyNextDxMax);   // (again after the zigzag sweep)
                if (jellyRun == 0) dx = Fx.Min(dx, cfg.JellyEntryDxMax);
                // the row after a clover pair is reachable from either home
                if (prevKind == PlatformKind.CloverSwap) dx = Fx.Min(dx, Fx.Max(Fx.Zero, dxLimit - prevAmp));   // a Clover Swap pair: prevX is its centre, prevAmp the half distance between the homes (2026-11-26)
                Fx x = prevX + dx * dir;
                if (x < lo || x > hi) x = prevX - dx * dir;
                x = Fx.Clamp(x, lo, hi);
                // After a dandelion the next platform sits where the arrow points (the launch carries the player sideways).
                if (prevKind == PlatformKind.Dandelion && prevDir != 0) x = SpecialPlatforms.DandelionNextX(cfg, ref rng, prevX, prevDir, w, screen);
                // After a licorice belt the next platform sits where the belt does not carry (toward the middle): the belt runs away from it.
                if (prevKind == PlatformKind.LicoriceBelt && prevDir != 0) x = SpecialPlatforms.BeltNextX(prevX, prevDir, dx, w, screen);
                // After a bamboo flick the next platform sits where the stalk flings you (toward the middle), FlickNextDxMin..Max away.
                if (prevKind == PlatformKind.BambooFlick && prevDir != 0) x = SpecialPlatforms.FlickNextX(cfg, ref rng, prevX, prevDir, w, screen);
                // After Dizzy Spores steering is locked: the next platform overlaps the spores, so a straight jump reaches it.
                if (prevKind == PlatformKind.DizzySpores) x = SpecialPlatforms.DizzyNextX(cfg, prevX, prevW, w, x, screen);
                // After a dragonfly dart the next platform sits over the dart path, reachable from the resting and from the darted position.
                if (prevKind == PlatformKind.DragonflyDart && prevDir != 0) x = SpecialPlatforms.DartNextX(prevX, prevDir, prevAmp, x, dxLimit, w, screen);

                // Clover Swap (2026-11-26): a PAIR of slabs on this row (homes x -/+ h), both inside the walls and within reach of the row below; the stack rule leaves room for the pair (at most one other platform in the window).
                // No pair fits = one lone clover slab (Amplitude 0).
                bool clover = false;
                Fx cloverH = Fx.Zero;
                if (kind == PlatformKind.CloverSwap)
                {
                    Fx cc = x, cw = w;
                    if (CountInWindow(ctx.Plats, y) <= MaxPerWindow - 3 && SpecialPlatforms.CloverPair(cfg, prevX, dxLimit - w / 2, screen, ref cc, ref cw, out cloverH)) { clover = true; x = cc; w = cw; }
                    // no pair fits here: the row keeps the kind (the special row count never depends on the seed) as ONE lone clover slab: Amplitude 0, so it never moves and lands like a Normal slab (the view shows it calm)
                }

                Fx amp = Fx.Zero;
                int period = 0, phase = 0, pdir = 0;
                if (clover)
                {
                    amp = cloverH * 2;   // Platform.Amplitude = the distance between the two homes
                }
                else if (PlatformKinds.IsRegionNew(kind))
                {
                    SpecialPlatforms.Params(cfg, ref rng, kind, x, Fx.Min(x - lo, hi - x), screen, out amp, out period, out phase, out pdir);
                    SpecialPlatforms.FinishParams(cfg, kind, x, w, screen, prevKind, ref amp, ref period, ref phase, ref pdir);   // dart length, mirror limit (Final Change 6)
                    x = SpecialPlatforms.FitSwing(kind, x, w, amp, screen, prevX, dxLimit);   // Ladybug / Turtle keep their whole path (never amplitude 0 at a wall)
                }
                else if (kind == PlatformKind.Moving)
                {
                    Fx room = Fx.Min(x - lo, hi - x);
                    Fx want = spec.Signature == SignatureKind.DriftingPlatforms
                        ? rng.Range(cfg.DriftAmplitudeMin, cfg.DriftAmplitudeMax)
                        : rng.Range(Fx.Half, Fx.One);
                    amp = want;   // the full drawn amplitude (owner 2026-11-25: a Moving platform at a wall got amplitude 0 and never moved); FitSwing moves it inward so the path fits
                x = SpecialPlatforms.FitSwing(kind, x, w, amp, screen, prevX, dxLimit);
                    period = 2 * rng.Range(90, 150);
                    phase = rng.Next(period);
                }
                else if (kind == PlatformKind.Vanishing) phase = rng.Next(cfg.VanishVisibleTicks + cfg.VanishHiddenTicks);
                int rowFrom = ctx.Plats.Count;
                if (extraRow[row]) owed++;
                if (clover)
                {
                    ctx.Add(row, kind, x - cloverH, y, w, amp, 0, 0, 0);   // member 0 (Phase 0): the left home
                    Platform mate = new Platform();
                    mate.Id = ctx.Plats.Count;
                    mate.Row = row;
                    mate.Kind = PlatformKind.CloverSwap;
                    mate.X = x + cloverH;   // member 1 (Phase 1): the right home
                    mate.Y = y;
                    mate.Width = w;
                    mate.Amplitude = amp;
                    mate.Phase = 1;
                    ctx.Plats.Add(mate);
                }
                else ctx.Add(row, kind, x, y, w, amp, period, phase, pdir);

                // One special per row (2026-12-02): only a plain row can give its side platform a kind, so on levels with a high special share the mates go to the plain rows.
                bool preferPlain = specials && SpecialPlatforms.UsesShare(spec) && spec.Layout.SpecialPercent >= PlainMateSharePercent;
                if (row == gemRow)
                {
                    // Side platform for the hidden gem: same row, reachable from the previous spine platform by the same rule.
                    Fx ws = cfg.HiddenGemPlatformWidth;
                    Fx sep = (w + ws) / 2 + Fx.FromRatio(5, 10);
                    Fx limS = cfg.LayoutMaxReachDx(gap, jm) * 6 / 10 + (prevW + ws) / 2 + half;
                    Fx xs = Fx.Zero;
                    bool found = false;
                    for (int t = 0; t < 4 && !found; t++)
                    {
                        Fx off = t < 2 ? sep : sep + Fx.One;
                        Fx cand = (t & 1) == 0 ? x + off : x - off;
                        cand = Fx.Clamp(cand, ws / 2, screen - ws / 2);
                        if (Fx.Abs(cand - x) >= sep - Fx.FromRatio(5, 100) && Fx.Abs(cand - prevX) <= limS && CountInWindow(ctx.Plats, y) <= MaxPerWindow - 1
                            && (!balanced || Fx.Abs(cand - prevX) >= (prevW + ws) / 2 + Fx.FromRatio(5, 10)))   // random layouts: the gem platform is not straight above the previous platform
                        {
                            xs = cand; found = true;
                        }
                    }
                    if (found)
                    {
                        ctx.Add(row, PlatformKind.Normal, xs, y, ws, Fx.Zero, 0, 0);
                        hiddenGemX = xs;
                        hiddenGemY = y + cfg.HiddenGemHeight;
                        data.HiddenGemOnSidePlatform = true;
                    }
                    else
                    {
                        hiddenGemX = x;
                        hiddenGemY = y + cfg.HiddenGemHeight;
                    }
                    hiddenGemPlaced = true;
                    data.HiddenGemRow = row;
                    data.HiddenGemX = hiddenGemX;
                }
                else if (!clover && !Movers.IsMover(kind) && (preferPlain ? (kind == PlatformKind.Normal ? owed > -PlainMateAdvance : owed >= SpecialMateDebt) : owed > 0))
                {
                    // Row mate (doc 25: 1.3 platforms per row). A mate that finds no spot stays owed and moves to a later row.
                    TryAddRowMate(ctx, ref exRng, row, y, x, w, kind == PlatformKind.SplittingPier ? Movers.PierGap(cfg, w) / 2 : amp, screen, spec.Layout != null ? plannedW : Fx.Zero);
                }

                SpecialPlatforms.OneSpecialPerRow(ctx.Plats, rowFrom);

                // The final form of the row (painted widths, mover paths and their neighbour) BEFORE the next row is placed: the next row is laid out from where this one really is.
                bool mayMate = row != gemRow && !locked[row] && owed > (preferPlain ? MoverMateDebt : -MateAdvance) && CountInWindow(ctx.Plats, y) <= MaxPerWindow - 2;
                SettleRow(cfg, ctx, rowFrom, spec.Seed, gap, mayMate, Movers.AimsNextRow(prevKind), row == gemRow, spec.Layout != null ? plannedW : Fx.Zero);
                owed -= ctx.Plats.Count - rowFrom - 1;
                if (clover) amp = cloverH;   // the next row is placed from the centre of the pair with the half distance as its swing (prevX, prevAmp)
                else
                {
                    Platform spine = ctx.Plats[rowFrom];
                    x = spine.X; amp = spine.Amplitude; pdir = spine.Dir;
                }

                prevX = x; prevW = w; prevKind = kind; prevDir = pdir; prevAmp = amp;
                rowNo++;
            }

            // Laid-out levels (owner 2026-12-01): the special share counts EVERY platform, so the side platforms get their kinds once all rows stand.
            if (specials && SpecialPlatforms.UsesShare(spec)) SpecialPlatforms.AssignSides(cfg, spec, SpecialPlatforms.Options(spec, SignatureKinds.PlatformFor(spec.Signature)), ctx.Plats, rows, gemRow);
            data.Platforms = ctx.Plats.ToArray();
            if (hiddenGemPlaced && data.HiddenGemOnSidePlatform)
            {
                // The gem floats over its side platform, which the snap pass may have moved (clamped to the walls or separated from the spine platform).
                for (int i = data.Platforms.Length - 1; i >= 0; i--)
                    if (data.Platforms[i].Row == data.HiddenGemRow) { hiddenGemX = data.Platforms[i].X; data.HiddenGemX = hiddenGemX; break; }
            }

            // ---- pickups ----
            data.Pickups = BuildPickups(cfg, spec, ctx, data.Platforms, rows, StarLimitRow(spec, rows, data.HiddenGemRow), d, hiddenGemPlaced, hiddenGemX, hiddenGemY);
            if (spec.Goal.Type == GoalType.SkyHoops && !spec.Endless) data.Pickups = AddRings(cfg, spec, data.Platforms, data.Pickups, rows, d);   // Sky Hoops: rings on the arcs of real jumps (own file part, RingPlacement)

            // ---- hazards ----
            data.Hazards = BuildHazards(cfg, spec, ctx, data.Platforms, data.Pickups, rows, d, wave, waveStart, waveEnd);
            if (spec.Goal.Type == GoalType.RivalRace && spec.GhostRowAtTick != null && spec.GhostRowAtTick.Length > 1) data.GhostRowAtTick = spec.GhostRowAtTick;   // Rival Race: the baked ghost path rides with the level data (and its hash)
            return data;
        }

        /// <summary>How many row mates a mover's neighbour may take ahead of the plan (about half of the movers share a row; the level still ends at 1.3 platforms per row).</summary>
        private const int MateAdvance = 2;

        /// <summary>Special share from which row mates go to plain rows first; how far plain rows may run ahead of the mate plan and how much debt a special row waits for.</summary>
        private const int PlainMateSharePercent = 50, PlainMateAdvance = 3, SpecialMateDebt = 6, MoverMateDebt = -3;

        /// <summary>
        /// Settles the row made of <c>ctx.Plats[from ..]</c>: painted widths, walls, air between its platforms, then the final mover paths (<see cref="Movers.FinishRow"/>).
        /// Heights do not change. Runs before the next row is placed. The hidden gem row keeps both platforms and has no mover pass.
        /// </summary>
        private static void SettleRow(SimConfig cfg, Ctx ctx, int from, int seed, Fx gap, bool mayMate, bool pinned, bool gemRow, Fx mateWidth)
        {
            List<Platform> list = ctx.Plats;
            int row = list[from].Row;
            SnapRow(cfg, list, from, gemRow);
            if (!gemRow)
            {
                Fx belowUp = Fx.Zero;
                for (int i = from - 1; i >= 0 && list[i].Row == row - 1; i--)
                {
                    Platform b = list[i];
                    Fx l, r, u, d;
                    Movers.Extent(cfg, in b, out l, out r, out u, out d);
                    if (u > belowUp) belowUp = u;
                }
                Movers.FinishRow(cfg, list, from, seed, gap, belowUp, mayMate, pinned, mateWidth);
            }
            for (int i = from; i < list.Count; i++) { Platform p = list[i]; p.Id = i; list[i] = p; }
            if (row >= 0 && row < ctx.X.Length) ctx.X[row] = list[from].X;
        }

        /// <summary>
        /// Adds one row mate (a Normal platform, one in five crumbles) beside the spine platform of <paramref name="row"/>: a painted width, clear of the
        /// spine platform (and of its whole swing) by MinRowGap + 0.3, inside the walls, only while the stack rule has room. False when no spot was found.
        /// </summary>
        private static bool TryAddRowMate(Ctx ctx, ref Rng rng, int row, Fx y, Fx x, Fx w, Fx amp, Fx screen, Fx rampWidth)
        {
            if (!OptionalPlatformFits(ctx.Plats, y)) return false;
            // Ramped levels (owner 2026-11-30): a mate has the width of the row's block (at most 4 u); only when that does not fit, the next narrower piece. Only its place is random.
            bool ramped = rampWidth > Fx.Zero;
            for (int attempt = 0; attempt < (ramped ? 32 : 14); attempt++)
            {
                Fx w2 = ramped ? RampMateWidth(rampWidth, attempt / 8) : SnapWidth(rng.Range(Fx.FromRatio(15, 10), Fx.FromRatio(40, 10)), PlatformKind.Normal);
                if (w2 <= Fx.Zero) break;
                Fx x2 = rng.Range(w2 / 2, screen - w2 / 2);
                if (Fx.Abs(x2 - x) < (w2 + w) / 2 + amp + MinRowGap + Fx.FromRatio(3, 10)) continue;
                Platform ex = new Platform();
                ex.Id = ctx.Plats.Count;
                ex.Row = row;
                ex.X = x2;
                ex.Y = y;
                ex.Width = w2;
                ex.Kind = rng.Next(100) < 20 ? PlatformKind.Crumble : PlatformKind.Normal;
                if (ex.Kind == PlatformKind.Crumble) ex.Width = SnapWidth(w2, PlatformKind.Crumble);
                ctx.Plats.Add(ex);
                return true;
            }
            return false;
        }

        /// <summary>The <paramref name="step"/>-th widest mate piece that is not wider than the row's block width (4, 3, 2, 1.5 u), zero past the last.</summary>
        private static Fx RampMateWidth(Fx rowWidth, int step)
        {
            for (int i = 0; i < 4; i++)
            {
                Fx c = i == 0 ? Fx.FromInt(4) : (i == 1 ? Fx.FromInt(3) : (i == 2 ? Fx.FromInt(2) : Fx.FromRatio(15, 10)));
                if (c > rowWidth) continue;
                if (step == 0) return c;
                step--;
            }
            return Fx.Zero;
        }

        // ------------------------------------------------------------------------------------------
        /// <summary>Platform widths the art has real, unscaled pieces for (owner, 2026-10-23: platforms are never stretched). The 10 unit floor stays.</summary>
        private static readonly int[] NormalWidthsTenths = { 15, 20, 30, 40, 60, 80 };
        private static readonly int[] SpecialWidthsTenths = { 20, 30, 40 };
        /// <summary>Taffy Stretch (doc 30 section 5): the narrow width every taffy is built with (SimConfig.TaffyMinWidth).</summary>
        private static readonly Fx TaffyNarrowWidth = Fx.FromRatio(24, 10);

        /// <summary>Painted widths (tenths of a unit) of the region 5 kinds: Flick 2 and 3, Lantern 2, 3 and 5, Koi 2, 3, 5 and 7, Swing Plank 2, 3, 4.5 and 6, Pagoda Ridge 2, 2.5, 3, 3.5 and 4.5, Mallet 3, 4.5 and 6, Log tracks 3 and 5; null for every other kind.</summary>
        private static int[] Region5WidthsTenths(PlatformKind kind)
        {
            switch (kind)
            {
                case PlatformKind.BambooFlick: return FlickWidthsTenths;
                case PlatformKind.LanternLift: return LanternWidthsTenths;
                case PlatformKind.KoiStone: return KoiWidthsTenths;
                case PlatformKind.SwingPlank: return PlankWidthsTenths;
                case PlatformKind.PagodaRidge: return RidgeWidthsTenths;
                case PlatformKind.MalletSmash: return MalletWidthsTenths;
                case PlatformKind.RollingLog: return LogWidthsTenths;
                case PlatformKind.PrayerScrollRunner: return ScrollWidthsTenths;   // Final Change 6, region 5
                case PlatformKind.ToriiLintel: return LintelWidthsTenths;
                case PlatformKind.IncenseMistBank: return MistWidthsTenths;
                case PlatformKind.WaterBambooTipper: return TipperWidthsTenths;
                default: return null;
            }
        }
        private static readonly int[] FlickWidthsTenths = { 20, 30 };
        private static readonly int[] LanternWidthsTenths = { 20, 30, 50 };
        private static readonly int[] KoiWidthsTenths = { 20, 30, 50, 70 };
        private static readonly int[] PlankWidthsTenths = { 20, 30, 45, 60 };
        private static readonly int[] RidgeWidthsTenths = { 20, 25, 30, 35, 45 };
        private static readonly int[] MalletWidthsTenths = { 30, 45, 60 };
        private static readonly int[] LogWidthsTenths = { 30, 50 };
        /// <summary>Final Change 6, region 5: Prayer Scroll Runner open 2, 3, 4.5, 6 u; Torii Lintel 3, 4.5, 6 u; Incense Mist Bank 2, 3, 4.5 u; Water Bamboo Tipper 2, 3, 4.5 u (each painted width is one baked piece).</summary>
        private static readonly int[] ScrollWidthsTenths = { 20, 30, 45, 60 };
        private static readonly int[] LintelWidthsTenths = { 30, 45, 60 };
        private static readonly int[] MistWidthsTenths = { 20, 30, 45 };
        private static readonly int[] TipperWidthsTenths = { 20, 30, 45 };

        /// <summary>Painted widths (tenths of a unit) of the Final Change 6 region 4 kinds: Melting Scoop 2, 3, 4, 6; Caramel Magnet 2, 3, 4; Sour Sprinkler Cannon 2, 3; Sugar Glass Ledge 3, 4, 6, 8; null for every other kind.</summary>
        private static int[] Region4NewWidthsTenths(PlatformKind kind)
        {
            switch (kind)
            {
                case PlatformKind.MeltingScoop: return ScoopWidthsTenths;
                case PlatformKind.CaramelMagnet: return MagnetWidthsTenths;
                case PlatformKind.SourSprinklerCannon: return SprinklerWidthsTenths;
                case PlatformKind.SugarGlassLedge: return GlassWidthsTenths;
                default: return null;
            }
        }
        private static readonly int[] ScoopWidthsTenths = { 20, 30, 40, 60 };
        private static readonly int[] MagnetWidthsTenths = { 20, 30, 40 };
        private static readonly int[] SprinklerWidthsTenths = { 20, 30 };
        private static readonly int[] GlassWidthsTenths = { 30, 40, 60, 80 };

        /// <summary>Painted widths (tenths of a unit) of the Final Change 6 region 3 kinds: Moon Jelly Chain 2, 3, 4; Splitting Pier 3, 4, 6, 8 (one baked pair of halves per width); Sea Foam Pad 2, 3, 4, 6, 8; null for every other kind (Undertow Pad uses the normal set).</summary>
        private static int[] Region3NewWidthsTenths(PlatformKind kind)
        {
            switch (kind)
            {
                case PlatformKind.MoonJellyChain: return JellyWidthsTenths;
                case PlatformKind.SplittingPier: return PierWidthsTenths;
                case PlatformKind.SeaFoamPad: return FoamWidthsTenths;
                default: return null;
            }
        }
        private static readonly int[] JellyWidthsTenths = { 20, 30, 40 };
        private static readonly int[] PierWidthsTenths = { 30, 40, 60, 80 };
        private static readonly int[] FoamWidthsTenths = { 20, 30, 40, 60, 80 };

        /// <summary>Snaps a width to the painted set of its kind (docs/16 section E): the campaign builder and the endless tower use the same set.</summary>
        public static Fx SnapWidth(Fx w, PlatformKind kind)
        {
            if (w >= Fx.FromInt(9)) return w;
            if (kind == PlatformKind.TaffyStretch) return TaffyNarrowWidth;   // one painted narrow piece (2.4 u); the wide pose is the breathing
            bool special = kind == PlatformKind.Crumble || kind == PlatformKind.Moving || kind == PlatformKind.TurtleShuttle || kind == PlatformKind.Bounce || kind == PlatformKind.BounceCap;
            int[] own = Region5WidthsTenths(kind);   // region 5 kinds have painted widths of their own (doc 30 section 15)
            if (own == null) own = Region4NewWidthsTenths(kind);   // Final Change 6: so do the four new region 4 kinds
            if (own == null) own = Region3NewWidthsTenths(kind);   // Final Change 6: and the new region 3 kinds
            int[] set = own != null ? own : (special ? SpecialWidthsTenths : NormalWidthsTenths);
            Fx best = Fx.FromRatio(set[0], 10);
            Fx bestDist = Fx.Abs(w - best);
            for (int i = 1; i < set.Length; i++)
            {
                Fx c = Fx.FromRatio(set[i], 10);
                Fx dist = Fx.Abs(w - c);
                if (dist <= bestDist) { best = c; bestDist = dist; }   // a tie goes to the wider piece
            }
            return best;
        }

        /// <summary>Platforms of one row that still have less than this much air between them after the separation pass (walls stopped the slide).</summary>
        private static readonly Fx TouchLimit = Fx.FromRatio(299, 1000);   // just under MinRowGap (0.3): an extra the walls left closer than the visible-air rule allows is dropped (Region2AuditTests)

        /// <summary>
        /// Painted widths for the row <c>plats[from ..]</c> (a wider piece and its swing stay inside the walls) and air between its platforms. Safety net for random
        /// layouts: an optional extra that the walls pinned against its row mate is dropped (extras are only choices, the spine platform always stays; the gem row keeps its side platform).
        /// </summary>
        private static void SnapRow(SimConfig cfg, List<Platform> plats, int from, bool keepExtras)
        {
            Fx screen = cfg.ScreenWidth;
            for (int i = from; i < plats.Count; i++)
            {
                Platform p = plats[i];
                Fx w = SnapWidth(p.Width, p.Kind);
                p.Width = w;
                Fx edge = w / 2 + (p.Kind == PlatformKind.Moving || p.Kind == PlatformKind.Ladybug || p.Kind == PlatformKind.OrbitCap || p.Kind == PlatformKind.TurtleShuttle || p.Kind == PlatformKind.TaffyStretch || p.Kind == PlatformKind.JellyWobble || p.Kind == PlatformKind.LanternLift || p.Kind == PlatformKind.SwingPlank || p.Kind == PlatformKind.DewdropMirrorLeaf ? p.Amplitude : Fx.Zero);
                p.X = Fx.Clamp(p.X, edge, screen - edge);
                plats[i] = p;
            }
            SeparateSameRowPlatforms(screen, plats, from);
            if (keepExtras) return;
            for (int j = from + 1; j < plats.Count; j++)
            {
                if (plats[j].Width >= Fx.FromInt(9)) continue;
                for (int i = j - 1; i >= from; i--)
                {
                    if (plats[i].Width >= Fx.FromInt(9)) continue;
                    Fx gap = Fx.Abs(plats[j].X - plats[i].X) - plats[i].Width / 2 - SwingOf(plats[i]) - plats[j].Width / 2 - SwingOf(plats[j]);
                    if (gap >= TouchLimit) continue;
                    plats.RemoveAt(j);
                    j--;
                    break;
                }
            }
        }

        /// <summary>Half-width of the path a platform sweeps beside its home x (its Amplitude), except for the two Clover Swap members: their Amplitude is the distance between the two homes and the pair only crosses itself, so they rest as plain slabs (2026-11-26).</summary>
        private static Fx SwingOf(Platform p)
        {
            if (p.Kind == PlatformKind.SplittingPier) return Fx.FromRatio(14, 10);   // the halves slide outward by half the gap (at most PierGap8 / 2)
            return p.Kind == PlatformKind.CloverSwap ? Fx.Zero : p.Amplitude;
        }

        /// <summary>Visible air kept between two platforms of one row, swing included (Region2AuditTests / PlatformSeparationTests: touching platforms read as one broken strip).</summary>
        public static readonly Fx MinRowGap = Fx.FromRatio(3, 10);

        /// <summary>
        /// Snapping widths to the painted set can close the gap the layout left between two platforms of the same row (hidden gem side platform,
        /// dense patch extras): the later platform of the row (never the spine one, which the pickups and bounce rules refer to) slides away until
        /// the gap is MinRowGap again, as far as the walls allow.
        /// </summary>
        private static void SeparateSameRowPlatforms(Fx screen, List<Platform> plats, int from)
        {
            for (int j = from + 1; j < plats.Count; j++)
            {
                if (plats[j].Width >= Fx.FromInt(9)) continue;
                for (int i = j - 1; i >= from; i--)
                {
                    if (plats[i].Width >= Fx.FromInt(9)) continue;
                    Fx need = plats[i].Width / 2 + SwingOf(plats[i]) + plats[j].Width / 2 + SwingOf(plats[j]) + MinRowGap;
                    Fx dist = Fx.Abs(plats[j].X - plats[i].X);
                    if (dist >= need) continue;
                    Fx edge = plats[j].Width / 2 + SwingOf(plats[j]);
                    Fx nx = plats[j].X >= plats[i].X ? plats[i].X + need : plats[i].X - need;
                    Platform moved = plats[j];
                    moved.X = Fx.Clamp(nx, edge, screen - edge);
                    plats[j] = moved;
                }
            }
        }

        // Pickups. Per row: path coins between the previous and this spine platform (probability
        // PathCoinPercent, 100 = exactly one per row), then a risky coin (edge side-route or high
        // overshoot route) with probability RiskyCoinPercent, half the time as a pair. Both
        // percentages blend easy to hard by d and scale with the level class. Roughly:
        //   coins per row = path(d) + 1.5 * risky(d)  ->  about 70 at d = 0.05 and 115 at d = 1 on 60 rows (class 0 to 2),
        //   x1.6 for complex levels, x1.2 for highly complex (which also have 150 rows).
        // A rare 1-gem pickup (GemChancePercent per level) sits on a risky edge route.
        // ------------------------------------------------------------------------------------------
        /// <summary>
        /// Highest row stars and gems may sit on. The run ends the moment the goal is met, so a pickup above that point can never be taken:
        /// a FindHiddenGem level ends on the gem row. Every other goal
        /// ends at the top, where the limit is the last row.
        /// </summary>
        public static int StarLimitRow(LevelSpec spec, int rows, int hiddenGemRow)
        {
            if (spec.Goal.Type == GoalType.FindHiddenGem && hiddenGemRow > 0) return hiddenGemRow - 1;
            return rows;
        }

        private static Pickup[] BuildPickups(SimConfig cfg, LevelSpec spec, Ctx ctx, Platform[] platforms, int rows, int limitRow, Fx d,
            bool hiddenGem, Fx hgx, Fx hgy)
        {
            Rng r = new Rng(spec.Seed ^ 0x2F1A7C35);
            Rng gemRng = new Rng(spec.Seed ^ 0x1B3A5E77);   // separate stream: gems never shift the star layout
            Fx screen = cfg.ScreenWidth;
            Fx wallMin = Fx.FromRatio(7, 10), wallMax = screen - Fx.FromRatio(7, 10);
            List<Pickup> list = new List<Pickup>(rows / 4 + 8);

            // Gem spots (owner 2026-10-25, issue list 24 point 5): every row from 4 to three rows below the limit is one gem spot, and
            // GemSpotPermille / 1000 of the spots hold a gem (difficulty setting, see SimConfig.DifficultyGemPermille). The count is the exact expected
            // value rounded at random (so a region never swings far from its average) and the rows are drawn without repeats from a separate stream,
            // so gems never shift the star layout. The rarity of gem n of level L is the golden-ratio sequence at index L * 16 + n mapped to
            // GemRarityPercent (70/22/7/1 for 1/2/5/10 gems), which spreads rare gems evenly across the levels of a region.
            // Every gem sits on a risky edge spot. Milestone gems (L5, L10, L15 first clear) are paid by the reward calculator, not placed here.
            r.Next(100);   // keeps the star stream where it was before the gem plan changed
            int[] gemRows, gemTiers;
            {
                int lo = 4, hi = limitRow - 3 < 5 ? 5 : limitRow - 3;
                int spots = hi - lo + 1;
                long expected = (long)spots * cfg.GemSpotPermille;   // in thousandths of a gem
                int count = (int)(expected / 1000);
                if (gemRng.Next(1000) < (int)(expected % 1000)) count++;
                if (count > spots) count = spots;
                int[] pool = new int[spots];
                for (int i = 0; i < spots; i++) pool[i] = lo + i;
                for (int i = 0; i < count; i++)
                {
                    int j = i + gemRng.Next(spots - i);
                    int t = pool[i]; pool[i] = pool[j]; pool[j] = t;
                }
                gemRows = new int[count];
                System.Array.Copy(pool, gemRows, count);
                System.Array.Sort(gemRows);
                gemTiers = new int[count];
                for (int gi = 0; gi < count; gi++) gemTiers[gi] = GemTierAt(cfg, spec.LevelIndex * 16 + gi);
                // Doc 25: on the gem levels (8 and the top level: 25, or 15 in the regions not migrated) round(25 percent) of the gems are double gems (Tag 4, worth DoubleGemValue), picked by a seeded shuffle.
                if (!spec.Endless && (spec.LevelIndex == 8 || spec.IsTopLevel) && count > 0)
                {
                    int doubles = (count * cfg.DoubleGemPercent + 50) / 100;
                    int[] order = new int[count];
                    for (int i = 0; i < count; i++) order[i] = i;
                    for (int i = count - 1; i > 0; i--) { int j = gemRng.Next(i + 1); int t2 = order[i]; order[i] = order[j]; order[j] = t2; }
                    for (int i = 0; i < doubles; i++) gemTiers[order[i]] = 4;
                }
            }

            // Economy v2: no coin pickups. Three stars on the way up (about a quarter, half and 85 percent of the level), each on a
            // risky spot (beside the platform at the wall, or above the jump path), plus occasional gems of different rarity.
            int[] starRows = { StarRow(limitRow, 25), StarRow(limitRow, 55), StarRow(limitRow, 85) };
            for (int i = 1; i < 3; i++) if (starRows[i] <= starRows[i - 1]) starRows[i] = starRows[i - 1] + 1;
            for (int row = 1; row <= rows; row++)
            {
                for (int si = 0; si < 3; si++)
                {
                    if (starRows[si] != row) continue;
                    if (r.Next(2) == 0) list.Add(MakePickup(cfg, PickupKind.Star, EdgeX(ctx, row, screen, wallMin, wallMax), ctx.Y[row] + Fx.FromRatio(12, 10), si));
                    else
                    {
                        Fx hx = Fx.Lerp(ctx.X[row - 1], ctx.X[row], Fx.FromRatio(6, 10));
                        list.Add(MakePickup(cfg, PickupKind.Star, Fx.Clamp(hx, wallMin, wallMax), ctx.Y[row] + Fx.FromRatio(18, 10), si));
                    }
                }
                for (int gi = 0; gi < gemRows.Length; gi++)
                    if (gemRows[gi] == row) list.Add(MakePickup(cfg, PickupKind.Gem, EdgeX(ctx, row, screen, wallMin, wallMax), ctx.Y[row] + Fx.FromRatio(12, 10), gemTiers[gi]));
            }

            // Collectible gems (owner Bug List 4 item 9): levels 5, 10, 15, 20, 25 hold 2 or 3 gems with a seeded 50 percent chance (GemLevels.GemsInLevel,
            // from the level seed alone). They are the only gems in the level (the fixed first-clear gems are paid by RewardCalculator): only gems the player picks up pay. Gem k of n sits in the k-th equal band of the climb
            // (rows 6 .. limit - 3), on a Normal platform (never a hazard, moving or special kind) at a seeded row, floating 1.4 u above the platform centre: a normal
            // jump off or onto that platform takes it, so no wall touch or risky route is needed (level 10 forbids wall bounces; level 15 ends on its hidden gem row,
            // limitRow keeps the gems below it). Separate stream: stars and the old gem spots do not move.
            int fixedGems = spec.Endless ? 0 : GemLevels.GemsInLevel(spec.LevelIndex, spec.LevelSeed);
            if (fixedGems > 0)
            {
                Rng fr = new Rng(spec.Seed ^ 0x51ED270B);
                int gLo = 6, gHi = limitRow - 3 < gLo + fixedGems ? gLo + fixedGems : limitRow - 3;
                int span = gHi - gLo + 1;
                for (int k = 0; k < fixedGems; k++)
                {
                    int bandLo = gLo + span * k / fixedGems, bandHi = gLo + span * (k + 1) / fixedGems - 1;
                    if (bandHi < bandLo) bandHi = bandLo;
                    int row = bandLo + fr.Next(bandHi - bandLo + 1);
                    int best = -1;
                    for (int off = 0; off <= bandHi - bandLo && best < 0; off++)
                    {
                        int cand = bandLo + (row - bandLo + off) % (bandHi - bandLo + 1);
                        if (cand < 1 || cand > rows || ctx.K[cand] != PlatformKind.Normal) continue;
                        bool taken = false;
                        for (int si = 0; si < 3; si++) if (starRows[si] == cand) taken = true;
                        for (int gi = 0; gi < gemRows.Length; gi++) if (gemRows[gi] == cand) taken = true;
                        for (int q = 0; q < list.Count; q++)
                            if (list[q].Kind == PickupKind.Gem && Fx.Abs(list[q].Y - ctx.Y[cand]) < Fx.FromInt(3)) taken = true;
                        if (!taken) best = cand;
                    }
                    if (best < 0) best = row > rows ? rows : row;
                    list.Add(MakePickup(cfg, PickupKind.Gem, Fx.Clamp(ctx.X[best], wallMin, wallMax), ctx.Y[best] + Fx.FromRatio(14, 10), 0));
                }
            }

            if (hiddenGem)
            {
                Pickup g = new Pickup();
                g.Kind = PickupKind.HiddenGem;
                g.X = hgx; g.Y = hgy; g.Radius = cfg.HiddenGemRadius;
                // The hidden gem is only the goal object (Tag 0): its level pays the fixed milestone gems, never a gem for the pickup. HiddenBonusDoublePercent is 0 since 2026-11-13.
                if (!spec.Endless && GemLevels.IsGemLevel(spec.LevelIndex, spec.Goal.Type)) g.Tag = (int)(((uint)spec.Seed * 2654435761u) >> 8) % 100 < cfg.HiddenBonusDoublePercent ? 1 : 0;
                list.Add(g);
            }

            // Stars and gems are drawn where the Sim collects them (owner playtest 2026-10-20: a star drawn lifted off its real spot
            // needed two passes). So they must sit in clear air: any that would overlap a platform slab is moved up onto the free space above it.
            for (int i = 0; i < list.Count; i++)
            {
                Pickup pk = list[i];
                if (pk.Kind != PickupKind.Star && pk.Kind != PickupKind.Gem) continue;
                for (int pass = 0; pass < 8; pass++)
                {
                    Fx lift;
                    if (!PickupOverlapsPlatform(platforms, pk, out lift)) break;
                    pk.Y = lift;
                }
                list[i] = pk;
            }

            SeparateGems(list, platforms, cfg.ScreenWidth / 2);

            list.Sort(ComparePickup);
            Pickup[] arr = list.ToArray();
            for (int i = 0; i < arr.Length; i++) arr[i].Id = i;
            return arr;
        }

        /// <summary>Sky Hoops: adds the rings to the pickup list (RingPlacement plays real jumps to find their arcs) and returns the new sorted list.</summary>
        private static Pickup[] AddRings(SimConfig cfg, LevelSpec spec, Platform[] platforms, Pickup[] pickups, int rows, Fx d)
        {
            return RingPlacement.Place(cfg, spec, platforms, pickups, rows, d);
        }

        /// <summary>Half height of the drawn pickup sprite used for the clear-air test, u (the largest gem is 0.65 wide).</summary>
        private static readonly Fx PickupClearHalf = Fx.FromRatio(7, 10);
        /// <summary>The default config the travel of the movers is measured with (the motion values are not remote-tuned).</summary>
        private static readonly SimConfig MotionCfg = new SimConfig();

        /// <summary>
        /// True when a pickup centre lies in the slab zone of a platform (from 0.7 + half sprite below its surface to 0.45 + half sprite above it, over its whole travel,
        /// with a sideways margin). <paramref name="liftY"/> is the first free height above that platform.
        /// </summary>
        private static bool PickupOverlapsPlatform(Platform[] platforms, Pickup pk, out Fx liftY)
        {
            Fx margin = Fx.FromRatio(17, 10), moverMargin = Fx.FromRatio(9, 10);
            for (int i = 0; i < platforms.Length; i++)
            {
                Platform pl = platforms[i];
                if (Fx.Abs(pk.Y - pl.Y) > Fx.FromInt(5)) continue;
                Fx left, right, up, down;
                Movers.Extent(MotionCfg, in pl, out left, out right, out up, out down);
                if (Movers.IsMover(pl.Kind) ? (pk.X < left - moverMargin || pk.X > right + moverMargin) : Fx.Abs(pk.X - pl.X) > pl.Width / 2 + margin) continue;
                if (pk.Y > pl.Y - Fx.FromRatio(7, 10) - PickupClearHalf - down && pk.Y < pl.Y + Fx.FromRatio(45, 100) + PickupClearHalf + up)
                {
                    liftY = pl.Y + Fx.FromRatio(45, 100) + PickupClearHalf + up + Fx.FromRatio(1, 100);
                    return true;
                }
            }
            liftY = pk.Y;
            return false;
        }

        /// <summary>True when the pickup is in clear air (no platform slab zone around it), so the view can draw it at its Sim position.</summary>
        public static bool IsPickupClearOfPlatforms(Platform[] platforms, Pickup pk)
        {
            Fx lift;
            return !PickupOverlapsPlatform(platforms, pk, out lift);
        }

        private static int StarRow(int rows, int percent)
        {
            int row = rows * percent / 100;
            return row < 5 ? 5 : (row > rows - 2 ? rows - 2 : row);
        }

        /// <summary>
        /// Rarity tier (0 common, 1 rare, 2 epic, 3 legendary) of the gem at <paramref name="index"/> of the golden-ratio sequence
        /// (low discrepancy: any run of indices matches GemRarityPercent far more closely than random draws would).
        /// </summary>
        public static int GemTierAt(SimConfig cfg, int index)
        {
            uint u = unchecked((uint)((ulong)(uint)(index + 1) * 2654435769UL));
            int roll = (int)(((ulong)u * 100UL) >> 32), acc = 0;
            for (int i = 0; i < cfg.GemRarityPercent.Length; i++)
            {
                acc += cfg.GemRarityPercent[i];
                if (roll < acc) return i;
            }
            return 0;
        }

        private static Fx EdgeX(Ctx ctx, int row, Fx screen, Fx wallMin, Fx wallMax)
        {
            bool left = ctx.X[row] < screen / 2;
            Fx ex = left ? ctx.X[row] - ctx.W[row] / 2 - Fx.FromRatio(7, 10) : ctx.X[row] + ctx.W[row] / 2 + Fx.FromRatio(7, 10);
            return Fx.Clamp(ex, wallMin, wallMax);
        }

        /// <summary>Stars, gems and hidden gems keep at least this distance (world units) from each other (owner report 2026-10-21: overlapping pickups).</summary>
        private static readonly Fx PickupMinGap = Fx.FromRatio(11, 10);

        /// <summary>
        /// A gem that sits on top of a star or another gem moves up in steps until the gap is wide enough (stars never move: they are the goal
        /// of the level, and the placement above stays clear of the platforms).
        /// </summary>
        private static void SeparateGems(List<Pickup> list, Platform[] platforms, Fx centreX)
        {
            Fx lo = Fx.FromRatio(12, 10), hi = centreX * 2 - Fx.FromRatio(12, 10);
            Fx step = Fx.FromRatio(6, 10);
            var drop = new List<int>();
            for (int i = 0; i < list.Count; i++)
            {
                Pickup pk = list[i];
                if (pk.Kind != PickupKind.Gem || ConflictingPickup(list, i, pk) < 0) continue;
                // Nearest free spot on a grid around the gem: rings of growing size, each candidate clear of every platform and of every star and gem.
                bool found = false;
                for (int ring = 1; ring <= 12 && !found; ring++)
                {
                    for (int oy = -ring; oy <= ring && !found; oy++)
                    {
                        for (int ox = -ring; ox <= ring && !found; ox++)
                        {
                            if (System.Math.Max(System.Math.Abs(ox), System.Math.Abs(oy)) != ring) continue;
                            Pickup c = pk;
                            c.X = pk.X + step * ox;
                            c.Y = pk.Y + step * oy;
                            if (c.X < lo || c.X > hi) continue;
                            Fx lift;
                            if (PickupOverlapsPlatform(platforms, c, out lift)) continue;
                            if (ConflictingPickup(list, i, c) >= 0) continue;
                            pk = c;
                            found = true;
                        }
                    }
                }
                if (!found)
                {
                    // Crowded spot: accept a candidate that needs a lift off a platform, as long as it is clear of other pickups.
                    for (int ring = 1; ring <= 12 && !found; ring++)
                    {
                        for (int oy = -ring; oy <= ring && !found; oy++)
                        {
                            for (int ox = -ring; ox <= ring && !found; ox++)
                            {
                                if (System.Math.Max(System.Math.Abs(ox), System.Math.Abs(oy)) != ring) continue;
                                Pickup c = pk;
                                c.X = pk.X + step * ox;
                                c.Y = pk.Y + step * oy;
                                if (c.X < lo || c.X > hi) continue;
                                for (int pass = 0; pass < 8; pass++)
                                {
                                    Fx lift;
                                    if (!PickupOverlapsPlatform(platforms, c, out lift)) break;
                                    c.Y = lift;
                                }
                                if (PickupOverlapsPlatform(platforms, c, out _)) continue;
                                if (ConflictingPickup(list, i, c) >= 0) continue;
                                pk = c;
                                found = true;
                            }
                        }
                    }
                }
                if (!found) drop.Add(i);   // no clear spot in a crowded gap: the extra gem is dropped (stars and the hidden gem never are)
                list[i] = pk;
            }
            for (int k = drop.Count - 1; k >= 0; k--) list.RemoveAt(drop[k]);
        }

        /// <summary>Index of a star or gem within the minimum gap of <paramref name="pk"/>, or -1.</summary>
        private static int ConflictingPickup(List<Pickup> list, int self, Pickup pk)
        {
            Fx gapSq = PickupMinGap * PickupMinGap;
            for (int j = 0; j < list.Count; j++)
            {
                if (j == self) continue;
                Pickup o = list[j];
                if (o.Kind == PickupKind.Coin) continue;
                Fx dx = o.X - pk.X, dy = o.Y - pk.Y;
                // Reject far pairs before squaring: dy * dy overflows the Q16.16 range once |dy| passes about 181 u (taller levels), which faked conflicts.
                if (Fx.Abs(dx) >= PickupMinGap || Fx.Abs(dy) >= PickupMinGap) continue;
                if (dx * dx + dy * dy < gapSq) return j;
            }
            return -1;
        }

        private static Pickup MakePickup(SimConfig cfg, PickupKind kind, Fx x, Fx y, int tag)
        {
            Pickup p = new Pickup();
            p.Kind = kind;
            p.X = x; p.Y = y;
            p.Radius = kind == PickupKind.Star ? cfg.StarRadius : cfg.GemRadius;
            p.Tag = tag;
            return p;
        }

        private static Pickup MakeCoin(SimConfig cfg, PickupKind kind, Fx x, Fx y)
        {
            Pickup p = new Pickup();
            p.Kind = kind;
            p.X = x; p.Y = y;
            p.Radius = kind == PickupKind.Gem ? cfg.GemRadius : cfg.CoinRadius;
            return p;
        }

        private static void AddEdgeCoins(SimConfig cfg, List<Pickup> list, Ctx ctx, int row, Fx screen, Fx wallMin, Fx wallMax,
            bool pair, PickupKind kind)
        {
            bool left = ctx.X[row] < screen / 2;
            Fx ex = left ? ctx.X[row] - ctx.W[row] / 2 - Fx.FromRatio(7, 10) : ctx.X[row] + ctx.W[row] / 2 + Fx.FromRatio(7, 10);
            ex = Fx.Clamp(ex, wallMin, wallMax);
            Fx ey = ctx.Y[row] + Fx.FromRatio(12, 10);
            list.Add(MakeCoin(cfg, kind, ex, ey));
            if (pair)
            {
                Fx inward = left ? ex + Fx.FromRatio(5, 10) : ex - Fx.FromRatio(5, 10);
                list.Add(MakeCoin(cfg, kind, Fx.Clamp(inward, wallMin, wallMax), ey + Fx.FromRatio(9, 10)));
            }
        }

        private static int ComparePickup(Pickup a, Pickup b)
        {
            if (a.Y.Raw != b.Y.Raw) return a.Y.Raw < b.Y.Raw ? -1 : 1;
            if (a.X.Raw != b.X.Raw) return a.X.Raw < b.X.Raw ? -1 : 1;
            if (a.Kind != b.Kind) return (int)a.Kind < (int)b.Kind ? -1 : 1;
            return 0;
        }

        // ------------------------------------------------------------------------------------------
        // Hazards. Gongs hang in the jump corridor between two consecutive spine platforms, swing
        // sideways by GongAmplitude and rise a little at the swing extremes (pendulum).
        // ------------------------------------------------------------------------------------------
        private static Hazard[] BuildHazards(SimConfig cfg, LevelSpec spec, Ctx ctx, Platform[] platforms, Pickup[] pickups, int rows, Fx d,
            bool wave, int waveStart, int waveEnd)
        {
            bool gongRegion = spec.LevelIndex >= 3 && spec.Signature == SignatureKind.SwingingGongs;
            if (!gongRegion && !wave) return new Hazard[0];
            Rng r = new Rng(spec.Seed ^ 0x5A3C9E17);
            List<Hazard> list = new List<Hazard>();
            // Balanced mode (random attempt layouts): the number of hazard rows per density zone is exactly round(chance * rows) (at least one),
            // placed by a shuffle, so every attempt of a level has the same hazard count. Base layouts keep the independent draws.
            bool[] hitRow = null, twinRow = null;
            if (spec.AttemptSeed != 0) PlanHazardRows(cfg, spec, d, rows, wave, waveStart, waveEnd, gongRegion, out hitRow, out twinRow);
            for (int row = 2; row <= rows; row++)
            {
                bool inWave = wave && row >= waveStart && row <= waveEnd;
                int chance = HazardChance(cfg, spec, d, inWave, gongRegion);
                if (chance <= 0) continue;
                int count = 0;
                if (hitRow != null ? hitRow[row] : r.Next(100) < chance)
                {
                    count = 1;
                    if (inWave && (hitRow != null ? twinRow[row] : r.Next(100) < chance / 2)) count = 2;
                }
                int side = r.Next(2) == 0 ? -1 : 1;
                for (int k = 0; k < count; k++) TryPlaceGong(cfg, spec, ctx, platforms, pickups, ref r, row, k == 0 ? side : -side, inWave, d, list);
            }
            int cap = spec.Layout != null ? spec.Layout.MaxGongs : 0;
            if ((cap > 0 || (gongRegion && spec.AttemptSeed != 0)) && list.Count == 0 && rows >= 2)
            {
                // a capped level (and every random layout of a gong level) still holds at least one gong: when every planned row was in conflict, the other rows are tried from a drawn start
                int from = r.Next(rows - 1);
                for (int i = 0; i < rows - 1 && list.Count == 0; i++) TryPlaceGong(cfg, spec, ctx, platforms, pickups, ref r, 2 + (from + i) % (rows - 1), 1, false, d, list);
            }
            list.Sort(CompareHazard);
            if (cap > 0 && list.Count > cap)
            {
                // keep exactly cap gongs, spread evenly over the height (no random draw)
                List<Hazard> kept = new List<Hazard>(cap);
                for (int i = 0; i < cap; i++) kept.Add(list[(2 * i + 1) * list.Count / (2 * cap)]);
                list = kept;
            }
            Hazard[] arr = list.ToArray();
            for (int i = 0; i < arr.Length; i++) arr[i].Id = i;
            return arr;
        }

        /// <summary>
        /// One gong between row - 1 and row, on side <paramref name="side"/>. Region 5 (QA 2026-10-24): a gong must not sweep the standing spot of a platform, pass through a platform or sit on a star or gem, so it is
        /// redrawn (amplitude, offset, period, phase) up to GongPlacementTries times, else dropped.
        /// </summary>
        private static void TryPlaceGong(SimConfig cfg, LevelSpec spec, Ctx ctx, Platform[] platforms, Pickup[] pickups, ref Rng r, int row, int side, bool inWave, Fx d, List<Hazard> list)
        {
            Fx screen = cfg.ScreenWidth;
            Fx mx = (ctx.X[row - 1] + ctx.X[row]) / 2;
            Fx my = (ctx.Y[row - 1] + ctx.Y[row]) / 2;
            for (int attempt = 0; attempt < GongPlacementTries; attempt++)
            {
                Hazard h = new Hazard();
                h.Kind = HazardKind.Gong;
                h.Radius = Fx.Lerp(cfg.GongRadiusEasy, cfg.GongRadiusHard, d);
                h.Amplitude = r.Range(cfg.GongAmplitudeMin, cfg.GongAmplitudeMax);
                Fx offset = r.Range(Fx.One, Fx.FromRatio(25, 10));
                Fx ax = mx + offset * side;
                Fx edge = h.Amplitude + h.Radius;
                if (edge * 2 < screen) ax = Fx.Clamp(ax, edge, screen - edge);
                h.X = ax;
                h.Y = my + Fx.Half;
                h.Period = 2 * (inWave ? r.Range(55, 90) : r.Range(70, 120));
                h.Phase = r.Next(h.Period);
                if (spec.Signature == SignatureKind.SwingingGongs && GongConflicts(cfg, h, platforms, pickups)) continue;
                list.Add(h);
                return;
            }
        }

        private static int HazardChance(SimConfig cfg, LevelSpec spec, Fx d, bool inWave, bool gongRegion)
        {
            int chance = 0;
            if (inWave) chance = cfg.WaveDensityPercent;
            else if (gongRegion)
            {
                chance = PercentLerp(cfg.GongDensityEasyPercent, cfg.GongDensityHardPercent, d);
                if (spec.LevelIndex == 3) chance /= 2;
            }
            return chance;
        }

        /// <summary>
        /// Balanced mode: per density zone (wave rows, plain gong rows) exactly round(chance * zone rows) hazard rows, at least one when the chance is
        /// above 0, chosen by a seeded shuffle; inside the wave zone round(chance / 2 * hit rows) of them hold two hazards.
        /// </summary>
        private static void PlanHazardRows(SimConfig cfg, LevelSpec spec, Fx d, int rows, bool wave, int waveStart, int waveEnd, bool gongRegion,
            out bool[] hit, out bool[] twin)
        {
            hit = new bool[rows + 3];
            twin = new bool[rows + 3];
            Rng pr = new Rng(spec.Seed ^ 0x2C1B3C6D);
            for (int zone = 0; zone < 2; zone++)
            {
                bool inWave = zone == 1;
                if (inWave && !wave) continue;
                int chance = HazardChance(cfg, spec, d, inWave, gongRegion);
                if (chance <= 0) continue;
                List<int> zoneRows = new List<int>();
                for (int row = 2; row <= rows; row++)
                {
                    if ((wave && row >= waveStart && row <= waveEnd) != inWave) continue;
                    zoneRows.Add(row);
                }
                if (zoneRows.Count == 0) continue;
                int want = (zoneRows.Count * chance + 50) / 100;
                if (want < 1) want = 1;
                if (want > zoneRows.Count) want = zoneRows.Count;
                for (int i = 0; i < want; i++)
                {
                    int j = i + pr.Next(zoneRows.Count - i);
                    int t = zoneRows[i]; zoneRows[i] = zoneRows[j]; zoneRows[j] = t;
                    hit[zoneRows[i]] = true;
                }
                if (inWave)
                {
                    int two = (want * (chance / 2) + 50) / 100;
                    for (int i = 0; i < two; i++) twin[zoneRows[i]] = true;
                }
            }
        }

        /// <summary>Redraws of one gong before it is dropped (region 5 placement filter).</summary>
        private const int GongPlacementTries = 48;

        private static long Dist2ToRect(Fx px, Fx py, Fx x0, Fx x1, Fx y0, Fx y1)
        {
            Fx cx = Fx.Clamp(px, x0, x1), cy = Fx.Clamp(py, y0, y1);
            long dx = px.Raw - cx.Raw, dy = py.Raw - cy.Raw;
            return dx * dx + dy * dy;
        }

        /// <summary>
        /// True when the swing of a gong (same triangle wave and arc as Sim.HazardPosition) hits a player standing anywhere on a platform surface,
        /// cuts through a platform slab, or covers a star or gem. Only platforms and pickups near the gong's height are sampled.
        /// </summary>
        private static bool GongConflicts(SimConfig cfg, Hazard h, Platform[] plats, Pickup[] picks)
        {
            Fx reach = h.Amplitude + h.Radius + cfg.PlayerHitRadius + Fx.FromInt(2);
            Fx lo = h.Y - reach, hi = h.Y + reach;
            Fx hitR = h.Radius + cfg.PlayerHitRadius;
            long hitR2 = (long)hitR.Raw * hitR.Raw;
            Fx slabR = h.Radius * 6 / 10;
            long slabR2 = (long)slabR.Raw * slabR.Raw;
            Fx pickR = hitR + Fx.FromRatio(3, 10);
            long pickR2 = (long)pickR.Raw * pickR.Raw;
            Fx slab = Fx.FromRatio(3, 10);
            int half = h.Period / 2;
            for (int t = 0; t < h.Period; t++)
            {
                int phase = (t + h.Phase) % h.Period;
                int tri = phase < half ? phase : h.Period - phase;
                Fx sway = Fx.FromRatio(tri, half) * 2 - Fx.One;
                Fx gx = h.X + sway * h.Amplitude;
                Fx gy = h.Y + Fx.Abs(sway) * h.Amplitude * cfg.GongArcRisePercent / 100;
                for (int i = 0; i < plats.Length; i++)
                {
                    Platform p = plats[i];
                    if (p.Y < lo) continue;
                    if (p.Y > hi) break;
                    Fx left, right, up, down;
                    Movers.Extent(cfg, in p, out left, out right, out up, out down);
                    Fx ext = Fx.Max(p.X - left, right - p.X);
                    if (Dist2ToRect(gx, gy, p.X - ext - cfg.LandingMargin, p.X + ext + cfg.LandingMargin, p.Y + cfg.PlayerCenterY, p.Y + cfg.PlayerCenterY) < hitR2) return true;
                    if (Dist2ToRect(gx, gy, p.X - ext, p.X + ext, p.Y - slab, p.Y) < slabR2) return true;
                }
                for (int i = 0; i < picks.Length; i++)
                {
                    Pickup k = picks[i];
                    if (k.Y < lo) continue;
                    if (k.Y > hi) break;
                    long dx = gx.Raw - k.X.Raw, dy = gy.Raw - k.Y.Raw;
                    if (dx * dx + dy * dy < pickR2) return true;
                }
            }
            return false;
        }

        private static int CompareHazard(Hazard a, Hazard b)
        {
            if (a.Y.Raw != b.Y.Raw) return a.Y.Raw < b.Y.Raw ? -1 : 1;
            if (a.X.Raw != b.X.Raw) return a.X.Raw < b.X.Raw ? -1 : 1;
            if (a.Period != b.Period) return a.Period < b.Period ? -1 : 1;
            if (a.Phase != b.Phase) return a.Phase < b.Phase ? -1 : 1;
            if (a.Amplitude.Raw != b.Amplitude.Raw) return a.Amplitude.Raw < b.Amplitude.Raw ? -1 : 1;
            if (a.Radius.Raw != b.Radius.Raw) return a.Radius.Raw < b.Radius.Raw ? -1 : 1;
            return 0;
        }
    }
}
