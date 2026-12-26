using System.Collections.Generic;
using UnityEngine;

namespace OneGodArmy
{
    /// <summary>
    /// Painted battle floors, one look per world: natural flagstones (not a brick grid) with the world's own touch:
    /// a golden mosaic ring on Olympus, glowing lava cracks in the Underworld, puddles in Atlantis, moss in Sparta,
    /// sand drifts in Egypt, snow in Asgard, a clock ring for Kronos and glowing rifts in Chaos.
    /// </summary>
    public static class ArenaArt
    {
        static readonly Dictionary<int, Sprite> cache = new Dictionary<int, Sprite>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Reset() => cache.Clear();

        const int W = 512, H = 1024;
        /// <summary>Editor checks: keep the pixels readable for contact sheets.</summary>
        public static bool KeepReadable;
        public static void ClearCache() => cache.Clear();
        /// <summary>World units the floor sprite covers horizontally (matches the old floor's scale math: 10 wide, 20 tall).</summary>
        public const float UnitsWide = 10f;

        public static Sprite Floor(WorldDefinition w)
        {
            int key = w.index * 1000 + w.groundA.GetHashCode() % 997;
            if (cache.TryGetValue(key, out var s) && s != null) return s;
            var baked = KeepReadable ? null : Resources.Load<Texture2D>("Arenas/arena_" + w.index);
            s = baked != null ? Sprite.Create(baked, new Rect(0, 0, baked.width, baked.height), new Vector2(0.5f, 0.5f), baked.width / UnitsWide, 0, SpriteMeshType.FullRect) : Paint(w);
            cache[key] = s;
            return s;
        }

        static float Hash(int x, int y, int seed)
        {
            unchecked
            {
                uint h = (uint)(x * 374761393 + y * 668265263 + seed * 982451653);
                h = (h ^ (h >> 13)) * 1274126177u;
                return (h ^ (h >> 16)) / 4294967295f;
            }
        }

        /// <summary>Jittered-grid Voronoi: distance to the nearest and second nearest stone centre, and the nearest stone's id.</summary>
        static void Stones(float x, float y, float cell, int seed, out float f1, out float f2, out int idx, out int idy)
        {
            int cx = Mathf.FloorToInt(x / cell), cy = Mathf.FloorToInt(y / cell);
            f1 = f2 = 1e9f; idx = cx; idy = cy;
            for (int j = -1; j <= 1; j++)
            for (int i = -1; i <= 1; i++)
            {
                int gx = cx + i, gy = cy + j;
                float px = (gx + 0.15f + Hash(gx, gy, seed) * 0.7f) * cell;
                float py = (gy + 0.15f + Hash(gx, gy, seed + 17) * 0.7f) * cell;
                float d = Mathf.Sqrt((x - px) * (x - px) + (y - py) * (y - py));
                if (d < f1) { f2 = f1; f1 = d; idx = gx; idy = gy; }
                else if (d < f2) f2 = d;
            }
        }

        static float Smooth(float a, float b, float x) { float t = Mathf.Clamp01((x - a) / (b - a)); return t * t * (3f - 2f * t); }

        static Sprite Paint(WorldDefinition w)
        {
            var tex = new Texture2D(W, H, TextureFormat.RGBA32, true) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear, name = "arena_" + w.index };
            var px = new Color[W * H];
            int seed = w.index * 97 + 13;
            Color a = w.groundA, b = w.groundB, acc = w.accent;
            float cell = (w.index == 4 ? 30f : 26f) * W / 320f;
            float k = W / 320f;   // pixel sizes below were tuned at 320 wide
            var height = new float[W * H];
            var gloss = new float[W * H];
            var center = new Vector2(W * 0.5f, H * 0.5f);
            for (int y = 0; y < H; y++)
            for (int x = 0; x < W; x++)
            {
                Stones(x, y, cell, seed, out float f1, out float f2, out int sx, out int sy);
                float edge = (f2 - f1) / k;                 // 0 on the grout line (in 320-wide pixels)
                float grout = 1f - Smooth(0.6f, 2f, edge);
                float stoneTone = Hash(sx, sy, seed + 5);
                float xs = x / k, ys = y / k;
                float n = Mathf.PerlinNoise(xs * 0.025f + seed, ys * 0.025f);
                float fine = Mathf.PerlinNoise(xs * 0.18f, ys * 0.18f + seed);
                float grain = Mathf.PerlinNoise(x * 0.55f + seed, y * 0.55f) - 0.5f;
                var c = Color.Lerp(a, b, stoneTone * 0.55f + n * 0.35f);
                c *= 0.94f + fine * 0.12f;
                // stone relief: a rounded bevel, chipped corners, worn pits and a few cracks; lit in a second pass
                float chip = Mathf.PerlinNoise(xs * 0.09f + 31f, ys * 0.09f + seed);
                float bevel = Smooth(1.2f + chip * 4f, 10f + chip * 6f, edge);
                float pit = Smooth(0.68f, 0.78f, Mathf.PerlinNoise(xs * 0.07f + 3f, ys * 0.07f + seed * 0.3f));
                Stones(xs + n * 18f, ys, 150f, seed + 77, out float cf1, out float cf2, out _, out _);
                float crack = (1f - Smooth(0.25f, 1.1f, cf2 - cf1)) * (Hash(sx, sy, seed + 9) > 0.55f ? 1f : 0f) * bevel;
                float hgt = bevel * (0.75f + stoneTone * 0.35f) + (fine - 0.5f) * 0.18f + grain * 0.06f - pit * 0.12f - crack * 0.5f;
                float flat = 0f, shine = 0f;
                c *= 0.9f + grain * 0.18f;
                c = Color.Lerp(c, c * 0.55f, crack);
                // the world's touch
                float r = (new Vector2(xs, ys) - center / k).magnitude;
                switch (w.index)
                {
                    case 0: // Olympus: gold veins and a mosaic ring around the middle of the field
                    {
                        float vein = Mathf.Abs(Mathf.Sin((xs * 0.7f + ys) * 0.045f + n * 7f));
                        c = Color.Lerp(c, acc, (1f - Smooth(0f, 0.07f, vein)) * 0.25f);
                        float ring = Mathf.Abs(r - 118f);
                        if (ring < 9f) c = Color.Lerp(c, Color.Lerp(acc, Color.white, 0.25f), (1f - Smooth(6f, 9f, ring)) * 0.8f);
                        else if (Mathf.Abs(r - 100f) < 2.5f) c = Color.Lerp(c, acc, 0.5f);
                        break;
                    }
                    case 1: // Underworld: glowing cracks in the grout, darker stone
                    {
                        float lava = Mathf.PerlinNoise(xs * 0.012f + 5f, ys * 0.012f);
                        float glow = (1f - Smooth(0.5f, 4.5f, edge)) * Smooth(0.45f, 0.7f, lava);
                        c *= 0.85f;
                        c = Color.Lerp(c, new Color(1f, 0.45f, 0.15f), glow);
                        c = Color.Lerp(c, new Color(1f, 0.85f, 0.4f), glow * Smooth(0.6f, 0.8f, lava) * 0.6f);
                        grout *= 1f - glow;
                        break;
                    }
                    case 2: // Atlantis: puddles that catch the light
                    {
                        float p = Mathf.PerlinNoise(xs * 0.02f + 11f, ys * 0.02f + 3f);
                        float wet = Smooth(0.6f, 0.66f, p);
                        c = Color.Lerp(c, new Color(0.35f, 0.85f, 0.95f), wet * 0.55f);
                        c = Color.Lerp(c, Color.white, wet * Smooth(0.7f, 0.74f, p) * Mathf.Clamp01(Mathf.Sin(xs * 0.3f + ys * 0.1f)) * 0.4f);
                        grout *= 1f - wet * 0.8f;
                        flat = wet * 0.85f; shine = wet;
                        break;
                    }
                    case 3: // Sparta: moss creeping along the grout, cracked stones
                    {
                        float moss = Smooth(0.45f, 0.7f, Mathf.PerlinNoise(xs * 0.03f + 7f, ys * 0.03f));
                        c = Color.Lerp(c, new Color(0.36f, 0.5f, 0.16f), (1f - Smooth(2f, 14f, edge)) * moss * 0.75f);
                        break;
                    }
                    case 4: // Egypt: sand drifting over the stones
                    {
                        float sand = Smooth(0.38f, 0.56f, Mathf.PerlinNoise(xs * 0.014f + 2f, ys * 0.02f + 9f));
                        var sandC = Color.Lerp(new Color(0.96f, 0.84f, 0.58f), new Color(0.9f, 0.74f, 0.45f), Mathf.Abs(Mathf.Sin(ys * 0.09f + xs * 0.02f + n * 4f)));
                        c = Color.Lerp(c, sandC, sand);
                        grout *= 1f - sand;
                        flat = sand * 0.8f;
                        break;
                    }
                    case 5: // Asgard: snow patches and icy blue stone
                    {
                        float snow = Smooth(0.5f, 0.6f, Mathf.PerlinNoise(xs * 0.02f + 4f, ys * 0.02f + 1f));
                        c = Color.Lerp(c, new Color(0.75f, 0.88f, 1f), 0.2f);
                        c = Color.Lerp(c, new Color(0.97f, 0.99f, 1f), snow * 0.9f);
                        grout *= 1f - snow;
                        flat = snow * 0.7f;
                        break;
                    }
                    case 6: // Realm of Titans: a golden clock ring with twelve marks
                    {
                        float ring = Mathf.Abs(r - 120f);
                        float ang = Mathf.Atan2(ys - center.y / k, xs - center.x / k) * Mathf.Rad2Deg;
                        float tick = Mathf.Abs(Mathf.Repeat(ang + 15f, 30f) - 15f);
                        bool mark = r > 98f && r < 112f && tick < 2.2f;
                        if (ring < 5f || mark) c = Color.Lerp(c, acc, 0.85f);
                        c = Color.Lerp(c, acc, (1f - Smooth(0f, 30f, Mathf.Abs(r - 120f))) * 0.15f);
                        break;
                    }
                    case 7: // Chaos: rifts glowing through the grout
                    {
                        float rift = Smooth(0.55f, 0.75f, Mathf.PerlinNoise(xs * 0.01f + 8f, ys * 0.016f + 2f));
                        float rg = 1f - Smooth(0.5f, 4f, edge);
                        c = Color.Lerp(c, new Color(0.85f, 0.35f, 1f), rg * rift);
                        c = Color.Lerp(c, acc, grout * rift * Smooth(0.7f, 0.85f, Mathf.PerlinNoise(xs * 0.01f + 8f, ys * 0.016f + 2f)) * 0.5f);
                        grout *= 1f - rift;
                        break;
                    }
                }
                height[y * W + x] = Mathf.Lerp(hgt, 0.55f + grain * 0.04f, flat);
                gloss[y * W + x] = Mathf.Max(bevel * (1f - pit) * 0.6f, shine * 2.2f);
                c = Color.Lerp(c, c * 0.45f, grout);       // deep grout (ambient occlusion)
                c.a = 1f;
                px[y * W + x] = c;
            }
            // lighting pass: light from the top left, a soft highlight on raised stone, a warm pool in the middle
            var light = new Vector3(-0.55f, 0.65f, 0.75f).normalized;
            var half = (light + Vector3.forward).normalized;
            var rnd = new System.Random(seed);
            for (int y = 1; y < H - 1; y++)
            for (int x = 1; x < W - 1; x++)
            {
                int i0 = y * W + x;
                float dx = (height[i0 + 1] - height[i0 - 1]) * 2.2f * k, dy = (height[i0 + W] - height[i0 - W]) * 2.2f * k;
                var nrm = new Vector3(-dx, -dy, 1f).normalized;
                float diff = Vector3.Dot(nrm, light);
                float spec = Mathf.Pow(Mathf.Max(0f, Vector3.Dot(nrm, half)), 24f) * gloss[i0];
                var c = px[i0] * (0.55f + diff * 0.6f);
                c += new Color(1f, 0.96f, 0.85f) * spec * 0.35f;
                float u = (x + 0.5f) / W * 2f - 1f, v = (y + 0.5f) / H * 2f - 1f;
                float pool = 1f - Smooth(0.2f, 1.25f, Mathf.Sqrt(u * u * 1.4f + v * v * 0.55f));
                c = Color.Lerp(c * 0.72f, c * 1.08f, pool);
                c = Color.Lerp(c, c * new Color(1f, 0.93f, 0.8f), pool * 0.25f);
                c.a = 1f;
                px[i0] = c;
            }
            // scattered pebbles and rubble with little shadows
            for (int p = 0; p < 140; p++)
            {
                float cx = (float)rnd.NextDouble() * W, cy = (float)rnd.NextDouble() * H;
                float edgeBias = Mathf.Abs(cx / W * 2f - 1f);
                if (rnd.NextDouble() > 0.25 + edgeBias * 0.75) continue;    // more rubble near the walls
                float rad = (1.2f + (float)rnd.NextDouble() * (edgeBias > 0.7f ? 4.5f : 2.2f)) * k;
                var tone = Color.Lerp(a, b, (float)rnd.NextDouble()) * (0.9f + (float)rnd.NextDouble() * 0.3f);
                int r0 = Mathf.CeilToInt(rad + 3 * k);
                for (int yy = -r0; yy <= r0; yy++)
                for (int xx = -r0; xx <= r0; xx++)
                {
                    int X = (int)cx + xx, Y = (int)cy + yy;
                    if (X < 0 || Y < 0 || X >= W || Y >= H) continue;
                    int id = Y * W + X;
                    float ds = new Vector2(xx - 1.2f * k, yy + 1.5f * k).magnitude;           // shadow to the bottom right
                    float d = new Vector2(xx, yy * 1.15f).magnitude;
                    if (ds < rad * 1.15f) px[id] = Color.Lerp(px[id], px[id] * 0.55f, (1f - Smooth(rad * 0.7f, rad * 1.15f, ds)) * 0.7f);
                    if (d < rad)
                    {
                        float sh = Mathf.Clamp01(0.5f + (-xx * 0.55f + -yy * 0.65f) / rad * 0.6f);
                        var pc = tone * (0.6f + sh * 0.65f);
                        pc.a = 1f;
                        px[id] = Color.Lerp(px[id], pc, 1f - Smooth(rad - 1f, rad, d));
                    }
                }
            }
            // darker toward the side edges, so the fight reads in the middle
            for (int y = 0; y < H; y++)
            for (int x = 0; x < W; x++)
            {
                float side = Mathf.Abs((x + 0.5f) / W * 2f - 1f);
                var c = px[y * W + x];
                c = Color.Lerp(c, c * 0.62f, Smooth(0.6f, 1f, side));
                c.a = 1f;
                px[y * W + x] = c;
            }
            tex.SetPixels(px);
            tex.Apply(true, !KeepReadable);
            return Sprite.Create(tex, new Rect(0, 0, W, H), new Vector2(0.5f, 0.5f), W / UnitsWide, 0, SpriteMeshType.FullRect);
        }
    }
}
