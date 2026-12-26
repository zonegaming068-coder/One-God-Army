using System.Collections.Generic;
using UnityEngine;

namespace OneGodArmy
{
    /// <summary>
    /// Painted environment props, drawn once per palette and cached: fluted marble columns, bronze tripod braziers,
    /// floating rock islands with a small Greek temple, a marble god dais with a gold key band, and a standalone temple.
    /// Every prop is shaded per pixel (cylindrical light from the upper left, ambient occlusion, rim light, an inked
    /// outline), so the arena reads as illustrated scenery rather than stacked boxes and triangles.
    /// </summary>
    public static class PropArt
    {
        static readonly Dictionary<string, Sprite> cache = new Dictionary<string, Sprite>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Reset() => cache.Clear();

        public static bool KeepReadable;
        public static void ClearCache() => cache.Clear();
        static readonly Color Ink = new Color(0.1f, 0.07f, 0.12f, 1f);
        static readonly Color Gold = new Color(1f, 0.78f, 0.3f);

        // ---------------------------------------------------------------- canvas helpers

        class Pic
        {
            public readonly int W, H;
            public readonly Color[] px;
            public Pic(int w, int h) { W = w; H = h; px = new Color[w * h]; }

            /// <summary>Paints colour c over the pixel with coverage a (premultiplied "over").</summary>
            public void Over(int x, int y, Color c, float a)
            {
                if (a <= 0f || x < 0 || y < 0 || x >= W || y >= H) return;
                a = Mathf.Clamp01(a);
                int i = y * W + x;
                var d = px[i];
                float oa = a + d.a * (1f - a);
                if (oa <= 0f) return;
                var rgb = (new Color(c.r, c.g, c.b) * a + new Color(d.r, d.g, d.b) * d.a * (1f - a)) / oa;
                px[i] = new Color(rgb.r, rgb.g, rgb.b, oa);
            }

            /// <summary>Darkens pixels that sit on the silhouette edge: a hand-inked outline.</summary>
            public void Outline(float width, float strength)
            {
                var src = (Color[])px.Clone();
                int r = Mathf.CeilToInt(width);
                for (int y = 0; y < H; y++)
                for (int x = 0; x < W; x++)
                {
                    int i = y * W + x;
                    if (src[i].a < 0.5f) continue;
                    float near = 99f;
                    for (int j = -r; j <= r; j++)
                    for (int k = -r; k <= r; k++)
                    {
                        int X = x + k, Y = y + j;
                        bool empty = X < 0 || Y < 0 || X >= W || Y >= H || src[Y * W + X].a < 0.5f;
                        if (empty) near = Mathf.Min(near, Mathf.Sqrt(j * j + k * k));
                    }
                    if (near > width) continue;
                    float t = (1f - near / (width + 0.5f)) * strength;
                    var c = Color.Lerp(src[i], Ink, t);
                    c.a = src[i].a;
                    px[i] = c;
                }
            }

            public Sprite ToSprite(string name, Vector2 pivot, float ppu)
            {
                var tex = new Texture2D(W, H, TextureFormat.RGBA32, true) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear, name = name };
                tex.SetPixels(px);
                tex.Apply(true, !KeepReadable);
                return Sprite.Create(tex, new Rect(0, 0, W, H), pivot, ppu, 0, SpriteMeshType.FullRect);
            }
        }

        static float Cov(float sdf) => Mathf.Clamp01(0.5f - sdf);           // anti-aliased coverage of a signed distance
        static float Smooth(float a, float b, float x) { float t = Mathf.Clamp01((x - a) / (b - a)); return t * t * (3f - 2f * t); }
        static float N(float x, float y) => Mathf.PerlinNoise(x, y);
        static float Box(float x, float y, float cx, float cy, float hw, float hh, float r = 0f)
        {
            float dx = Mathf.Abs(x - cx) - hw + r, dy = Mathf.Abs(y - cy) - hh + r;
            return new Vector2(Mathf.Max(dx, 0), Mathf.Max(dy, 0)).magnitude + Mathf.Min(Mathf.Max(dx, dy), 0f) - r;
        }
        static float Ellipse(float x, float y, float cx, float cy, float rx, float ry)
        {
            float u = (x - cx) / rx, v = (y - cy) / ry;
            float k = Mathf.Sqrt(u * u + v * v);
            return (k - 1f) * Mathf.Min(rx, ry);
        }
        /// <summary>Lighting of a vertical cylinder at horizontal position n (-1..1), light from the upper left.</summary>
        static float Cyl(float n)
        {
            n = Mathf.Clamp(n, -1f, 1f);
            float z = Mathf.Sqrt(1f - n * n);
            float diff = Mathf.Max(0f, -n * 0.55f + z * 0.75f);
            float rim = Mathf.Pow(Mathf.Abs(n), 6f) * (n > 0 ? 0.18f : 0.05f);
            return 0.45f + diff * 0.7f + rim;
        }
        static Color Shade(Color c, float l) { var r = c * l; r.a = 1f; return r; }
        static string Key(string kind, params Color[] cs)
        {
            var s = kind;
            foreach (var c in cs) s += "_" + ColorUtility.ToHtmlStringRGB(c);
            return s;
        }

        /// <summary>World palette for props: island top (grass, ash, coral, sand, snow...).</summary>
        public static Color IslandTop(WorldDefinition w)
        {
            switch (w.index)
            {
                case 0: return new Color(0.45f, 0.68f, 0.3f);
                case 1: return new Color(0.32f, 0.2f, 0.22f);
                case 2: return new Color(0.25f, 0.62f, 0.6f);
                case 3: return new Color(0.55f, 0.6f, 0.28f);
                case 4: return new Color(0.92f, 0.78f, 0.5f);
                case 5: return new Color(0.92f, 0.96f, 1f);
                case 6: return new Color(0.5f, 0.42f, 0.62f);
                default: return new Color(0.3f, 0.2f, 0.4f);
            }
        }
        public static Color Marble(WorldDefinition w) => Color.Lerp(w.groundA, new Color(0.97f, 0.95f, 0.9f), 0.7f);

        // ---------------------------------------------------------------- column

        /// <summary>A fluted Doric marble column, pivot at the bottom centre; 1 unit wide, 4 tall.</summary>
        public static Sprite Column(Color marble, Color accent)
        {
            string key = Key("col", marble, accent);
            if (cache.TryGetValue(key, out var s) && s) return s;
            const int W = 96, H = 384;
            var p = new Pic(W, H);
            float cx = W * 0.5f;
            for (int y = 0; y < H; y++)
            for (int x = 0; x < W; x++)
            {
                float fx = x + 0.5f, fy = y + 0.5f;
                float vein = N(fx * 0.06f + 3f, fy * 0.015f);
                var stone = Color.Lerp(marble, marble * 0.86f, Smooth(0.45f, 0.75f, vein));
                // plinth
                float d = Box(fx, fy, cx, 11, 42, 11, 2);
                if (d < 1f) { float n = (fx - cx) / 42f; p.Over(x, y, Shade(stone * 0.92f, Cyl(n * 0.6f) * (fy > 19 ? 1.15f : 1f)), Cov(d)); }
                // torus mouldings
                for (int m = 0; m < 2; m++)
                {
                    float ty = 26 + m * 9, hw = 38 - m * 3;
                    d = Ellipse(fx, fy, cx, ty, hw, 5.5f);
                    if (d < 1f) { float n = (fx - cx) / hw; float v = (fy - ty) / 5.5f; p.Over(x, y, Shade(stone, Cyl(n) * (0.8f + v * 0.3f)), Cov(d)); }
                }
                // shaft with entasis and 9 visible flutes
                float sy0 = 38, sy1 = 326;
                if (fy >= sy0 && fy <= sy1)
                {
                    float t = (fy - sy0) / (sy1 - sy0);
                    float hw = 30f - 5f * t * t + Mathf.Sin(t * Mathf.PI) * 1.2f;
                    d = Mathf.Abs(fx - cx) - hw;
                    if (d < 1f)
                    {
                        float n = (fx - cx) / hw;
                        float ang = Mathf.Asin(Mathf.Clamp(n, -1f, 1f));
                        float flute = Mathf.Abs(Mathf.Cos(ang * 9f));            // 1 on the ridges, 0 in a groove
                        float groove = 1f - Smooth(0.0f, 0.55f, flute);
                        float l = Cyl(n) * (1f - groove * 0.28f) + Smooth(0.85f, 1f, flute) * 0.08f * (1f - Mathf.Abs(n));
                        l *= Mathf.Lerp(0.82f, 1f, Smooth(0f, 0.08f, t));        // contact shadow at the foot
                        l *= Mathf.Lerp(0.85f, 1f, Smooth(1f, 0.93f, t));        // shadow under the capital
                        // a few hairline cracks
                        float cr = Mathf.Abs(N(fx * 0.09f + 11f, fy * 0.02f) - 0.5f);
                        var c = Shade(stone, l);
                        if (cr < 0.012f && N(fy * 0.01f, 4f) > 0.55f) c = Color.Lerp(c, Ink, 0.45f);
                        p.Over(x, y, c, Cov(d));
                    }
                }
                // capital: echinus flaring out, gold band, square abacus
                d = Ellipse(fx, fy, cx, 336, 39, 10);
                if (d < 1f && fy > 326) { float n = (fx - cx) / 39f; p.Over(x, y, Shade(stone, Cyl(n) * (0.85f + (fy - 326) / 40f)), Cov(d)); }
                d = Box(fx, fy, cx, 331, 31, 2.5f);
                if (d < 1f) p.Over(x, y, Shade(Color.Lerp(Gold, accent, 0.35f), Cyl((fx - cx) / 31f) * 1.1f), Cov(d));
                d = Box(fx, fy, cx, 355, 45, 9, 1.5f);
                if (d < 1f) { float n = (fx - cx) / 45f; p.Over(x, y, Shade(stone, Cyl(n * 0.5f) * (fy > 360 ? 1.2f : 0.95f)), Cov(d)); }
            }
            p.Outline(1.6f, 0.75f);
            s = p.ToSprite("prop_column", new Vector2(0.5f, 0f), W);
            cache[key] = s;
            return s;
        }

        // ---------------------------------------------------------------- brazier

        /// <summary>A bronze tripod brazier with glowing coals; pivot at the feet. 1 unit wide.</summary>
        public static Sprite Brazier(Color flame)
        {
            string key = Key("brazier", flame);
            if (cache.TryGetValue(key, out var s) && s) return s;
            const int W = 128, H = 160;
            var p = new Pic(W, H);
            var bronze = new Color(0.72f, 0.48f, 0.24f);
            float cx = W * 0.5f;
            // legs: three curved bronze rods from the bowl to lion-paw feet
            float[] footX = { 22, 64, 106 };
            for (int leg = 0; leg < 3; leg++)
            {
                for (float t = 0; t <= 1f; t += 0.004f)
                {
                    float x0 = Mathf.Lerp(cx + (footX[leg] - cx) * 0.35f, footX[leg], t) + Mathf.Sin(t * Mathf.PI) * (footX[leg] - cx) * 0.12f;
                    float y0 = Mathf.Lerp(96, 10, t);
                    float r = leg == 1 ? 3.2f : 3.8f;
                    for (int j = -5; j <= 5; j++)
                    for (int k = -5; k <= 5; k++)
                    {
                        float d = Mathf.Sqrt(j * j + k * k) - r;
                        if (d < 1f) p.Over(Mathf.RoundToInt(x0) + k, Mathf.RoundToInt(y0) + j, Shade(bronze * (leg == 1 ? 0.75f : 1f), Cyl(k / r) * 1.05f), Cov(d) * 0.35f);
                    }
                }
                // paw
                for (int j = 0; j < 14; j++)
                for (int k = -9; k <= 9; k++)
                {
                    float d = Ellipse(footX[leg] + k, 8 + j, footX[leg], 8, 8, 6);
                    if (d < 1f) p.Over((int)footX[leg] + k, 8 + j - 6, Shade(bronze, Cyl(k / 8f)), Cov(d));
                }
            }
            for (int y = 0; y < H; y++)
            for (int x = 0; x < W; x++)
            {
                float fx = x + 0.5f, fy = y + 0.5f;
                // bowl: lower half of an ellipse with a rolled rim
                float d = Ellipse(fx, fy, cx, 118, 54, 30);
                if (d < 1f && fy <= 118)
                {
                    float n = (fx - cx) / 54f;
                    float l = Cyl(n) * (0.75f + (fy - 88) / 60f);
                    var c = Shade(bronze, l);
                    // engraved key band
                    if (fy > 104 && fy < 112) c = Color.Lerp(c, Shade(Gold, Cyl(n) * 1.1f), Mathf.Repeat(fx * 0.18f, 1f) > 0.5f ? 0.7f : 0.35f);
                    p.Over(x, y, c, Cov(d));
                }
                // coals inside the rim
                d = Ellipse(fx, fy, cx, 120, 50, 9);
                if (d < 1f)
                {
                    float heat = N(fx * 0.12f, fy * 0.2f) * 0.6f + 0.35f;
                    var c = Color.Lerp(new Color(0.25f, 0.08f, 0.04f), Color.Lerp(flame, new Color(1f, 0.95f, 0.6f), heat * 0.6f), Smooth(0.35f, 0.75f, heat));
                    p.Over(x, y, c, Cov(d));
                }
                // rim ring
                float ring = Mathf.Abs(Ellipse(fx, fy, cx, 120, 54, 11)) - 2.6f;
                if (ring < 1f && fy < 128) p.Over(x, y, Shade(Color.Lerp(bronze, Gold, 0.5f), Cyl((fx - cx) / 54f) * 1.2f), Cov(ring));
            }
            p.Outline(1.4f, 0.7f);
            s = p.ToSprite("prop_brazier", new Vector2(0.5f, 0f), W);
            cache[key] = s;
            return s;
        }

        // ---------------------------------------------------------------- god dais

        /// <summary>A round marble dais in perspective with gold inlay and a key band; the pivot is the centre of its top face.</summary>
        public static Sprite Dais(Color marble, Color accent)
        {
            string key = Key("dais", marble, accent);
            if (cache.TryGetValue(key, out var s) && s) return s;
            const int W = 512, H = 240;
            var p = new Pic(W, H);
            float cx = W * 0.5f, cy = 160f, rx = 236f, ry = 64f, depth = 52f;
            var gold = Color.Lerp(Gold, accent, 0.3f);
            for (int y = 0; y < H; y++)
            for (int x = 0; x < W; x++)
            {
                float fx = x + 0.5f, fy = y + 0.5f;
                float n = (fx - cx) / rx;
                float vein = N(fx * 0.03f, fy * 0.05f + 7f);
                float vein2 = Mathf.Abs(N(fx * 0.012f + 9f, fy * 0.02f) - 0.5f);
                var stone = Color.Lerp(marble, marble * 0.95f, vein);
                stone = Color.Lerp(stone, stone * 0.85f, 1f - Smooth(0f, 0.02f, vein2));
                // side wall: between the bottom ellipse and the top ellipse
                float yTop = cy - ry * Mathf.Sqrt(Mathf.Max(0f, 1f - n * n));
                float yBot = yTop - depth;
                if (Mathf.Abs(n) < 1f && fy < yTop + 1 && fy > yBot - 1)
                {
                    float a = Cov(yBot - fy) * Cov(Mathf.Abs(fx - cx) - rx);
                    float v = (fy - yBot) / depth;
                    var c = Shade(stone, Cyl(n) * (0.7f + v * 0.35f));
                    // gold key band around the side
                    if (v > 0.38f && v < 0.68f)
                    {
                        float ang = Mathf.Asin(Mathf.Clamp(n, -1f, 1f)) * 26f;
                        float u = Mathf.Repeat(ang, 1f), w = (v - 0.38f) / 0.3f;
                        bool key2 = (u < 0.18f) || (w < 0.2f) || (w > 0.8f && u < 0.7f) || (u > 0.5f && u < 0.68f && w > 0.35f);
                        if (key2) c = Shade(gold, Cyl(n) * 1.05f);
                        else c *= 0.8f;
                    }
                    c.a = 1f;
                    p.Over(x, y, c, a);
                }
                // top face
                float d = Ellipse(fx, fy, cx, cy, rx, ry);
                if (d < 1f)
                {
                    float r = Mathf.Sqrt(Mathf.Pow((fx - cx) / rx, 2) + Mathf.Pow((fy - cy) / ry, 2));
                    float l = 1.02f + (fy - cy) / ry * 0.08f - (fx - cx) / rx * 0.06f;
                    var c = Shade(stone * 1.05f, l);
                    if (Mathf.Abs(r - 0.92f) < 0.025f || Mathf.Abs(r - 0.62f) < 0.02f) c = Shade(gold, 1.05f);
                    else if (r < 0.6f)
                    {
                        float ang = Mathf.Atan2((fy - cy) / ry, (fx - cx) / rx);
                        float ray = Mathf.Abs(Mathf.Cos(ang * 6f));
                        c = Color.Lerp(c, Shade(Color.Lerp(stone, accent, 0.25f), 0.92f), Smooth(0.9f, 0.97f, ray) * Smooth(0.15f, 0.25f, r));
                    }
                    // rim bevel catches light at the back edge
                    c = Color.Lerp(c, Color.white, Smooth(0.94f, 1f, r) * (fy > cy ? 0.35f : 0f));
                    c.a = 1f;
                    p.Over(x, y, c, Cov(d));
                }
            }
            p.Outline(1.8f, 0.7f);
            s = p.ToSprite("prop_dais", new Vector2(0.5f, cy / H), W / 2.4f);
            cache[key] = s;
            return s;
        }

        // ---------------------------------------------------------------- temple

        static void PaintTemple(Pic p, float cx, float baseY, float width, Color marble, Color accent, float shade = 1f)
        {
            float s = width / 260f;                                      // drawn at 260 px wide, scaled
            var gold = Color.Lerp(Gold, accent, 0.3f);
            int x0 = Mathf.FloorToInt(cx - 150 * s), x1 = Mathf.CeilToInt(cx + 150 * s);
            int y0 = Mathf.FloorToInt(baseY), y1 = Mathf.CeilToInt(baseY + 215 * s);
            for (int y = Mathf.Max(0, y0); y < Mathf.Min(p.H, y1); y++)
            for (int x = Mathf.Max(0, x0); x < Mathf.Min(p.W, x1); x++)
            {
                float fx = (x + 0.5f - cx) / s, fy = (y + 0.5f - baseY) / s;   // temple-local units, 0 at the base centre
                float aa = 1f / s;
                // three steps
                for (int st = 0; st < 3; st++)
                {
                    float d = Box(fx, fy, 0, 6 + st * 11, 140 - st * 10, 5.5f) * s;
                    if (d < 1f) p.Over(x, y, Shade(marble, (st == 2 ? 1.1f : 0.85f + st * 0.07f) * shade * (fy - st * 11 > 8 ? 1.12f : 1f)), Cov(d));
                }
                // shadowed cella wall behind the columns
                float din = Box(fx, fy, 0, 91, 116, 58) * s;
                if (din < 1f) p.Over(x, y, Shade(Color.Lerp(marble, accent, 0.15f), (0.5f + (fy - 33f) / 116f * 0.25f) * shade), Cov(din));
                // six columns
                for (int c = 0; c < 6; c++)
                {
                    float ccx = -105 + c * 42;
                    float d = Box(fx, fy, ccx, 33 + 58, 8.5f - (fy - 33) * 0.008f, 58) * s;
                    if (d < 1f)
                    {
                        float n = (fx - ccx) / 8.5f;
                        float flute = Mathf.Abs(Mathf.Cos(Mathf.Asin(Mathf.Clamp(n, -1, 1)) * 4f));
                        p.Over(x, y, Shade(marble, Cyl(n) * (0.85f + flute * 0.15f) * shade), Cov(d));
                    }
                    d = Box(fx, fy, ccx, 152, 12, 3.5f) * s;
                    if (d < 1f) p.Over(x, y, Shade(marble, 1.05f * shade), Cov(d));
                }
                // architrave + gold frieze
                float da = Box(fx, fy, 0, 163, 132, 9) * s;
                if (da < 1f) p.Over(x, y, Shade(marble, (fy > 166 ? 1.12f : 0.95f) * shade), Cov(da));
                float df = Box(fx, fy, 0, 163, 128, 2.5f) * s;
                if (df < 1f) p.Over(x, y, Shade(gold, 1.05f), Cov(df) * (Mathf.Repeat(fx * 0.12f, 1f) > 0.45f ? 1f : 0.55f));
                // pediment
                float py = fy - 172f;
                float halfW = 140f - py * (140f / 40f);
                float dp = Mathf.Max(Mathf.Abs(fx) - halfW, -py) * s * 0.9f;
                if (py < 42 && dp < 1f)
                {
                    float inner = Mathf.Max(Mathf.Abs(fx) - (halfW - 14f), 6f - py);
                    var c = inner < 0 ? Shade(Color.Lerp(marble, accent, 0.18f), 0.82f * shade) : Shade(marble, 1.08f * shade);
                    if (inner > -2f && inner < 1.5f) c = Shade(gold, 1.1f);
                    p.Over(x, y, c, Cov(dp));
                }
            }
        }

        /// <summary>A standalone marble temple; pivot at the bottom centre.</summary>
        public static Sprite Temple(Color marble, Color accent)
        {
            string key = Key("temple", marble, accent);
            if (cache.TryGetValue(key, out var s) && s) return s;
            var p = new Pic(320, 240);
            PaintTemple(p, 160, 6, 290, marble, accent);
            p.Outline(1.6f, 0.75f);
            s = p.ToSprite("prop_temple", new Vector2(0.5f, 0f), 320);
            cache[key] = s;
            return s;
        }

        // ---------------------------------------------------------------- floating island

        /// <summary>A floating rock island with a grassy top and a small temple; pivot at the centre. 1 unit wide.</summary>
        public static Sprite Island(Color rock, Color top, Color marble, Color accent, int variant)
        {
            string key = Key("island" + variant, rock, top, marble, accent);
            if (cache.TryGetValue(key, out var s) && s) return s;
            const int W = 384, H = 384;
            var p = new Pic(W, H);
            float cx = W * 0.5f, topY = 222f, rx = 170f, ry = 34f;
            float seed = variant * 13.7f;
            for (int y = 0; y < H; y++)
            for (int x = 0; x < W; x++)
            {
                float fx = x + 0.5f, fy = y + 0.5f;
                // rock mass: an irregular cone hanging below the top surface
                if (fy < topY + 4)
                {
                    float t = Mathf.Clamp01((topY - fy) / 190f);                // 0 at the top, 1 at the tip
                    float jag = (N(fy * 0.06f + seed, 1.3f) - 0.5f) * 36f * t + (N(fx * 0.05f + seed, fy * 0.02f) - 0.5f) * 18f;
                    float hw = rx * Mathf.Pow(1f - t, 0.75f) + jag * (1f - t * 0.5f);
                    float d = Mathf.Abs(fx - cx - (N(fy * 0.02f, seed) - 0.5f) * 30f * t) - hw;
                    if (d < 1f && t < 0.995f)
                    {
                        float n = (fx - cx) / Mathf.Max(8f, hw);
                        float strata = N(fx * 0.015f + seed, fy * 0.12f);
                        float l = Cyl(n * 0.9f) * Mathf.Lerp(1.05f, 0.55f, t) * (0.85f + strata * 0.3f);
                        var c = Shade(Color.Lerp(rock, rock * 0.7f, Smooth(0.55f, 0.7f, strata)), l);
                        // cracks between rock slabs
                        float cr = Mathf.Abs(N(fx * 0.03f + seed, fy * 0.05f) - 0.5f);
                        if (cr < 0.01f && N(fx * 0.01f, fy * 0.01f + seed) > 0.55f) c = Color.Lerp(c, Ink, 0.45f);
                        // horizontal rock ledges catch the light
                        float ledge = Mathf.Repeat(fy * 0.045f + N(fx * 0.02f, seed) * 1.5f, 1f);
                        c = Color.Lerp(c, c * 1.25f, Smooth(0.9f, 0.97f, ledge) * (1f - t));
                        c = Color.Lerp(c, c * 0.7f, Smooth(0.97f, 1f, ledge));
                        c.a = 1f;
                        p.Over(x, y, c, Cov(d));
                    }
                }
                // top surface: soil lip then grass/stone with a few overhanging tufts
                float dl = Ellipse(fx, fy, cx, topY - 6, rx + 6, ry + 4);
                if (dl < 1f && fy < topY) p.Over(x, y, Shade(Color.Lerp(rock, Ink, 0.25f), 0.9f), Cov(dl));
                float tuft = (N(fx * 0.12f + seed, 2f) - 0.5f) * 10f;
                float dt = Ellipse(fx, fy + Mathf.Max(0, tuft), cx, topY, rx + 4, ry);
                if (dt < 1f)
                {
                    float g = N(fx * 0.05f + seed, fy * 0.09f);
                    float l = 0.85f + (fy - topY) / ry * 0.25f - (fx - cx) / rx * 0.1f;
                    var c = Shade(Color.Lerp(top * 1.08f, top * 0.8f, g), l);
                    c = Color.Lerp(c, Color.white, Smooth(0.75f, 0.8f, g) * 0.15f);
                    p.Over(x, y, c, Cov(dt));
                }
            }
            if (variant % 3 != 2) PaintTemple(p, cx + (variant % 2 == 0 ? -8 : 10), topY - 10, variant % 3 == 0 ? 190 : 150, marble, accent);
            p.Outline(1.5f, 0.7f);
            s = p.ToSprite("prop_island", new Vector2(0.5f, 0.5f), W);
            cache[key] = s;
            return s;
        }
    }
}
