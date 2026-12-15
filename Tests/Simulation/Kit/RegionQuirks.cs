using System;
using System.Collections.Generic;
using Xunit.Abstractions;

namespace FluffyClimbers.Simulation.Tests
{
    /// <summary>What a placement hook sees: one built layout (level, attempt seed, spec, data, config, spine kind per row) and, depending on the hook, the current row or platform.</summary>
    public sealed class PlacementCtx
    {
        public LoadedLevel Level;
        public int Seed;
        public LevelSpec Spec;
        public LevelData Data;
        public SimConfig Cfg;
        public PlatformKind[] Spine;
        // row hook
        public int Row; public PlatformKind Kind; public PlatformKind Below; public string Tag;
        // platform hook
        public Platform Platform;
    }

    /// <summary>
    /// RegionQuirks (TST-2): one row of DATA per region for the generic region theory (RegionPlatformTheory). Everything the five regions share is in the theory;
    /// everything that differs is a field here: which kinds count as special, the share caps, how many bot seeds, the expected counts, the region-specific rules as small
    /// hooks (row rule, platform rule, layout rule, endless rules) and the set / no-wall / other-regions checks. A new region is one new row in <see cref="RegionQuirkRows"/>; a
    /// new game copies the theory and writes its own rows. Serialisable by region number, so every region is its own test case.
    /// </summary>
    public sealed class RegionQuirks : IXunitSerializable
    {
        public int Region;
        public SignatureKind Signature;
        /// <summary>Endless offset (region offset d_eff = d + offset * (1 - d)).</summary>
        public Fx EndlessOffset;
        /// <summary>Spine kinds that count as this region's special rows (new kinds + signature + generics).</summary>
        public Func<PlatformKind, bool> IsSpecial;

        // --- placement and mix
        public int PlacementMinLevel = 1;          // region 1 skips level 1 in the placement sweep
        public bool DemandingRules = true;         // demanding kinds: not next to hazard/launch/demanding, and out of the zone rows (region 1 has no such rule)
        public bool ZoneBansVanishing;             // region 5: no vanishing kind in the last 3 rows / around the hidden gem
        public int HazardCapPercent = 30;          // hazard-type kinds of all special rows, +1 slack
        public int LaunchCapPercent = -1;          // -1 = not asserted
        public int DemandingCapPercent = -1;       // -1 = not asserted
        public PlatformKind[] MustBePlaced = new PlatformKind[0];   // besides the region set
        public PlatformKind[] MustNotBePlaced = new PlatformKind[0];
        public Action<PlacementCtx, List<string>> RowRule;        // region rules on one spine row
        public Action<PlacementCtx, List<string>> PlatformRule;   // region rules on one platform (per kind width, gap, direction)
        public Action<PlacementCtx, List<string>> LayoutRule;     // region rules over a whole layout

        // --- bot
        public int BotSeeds = 24;
        public bool ClearGhostForAttempts;         // region 1: the baked rival ghost belongs to the base layout only
        public int EndlessBotSeeds = 6;

        // --- allocation
        public int AllocationLevel = 15;
        public Func<PlatformKind, bool> AllocationMustContain;

        // --- endless
        public int EndlessSeenCount;
        public bool EndlessDemandingRules = true;
        public Action<PlatformKind[], int> EndlessRowRule;             // (spine kinds, row)
        public Action<LevelData, SimConfig> EndlessLevelRule;

        // --- verbatim set / no-wall / other-region checks of the region
        public Action<RegionQuirks> SetChecks;
        public Action<RegionQuirks> NoWallChecks;
        public Action<RegionQuirks> OtherRegionChecks;

        public LevelSpec EndlessSpec(int seed) { return EndlessTower.MakeSpec(seed, EndlessOffset, Signature, 400); }

        public List<LoadedLevel> Levels() { return SimTestKit.Region(Region); }

        public PlatformKind[] SpineOf(LevelData d) { return SimTestKit.SpineKinds(d, IsSpecial); }

        public override string ToString() { return "Region " + Region; }

        // xunit serialisation: by region number (the delegates come from the table)
        public void Serialize(IXunitSerializationInfo info) { info.AddValue("region", Region); }
        public void Deserialize(IXunitSerializationInfo info)
        {
            RegionQuirks q = RegionQuirkRows.For(info.GetValue<int>("region"));
            foreach (System.Reflection.FieldInfo f in typeof(RegionQuirks).GetFields()) f.SetValue(this, f.GetValue(q));
        }
        public RegionQuirks() { }
    }
}
