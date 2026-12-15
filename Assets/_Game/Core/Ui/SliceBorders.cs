using System.Collections.Generic;
using System.Text.RegularExpressions;
using UnityEngine;

namespace FluffyClimbers.Gameplay
{
    /// <summary>
    /// GENERIC (reusable in another game): reads the 9-slice borders of a sheet of plates from a small JSON text asset in Resources, shaped
    /// <c>{"card_cream": {"w": 512, "h": 256, "border": [left, bottom, right, top]}, ...}</c> (written by the art pipeline). The Gameplay assembly has no JSON library, so a
    /// pattern reads it. Hook: the Resources path (no extension); the caller caches the dictionary. A missing file gives an empty dictionary (plain fallback art, CUX-10).
    /// </summary>
    public static class SliceBorders
    {
        static readonly Regex Entry = new Regex("\"([^\"]+)\"\\s*:\\s*\\{[^}]*?\"border\"\\s*:\\s*\\[\\s*(\\d+)\\s*,\\s*(\\d+)\\s*,\\s*(\\d+)\\s*,\\s*(\\d+)\\s*\\]", RegexOptions.Singleline);

        /// <summary>Loads Resources/<paramref name="resourcePath"/> and returns name to border (x left, y bottom, z right, w top, in texture pixels).</summary>
        public static Dictionary<string, Vector4> Load(string resourcePath)
        {
            var borders = new Dictionary<string, Vector4>();
            TextAsset ta = Resources.Load<TextAsset>(resourcePath);
            if (ta == null) return borders;
            foreach (Match m in Entry.Matches(ta.text))
                borders[m.Groups[1].Value] = new Vector4(int.Parse(m.Groups[2].Value), int.Parse(m.Groups[3].Value), int.Parse(m.Groups[4].Value), int.Parse(m.Groups[5].Value));
            return borders;
        }
    }
}
