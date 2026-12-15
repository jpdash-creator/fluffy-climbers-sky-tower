namespace FluffyClimbers.Economy
{
    /// <summary>
    /// GENERIC CORE: the splitmix64 finaliser used by every repeatable roll of the economy (hero rolls, bundle offers and cards, hero card buys, the daily bundle time). One function, no state; the
    /// callers build their own input from a seed, a counter and a salt. The constants are the published splitmix64 ones and must never change: saved seeds and server replays depend on them. Pure, no Unity types.
    /// </summary>
    public static class SplitMix64
    {
        public static ulong Mix(ulong z)
        {
            unchecked
            {
                z += 0x9E3779B97F4A7C15UL;
                z = (z ^ (z >> 30)) * 0xBF58476D1CE4E5B9UL;
                z = (z ^ (z >> 27)) * 0x94D049BB133111EBUL;
                return z ^ (z >> 31);
            }
        }
    }
}
