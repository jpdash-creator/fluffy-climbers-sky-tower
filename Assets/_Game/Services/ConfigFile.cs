using UnityEngine;

namespace FluffyClimbers.Monetization
{
    /// <summary>
    /// GENERIC CORE: reads a JSON config file shipped under Resources (Services/ads_config, iap_config, play_games_config, ...). Hook: the caller decodes the text with its own pure parser, so the decoding stays testable
    /// without Unity. A missing file gives null (the caller then keeps its placeholder defaults); an unreadable one logs one warning with the caller's tag and also gives null. Never throws.
    /// </summary>
    public static class ConfigFile
    {
        public static string ReadText(string resourcePath, string tag)
        {
            try
            {
                TextAsset t = Resources.Load<TextAsset>(resourcePath);
                return t != null ? t.text : null;
            }
            catch (System.Exception e) { Debug.LogWarning("[" + tag + "] " + resourcePath + " unreadable: " + e.Message); return null; }
        }
    }
}
