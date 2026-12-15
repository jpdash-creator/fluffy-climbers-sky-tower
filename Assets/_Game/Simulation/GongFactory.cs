using System;

namespace FluffyClimbers.Simulation
{
    /// <summary>
    /// The one place that draws a swinging hazard (gong) between two platforms: radius by difficulty, amplitude, side offset, period and phase from the caller's seeded
    /// stream, in this fixed order (a change of the order changes every layout). Generic piece: a game with other swinging hazards reuses it. Hooks: the caller supplies the
    /// corridor centre (mx, my, because the level builder and the endless tower round it differently), the side, the wave flag (shorter period) and an optional
    /// conflict filter that rejects a draw (the level builder keeps gongs off platforms and pickups in the gong region; the endless tower takes the first draw).
    /// </summary>
    public static class GongFactory
    {
        /// <summary>
        /// Draws up to <paramref name="tries"/> gongs and returns the first one the <paramref name="conflicts"/> filter (null = none) accepts; false when every draw was rejected.
        /// Id is left 0 for the caller.
        /// </summary>
        public static bool TryMake(SimConfig cfg, ref Rng r, Fx mx, Fx my, int side, bool inWave, Fx d, int tries, Func<Hazard, bool> conflicts, out Hazard result)
        {
            Fx screen = cfg.ScreenWidth;
            for (int attempt = 0; attempt < tries; attempt++)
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
                if (conflicts != null && conflicts(h)) continue;
                result = h;
                return true;
            }
            result = new Hazard();
            return false;
        }
    }
}
