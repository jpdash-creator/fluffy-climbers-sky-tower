using System;
using UnityEngine;
using UnityEngine.UI;

namespace FluffyClimbers.Gameplay
{
    /// <summary>
    /// GENERIC (reusable in another game): calls the owner supplies a callback to when a RectTransform changes size (another aspect, a notch, a rotation).
    /// Only the rectangle is read in OnRectTransformDimensionsChange: no per-frame work, no allocation. Hook: <see cref="OnSize"/> (width, height in canvas units).
    /// </summary>
    public sealed class ResizeWatcher : MonoBehaviour
    {
        public Action<float, float> OnSize;

        void OnRectTransformDimensionsChange()
        {
            if (OnSize == null || !isActiveAndEnabled) return;
            var rt = (RectTransform)transform;
            if (rt.rect.width > 1f && rt.rect.height > 1f) OnSize(rt.rect.width, rt.rect.height);
        }
    }

    /// <summary>
    /// GENERIC small helpers of code-built uGUI: size watcher, immediate child clearing, cover-fit backgrounds. Hooks: the callbacks and sprites passed in.
    /// </summary>
    public static partial class UiKit
    {
        /// <summary>Adds a <see cref="ResizeWatcher"/> to <paramref name="rt"/> that calls <paramref name="onSize"/> when the rectangle changes. Returns the watcher.</summary>
        public static ResizeWatcher WatchSize(RectTransform rt, Action<float, float> onSize)
        {
            var w = rt.gameObject.AddComponent<ResizeWatcher>();
            w.OnSize = onSize;
            return w;
        }

        /// <summary>
        /// Removes every child at once: each is deactivated first (Destroy alone leaves it alive until the end of the frame, so old and new would overlap for a frame)
        /// and destroyed (immediately outside play mode).
        /// </summary>
        public static void ClearNow(Transform parent)
        {
            for (int i = parent.childCount - 1; i >= 0; i--)
            {
                Transform c = parent.GetChild(i);
                c.gameObject.SetActive(false);
                if (Application.isPlaying) UnityEngine.Object.Destroy(c.gameObject);
                else UnityEngine.Object.DestroyImmediate(c.gameObject);
            }
        }

        /// <summary>Makes a full-parent image cover-fit: it fills any aspect by scaling uniformly (cropped, never stretched). No-op without a sprite.</summary>
        public static Image CoverFit(Image img, Sprite sprite)
        {
            if (sprite == null) return img;
            var fit = img.gameObject.AddComponent<AspectRatioFitter>();
            fit.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
            fit.aspectRatio = sprite.rect.width / sprite.rect.height;
            return img;
        }

        /// <summary>A full-screen cover-fit background: the first sibling of <paramref name="root"/>, the fallback colour when the sprite is missing (CUX-10).</summary>
        public static Image AddCoverBackground(RectTransform root, string name, Sprite sprite, Color fallback)
        {
            Image bg = AddImage(root, name, sprite, sprite != null ? Color.white : fallback);
            bg.preserveAspect = false;
            Stretch(bg.rectTransform);
            bg.transform.SetAsFirstSibling();
            bg.raycastTarget = false;
            return CoverFit(bg, sprite);
        }
    }
}
