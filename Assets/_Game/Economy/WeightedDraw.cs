namespace FluffyClimbers.Economy
{
    /// <summary>
    /// GENERIC CORE (no game names): a weighted draw from an integer roll and the "fall back to the nearest tier that has content" rule. Hooks: the weight array (data) and, for
    /// <see cref="Resolve"/>, a delegate that says whether a tier index has anything to give. Used by the chest and the bundle hero card; the arithmetic is the one both always had
    /// (roll modulo the weight total, then walk the weights), so every seeded draw stays identical. Pure, no Unity types.
    /// </summary>
    public static class WeightedDraw
    {
        public static int Total(int[] weights)
        {
            int t = 0;
            for (int i = 0; i < weights.Length; i++) t += weights[i];
            return t;
        }

        /// <summary>Index drawn by <paramref name="roll"/>: roll modulo the total, then the first slot whose cumulative weight is above it (the last slot when nothing matches).</summary>
        public static int Index(int[] weights, ulong roll)
        {
            ulong r = roll % (ulong)Total(weights);
            for (int i = 0; i < weights.Length; i++)
            {
                if (r < (ulong)weights[i]) return i;
                r -= (ulong)weights[i];
            }
            return weights.Length - 1;
        }

        /// <summary>Whole percent of slot <paramref name="index"/> (0 outside the table), rounded half away from zero like the info popups always showed it.</summary>
        public static int Percent(int[] weights, int index)
        {
            return index >= 0 && index < weights.Length ? (int)System.Math.Round(100.0 * weights[index] / Total(weights)) : 0;
        }

        /// <summary>Expected value of a draw: sum of weight x value of the slot, over the weight total.</summary>
        public static double Expected(int[] weights, System.Func<int, double> valueOfSlot)
        {
            double v = 0.0;
            for (int i = 0; i < weights.Length; i++) v += (double)weights[i] * valueOfSlot(i);
            return v / Total(weights);
        }

        /// <summary>
        /// The slot really used for a drawn slot of an ordered ladder (lowest first): the drawn one when <paramref name="hasContent"/> says yes, else the HIGHEST lower slot with content,
        /// else the lowest higher one. <paramref name="start"/> is clamped to the ladder. False when no slot has content.
        /// </summary>
        public static bool Resolve(int start, int count, System.Func<int, bool> hasContent, out int resolved)
        {
            resolved = start;
            if (start < 0) start = 0;
            if (start > count - 1) start = count - 1;
            for (int i = start; i >= 0; i--)
                if (hasContent(i)) { resolved = i; return true; }
            for (int i = start + 1; i < count; i++)
                if (hasContent(i)) { resolved = i; return true; }
            return false;
        }
    }
}
