using System;
using System.Collections.Generic;
using UnityEngine;

namespace OneGodArmy
{
    /// <summary>
    /// Generates the placeholder art kit (shaded shapes, glows, UI frames) at runtime.
    /// Shapes are drawn in grayscale with a dark outline and soft top-light shading, then tinted per use,
    /// which keeps a consistent stylized cartoon look. Replace with final art by swapping sprites in VisualSpec / UITheme.
    /// </summary>
    public static class SpriteFactory
    {
        static readonly Dictionary<string, Sprite> cache = new Dictionary<string, Sprite>();

        public enum Shape { Circle, Box, Triangle, Diamond, Star, Capsule, Crescent, Ring, Teardrop, Trapezoid }

        delegate float Sdf(float x, float y);

        public static Sprite Get(string key) => cache.TryGetValue(key, out var s) && s != null ? s : null;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => cache.Clear();

        // ------------------------------------------------------------ world shapes

        public static Sprite Shaded(Shape shape, float outline = 0.07f) => Cached($"shaded_{shape}_{outline}", () => Render(128, SdfFor(shape), outline, true, 100));
        public static Sprite Flat(Shape shape) => Cached($"flat_{shape}", () => Render(128, SdfFor(shape), 0f, false, 100));
        public static Sprite Circle => Flat(Shape.Circle);
        /// <summary>Fully opaque white pixel sprite for dims and solid fills.</summary>
        public static Sprite Solid => Cached("solid", () =>
        {
            var t = new Texture2D(4, 4, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
            var px = new Color[16];
            for (int i = 0; i < 16; i++) px[i] = Color.white;
            t.SetPixels(px); t.Apply(false, true);
            return Sprite.Create(t, new Rect(0, 0, 4, 4), new Vector2(0.5f, 0.5f), 4);
        });
        public static Sprite ShadedCircle => Shaded(Shape.Circle);

        public static Sprite Glow => Cached("glow", () =>
        {
            return Make(128, 100, (u, v) =>
            {
                float d = Mathf.Sqrt(u * u + v * v);
                float a = Mathf.Clamp01(1f - d);
                a = a * a * (3 - 2 * a);
                return new Color(1, 1, 1, a * a);
            }, Vector4.zero);
        });

        public static Sprite SoftDot => Cached("softdot", () => Make(32, 100, (u, v) =>
        {
            float d = Mathf.Sqrt(u * u + v * v);
            float a = Mathf.Clamp01(1f - d);
            return new Color(1, 1, 1, Mathf.Pow(a, 1.5f));
        }, Vector4.zero));

        public static Sprite Shadow => Cached("shadow", () => Make(128, 100, (u, v) =>
        {
            float d = Mathf.Sqrt(u * u + v * v);
            float a = Mathf.Clamp01((1f - d) * 2.2f);
            return new Color(0, 0, 0, a * 0.55f);
        }, Vector4.zero));

        public static Sprite RingSprite => Cached("ring", () => Make(128, 100, (u, v) =>
        {
            float d = Mathf.Abs(Mathf.Sqrt(u * u + v * v) - 0.85f);
            float a = Mathf.Clamp01(1f - d / 0.12f);
            return new Color(1, 1, 1, a * a);
        }, Vector4.zero));

        public static Sprite Spark => Cached("spark", () => Make(64, 100, (u, v) =>
        {
            float a = Mathf.Clamp01(1f - Mathf.Abs(u) * 6f) * Mathf.Clamp01(1f - Mathf.Abs(v)) + Mathf.Clamp01(1f - Mathf.Abs(v) * 6f) * Mathf.Clamp01(1f - Mathf.Abs(u));
            float core = Mathf.Clamp01(1f - Mathf.Sqrt(u * u + v * v) * 2.5f);
            return new Color(1, 1, 1, Mathf.Clamp01(a * 0.8f + core));
        }, Vector4.zero));

        public static Texture2D LineTexture => Cached("line", () => Make(64, 100, (u, v) =>
        {
            float a = Mathf.Clamp01(1f - Mathf.Abs(v));
            return new Color(1, 1, 1, Mathf.Pow(a, 1.6f));
        }, Vector4.zero)).texture;

        // ------------------------------------------------------------ UI kit

        /// <summary>Rounded rectangle, 9-sliced. style: 0 = flat fill, 1 = glossy button, 2 = panel with inner bevel, 3 = outline only.</summary>
        public static Sprite UIRound(int radius = 28, int style = 0)
        {
            return Cached($"ui_{radius}_{style}", () =>
            {
                int size = radius * 2 + 16;
                var tex = new Texture2D(size, size, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear, name = $"ui_{radius}_{style}" };
                var px = new Color[size * size];
                float half = size / 2f;
                for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float px0 = x + 0.5f - half, py0 = y + 0.5f - half;
                    float d = RoundBox(px0, py0, half - 1f, half - 1f, radius);
                    float a = Mathf.Clamp01(0.5f - d);
                    float t = (float)y / size; // 0 bottom, 1 top
                    Color c = Color.white;
                    switch (style)
                    {
                        case 1: // glossy 3D button: dark rim, deep bottom lip, bright top bevel and a soft gloss band
                        {
                            float rim = Mathf.Clamp01(1f - Mathf.Abs(d + 2f) / 2.2f);
                            float shade = Mathf.Lerp(0.8f, 1.02f, Smooth(0.1f, 0.8f, t));
                            // bottom lip: the button's side, seen from above
                            float lip = 1f - Smooth(11f, 15f, y);
                            shade = Mathf.Lerp(shade, 0.5f, lip);
                            // light line just above the lip
                            shade += Mathf.Clamp01(1f - Mathf.Abs(y - 16f) / 1.5f) * 0.08f * (d < -3f ? 1f : 0f);
                            // top inner bevel
                            float bevel = Mathf.Clamp01(1f - Mathf.Abs(d + 4.5f) / 2f) * Smooth(0.5f, 0.9f, t);
                            shade += bevel * 0.22f;
                            float gloss = d < -6f ? 0.14f * Smooth(0.58f, 0.7f, t) : 0f;
                            float v = Mathf.Clamp01(shade + gloss);
                            v = Mathf.Lerp(v, 0.22f, rim * 0.85f);
                            c = new Color(v, v, v, a);
                            break;
                        }
                        case 2: // panel: inner bevel highlight near top edge, darker toward bottom
                        {
                            float inner = Mathf.Clamp01(1f - Mathf.Abs(d + 6f) / 3f);
                            float v = Mathf.Lerp(0.82f, 1f, t);
                            v = Mathf.Clamp01(v + inner * 0.25f * t);
                            c = new Color(v, v, v, a);
                            break;
                        }
                        case 3: // outline
                        {
                            float ring = Mathf.Clamp01(1f - Mathf.Abs(d + 3f) / 3f);
                            c = new Color(1, 1, 1, ring * a);
                            break;
                        }
                        default:
                            c = new Color(1, 1, 1, a);
                            break;
                    }
                    px[y * size + x] = c;
                }
                tex.SetPixels(px);
                tex.Apply(false, true);
                int b = radius + 4;
                return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100, 0, SpriteMeshType.FullRect, new Vector4(b, b, b, b));
            });
        }

        public static Sprite VerticalGradient => Cached("vgrad", () => Make(16, 100, (u, v) => new Color(1, 1, 1, (v + 1) * 0.5f), Vector4.zero, 64));

        public static Sprite RadialVignette => Cached("vignette", () => Make(128, 100, (u, v) =>
        {
            float d = Mathf.Sqrt(u * u + v * v);
            return new Color(0, 0, 0, Smooth(0.6f, 1.45f, d));
        }, Vector4.zero));

        // ------------------------------------------------------------ helpers

        /// <summary>GLSL-style smoothstep (Mathf.SmoothStep interpolates between its first two arguments instead).</summary>
        static float Smooth(float e0, float e1, float x)
        {
            float t = Mathf.Clamp01((x - e0) / (e1 - e0));
            return t * t * (3f - 2f * t);
        }

        static Sprite Cached(string key, Func<Sprite> build)
        {
            if (cache.TryGetValue(key, out var s) && s != null) return s;
            s = build();
            cache[key] = s;
            return s;
        }

        static Sprite Make(int size, float ppu, Func<float, float, Color> f, Vector4 border, int height = -1)
        {
            int h = height > 0 ? height : size;
            var tex = new Texture2D(size, h, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            var px = new Color[size * h];
            for (int y = 0; y < h; y++)
            for (int x = 0; x < size; x++)
            {
                float u = (x + 0.5f) / size * 2f - 1f;
                float v = (y + 0.5f) / h * 2f - 1f;
                px[y * size + x] = f(u, v);
            }
            tex.SetPixels(px);
            tex.Apply(false, true);
            return Sprite.Create(tex, new Rect(0, 0, size, h), new Vector2(0.5f, 0.5f), ppu * size / 128f, 0, SpriteMeshType.FullRect, border);
        }

        static Sprite Render(int size, Sdf sdf, float outline, bool shaded, float ppu)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            var px = new Color[size * size];
            float aa = 1.5f / size;
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float u = (x + 0.5f) / size * 2f - 1f;
                float v = (y + 0.5f) / size * 2f - 1f;
                float d = sdf(u, v);
                float a = Mathf.Clamp01(0.5f - d / aa);
                float val = 1f;
                if (shaded)
                {
                    // top light, darker bottom, a soft highlight blob near the upper left
                    val = Mathf.Lerp(0.72f, 1f, (v + 1f) * 0.5f);
                    float hx = u + 0.3f, hy = v - 0.45f;
                    float hl = Mathf.Clamp01(1f - Mathf.Sqrt(hx * hx + hy * hy) / 0.45f);
                    val = Mathf.Clamp01(val + hl * hl * 0.25f);
                    // inner rim light
                    float rim = Mathf.Clamp01(1f - Mathf.Abs(d + outline * 1.6f) / (outline * 0.8f + 0.0001f));
                    val = Mathf.Clamp01(val + rim * 0.08f * (v > 0 ? 1 : 0));
                }
                if (outline > 0f)
                {
                    float o = Mathf.Clamp01(0.5f - (d + outline) / aa); // 1 well inside the outline band
                    val = Mathf.Lerp(0.22f, val, o);
                }
                px[y * size + x] = new Color(val, val, val, a);
            }
            tex.SetPixels(px);
            tex.Apply(false, true);
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), ppu * size / 128f, 0, SpriteMeshType.FullRect);
        }

        static Sdf SdfFor(Shape s) => s switch
        {
            Shape.Circle => (x, y) => Mathf.Sqrt(x * x + y * y) - 0.94f,
            Shape.Box => (x, y) => RoundBox(x, y, 0.94f, 0.94f, 0.25f),
            Shape.Capsule => (x, y) => RoundBox(x, y, 0.6f, 0.94f, 0.58f),
            Shape.Triangle => Triangle,
            Shape.Diamond => (x, y) => (Mathf.Abs(x) * 0.95f + Mathf.Abs(y) * 0.62f) - 0.62f,
            Shape.Star => Star,
            Shape.Crescent => (x, y) => Mathf.Max(Mathf.Sqrt(x * x + y * y) - 0.92f, -(Mathf.Sqrt((x - 0.38f) * (x - 0.38f) + (y - 0.2f) * (y - 0.2f)) - 0.75f)),
            Shape.Ring => (x, y) => Mathf.Abs(Mathf.Sqrt(x * x + y * y) - 0.78f) - 0.15f,
            Shape.Teardrop => (x, y) =>
            {
                float c = Mathf.Sqrt(x * x + (y + 0.35f) * (y + 0.35f)) - 0.58f;
                float t = Triangle(x * 1.05f, (y - 0.15f) * 1.1f);
                return Mathf.Min(c, t);
            },
            Shape.Trapezoid => (x, y) => Trapezoid(x, y, 0.92f, 0.5f, 0.92f),
            _ => (x, y) => Mathf.Sqrt(x * x + y * y) - 0.94f,
        };

        static float Trapezoid(float x, float y, float r1, float r2, float he)
        {
            // r1 = bottom half width, r2 = top half width
            x = Mathf.Abs(x);
            var k1 = new Vector2(r2, he);
            var k2 = new Vector2(r2 - r1, 2f * he);
            var p = new Vector2(x, y);
            var ca = new Vector2(x - Mathf.Min(x, y < 0f ? r1 : r2), Mathf.Abs(y) - he);
            var cb = p - k1 + k2 * Mathf.Clamp01(Vector2.Dot(k1 - p, k2) / k2.sqrMagnitude);
            float sgn = (cb.x < 0f && ca.y < 0f) ? -1f : 1f;
            return sgn * Mathf.Sqrt(Mathf.Min(ca.sqrMagnitude, cb.sqrMagnitude));
        }

        static float RoundBox(float x, float y, float hx, float hy, float r)
        {
            float qx = Mathf.Abs(x) - hx + r, qy = Mathf.Abs(y) - hy + r;
            float outside = new Vector2(Mathf.Max(qx, 0), Mathf.Max(qy, 0)).magnitude;
            return outside + Mathf.Min(Mathf.Max(qx, qy), 0) - r;
        }

        static float Triangle(float x, float y)
        {
            // isoceles triangle pointing up, base at y=-0.9, apex at y=0.94
            const float k = 1.7320508f;
            x = Mathf.Abs(x) * 1.0f;
            y = y * 0.894f + 0.257f;
            float px = x, py = y;
            px = Mathf.Abs(px) - 1f * 0.95f;
            py = py + 0.95f / k;
            if (px + k * py > 0f)
            {
                float nx = (px - k * py) / 2f, ny = (-k * px - py) / 2f;
                px = nx; py = ny;
            }
            px -= Mathf.Clamp(px, -2f * 0.95f, 0f);
            return -new Vector2(px, py).magnitude * Mathf.Sign(py);
        }

        static float Star(float x, float y)
        {
            float a = Mathf.Atan2(y, x);
            float r = Mathf.Sqrt(x * x + y * y);
            float k = Mathf.Cos(Mathf.Repeat(a + Mathf.PI / 2f, 2f * Mathf.PI / 5f) - Mathf.PI / 5f);
            float target = Mathf.Lerp(0.45f, 0.95f, Mathf.Pow(Mathf.Abs(k), 6f));
            return r - target;
        }

        // ------------------------------------------------------------ backgrounds

        public static Sprite Gradient(Color top, Color bottom, int h = 256)
        {
            var key = $"grad_{ColorUtility.ToHtmlStringRGBA(top)}_{ColorUtility.ToHtmlStringRGBA(bottom)}";
            return Cached(key, () =>
            {
                var tex = new Texture2D(4, h, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
                var px = new Color[4 * h];
                for (int y = 0; y < h; y++)
                {
                    var c = Color.Lerp(bottom, top, Mathf.SmoothStep(0, 1, (float)y / (h - 1)));
                    for (int x = 0; x < 4; x++) px[y * 4 + x] = c;
                }
                tex.SetPixels(px);
                tex.Apply(false, true);
                return Sprite.Create(tex, new Rect(0, 0, 4, h), new Vector2(0.5f, 0.5f), 4, 0, SpriteMeshType.FullRect);
            });
        }

        /// <summary>Marble/stone arena floor with tiles, cracks and noise.</summary>
        public static Sprite ArenaFloor(Color a, Color b, Color accent, int seed)
        {
            var key = $"floor_{ColorUtility.ToHtmlStringRGB(a)}_{ColorUtility.ToHtmlStringRGB(b)}_{seed}";
            return Cached(key, () =>
            {
                const int w = 256, h = 512;
                var tex = new Texture2D(w, h, TextureFormat.RGBA32, true) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
                var px = new Color[w * h];
                float tile = 32f;
                var rnd = new System.Random(seed);
                float ox = rnd.Next(0, 1000), oy = rnd.Next(0, 1000);
                for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    float row = Mathf.Floor(y / tile);
                    float xo = x + (row % 2) * tile * 0.5f;
                    float tx = xo % tile, ty = y % tile;
                    float edge = Mathf.Min(Mathf.Min(tx, tile - tx), Mathf.Min(ty, tile - ty));
                    float grout = Mathf.Clamp01(1f - edge / 2.2f);
                    float n = Mathf.PerlinNoise((x + ox) * 0.03f, (y + oy) * 0.03f);
                    float n2 = Mathf.PerlinNoise((x + ox) * 0.12f, (y + oy) * 0.12f);
                    float tileVar = Mathf.PerlinNoise(Mathf.Floor(xo / tile) * 3.1f + ox, row * 2.7f + oy);
                    var c = Color.Lerp(a, b, n * 0.6f + tileVar * 0.4f);
                    c = Color.Lerp(c, c * 1.12f, n2 * 0.3f);
                    // marble veins
                    float vein = Mathf.Abs(Mathf.Sin((x + y * 0.6f) * 0.05f + n * 6f));
                    c = Color.Lerp(c, accent, Mathf.Clamp01(1f - vein * 12f) * 0.12f);
                    // bevel: light top-left edges, dark bottom-right
                    float bevelL = Mathf.Clamp01(1f - tx / 3f) + Mathf.Clamp01(1f - (tile - ty) / 3f);
                    float bevelD = Mathf.Clamp01(1f - (tile - tx) / 3f) + Mathf.Clamp01(1f - ty / 3f);
                    c = c * (1f + bevelL * 0.08f - bevelD * 0.12f);
                    c = Color.Lerp(c, c * 0.55f, grout);
                    // vignette toward the side edges
                    float side = Mathf.Abs((x + 0.5f) / w * 2f - 1f);
                    c = Color.Lerp(c, c * 0.7f, Smooth(0.7f, 1f, side));
                    c.a = 1f;
                    px[y * w + x] = c;
                }
                tex.SetPixels(px);
                tex.Apply(true, true);
                return Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 256f / 10f, 0, SpriteMeshType.FullRect);
            });
        }

        public static Sprite Cloud => Cached("cloud", () => Make(128, 100, (u, v) =>
        {
            float d = 10f;
            d = Mathf.Min(d, Blob(u, v, -0.45f, -0.15f, 0.4f));
            d = Mathf.Min(d, Blob(u, v, 0.0f, 0.05f, 0.52f));
            d = Mathf.Min(d, Blob(u, v, 0.45f, -0.12f, 0.4f));
            d = Mathf.Min(d, Blob(u, v, 0.0f, -0.3f, 0.5f));
            float a = Mathf.Clamp01(-d * 6f);
            float shade = Mathf.Lerp(0.78f, 1f, (v + 1f) * 0.5f);
            return new Color(shade, shade, shade, a);
        }, Vector4.zero));

        static float Blob(float u, float v, float cx, float cy, float r) => Mathf.Sqrt((u - cx) * (u - cx) + (v - cy) * (v - cy)) - r;
    }
}
