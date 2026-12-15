using UnityEngine;
using UnityEngine.UI;

namespace FluffyClimbers.Gameplay
{
    /// <summary>
    /// The row of currency pills at the top of a menu screen, built the same way everywhere: a horizontal row to the right of the round back button (190 px in) running to 16 px from the
    /// right edge, <c>top</c> px below the screen top and <c>height</c> tall; each pill fills an equal share. GENERIC shape (a game with other currencies passes other pills through
    /// <see cref="AddRow"/> and <c>ToyKit.WalletPillFlex</c>); this class fixes WHICH pills Fluffy Climbers shows: coins, gems and (optionally) stars, in that order, with their tints.
    /// Hooks: the art catalogue (icons), top, height, whether stars are shown. The texts are returned so the screen can refresh them.
    /// </summary>
    public sealed class WalletBar
    {
        /// <summary>Left edge of the row (clear of the back button, 150 px at 20) and right margin, reference px.</summary>
        public const float Left = 190f, Right = 16f;

        public static readonly Color CoinInk = Color.white;
        public static readonly Color GemInk = new Color(0.75f, 0.92f, 1f);
        public static readonly Color StarInk = new Color(1f, 0.92f, 0.5f);

        public RectTransform Row;
        public Text Coins, Gems, Stars;

        /// <summary>An empty pill row: top-anchored band <paramref name="top"/> px down and <paramref name="height"/> tall with equal-share children and 10 px spacing.</summary>
        public static RectTransform AddRow(Transform parent, string name, float top, float height)
        {
            RectTransform row = UiKit.Rect(parent, name);
            row.pivot = new Vector2(0.5f, 1f);   // the pivot first: the offsets below are then measured from the top edge (setting it afterwards shifts the row by half its height)
            UiKit.Anchors(row, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(Left, -(top + height)), new Vector2(-Right, -top));
            var hl = row.gameObject.AddComponent<HorizontalLayoutGroup>();
            hl.spacing = 10f;
            hl.childControlWidth = hl.childControlHeight = true;
            hl.childForceExpandWidth = hl.childForceExpandHeight = true;
            return row;
        }

        /// <summary>The wallet row with the coin and gem pills, plus the star pill when <paramref name="stars"/> is true. Pills are named CoinsPill, GemsPill and StarsPill.</summary>
        public static WalletBar Build(Transform parent, string name, ArtCatalog art, float top, float height, bool stars)
        {
            var bar = new WalletBar();
            bar.Row = AddRow(parent, name, top, height);
            bar.Coins = ToyKit.WalletPillFlex(bar.Row, "CoinsPill", art != null ? art.CoinIcon : null, CoinInk, height);
            bar.Gems = ToyKit.WalletPillFlex(bar.Row, "GemsPill", art != null ? art.GemIcon : null, GemInk, height);
            if (stars) bar.Stars = ToyKit.WalletPillFlex(bar.Row, "StarsPill", art != null ? art.StarFilled : null, StarInk, height);
            return bar;
        }
    }
}
