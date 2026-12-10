using System.Collections.Generic;
using BattleGame.Core.Data;
using BattleGame.Core.Hexes;
using BattleGame.Core.Rules;
using UnityEngine;
using Terrain = BattleGame.Core.Rules.Terrain;

namespace BattleGame.UnityView
{
    /// <summary>
    /// Wall, gate and breach tiles (docs/design/hex-graphics.md section 5.1): an autotiled stone bar from the hex centre to each connected
    /// wall neighbour, a square tower at the centre (a gate: bigger, with a timber door; a breach: a ring of rubble instead of the tower).
    /// Painted onto the map texture with the other terrain marks, and, for a breach that opens mid-battle, into a small hex-shaped overlay
    /// texture (<see cref="BuildHexTile"/>) so the hex can be repainted at once without reading back or rebuilding the map. Procedural, no assets.
    /// </summary>
    public static partial class ArtKit
    {
        static readonly Color StoneLight = new Color(0.80f, 0.77f, 0.70f);
        static readonly Color StoneDark = new Color(0.52f, 0.48f, 0.42f);
        static readonly Color StoneEdge = new Color(0.20f, 0.14f, 0.09f);
        static readonly Color DoorWood = new Color(0.50f, 0.31f, 0.17f);

        /// <summary>A wall, a gate or a breach: the three terrains that join into one wall line when drawn.</summary>
        public static bool IsWallTile(Terrain t) => t == Terrain.Wall || t == Terrain.Gate || t == Terrain.Breach;

        /// <summary>Bit d is set when the neighbour in hex direction d (0 = N, clockwise) is on the map and is a wall, gate or breach.</summary>
        public static int WallMask(BattleDefinition def, int col, int row)
        {
            int mask = 0;
            var h = Hex.FromOffset(col, row);
            for (int d = 0; d < 6; d++)
            {
                var n = h.Neighbor(d);
                int nc = n.Col, nr = n.Row;
                if (nc >= 0 && nc < def.Width && nr >= 0 && nr < def.Height && IsWallTile(def.TerrainAt(nc, nr))) mask |= 1 << d;
            }
            return mask;
        }

        static Vector2 Dir(int d)
        {
            float a = Mathf.Deg2Rad * HexLayout.DirectionAngle(d);
            return new Vector2(Mathf.Cos(a), Mathf.Sin(a));
        }

        /// <summary>A rotated rectangle with soft edges (half sizes hx, hy; angle in degrees).</summary>
        static void RotBox(Color32[] px, int w, int h, Vector2 c, float hx, float hy, float angle, Color col, float alpha)
        {
            float r = Mathf.Sqrt(hx * hx + hy * hy) + 2f;
            float ca = Mathf.Cos(-angle * Mathf.Deg2Rad), sa = Mathf.Sin(-angle * Mathf.Deg2Rad);
            int x0 = Mathf.FloorToInt(c.x - r), x1 = Mathf.CeilToInt(c.x + r), y0 = Mathf.FloorToInt(c.y - r), y1 = Mathf.CeilToInt(c.y + r);
            for (int y = y0; y <= y1; y++)
                for (int x = x0; x <= x1; x++)
                {
                    float dx = x - c.x, dy = y - c.y;
                    float lx = dx * ca - dy * sa, ly = dx * sa + dy * ca;
                    float d = Mathf.Max(Mathf.Abs(lx) - hx, Mathf.Abs(ly) - hy);
                    float a = 1f - Smooth(-0.6f, 0.6f, d);
                    if (a > 0f) Blend(px, w, h, x, y, col, a * alpha);
                }
        }

        // A counter covers about the central 0.6 of the hex, and a wall, gate or breach is almost always occupied (a breach opens when a gun hits the unit on it),
        // so what tells the three apart must also show in the ring from 0.6 to 0.87 of the radius: bars of grey stone, brown timber, or broken ends among rubble.
        const float BreachBarStart = 0.42f;

        static Vector2 BarStart(Vector2 c, int d, float R, Terrain t) => t == Terrain.Breach ? c + Dir(d) * R * BreachBarStart : c;

        /// <summary>Phase 1 of a wall hex: ground shadow and the dark outline of every bar. Done for all wall hexes before phase 2 so joins stay clean.</summary>
        static void PaintWallOutline(Color32[] px, int w, int h, float cx, float cy, float R, int mask, Terrain t)
        {
            float s = R / 40f, bw = R * 0.30f, ap = R * 0.866f;
            var c = new Vector2(cx, cy);
            if (t == Terrain.Breach) ShadedDisc(px, w, h, cx, cy, R * 0.80f, new Color(0.50f, 0.41f, 0.30f), 0.2f, 0.9f); // churned, dusty ground
            for (int d = 0; d < 6; d++)
            {
                if ((mask & (1 << d)) == 0) continue;
                var a = BarStart(c, d, R, t);
                var e = c + Dir(d) * ap;
                Stroke(px, w, h, a + new Vector2(1.6f, -2.2f) * s, e + new Vector2(1.6f, -2.2f) * s, bw + 4f * s, new Color(0.10f, 0.07f, 0.03f), 0.30f);
                Stroke(px, w, h, a, e, bw + 3.4f * s, StoneEdge, 1f);
            }
            if (mask == 0) RotBox(px, w, h, c, R * 0.30f, R * 0.30f, 0f, StoneEdge, 1f);
        }

        /// <summary>Phase 2: the fill of every bar (grey stone; brown timber on a gate; bare broken stone on a breach), a lit edge and the dashed battlement line.</summary>
        static void PaintWallFill(Color32[] px, int w, int h, float cx, float cy, float R, int mask, Terrain t)
        {
            float bw = R * 0.30f, ap = R * 0.866f;
            var c = new Vector2(cx, cy);
            bool gate = t == Terrain.Gate, breach = t == Terrain.Breach;
            var body = gate ? new Color(0.62f, 0.42f, 0.22f) : breach ? new Color(0.66f, 0.62f, 0.55f) : StoneLight;
            var lit = gate ? new Color(0.78f, 0.58f, 0.34f) : new Color(0.90f, 0.88f, 0.82f);
            var dash = gate ? new Color(0.32f, 0.19f, 0.09f) : StoneDark;
            for (int d = 0; d < 6; d++)
            {
                if ((mask & (1 << d)) == 0) continue;
                var dir = Dir(d);
                var a = BarStart(c, d, R, t);
                var e = c + dir * ap;
                var side = new Vector2(-dir.y, dir.x);
                Stroke(px, w, h, a, e, bw, body, 1f);
                Stroke(px, w, h, a + side * bw * 0.30f, e + side * bw * 0.30f, bw * 0.22f, lit, 0.6f);
                if (breach) continue; // no battlement on a ruin
                for (float k = gate ? R * 0.46f : R * 0.30f; k < ap - R * 0.05f; k += R * 0.19f)
                    Stroke(px, w, h, c + dir * k, c + dir * (k + R * 0.09f), bw * 0.34f, dash, 0.95f);
            }
        }

        /// <summary>Phase 3: the tower, the gate's door, or the breach's rubble.</summary>
        static void PaintWallCentre(Color32[] px, int w, int h, float cx, float cy, float R, int mask, Terrain t, int seed)
        {
            float s = R / 40f;
            var c = new Vector2(cx, cy);
            if (t == Terrain.Breach)
            {
                Shadow(px, w, h, cx, cy - R * 0.04f, R * 0.46f, R * 0.40f, 0.30f);
                ShadedDisc(px, w, h, cx, cy, R * 0.34f, new Color(0.69f, 0.60f, 0.47f), 0.35f, 0.95f);
                // Fallen blocks, back to front: a few big ones in the middle, then many in the ring a counter leaves visible (0.5 to 0.82 of the radius),
                // and some strewn along the broken bar ends.
                var blocks = new List<Vector3>(); // x, y, size
                for (int i = 0; i < 4; i++)
                {
                    float ang = i / 4f * Mathf.PI * 2f + Rand(seed, i, 61);
                    float rad = R * (0.12f + 0.12f * Rand(seed, i, 62));
                    blocks.Add(new Vector3(cx + Mathf.Cos(ang) * rad, cy + Mathf.Sin(ang) * rad * 0.9f, R * (0.09f + 0.04f * Rand(seed, i, 64))));
                }
                for (int i = 0; i < 12; i++)
                {
                    float ang = i / 12f * Mathf.PI * 2f + Rand(seed, i, 71) * 0.4f;
                    float rad = R * (0.60f + 0.22f * Rand(seed, i, 72));
                    blocks.Add(new Vector3(cx + Mathf.Cos(ang) * rad, cy + Mathf.Sin(ang) * rad * 0.95f, R * (0.095f + 0.05f * Rand(seed, i, 74))));
                }
                for (int d = 0; d < 6; d++)
                {
                    if ((mask & (1 << d)) == 0) continue;
                    var dir = Dir(d); var side = new Vector2(-dir.y, dir.x);
                    for (int k = 0; k < 2; k++)
                    {
                        var at = c + dir * R * (0.46f + 0.07f * k) + side * R * (k == 0 ? 0.17f : -0.16f);
                        blocks.Add(new Vector3(at.x, at.y, R * (0.085f + 0.04f * Rand(seed, d * 3 + k, 75))));
                    }
                }
                blocks.Sort((a2, b2) => b2.y.CompareTo(a2.y));
                foreach (var b in blocks)
                {
                    float rot = Rand(seed, (int)(b.x * 7f), 65) * 90f;
                    var col = Color.Lerp(new Color(0.46f, 0.41f, 0.35f), new Color(0.72f, 0.68f, 0.60f), Rand(seed, (int)(b.y * 5f), 66));
                    RotBox(px, w, h, new Vector2(b.x + s, b.y - 1.6f * s), b.z, b.z * 0.85f, rot, new Color(0.10f, 0.07f, 0.03f), 0.35f);
                    RotBox(px, w, h, new Vector2(b.x, b.y), b.z + 1.3f * s, b.z * 0.85f + 1.3f * s, rot, StoneEdge, 1f);
                    RotBox(px, w, h, new Vector2(b.x, b.y), b.z, b.z * 0.85f, rot, col, 1f);
                }
                return;
            }
            bool gate = t == Terrain.Gate;
            float half = R * (gate ? 0.34f : 0.27f);
            RotBox(px, w, h, c + new Vector2(1.6f, -2.2f) * s, half, half, 0f, new Color(0.10f, 0.07f, 0.03f), 0.30f);
            RotBox(px, w, h, c, half + 1.7f * s, half + 1.7f * s, 0f, StoneEdge, 1f);
            RotBox(px, w, h, c, half, half, 0f, StoneLight, 1f);
            if (!gate)
            {
                RotBox(px, w, h, c, half * 0.55f, half * 0.55f, 0f, StoneDark, 0.95f);
                RotBox(px, w, h, c + new Vector2(-half * 0.12f, half * 0.12f), half * 0.30f, half * 0.30f, 0f, new Color(0.86f, 0.83f, 0.76f), 0.7f);
            }
            else
            {
                // the timber door under an arch: the only brown on the grey wall, so a gate reads as the weak point
                float dw = half * 0.55f, dh = half * 0.62f;
                var dc = c + new Vector2(0f, -half * 0.12f);
                RotBox(px, w, h, dc, dw + 1.5f * s, dh + 1.5f * s, 0f, StoneEdge, 1f);
                ShadedDisc(px, w, h, dc.x, dc.y + dh, dw + 1.5f * s, StoneEdge, 0f, 1f);
                RotBox(px, w, h, dc, dw, dh, 0f, DoorWood, 1f);
                ShadedDisc(px, w, h, dc.x, dc.y + dh, dw, DoorWood, 0f, 1f);
                Stroke(px, w, h, new Vector2(dc.x, dc.y - dh), new Vector2(dc.x, dc.y + dh + dw * 0.9f), 1.6f * s, new Color(0.28f, 0.16f, 0.08f), 0.9f);
                RotBox(px, w, h, c + new Vector2(0f, half * 0.82f), half * 0.9f, half * 0.12f, 0f, StoneDark, 0.9f); // lintel course
            }
        }

        /// <summary>Paints every wall, gate and breach hex of the battle onto the map pixels, in three phases so neighbouring bars join cleanly.</summary>
        static void PaintWalls(Color32[] px, int w, int h, Rect world, float ppu, BattleDefinition def)
        {
            for (int phase = 0; phase < 3; phase++)
                for (int row = 0; row < def.Height; row++)
                    for (int col = 0; col < def.Width; col++)
                    {
                        var t = def.TerrainAt(col, row);
                        if (!IsWallTile(t)) continue;
                        var wc = HexLayout.ToWorld(Hex.FromOffset(col, row));
                        float cx = (wc.x - world.xMin) * ppu, cy = (wc.y - world.yMin) * ppu, R = HexLayout.Size * ppu;
                        int mask = WallMask(def, col, row);
                        if (phase == 0) PaintWallOutline(px, w, h, cx, cy, R, mask, t);
                        else if (phase == 1) PaintWallFill(px, w, h, cx, cy, R, mask, t);
                        else PaintWallCentre(px, w, h, cx, cy, R, mask, t, col * 131 + row * 17);
                    }
        }

        /// <summary>Pixels per world unit of a hex tile texture (more than the map's 40, since a tile is small and may be shown large).</summary>
        public const float TilePpu = 64f;

        /// <summary>
        /// A hex-shaped RGBA texture of one hex painted as the given terrain (used for a breach that opens mid-battle), centred on its hex.
        /// <paramref name="worldSize"/> is the quad's size in world units. The neighbours' wall bars are read from the battle definition,
        /// where a breach was a wall, so the line of the wall stays readable on both sides of the rubble.
        /// </summary>
        public static Texture2D BuildHexTile(BattleDefinition def, int col, int row, Terrain t, out Vector2 worldSize)
        {
            const int pad = 6;
            float R = HexLayout.Size * TilePpu;
            int w = Mathf.CeilToInt(2f * R) + pad * 2, h = Mathf.CeilToInt(R * 1.7321f) + pad * 2;
            worldSize = new Vector2(w / TilePpu, h / TilePpu);
            var px = new Color32[w * h];
            var ground = t == Terrain.Breach ? BreachC : t == Terrain.Gate ? GateC : WallC;
            int sd = col * 131 + row * 17;
            float cx = w / 2f, cy = h / 2f;
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    float mottle = Fbm((x + col * 53) * 0.03f, (y + row * 41) * 0.03f, 3, 3);
                    float grain = Hash(x, y, 7) - 0.5f;
                    float k = 0.96f + 0.16f * mottle + 0.06f * grain;
                    px[y * w + x] = new Color32((byte)Mathf.Clamp(ground.r * k * 255f, 0, 255), (byte)Mathf.Clamp(ground.g * k * 255f, 0, 255), (byte)Mathf.Clamp(ground.b * k * 255f, 0, 255), 255);
                }
            int mask = WallMask(def, col, row);
            PaintWallOutline(px, w, h, cx, cy, R, mask, t);
            PaintWallFill(px, w, h, cx, cy, R, mask, t);
            PaintWallCentre(px, w, h, cx, cy, R, mask, t, sd);
            // clip to the hex (flat-top, circumradius R): soft alpha at the hex boundary
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    float dx = x + 0.5f - cx, dy = y + 0.5f - cy;
                    float d = Mathf.Max(Mathf.Abs(dy), Mathf.Abs(dx * 0.866f + dy * 0.5f), Mathf.Abs(dx * 0.866f - dy * 0.5f)) - R * 0.866f;
                    float a = 1f - Smooth(-1.0f, 1.0f, d);
                    var p = px[y * w + x]; p.a = (byte)Mathf.RoundToInt(a * 255f); px[y * w + x] = p;
                }
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, true) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear, name = "Hex tile " + t };
            tex.SetPixels32(px);
            tex.Apply(true, !KeepReadable);
            return tex;
        }
    }
}
