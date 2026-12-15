namespace FluffyClimbers.Simulation
{
    /// <summary>
    /// Generic table of "zones above a platform": a column of a given half width and height standing on a platform's surface whose effect applies to a player inside it.
    /// One row per zone kind holds the group (which scan reads it), the half width, the height and the scan reach; the simulation scans the platforms below the player once per
    /// tick and asks the table instead of repeating one hand-written test per kind. Pure integer geometry, no allocation after construction.
    /// Hooks: the rows are filled from <see cref="SimConfig"/> in <see cref="AirZoneTable(SimConfig)"/> (the game-specific part: which kinds are zones and their size), and the caller
    /// supplies the column centre (a moving cloud or a fixed platform x) and applies the effect of its group (gravity, push, drag, ceiling) itself.
    /// </summary>
    public sealed class AirZoneTable
    {
        /// <summary>Which scan owns a zone row: Air = gravity, push and cap (ReadAirZones, veil); Mist = drag column; Lintel = ceiling. None = the platform kind has no zone.</summary>
        public const int GroupNone = 0, GroupAir = 1, GroupMist = 2, GroupLintel = 3;

        private struct Row
        {
            public int Group;
            public Fx HalfWidth, Height, Reach;
        }

        private readonly Row[] rows = new Row[64];   // indexed by (int)PlatformKind; the enum stays below 64

        public AirZoneTable(SimConfig cfg)
        {
            Set(PlatformKind.FizzVent, GroupAir, cfg.VentHalfWidth, cfg.VentHeight, cfg.VentHeight);
            Set(PlatformKind.PinwheelGust, GroupAir, cfg.PinwheelHalfWidth, cfg.PinwheelHeight, cfg.PinwheelHeight);
            Set(PlatformKind.FogPuffDrift, GroupAir, cfg.FogCloudWidth / 2, cfg.FogHeight, cfg.FogHeight);
            Set(PlatformKind.IncenseMistBank, GroupMist, cfg.MistHalfWidth, cfg.MistHeight, cfg.MistHeight);
            Set(PlatformKind.ToriiLintel, GroupLintel, cfg.LintelHalf, cfg.LintelHeight, cfg.LintelHeight + Fx.One);   // the lintel scan window is one unit taller than the ceiling
        }

        private void Set(PlatformKind kind, int group, Fx halfWidth, Fx height, Fx reach)
        {
            rows[(int)kind] = new Row { Group = group, HalfWidth = halfWidth, Height = height, Reach = reach };
        }

        /// <summary>The scan group of a platform kind (GroupNone when it has no zone).</summary>
        public int GroupOf(PlatformKind kind)
        {
            int k = (int)kind;
            return k < rows.Length ? rows[k].Group : GroupNone;
        }

        /// <summary>Scan window above the platform for a zone kind (zero when it has none).</summary>
        public Fx ReachOf(PlatformKind kind)
        {
            int k = (int)kind;
            return k < rows.Length ? rows[k].Reach : Fx.Zero;
        }

        /// <summary>True when a player at (<paramref name="px"/>, <paramref name="py"/>) is inside the column of a zone of this kind whose centre is at <paramref name="centreX"/> and whose surface is at <paramref name="surfaceY"/> (the feet are above the surface and within its height).</summary>
        public bool Covers(PlatformKind kind, Fx centreX, Fx surfaceY, Fx px, Fx py)
        {
            Row r = rows[(int)kind];
            return Fx.Abs(px - centreX) < r.HalfWidth && py - surfaceY < r.Height;
        }

        /// <summary>Half width of a zone kind (the ceiling scan uses it for the lintel).</summary>
        public Fx HalfWidthOf(PlatformKind kind) { return rows[(int)kind].HalfWidth; }

        /// <summary>Height of a zone kind above its platform.</summary>
        public Fx HeightOf(PlatformKind kind) { return rows[(int)kind].Height; }
    }
}
