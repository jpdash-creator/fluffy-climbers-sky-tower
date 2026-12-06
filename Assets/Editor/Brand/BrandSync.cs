using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace FluffyClimbers.Editor.Brand
{
    /// <summary>
    /// The J D Games brand files live ONLY in Planning/Brand/jd-games (the master, owner 2026-12-06). Unity can only pack files from Assets, so this copies the
    /// ones the game needs into the generated folder Assets/Resources/Brand (git-ignored): when the editor opens, after a script reload and before every build.
    /// Edit or replace the files in the master folder, never in the generated one.
    /// </summary>
    [InitializeOnLoad]
    public static class BrandSync
    {
        public const string MasterFolder = "Planning/Brand/jd-games";
        public const string TargetFolder = "Assets/Resources/Brand";
        static readonly string[] Files = { "jd_J.png", "jd_D.png", "jd_intro.wav" };

        static BrandSync() { EditorApplication.delayCall += () => Sync(); }

        static string ProjectRoot { get { return Path.GetDirectoryName(Application.dataPath); } }

        [MenuItem("Tools/Fluffy Climbers: Tower Jump/Sync Brand Files")]
        public static void SyncMenu() { Sync(); }

        /// <summary>Copies every master file that is new or different; returns true when something changed.</summary>
        public static bool Sync()
        {
            bool changed = false;
            string master = Path.Combine(ProjectRoot, MasterFolder.Replace('/', Path.DirectorySeparatorChar));
            string target = Path.Combine(ProjectRoot, TargetFolder.Replace('/', Path.DirectorySeparatorChar));
            if (!Directory.Exists(master)) return false;
            Directory.CreateDirectory(target);
            foreach (string f in Files)
            {
                string src = Path.Combine(master, f), dst = Path.Combine(target, f);
                if (!File.Exists(src)) continue;
                if (File.Exists(dst) && File.GetLastWriteTimeUtc(dst) == File.GetLastWriteTimeUtc(src) && new FileInfo(dst).Length == new FileInfo(src).Length) continue;
                File.Copy(src, dst, true);
                File.SetLastWriteTimeUtc(dst, File.GetLastWriteTimeUtc(src));
                changed = true;
            }
            if (changed) AssetDatabase.Refresh();
            return changed;
        }

        /// <summary>The two logo layers are sprites (no mipmaps), imported the first time they are copied.</summary>
        sealed class BrandImport : AssetPostprocessor
        {
            void OnPreprocessTexture()
            {
                if (!assetPath.StartsWith(TargetFolder)) return;
                var ti = (TextureImporter)assetImporter;
                ti.textureType = TextureImporterType.Sprite;
                ti.spriteImportMode = SpriteImportMode.Single;
                ti.spritePixelsPerUnit = 100f;
                ti.mipmapEnabled = false;
                ti.alphaIsTransparency = true;
                ti.filterMode = FilterMode.Bilinear;
                ti.maxTextureSize = 2048;
                ti.textureCompression = TextureImporterCompression.CompressedHQ;
            }
        }

        sealed class BuildHook : IPreprocessBuildWithReport
        {
            public int callbackOrder { get { return -100; } }
            public void OnPreprocessBuild(BuildReport report) { Sync(); AssetDatabase.Refresh(); }
        }
    }
}
