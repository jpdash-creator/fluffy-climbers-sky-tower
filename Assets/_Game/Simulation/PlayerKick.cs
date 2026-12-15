namespace FluffyClimbers.Simulation
{
    /// <summary>
    /// Generic "the surface throws the player into the air" step of the simulation core: spring pads, flicks, jelly and shell launchers, pop flowers and every knock-off
    /// (hop away, bump) share it. Pure integer state change on <see cref="SimState"/>; no allocation, no config read.
    /// Hooks: the caller computes the velocity (a table row or an expression from its own config) and keeps its own game-specific bookkeeping (hop counters, combo arming,
    /// chain clocks); <see cref="Knock"/> takes the guard length as a parameter so each platform kind brings its own invulnerability window.
    /// </summary>
    public static class PlayerKick
    {
        /// <summary>Leaves the ground with vertical speed <paramref name="vy"/>, keeping the horizontal speed. Coyote time is cleared; the jump counts as started on <paramref name="fromRow"/>.</summary>
        public static void Launch(ref SimState s, Fx vy, int fromRow)
        {
            s.Vy = vy;
            s.Grounded = false;
            s.Coyote = 0;
            s.JumpStartRow = fromRow;
        }

        /// <summary>As <see cref="Launch(ref SimState, Fx, int)"/> and also sets the horizontal speed <paramref name="vx"/>.</summary>
        public static void Launch(ref SimState s, Fx vy, Fx vx, int fromRow)
        {
            s.Vx = vx;
            Launch(ref s, vy, fromRow);
        }

        /// <summary>
        /// A knock-off: <see cref="Launch(ref SimState, Fx, Fx, int)"/> plus a guard window (<paramref name="guardTicks"/>) in which the same hazard cannot knock again
        /// (<see cref="SimState.BumpGuard"/>) and the player is invulnerable (<see cref="SimState.Invuln"/> is raised to at least the window).
        /// </summary>
        public static void Knock(ref SimState s, Fx vy, Fx vx, int fromRow, int guardTicks)
        {
            Launch(ref s, vy, vx, fromRow);
            s.BumpGuard = guardTicks;
            if (s.Invuln < guardTicks) s.Invuln = guardTicks;
        }
    }
}
