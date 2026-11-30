namespace FluffyClimbers.Simulation
{
    /// <summary>
    /// The ONE revive rule of every game-over (owner 2026-11-30), used by the game (RunSession) and the server replay (RunReplayer), so a revived run replays exactly.
    /// A revive is recorded only as "between tick i-1 and tick i"; what it does follows from the state at that point:
    /// a fall (or a Keep Moving timeout) puts the hero back on the highest platform landed on (Sim.Revive); a wall touch on a No Wall Touch level does the same and clears the
    /// touch, so the rule stays active; "Rings missed" and "Rival won" go back about <see cref="RewindRows"/> floors (missed rings come back; the rival is moved back at least as
    /// far); a Time Attack whose clock ran out gets <see cref="ExtraTimeTicks"/> more. A One Life level has no revive. Pure integer math, no allocation.
    /// </summary>
    public static class Revival
    {
        /// <summary>Floors a revive goes back after "Rings missed" or "Rival won" (further for rings when that is needed to make the goal possible again).</summary>
        public const int RewindRows = 10;
        /// <summary>Time a revive adds to a Time Attack whose clock ran out (30 s).</summary>
        public const int ExtraTimeTicks = 30 * SimConfig.TicksPerSecond;

        /// <summary>True when this goal-lost state can only go on after going back some floors.</summary>
        public static bool Rewinds(Sim sim, LevelSpec spec, in SimState s)
        {
            if (sim.Endless) return false;
            GoalType t = spec.Goal.Type;
            return (t == GoalType.SkyHoops || t == GoalType.RivalRace) && GoalEvaluator.IsFailed(spec, s);
        }

        /// <summary>
        /// Revives the finished run. The caller has checked that the run is over (dead, goal lost or time up) and that the goal was not reached.
        /// <paramref name="timeUp"/>: the Time Attack clock has run out. False (nothing changed) on a One Life level.
        /// </summary>
        public static bool Apply(Sim sim, LevelSpec spec, ref SimState s, bool timeUp)
        {
            if (sim.OneLife) return false;
            bool rewind = Rewinds(sim, spec, in s);
            bool rival = rewind && spec.Goal.Type == GoalType.RivalRace;
            int row = s.Row, newRow = row;

            if (rewind)
            {
                int target = row - RewindRows;
                if (spec.Goal.Type == GoalType.SkyHoops)
                {
                    int rings = RingRewindRow(sim, spec, in s);
                    if (rings < target) target = rings;
                }
                int id = PlainPlatformAtOrBelow(sim, target < 0 ? 0 : target);
                newRow = sim.Platforms[id].Row;
                s.BestGroundId = id;
                s.Row = newRow;
                // everything from the rewind point up is as good as new (crumbled, popped and sunk platforms come back)
                if (s.CrumbleTick != null) for (int i = id; i < s.CrumbleTick.Length; i++) s.CrumbleTick[i] = -1;
            }

            // a run that was still alive (goal lost, time up) may be mid-air in a power effect: it ends here, the hero stands on a platform again
            if (!s.Dead || rewind) { s.FlightTicks = 0; s.RocketTicks = 0; s.RocketTargetRow = 0; s.SlowFall = 0; s.NetTicks = 0; }

            s.Dead = true;
            sim.Revive(ref s);

            if (spec != null && spec.Goal.Type == GoalType.NoWallBounce) s.WallBounces = 0;   // the rule stays on: the next touch loses again
            if (rewind)
            {
                long score = (long)s.Row * sim.Cfg.FloorPoints + s.ComboSquares;   // the open chain was closed by Revive
                s.Score = score > int.MaxValue ? int.MaxValue : (int)score;
                s.RingsGone = 0;
                s.RingScan = 0;   // the next step counts again which rings are below the new danger line
            }
            if (rival)
            {
                int back = row - newRow;
                if (back < RewindRows) back = RewindRows;
                int ghost = spec.TargetRow() - back;
                RivalRace.MoveGhostBackTo(sim, ref s, ghost < 0 ? 0 : ghost);
                s.RivalWon = false;
            }
            if (timeUp) s.TimeBonusTicks += ExtraTimeTicks;
            return true;
        }

        /// <summary>The highest plain platform on <paramref name="row"/> or below (the start platform when there is none).</summary>
        static int PlainPlatformAtOrBelow(Sim sim, int row)
        {
            Platform[] p = sim.Platforms;
            for (int i = p.Length - 1; i > 0; i--)
                if (p[i].Row <= row && p[i].Kind == PlatformKind.Normal) return i;
            return 0;
        }

        /// <summary>
        /// Sky Hoops: the row to go back to so that enough untaken rings lie above it again (one row below the platform under the lowest ring that is still needed).
        /// The current row when no ring is needed.
        /// </summary>
        static int RingRewindRow(Sim sim, LevelSpec spec, in SimState s)
        {
            int need = RingRules.Needed(spec) - s.Rings;
            if (need <= 0) return s.Row;
            Pickup[] picks = sim.Pickups;
            Fx y = Fx.Zero;
            bool found = false;
            for (int i = picks.Length - 1; i >= 0 && need > 0; i--)   // pickups are sorted by height
            {
                if (picks[i].Kind != PickupKind.Ring || s.PickupTaken[i]) continue;
                y = picks[i].Y;
                found = true;
                need--;
            }
            if (!found) return s.Row;
            Platform[] p = sim.Platforms;
            for (int i = p.Length - 1; i > 0; i--)
                if (p[i].Y < y) return p[i].Row - 1;
            return 0;
        }
    }
}
