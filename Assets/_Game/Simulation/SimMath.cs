using System;

namespace FluffyClimbers.Simulation
{
    /// <summary>
    /// Generic deterministic math helpers shared by the simulation, the movers and the level builders: a small
    /// two-int hash (no random stream), the smoothstep ease on tick ratios and the integer percent lerp by a
    /// fixed-point difficulty. No game-specific names; the callers pick the arguments (seeds, phases, ticks).
    /// Results are bit-identical to the private copies they replaced. The triangle waves are NOT here on purpose
    /// (their rounding differs per use).
    /// </summary>
    public static class SimMath
    {
        /// <summary>Small integer hash of two ints, 0 to int.MaxValue (deterministic, no System.Random).</summary>
        public static int Mix(int a, int b)
        {
            unchecked
            {
                uint h = (uint)a * 2654435761u ^ (uint)b * 40503u;
                h ^= h >> 15;
                h *= 2246822519u;
                h ^= h >> 13;
                h *= 3266489917u;
                h ^= h >> 16;
                return (int)(h & 0x7FFFFFFF);
            }
        }

        /// <summary>Smoothstep of t / total: e*e*(3 - 2e).</summary>
        public static Fx Ease(int t, int total)
        {
            Fx e = Fx.FromRatio(t, total);
            return e * e * (Fx.FromInt(3) - e * 2);
        }

        /// <summary>Integer percent from easy to hard by a 0..1 fixed-point factor, rounded down.</summary>
        public static int PercentLerp(int easy, int hard, Fx d)
        {
            return Fx.Lerp(Fx.FromInt(easy), Fx.FromInt(hard), d).FloorToInt();
        }
    }
}
