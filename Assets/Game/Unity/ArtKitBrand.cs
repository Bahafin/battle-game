using BattleGame.Core.Rules;
using UnityEngine;

namespace BattleGame.UnityView
{
    /// <summary>
    /// The app icon and launch-screen artwork, painted in code with the same palette as the game (parchment, ink, wood,
    /// gold and red counters). Procedural and deterministic, so the files can be regenerated at any size. The editor tool
    /// (Battle Game > Make Icon And Splash) writes them to Assets/Game/Art/Brand and wires them into the player settings.
    /// </summary>
    public static partial class ArtKit
    {
        /// <summary>Set before the first counter or icon is made if their textures must stay readable (the brand tool does).</summary>
        public static bool KeepReadable;

        static Color Over(Color under, Color over, float a) => Color.Lerp(under, over, Mathf.Clamp01(a));

        static Color SampleTex(Texture2D t, float u, float v) => t.GetPixelBilinear(u, v);

        // flat-top hexagon distance (in units of the circumradius): negative inside
        static float HexDist(float dx, float dy)
        {
            dx = Mathf.Abs(dx); dy = Mathf.Abs(dy);
            return Mathf.Max(dy, dx * 0.8660254f + dy * 0.5f) - 0.8660254f;
        }

        /// <summary>Draws the emblem (a painted hexagon with a river, a gold and a red counter) centred at (cx, cy) with circumradius r pixels.</summary>
        static void PaintEmblem(Color32[] px, int w, int h, float cx, float cy, float r, bool withShadow)
        {
            var counterTex = (Texture2D)CounterMaterial().mainTexture;
            var swordTex = (Texture2D)IconMaterial(UnitType.Infantry).mainTexture;
            var shieldTex = (Texture2D)IconMaterial(UnitType.HeavyInfantry).mainTexture;
            var gold = new Color(0.90f, 0.66f, 0.14f);
            var red = new Color(0.78f, 0.17f, 0.14f);
            float rc = r * 0.34f;
            var goldAt = new Vector2(cx - r * 0.33f, cy - r * 0.20f);
            var redAt = new Vector2(cx + r * 0.33f, cy + r * 0.20f);

            int x0 = Mathf.Max(0, Mathf.FloorToInt(cx - r * 1.2f)), x1 = Mathf.Min(w - 1, Mathf.CeilToInt(cx + r * 1.2f));
            int y0 = Mathf.Max(0, Mathf.FloorToInt(cy - r * 1.2f)), y1 = Mathf.Min(h - 1, Mathf.CeilToInt(cy + r * 1.2f));
            for (int y = y0; y <= y1; y++)
                for (int x = x0; x <= x1; x++)
                {
                    float nx = (x - cx) / r, ny = (y - cy) / r;
                    var c = (Color)px[y * w + x];

                    float d = HexDist(nx, ny);
                    float aa = 1.5f / r;

                    // soft drop shadow of the whole hexagon
                    if (withShadow)
                    {
                        float sd = HexDist(nx - 0.02f, ny + 0.035f);
                        c = Over(c, new Color(0, 0, 0, 1), 0.45f * (1f - Smooth(0f, 0.08f, sd)));
                    }

                    // outer ink line, then a parchment rim, then the painted ground
                    float inkOuter = 1f - Smooth(0.045f - aa, 0.045f + aa, d);
                    if (inkOuter > 0f) c = Over(c, Ink, inkOuter);
                    float rim = 1f - Smooth(-aa, aa, d);
                    if (rim > 0f)
                    {
                        float paper = 0.92f + 0.08f * Fbm(x * 0.02f, y * 0.02f, 7, 3);
                        c = Over(c, new Color(Parchment.r * paper, Parchment.g * paper, Parchment.b * paper), rim);
                    }
                    float field = 1f - Smooth(-0.075f - aa, -0.075f + aa, d);
                    if (field > 0f)
                    {
                        // painted plain with brush streaks
                        float m = Fbm(x * 0.012f, y * 0.012f, 3, 4);
                        float stroke = Fbm(x * 0.05f, y * 0.4f, 5, 2) - 0.5f;
                        float k = 0.95f + 0.2f * m + 0.14f * stroke;
                        var g = new Color(Plain.r * k, Plain.g * k, Plain.b * k);
                        // a river running corner to corner
                        float riverD = Mathf.Abs((nx * 0.5f + ny * 0.866f) + 0.58f + 0.05f * Mathf.Sin(nx * 7f)) - 0.085f;
                        float river = 1f - Smooth(-0.02f, 0.02f, riverD);
                        var water = new Color(River.r * (0.93f + 0.12f * m), River.g * (0.93f + 0.12f * m), River.b * (0.93f + 0.12f * m));
                        g = Over(g, water, river);
                        // thin inner ink line
                        float inner = 1f - Smooth(0.006f, 0.014f, Mathf.Abs(d + 0.075f));
                        g = Over(g, Ink, inner * 0.7f);
                        c = Over(c, g, field);
                    }

                    // counters: shadow, wooden disc tinted by side colour, then the vector icon
                    for (int i = 0; i < 2; i++)
                    {
                        var at = i == 0 ? goldAt : redAt;
                        var tint = i == 0 ? gold : red;
                        float dxp = x - at.x, dyp = y - at.y;
                        float dist = Mathf.Sqrt(dxp * dxp + dyp * dyp) / rc;
                        float sdist = Mathf.Sqrt((dxp - rc * 0.08f) * (dxp - rc * 0.08f) + (dyp + rc * 0.12f) * (dyp + rc * 0.12f)) / rc;
                        c = Over(c, new Color(0, 0, 0, 1), 0.5f * (1f - Smooth(0.85f, 1.12f, sdist)));
                        if (dist < 1.2f)
                        {
                            // outline ring then the disc
                            float ring = 1f - Smooth(1.0f - 2f / rc, 1.0f + 2f / rc, dist);
                            c = Over(c, new Color(0.08f, 0.05f, 0.04f), ring);
                            if (dist < 0.93f)
                            {
                                var t = SampleTex(counterTex, dxp / (rc * 1.0f) * 0.5f + 0.5f, dyp / (rc * 1.0f) * 0.5f + 0.5f);
                                var body = new Color(t.r * tint.r, t.g * tint.g, t.b * tint.b);
                                c = Over(c, body, t.a * (1f - Smooth(0.9f, 0.93f, dist)));
                            }
                            float iu = dxp / (rc * 1.7f) + 0.5f, iv = dyp / (rc * 1.7f) + 0.5f;
                            if (iu > 0f && iu < 1f && iv > 0f && iv < 1f)
                            {
                                var ic = SampleTex(i == 0 ? swordTex : shieldTex, iu, iv);
                                c = Over(c, new Color(ic.r, ic.g, ic.b), ic.a);
                            }
                        }
                    }
                    px[y * w + x] = (Color32)c;
                }
        }

        static void FillWood(Color32[] px, int w, int h, float darken)
        {
            // tile the table texture's procedural look, then add a vignette
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    float grain = Mathf.Sin(y * 0.30f + Fbm(x * 0.006f, y * 0.03f, 61, 3) * 14f) * 0.5f + 0.5f;
                    float k = (0.72f + 0.22f * grain + 0.05f * (Hash(x, y, 63) - 0.5f)) * darken;
                    px[y * w + x] = (Color32)new Color(Table.r * k * 1.25f, Table.g * k * 1.2f, Table.b * k * 1.15f, 1f);
                }
        }

        /// <summary>The square app icon: opaque, no rounded corners (the operating system rounds them).</summary>
        public static Texture2D BuildIconTexture(int size)
        {
            var px = new Color32[size * size];
            FillWood(px, size, size, 1.0f);
            // soft vignette
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float dx = (x - size / 2f) / (size / 2f), dy = (y - size / 2f) / (size / 2f);
                    float v = 1f - 0.35f * Smooth(0.55f, 1.35f, Mathf.Sqrt(dx * dx + dy * dy));
                    var c = (Color)px[y * size + x];
                    px[y * size + x] = (Color32)new Color(c.r * v, c.g * v, c.b * v, 1f);
                }
            PaintEmblem(px, size, size, size / 2f, size / 2f, size * 0.40f, withShadow: true);
            var tex = new Texture2D(size, size, TextureFormat.RGB24, false) { name = "App icon" };
            tex.SetPixels32(px);
            tex.Apply();
            return tex;
        }

        /// <summary>
        /// Android adaptive icon layers: a wooden background and the emblem on a transparent foreground. The launcher crops the
        /// layers to its own shape (circle, squircle, ...) and keeps only the middle 66%, so the emblem is drawn small enough to survive that.
        /// </summary>
        public static void BuildAdaptiveLayers(int size, out Texture2D background, out Texture2D foreground)
        {
            var bg = new Color32[size * size];
            FillWood(bg, size, size, 1.0f);
            background = new Texture2D(size, size, TextureFormat.RGB24, false) { name = "Adaptive background" };
            background.SetPixels32(bg);
            background.Apply();

            var fg = new Color32[size * size]; // all transparent
            PaintEmblem(fg, size, size, size / 2f, size / 2f, size * 0.30f, withShadow: true);
            foreground = new Texture2D(size, size, TextureFormat.RGBA32, false) { name = "Adaptive foreground" };
            foreground.SetPixels32(fg);
            foreground.Apply();
        }

        /// <summary>A launch image: the emblem on the wooden table, centred, with room around it for any screen shape.</summary>
        public static Texture2D BuildSplashTexture(int width, int height)
        {
            var px = new Color32[width * height];
            FillWood(px, width, height, 0.9f);
            for (int y = 0; y < height; y++)
                for (int x = 0; x < width; x++)
                {
                    float dx = (x - width / 2f) / (width / 2f), dy = (y - height / 2f) / (height / 2f);
                    float v = 1f - 0.4f * Smooth(0.35f, 1.4f, Mathf.Sqrt(dx * dx + dy * dy));
                    var c = (Color)px[y * width + x];
                    px[y * width + x] = (Color32)new Color(c.r * v, c.g * v, c.b * v, 1f);
                }
            PaintEmblem(px, width, height, width / 2f, height / 2f, Mathf.Min(width, height) * 0.30f, withShadow: true);
            var tex = new Texture2D(width, height, TextureFormat.RGB24, false) { name = "Launch image" };
            tex.SetPixels32(px);
            tex.Apply();
            return tex;
        }
    }
}
