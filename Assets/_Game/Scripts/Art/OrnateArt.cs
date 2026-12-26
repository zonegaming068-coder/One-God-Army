using System;
using System.Collections.Generic;
using UnityEngine;

namespace OneGodArmy
{
    /// <summary>
    /// Painted "premium" UI pieces made at run time (no texture files): polished gold metal with a real bevel and
    /// specular highlight, glossy enamel, jewels and light bulbs. Used by the Lucky Wheel and the Olympus Pass.
    /// Every texture is made once and cached.
    /// </summary>
    public static class OrnateArt
    {
        static readonly Dictionary<string, Sprite> cache = new Dictionary<string, Sprite>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetCache() => cache.Clear();

        static Sprite Cached(string key, Func<Sprite> make)
        {
            if (cache.TryGetValue(key, out var s) && s != null) return s;
            s = make();
            cache[key] = s;
            return s;
        }

        // ------------------------------------------------------------------ painting helpers

        static readonly Vector3 LightDir = new Vector3(-0.45f, 0.6f, 0.66f).normalized;
        static readonly Color GoldDeep = new Color(0.36f, 0.2f, 0.04f), GoldMid = new Color(0.86f, 0.58f, 0.14f),
            GoldLight = new Color(1f, 0.85f, 0.38f), GoldShine = new Color(1f, 0.98f, 0.85f);

        /// <summary>Paints a size x size texture; f gets the pixel centre in -1..1 (y up) and the pixel size in that space.</summary>
        static Sprite Paint(int size, Func<Vector2, float, Color> f, Vector4 border = default, float ppu = 100f)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
            var px = new Color32[size * size];
            float k = 2f / size;
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    var p = new Vector2((x + 0.5f) * k - 1f, (y + 0.5f) * k - 1f);
                    px[y * size + x] = f(p, k);
                }
            tex.SetPixels32(px);
            tex.Apply(false, true);
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), ppu, 0, SpriteMeshType.FullRect, border);
        }

        /// <summary>Gold metal shade for a surface normal: dark → mid → light ramp plus a hot specular.</summary>
        static Color Metal(Vector3 n, float tint = 0f)
        {
            float d = Vector3.Dot(n, LightDir);
            float t = Mathf.Clamp01(d * 0.5f + 0.5f);
            Color c = t < 0.55f ? Color.Lerp(GoldDeep, GoldMid, t / 0.55f) : Color.Lerp(GoldMid, GoldLight, (t - 0.55f) / 0.45f);
            var h = (LightDir + Vector3.forward).normalized;
            float spec = Mathf.Pow(Mathf.Max(0f, Vector3.Dot(n, h)), 40f);
            c = Color.Lerp(c, GoldShine, spec * 0.9f);
            if (tint != 0f) c = Color.Lerp(c, new Color(c.r * 0.8f, c.g * 0.85f, c.b * 1.1f), tint);
            c.a = 1f;
            return c;
        }

        /// <summary>Normal of a raised band whose profile goes 0..1 across it (rounded bevel), along a direction.</summary>
        static Vector3 BandNormal(float t, Vector2 across)
        {
            float slope = Mathf.Cos(Mathf.Clamp01(t) * Mathf.PI) * 1.4f; // + at the inner edge, - at the outer
            return new Vector3(-across.x * slope, -across.y * slope, 1f).normalized;
        }

        static float Smooth(float edge, float x, float aa) => Mathf.Clamp01(0.5f - (x - edge) / aa);

        static Color Over(Color under, Color top, float a)
        {
            a = Mathf.Clamp01(a * top.a);
            float oa = a + under.a * (1f - a);
            if (oa <= 0.0001f) return new Color(0, 0, 0, 0);
            var c = (top * a + under * under.a * (1f - a)) / oa;
            c.a = oa;
            return c;
        }

        // ------------------------------------------------------------------ lucky wheel

        /// <summary>The wheel face: glossy enamel segments with sheen and inner shadow, gold dividers, a bevelled gold rim
        /// and its dark groove. Segment i starts at the top and runs clockwise.</summary>
        public static Sprite WheelFace(Color[] segColors, int size = 768)
        {
            string key = "wheel_" + size;
            foreach (var c in segColors) key += "_" + ColorUtility.ToHtmlStringRGB(c);
            return Cached(key, () => Paint(size, (p, px) =>
            {
                int n = segColors.Length;
                float r = p.magnitude;
                if (r > 1f + px) return new Color(0, 0, 0, 0);
                float ang = Mathf.Atan2(p.x, p.y) * Mathf.Rad2Deg; // 0 = top, clockwise
                if (ang < 0) ang += 360f;
                float seg = 360f / n;
                int i = Mathf.Min(n - 1, (int)(ang / seg));
                float local = ang - i * seg;
                float fromCentre = (local - seg * 0.5f) / (seg * 0.5f); // -1..1 across the segment

                // enamel
                var baseC = segColors[i];
                if (i % 2 == 1) baseC = Color.Lerp(baseC, Color.black, 0.08f);
                float radial = Mathf.Clamp01(r / 0.84f);
                Color bright = new Color(Mathf.Min(1f, baseC.r * 1.15f + 0.08f), Mathf.Min(1f, baseC.g * 1.15f + 0.08f), Mathf.Min(1f, baseC.b * 1.15f + 0.08f));
                Color c = Color.Lerp(baseC * 0.9f, bright, Mathf.SmoothStep(0.15f, 0.9f, radial));
                float sheen = Mathf.Exp(-fromCentre * fromCentre * 5f) * Mathf.SmoothStep(0.3f, 0.8f, radial) * 0.14f;
                c = Color.Lerp(c, Color.white, sheen);
                // inner shadow under the rim
                c = Color.Lerp(c, Color.black, Mathf.SmoothStep(0.78f, 0.86f, r) * 0.35f);
                // light from the top left over the whole face
                c.a = 1f;

                // gold dividers (width in arc length)
                float edgeAng = Mathf.Min(local, seg - local) * Mathf.Deg2Rad * r;
                const float divW = 0.022f;
                if (r > 0.12f && r < 0.86f && edgeAng < divW + px)
                {
                    float t = edgeAng / divW;
                    var dirAcross = new Vector2(Mathf.Cos(ang * Mathf.Deg2Rad), -Mathf.Sin(ang * Mathf.Deg2Rad)) * (local < seg * 0.5f ? 1f : -1f);
                    var m = Metal(BandNormal(0.5f + 0.5f * t, dirAcross));
                    c = Over(c, m, Smooth(divW, edgeAng, px));
                    // little gold studs where the dividers meet the rim
                }
                for (int k = 0; k < n; k++)
                {
                    float a = k * seg * Mathf.Deg2Rad;
                    var sp = new Vector2(Mathf.Sin(a), Mathf.Cos(a)) * 0.79f;
                    float d = (p - sp).magnitude;
                    if (d < 0.04f + px)
                    {
                        var nrm = new Vector3((p.x - sp.x) / 0.04f, (p.y - sp.y) / 0.04f, 0f);
                        nrm.z = Mathf.Sqrt(Mathf.Max(0.05f, 1f - nrm.x * nrm.x - nrm.y * nrm.y));
                        c = Over(c, Metal(nrm.normalized), Smooth(0.04f, d, px));
                    }
                }

                // dark groove, then the bevelled outer rim
                c = Over(c, new Color(0.12f, 0.06f, 0.02f, 1f), Smooth(-0.865f, -r, px) * Smooth(0.885f, r, px) * 1f);
                if (r > 0.875f)
                {
                    float t = (r - 0.875f) / (0.995f - 0.875f);
                    var m = Metal(BandNormal(t, p / Mathf.Max(r, 0.001f)));
                    // engraved line in the middle of the rim
                    m = Color.Lerp(m, GoldDeep, Mathf.Exp(-Mathf.Pow((t - 0.5f) / 0.035f, 2f)) * 0.55f);
                    c = Over(c, m, Smooth(-0.875f, -r, px) * Smooth(0.995f, r, px));
                }
                return c;
            }));
        }

        /// <summary>Domed gold hub with a ruby, laid over the wheel centre.</summary>
        public static Sprite Hub => Cached("hub", () => Paint(256, (p, px) =>
        {
            float r = p.magnitude;
            var c = new Color(0, 0, 0, 0);
            // soft drop shadow
            c = Over(c, new Color(0, 0, 0, 0.45f), Mathf.Clamp01(1f - (p - new Vector2(0.04f, -0.06f)).magnitude) * 1.4f * Smooth(0.98f, r, 0.1f));
            if (r < 0.92f + px)
            {
                // fluted ring
                float ang = Mathf.Atan2(p.y, p.x);
                float flute = Mathf.Sin(ang * 16f) * 0.25f;
                Vector3 n;
                if (r > 0.6f)
                {
                    var dir = p / Mathf.Max(r, 0.001f);
                    n = BandNormal((r - 0.6f) / 0.32f, dir);
                    n = (n + new Vector3(-dir.y, dir.x, 0) * flute).normalized;
                }
                else n = new Vector3(p.x * 0.6f, p.y * 0.6f, 1f).normalized;
                c = Over(c, Metal(n), Smooth(0.92f, r, px));
                c = Over(c, new Color(0.25f, 0.12f, 0.02f, 1f), Smooth(-0.58f, -r, px) * Smooth(0.62f, r, px));
            }
            // ruby
            if (r < 0.42f + px)
            {
                float ang = Mathf.Atan2(p.y, p.x) * Mathf.Rad2Deg;
                float facet = Mathf.Repeat(ang + 22.5f, 45f) / 45f;
                var gem = Color.Lerp(new Color(0.45f, 0.02f, 0.08f), new Color(1f, 0.25f, 0.3f), 0.35f + 0.4f * Mathf.Abs(facet - 0.5f) * 2f * (1f - r / 0.42f));
                gem = Color.Lerp(gem, new Color(1f, 0.55f, 0.55f), Mathf.Clamp01(Vector2.Dot(p, new Vector2(-0.6f, 0.8f)) * 2.5f) * 0.5f);
                if (r < 0.2f) gem = Color.Lerp(gem, new Color(1f, 0.35f, 0.4f), 0.4f);
                float hl = Mathf.Exp(-((p - new Vector2(-0.13f, 0.15f)).sqrMagnitude) / 0.004f);
                gem = Color.Lerp(gem, Color.white, hl);
                gem.a = 1f;
                c = Over(c, gem, Smooth(0.42f, r, px));
            }
            return c;
        }));

        /// <summary>Gold pointer that points down, with a sapphire, for the top of the wheel.</summary>
        public static Sprite Pointer => Cached("pointer", () => Paint(256, (p, px) =>
        {
            // shape: round head on top, tapering to a tip at the bottom
            float head = (p - new Vector2(0, 0.38f)).magnitude - 0.5f;
            float tri = TriangleSdf(p, new Vector2(-0.46f, 0.32f), new Vector2(0.46f, 0.32f), new Vector2(0, -0.95f));
            float d = Mathf.Min(head, tri);
            var c = new Color(0, 0, 0, 0);
            float sd = Mathf.Min((p - new Vector2(0.05f, 0.31f)).magnitude - 0.5f, TriangleSdf(p - new Vector2(0.05f, -0.07f), new Vector2(-0.46f, 0.32f), new Vector2(0.46f, 0.32f), new Vector2(0, -0.95f)));
            c = Over(c, new Color(0, 0, 0, 0.5f), Smooth(0.0f, sd, 0.12f));
            if (d < px)
            {
                // bevel from the distance to the edge
                float e = 0.02f;
                float dx = Mathf.Min((p + new Vector2(e, 0) - new Vector2(0, 0.38f)).magnitude - 0.5f, TriangleSdf(p + new Vector2(e, 0), new Vector2(-0.46f, 0.32f), new Vector2(0.46f, 0.32f), new Vector2(0, -0.95f))) - d;
                float dy = Mathf.Min((p + new Vector2(0, e) - new Vector2(0, 0.38f)).magnitude - 0.5f, TriangleSdf(p + new Vector2(0, e), new Vector2(-0.46f, 0.32f), new Vector2(0.46f, 0.32f), new Vector2(0, -0.95f))) - d;
                var g = new Vector2(dx, dy) / e;
                float depth = Mathf.Clamp01(-d / 0.16f);
                var n = new Vector3(g.x * (1f - depth) * 1.3f, g.y * (1f - depth) * 1.3f, 1f).normalized;
                c = Over(c, Metal(n), Smooth(0f, d, px));
            }
            // sapphire in the head
            float gr = (p - new Vector2(0, 0.38f)).magnitude;
            if (gr < 0.26f + px)
            {
                var gem = Color.Lerp(new Color(0.03f, 0.12f, 0.45f), new Color(0.35f, 0.7f, 1f), Mathf.Clamp01(0.3f + Vector2.Dot(p - new Vector2(0, 0.38f), new Vector2(-0.6f, 0.8f)) * 2.2f));
                gem = Color.Lerp(gem, Color.white, Mathf.Exp(-((p - new Vector2(-0.08f, 0.47f)).sqrMagnitude) / 0.002f));
                gem.a = 1f;
                c = Over(c, gem, Smooth(0.26f, gr, px));
            }
            return c;
        }));

        /// <summary>A rim light bulb: warm glass with a hot centre (white, tinted in use).</summary>
        public static Sprite Bulb => Cached("bulb", () => Paint(64, (p, px) =>
        {
            float r = p.magnitude;
            var c = new Color(1f, 0.95f, 0.75f, Mathf.Clamp01(1f - r) * 0.6f);
            if (r < 0.5f + px)
            {
                var glass = Color.Lerp(new Color(1f, 1f, 0.95f), new Color(1f, 0.75f, 0.3f), r / 0.5f);
                glass = Color.Lerp(glass, Color.white, Mathf.Exp(-((p - new Vector2(-0.14f, 0.16f)).sqrMagnitude) / 0.01f));
                glass.a = 1f;
                c = Over(c, glass, Smooth(0.5f, r, px));
            }
            return c;
        }));

        /// <summary>Soft light rays (white, tinted in use), for behind the wheel or a big reward.</summary>
        public static Sprite Rays => Cached("rays", () => Paint(512, (p, px) =>
        {
            float r = p.magnitude;
            float ang = Mathf.Atan2(p.y, p.x);
            float ray = Mathf.Pow(Mathf.Abs(Mathf.Cos(ang * 9f)), 8f);
            float fall = Mathf.Clamp01(1f - r) * Mathf.Clamp01(r * 3f);
            return new Color(1, 1, 1, ray * fall * fall * 0.9f + Mathf.Clamp01(1f - r * 1.4f) * 0.25f);
        }));

        static float TriangleSdf(Vector2 p, Vector2 a, Vector2 b, Vector2 c)
        {
            Vector2 e0 = b - a, e1 = c - b, e2 = a - c;
            Vector2 v0 = p - a, v1 = p - b, v2 = p - c;
            Vector2 pq0 = v0 - e0 * Mathf.Clamp01(Vector2.Dot(v0, e0) / Vector2.Dot(e0, e0));
            Vector2 pq1 = v1 - e1 * Mathf.Clamp01(Vector2.Dot(v1, e1) / Vector2.Dot(e1, e1));
            Vector2 pq2 = v2 - e2 * Mathf.Clamp01(Vector2.Dot(v2, e2) / Vector2.Dot(e2, e2));
            float s = Mathf.Sign(e0.x * e2.y - e0.y * e2.x);
            Vector2 d0 = new Vector2(pq0.sqrMagnitude, s * (v0.x * e0.y - v0.y * e0.x));
            Vector2 d1 = new Vector2(pq1.sqrMagnitude, s * (v1.x * e1.y - v1.y * e1.x));
            Vector2 d2 = new Vector2(pq2.sqrMagnitude, s * (v2.x * e2.y - v2.y * e2.x));
            Vector2 d = Vector2.Min(Vector2.Min(d0, d1), d2);
            return -Mathf.Sqrt(d.x) * Mathf.Sign(d.y);
        }

        // ------------------------------------------------------------------ panels (9-sliced)

        /// <summary>Rounded panel with a gold bevelled frame and a dark enamel inside (white inside = tint in use is
        /// not wanted, so the inside colour is baked). 9-sliced: border 48 px of 192.</summary>
        public static Sprite GoldFrame(Color inside, Color insideBottom)
        {
            string key = "frame_" + ColorUtility.ToHtmlStringRGBA(inside) + ColorUtility.ToHtmlStringRGBA(insideBottom);
            return Cached(key, () =>
            {
                const int size = 192;
                const float rad = 0.42f, rim = 0.15f;
                return Paint(size, (p, px) =>
                {
                    var q = new Vector2(Mathf.Abs(p.x), Mathf.Abs(p.y)) - new Vector2(1f - rad - 0.04f, 1f - rad - 0.04f);
                    float d = new Vector2(Mathf.Max(q.x, 0), Mathf.Max(q.y, 0)).magnitude + Mathf.Min(Mathf.Max(q.x, q.y), 0) - rad;
                    var c = new Color(0, 0, 0, 0);
                    if (d > px) return c;
                    // direction to the nearest edge (outward)
                    Vector2 dir = q.x > 0 && q.y > 0 ? new Vector2(Mathf.Sign(p.x) * q.x, Mathf.Sign(p.y) * q.y).normalized : (q.x > q.y ? new Vector2(Mathf.Sign(p.x), 0) : new Vector2(0, Mathf.Sign(p.y)));
                    float t = -d / rim; // 0 at the outer edge, 1 at the inner edge of the rim
                    if (t < 1f)
                    {
                        var m = Metal(BandNormal(1f - t, dir));
                        c = Over(c, m, Smooth(0f, d, px));
                    }
                    else
                    {
                        var ins = Color.Lerp(insideBottom, inside, (p.y + 1f) * 0.5f);
                        // inner shadow just inside the rim
                        ins = Color.Lerp(ins, Color.black, Mathf.Clamp01(1f - (t - 1f) / 0.6f) * 0.45f);
                        ins.a = Mathf.Max(inside.a, insideBottom.a);
                        c = Over(c, ins, 1f);
                        c = Over(c, new Color(0.2f, 0.1f, 0.02f, 1f), Mathf.Clamp01(1f - Mathf.Abs(t - 1f) / 0.08f));
                    }
                    return c;
                }, new Vector4(52, 52, 52, 52), 100f);
            });
        }

        /// <summary>A round gold medallion (tier badge), white centre to tint.</summary>
        public static Sprite Medallion => Cached("medallion", () => Paint(160, (p, px) =>
        {
            float r = p.magnitude;
            var c = new Color(0, 0, 0, 0);
            c = Over(c, new Color(0, 0, 0, 0.5f), Smooth(0.95f, (p - new Vector2(0.03f, -0.06f)).magnitude, 0.12f));
            if (r < 0.94f + px)
            {
                var dir = p / Mathf.Max(r, 0.001f);
                float ang = Mathf.Atan2(p.y, p.x);
                Color m;
                if (r > 0.7f)
                {
                    var n = BandNormal((r - 0.7f) / 0.24f, dir);
                    n = (n + new Vector3(-dir.y, dir.x, 0) * Mathf.Sin(ang * 20f) * 0.18f).normalized;
                    m = Metal(n);
                }
                else
                {
                    m = Color.Lerp(new Color(0.85f, 0.85f, 0.9f), Color.white, Mathf.Clamp01(0.5f + Vector2.Dot(p, new Vector2(-0.5f, 0.7f))));
                    m = Color.Lerp(m, new Color(0.4f, 0.4f, 0.5f), Mathf.Clamp01(1f - (0.7f - r) / 0.12f) * 0.5f);
                    m.a = 1f;
                }
                c = Over(c, m, Smooth(0.94f, r, px));
            }
            return c;
        }));
    }
}
