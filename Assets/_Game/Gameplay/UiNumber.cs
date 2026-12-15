using System.Globalization;

namespace FluffyClimbers.Gameplay
{
    /// <summary>
    /// GENERIC (reusable in another game): number text for HUD, shop and reward plates, culture independent.
    /// <see cref="Full"/> is the grouped number (12,345). <see cref="Short"/> shows the full number below <see cref="ShortFrom"/> and a CUT OFF
    /// one-decimal form from there (12,345 gives 12.3K, 1,999,999 gives 1.9M): it never shows more than the player has (owner decision DEC-3).
    /// Hooks: none; the threshold is a constant so a game can pick another.
    /// </summary>
    public static class UiNumber
    {
        /// <summary>From this value on <see cref="Short"/> shortens (never wider than 5 characters).</summary>
        public const long ShortFrom = 10000L;

        /// <summary>The number with thousands separators.</summary>
        public static string Full(long n) { return n.ToString("N0", CultureInfo.InvariantCulture); }

        /// <summary>Full below 10,000; otherwise K, M or B with one decimal, cut off (never rounded up); ".0" is dropped.</summary>
        public static string Short(long n)
        {
            if (n < ShortFrom) return Full(n);
            if (n < 1000000L) return Cut(n, 1000L, "K");
            if (n < 1000000000L) return Cut(n, 1000000L, "M");
            return Cut(n, 1000000000L, "B");
        }

        static string Cut(long n, long unit, string suffix)
        {
            long tenths = n / (unit / 10L);   // cut off, not rounded
            long whole = tenths / 10L, frac = tenths % 10L;
            return frac == 0L ? whole.ToString(CultureInfo.InvariantCulture) + suffix : whole.ToString(CultureInfo.InvariantCulture) + "." + frac.ToString(CultureInfo.InvariantCulture) + suffix;
        }
    }
}
