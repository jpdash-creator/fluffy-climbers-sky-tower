using FluffyClimbers.Simulation;
using UnityEngine;

namespace FluffyClimbers.Gameplay
{
    /// <summary>Which family of pictures a pickup (or its collect effect) is drawn with; the view resolves it against the region's art catalog.</summary>
    public enum PickupPicture : byte { Star, Gem, Sparkle }

    /// <summary>
    /// GENERIC view-engine piece: everything the view needs to know about how ONE kind of collectable looks and sounds, in one value: drawn size, picture family and index, tint,
    /// the collect sound and the collect effect (size, tint, life, rise, picture, drawn behind the hero or in front). The view never switches on the pickup kind itself, it reads
    /// this record (built once per pickup at level build, so nothing is computed per frame). Hook: <see cref="PickupStyles.Of"/> is the game's table, one case per kind; another game
    /// replaces only that table.
    /// </summary>
    public struct PickupStyle
    {
        /// <summary>Drawn size in world units (the simulation radius is only the collection zone).</summary>
        public float Diameter;
        /// <summary>The drawn picture family and, for gems, the size index into the art's gem list.</summary>
        public PickupPicture Picture;
        public int PictureIndex;
        /// <summary>Tint of the drawn sprite; ignored when <see cref="HasTint"/> is false (the picture keeps its own colours).</summary>
        public bool HasTint;
        public Color Tint;
        /// <summary>Sound played when the pickup is taken.</summary>
        public Sfx Sound;
        // The collect effect (a pooled pop drawn where the pickup was).
        public PickupPicture FxPicture;
        public int FxPictureIndex;
        public float FxSize, FxLife, FxRise;
        public Color FxTint;
        /// <summary>True: the effect is drawn behind the hero and grows little (a collected star never hides the hero); false: drawn over it.</summary>
        public bool FxBehindHero;
        /// <summary>True: the effect only plays when the pickup has no painted art of its own (the painted Sky Hoops ring plays its own burst frames).</summary>
        public bool FxOnlyWithoutPaintedArt;
    }

    /// <summary>The pickup style table of this game (owner refactor RUN-9): one case per <see cref="PickupKind"/>. Pure, no allocation.</summary>
    public static class PickupStyles
    {
        /// <summary>Diameter of the drawn Sky Hoops ring (Final Change 6): about the size of its 1.1 u collection radius.</summary>
        public const float RingDiameter = 2.2f;

        /// <summary>Gem rarity tints, common to legendary (the drawn gem; a double gem is gold instead).</summary>
        static readonly Color[] RarityTint =
        {
            Color.white, new Color(0.65f, 0.9f, 1f), new Color(0.9f, 0.6f, 1f), new Color(1f, 0.85f, 0.3f)
        };

        static readonly Color HiddenGemTint = new Color(1f, 0.6f, 1f, 1f);
        static readonly Color RingFallbackTint = new Color(0.35f, 0.9f, 1f, 0.9f);   // the tinted star used while the painted ring art is missing
        static readonly Color RingFallbackFxTint = new Color(0.35f, 0.9f, 1f, 1f);
        static readonly Color DoubleGemTint = new Color(1f, 0.95f, 0.55f, 1f);
        static readonly Color CoinFxTint = new Color(1f, 0.9f, 0.3f, 1f);

        public static PickupStyle Of(in Pickup pk)
        {
            var st = new PickupStyle();
            // Drawn picture: stars and rings use the star, everything else a gem (the coin kind too); Tag 4 (double) uses the biggest gem
            st.Picture = pk.Kind == PickupKind.Star || pk.Kind == PickupKind.Ring ? PickupPicture.Star : PickupPicture.Gem;
            st.PictureIndex = pk.Kind == PickupKind.HiddenGem ? 2 : Mathf.Min(pk.Tag, 2);
            // Collect sound
            st.Sound = pk.Kind == PickupKind.Star || pk.Kind == PickupKind.Ring ? Sfx.Star : (pk.Kind == PickupKind.Gem || pk.Kind == PickupKind.HiddenGem) ? Sfx.Gem : Sfx.Coin;
            switch (pk.Kind)
            {
                case PickupKind.Star:
                    st.Diameter = 1.0f;
                    st.FxPicture = PickupPicture.Star;
                    st.FxSize = 1.1f; st.FxTint = Color.white; st.FxLife = 0.5f; st.FxRise = 0.9f; st.FxBehindHero = true;
                    break;
                case PickupKind.Gem:
                    // a double gem (worth 2) is drawn clearly bigger: size, not only colour (CUX-6)
                    st.Diameter = pk.Tag == SimConfig.DoubleGemTag ? 1.3f : 0.75f + 0.1f * Mathf.Clamp(pk.Tag, 0, 3);
                    st.HasTint = true;
                    st.Tint = pk.Tag == SimConfig.DoubleGemTag ? DoubleGemTint : RarityTint[Mathf.Clamp(pk.Tag, 0, 3)];
                    SetGemEffect(ref st, RarityTint[Mathf.Clamp(pk.Tag, 0, 3)]);
                    break;
                case PickupKind.HiddenGem:
                    st.Diameter = pk.Tag == 1 ? 1.35f : 1.1f;
                    st.HasTint = true;
                    st.Tint = HiddenGemTint;
                    SetGemEffect(ref st, HiddenGemTint);
                    break;
                case PickupKind.Ring:
                    st.Diameter = RingDiameter;
                    st.HasTint = true;
                    st.Tint = RingFallbackTint;
                    st.FxPicture = PickupPicture.Star;
                    st.FxSize = 2.4f; st.FxTint = RingFallbackFxTint; st.FxLife = 0.45f; st.FxRise = 0.6f; st.FxBehindHero = false; st.FxOnlyWithoutPaintedArt = true;
                    break;
                default:   // coin: a gold sparkle
                    st.Diameter = 0.7f;
                    st.FxPicture = PickupPicture.Sparkle;
                    st.FxPictureIndex = 0;
                    st.FxSize = 0.7f; st.FxTint = CoinFxTint; st.FxLife = 0.3f; st.FxRise = 0.8f; st.FxBehindHero = true;
                    break;
            }
            return st;
        }

        /// <summary>A gem shows its own gem as the effect, tinted by its rarity (hidden gem: pink).</summary>
        static void SetGemEffect(ref PickupStyle st, Color tint)
        {
            st.FxPicture = PickupPicture.Gem;
            st.FxPictureIndex = st.PictureIndex;
            st.FxSize = 0.9f; st.FxTint = tint; st.FxLife = 0.45f; st.FxRise = 1.1f; st.FxBehindHero = true;
        }
    }
}
