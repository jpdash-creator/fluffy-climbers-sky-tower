using UnityEngine;
using UnityEngine.UI;

namespace FluffyClimbers.Gameplay
{
    /// <summary>
    /// J D Games intro (owner 2026-12-06): plays once at start-up right after the Unity splash. A dark navy screen, the J slides in from the left and the controller D from the
    /// right, they meet with a squash and a burst of pixel sparkles, a shine sweeps over the logo, then G-A-M-E-S pops in letter by letter (Lilita One) and it fades out after 4 s.
    /// Tap skips after one second. Reduced motion: a plain 2.5 s fade without slide, sparkles or shine. The music (Resources/Brand/jd_intro, master in Planning/Brand/jd-games) is the
    /// clock when it plays, so the big hit lands when the two halves meet; without it the intro is silent and runs on the real-time clock. The files come from the master folder through
    /// Assets/Editor/Brand/BrandSync.cs. Never plays in batch mode (automated tests).
    /// </summary>
    public sealed class BrandIntro : MonoBehaviour
    {
        // ---- the timeline, in seconds (pure functions, EditMode tested) ----
        public const float Duration = 4f, ReducedDuration = 2.5f, SkipFrom = 1f, FadeOut = 0.3f, FadeIn = 0.35f;
        public const float SlideStart = 0.35f, Meet = 0.9f, ShineStart = 1.4f, ShineEnd = 1.9f, LettersStart = 1.8f, LetterStep = 0.18f, LetterPop = 0.28f, SkipFade = 0.25f;
        public const int LetterCount = 5;

        public static float Clamp01(float v) { return v < 0f ? 0f : (v > 1f ? 1f : v); }
        public static float Progress(float t, float from, float to) { return to <= from ? (t >= to ? 1f : 0f) : Clamp01((t - from) / (to - from)); }
        public static float EaseOutCubic(float p) { float q = 1f - p; return 1f - q * q * q; }
        public static float EaseOutBack(float p) { const float c1 = 1.70158f, c3 = c1 + 1f; float q = p - 1f; return 1f + c3 * q * q * q + c1 * q * q; }
        /// <summary>0 to 1 offset of a slide: eases out and arrives exactly at <see cref="Meet"/>.</summary>
        public static float Slide(float t) { return EaseOutCubic(Progress(t, SlideStart, Meet)); }
        /// <summary>Scale of the two halves: 1, a little squash at the meeting, back to 1.</summary>
        public static float Squash(float t) { float p = Progress(t, Meet, Meet + 0.3f); return 1f + 0.07f * Mathf.Sin(p * Mathf.PI); }
        public static float LetterScale(float t, int index) { return EaseOutBack(Progress(t, LettersStart + index * LetterStep, LettersStart + index * LetterStep + LetterPop)); }
        public static float Alpha(float t, float duration) { return Mathf.Min(Progress(t, 0f, FadeIn), 1f - Progress(t, duration - FadeOut, duration)); }

        /// <summary>The intro plays once per process, never in batch mode and never when the logo pictures are missing.</summary>
        public static bool Done;
        public static bool ShouldPlay { get { return !Done && !Application.isBatchMode && Resources.Load<Sprite>(ResJ) != null && Resources.Load<Sprite>(ResD) != null; } }
        public bool Finished { get; private set; }

        const string ResJ = "Brand/jd_J", ResD = "Brand/jd_D", ResMusic = "Brand/jd_intro";
        const float LogoW = 800f, LogoH = 525f, LogoY = 150f, LettersY = -250f, LetterGap = 14f;   // reference pixels (1080 x 1920); the pictures are 1078 x 707
        static readonly Color Top = new Color(0.106f, 0.122f, 0.40f), Bottom = new Color(0.05f, 0.06f, 0.20f);
        static readonly Color[] LetterColors =
        {
            new Color(0.18f, 0.86f, 0.96f), new Color(0.25f, 0.61f, 0.95f), new Color(0.61f, 0.31f, 0.88f), new Color(0.90f, 0.22f, 0.56f), new Color(1f, 0.79f, 0.24f)
        };
        static readonly Color[] SparkleColors =
        {
            new Color(1f, 0.79f, 0.24f), new Color(0.97f, 0.63f, 0.10f), new Color(0.18f, 0.86f, 0.96f), new Color(0.90f, 0.22f, 0.56f), Color.white
        };

        Canvas canvas;
        CanvasGroup group;
        RectTransform content;
        RectTransform jRt, dRt, shineJ, shineD;
        RectTransform[] letters = new RectTransform[LetterCount];
        Image[] sparks;
        Vector2[] sparkDir;
        float[] sparkStart, sparkSize;
        AudioSource audio;
        bool reduced, useAudio, skipped, driven;
        float startTime, skipAt, skipReal, last;

        /// <summary>Starts the intro on a new top canvas under <paramref name="parent"/>. <paramref name="manualClock"/>: the test drives it with <see cref="Evaluate"/>.</summary>
        public static BrandIntro Begin(Transform parent, bool manualClock = false)
        {
            var go = new GameObject("BrandIntro");
            go.transform.SetParent(parent, false);
            BrandIntro b = go.AddComponent<BrandIntro>();
            b.Build(manualClock);
            return b;
        }

        void Build(bool manualClock)
        {
            driven = manualClock;
            reduced = GameSettings.ReducedMotion;
            canvas = UiKit.CreateCanvas("BrandIntroUi", 5000);
            canvas.transform.SetParent(transform, false);
            RectTransform root = (RectTransform)canvas.transform;
            // background: vertical navy gradient (a 1 x 64 texture stretched over the screen; one-off allocation)
            var tex = new Texture2D(1, 64, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            for (int y = 0; y < 64; y++) tex.SetPixel(0, y, Color.Lerp(Bottom, Top, y / 63f));
            tex.Apply(false, true);
            var bg = new GameObject("Bg", typeof(RectTransform), typeof(RawImage)).GetComponent<RawImage>();
            bg.transform.SetParent(root, false);
            bg.texture = tex;
            bg.raycastTarget = true;
            RectTransform bgr = bg.rectTransform;
            bgr.anchorMin = Vector2.zero; bgr.anchorMax = Vector2.one; bgr.offsetMin = bgr.offsetMax = Vector2.zero;

            // everything that fades (logo, letters, sparkles) sits in "Content"; the navy background is solid from the very first frame and stays until the scene changes (owner 2026-12-06: nothing of the loading screen shows)
            content = new GameObject("Content", typeof(RectTransform), typeof(CanvasGroup)).GetComponent<RectTransform>();
            content.SetParent(root, false);
            content.anchorMin = Vector2.zero; content.anchorMax = Vector2.one; content.offsetMin = content.offsetMax = Vector2.zero;
            group = content.GetComponent<CanvasGroup>();
            group.alpha = 0f;
            group.blocksRaycasts = false;
            root = content;

            jRt = Layer(root, "J", Resources.Load<Sprite>(ResJ), out shineJ);
            dRt = Layer(root, "D", Resources.Load<Sprite>(ResD), out shineD);

            // the letters sit side by side by their real widths (an M is wider than an E), with a small even gap
            float[] w = new float[LetterCount];
            float total = 0f;
            for (int i = 0; i < LetterCount; i++)
            {
                Text t = UiKit.AddText(root, "Letter" + i, "GAMES".Substring(i, 1), 200, LetterColors[i], TextAnchor.MiddleCenter, true);
                t.horizontalOverflow = HorizontalWrapMode.Overflow;
                RectTransform rt = (RectTransform)t.transform;
                rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
                w[i] = Mathf.Max(60f, t.preferredWidth);
                rt.sizeDelta = new Vector2(w[i], 220f);
                total += w[i] + (i > 0 ? LetterGap : 0f);
                letters[i] = rt;
            }
            float x = -total / 2f;
            for (int i = 0; i < LetterCount; i++) { letters[i].anchoredPosition = new Vector2(x + w[i] / 2f, LettersY); x += w[i] + LetterGap; }

            // sparkle pool (pixel squares): 22 for the burst, 8 for the star and the calm twinkle at the end
            int n = 30;
            sparks = new Image[n]; sparkDir = new Vector2[n]; sparkStart = new float[n]; sparkSize = new float[n];
            for (int i = 0; i < n; i++)
            {
                Image s = UiKit.AddImage(root, "Spark" + i, null, SparkleColors[i % SparkleColors.Length]);
                s.color = SparkleColors[i % SparkleColors.Length];
                float h = Mathf.Abs(Mathf.Sin(i * 12.9898f) * 43758.5453f) % 1f, h2 = Mathf.Abs(Mathf.Sin(i * 78.233f) * 12345.678f) % 1f;
                float ang = (i < 22 ? i / 22f * 6.2832f + h * 0.4f : h * 6.2832f);
                float speed = i < 22 ? 380f + h2 * 520f : 0f;
                sparkDir[i] = new Vector2(Mathf.Cos(ang), Mathf.Sin(ang)) * speed;
                sparkSize[i] = 12f + Mathf.Floor(h2 * 3f) * 7f;
                sparkStart[i] = i < 22 ? Meet : (i < 26 ? Meet + 0.1f + (i - 22) * 0.07f : 2.9f + (i - 26) * 0.25f);
                s.rectTransform.anchorMin = s.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
                s.rectTransform.sizeDelta = new Vector2(sparkSize[i], sparkSize[i]);
                s.gameObject.SetActive(false);
                sparks[i] = s;
            }

            // tap to skip, from the second on
            var btn = bg.gameObject.AddComponent<Button>();
            btn.transition = Selectable.Transition.None;
            btn.onClick.AddListener(Skip);

            AudioClip clip = Resources.Load<AudioClip>(ResMusic);
            useAudio = !driven && clip != null && GameSettings.Sound;
            if (useAudio)
            {
                audio = gameObject.AddComponent<AudioSource>();
                audio.clip = clip; audio.playOnAwake = false; audio.spatialBlend = 0f; audio.volume = 0.9f;
                audio.Play();
            }
            startTime = Time.realtimeSinceStartup;
            Evaluate(0f);
        }

        RectTransform Layer(RectTransform root, string name, Sprite sprite, out RectTransform shine)
        {
            Image img = UiKit.AddImage(root, name, sprite, Color.white);
            RectTransform rt = img.rectTransform;
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = new Vector2(LogoW, LogoH);
            rt.anchoredPosition = new Vector2(0f, LogoY);
            img.gameObject.AddComponent<Mask>().showMaskGraphic = true;   // the shine only shows on the letter, never on the background
            Image band = UiKit.AddImage(rt, "Shine", null, new Color(1f, 1f, 1f, 0.38f));
            band.rectTransform.sizeDelta = new Vector2(80f, LogoH * 1.6f);
            band.rectTransform.localRotation = Quaternion.Euler(0f, 0f, 20f);
            band.gameObject.SetActive(false);
            shine = band.rectTransform;
            return rt;
        }

        void Update()
        {
            if (driven || Finished) return;
            float t = Time.realtimeSinceStartup - startTime;
            if (skipped) t = skipAt + (Time.realtimeSinceStartup - skipReal);
            else if (useAudio && audio != null && audio.isPlaying) t = audio.time;   // the music is the clock
            Evaluate(t);
        }

        /// <summary>Tap: jumps to the fade-out (only from <see cref="SkipFrom"/> on).</summary>
        public void Skip()
        {
            if (skipped || Finished) return;
            float t = last;
            if (t < SkipFrom) return;
            skipped = true; skipAt = t; skipReal = Time.realtimeSinceStartup;
            if (audio != null) audio.volume = 0.9f;
        }

        public float TotalDuration { get { return reduced ? ReducedDuration : Duration; } }

        /// <summary>Puts the intro in the state of time <paramref name="t"/> (seconds).</summary>
        public void Evaluate(float t)
        {
            last = t;
            float dur = TotalDuration;
            float a;
            if (skipped)
            {
                float k = Progress(t, skipAt, skipAt + SkipFade);
                a = Alpha(skipAt, dur) * (1f - k);
                if (audio != null) audio.volume = 0.9f * (1f - k);
                if (k >= 1f) Complete();
            }
            else
            {
                a = Alpha(t, dur);
                if (t >= dur) Complete();
            }
            group.alpha = a;

            if (reduced)
            {
                jRt.anchoredPosition = dRt.anchoredPosition = new Vector2(0f, LogoY);
                jRt.localScale = dRt.localScale = Vector3.one;
                for (int i = 0; i < LetterCount; i++) letters[i].localScale = Vector3.one;
                for (int i = 0; i < sparks.Length; i++) sparks[i].gameObject.SetActive(false);
                shineJ.gameObject.SetActive(false); shineD.gameObject.SetActive(false);
                return;
            }

            float s = Slide(t), sq = Squash(t);
            float breathe = 1f + 0.012f * Mathf.Sin(Mathf.Max(0f, t - 2.8f) * 4.2f) * Progress(t, 2.8f, 3.1f);
            float off = 760f * (1f - s);
            jRt.anchoredPosition = new Vector2(-off, LogoY);
            dRt.anchoredPosition = new Vector2(off, LogoY);
            jRt.localScale = dRt.localScale = Vector3.one * (sq * breathe);
            for (int i = 0; i < LetterCount; i++) letters[i].localScale = Vector3.one * Mathf.Max(0f, LetterScale(t, i));

            // shine: one diagonal band sweeping left to right across the logo (world x shared by both layers)
            float p = Progress(t, ShineStart, ShineEnd);
            bool on = p > 0f && p < 1f;
            float wx = Mathf.Lerp(-LogoW * 0.62f, LogoW * 0.62f, p);
            shineJ.gameObject.SetActive(on); shineD.gameObject.SetActive(on);
            if (on) { shineJ.anchoredPosition = new Vector2(wx - jRt.anchoredPosition.x, 0f); shineD.anchoredPosition = new Vector2(wx - dRt.anchoredPosition.x, 0f); }

            Vector2 centre = new Vector2((517f - 539f) * (LogoW / 1078f), LogoY);   // the gap between J and D
            Vector2 star = new Vector2((156f - 539f) * (LogoW / 1078f), LogoY + (353f - 93f) * (LogoH / 707f));   // the pixel star on the J
            for (int i = 0; i < sparks.Length; i++)
            {
                float life = i < 22 ? 0.75f : 0.5f;
                float age = t - sparkStart[i];
                bool live = age >= 0f && age < life;
                sparks[i].gameObject.SetActive(live);
                if (!live) continue;
                float q = age / life;
                Vector2 pos;
                if (i < 22) pos = centre + sparkDir[i] * age * (1f - 0.35f * q);
                else if (i < 26) pos = star + new Vector2(Mathf.Cos(i * 2.1f), Mathf.Sin(i * 2.1f)) * (30f + 70f * q);
                else pos = star + new Vector2(Mathf.Cos(i * 1.3f) * 520f, Mathf.Sin(i * 1.7f) * 260f - 40f) * 0.6f + new Vector2(0f, 40f * q);
                sparks[i].rectTransform.anchoredPosition = new Vector2(Mathf.Round(pos.x / 4f) * 4f, Mathf.Round(pos.y / 4f) * 4f);   // snapped like pixels
                float sc = (1f - q) * (q < 0.15f ? q / 0.15f : 1f);
                sparks[i].rectTransform.localScale = Vector3.one * Mathf.Max(0.01f, sc);
            }
        }

        void Complete()
        {
            if (Finished) return;
            Finished = true;
            Done = true;
            if (audio != null) audio.Stop();
            if (content != null) content.gameObject.SetActive(false);   // the solid background stays: the loading finishes unseen behind it and the next scene replaces it
        }
    }
}
