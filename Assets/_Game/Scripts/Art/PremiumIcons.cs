using System;
using System.Collections.Generic;
using UnityEngine;

namespace OneGodArmy
{
    /// <summary>
    /// Painted icons with real materials (polished gold and steel, faceted gems, glossy enamel, grained wood), a bold
    /// cartoon outline and a soft drop shadow, so currencies, chests and gear match the painted characters. Shapes are
    /// signed distance fields; each layer gets a rounded bevel from its distance to the edge, then is lit from the top
    /// left. Made once at run time (no texture files) and cached.
    /// </summary>
    public static partial class PremiumIcons
    {
        public delegate float Sdf(Vector2 p);
        public enum Mat { Metal, Gloss, Gem, Wood, Glow, Flat, Cloth, Skin, Hair }

        public class Layer
        {
            public Sdf sdf;
            public Mat mat;
            public Color dark, mid, light;
            public float bevel = 0.12f, outline = 0.035f, dome = 0.25f, strength = 1f;
            public Color ink = new Color(0.12f, 0.06f, 0.1f, 1f);
            public bool inset;          // recessed instead of raised
            public Vector2[] facets;    // gem outline: one facet per edge, lit by its own tilt
            public Vector2 facetCentre;
            public float table = 0.45f; // flat top of a gem (fraction of the outline)
            public float grainScale = 22f;
            public Vector2 domeC; public float domeR;   // dome centre/radius for parts of a bigger picture (0 = whole canvas)
            public Vector2 bc; public float br;         // bounding circle, to skip far pixels (0 = none)
            public Vector2 hairDir = Vector2.up;        // strand direction for Mat.Hair
        }

        static readonly Dictionary<string, Sprite> cache = new Dictionary<string, Sprite>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetCache() => cache.Clear();

        public const int Size = 256;
        static readonly Vector3 L = new Vector3(-0.5f, 0.65f, 0.58f).normalized;
        static readonly Vector3 Hh = (new Vector3(-0.5f, 0.65f, 0.58f).normalized + Vector3.forward).normalized;

        public static Color H(string hex) => ColorUtility.TryParseHtmlString("#" + hex, out var c) ? c : Color.magenta;

        // -------------------------------------------------------------- materials (dark, mid, light)

        public static readonly Color[] Gold = { H("6B3A07"), H("E39A1E"), H("FFF0A6") };
        public static readonly Color[] Silver = { H("3A4456"), H("A9B8CC"), H("FFFFFF") };
        public static readonly Color[] Bronze = { H("4A2208"), H("C26A2A"), H("FFD2A0") };
        public static readonly Color[] DarkIron = { H("17151F"), H("4C4A5E"), H("A9A6C2") };

        public static Layer Metal(Sdf s, Color[] m, float bevel = 0.12f, float outline = 0.035f) =>
            new Layer { sdf = s, mat = Mat.Metal, dark = m[0], mid = m[1], light = m[2], bevel = bevel, outline = outline, ink = Ink(m[0]) };
        public static Layer Gloss(Sdf s, Color c, float bevel = 0.16f, float outline = 0.035f) =>
            new Layer { sdf = s, mat = Mat.Gloss, dark = Shade(c, 0.45f), mid = c, light = Tint(c, 0.55f), bevel = bevel, outline = outline, ink = Ink(Shade(c, 0.35f)) };
        public static Layer Cloth(Sdf s, Color c, float outline = 0.03f) =>
            new Layer { sdf = s, mat = Mat.Cloth, dark = Shade(c, 0.5f), mid = c, light = Tint(c, 0.35f), bevel = 0.18f, outline = outline, ink = Ink(Shade(c, 0.35f)) };
        public static Layer Wood(Sdf s, Color c, float outline = 0.035f) =>
            new Layer { sdf = s, mat = Mat.Wood, dark = Shade(c, 0.5f), mid = c, light = Tint(c, 0.3f), bevel = 0.1f, outline = outline, ink = Ink(Shade(c, 0.3f)) };
        public static Layer Gem(Vector2[] poly, Color c, float table = 0.45f, float outline = 0.03f)
        {
            var centre = Vector2.zero;
            foreach (var v in poly) centre += v;
            centre /= poly.Length;
            return new Layer { sdf = p => Poly(p, poly), mat = Mat.Gem, dark = Shade(c, 0.3f), mid = c, light = Tint(c, 0.7f), facets = poly, facetCentre = centre, table = table, outline = outline, ink = Ink(Shade(c, 0.25f)) };
        }
        public static Layer GlowL(Sdf s, Color c, float soft = 0.25f) => new Layer { sdf = s, mat = Mat.Glow, mid = c, bevel = soft, outline = 0f };
        public static Layer Hole(Sdf s, Color c) => new Layer { sdf = s, mat = Mat.Flat, dark = Shade(c, 0.4f), mid = c, outline = 0f, bevel = 0.08f };

        static Color Ink(Color c) => new Color(c.r * 0.45f, c.g * 0.4f, c.b * 0.45f, 1f);
        static Color Shade(Color c, float k) => new Color(c.r * k, c.g * k, c.b * k, 1f);
        static Color Tint(Color c, float k) => new Color(Mathf.Lerp(c.r, 1f, k), Mathf.Lerp(c.g, 1f, k), Mathf.Lerp(c.b, 1f, k), 1f);

        // -------------------------------------------------------------- shapes (-1..1, y up)

        public static float Circle(Vector2 p, Vector2 c, float r) => (p - c).magnitude - r;
        public static float Box(Vector2 p, Vector2 c, Vector2 half, float round = 0f)
        {
            var d = new Vector2(Mathf.Abs(p.x - c.x), Mathf.Abs(p.y - c.y)) - half + new Vector2(round, round);
            return new Vector2(Mathf.Max(d.x, 0), Mathf.Max(d.y, 0)).magnitude + Mathf.Min(Mathf.Max(d.x, d.y), 0) - round;
        }
        public static float Seg(Vector2 p, Vector2 a, Vector2 b, float r)
        {
            Vector2 pa = p - a, ba = b - a;
            float h = Mathf.Clamp01(Vector2.Dot(pa, ba) / Vector2.Dot(ba, ba));
            return (pa - ba * h).magnitude - r;
        }
        public static float Poly(Vector2 p, Vector2[] v)
        {
            float d = Vector2.Dot(p - v[0], p - v[0]);
            float s = 1f;
            for (int i = 0, j = v.Length - 1; i < v.Length; j = i, i++)
            {
                Vector2 e = v[j] - v[i], w = p - v[i];
                Vector2 b = w - e * Mathf.Clamp01(Vector2.Dot(w, e) / Vector2.Dot(e, e));
                d = Mathf.Min(d, Vector2.Dot(b, b));
                bool c1 = p.y >= v[i].y, c2 = p.y < v[j].y, c3 = e.x * w.y > e.y * w.x;
                if ((c1 && c2 && c3) || (!c1 && !c2 && !c3)) s = -s;
            }
            return s * Mathf.Sqrt(d);
        }
        public static float Ring(Vector2 p, Vector2 c, float r, float w) => Mathf.Abs((p - c).magnitude - r) - w;
        public static Vector2 Rot(Vector2 p, float deg)
        {
            float a = -deg * Mathf.Deg2Rad, cs = Mathf.Cos(a), sn = Mathf.Sin(a);
            return new Vector2(p.x * cs - p.y * sn, p.x * sn + p.y * cs);
        }
        public static Sdf Xf(Sdf s, Vector2 at, float scale = 1f, float deg = 0f) => p => s(Rot((p - at) / scale, deg)) * scale;
        public static Sdf Union(params Sdf[] s) => p => { float d = 9f; foreach (var f in s) d = Mathf.Min(d, f(p)); return d; };
        public static Sdf Minus(Sdf a, Sdf b) => p => Mathf.Max(a(p), -b(p));
        public static Sdf Inter(Sdf a, Sdf b) => p => Mathf.Max(a(p), b(p));
        public static Sdf Star(int n, float outer, float inner, Vector2 c = default, float deg = 0f)
        {
            var v = new Vector2[n * 2];
            for (int i = 0; i < n * 2; i++)
            {
                float a = (90f + deg + i * 180f / n) * Mathf.Deg2Rad;
                float r = i % 2 == 0 ? outer : inner;
                v[i] = c + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * r;
            }
            return p => Poly(p, v);
        }
        public static Vector2 V(float x, float y) => new Vector2(x, y);
        public static Vector2[] Pts(params float[] xy) { var v = new Vector2[xy.Length / 2]; for (int i = 0; i < v.Length; i++) v[i] = new Vector2(xy[i * 2], xy[i * 2 + 1]); return v; }
        public static Vector2[] Scale(Vector2[] v, float s, Vector2 at) { var o = new Vector2[v.Length]; for (int i = 0; i < v.Length; i++) o[i] = at + v[i] * s; return o; }

        // -------------------------------------------------------------- noise

        static float Hash(float x, float y) { float h = Mathf.Sin(x * 127.1f + y * 311.7f) * 43758.5453f; return h - Mathf.Floor(h); }
        static float Noise(float x, float y)
        {
            float ix = Mathf.Floor(x), iy = Mathf.Floor(y), fx = x - ix, fy = y - iy;
            fx = fx * fx * (3 - 2 * fx); fy = fy * fy * (3 - 2 * fy);
            return Mathf.Lerp(Mathf.Lerp(Hash(ix, iy), Hash(ix + 1, iy), fx), Mathf.Lerp(Hash(ix, iy + 1), Hash(ix + 1, iy + 1), fx), fy);
        }

        // -------------------------------------------------------------- renderer

        static Color Over(Color under, Color top, float a)
        {
            a = Mathf.Clamp01(a * top.a);
            float oa = a + under.a * (1f - a);
            if (oa <= 0.0001f) return new Color(0, 0, 0, 0);
            var c = (top * a + under * under.a * (1f - a)) / oa;
            c.a = oa;
            return c;
        }

        static Color Ramp(Layer l, float t)
        {
            t = Mathf.Clamp01(t);
            return t < 0.5f ? Color.Lerp(l.dark, l.mid, t * 2f) : Color.Lerp(l.mid, l.light, (t - 0.5f) * 2f);
        }

        static Color ShadeLayer(Layer l, Vector2 p, float d, float px)
        {
            const float e = 0.006f;
            var g = new Vector2(l.sdf(p + new Vector2(e, 0)) - l.sdf(p - new Vector2(e, 0)), l.sdf(p + new Vector2(0, e)) - l.sdf(p - new Vector2(0, e))) / (2f * e);
            if (g.sqrMagnitude > 0.0001f) g.Normalize();
            float t = Mathf.Clamp01(-d / Mathf.Max(0.001f, l.bevel));
            float slope = (1f - t) * 2.2f * (l.inset ? -1f : 1f);
            var n = new Vector3(g.x * slope, g.y * slope, 1f);
            var bb = l.domeR > 0f ? (p - l.domeC) / l.domeR : p; // gentle dome over the layer
            n.x -= bb.x * l.dome * 0.5f; n.y -= bb.y * l.dome * 0.5f;
            n.Normalize();
            float diff = Vector3.Dot(n, L);
            float spec = Mathf.Pow(Mathf.Max(0f, Vector3.Dot(n, Hh)), 28f);
            Color c;
            switch (l.mat)
            {
                case Mat.Metal:
                {
                    // ramp + a sky reflection band on the upper-facing half + hot specular
                    float k = 0.5f + 0.5f * diff;
                    k += Mathf.SmoothStep(0.1f, 0.5f, n.y) * 0.15f - Mathf.SmoothStep(0.0f, -0.6f, n.y) * 0.1f;
                    c = Ramp(l, k);
                    c = Color.Lerp(c, Color.white, spec * 0.85f);
                    break;
                }
                case Mat.Gloss:
                {
                    c = Ramp(l, 0.35f + 0.55f * diff);
                    float rim = Mathf.Pow(1f - Mathf.Clamp01(n.z), 2f);
                    c = Color.Lerp(c, l.light, rim * 0.35f);
                    float s2 = Mathf.Pow(Mathf.Max(0f, Vector3.Dot(n, Hh)), 70f);
                    c = Color.Lerp(c, Color.white, s2 * 0.95f + spec * 0.2f);
                    break;
                }
                case Mat.Cloth:
                {
                    float fold = Noise(p.x * 3f + 7f, p.y * 9f) * 0.25f;
                    c = Ramp(l, 0.3f + 0.6f * diff - fold);
                    c = Color.Lerp(c, Color.white, spec * 0.1f);
                    break;
                }
                case Mat.Wood:
                {
                    float grain = Mathf.Sin(p.y * l.grainScale + Noise(p.x * 2.5f, p.y * 6f) * 6f) * 0.5f + 0.5f;
                    float knot = Noise(p.x * 6f + 3f, p.y * 6f) * 0.3f;
                    c = Ramp(l, 0.25f + 0.55f * diff - grain * 0.18f - knot * 0.2f);
                    c = Color.Lerp(c, Color.white, spec * 0.12f);
                    break;
                }
                case Mat.Gem:
                {
                    var v = l.facets;
                    var q = p - l.facetCentre;
                    // table: the polygon shrunk towards the centre is a flat, bright top
                    var tq = l.facetCentre + q / Mathf.Max(0.01f, l.table);
                    bool onTable = Poly(tq, v) < 0f;
                    Vector3 fn;
                    if (onTable) fn = new Vector3(0, 0, 1);
                    else
                    {
                        // facet = the edge whose direction the point lies in
                        float best = -9f; Vector2 mid = Vector2.up;
                        for (int i = 0; i < v.Length; i++)
                        {
                            var m = (v[i] + v[(i + 1) % v.Length]) * 0.5f - l.facetCentre;
                            float s = Vector2.Dot(q.normalized, m.normalized);
                            if (s > best) { best = s; mid = m.normalized; }
                        }
                        fn = new Vector3(mid.x * 0.85f, mid.y * 0.85f, 1f).normalized;
                    }
                    float dg = Vector3.Dot(fn, L);
                    c = Ramp(l, onTable ? 0.78f : 0.2f + 0.75f * Mathf.Clamp01(dg * 1.2f - 0.1f));
                    float sp = Mathf.Pow(Mathf.Max(0f, Vector3.Dot(fn, Hh)), 12f);
                    c = Color.Lerp(c, Color.white, sp * 0.55f);
                    // inner glow towards the centre
                    c = Color.Lerp(c, l.light, Mathf.Clamp01(1f - q.magnitude * 1.6f) * 0.25f);
                    break;
                }
                case Mat.Flat:
                    c = Color.Lerp(l.mid, l.dark, Mathf.Clamp01(1f - t) * 0.8f);
                    break;
                case Mat.Skin:
                {
                    // soft terminator, warm bounce in the shadow, cool rim, faint sheen
                    float k = Mathf.SmoothStep(0f, 1f, 0.42f + 0.62f * diff);
                    c = Ramp(l, k);
                    float rim = Mathf.Pow(1f - Mathf.Clamp01(n.z), 2.5f);
                    c = Color.Lerp(c, new Color(1f, 0.93f, 0.86f), rim * 0.22f * Mathf.Clamp01(n.y + 0.6f));
                    c = Color.Lerp(c, Color.white, Mathf.Pow(Mathf.Max(0f, Vector3.Dot(n, Hh)), 24f) * 0.22f);
                    break;
                }
                case Mat.Hair:
                {
                    var hd = l.hairDir.normalized;
                    float across = p.x * -hd.y + p.y * hd.x, along = p.x * hd.x + p.y * hd.y;
                    float strand = Noise(across * 90f, along * 6f) - 0.5f;
                    float k = 0.3f + 0.6f * diff + strand * 0.35f;
                    c = Ramp(l, k);
                    float band = Mathf.Exp(-Mathf.Pow((n.y - 0.35f) * 4f, 2f)) * Mathf.Clamp01(diff);
                    c = Color.Lerp(c, l.light, band * 0.45f * (0.6f + strand));
                    break;
                }
                default:
                    c = l.mid;
                    break;
            }
            c.a = 1f;
            return c;
        }

        /// <summary>Editor bake in progress: paint everything fresh instead of loading the baked PNGs.</summary>
        public static bool Baking;
        /// <summary>Resources folder with the baked icons (One God Army/Art/Bake Premium Icons).</summary>
        public const string BakedFolder = "PremiumIcons/";

        public static Sprite Render(string key, List<Layer> layers, float shadow = 0.5f, int size = Size)
        {
            if (cache.TryGetValue(key, out var s) && s != null) return s;
            if (!Baking)
            {
                // painting takes ~0.3 s per icon, so shipped icons are baked to PNG; paint only what was not baked
                s = Resources.Load<Sprite>(BakedFolder + key);
                if (s != null) { cache[key] = s; return s; }
            }
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp, name = key };
            var px = new Color32[size * size];
            float k = 2f / size;
            var shadowOff = new Vector2(0.03f, -0.07f);
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    var p = new Vector2((x + 0.5f) * k - 1f, (y + 0.5f) * k - 1f);
                    var c = new Color(0, 0, 0, 0);
                    if (shadow > 0f)
                    {
                        float sd = 9f;
                        foreach (var l in layers) if (l.mat != Mat.Glow) sd = Mathf.Min(sd, l.sdf(p - shadowOff) - l.outline);
                        float a = Mathf.Clamp01(0.5f - sd / 0.09f);
                        c = Over(c, new Color(0.05f, 0.02f, 0.08f, 1f), a * a * shadow);
                    }
                    foreach (var l in layers)
                    {
                        float d = l.sdf(p);
                        if (l.mat == Mat.Glow)
                        {
                            float a = Mathf.Clamp01(1f - d / l.bevel);
                            c = Over(c, l.mid, a * a * Mathf.Clamp01(d < 0 ? 1f : 1f));
                            continue;
                        }
                        if (l.outline > 0f && d < l.outline + k)
                            c = Over(c, l.ink, Mathf.Clamp01(0.5f - (d - l.outline) / k));
                        if (d < k)
                            c = Over(c, ShadeLayer(l, p, d, k), Mathf.Clamp01(0.5f - d / k) * l.strength);
                    }
                    px[y * size + x] = c;
                }
            tex.SetPixels32(px);
            tex.Apply(false, !BlessingIcons.KeepReadable);
            s = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect);
            cache[key] = s;
            return s;
        }

        /// <summary>A four-point sparkle (white, for glints over gems and coins).</summary>
        public static Layer Sparkle(Vector2 at, float r)
        {
            var star = Star(4, r, r * 0.16f, at, 0f);
            return new Layer
            {
                sdf = p => Mathf.Min(star(p), Circle(p, at, r * 0.12f)),
                mat = Mat.Glow, mid = new Color(1f, 1f, 0.96f, 0.95f), bevel = 0.025f, outline = 0f
            };
        }
    }
}
