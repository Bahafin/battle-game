using BattleGame.Core.Data;
using BattleGame.Core.Hexes;
using BattleGame.Core.Rules;
using UnityEngine;
using Terrain = BattleGame.Core.Rules.Terrain;

namespace BattleGame.UnityView
{
    /// <summary>
    /// Hand-drawn-looking terrain marks stamped onto the painted map: individual trees in forests, shaded humps on hills,
    /// reed tufts and puddles in marsh, ripples on rivers. They make each terrain readable at a glance (the washes underneath
    /// only change the colour). Placement is deterministic per hex, so a battle always paints the same.
    /// </summary>
    public static partial class ArtKit
    {
        static float Rand(int a, int b, int seed) => Hash(a, b, seed);

        static Material _shadowMat;
        /// <summary>A soft round shadow texture (opaque centre fading to clear) for counters.</summary>
        public static Material ShadowMaterial()
        {
            if (_shadowMat != null) return _shadowMat;
            const int s = 64;
            var px = new Color32[s * s];
            for (int y = 0; y < s; y++)
                for (int x = 0; x < s; x++)
                {
                    float u = (x + 0.5f) / s * 2f - 1f, v = (y + 0.5f) / s * 2f - 1f;
                    float a = 1f - Smooth(0.45f, 1f, Mathf.Sqrt(u * u + v * v));
                    px[y * s + x] = new Color32(255, 255, 255, (byte)(a * 255));
                }
            var tex = new Texture2D(s, s, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear, name = "Counter shadow" };
            tex.SetPixels32(px);
            tex.Apply(false, true);
            return _shadowMat = TextureMaterial(tex);
        }

        static void Blend(Color32[] px, int w, int h, int x, int y, Color c, float a)
        {
            if (x < 0 || y < 0 || x >= w || y >= h || a <= 0f) return;
            var under = (Color)px[y * w + x];
            px[y * w + x] = (Color32)Color.Lerp(under, c, Mathf.Clamp01(a));
        }

        /// <summary>A soft-edged filled disc, shaded by a light from the top left (lit side lighter, far side darker).</summary>
        static void ShadedDisc(Color32[] px, int w, int h, float cx, float cy, float r, Color baseColor, float lightness, float alpha)
        {
            int x0 = Mathf.FloorToInt(cx - r - 1), x1 = Mathf.CeilToInt(cx + r + 1);
            int y0 = Mathf.FloorToInt(cy - r - 1), y1 = Mathf.CeilToInt(cy + r + 1);
            for (int y = y0; y <= y1; y++)
                for (int x = x0; x <= x1; x++)
                {
                    float dx = (x - cx) / r, dy = (y - cy) / r;
                    float d = Mathf.Sqrt(dx * dx + dy * dy);
                    if (d > 1f + 1.2f / r) continue;
                    float edge = 1f - Smooth(1f - 1.2f / r, 1f + 1.2f / r, d);
                    float light = 1f + lightness * (-dx * 0.6f + dy * 0.8f) - 0.25f * d * d; // texture y is up, light from the top left
                    var c = new Color(baseColor.r * light, baseColor.g * light, baseColor.b * light);
                    Blend(px, w, h, x, y, c, edge * alpha);
                }
        }

        static void Shadow(Color32[] px, int w, int h, float cx, float cy, float rx, float ry, float alpha)
        {
            int x0 = Mathf.FloorToInt(cx - rx - 2), x1 = Mathf.CeilToInt(cx + rx + 2);
            int y0 = Mathf.FloorToInt(cy - ry - 2), y1 = Mathf.CeilToInt(cy + ry + 2);
            for (int y = y0; y <= y1; y++)
                for (int x = x0; x <= x1; x++)
                {
                    float dx = (x - cx) / rx, dy = (y - cy) / ry;
                    float d = Mathf.Sqrt(dx * dx + dy * dy);
                    Blend(px, w, h, x, y, new Color(0.10f, 0.07f, 0.03f), alpha * (1f - Smooth(0.55f, 1f, d)));
                }
        }

        static void Stroke(Color32[] px, int w, int h, Vector2 a, Vector2 b, float width, Color c, float alpha)
        {
            int x0 = Mathf.FloorToInt(Mathf.Min(a.x, b.x) - width - 1), x1 = Mathf.CeilToInt(Mathf.Max(a.x, b.x) + width + 1);
            int y0 = Mathf.FloorToInt(Mathf.Min(a.y, b.y) - width - 1), y1 = Mathf.CeilToInt(Mathf.Max(a.y, b.y) + width + 1);
            var ab = b - a; float len2 = Mathf.Max(0.0001f, ab.sqrMagnitude);
            for (int y = y0; y <= y1; y++)
                for (int x = x0; x <= x1; x++)
                {
                    float t = Mathf.Clamp01(Vector2.Dot(new Vector2(x, y) - a, ab) / len2);
                    float d = (new Vector2(x, y) - (a + ab * t)).magnitude;
                    Blend(px, w, h, x, y, c, alpha * (1f - Smooth(width * 0.5f - 0.7f, width * 0.5f + 0.7f, d)));
                }
        }

        /// <summary>Stamps terrain marks for every hex of the battle onto the map pixels (texture y is up; ppu = pixels per world unit).</summary>
        static void PaintTerrainProps(Color32[] px, int w, int h, Rect world, float ppu, BattleDefinition def)
        {
            for (int row = 0; row < def.Height; row++)
                for (int col = 0; col < def.Width; col++)
                {
                    var t = def.TerrainAt(col, row);
                    if (t == Terrain.Open || t == Terrain.Road) continue;
                    var c = HexLayout.ToWorld(Hex.FromOffset(col, row));
                    float cx = (c.x - world.xMin) * ppu, cy = (c.y - world.yMin) * ppu;
                    float R = HexLayout.Size * ppu; // hex radius in pixels
                    int sd = col * 131 + row * 17;
                    switch (t)
                    {
                        case Terrain.Forest:
                        {
                            // 6 trees on a loose ring and centre, drawn back to front (higher y first)
                            var pts = new Vector2[7];
                            for (int i = 0; i < 7; i++)
                            {
                                float ang = (i / 6f) * Mathf.PI * 2f + Rand(sd, i, 1) * 0.9f;
                                float rad = i == 6 ? 0f : R * (0.42f + 0.2f * Rand(sd, i, 2));
                                pts[i] = new Vector2(cx + Mathf.Cos(ang) * rad, cy + Mathf.Sin(ang) * rad * 0.9f);
                            }
                            System.Array.Sort(pts, (p, q) => q.y.CompareTo(p.y));
                            foreach (var p in pts)
                            {
                                float r = R * (0.22f + 0.06f * Rand(sd, (int)p.x, 3));
                                Shadow(px, w, h, p.x + r * 0.35f, p.y - r * 0.65f, r * 1.1f, r * 0.45f, 0.35f);
                                var leaf = Color.Lerp(new Color(0.18f, 0.34f, 0.17f), new Color(0.26f, 0.44f, 0.20f), Rand(sd, (int)p.y, 4));
                                ShadedDisc(px, w, h, p.x, p.y, r, leaf, 0.55f, 1f);
                                ShadedDisc(px, w, h, p.x - r * 0.28f, p.y + r * 0.28f, r * 0.55f, new Color(0.40f, 0.58f, 0.26f), 0.4f, 0.55f);
                            }
                            break;
                        }
                        case Terrain.Hill:
                        {
                            for (int i = 0; i < 3; i++)
                            {
                                float ox = (i - 1) * R * 0.42f + (Rand(sd, i, 5) - 0.5f) * R * 0.15f;
                                float oy = (i == 1 ? 0.16f : -0.12f) * R + (Rand(sd, i, 6) - 0.5f) * R * 0.1f;
                                float r = R * (i == 1 ? 0.42f : 0.34f);
                                Shadow(px, w, h, cx + ox + r * 0.35f, cy + oy - r * 0.55f, r * 1.05f, r * 0.4f, 0.28f);
                                ShadedDisc(px, w, h, cx + ox, cy + oy, r, new Color(0.62f, 0.52f, 0.33f), 0.75f, 0.95f);
                                // a few hatch strokes on the shaded side
                                for (int k = 0; k < 3; k++)
                                {
                                    var a = new Vector2(cx + ox + r * (0.15f + 0.18f * k), cy + oy - r * (0.05f + 0.15f * k));
                                    Stroke(px, w, h, a, a + new Vector2(r * 0.25f, -r * 0.35f), 1.3f, new Color(0.30f, 0.22f, 0.12f), 0.55f);
                                }
                            }
                            break;
                        }
                        case Terrain.Marsh:
                        {
                            for (int i = 0; i < 2; i++)
                            {
                                float px0 = cx + (Rand(sd, i, 7) - 0.5f) * R * 1.0f, py0 = cy + (Rand(sd, i, 8) - 0.5f) * R * 0.8f;
                                Shadow(px, w, h, px0, py0, R * 0.30f, R * 0.14f, 0.0f);
                                for (int y = Mathf.FloorToInt(py0 - R * 0.2f); y <= Mathf.CeilToInt(py0 + R * 0.2f); y++)
                                    for (int x = Mathf.FloorToInt(px0 - R * 0.36f); x <= Mathf.CeilToInt(px0 + R * 0.36f); x++)
                                    {
                                        float d = Mathf.Sqrt(Mathf.Pow((x - px0) / (R * 0.34f), 2) + Mathf.Pow((y - py0) / (R * 0.15f), 2));
                                        Blend(px, w, h, x, y, new Color(0.40f, 0.58f, 0.62f), 0.7f * (1f - Smooth(0.7f, 1f, d)));
                                    }
                            }
                            for (int i = 0; i < 9; i++)
                            {
                                float ang = Rand(sd, i, 9) * Mathf.PI * 2f, rad = R * 0.62f * Mathf.Sqrt(Rand(sd, i, 10));
                                var b = new Vector2(cx + Mathf.Cos(ang) * rad, cy + Mathf.Sin(ang) * rad * 0.85f);
                                for (int k = -1; k <= 1; k++)
                                    Stroke(px, w, h, b, b + new Vector2(k * R * 0.05f, R * (0.17f + 0.05f * Rand(sd, i * 3 + k, 11))), 1.6f, new Color(0.22f, 0.36f, 0.20f), 0.9f);
                            }
                            break;
                        }
                        case Terrain.Town:
                        {
                            for (int i = 0; i < 3; i++)
                            {
                                float hx = cx + (Rand(sd, i, 14) - 0.5f) * R * 0.95f, hy = cy + (Rand(sd, i, 15) - 0.5f) * R * 0.7f;
                                float hw = R * 0.2f, hh = R * 0.13f;
                                Shadow(px, w, h, hx + 1f, hy - 1f, hw * 1.1f, hh * 0.9f, 0.0f);
                                for (int y = Mathf.FloorToInt(hy - hh); y <= Mathf.CeilToInt(hy + hh); y++)
                                    for (int x = Mathf.FloorToInt(hx - hw); x <= Mathf.CeilToInt(hx + hw); x++)
                                        Blend(px, w, h, x, y, y > hy ? new Color(0.62f, 0.26f, 0.2f) : new Color(0.86f, 0.80f, 0.68f), 0.95f);
                            }
                            break;
                        }
                        case Terrain.Works:
                        {
                            // A stockade: a low earth bank with two rows of pointed stakes. Brown and spiky, so it never reads as the grey stone wall.
                            var a = new Vector2(cx - R * 0.55f, cy - R * 0.05f);
                            var b = new Vector2(cx + R * 0.55f, cy - R * 0.05f);
                            Stroke(px, w, h, a + new Vector2(0, -R * 0.16f), b + new Vector2(0, -R * 0.16f), R * 0.22f, new Color(0.40f, 0.31f, 0.18f), 0.85f);
                            for (int row2 = 0; row2 < 2; row2++)
                                for (int i = 0; i < 7; i++)
                                {
                                    var p0 = Vector2.Lerp(a, b, i / 6f) + new Vector2(row2 * R * 0.07f, -row2 * R * 0.20f);
                                    var tip = p0 + new Vector2(0, R * 0.34f);
                                    Stroke(px, w, h, p0, tip, 3.4f, new Color(0.18f, 0.12f, 0.06f), 1f);
                                    Stroke(px, w, h, p0, tip, 2.0f, new Color(0.58f, 0.43f, 0.24f), 1f);
                                    Stroke(px, w, h, tip, tip + new Vector2(0, R * 0.07f), 1.2f, new Color(0.80f, 0.66f, 0.42f), 1f);
                                }
                            break;
                        }
                        case Terrain.Slope:
                        {
                            for (int i = 0; i < 3; i++)
                            {
                                float oy = (i - 1) * R * 0.22f;
                                var a = new Vector2(cx - R * 0.45f, cy + oy);
                                Stroke(px, w, h, a, a + new Vector2(R * 0.9f, -R * 0.12f), 1.6f, new Color(0.40f, 0.44f, 0.20f), 0.8f);
                            }
                            break;
                        }
                        case Terrain.River:
                        case Terrain.Water:
                        {
                            for (int i = 0; i < 3; i++)
                            {
                                float ox = (Rand(sd, i, 12) - 0.5f) * R * 0.9f, oy = (Rand(sd, i, 13) - 0.5f) * R * 1.1f;
                                var a = new Vector2(cx + ox - R * 0.22f, cy + oy);
                                Stroke(px, w, h, a, a + new Vector2(R * 0.44f, R * 0.04f), 1.6f, new Color(0.85f, 0.93f, 0.95f), 0.55f);
                            }
                            break;
                        }
                    }
                }
            PaintWalls(px, w, h, world, ppu, def);
        }
    }
}
