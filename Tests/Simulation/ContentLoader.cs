using System;
using System.Collections.Generic;
using System.IO;
using FluffyClimbers.Content;
using Newtonsoft.Json;

namespace FluffyClimbers.Simulation.Tests
{
    /// <summary>One shipped level as the Simulation sees it.</summary>
    public sealed class LoadedLevel
    {
        public string Id;
        public int Region;
        public string ClassName;
        public double BaseD;
        public LevelSpec Spec;
    }

    /// <summary>
    /// Test-side reader of the content JSON (Content/levels, Content/regions). The mapping to LevelSpec is the game's own (Content/LevelSpecFactory.cs, linked into this test project).
    /// </summary>
    public static class ContentLoader
    {
        public static string FindRoot()
        {
            // FLUFFY_ROOT: lets a helper build into its own output folder outside the repo (dotnet test -o ...) and still find Content/.
            string env = Environment.GetEnvironmentVariable("FLUFFY_ROOT");
            if (!string.IsNullOrEmpty(env) && Directory.Exists(Path.Combine(env, "Content", "levels"))) return env;
            string dir = AppContext.BaseDirectory;
            while (dir != null && !Directory.Exists(Path.Combine(dir, "Content", "levels"))) dir = Path.GetDirectoryName(dir);
            return dir;
        }

        private static T Read<T>(string path)
        {
            return JsonConvert.DeserializeObject<T>(File.ReadAllText(path));
        }

        /// <summary>Region offset and signature as shipped in Content/regions (single source for tests that need them without levels).</summary>
        public static void LoadRegionRules(string root, int region, out Fx offset, out SignatureKind signature)
        {
            string prefix = "region_" + region.ToString("D3") + "_";
            string[] regionFiles = Directory.GetFiles(Path.Combine(root, "Content", "regions"), prefix + "*.json");
            if (regionFiles.Length != 1) throw new InvalidOperationException("missing content for region " + region);
            RegionDef def = Read<RegionDef>(regionFiles[0]);
            offset = Fx.FromRatio((int)Math.Round(def.Rules.DifficultyOffset * 10000), 10000);
            signature = SignatureKinds.FromModuleId(def.Rules.SignatureModule);
        }

        private static readonly Dictionary<int, LayoutSpec[]> cycleCache = new Dictionary<int, LayoutSpec[]>();

        /// <summary>The Endless / Time Attack layout targets of a shipped region 1..30 (index = level, 0 unused), null when the region has none.</summary>
        public static LayoutSpec[] CycleLayouts(int region)
        {
            lock (cycleCache)
            {
                LayoutSpec[] cycle;
                if (cycleCache.TryGetValue(region, out cycle)) return cycle;
                List<LoadedLevel> levels = LoadRegions(FindRoot(), region, region);
                cycle = new LayoutSpec[levels.Count + 1];
                bool any = false;
                foreach (LoadedLevel l in levels) { cycle[l.Spec.LevelIndex] = l.Spec.Layout; any |= l.Spec.Layout != null; }
                if (!any) cycle = null;
                cycleCache[region] = cycle;
                return cycle;
            }
        }

        /// <summary>The shipped levels of the regions, mapped by the REAL game mapping (Content/LevelSpecFactory.Build, linked into this project), not by a copy of it.</summary>
        public static List<LoadedLevel> LoadRegions(string root, int firstRegion, int lastRegion)
        {
            List<LoadedLevel> result = new List<LoadedLevel>();
            for (int region = firstRegion; region <= lastRegion; region++)
            {
                string prefix = "region_" + region.ToString("D3") + "_";
                string[] regionFiles = Directory.GetFiles(Path.Combine(root, "Content", "regions"), prefix + "*.json");
                string[] levelFiles = Directory.GetFiles(Path.Combine(root, "Content", "levels"), prefix + "*_levels.json");
                if (regionFiles.Length != 1 || levelFiles.Length != 1) throw new InvalidOperationException("missing content for region " + region);

                RegionDef regionDef = Read<RegionDef>(regionFiles[0]);
                List<LevelDef> levels = Read<List<LevelDef>>(levelFiles[0]);
                foreach (LevelDef lv in levels)
                {
                    LoadedLevel ll = new LoadedLevel();
                    ll.Id = lv.Id;
                    ll.Region = region;
                    ll.ClassName = lv.LevelClass;
                    ll.BaseD = lv.Difficulty;
                    ll.Spec = LevelSpecFactory.Build(lv, regionDef);
                    result.Add(ll);
                }
            }
            return result;
        }
    }
}
