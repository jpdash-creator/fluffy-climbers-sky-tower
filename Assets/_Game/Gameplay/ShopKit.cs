using System;
using UnityEngine;
using UnityEngine.UI;

namespace FluffyClimbers.Gameplay
{
    /// <summary>
    /// Generic building blocks of a shop screen (UI-6): the round (i) info button, the framed content chip plate and the dark price strip along the bottom of a card.
    /// Nothing here knows a product, a currency or a screen. Hooks: the colours (parameters with the shop defaults), the tap action, the strip name and height, the chip inset.
    /// Every (i) plays the tap sound (DEC-4). Menu screens only: no per-frame code. Can move to a core assembly with UiKit, ToyKit, Theme and AudioManager.
    /// </summary>
    public static class ShopKit
    {
        /// <summary>The brown of a card's price strip (the gold power-up, pack and hero cards).</summary>
        public static readonly Color StripBrown = new Color(0.66f, 0.36f, 0.08f, 1f);
        /// <summary>The brown frame of a content chip or a worth pill.</summary>
        public static readonly Color ChipFrame = new Color(0.42f, 0.24f, 0.10f, 1f);
        /// <summary>The cream plate of a content chip.</summary>
        public static readonly Color ChipFill = new Color(0.99f, 0.95f, 0.84f, 1f);

        /// <summary>
        /// The (i) button: a transparent touch target (<see cref="UiKit.MinTouchPx"/> square, tap sound, accessibility label) with a circled i drawn on it.
        /// <paramref name="anchor"/> and <paramref name="pivot"/> place the target; <paramref name="pos"/> is its offset from the anchor. Centred look: 64 px ring in the middle of the target, 32 px i
        /// (cards of the bundles, chests, plans). Corner look (<paramref name="corner"/>): 50 px ring 34 px in from the top-left corner, 28 px i (the shop's power-up and hero cards).
        /// </summary>
        public static Button InfoButton(Transform parent, string name, Vector2 anchor, Vector2 pivot, Vector2 pos, string a11y, Color ink, Action onTap, bool corner = false)
        {
            Image hit = UiKit.AddImage(parent, name, null, new Color(0f, 0f, 0f, 0f));
            hit.raycastTarget = true;
            UiKit.Anchor(hit.rectTransform, anchor, pivot, pos, new Vector2(UiKit.MinTouchPx, UiKit.MinTouchPx));
            var b = hit.gameObject.AddComponent<Button>();
            b.transition = Selectable.Transition.None;
            b.onClick.AddListener(() => { AudioManager.Play(Sfx.Tap); if (onTap != null) onTap(); });
            hit.gameObject.AddComponent<A11yLabel>().Text = a11y;
            Image ring = UiKit.AddImage(hit.transform, "Ring", Glyphs.Ring, ink);
            ring.raycastTarget = false;
            if (corner) UiKit.Anchor(ring.rectTransform, new Vector2(0f, 1f), new Vector2(0.5f, 0.5f), new Vector2(34f, -34f), new Vector2(50f, 50f));
            else UiKit.Place(ring.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(64f, 64f));
            Text i = UiKit.AddText(ring.transform, "I", "i", corner ? 28 : 32, ink, TextAnchor.MiddleCenter, true);
            i.raycastTarget = false;
            UiText.Plain(i);
            UiKit.Stretch((RectTransform)i.transform);
            return b;
        }

        /// <summary>
        /// The framed plate of a chip, row or pill: a sliced frame child "Frame" (<paramref name="frame"/>, default the chip brown) stretched over <paramref name="root"/> and a sliced child "Fill"
        /// (<paramref name="fill"/>, default the chip cream) inset by <paramref name="inset"/> px. Returns the fill so the caller can recolour it.
        /// </summary>
        public static Image FramedPlate(RectTransform root, float inset, Color? frame = null, Color? fill = null)
        {
            Image f = ToyKit.Sliced(root, "Frame", Theme.RoundSprite, 22f);
            f.color = frame ?? ChipFrame;
            UiKit.Stretch(f.rectTransform);
            Image p = ToyKit.Sliced(root, "Fill", Theme.RoundSprite, 18f);
            p.color = fill ?? ChipFill;
            UiKit.Anchors(p.rectTransform, Vector2.zero, Vector2.one, new Vector2(inset, inset), new Vector2(-inset, -inset));
            return p;
        }

        /// <summary>
        /// The dark price strip along the bottom of a card (9 px in from the sides and the bottom), <paramref name="height"/> tall, holding the price buttons.
        /// <paramref name="name"/> is the GameObject name ("Fill" on the shop cards, "Strip" on the hero cards), <paramref name="color"/> defaults to <see cref="StripBrown"/>.
        /// </summary>
        public static Image PriceStrip(Transform card, string name, float height, Color? color = null)
        {
            Image strip = ToyKit.Sliced(card, name, Theme.RoundSprite, 26f);
            strip.color = color ?? StripBrown;
            strip.rectTransform.anchorMin = new Vector2(0f, 0f);
            strip.rectTransform.anchorMax = new Vector2(1f, 0f);
            strip.rectTransform.pivot = new Vector2(0.5f, 0f);
            strip.rectTransform.offsetMin = new Vector2(9f, 9f);
            strip.rectTransform.offsetMax = new Vector2(-9f, 9f + height);
            return strip;
        }
    }
}
