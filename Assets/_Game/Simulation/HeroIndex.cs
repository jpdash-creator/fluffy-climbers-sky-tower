using System;

namespace FluffyClimbers.Simulation
{
    /// <summary>The four physics numbers of a hero as the index works on them: launch in tenths of u/s (190 = 19.0), speed, control, wall share in hundredths.</summary>
    public struct HeroPhysics
    {
        public int LaunchTenths, Speed, Control, Wall;
        public HeroPhysics(int launchTenths, int speed, int control, int wall) { LaunchTenths = launchTenths; Speed = speed; Control = control; Wall = wall; }
        public double Launch { get { return LaunchTenths / 10.0; } }
        public override string ToString() { return Launch.ToString("F1", System.Globalization.CultureInfo.InvariantCulture) + "/" + Speed + "/" + Control + "/" + Wall; }
    }

    /// <summary>The four stats a band is defined for.</summary>
    public enum HeroStat { Launch, Speed, Control, Wall }

    /// <summary>
    /// The hero rule engine (docs/44 sections 13 and 14; ranges of the owner's rules of 2026-11-28). One number, the Forgiveness Index (FI), is the measured gate: FI = the share of safe jump options a hero has on a level, divided by the
    /// anchor hero's (Momo Common = 1.000) share on the same layouts, averaged over the shipped levels.
    /// Ranges per rarity tier (0 Common, 1 Uncommon, 2 Rare, 3 Elite, 4 Legendary), one band per stat:
    ///   Common (other than Momo): -3 to +3 percent of Momo Common on all four numbers.
    ///   Launch (tenths): Uncommon 202..211, Rare 217..221, Elite 222..230, Legendary 230 (owner Final Bugs 4; about +5..10, +13..15, +16..20, +20 percent of the Common's 192).
    ///   Speed: Uncommon 10, Rare 10, Elite 11, Legendary 11.
    ///   Control: Uncommon 30, Rare 31, Elite 33, Legendary 35..36 for Momo and 34..35 for every other line.
    ///   Wall bounce: percent over the Common hero of the line: Uncommon +5..10, Rare +10..15, Elite +15..20, Legendary +20..25 (rounded half up to the whole hundredth).
    /// The mean FI of a hero over ALL shipped levels must be inside <see cref="FiWindowMin"/>..<see cref="FiWindowMax"/> at home (Common 1.00 with <see cref="FiTolerance"/>, Uncommon to Legendary 0.95..1.05);
    /// with the region penalty applied it must be inside <see cref="FiWindowMin"/>..<see cref="FiAwayWindowMax"/> (0.95..1.05 for every upper tier). Level 15 of Region 1 within <see cref="Level15Extra"/> more, and no level more than <see cref="LevelOutside"/> outside. Measuring and row selection are test and tool code (Tests/Simulation/HeroFiCells.cs, Tools/hero_band_select.py).
    /// Everything here is pure data and arithmetic (no engine types).
    /// </summary>
    public static class HeroIndex
    {
        public const int Tiers = 5;

        /// <summary>The anchor hero: Momo Common. Every FI is measured against it. Equal to the HeroTable row "momo" (a test checks it).</summary>
        public static readonly HeroPhysics MomoCommon = new HeroPhysics(192, 9, 29, 77);
        /// <summary>Launch of the anchor in tenths (kept for the layout and display code that speaks of "the default 19.x").</summary>
        public static int DefaultLaunchTenths { get { return MomoCommon.LaunchTenths; } }

        // Legal limits of the four physics stats (launch in tenths). The launch floor is 18.4 since owner Final Change 2 (other Commons may be -3 percent of Momo's launch).
        public const int LaunchMinTenths = 184, LaunchMaxTenths = 237;
        public const int SpeedMin = 8, SpeedMax = 12;
        public const int ControlMin = 27, ControlMax = 45;
        public const int WallMin = 69, WallMax = 100;

        /// <summary>Band of the other Common heroes over Momo Common, in whole percent, on all four numbers.</summary>
        public const int CommonPctMin = -3, CommonPctMax = 3;

        // Upper tiers, index = tier (entry 0 is unused: a Common uses the percent band above). Launch in tenths, speed and control whole numbers.
        public static readonly int[] LaunchBandMin = { 0, 202, 217, 222, 230 };
        public static readonly int[] LaunchBandMax = { 0, 211, 221, 230, 230 };
        public static readonly int[] SpeedBand = { 0, 10, 10, 11, 11 };
        /// <summary>Control of every line but Momo.</summary>
        public static readonly int[] ControlBandMin = { 0, 30, 31, 33, 34 };
        public static readonly int[] ControlBandMax = { 0, 30, 31, 33, 35 };
        /// <summary>Control of Momo's line (differs only at Legendary).</summary>
        public static readonly int[] MomoControlBandMin = { 0, 30, 31, 33, 35 };
        public static readonly int[] MomoControlBandMax = { 0, 30, 31, 33, 36 };
        /// <summary>Wall bounce in percent over the line's Common hero.</summary>
        public static readonly int[] WallPctMin = { -3, 5, 10, 15, 20 };
        public static readonly int[] WallPctMax = { 3, 10, 15, 20, 25 };
        /// <summary>Launch of the tier in whole percent over the Common's 19.2, as the player texts say it.</summary>
        public static readonly int[] LaunchTextPctMin = { -3, 5, 13, 16, 20 };
        public static readonly int[] LaunchTextPctMax = { 3, 10, 15, 20, 20 };

        /// <summary>Forgiveness Index window per tier (Momo Common = 1.000), lower end at home and away: Common 1.00, every upper tier 0.95.</summary>
        public static readonly double[] FiWindowMin = { 1.00, 0.95, 0.95, 0.95, 0.95 };
        /// <summary>Upper end AT HOME: 1.05 for every upper tier (Legendary launch is 23.0 since Final Bugs 4, so no exception is needed).</summary>
        public static readonly double[] FiWindowMax = { 1.00, 1.05, 1.05, 1.05, 1.05 };
        /// <summary>Upper end AWAY from home (region penalty applied): 1.05 for every upper tier.</summary>
        public static readonly double[] FiAwayWindowMax = { 1.00, 1.05, 1.05, 1.05, 1.05 };
        /// <summary>A Common's "1.00" means 1.00 +- this on the mean over all shipped levels. The upper-tier windows are exact.</summary>
        public const double FiTolerance = 0.005;
        /// <summary>Level 15 of Region 1 may be this much further outside the window.</summary>
        public const double Level15Extra = 0.025;   // owner 2026-12-02: was 0.02
        /// <summary>No single level may be further than this outside the window.</summary>
        public const double LevelOutside = 0.10;

        /// <summary><paramref name="common"/> times (100 + <paramref name="pct"/>) percent, rounded half up to the whole unit.</summary>
        public static int BandValue(int common, int pct) { return (common * (100 + pct) + 50) / 100; }

        /// <summary>
        /// Lowest and highest legal value of one stat of a hero of <paramref name="tier"/> (not clipped to the legal limits). <paramref name="reference"/> is Momo Common for tier 0 and the line's Common otherwise;
        /// a reference equal to <see cref="MomoCommon"/> marks Momo's own line (no other Common has the same four numbers).
        /// </summary>
        public static void BandRange(HeroStat stat, int tier, HeroPhysics reference, out int lo, out int hi)
        {
            if (tier == 0)
            {
                int r = stat == HeroStat.Launch ? reference.LaunchTenths : stat == HeroStat.Speed ? reference.Speed : stat == HeroStat.Control ? reference.Control : reference.Wall;
                lo = BandValue(r, CommonPctMin); hi = BandValue(r, CommonPctMax);
                return;
            }
            bool momo = reference.LaunchTenths == MomoCommon.LaunchTenths && reference.Speed == MomoCommon.Speed && reference.Control == MomoCommon.Control && reference.Wall == MomoCommon.Wall;
            switch (stat)
            {
                case HeroStat.Launch: lo = LaunchBandMin[tier]; hi = LaunchBandMax[tier]; break;
                case HeroStat.Speed: lo = hi = SpeedBand[tier]; break;
                case HeroStat.Control: lo = momo ? MomoControlBandMin[tier] : ControlBandMin[tier]; hi = momo ? MomoControlBandMax[tier] : ControlBandMax[tier]; break;
                default: lo = BandValue(reference.Wall, WallPctMin[tier]); hi = BandValue(reference.Wall, WallPctMax[tier]); break;
            }
        }

        /// <summary>Null when all four numbers of a hero of <paramref name="tier"/> are inside the bands (reference: Momo Common for tier 0, the line's Common otherwise) and the legal limits, else the first reason.</summary>
        public static string ValidateBands(int tier, HeroPhysics p, HeroPhysics reference)
        {
            int lo, hi;
            BandRange(HeroStat.Launch, tier, reference, out lo, out hi);
            if (p.LaunchTenths < lo || p.LaunchTenths > hi) return "launch " + p.LaunchTenths + " outside the band " + lo + ".." + hi;
            BandRange(HeroStat.Speed, tier, reference, out lo, out hi);
            if (p.Speed < lo || p.Speed > hi) return "speed " + p.Speed + " outside the band " + lo + ".." + hi;
            BandRange(HeroStat.Control, tier, reference, out lo, out hi);
            if (p.Control < lo || p.Control > hi) return "control " + p.Control + " outside the band " + lo + ".." + hi;
            BandRange(HeroStat.Wall, tier, reference, out lo, out hi);
            if (p.Wall < lo || p.Wall > hi) return "wall " + p.Wall + " outside the band " + lo + ".." + hi;
            return ValidateLimits(p);
        }

        /// <summary>Null when the four numbers are inside the legal limits.</summary>
        public static string ValidateLimits(HeroPhysics p)
        {
            if (p.LaunchTenths < LaunchMinTenths || p.LaunchTenths > LaunchMaxTenths) return "launch " + p.LaunchTenths + " outside the legal " + LaunchMinTenths + ".." + LaunchMaxTenths;
            if (p.Speed < SpeedMin || p.Speed > SpeedMax) return "speed " + p.Speed + " outside the legal " + SpeedMin + ".." + SpeedMax;
            if (p.Control < ControlMin || p.Control > ControlMax) return "control " + p.Control + " outside the legal " + ControlMin + ".." + ControlMax;
            if (p.Wall < WallMin || p.Wall > WallMax) return "wall " + p.Wall + " outside the legal " + WallMin + ".." + WallMax;
            return null;
        }

        /// <summary>The FI window of a tier at home or away: lowest and highest mean FI that passes (only the Common's is widened by <see cref="FiTolerance"/>). The level 15 and per-level limits are measured from these ends.</summary>
        public static void FiWindow(int tier, bool away, out double lo, out double hi)
        {
            double tol = tier == 0 ? FiTolerance : 0.0;
            lo = FiWindowMin[tier] - tol;
            hi = (away ? FiAwayWindowMax : FiWindowMax)[tier] + tol;
        }

        /// <summary>Deterministic hash of a text (FNV-1a), the same on every runtime.</summary>
        public static int Hash(string text)
        {
            unchecked
            {
                uint h = 2166136261u;
                foreach (char ch in text) { h ^= ch; h *= 16777619u; }
                return (int)h;
            }
        }
    }
}
