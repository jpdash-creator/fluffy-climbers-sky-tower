using System.Collections;
using System.IO;
using FluffyClimbers.Gameplay;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace FluffyClimbers.Tests.PlayModeTests
{
    /// <summary>Screenshots of the J D Games intro at fixed moments (E:/Unity/shots/brand_intro, 720 x 1280 and 720 x 1560) so the animation can be looked at without a phone. Needs graphics (not -nographics).</summary>
    public class BrandIntroShotsTests
    {
        [UnityTest]
        public IEnumerator IntroFramesAreWritten()
        {
            if (UnityEngine.SystemInfo.graphicsDeviceType == UnityEngine.Rendering.GraphicsDeviceType.Null) { Assert.Pass("no graphics"); yield break; }
            string dir = "E:/Unity/shots/brand_intro";
            Directory.CreateDirectory(dir);
            BrandIntro.Done = false;
            var camGo = new GameObject("shotcam");
            Camera cam = camGo.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = Color.black; cam.orthographic = true;
            var host = new GameObject("host");
            BrandIntro b = BrandIntro.Begin(host.transform, true);
            foreach (int[] size in new[] { new[] { 720, 1280 }, new[] { 720, 1560 } })
            {
                var rt = new RenderTexture(size[0], size[1], 24);
                cam.targetTexture = rt; cam.aspect = (float)size[0] / size[1];
                foreach (Canvas c in host.GetComponentsInChildren<Canvas>(true)) { c.renderMode = RenderMode.ScreenSpaceCamera; c.worldCamera = cam; c.planeDistance = 1f; }
                foreach (float t in new[] { 0.2f, 0.6f, 0.93f, 1.05f, 1.2f, 1.6f, 1.9f, 2.2f, 2.6f, 3.2f, 3.8f })
                {
                    b.Evaluate(t);
                    yield return null;
                    Canvas.ForceUpdateCanvases();
                    cam.Render();
                    var prev = RenderTexture.active;
                    RenderTexture.active = rt;
                    var tex = new Texture2D(rt.width, rt.height, TextureFormat.RGB24, false);
                    tex.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0);
                    tex.Apply();
                    RenderTexture.active = prev;
                    File.WriteAllBytes(Path.Combine(dir, "intro_" + size[1] + "_" + t.ToString("0.00", System.Globalization.CultureInfo.InvariantCulture) + ".png"), tex.EncodeToPNG());
                    Object.Destroy(tex);
                }
                cam.targetTexture = null; rt.Release();
            }
            Object.Destroy(host); Object.Destroy(camGo);
            BrandIntro.Done = false;
        }
    }
}
