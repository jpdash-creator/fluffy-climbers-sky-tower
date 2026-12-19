using System.Collections;
using System.Collections.Generic;
using System.Text;
using FluffyClimbers.Gameplay;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace FluffyClimbers.Tests
{
    /// <summary>One simulated phone shape (name, pixel width, pixel height).</summary>
    public struct UxAspect
    {
        public string Name; public int W, H;
        public UxAspect(string n, int w, int h) { Name = n; W = w; H = h; }
    }

    /// <summary>
    /// Reusable layout-test kit (generic piece, no game screens inside): a public replacement for the private plumbing that each UX test class used to copy
    /// (aspect table, safe areas, render-texture aspect switch, scene load, rect maths, the generic text/button/image overlap, touch-target, text-size and
    /// safe-area audit, de-duplicated reporting, optional screenshots). A game copies this file and its canvas conventions: screen-space-camera canvases,
    /// uGUI Text/Image/Button, a <c>UiKit.SafeAreaNormalized</c> hook and <c>GameSettings.TextPercent</c>/<c>LeftHanded</c> flags. The hooks are the audit
    /// delegate of <see cref="CheckScreen"/> (use <see cref="Audit"/> or a screen-specific one such as the text-on-art audit) and the
    /// <see cref="ShouldSkipImage"/> name filter for decorative scenery.
    /// </summary>
    public static class UxHarness
    {
        public static readonly UxAspect[] Aspects =
        {
            new UxAspect("9x16", 540, 960),
            new UxAspect("9x19.5", 450, 975),
            new UxAspect("9x21", 450, 1050),
            new UxAspect("3x4", 720, 960),
        };

        public static readonly Rect FullSafe = new Rect(0f, 0f, 1f, 1f);
        /// <summary>A rounded, notched phone.</summary>
        public static readonly Rect NotchSafe = new Rect(0.03f, 0.02f, 0.94f, 0.93f);

        /// <summary>Audit hook: (screen tag, aspect, safe area) returns the violations found on what is on screen now.</summary>
        public delegate List<string> AuditFunc(string screen, UxAspect aspect, Rect safe);

        sealed class Item { public RectTransform Rt; public Rect Box; public string Name; public bool IsButton; public bool IsImage; }

        // ---------------- scene and aspect plumbing ----------------

        public static IEnumerator Load(string scene)
        {
            var op = SceneManager.LoadSceneAsync(scene);
            while (!op.isDone) yield return null;
            yield return null;
            yield return null;
        }

        /// <summary>Points the canvases at a render texture of the given size so the CanvasScaler lays out for that aspect.</summary>
        public static IEnumerator ApplyAspect(UxAspect a, RenderTexture[] holder)
        {
            Camera cam = Camera.main;
            if (holder[0] != null) holder[0].Release();
            holder[0] = new RenderTexture(a.W, a.H, 24);
            cam.targetTexture = holder[0];
            cam.aspect = (float)a.W / a.H;
            RunView.AspectOverride = (float)a.W / a.H;
            foreach (Canvas c in Object.FindObjectsByType<Canvas>(FindObjectsSortMode.None))
            {
                if (c.renderMode == RenderMode.ScreenSpaceOverlay || c.renderMode == RenderMode.ScreenSpaceCamera)
                {
                    c.renderMode = RenderMode.ScreenSpaceCamera;
                    c.worldCamera = cam;
                    c.planeDistance = 1f;
                }
            }
            yield return null;
            yield return null;
            Canvas.ForceUpdateCanvases();
        }

        public static void Restore(RenderTexture[] holder)
        {
            Camera cam = Camera.main;
            if (cam != null) { cam.targetTexture = null; cam.ResetAspect(); }
            RunView.AspectOverride = 0f;
            if (holder[0] != null) holder[0].Release();
        }

        /// <summary>
        /// Shows a screen (the <paramref name="show"/> action runs once per aspect and safe area, so every state is rebuilt from scratch) on every
        /// aspect with and without a notch and appends what <paramref name="audit"/> finds. <paramref name="settleFrames"/> extra frames let layouts that
        /// move after the first pass (map tags) settle; <paramref name="shots"/> saves PNGs when BU_SHOTS is set.
        /// </summary>
        public static IEnumerator CheckScreen(string screen, System.Action show, List<string> all, AuditFunc audit = null, int settleFrames = 1, bool shots = true)
        {
            if (audit == null) audit = Audit;
            var holder = new RenderTexture[1];
            foreach (UxAspect a in Aspects)
            {
                foreach (Rect safe in new[] { FullSafe, NotchSafe })
                {
                    Rect s = safe;
                    UiKit.SafeAreaNormalized = () => s;
                    show();
                    yield return ApplyAspect(a, holder);
                    for (int i = 0; i < settleFrames; i++) yield return null;
                    all.AddRange(audit(screen + "@" + a.Name + (safe == NotchSafe ? "+notch" : ""), a, safe));
                    if (shots && safe == FullSafe) Shot(screen, a, holder[0]);
                }
            }
            Restore(holder);
        }

        /// <summary>Visual validation: with BU_SHOTS=dir set, an audited screen is saved as a PNG (9x16 and 9x21, normal text, right-handed) for review.</summary>
        public static void Shot(string screen, UxAspect a, RenderTexture rt)
        {
            string dir = System.Environment.GetEnvironmentVariable("BU_SHOTS");
            if (string.IsNullOrEmpty(dir) || rt == null) return;
            if (a.Name != "9x16" && a.Name != "9x21") return;
            if (GameSettings.TextPercent != 100 || GameSettings.LeftHanded) return;
            System.IO.Directory.CreateDirectory(dir);
            var prev = RenderTexture.active;
            RenderTexture.active = rt;
            var tex = new Texture2D(rt.width, rt.height, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0);
            tex.Apply();
            RenderTexture.active = prev;
            System.IO.File.WriteAllBytes(System.IO.Path.Combine(dir, screen + "_" + a.Name + ".png"), tex.EncodeToPNG());
            Object.Destroy(tex);
        }

        /// <summary>Fails with one line per distinct defect (the same defect is not repeated per aspect).</summary>
        public static void Report(List<string> problems, string title = "Critical UX violations")
        {
            var seen = new HashSet<string>();
            var sb = new StringBuilder();
            foreach (string p in problems)
            {
                string key = p.Substring(p.IndexOf(':') + 1);
                if (seen.Add(key)) sb.AppendLine(p);
            }
            Assert.IsEmpty(problems, title + " (" + seen.Count + " distinct):\n" + sb);
        }

        // ---------------- rect and hierarchy maths ----------------

        public static string Path(Transform t)
        {
            var sb = new StringBuilder(t.name);
            for (Transform p = t.parent; p != null && p.GetComponent<Canvas>() == null; p = p.parent) sb.Insert(0, p.name + "/");
            return sb.ToString();
        }

        public static bool IsDescendant(Transform child, Transform ancestor)
        {
            for (Transform t = child; t != null; t = t.parent) if (t == ancestor) return true;
            return false;
        }

        public static string Trim(string s) { s = s.Replace("\n", " "); return s.Length > 24 ? s.Substring(0, 24) : s; }

        public static Rect ToCanvasUnits(RectTransform rt, Camera cam, float scale)
        {
            var c = new Vector3[4];
            rt.GetWorldCorners(c);
            Vector3 a = cam.WorldToScreenPoint(c[0]);
            Vector3 b = cam.WorldToScreenPoint(c[2]);
            return new Rect(a.x / scale, a.y / scale, (b.x - a.x) / scale, (b.y - a.y) / scale);
        }

        /// <summary>Scenery and backing images that text may sit on by design (not audited as decorative images).</summary>
        public static bool ShouldSkipImage(string n)
        {
            return n == MetaController.LockedShadeName || n == "Bg" || n == "Fill" || n == "Panel" || n == "Ribbon" || n == "WalletPanel" || n == "StarPill" || n == "RowsBacking" || n == "TopBacking" || n == "SeamSky" || n == "NameBacking" || n == "Ground" || n == "GroundEdge" || n == "DirtOval" || n == "Backdrop";   // number badges sit on their own backing over a corner by design; the others are scenery
        }

        // ---------------- the generic audit ----------------

        /// <summary>Collects the visible text and button boxes in canvas units (reference pixels) and returns the violations found: text below 16 sp, touch targets below 48 dp, anything outside the safe area, overlapping text, buttons and decorative images.</summary>
        public static List<string> Audit(string screen, UxAspect a, Rect safe)
        {
            var problems = new List<string>();
            var items = new List<Item>();
            Camera cam = Camera.main;
            foreach (Canvas canvas in Object.FindObjectsByType<Canvas>(FindObjectsSortMode.None))
            {
                if (!canvas.isActiveAndEnabled || canvas.renderMode != RenderMode.ScreenSpaceCamera) continue;
                float scale = canvas.scaleFactor;

                foreach (Text t in canvas.GetComponentsInChildren<Text>(false))
                {
                    if (string.IsNullOrEmpty(t.text) || !t.gameObject.activeInHierarchy) continue;
                    if (t.color.a < 0.05f) continue;
                    Rect box = ToCanvasUnits(t.rectTransform, cam, scale);
                    // Use the size the text really needs, placed according to its alignment.
                    float pw = Mathf.Min(t.preferredWidth, box.width);
                    float ph = t.preferredHeight;
                    float x = box.x, y = box.y;
                    switch (t.alignment)
                    {
                        case TextAnchor.UpperCenter: case TextAnchor.MiddleCenter: case TextAnchor.LowerCenter: x += (box.width - pw) * 0.5f; break;
                        case TextAnchor.UpperRight: case TextAnchor.MiddleRight: case TextAnchor.LowerRight: x += box.width - pw; break;
                    }
                    switch (t.alignment)
                    {
                        case TextAnchor.UpperLeft: case TextAnchor.UpperCenter: case TextAnchor.UpperRight: y += box.height - ph; break;
                        case TextAnchor.MiddleLeft: case TextAnchor.MiddleCenter: case TextAnchor.MiddleRight: y += (box.height - ph) * 0.5f; break;
                    }
                    items.Add(new Item { Rt = t.rectTransform, Box = new Rect(x, y, pw, ph), Name = Path(t.transform) + " \"" + Trim(t.text) + "\"" });
                    if (t.fontSize < UiKit.MinBodyTextPx - 1f && !(t.fontStyle == FontStyle.Italic && t.fontSize >= 30))   // owner 2026-12-20: the italic notes of the two Free cards on Rewards are smaller on purpose (never below 30)
                        problems.Add(screen + ": text below 16 sp (" + t.fontSize + "): " + Path(t.transform));
                }

                // Decorative images (icons, stars, badges): text must not run over them unless the image is the text's own backing.
                foreach (Image img in canvas.GetComponentsInChildren<Image>(false))
                {
                    if (img.sprite == null || img.color.a < 0.3f || !img.gameObject.activeInHierarchy || Theme.IsSurfaceSprite(img.sprite)) continue;
                    if (img.GetComponent<Button>() != null) continue;          // buttons are audited as buttons
                    if (ShouldSkipImage(img.name)) continue;
                    Rect ib = ToCanvasUnits(img.rectTransform, cam, scale);
                    if (ib.width * ib.height > 0.35f * (a.W / scale) * (a.H / scale)) continue;   // full-screen art
                    items.Add(new Item { Rt = img.rectTransform, Box = ib, Name = Path(img.transform) + " [image]", IsImage = true });
                }

                foreach (Button b in canvas.GetComponentsInChildren<Button>(false))
                {
                    if (!b.gameObject.activeInHierarchy) continue;
                    var rt = (RectTransform)b.transform;
                    Rect box = ToCanvasUnits(rt, cam, scale);
                    items.Add(new Item { Rt = rt, Box = box, Name = Path(rt) + " [button]", IsButton = true });
                    if (box.width < UiKit.MinTouchPx - 1f || box.height < UiKit.MinTouchPx - 1f)
                        problems.Add(screen + ": touch target below 48 dp (" + Mathf.RoundToInt(box.width) + "x" + Mathf.RoundToInt(box.height) + "): " + Path(rt));
                }

                // Content inside a scroll view (the world map) is only audited where the viewport shows it; the mask clips the rest.
                for (int n = items.Count - 1; n >= 0; n--)
                {
                    ScrollRect sr = items[n].Rt.GetComponentInParent<ScrollRect>();
                    if (sr == null || sr.viewport == null || sr.GetComponentInParent<Canvas>() != canvas) continue;
                    Rect vp = ToCanvasUnits(sr.viewport, cam, scale);
                    Transform topBar = null;
                    foreach (Transform tr in sr.transform.parent.GetComponentsInChildren<Transform>(false)) if (tr.name == "TopBacking") { topBar = tr; break; }
                    if (topBar != null) vp.yMax = Mathf.Min(vp.yMax, ToCanvasUnits((RectTransform)topBar, cam, scale).yMin);   // the map shows through the floating top bar; only the part below it is audited
                    Rect b = items[n].Box;
                    float x0 = Mathf.Max(b.xMin, vp.xMin), x1 = Mathf.Min(b.xMax, vp.xMax);
                    float y0 = Mathf.Max(b.yMin, vp.yMin), y1 = Mathf.Min(b.yMax, vp.yMax);
                    if (x1 <= x0 || y1 <= y0) { items.RemoveAt(n); continue; }
                    items[n].Box = new Rect(x0, y0, x1 - x0, y1 - y0);
                }

                // Content under a Mask (a hero face: the doll is much bigger than the round window it shows through) is only visible inside the mask: audit just that part.
                for (int n = items.Count - 1; n >= 0; n--)
                {
                    Transform host = items[n].Rt.parent;
                    Mask mk = host != null ? host.GetComponentInParent<Mask>() : null;
                    if (mk == null || !mk.isActiveAndEnabled || mk.GetComponentInParent<Canvas>() != canvas) continue;
                    Rect mb = ToCanvasUnits(mk.rectTransform, cam, scale);
                    Rect ib = items[n].Box;
                    float x0 = Mathf.Max(ib.xMin, mb.xMin), x1 = Mathf.Min(ib.xMax, mb.xMax);
                    float y0 = Mathf.Max(ib.yMin, mb.yMin), y1 = Mathf.Min(ib.yMax, mb.yMax);
                    if (x1 <= x0 || y1 <= y0) { items.RemoveAt(n); continue; }
                    items[n].Box = new Rect(x0, y0, x1 - x0, y1 - y0);
                }

                // A modal popup or overlay hides everything behind it: only the modal is audited.
                if (items.Exists(i => i.Name.StartsWith("Popup/") || i.Name.StartsWith("Overlay/")))
                    items.RemoveAll(i => !(i.Name.StartsWith("Popup/") || i.Name.StartsWith("Overlay/")));

                // Inside the safe area (normalised to the canvas size in canvas units).
                float cw = a.W / scale, ch = a.H / scale;
                var sa = new Rect(safe.x * cw, safe.y * ch, safe.width * cw, safe.height * ch);
                foreach (Item it in items)
                {
                    if (it.IsImage) continue;
                    const float tol = 2f;
                    if (it.Box.xMin < sa.xMin - tol || it.Box.xMax > sa.xMax + tol || it.Box.yMin < sa.yMin - tol || it.Box.yMax > sa.yMax + tol)
                        problems.Add(screen + ": outside the safe area: " + it.Name + " " + it.Box + " safe " + sa);
                }
            }

            // Overlap of text or buttons (shared ancestors and button labels are not overlaps).
            for (int i = 0; i < items.Count; i++)
            {
                for (int j = i + 1; j < items.Count; j++)
                {
                    Item p = items[i], q = items[j];
                    if (IsDescendant(p.Rt, q.Rt) || IsDescendant(q.Rt, p.Rt)) continue;
                    if (p.IsImage != q.IsImage)
                    {
                        // image vs text only; an image next to a button is fine
                        Item other = p.IsImage ? q : p;
                        if (other.IsButton) continue;
                    }
                    else if (p.IsImage && q.IsImage) continue;
                    if (!p.Box.Overlaps(q.Box)) continue;
                    float ox = Mathf.Min(p.Box.xMax, q.Box.xMax) - Mathf.Max(p.Box.xMin, q.Box.xMin);
                    float oy = Mathf.Min(p.Box.yMax, q.Box.yMax) - Mathf.Max(p.Box.yMin, q.Box.yMin);
                    if (ox < 6f || oy < 6f) continue;
                    problems.Add(screen + ": overlap " + ox.ToString("F0") + "x" + oy.ToString("F0") + ": " + p.Name + "  <>  " + q.Name);
                }
            }
            return problems;
        }
    }
}
