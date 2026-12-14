using BattleGame.Core.Rules;
using Terrain = BattleGame.Core.Rules.Terrain;
using UnityEngine;

namespace BattleGame.UnityView
{
    /// <summary>
    /// Painted ground (docs/design/art-direction.md): six AI-painted gouache textures (plain, forest, hill, water, marsh, parchment; see ai-art-log.md)
    /// whose brightness modulates the code-made map colours, so the ground has real brush texture while the palette stays ours. Each tile was made
    /// seamless by mirroring a 256 px painting into 512 px; only the luminance is used. If a file is missing the map falls back to the plain procedural look.
    /// </summary>
    public static partial class ArtKit
    {
        enum PaintKind { Plain, Forest, Hill, Water, Marsh, Parchment }
        static readonly string[] PaintNames = { "plain", "forest", "hill", "water", "marsh", "parchment" };
        static readonly float[] PaintStrength = { 0.28f, 0.9f, 0.55f, 0.40f, 0.45f, 0.30f };
        static byte[][] _paintLum;
        static int _paintSize = 512;

        static void LoadPaint()
        {
            if (_paintLum != null) return;
            _paintLum = new byte[PaintNames.Length][];
            for (int k = 0; k < PaintNames.Length; k++)
            {
                var ta = Resources.Load<TextAsset>("Terrain/" + PaintNames[k]);
                if (ta == null) continue;
                var tex = new Texture2D(2, 2, TextureFormat.RGB24, false);
                if (ImageConversion.LoadImage(tex, ta.bytes))
                {
                    _paintSize = tex.width;
                    var px = tex.GetPixels32();
                    var lum = new byte[px.Length];
                    for (int i = 0; i < px.Length; i++) lum[i] = (byte)((px[i].r * 30 + px[i].g * 59 + px[i].b * 11) / 100);
                    _paintLum[k] = lum;
                }
                Object.DestroyImmediate(tex);
            }
        }

        static PaintKind PaintKindOf(byte t)
        {
            if (t == NoTerrain) return PaintKind.Parchment;
            switch ((Terrain)t)
            {
                case Terrain.Forest: return PaintKind.Forest;
                case Terrain.Hill: case Terrain.Slope: case Terrain.Works: return PaintKind.Hill;
                case Terrain.Water: case Terrain.River: return PaintKind.Water;
                case Terrain.Marsh: return PaintKind.Marsh;
                default: return PaintKind.Plain;
            }
        }

        /// <summary>Brightness multiplier from the painted texture for a map pixel, 1 when the texture is missing.</summary>
        static float PaintMod(byte terrain, int x, int y)
        {
            var kind = PaintKindOf(terrain);
            var lum = _paintLum[(int)kind];
            if (lum == null) return 1f;
            int sz = _paintSize;
            int u = x % sz, v = y % sz;
            return 1f + PaintStrength[(int)kind] * (lum[v * sz + u] / 255f - 0.5f);
        }
    }
}
