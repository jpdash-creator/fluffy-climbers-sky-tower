using FluffyClimbers.Simulation;
using UnityEngine;

namespace FluffyClimbers.Gameplay
{
    /// <summary>
    /// Game-side lookups of the painted special-platform pieces of a RegionArt by PlatformKind. They live here (extension methods, same call syntax as before)
    /// so the core art container (ArtCatalog, RegionArt) does not know the game's PlatformKind enum: the container only stores ints (KindPiece.Kind = (int)PlatformKind).
    /// </summary>
    public static class RegionArtKinds
    {
        /// <summary>Index into KindPieces of the painted piece for this kind, thorny side and width (nearest width within 1 unit), or -1 when there is none.</summary>
        public static int KindPieceIndex(this RegionArt art, PlatformKind kind, int dir, float width)
        {
            KindPiece[] pieces = art.KindPieces;
            if (pieces == null) return -1;
            int k = (int)kind;
            int best = -1;
            float bestDist = 1.01f;
            for (int i = 0; i < pieces.Length; i++)
            {
                if (pieces[i].Kind != k || pieces[i].Sprite == null) continue;
                if (pieces[i].Dir != 0 && pieces[i].Dir != dir) continue;
                float d = Mathf.Abs(pieces[i].WidthUnits - width);
                if (d < bestDist) { bestDist = d; best = i; }
            }
            return best;
        }

        /// <summary>
        /// Wide Platforms (owner Bug List 7): the NEXT WIDER painted piece of this kind and thorny side, i.e. the narrowest one whose walkable width is at least target (width x 1.2).
        /// When no painted piece is that wide, the widest one at or above fallbackWidth is returned (closest legal option, never a stretched sprite); -1 when there is none.
        /// </summary>
        public static int KindPieceIndexAtOrAbove(this RegionArt art, PlatformKind kind, int dir, float target, float fallbackWidth)
        {
            KindPiece[] pieces = art.KindPieces;
            if (pieces == null) return -1;
            int k = (int)kind;
            int up = -1, widest = -1;
            for (int i = 0; i < pieces.Length; i++)
            {
                if (pieces[i].Kind != k || pieces[i].Sprite == null) continue;
                if (pieces[i].Dir != 0 && pieces[i].Dir != dir) continue;
                float w = pieces[i].WidthUnits;
                if (w >= target - 0.01f && (up < 0 || w < pieces[up].WidthUnits)) up = i;
                if (w >= fallbackWidth - 1.01f && (widest < 0 || w > pieces[widest].WidthUnits)) widest = i;
            }
            return up >= 0 ? up : widest;
        }

        /// <summary>The painted sprite of a special platform kind (index = (int)PlatformKind), or null.</summary>
        public static Sprite KindSprite(this RegionArt art, PlatformKind kind)
        {
            int i = (int)kind;
            Sprite[] sprites = art.KindSprites;
            return sprites != null && i >= 0 && i < sprites.Length ? sprites[i] : null;
        }
    }
}
