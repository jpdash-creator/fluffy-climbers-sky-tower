using UnityEngine;
using UnityEngine.UI;

namespace FluffyClimbers.Gameplay
{
    /// <summary>
    /// A marker that rides a horizontal progress gauge (the hero, a rival, a pace ghost). Generic: the caller builds and styles the marker Image (shape, art, colour, rotation, accessibility
    /// label) and the marker owns only the placement: it sits at the start edge for 0 and the far edge for 1 (flipped when the HUD is mirrored for the left-handed layout), always
    /// <see cref="Edge"/> px inside the track, using the track's real width once it is laid out. <see cref="Set"/> skips the work while a caller-given change key (a floor, a time bucket)
    /// is unchanged; <see cref="Invalidate"/> forces the next call to place again (the track got another width). No allocation after construction (CUX-1).
    /// </summary>
    public sealed class GaugeMarker
    {
        /// <summary>Distance of the marker centre from either end of the track (reference px).</summary>
        public const float Edge = 30f;
        /// <summary>Width assumed until the track has been laid out.</summary>
        public const float DefaultWidth = 400f;

        readonly RectTransform track, rt;
        readonly bool mirror;
        float width = DefaultWidth;
        int lastKey = int.MinValue;

        public RectTransform Rect { get { return rt; } }

        /// <summary>Wraps a marker image that is already a child of <paramref name="track"/>: anchors it at the track's start edge, centre pivot, and puts it at fraction 0.</summary>
        public GaugeMarker(Image marker, RectTransform track, bool mirror)
        {
            this.track = track;
            this.mirror = mirror;
            rt = marker.rectTransform;
            rt.anchorMin = rt.anchorMax = new Vector2(0f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = new Vector2(mirror ? DefaultWidth - Edge : Edge, 0f);
        }

        /// <summary>Places the marker at <paramref name="fraction"/> (0..1 of the track).</summary>
        public void Place(float fraction)
        {
            if (track != null && track.rect.width > 2f * Edge) width = track.rect.width;   // the real width once laid out
            float f = Mathf.Clamp01(fraction);
            rt.anchoredPosition = new Vector2(Edge + (mirror ? 1f - f : f) * (width - 2f * Edge), 0f);
        }

        /// <summary>Places the marker only when <paramref name="key"/> differs from the last placed key.</summary>
        public void Set(int key, float fraction)
        {
            if (key == lastKey) return;
            lastKey = key;
            Place(fraction);
        }

        /// <summary>The next <see cref="Set"/> places again, whatever its key.</summary>
        public void Invalidate() { lastKey = int.MinValue; }
    }
}
