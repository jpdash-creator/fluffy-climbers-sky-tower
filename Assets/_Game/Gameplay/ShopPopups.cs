using System;
using FluffyClimbers.Economy;
using UnityEngine;
using UnityEngine.UI;

namespace FluffyClimbers.Gameplay
{
    /// <summary>
    /// The "you got a hero card" reveal pop-up (UI-8) used after a bundle, a timer offer and a hero card purchase: the hero portrait, "You got: name (rarity)" with the rarity word in its colour,
    /// then ONE extra block the caller draws (hook <c>drawExtra</c>: the worth pill and content chips of a bundle, the "Paid ..." line of a hero card) and an OK button. The panel is as tall as
    /// the content needs, at least <c>minPanelH</c>. The frame is built by <see cref="PopupFrame"/> only, so a shared pop-up shell can replace it in one place.
    /// Text measures, rarity colours and the portrait come from BundlesScreen, BundleCards and MomoDoll (move with them into the core assembly).
    /// </summary>
    public static class CardRevealPopup
    {
        const float DollH = 480f, DollTop = 190f, Gap = 12f, PanelW = 860f, TextW = 780f;

        /// <summary>
        /// Shows the reveal in <paramref name="overlay"/> and returns its panel (named <paramref name="panelName"/>). <paramref name="extraH"/> is the height the extra block needs;
        /// <paramref name="drawExtra"/>(panel, y) draws it with its top at y (from the panel top). <paramref name="onClose"/> runs on OK and on the X.
        /// </summary>
        public static RectTransform Show(RectTransform overlay, ArtCatalog art, CharacterSpec hero, Action onClose, string panelName, float minPanelH, float extraH, Action<RectTransform, float> drawExtra)
        {
            string rarity = BundleCards.RarityName(hero.Rarity);
            string plain = "You got: " + hero.Name + " (" + rarity + ")";
            float nameY = DollTop + DollH + Gap, nameH = BundlesScreen.TextHeight(plain, 50f, TextW);
            float extraY = nameY + nameH + Gap;
            float buttonReserve = 50f + Mathf.Max(170f, UiKit.MinTouchRef) + Gap;   // the OK button: 50 px up from the bottom, at most 170 px tall (or the 48 dp minimum)
            float panelH = Mathf.Max(minPanelH, extraY + extraH + buttonReserve);
            RectTransform panel = PopupFrame.Build(overlay, "You got!", art, new Vector2(PanelW, panelH), onClose);
            panel.name = panelName;

            CharacterDef who = CharacterCatalog.Get(hero.Id);
            if (who != null)
            {
                RectTransform doll = MomoDoll.Build(panel, "Hero", DollH, who, art);
                UiKit.TopCentre(doll, DollTop, doll.sizeDelta.x, DollH);
            }
            string rich = "You got: " + hero.Name + " (<color=#" + ColorUtility.ToHtmlStringRGB(BundlesScreen.RarityInk(hero.Rarity)) + ">" + rarity + "</color>)";
            Text nm = UiKit.AddText(panel, "CardName", rich, 50, UiKit.PanelInk, TextAnchor.MiddleCenter, true);
            UiKit.OnPanel(nm);
            nm.fontStyle = FontStyle.Bold;
            nm.horizontalOverflow = HorizontalWrapMode.Wrap;
            UiKit.TopCentre((RectTransform)nm.transform, nameY, TextW, nameH);

            if (drawExtra != null) drawExtra(panel, extraY);
            ToyKit.PopupAction(panel, "OK", ToyKit.Button(1), Color.white, 50f, onClose);
            return panel;
        }
    }

    /// <summary>
    /// The one place a shop pop-up frame is built (UI-2 hook): today <see cref="UiKit.BuildPopupFrame"/> (title, size, X button that runs the close action). A shared pop-up shell replaces
    /// the body of <see cref="Build"/> and every shop pop-up follows.
    /// </summary>
    public static class PopupFrame
    {
        public static RectTransform Build(RectTransform overlay, string title, ArtCatalog art, Vector2 size, Action onClose)
        {
            return UiKit.BuildPopupFrame(overlay, title, art, size, onClose);
        }
    }

    /// <summary>
    /// The "what is inside and what are the odds" info pop-up (UI-8), opened by the (i) of a bundle or a chest: title, a block of content chips, the hero line (icon and sentence), the chance per
    /// rarity in columns, the "Worth ..." pill and one italic closing line (a joke or a footer), then OK. Content-sized, at least <see cref="Spec.MinPanelH"/>; the middle scrolls when the screen is
    /// too short. Hooks (<see cref="Spec"/>): <c>DrawChips</c> draws the chip block, <c>HeroText</c> and <c>Chances</c> (null = no hero line, no chances), <c>WorthLine</c>, <c>Footer</c>,
    /// the two gap sizes. The frame comes from <see cref="PopupFrame"/>.
    /// </summary>
    public static class OddsInfoPopup
    {
        /// <summary>One chance column: the child name suffix, the label (rarity word, newline, percent) and its colour.</summary>
        public struct Row
        {
            public string Name, Label;
            public Color Ink;
        }

        /// <summary>What the pop-up shows (all measured heights come from the texts).</summary>
        public sealed class Spec
        {
            public string Title, PanelName;
            /// <summary>Top of the chip block and its height; <see cref="DrawChips"/>(panel, top) draws it.</summary>
            public float ChipsY, ChipsH;
            public Action<RectTransform, float> DrawChips;
            /// <summary>The sentence of the hero line; null or empty = no hero line and no chance columns.</summary>
            public string HeroText;
            public Row[] Chances;
            /// <summary>A text as long as the longest column label, to measure the column height ("Uncommon\n40%").</summary>
            public string ChanceMeasure;
            public string WorthLine;
            /// <summary>The italic closing line (null or empty = none) and the name of its text object.</summary>
            public string Footer, FooterName;
            public float MinPanelH = 1100f;
            /// <summary>Space between the blocks, and the smaller one used when the panel would not fit the screen (equal = never tightened).</summary>
            public float Gap = 12f, TightGap = 12f;
            public string A11y;
            public Action OnDone;
        }

        const float PanelW = 860f, W = 780f, ColW = 250f, ColGap = 15f;

        /// <summary>Builds the pop-up in <paramref name="overlay"/>; returns its panel.</summary>
        public static RectTransform Show(RectTransform overlay, ArtCatalog art, Spec s)
        {
            bool hero = !string.IsNullOrEmpty(s.HeroText);
            bool foot = !string.IsNullOrEmpty(s.Footer);
            float heroH0 = hero ? Mathf.Max(80f, BundlesScreen.TextHeight(s.HeroText, 40f, W - 100f)) : 0f;
            float chanceH = hero ? BundlesScreen.TextHeight(s.ChanceMeasure, 40f, ColW) : 0f;
            float worthH = BundlesScreen.WorthPillH();
            float footH = foot ? BundlesScreen.TextHeight(s.Footer, 40f, W) : 0f;
            // spacing: the normal gap, the tight one when the card would be taller than this screen (3:4 with a notch at 130 percent text); touch targets and text keep their size
            Func<float, float> panelHFor = g =>
            {
                float hY = s.ChipsY + s.ChipsH + g * 2f;
                float cY = hY + heroH0 + (hero ? g : 0f);
                float wY = cY + chanceH + (hero ? g : 0f);
                float fY = wY + worthH + g;
                return Mathf.Max(s.MinPanelH, (foot ? fY + footH : wY + worthH) + 50f + Mathf.Max(170f, UiKit.MinTouchRef) + g);
            };
            float availH = overlay != null && overlay.rect.height > 100f ? overlay.rect.height : 100000f;
            float gap = panelHFor(s.Gap) > availH - 8f ? s.TightGap : s.Gap;
            float heroY = s.ChipsY + s.ChipsH + gap * 2f;
            float chanceY = heroY + heroH0 + (hero ? gap : 0f);
            float worthY = chanceY + chanceH + (hero ? gap : 0f);
            float footY = worthY + worthH + gap;
            float buttonReserve = 50f + Mathf.Max(170f, UiKit.MinTouchRef) + gap;
            float panelH = Mathf.Max(s.MinPanelH, (foot ? footY + footH : worthY + worthH) + buttonReserve);
            RectTransform panel = PopupFrame.Build(overlay, s.Title, art, new Vector2(PanelW, panelH), s.OnDone);
            panel.name = s.PanelName;
            int middleStart = panel.childCount;   // everything added from here to the OK button scrolls when the screen is too short

            if (s.DrawChips != null) s.DrawChips(panel, s.ChipsY);

            if (hero)
            {
                RectTransform line = UiKit.Rect(panel, "HeroLine");
                UiKit.TopCentre(line, heroY, W, heroH0);
                BundlesScreen.AddHeroCardIcon(line, new Vector2(0f, 0.5f), new Vector2(4f, 0f), 72f);
                Text ht = UiKit.AddText(line, "HeroText", s.HeroText, 40, UiKit.PanelInk, TextAnchor.MiddleLeft);
                UiKit.OnPanel(ht);
                ht.horizontalOverflow = HorizontalWrapMode.Wrap;
                UiText.Shrink(ht);
                UiKit.Anchors((RectTransform)ht.transform, Vector2.zero, Vector2.one, new Vector2(92f, 0f), Vector2.zero);

                float x0 = (PanelW - (3f * ColW + 2f * ColGap)) * 0.5f;
                for (int i = 0; i < s.Chances.Length; i++)
                {
                    Row r = s.Chances[i];
                    Text ct = UiKit.AddText(panel, "Chance_" + r.Name, r.Label, 40, r.Ink, TextAnchor.MiddleCenter, true);
                    UiKit.OnPanel(ct);
                    ct.color = r.Ink;
                    ct.fontStyle = FontStyle.Bold;
                    ct.horizontalOverflow = HorizontalWrapMode.Wrap;
                    UiText.Shrink(ct);
                    UiKit.Anchor((RectTransform)ct.transform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(x0 + i * (ColW + ColGap), -chanceY), new Vector2(ColW, chanceH));
                }
            }

            BundlesScreen.AddWorthPill(panel, s.WorthLine, new Vector2(0.5f, 1f), new Vector2(0f, -worthY), W);   // star + "Worth x2.1 for 340 gems"
            if (foot)
            {
                Text ft = UiKit.AddText(panel, s.FooterName, s.Footer, 40, UiKit.PanelInk, TextAnchor.MiddleCenter);
                UiKit.OnPanel(ft);
                ft.fontStyle = FontStyle.Italic;
                ft.horizontalOverflow = HorizontalWrapMode.Wrap;
                UiText.Shrink(ft);   // shrinks (never below 16 sp) rather than leaving its measured box
                UiKit.TopCentre((RectTransform)ft.transform, footY, W, footH);
            }
            if (!string.IsNullOrEmpty(s.A11y)) panel.gameObject.AddComponent<A11yLabel>().Text = s.A11y;
            ToyKit.ScrollPopupMiddle(overlay, panel, middleStart, s.ChipsY - 6f, buttonReserve);
            ToyKit.PopupAction(panel, "OK", ToyKit.Button(1), Color.white, 50f, s.OnDone);
            return panel;
        }
    }
}
