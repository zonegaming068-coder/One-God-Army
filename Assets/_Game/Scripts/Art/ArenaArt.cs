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

        const int W = 320, H = 640;
        /// <summary>Editor checks: keep the pixels readable for contact sheets.</summary>
        public static bool KeepReadable;
        public static void ClearCache() => cache.Clear();
        /// <summary>World units the floor sprite covers horizontally (matches the old floor's scale math: 10 wide, 20 tall).</summary>
        public const float UnitsWide = 10f;

        public static Sprite Floor(WorldDefinition w)
        {
            int key = w.index * 1000 + w.groundA.GetHashCode() % 997;
            if (cache.TryGetValue(key, out var s) && s != null) return s;
            s = Paint(w);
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
            float cell = w.index == 4 ? 42f : 36f;
            var center = new Vector2(W * 0.5f, H * 0.5f);
            for (int y = 0; y < H; y++)
            for (int x = 0; x < W; x++)
            {
                Stones(x, y, cell, seed, out float f1, out float f2, out int sx, out int sy);
                float edge = f2 - f1;                       // 0 on the grout line
                float grout = 1f - Smooth(0.6f, 2f, edge);
                float stoneTone = Hash(sx, sy, seed + 5);
                float n = Mathf.PerlinNoise(x * 0.025f + seed, y * 0.025f);
                float fine = Mathf.PerlinNoise(x * 0.18f, y * 0.18f + seed);
                var c = Color.Lerp(a, b, stoneTone * 0.55f + n * 0.35f);
                c *= 0.94f + fine * 0.12f;
                // rounded stone: lighter toward its centre, a soft bevel near the grout
                float bevel = Smooth(2f, 12f, edge);
                c = Color.Lerp(c * 0.82f, c * 1.06f, bevel);
                // the world's touch
                float r = (new Vector2(x, y) - center).magnitude;
                switch (w.index)
                {
                    case 0: // Olympus: gold veins and a mosaic ring around the middle of the field
                    {
                        float vein = Mathf.Abs(Mathf.Sin((x * 0.7f + y) * 0.045f + n * 7f));
                        c = Color.Lerp(c, acc, (1f - Smooth(0f, 0.07f, vein)) * 0.25f);
                        float ring = Mathf.Abs(r - 118f);
                        if (ring < 9f) c = Color.Lerp(c, Color.Lerp(acc, Color.white, 0.25f), (1f - Smooth(6f, 9f, ring)) * 0.8f);
                        else if (Mathf.Abs(r - 100f) < 2.5f) c = Color.Lerp(c, acc, 0.5f);
                        break;
                    }
                    case 1: // Underworld: glowing cracks in the grout, darker stone
                    {
                        float lava = Mathf.PerlinNoise(x * 0.012f + 5f, y * 0.012f);
                        float glow = (1f - Smooth(0.5f, 4.5f, edge)) * Smooth(0.45f, 0.7f, lava);
                        c *= 0.85f;
                        c = Color.Lerp(c, new Color(1f, 0.45f, 0.15f), glow);
                        c = Color.Lerp(c, new Color(1f, 0.85f, 0.4f), glow * Smooth(0.6f, 0.8f, lava) * 0.6f);
                        grout *= 1f - glow;
                        break;
                    }
                    case 2: // Atlantis: puddles that catch the light
                    {
                        float p = Mathf.PerlinNoise(x * 0.02f + 11f, y * 0.02f + 3f);
                        float wet = Smooth(0.6f, 0.66f, p);
                        c = Color.Lerp(c, new Color(0.35f, 0.85f, 0.95f), wet * 0.55f);
                        c = Color.Lerp(c, Color.white, wet * Smooth(0.7f, 0.74f, p) * Mathf.Clamp01(Mathf.Sin(x * 0.3f + y * 0.1f)) * 0.4f);
                        grout *= 1f - wet * 0.8f;
                        break;
                    }
                    case 3: // Sparta: moss creeping along the grout, cracked stones
                    {
                        float moss = Smooth(0.45f, 0.7f, Mathf.PerlinNoise(x * 0.03f + 7f, y * 0.03f));
                        c = Color.Lerp(c, new Color(0.36f, 0.5f, 0.16f), (1f - Smooth(2f, 14f, edge)) * moss * 0.75f);
                        break;
                    }
                    case 4: // Egypt: sand drifting over the stones
                    {
                        float sand = Smooth(0.38f, 0.56f, Mathf.PerlinNoise(x * 0.014f + 2f, y * 0.02f + 9f));
                        var sandC = Color.Lerp(new Color(0.96f, 0.84f, 0.58f), new Color(0.9f, 0.74f, 0.45f), Mathf.Abs(Mathf.Sin(y * 0.09f + x * 0.02f + n * 4f)));
                        c = Color.Lerp(c, sandC, sand);
                        grout *= 1f - sand;
                        break;
                    }
                    case 5: // Asgard: snow patches and icy blue stone
                    {
                        float snow = Smooth(0.5f, 0.6f, Mathf.PerlinNoise(x * 0.02f + 4f, y * 0.02f + 1f));
                        c = Color.Lerp(c, new Color(0.75f, 0.88f, 1f), 0.2f);
                        c = Color.Lerp(c, new Color(0.97f, 0.99f, 1f), snow * 0.9f);
                        grout *= 1f - snow;
                        break;
                    }
                    case 6: // Realm of Titans: a golden clock ring with twelve marks
                    {
                        float ring = Mathf.Abs(r - 120f);
                        float ang = Mathf.Atan2(y - center.y, x - center.x) * Mathf.Rad2Deg;
                        float tick = Mathf.Abs(Mathf.Repeat(ang + 15f, 30f) - 15f);
                        bool mark = r > 98f && r < 112f && tick < 2.2f;
                        if (ring < 5f || mark) c = Color.Lerp(c, acc, 0.85f);
                        c = Color.Lerp(c, acc, (1f - Smooth(0f, 30f, Mathf.Abs(r - 120f))) * 0.15f);
                        break;
                    }
                    case 7: // Chaos: rifts glowing through the grout
                    {
                        float rift = Smooth(0.55f, 0.75f, Mathf.PerlinNoise(x * 0.01f + 8f, y * 0.016f + 2f));
                        float rg = 1f - Smooth(0.5f, 4f, edge);
                        c = Color.Lerp(c, new Color(0.85f, 0.35f, 1f), rg * rift);
                        c = Color.Lerp(c, acc, grout * rift * Smooth(0.7f, 0.85f, Mathf.PerlinNoise(x * 0.01f + 8f, y * 0.016f + 2f)) * 0.5f);
                        grout *= 1f - rift;
                        break;
                    }
                }
                c = Color.Lerp(c, c * 0.6f, grout);
                // darker toward the side edges, so the fight reads in the middle
                float side = Mathf.Abs((x + 0.5f) / W * 2f - 1f);
                c = Color.Lerp(c, c * 0.68f, Smooth(0.65f, 1f, side));
                c.a = 1f;
                px[y * W + x] = c;
            }
            tex.SetPixels(px);
            tex.Apply(true, !KeepReadable);
            return Sprite.Create(tex, new Rect(0, 0, W, H), new Vector2(0.5f, 0.5f), W / UnitsWide, 0, SpriteMeshType.FullRect);
        }
    }
}
