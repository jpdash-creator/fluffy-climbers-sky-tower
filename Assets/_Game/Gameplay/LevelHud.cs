using System;
using FluffyClimbers.Simulation;
using UnityEngine;
using UnityEngine.UI;

namespace FluffyClimbers.Gameplay
{
    /// <summary>The three pictures of a trend indicator beside the level chip (for example up arrow = the rival leads, down arrow = you lead, pin = even). Names of ToyKit sprites.</summary>
    public sealed class TrendIcons
    {
        public string Even, Up, Down;
    }

    /// <summary>What a level HUD may use of the run HUD: the one level chip in the timer row, its trend icon and the tower gauge. The run HUD implements it; a game with another HUD implements its own.</summary>
    public interface ILevelHudHost
    {
        /// <summary>The HUD is mirrored for the left-handed layout.</summary>
        bool Mirror { get; }
        /// <summary>The tower gauge track (children are markers), null when there is none.</summary>
        RectTransform GaugeTrack { get; }
        /// <summary>The base line of the level chip (no-op when unchanged). Compared by reference first, so cached strings cost nothing.</summary>
        void SetLine(string s);
        /// <summary>A transient cue over the base line (null = back to the base line).</summary>
        void SetCue(string s);
        /// <summary>The base line before the chip exists (Build time): shown from the first frame.</summary>
        void SetInitialLine(string s);
        /// <summary>Sets the chip's trend icon: sign above 0 = Up, below 0 = Down, 0 = Even (no-op without a trend icon).</summary>
        void SetTrend(int sign);
    }

    /// <summary>
    /// The HUD side of ONE special level type: what it adds to the run screen and the pop-ups. One small class per type, listed once in <see cref="LevelHuds.Factories"/>; the run HUD only loops over the
    /// instances of the running level, it never tests a goal type itself. A new special type = one class of this interface (derive from <see cref="LevelHudBase"/> and override what it needs) plus one
    /// factory entry; a type that also ends the run for its own reason adds an <see cref="ILevelFailRule"/>. Hooks: <see cref="Build"/> (once, may allocate: cached texts, markers),
    /// <see cref="Refresh"/> (every frame, no allocation), <see cref="BuildIntro"/>, <see cref="BuildResult"/>, <see cref="FailBadge"/>, <see cref="FailProgressLabel"/>.
    /// Instances hold per-run state: <see cref="LevelHuds.For"/> makes new ones for every run.
    /// </summary>
    public interface ILevelHud
    {
        /// <summary>True when this type is the level of the run. An applicable HUD always shows the level chip.</summary>
        bool Applies(RunSession s);
        /// <summary>The trend icon set of the chip, or null.</summary>
        TrendIcons Trend { get; }
        void Build(ILevelHudHost host, RunSession s);
        void Refresh(ILevelHudHost host, RunSession s, in SimState st);
        /// <summary>The tower gauge got another width: markers place again.</summary>
        void GaugeResized();
        /// <summary>Extras on the intro card (<paramref name="intro"/>).</summary>
        void BuildIntro(RectTransform intro, RunSession s);
        /// <summary>Extras on the level-clear card: a badge level with the title at <paramref name="top"/> (reference px from the panel top), <paramref name="size"/> big.</summary>
        void BuildResult(Transform panel, RunSession s, float top, float size);
        /// <summary>A badge left of the reason line of the game-over pop-up (the line then narrows). False when none was drawn.</summary>
        bool FailBadge(Transform panel, RunSession s, float y, float reasonH);
        /// <summary>The label inside the progress bar of the game-over pop-up, or null.</summary>
        string FailProgressLabel(RunSession s, int floors, int target);
    }

    /// <summary>No-op defaults of <see cref="ILevelHud"/>.</summary>
    public abstract class LevelHudBase : ILevelHud
    {
        public abstract bool Applies(RunSession s);
        public virtual TrendIcons Trend { get { return null; } }
        public virtual void Build(ILevelHudHost host, RunSession s) { }
        public virtual void Refresh(ILevelHudHost host, RunSession s, in SimState st) { }
        public virtual void GaugeResized() { }
        public virtual void BuildIntro(RectTransform intro, RunSession s) { }
        public virtual void BuildResult(Transform panel, RunSession s, float top, float size) { }
        public virtual bool FailBadge(Transform panel, RunSession s, float y, float reasonH) { return false; }
        public virtual string FailProgressLabel(RunSession s, int floors, int target) { return null; }

        /// <summary>Seconds left, rounded up, clamped into 0..max (cue texts are indexed by it).</summary>
        protected static int WholeSecondsLeft(int ticks, int max) { return Mathf.Clamp((ticks + SimConfig.TicksPerSecond - 1) / SimConfig.TicksPerSecond, 0, max); }
    }

    /// <summary>The registry: which level HUDs exist and which of them belong to a run.</summary>
    public static class LevelHuds
    {
        static readonly ILevelHud[] None = new ILevelHud[0];

        /// <summary>One entry per special type (order = order of Build and Refresh). Add the class of a new type here.</summary>
        public static readonly Func<ILevelHud>[] Factories =
        {
            () => new SpeedrunHud(), () => new RivalHud(), () => new SprintRestHud(), () => new KeepMovingHud(), () => new SkyHoopsHud(),
        };

        /// <summary>Fresh HUD instances of the level types that apply to the run (empty for none).</summary>
        public static ILevelHud[] For(RunSession s)
        {
            ILevelHud[] list = null;
            int n = 0;
            for (int i = 0; i < Factories.Length; i++)
            {
                ILevelHud h = Factories[i]();
                if (!h.Applies(s)) continue;
                if (list == null) list = new ILevelHud[Factories.Length];
                list[n++] = h;
            }
            if (n == 0) return None;
            var result = new ILevelHud[n];
            Array.Copy(list, result, n);
            return result;
        }
    }

    /// <summary>Speed-run goal: the chip shows the clock against the limit ("12 / 60 s").</summary>
    public sealed class SpeedrunHud : LevelHudBase
    {
        int lastSec = -1;
        public override bool Applies(RunSession s) { return s.Spec.Goal.Type == GoalType.Speedrun; }
        public override void Refresh(ILevelHudHost host, RunSession s, in SimState st)
        {
            int sec = st.Tick / 60;
            if (sec != lastSec) { lastSec = sec; host.SetLine(sec + " / " + s.Spec.Goal.TimeSec + " s"); }
        }
    }

    /// <summary>
    /// Rival Race: a marker rides the tower gauge at the ghost's row (painted pin, a square placeholder when the art is missing), the chip says "Rival: 12 rows ahead" / "You lead by 3 rows" /
    /// "Neck and neck" with an arrow badge (CUX-6: never colour or position alone), the intro and the level-clear card show the race flags and the trophy, and a lost race adds a grey flag to the pop-up.
    /// </summary>
    public sealed class RivalHud : LevelHudBase
    {
        static readonly TrendIcons Icons = new TrendIcons { Even = "icon_rival_marker", Up = "icon_rival_ahead", Down = "icon_rival_behind" };
        string[] texts;
        int offset, lastAhead = int.MinValue;
        GaugeMarker marker;

        public override bool Applies(RunSession s) { return !s.IsEndless && s.Spec.Goal.Type == GoalType.RivalRace && s.Sim.Level.GhostRowAtTick != null; }
        public override TrendIcons Trend { get { return texts != null ? Icons : null; } }

        public override void Build(ILevelHudHost host, RunSession s)
        {
            int target = Mathf.Max(1, s.Spec.TargetRow());
            offset = target;
            texts = new string[2 * target + 1];
            for (int i = 0; i < texts.Length; i++) texts[i] = RivalRace.MarkerText(i - target);
            RectTransform track = host.GaugeTrack;
            if (track == null) return;
            // Painted round badge (owner Final Change 6, batch 7: icon_rival_marker, an orange pin with a face: another shape and colour than the gold hero dot); the square placeholder stays when the art is missing.
            Sprite markerArt = ToyKit.Get("icon_rival_marker");
            Image g = UiKit.AddImage(track, RunHud.RivalMarkerName, markerArt != null ? markerArt : Theme.RoundSprite, markerArt != null ? Color.white : new Color(0.62f, 0.82f, 1f, 0.95f));
            if (markerArt != null) g.preserveAspect = true;
            else { g.type = Image.Type.Sliced; g.pixelsPerUnitMultiplier = 12f; }   // nearly square corners: a square next to the round hero marker
            g.raycastTarget = false;
            g.rectTransform.sizeDelta = markerArt != null ? new Vector2(RunHud.RivalMarkerSize, RunHud.RivalMarkerSize) : new Vector2(34f, 34f);
            g.gameObject.AddComponent<A11yLabel>().Text = "Rival: the ghost hero on the tower gauge";
            marker = new GaugeMarker(g, track, host.Mirror);
        }

        public override void Refresh(ILevelHudHost host, RunSession s, in SimState st)
        {
            if (texts == null) return;
            int ahead = s.RivalRowsAhead;
            if (ahead != lastAhead)
            {
                lastAhead = ahead;
                host.SetLine(texts[Mathf.Clamp(ahead + offset, 0, texts.Length - 1)]);
                host.SetTrend(ahead);
            }
            if (marker != null)
            {
                int gr = RivalRace.GhostRow(s.Sim, in st);
                marker.Set(gr, gr / (float)Mathf.Max(1, s.Spec.TargetRow()));
            }
        }

        public override void GaugeResized() { if (marker != null) marker.Invalidate(); }

        public override void BuildIntro(RectTransform intro, RunSession s)
        {
            // Race start (owner Final Change 6, batch 7): the crossed race flags in the top right corner of the intro panel; the rule text under the goal says it in words.
            Sprite startArt = ToyKit.Get("icon_rival_start");
            if (startArt == null) return;
            Image start = UiKit.AddImage(intro, RunHud.RivalStartIconName, startArt, Color.white);
            start.preserveAspect = true;
            start.raycastTarget = false;
            RectTransform srt = start.rectTransform;
            srt.anchorMin = srt.anchorMax = new Vector2(1f, 1f);
            srt.pivot = new Vector2(1f, 1f);
            srt.anchoredPosition = new Vector2(-18f, -18f);
            srt.sizeDelta = new Vector2(96f, 96f);
        }

        public override void BuildResult(Transform panel, RunSession s, float top, float size)
        {
            // Rival Race cleared (owner Final Change 6, batch 7): the trophy badge in the top left corner, level with the title ("Level clear!" says it in words; the close X is top right).
            Sprite art = ToyKit.Get("icon_rival_won");
            if (art == null) return;
            Image won = UiKit.AddImage(panel, RunHud.RivalResultIconName, art, Color.white);
            won.preserveAspect = true;
            won.raycastTarget = false;
            RectTransform wrt = won.rectTransform;
            wrt.anchorMin = wrt.anchorMax = new Vector2(0f, 1f);
            wrt.pivot = new Vector2(0f, 1f);
            wrt.anchoredPosition = new Vector2(28f, -top);
            wrt.sizeDelta = new Vector2(size, size);
        }

        public override bool FailBadge(Transform panel, RunSession s, float y, float reasonH)
        {
            // the grey race flag beside the reason after a lost race (round badge, centred on the reason line, left of it)
            if (!s.RivalWon) return false;
            Sprite badge = ToyKit.Get("icon_rival_lost");
            if (badge == null) return false;
            const float size = RunHud.RivalResultIconSize;
            float top = y + (reasonH - size) * 0.5f;
            Image img = UiKit.AddImage(panel, RunHud.RivalResultIconName, badge, Color.white);
            img.preserveAspect = true;
            img.raycastTarget = false;
            UiKit.Place(img.rectTransform, new Vector2(0.5f, 1f), new Vector2(-330f, -top), new Vector2(size, size));
            img.rectTransform.pivot = new Vector2(0.5f, 1f);
            return true;
        }

        public override string FailProgressLabel(RunSession s, int floors, int target)
        {
            return s.RivalWon ? "Your climb: " + floors + " of " + target : null;
        }
    }

    /// <summary>
    /// Sprint and Rest: "Shelter at floor F" over "Line +P%" (two deliberate lines, Final Bugs 2 #5), the "REST n" cue replaces them while the hero rests in a shelter.
    /// Cached strings only (CUX-1); the chip has an own text for every state the level can reach.
    /// </summary>
    public sealed class SprintRestHud : LevelHudBase
    {
        string[] texts;
        int lastCue = -2, lastChip = -1;

        public override bool Applies(RunSession s) { return !s.IsEndless && s.Sim.SprintRest; }

        public override void Build(ILevelHudHost host, RunSession s)
        {
            SimConfig cfg = s.Cfg;
            int shelters = 0;
            while (SprintRestRules.IsShelterRow(cfg, (shelters + 1) * cfg.ShelterRows, s.Sim.LevelRows)) shelters++;
            texts = new string[shelters + 1];
            for (int n = 0; n <= shelters; n++)
            {
                string line = "Line +" + (n * cfg.ShelterSpeedPercent) + "%";
                texts[n] = n < shelters ? "Shelter at floor " + ((n + 1) * cfg.ShelterRows) + "\n" + line : "No more shelters\n" + line;
            }
        }

        public override void Refresh(ILevelHudHost host, RunSession s, in SimState st)
        {
            int rest = s.Sim.ShelterRestTicksLeft(in st);
            int cue = rest > 0 ? Mathf.Clamp((rest + SimConfig.TicksPerSecond - 1) / SimConfig.TicksPerSecond, 0, 3) : -1;   // -1 none, otherwise the index into the cue texts
            if (cue != lastCue)
            {
                lastCue = cue;
                host.SetCue(cue >= 0 ? RunHud.RestCueTexts[cue] : null);
            }
            int chip = st.ShelterCount;
            if (texts != null && chip != lastChip)
            {
                lastChip = chip;
                host.SetLine(texts[Mathf.Clamp(chip, 0, texts.Length - 1)]);
            }
        }
    }

    /// <summary>Keep Moving: the chip names the rule all along, "MOVE!" (with the seconds left) replaces it for the last 2 seconds on a platform, with a sound (CUX-6: a cue is never only visual or only audible).</summary>
    public sealed class KeepMovingHud : LevelHudBase
    {
        int lastSecs = -1;

        public override bool Applies(RunSession s) { return !s.IsEndless && s.Sim.KeepMoving; }

        public override void Build(ILevelHudHost host, RunSession s) { host.SetInitialLine(RunHud.KeepMovingChipText); }

        public override void Refresh(ILevelHudHost host, RunSession s, in SimState st)
        {
            bool warn = s.Sim.KeepMovingWarning(in st);
            int secs = warn ? WholeSecondsLeft(s.Sim.KeepMovingTicksLeft(in st), RunHud.KeepMovingCueTexts.Length - 1) : -1;
            if (secs == lastSecs) return;
            bool starts = lastSecs < 0 && secs >= 0;
            lastSecs = secs;
            host.SetCue(warn ? RunHud.KeepMovingCueTexts[secs] : null);
            if (starts) AudioManager.Play(Sfx.SpeedUp);
        }
    }

    /// <summary>Sky Hoops: the chip counts "Rings 3 / 8" up to the 8 needed (the level holds 10).</summary>
    public sealed class SkyHoopsHud : LevelHudBase
    {
        string[] texts;
        int lastMade = -1;

        public override bool Applies(RunSession s) { return !s.IsEndless && s.Spec.Goal.Type == GoalType.SkyHoops; }

        public override void Build(ILevelHudHost host, RunSession s)
        {
            int need = RingRules.Needed(s.Spec);
            texts = new string[need + 1];
            for (int i = 0; i <= need; i++) texts[i] = "Rings " + i + " / " + need;
        }

        public override void Refresh(ILevelHudHost host, RunSession s, in SimState st)
        {
            int made = RingRules.Made(s.Spec, st.Rings);
            if (made == lastMade) return;
            lastMade = made;
            host.SetLine(texts[Mathf.Clamp(made, 0, texts.Length - 1)]);
        }
    }
}
