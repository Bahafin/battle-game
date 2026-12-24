using System.Collections.Generic;
using BattleGame.Core.Data;
using BattleGame.Core.Hexes;
using BattleGame.Core.Rules;
using UnityEngine;
using Terrain = BattleGame.Core.Rules.Terrain;

namespace BattleGame.UnityView
{
    /// <summary>
    /// The painted board-game look, made in code: a hand-painted-looking map texture generated from the battle's terrain,
    /// wooden counters, vector unit icons, ink hex lines and the parchment UI skin. Everything is procedural, so it is
    /// reproducible, owned outright, and needs no licence. See docs/design/art-direction.md.
    /// </summary>
    public static partial class ArtKit
    {
        // ---- palette (muted gouache: ochre, olive, sienna, slate blue, cream paper)
        public static readonly Color Parchment = new Color(0.90f, 0.83f, 0.67f);
        public static readonly Color Ink = new Color(0.17f, 0.11f, 0.07f);
        public static readonly Color Table = new Color(0.16f, 0.11f, 0.08f);
        static readonly Color Plain = new Color(0.78f, 0.74f, 0.44f);
        static readonly Color Forest = new Color(0.32f, 0.44f, 0.28f);
        static readonly Color Hill = new Color(0.70f, 0.60f, 0.40f);
        static readonly Color River = new Color(0.45f, 0.62f, 0.70f);
        static readonly Color Water = new Color(0.32f, 0.49f, 0.62f); // deep water (impassable): darker than a fordable river
        static readonly Color Marsh = new Color(0.50f, 0.60f, 0.46f);
        static readonly Color Road = new Color(0.82f, 0.72f, 0.53f);
        static readonly Color Town = new Color(0.66f, 0.55f, 0.46f);    // roofs and walls: a warm grey-brown
        static readonly Color Works = new Color(0.55f, 0.48f, 0.30f);   // earthworks: packed earth
        static readonly Color WallC = new Color(0.66f, 0.62f, 0.54f);   // ground under a stone wall: pale sand-grey, so the stone bars and tower stand out
        static readonly Color GateC = new Color(0.64f, 0.60f, 0.52f);   // ground under a gate (the timber door is drawn on top)
        static readonly Color BreachC = new Color(0.68f, 0.61f, 0.50f); // ground under a breach: dustier than the wall
        static readonly Color SlopeC = new Color(0.64f, 0.66f, 0.38f);  // a steep grassy slope: lighter olive than a hill

        static Shader _shader;
        static Shader SpriteShader => _shader ? _shader : (_shader = Shader.Find("Sprites/Default") ?? Shader.Find("Unlit/Color"));

        public static Material TextureMaterial(Texture tex)
        {
            return new Material(SpriteShader) { mainTexture = tex };
        }

        // ------------------------------------------------------------------ noise

        static float Hash(int x, int y, int seed)
        {
            unchecked
            {
                int h = x * 374761393 + y * 668265263 + seed * 1442695041;
                h = (h ^ (h >> 13)) * 1274126177;
                h ^= h >> 16;
                return (h & 0xFFFFFF) / (float)0x1000000;
            }
        }

        static float VNoise(float x, float y, int seed)
        {
            int xi = Mathf.FloorToInt(x), yi = Mathf.FloorToInt(y);
            float fx = x - xi, fy = y - yi;
            fx = fx * fx * (3f - 2f * fx);
            fy = fy * fy * (3f - 2f * fy);
            float a = Hash(xi, yi, seed), b = Hash(xi + 1, yi, seed), c = Hash(xi, yi + 1, seed), d = Hash(xi + 1, yi + 1, seed);
            return Mathf.Lerp(Mathf.Lerp(a, b, fx), Mathf.Lerp(c, d, fx), fy);
        }

        static float Fbm(float x, float y, int seed, int octaves)
        {
            float sum = 0f, amp = 0.5f, norm = 0f;
            for (int i = 0; i < octaves; i++)
            {
                sum += VNoise(x, y, seed + i * 17) * amp;
                norm += amp;
                x *= 2.03f; y *= 2.03f; amp *= 0.5f;
            }
            return sum / norm;
        }

        // ------------------------------------------------------------------ the painted map

        const byte NoTerrain = 255;

        static Color TerrainColor(byte t)
        {
            switch ((Terrain)t)
            {
                case Terrain.Forest: return Forest;
                case Terrain.Hill: return Hill;
                case Terrain.River: return River;
                case Terrain.Water: return Water;
                case Terrain.Marsh: return Marsh;
                case Terrain.Road: return Road;
                case Terrain.Town: return Town;
                case Terrain.Works: return Works;
                case Terrain.Slope: return SlopeC;
                case Terrain.Wall: return WallC;
                case Terrain.Gate: return GateC;
                case Terrain.Breach: return BreachC;
                default: return Plain;
            }
        }

        /// <summary>
        /// Paints the whole battlefield into one texture: soft terrain washes with brush streaks, tree clumps, hill
        /// hatching, river ripples and marsh stipple, on parchment with a darkened edge. Returns the texture and the
        /// world rectangle it covers.
        /// </summary>
        public static Texture2D BuildMapTexture(BattleDefinition def, Vector3 mapMin, Vector3 mapMax, out Rect world)
        {
            Texture2D result = null;
            Rect rect = default;
            var routine = BuildMapTextureRoutine(def, mapMin, mapMax, (t, r) => { result = t; rect = r; });
            while (routine.MoveNext()) { }
            world = rect;
            return result;
        }

        /// <summary>Same painting, spread over many frames (yields every few rows) so the game never freezes while a battle's map is made.</summary>
        public static System.Collections.IEnumerator BuildMapTextureRoutine(BattleDefinition def, Vector3 mapMin, Vector3 mapMax, System.Action<Texture2D, Rect> done)
        {
            const float pad = 1.6f;
            const float ppu = 40f; // pixels per world unit
            var budget = System.Diagnostics.Stopwatch.StartNew(); // work for about 12 ms, then let a frame render
            var world = Rect.MinMaxRect(mapMin.x - pad, mapMin.y - pad, mapMax.x + pad, mapMax.y + pad);
            int w = Mathf.CeilToInt(world.width * ppu), h = Mathf.CeilToInt(world.height * ppu);
            int n = w * h;

            var terr = new byte[n];
            var r = new float[n]; var g = new float[n]; var b = new float[n];
            for (int y = 0; y < h; y++)
            {
                if (budget.ElapsedMilliseconds >= 12) { yield return null; budget.Restart(); }
                for (int x = 0; x < w; x++)
                {
                    var p = new Vector3(world.xMin + (x + 0.5f) / ppu, world.yMin + (y + 0.5f) / ppu, 0f);
                    var hex = HexLayout.FromWorld(p);
                    int col = hex.Col, row = hex.Row;
                    byte t = NoTerrain;
                    if (col >= 0 && col < def.Width && row >= 0 && row < def.Height) t = (byte)def.TerrainAt(col, row);
                    int i = y * w + x;
                    terr[i] = t;
                    var c = t == NoTerrain ? Parchment : TerrainColor(t);
                    r[i] = c.r; g[i] = c.g; b[i] = c.b;
                }
            }

            // Soft edges between terrains, like wet washes bleeding into each other.
            for (int pass = 0; pass < 2; pass++)
            {
                BoxBlur(r, w, h, 11); yield return null;
                BoxBlur(g, w, h, 11); yield return null;
                BoxBlur(b, w, h, 11); yield return null;
            }

            LoadPaint();
            var px = new Color32[n];
            for (int y = 0; y < h; y++)
            {
                if (budget.ElapsedMilliseconds >= 12) { yield return null; budget.Restart(); }
                for (int x = 0; x < w; x++)
                {
                    int i = y * w + x;
                    byte t = terr[i];
                    float cr = r[i], cg = g[i], cb = b[i];

                    float mottle = Fbm(x * 0.012f, y * 0.012f, 3, 4);              // big soft blotches
                    float fibre = Fbm(x * 0.35f, y * 0.04f, 5, 2);                 // horizontal paper fibres
                    float grain = Hash(x, y, 7) - 0.5f;
                    float k = 0.96f + 0.16f * mottle + 0.05f * (fibre - 0.5f) + 0.045f * grain;
                    float tr = 0f, tg = 0f, tb = 0f;

                    switch (t)
                    {
                        case (byte)Terrain.Forest:
                        {
                            float blob = Fbm(x * 0.11f, y * 0.11f, 11, 2);
                            float dark = Smooth(0.50f, 0.68f, blob);
                            k *= 1f - 0.30f * dark;
                            float lit = Smooth(0.46f, 0.52f, blob) * (1f - Smooth(0.52f, 0.60f, blob));
                            tr += 0.06f * lit; tg += 0.10f * lit;
                            break;
                        }
                        case (byte)Terrain.Hill:
                        {
                            float lump = Fbm(x * 0.03f, y * 0.03f, 9, 3);
                            float hatch = Mathf.Sin((x + y) * 0.42f + lump * 9f) * 0.5f + 0.5f;
                            k *= 0.88f + 0.30f * lump + 0.07f * hatch;
                            break;
                        }
                        case (byte)Terrain.Water:
                        {
                            // Deep water: darker, long slow swells, a second finer ripple and the odd glint. Not a ford.
                            float swell = Mathf.Sin(y * 0.22f + Fbm(x * 0.02f, y * 0.02f, 17, 3) * 14f) * 0.5f + 0.5f;
                            float ripple = Mathf.Sin((x * 0.5f + y * 0.9f) + Fbm(x * 0.06f, y * 0.06f, 19, 2) * 8f) * 0.5f + 0.5f;
                            float glint = Hash(x / 2, y / 2, 23) > 0.985f ? 1f : 0f;
                            k *= 0.80f + 0.14f * swell;
                            tr += 0.05f * Smooth(0.85f, 1f, ripple) + 0.30f * glint; tg += 0.07f * Smooth(0.85f, 1f, ripple) + 0.30f * glint; tb += 0.08f * Smooth(0.85f, 1f, ripple) + 0.30f * glint;
                            break;
                        }
                        case (byte)Terrain.River:
                        {
                            float flow = Mathf.Sin(y * 0.55f + Fbm(x * 0.05f, y * 0.04f, 13, 2) * 9f) * 0.5f + 0.5f;
                            float hi = Smooth(0.82f, 1f, flow);
                            tr += 0.10f * hi; tg += 0.12f * hi; tb += 0.12f * hi;
                            k *= 0.96f;
                            break;
                        }
                        case (byte)Terrain.Marsh:
                        {
                            float dot = Hash(x / 3, y / 3, 21);
                            if (dot > 0.88f) { k *= 0.78f; }
                            break;
                        }
                        case (byte)Terrain.Town:
                        {
                            // Streets and blocks: a coarse grid of darker roofs with lighter lanes between.
                            float cell = Hash(x / 14, y / 14, 41);
                            bool lane = (x % 14) < 2 || (y % 14) < 2;
                            k *= lane ? 1.08f : (cell > 0.3f ? 0.84f : 0.95f);
                            break;
                        }
                        case (byte)Terrain.Works:
                        {
                            float band = Mathf.Sin(y * 0.5f + Fbm(x * 0.04f, y * 0.04f, 43, 2) * 5f) * 0.5f + 0.5f;
                            k *= 0.86f + 0.2f * band;
                            break;
                        }
                        case (byte)Terrain.Slope:
                        {
                            float lump = Fbm(x * 0.03f, y * 0.03f, 47, 3);
                            float hatch = Mathf.Sin((x * 0.6f - y * 0.8f) * 0.5f + lump * 7f) * 0.5f + 0.5f;
                            k *= 0.92f + 0.22f * lump + 0.1f * hatch;
                            break;
                        }
                        case (byte)Terrain.Road:
                        {
                            float speck = Hash(x / 2, y / 2, 31);
                            if (speck > 0.9f) k *= 0.9f;
                            break;
                        }
                        case NoTerrain:
                        {
                            // Parchment surround: faint stains and a darker burnt edge.
                            float stain = Smooth(0.62f, 0.8f, Fbm(x * 0.02f, y * 0.02f, 41, 3));
                            k *= 1f - 0.10f * stain;
                            break;
                        }
                        default: // plain: wet brush strokes
                        {
                            float stroke = Fbm(x * 0.07f, y * 0.55f, 3, 2) - 0.5f;
                            k *= 1f + 0.16f * stroke;
                            float blade = Hash(x / 2, y / 2, 53);
                            if (blade > 0.93f) { tr += 0.03f; tg += 0.04f; }
                            break;
                        }
                    }

                    k *= PaintMod(t, x, y); // brush texture from the painted ground
                    // Aged, darker paper toward the sheet edge.
                    float ex = Mathf.Min(x, w - 1 - x) / (float)w, ey = Mathf.Min(y, h - 1 - y) / (float)h;
                    float edge = Mathf.Min(ex, ey);
                    k *= 0.72f + 0.28f * Smooth(0f, 0.05f, edge);

                    px[i] = new Color32(
                        (byte)Mathf.Clamp(Mathf.RoundToInt((cr * k + tr) * 255f), 0, 255),
                        (byte)Mathf.Clamp(Mathf.RoundToInt((cg * k + tg) * 255f), 0, 255),
                        (byte)Mathf.Clamp(Mathf.RoundToInt((cb * k + tb) * 255f), 0, 255), 255);
                }
            }

            yield return null;
            PaintTerrainProps(px, w, h, world, ppu, def);
            yield return null;
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, true) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear, name = "Painted map" };
            tex.SetPixels32(px);
            tex.Apply(true, !KeepReadable);
            done(tex, world);
        }

        static float Smooth(float a, float b, float v)
        {
            float t = Mathf.Clamp01((v - a) / (b - a));
            return t * t * (3f - 2f * t);
        }

        /// <summary>Separable box blur with a running sum, O(pixels) whatever the radius.</summary>
        static void BoxBlur(float[] a, int w, int h, int rad)
        {
            var tmp = new float[Mathf.Max(w, h)];
            float inv = 1f / (2 * rad + 1);
            for (int y = 0; y < h; y++)
            {
                int row = y * w;
                float sum = 0f;
                for (int k = -rad; k <= rad; k++) sum += a[row + Mathf.Clamp(k, 0, w - 1)];
                for (int x = 0; x < w; x++)
                {
                    tmp[x] = sum * inv;
                    sum += a[row + Mathf.Min(w - 1, x + rad + 1)] - a[row + Mathf.Max(0, x - rad)];
                }
                for (int x = 0; x < w; x++) a[row + x] = tmp[x];
            }
            for (int x = 0; x < w; x++)
            {
                float sum = 0f;
                for (int k = -rad; k <= rad; k++) sum += a[Mathf.Clamp(k, 0, h - 1) * w + x];
                for (int y = 0; y < h; y++)
                {
                    tmp[y] = sum * inv;
                    sum += a[Mathf.Min(h - 1, y + rad + 1) * w + x] - a[Mathf.Max(0, y - rad) * w + x];
                }
                for (int y = 0; y < h; y++) a[y * w + x] = tmp[y];
            }
        }

        /// <summary>A quad with UVs covering a world rectangle (used for the painted map and the table).</summary>
        public static Mesh QuadMesh(Rect r, Color color, float uvScale = 1f)
        {
            var m = new Mesh
            {
                vertices = new[] { new Vector3(r.xMin, r.yMin), new Vector3(r.xMax, r.yMin), new Vector3(r.xMax, r.yMax), new Vector3(r.xMin, r.yMax) },
                uv = new[] { Vector2.zero, new Vector2(uvScale, 0), new Vector2(uvScale, uvScale), new Vector2(0, uvScale) },
                triangles = new[] { 0, 2, 1, 0, 3, 2 },
                colors = new[] { color, color, color, color },
            };
            m.RecalculateBounds();
            return m;
        }

        /// <summary>All hex edges as one thin ink-line mesh, each shared edge drawn once.</summary>
        public static Mesh HexInkMesh(BattleDefinition def, float width, Color ink)
        {
            var verts = new List<Vector3>();
            var tris = new List<int>();
            var cols = new List<Color>();
            var seen = new HashSet<Vector2Int>();
            for (int row = 0; row < def.Height; row++)
                for (int col = 0; col < def.Width; col++)
                {
                    var c = HexLayout.ToWorld(Hex.FromOffset(col, row));
                    for (int i = 0; i < 6; i++)
                    {
                        var a = c + new Vector3(Mathf.Cos(Mathf.Deg2Rad * 60f * i), Mathf.Sin(Mathf.Deg2Rad * 60f * i)) * HexLayout.Size;
                        var b = c + new Vector3(Mathf.Cos(Mathf.Deg2Rad * 60f * (i + 1)), Mathf.Sin(Mathf.Deg2Rad * 60f * (i + 1))) * HexLayout.Size;
                        var mid = (a + b) / 2f;
                        var key = new Vector2Int(Mathf.RoundToInt(mid.x * 50f), Mathf.RoundToInt(mid.y * 50f));
                        if (!seen.Add(key)) continue;
                        var d = (b - a).normalized;
                        var nrm = new Vector3(-d.y, d.x) * (width / 2f);
                        int v0 = verts.Count;
                        verts.Add(a - nrm); verts.Add(a + nrm); verts.Add(b + nrm); verts.Add(b - nrm);
                        for (int q = 0; q < 4; q++) cols.Add(ink);
                        tris.AddRange(new[] { v0, v0 + 2, v0 + 1, v0, v0 + 3, v0 + 2 });
                    }
                }
            var m = new Mesh { indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
            m.SetVertices(verts); m.SetTriangles(tris, 0); m.SetColors(cols);
            m.RecalculateBounds();
            return m;
        }

        // ------------------------------------------------------------------ wooden table (behind the map)

        static Texture2D _tableTex;
        public static Material TableMaterial()
        {
            if (_tableTex == null)
            {
                const int s = 256;
                var px = new Color32[s * s];
                for (int y = 0; y < s; y++)
                    for (int x = 0; x < s; x++)
                    {
                        float grain = Mathf.Sin(y * 0.35f + Fbm(x * 0.012f, y * 0.05f, 61, 3) * 14f) * 0.5f + 0.5f;
                        float k = 0.78f + 0.20f * grain + 0.06f * (Hash(x, y, 63) - 0.5f);
                        px[y * s + x] = (Color32)(new Color(Table.r * k * 1.25f, Table.g * k * 1.2f, Table.b * k * 1.15f, 1f));
                    }
                _tableTex = new Texture2D(s, s, TextureFormat.RGBA32, true) { wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Bilinear, name = "Table wood" };
                _tableTex.SetPixels32(px);
                _tableTex.Apply(true, !KeepReadable);
            }
            return TextureMaterial(_tableTex);
        }

        // ------------------------------------------------------------------ counters and icons

        static Material _counterMat;
        static readonly Material[] _iconMats = new Material[10];
        static readonly Material[] _iconMatsInk = new Material[10];   // dark ink version for the light plate on a counter

        /// <summary>Round wooden counter: soft radial shading, grain and an engraved inner ring. Tinted by the side colour.</summary>
        public static Material CounterMaterial()
        {
            if (_counterMat != null) return _counterMat;
            int s = KeepReadable ? 512 : 128;
            var px = new Color32[s * s];
            for (int y = 0; y < s; y++)
                for (int x = 0; x < s; x++)
                {
                    float u = (x + 0.5f) / s * 2f - 1f, v = (y + 0.5f) / s * 2f - 1f;
                    float rr = Mathf.Sqrt(u * u + v * v);
                    float a = 1f - Smooth(0.96f, 1f, rr);
                    float shade = 1.04f - 0.22f * rr * rr - 0.08f * (u + v) * 0.5f; // light from the top left
                    float grain = Mathf.Sin(x * 0.45f + Fbm(x * 0.05f, y * 0.05f, 71, 2) * 7f) * 0.03f;
                    float ring = Mathf.Abs(rr - 0.80f);
                    float engr = 1f - 0.28f * (1f - Smooth(0.0f, 0.035f, ring));
                    float k = Mathf.Clamp01((shade + grain) * engr);
                    px[y * s + x] = new Color32((byte)(k * 255), (byte)(k * 255), (byte)(k * 255), (byte)(a * 255));
                }
            var tex = new Texture2D(s, s, TextureFormat.RGBA32, true) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear, name = "Counter" };
            tex.SetPixels32(px);
            tex.Apply(true, !KeepReadable);
            return _counterMat = TextureMaterial(tex);
        }

        static float SegDist(Vector2 p, Vector2 a, Vector2 b)
        {
            var pa = p - a; var ba = b - a;
            float t = Mathf.Clamp01(Vector2.Dot(pa, ba) / Vector2.Dot(ba, ba));
            return (pa - ba * t).magnitude;
        }

        /// <summary>Vector icon for a unit type, white with a dark outline: shield, sword, horseshoe, arrow.</summary>
        /// <summary>The icon for a profile: the four gunpowder-era profiles have their own, every other profile uses its class icon.</summary>
        public static Material IconMaterial(UnitProfile p, bool ink = false)
        {
            switch (p.Id)
            {
                case "musketeers": return IconByIndex(4, p.Id, ink);
                case "pike_shot": return IconByIndex(5, p.Id, ink);
                case "artillery": return IconByIndex(6, p.Id, ink);
                case "horse_archers": return IconByIndex(7, p.Id, ink);
                case "line": return IconByIndex(8, p.Id, ink);
                case "elephants": return IconByIndex(9, p.Id, ink);
                default: return IconMaterial(p.Class, ink);
            }
        }

        public static Material IconMaterial(UnitType type, bool ink = false)
        {
            int idx = type == UnitType.HeavyInfantry ? 0 : type == UnitType.Cavalry ? 1 : type == UnitType.Ranged ? 2 : 3;
            return IconByIndex(idx, type.ToString(), ink);
        }

        static Material IconByIndex(int idx, string name, bool ink = false)
        {
            var cache = ink ? _iconMatsInk : _iconMats;
            if (cache[idx] != null) return cache[idx];
            int s = KeepReadable ? 512 : 96;
            var px = new Color32[s * s];
            for (int y = 0; y < s; y++)
                for (int x = 0; x < s; x++)
                {
                    var p = new Vector2((x + 0.5f) / s * 2f - 1f, (y + 0.5f) / s * 2f - 1f);
                    float d; float detail = 1f;
                    switch (idx)
                    {
                        case 0: // shield with a boss
                            d = p.magnitude - 0.62f;
                            if (p.magnitude < 0.2f) detail = 0.35f;
                            else if (Mathf.Abs(p.magnitude - 0.42f) < 0.025f) detail = 0.55f;
                            break;
                        case 1: // horseshoe
                        {
                            d = Mathf.Abs(p.magnitude - 0.5f) - 0.15f;
                            if (p.y > 0.2f && Mathf.Abs(p.x) < 0.3f) d = Mathf.Max(d, 0.5f - Mathf.Abs(p.x) * 0.1f);
                            break;
                        }
                        case 2: // arrow
                        {
                            var tip = new Vector2(0.5f, 0.5f);
                            d = Mathf.Min(SegDist(p, new Vector2(-0.6f, -0.6f), tip) - 0.09f,
                                 Mathf.Min(SegDist(p, tip, new Vector2(0.05f, 0.5f)) - 0.09f, SegDist(p, tip, new Vector2(0.5f, 0.05f)) - 0.09f));
                            break;
                        }
                        case 4: // musket: long barrel, stock and a muzzle
                            d = Mathf.Min(SegDist(p, new Vector2(-0.5f, -0.45f), new Vector2(0.62f, 0.62f)) - 0.075f,
                                 Mathf.Min(SegDist(p, new Vector2(-0.62f, -0.3f), new Vector2(-0.22f, -0.62f)) - 0.14f, (p - new Vector2(0.66f, 0.66f)).magnitude - 0.1f));
                            break;
                        case 8: // line infantry: a musket over a rank of men
                            d = Mathf.Min(SegDist(p, new Vector2(-0.45f, -0.05f), new Vector2(0.6f, 0.62f)) - 0.07f,
                                 Mathf.Min(SegDist(p, new Vector2(-0.58f, 0.08f), new Vector2(-0.3f, -0.15f)) - 0.12f,
                                 Mathf.Min((p - new Vector2(-0.45f, -0.5f)).magnitude - 0.13f, Mathf.Min((p - new Vector2(0f, -0.5f)).magnitude - 0.13f, (p - new Vector2(0.45f, -0.5f)).magnitude - 0.13f))));
                            break;
                        case 5: // pike and shot: a pike with a leaf head, and a ball of shot
                            d = Mathf.Min(SegDist(p, new Vector2(-0.12f, -0.72f), new Vector2(-0.12f, 0.4f)) - 0.065f,
                                 Mathf.Min(SegDist(p, new Vector2(-0.12f, 0.42f), new Vector2(-0.12f, 0.78f)) - 0.14f, (p - new Vector2(0.38f, -0.32f)).magnitude - 0.2f));
                            break;
                        case 6: // artillery: a barrel on a wheel
                            d = Mathf.Min(SegDist(p, new Vector2(-0.5f, 0.12f), new Vector2(0.58f, 0.36f)) - 0.17f,
                                 Mathf.Abs((p - new Vector2(-0.02f, -0.28f)).magnitude - 0.34f) - 0.085f);
                            if ((p - new Vector2(-0.02f, -0.28f)).magnitude < 0.1f) d = Mathf.Min(d, 0f);
                            break;
                        case 7: // horse archer: a bow, its string and an arrow
                        {
                            var c = new Vector2(-0.2f, 0f);
                            d = Mathf.Abs((p - c).magnitude - 0.58f) - 0.075f;
                            if (p.x < c.x) d = Mathf.Max(d, c.x - p.x);
                            var arrowTip = new Vector2(0.66f, 0f);
                            d = Mathf.Min(d, Mathf.Min(SegDist(p, new Vector2(c.x, -0.58f), new Vector2(c.x, 0.58f)) - 0.035f,
                                 Mathf.Min(SegDist(p, new Vector2(-0.5f, 0f), arrowTip) - 0.055f, SegDist(p, arrowTip, new Vector2(0.4f, 0.2f)) - 0.07f)));
                            d = Mathf.Min(d, SegDist(p, arrowTip, new Vector2(0.4f, -0.2f)) - 0.07f);
                            break;
                        }
                        case 9: // war elephant: a big body, a head with a raised trunk and a tusk, four legs and a tower
                        {
                            d = SegDist(p, new Vector2(-0.45f, 0.0f), new Vector2(0.1f, 0.0f)) - 0.28f;
                            d = Mathf.Min(d, (p - new Vector2(0.38f, 0.12f)).magnitude - 0.2f);
                            d = Mathf.Min(d, SegDist(p, new Vector2(0.5f, 0.0f), new Vector2(0.66f, -0.52f)) - 0.075f);
                            d = Mathf.Min(d, SegDist(p, new Vector2(0.5f, -0.05f), new Vector2(0.72f, -0.18f)) - 0.04f);
                            d = Mathf.Min(d, Mathf.Min(SegDist(p, new Vector2(-0.5f, -0.2f), new Vector2(-0.5f, -0.68f)) - 0.085f, SegDist(p, new Vector2(-0.15f, -0.2f), new Vector2(-0.15f, -0.68f)) - 0.085f));
                            d = Mathf.Min(d, Mathf.Min(SegDist(p, new Vector2(0.05f, -0.2f), new Vector2(0.05f, -0.68f)) - 0.085f, SegDist(p, new Vector2(0.3f, -0.1f), new Vector2(0.3f, -0.68f)) - 0.085f));
                            d = Mathf.Min(d, SegDist(p, new Vector2(-0.38f, 0.4f), new Vector2(0.0f, 0.4f)) - 0.13f);
                            break;
                        }
                        default: // sword
                            d = Mathf.Min(SegDist(p, new Vector2(0, -0.45f), new Vector2(0, 0.7f)) - 0.11f,
                                 Mathf.Min(SegDist(p, new Vector2(-0.38f, -0.2f), new Vector2(0.38f, -0.2f)) - 0.09f, (p - new Vector2(0, -0.62f)).magnitude - 0.13f));
                            break;
                    }
                    const float aa = 0.025f, outline = 0.11f;
                    float fill = 1f - Smooth(-aa, aa, d);
                    float body = 1f - Smooth(outline - aa, outline + aa, d);
                    float a = Mathf.Max(fill, body);
                    // white shape (with optional grey detail) over a dark outline
                    float lum = Mathf.Lerp(0.12f, detail, fill);
                    if (ink)
                    {
                        // dark ink figure with no outline, for the light plate; grey detail becomes a lighter wash of the same ink
                        float wash = Mathf.Lerp(0.55f, 0.08f, Mathf.InverseLerp(0.3f, 1f, detail));
                        px[y * s + x] = new Color32((byte)((0.10f + wash * 0.18f) * 255), (byte)((0.065f + wash * 0.12f) * 255), (byte)((0.04f + wash * 0.08f) * 255), (byte)(fill * 255));
                    }
                    else
                    px[y * s + x] = new Color32((byte)(lum * 255), (byte)(lum * 255), (byte)(lum * 255), (byte)(a * 255));
                }
            var tex = new Texture2D(s, s, TextureFormat.RGBA32, true) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear, name = "Icon " + name };
            tex.SetPixels32(px);
            tex.Apply(true, !KeepReadable);
            return cache[idx] = TextureMaterial(tex);
        }

        static readonly Material[] _badgeMats = new Material[6];

        /// <summary>
        /// Small round badge for a pending order, shown on the token: a coloured disc with a white glyph.
        /// Shape differs per order as well as colour (colour-blind rule): arrow, sword, double chevron, shield, back arrow, flag.
        /// </summary>
        public static Material OrderBadgeMaterial(OrderType type)
        {
            int idx = (int)type;
            if (idx < 0 || idx >= _badgeMats.Length) idx = 0;
            if (_badgeMats[idx] != null) return _badgeMats[idx];
            const int s = 80;
            Color disc;
            switch (type)
            {
                case OrderType.Attack: disc = new Color(0.75f, 0.17f, 0.13f); break;
                case OrderType.Charge: disc = new Color(0.90f, 0.48f, 0.08f); break;
                case OrderType.Hold: disc = new Color(0.34f, 0.38f, 0.46f); break;
                case OrderType.Withdraw: disc = new Color(0.20f, 0.52f, 0.60f); break;
                case OrderType.Rally: disc = new Color(0.25f, 0.60f, 0.28f); break;
                default: disc = new Color(0.28f, 0.40f, 0.68f); break; // move
            }
            var px = new Color32[s * s];
            for (int y = 0; y < s; y++)
                for (int x = 0; x < s; x++)
                {
                    var p = new Vector2((x + 0.5f) / s * 2f - 1f, (y + 0.5f) / s * 2f - 1f);
                    float r = p.magnitude;
                    float cover = 1f - Smooth(0.90f, 0.98f, r);
                    float rim = Smooth(0.80f, 0.88f, r);
                    float d = GlyphDistance(type, p);
                    float glyph = 1f - Smooth(-0.03f, 0.03f, d);
                    var c = Color.Lerp(disc, new Color(0.1f, 0.07f, 0.05f), rim);
                    c = Color.Lerp(c, Color.white, glyph);
                    px[y * s + x] = new Color32((byte)(c.r * 255), (byte)(c.g * 255), (byte)(c.b * 255), (byte)(cover * 255));
                }
            var tex = new Texture2D(s, s, TextureFormat.RGBA32, true) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear, name = "Order badge " + type };
            tex.SetPixels32(px);
            tex.Apply(true, !KeepReadable);
            return _badgeMats[idx] = TextureMaterial(tex);
        }

        static float GlyphDistance(OrderType type, Vector2 p)
        {
            const float t = 0.10f;
            switch (type)
            {
                case OrderType.Attack: // sword
                    return Mathf.Min(SegDist(p, new Vector2(0, -0.30f), new Vector2(0, 0.55f)) - t,
                           Mathf.Min(SegDist(p, new Vector2(-0.30f, -0.12f), new Vector2(0.30f, -0.12f)) - t * 0.9f, (p - new Vector2(0, -0.45f)).magnitude - 0.11f));
                case OrderType.Charge: // double chevron pointing up
                    return Mathf.Min(Mathf.Min(SegDist(p, new Vector2(-0.38f, -0.05f), new Vector2(0, 0.30f)) - t * 0.9f, SegDist(p, new Vector2(0.38f, -0.05f), new Vector2(0, 0.30f)) - t * 0.9f),
                           Mathf.Min(SegDist(p, new Vector2(-0.38f, -0.40f), new Vector2(0, -0.05f)) - t * 0.9f, SegDist(p, new Vector2(0.38f, -0.40f), new Vector2(0, -0.05f)) - t * 0.9f));
                case OrderType.Hold: // shield
                    return Mathf.Min(Mathf.Abs(p.magnitude - 0.40f) - 0.07f, p.magnitude - 0.13f);
                case OrderType.Withdraw: // arrow pointing back (down)
                    return Mathf.Min(SegDist(p, new Vector2(0, 0.45f), new Vector2(0, -0.40f)) - t,
                           Mathf.Min(SegDist(p, new Vector2(0, -0.45f), new Vector2(-0.30f, -0.12f)) - t, SegDist(p, new Vector2(0, -0.45f), new Vector2(0.30f, -0.12f)) - t));
                case OrderType.Rally: // flag
                    return Mathf.Min(SegDist(p, new Vector2(-0.28f, -0.50f), new Vector2(-0.28f, 0.50f)) - t * 0.8f,
                           Mathf.Min(SegDist(p, new Vector2(-0.28f, 0.42f), new Vector2(0.42f, 0.22f)) - t, SegDist(p, new Vector2(0.42f, 0.22f), new Vector2(-0.28f, 0.0f)) - t));
                default: // move: arrow pointing up
                    return Mathf.Min(SegDist(p, new Vector2(0, -0.45f), new Vector2(0, 0.40f)) - t,
                           Mathf.Min(SegDist(p, new Vector2(0, 0.45f), new Vector2(-0.30f, 0.12f)) - t, SegDist(p, new Vector2(0, 0.45f), new Vector2(0.30f, 0.12f)) - t));
            }
        }

        /// <summary>A disc (or a regular polygon if few segments) with planar UVs, so a texture sits across it.</summary>
        public static Mesh TexturedCircle(float radius, Color color, int segments = 40)
        {
            var v = new Vector3[segments + 1];
            var uv = new Vector2[segments + 1];
            v[0] = Vector3.zero; uv[0] = new Vector2(0.5f, 0.5f);
            for (int i = 0; i < segments; i++)
            {
                float a = Mathf.PI * 2f * i / segments;
                v[i + 1] = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f) * radius;
                uv[i + 1] = new Vector2(Mathf.Cos(a) * 0.5f + 0.5f, Mathf.Sin(a) * 0.5f + 0.5f);
            }
            var t = new int[segments * 3];
            for (int i = 0; i < segments; i++) { t[i * 3] = 0; t[i * 3 + 1] = (i + 1) % segments + 1; t[i * 3 + 2] = i + 1; }
            var cols = new Color[v.Length];
            for (int i = 0; i < cols.Length; i++) cols[i] = color;
            var m = new Mesh { vertices = v, uv = uv, triangles = t, colors = cols };
            m.RecalculateBounds();
            return m;
        }

        // ------------------------------------------------------------------ parchment UI skin (IMGUI)

        static Texture2D MakePanelTexture(Color fill, Color border, float alpha, bool bevel)
        {
            const int s = 48;
            var px = new Color32[s * s];
            for (int y = 0; y < s; y++)
                for (int x = 0; x < s; x++)
                {
                    int edge = Mathf.Min(Mathf.Min(x, s - 1 - x), Mathf.Min(y, s - 1 - y));
                    float noise = Fbm(x * 0.15f, y * 0.15f, 81, 3);
                    float k = 0.94f + 0.10f * noise + 0.03f * (Hash(x, y, 83) - 0.5f);
                    var c = new Color(fill.r * k, fill.g * k, fill.b * k, alpha);
                    if (edge <= 1) c = new Color(border.r, border.g, border.b, 1f);
                    else if (edge == 2 || edge == 3) c = Color.Lerp(c, border, 0.18f);
                    else if (bevel && edge == 4) c = Color.Lerp(c, Color.white, 0.25f);
                    px[y * s + x] = c;
                }
            var tex = new Texture2D(s, s, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            tex.SetPixels32(px);
            tex.Apply();
            return tex;
        }

        static Texture2D _panel, _btn, _btnHover, _btnActive, _field;

        /// <summary>Light parchment with an ink border, for text input fields.</summary>
        public static Texture2D FieldTexture => _field != null ? _field : (_field = MakePanelTexture(new Color(0.98f, 0.95f, 0.86f), Ink, 1f, false));
        static Font _serif;

        public static Font Serif
        {
            get
            {
                if (_serif == null) _serif = Resources.Load<Font>("Fonts/EBGaramond"); // bundled (SIL OFL): the body serif
                if (_serif == null)
                    _serif = Font.CreateDynamicFontFromOSFont(new[] { "Georgia", "Palatino Linotype", "Book Antiqua", "Cambria", "Times New Roman", "Serif" }, 18);
                return _serif;
            }
        }

        static Font _titleFont;

        /// <summary>The carved-feel title face (Cinzel, SIL OFL), or the body serif when the file is missing.</summary>
        public static Font TitleFont => _titleFont != null ? _titleFont : (_titleFont = Resources.Load<Font>("Fonts/Cinzel") ?? Serif);

        public static void ApplySkin(GUIStyle box, GUIStyle button, params GUIStyle[] labels)
        {
            if (_panel == null)
            {
                _panel = MakePanelTexture(Parchment, Ink, 0.985f, false);
                _btn = MakePanelTexture(new Color(0.80f, 0.69f, 0.48f), Ink, 1f, true);
                _btnHover = MakePanelTexture(new Color(0.90f, 0.79f, 0.55f), Ink, 1f, true);
                _btnActive = MakePanelTexture(new Color(0.66f, 0.55f, 0.37f), Ink, 1f, false);
            }
            var border = new RectOffset(8, 8, 8, 8);
            box.normal.background = _panel; box.border = border; box.padding = new RectOffset(8, 8, 8, 8);
            button.normal.background = _btn; button.hover.background = _btnHover; button.active.background = _btnActive;
            button.focused.background = _btnHover;
            button.onNormal.background = _btnActive; button.onHover.background = _btnActive; button.onActive.background = _btnActive;
            button.border = border;
            foreach (var st in new[] { button.normal, button.hover, button.active, button.focused, button.onNormal, button.onHover, button.onActive })
                st.textColor = Ink;
            button.font = Serif;
            button.fontStyle = FontStyle.Bold;
            foreach (var l in labels)
            {
                l.font = Serif;
                l.normal.textColor = Ink;
            }
        }
    }
}
