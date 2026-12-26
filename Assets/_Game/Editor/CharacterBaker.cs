using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEngine;
using P = OneGodArmy.PremiumIcons;

namespace OneGodArmy.EditorTools
{
    /// <summary>
    /// Renders a painted character (PremiumIcons character painter) into one 1008 px atlas of 168 px cells and writes
    /// ArtSource/Painted/&lt;id&gt;.json, an entry in the hero/enemy sprite format (cell, rects, clips, pivot, ppu, eyes,
    /// muzzle). Tools/merge_painted.py puts the entry into hero_sprites.json / enemy_sprites.json; the normal builders
    /// then make the animation set exactly as for the pack art.
    /// </summary>
    public static class CharacterBaker
    {
        public const int Cell = 168, Cols = 6;
        public const float Span = 1.4f;
        static readonly Vector2 Min = new Vector2(-0.7f, -0.08f);

        // frames per clip baked (fits 6 x 6 = 36 cells)
        static readonly Dictionary<string, int> Budget = new Dictionary<string, int>
        { { "idle", 6 }, { "walk", 6 }, { "attack", 6 }, { "hit", 3 }, { "death", 6 }, { "spawn", 3 }, { "ability", 6 } };

        public static string BakeHuman(P.HumanSpec h, string atlasPath, string world, float height, float shadowWidth)
        {
            var clips = P.HumanClips(h);
            var idle = clips[0].pose(0);
            var sk = P.Solve(idle, h.build);
            var eyes = Frac(sk.head.W(0.083f * h.build.headScale, 0.152f * h.build.headScale));
            var muzzle = Frac(h.weapon == P.Weapon.Bow || h.weapon == P.Weapon.Staff ? sk.wpnF.W(0f, 0.33f) : sk.wpnF.W(0f, 0.3f));
            return Bake(h.id, clips, (c, i) => P.PaintHuman(h, c.pose(i)), atlasPath, world, height, Cell / Span / height, shadowWidth, eyes, muzzle);
        }

        /// <summary>Creatures: scale so the idle figure's top sits at the old art's height; eyes and mouth from the idle frame's outline.</summary>
        public static string BakeBeast(P.BeastSpec b, string atlasPath, string world, float height, float shadowWidth)
        {
            var clips = P.BeastClips(b);
            var px = P.RenderCell(P.PaintBeast(b, clips[0].beast(0)), Min, Span, Cell);
            int top = 0, right = 0, left = Cell;
            for (int y = 0; y < Cell; y++) for (int x = 0; x < Cell; x++) if (px[y * Cell + x].a > 60) { top = Mathf.Max(top, y); right = Mathf.Max(right, x); left = Mathf.Min(left, x); }
            float pivotPx = -Min.y / Span * Cell;
            float ppu = Mathf.Max(20f, (top - pivotPx) / height);
            // head is the rightmost mass: find the topmost opaque pixel within the right fifth
            int hx = right - (right - left) / 6, hy = 0;
            for (int y = 0; y < Cell; y++) if (px[y * Cell + hx].a > 60) hy = Mathf.Max(hy, y);
            var eyes = new Vector2(hx / (float)Cell, (hy - Cell * 0.03f) / Cell);
            var muzzle = new Vector2(right / (float)Cell, (hy - Cell * 0.07f) / Cell);
            return Bake(b.id, clips, (c, i) => P.PaintBeast(b, c.beast(i)), atlasPath, world, height, ppu, shadowWidth, eyes, muzzle);
        }

        /// <summary>Card/menu portrait: the idle pose rendered sharp at 512, cropped to the figure, fitted into 256 x 256.</summary>
        public static void Portrait(List<P.Layer> layers, string outPath)
        {
            const int R = 512, O = 256;
            var px = P.RenderCell(layers, Min, Span, R);
            int x0 = R, x1 = 0, y0 = R, y1 = 0;
            for (int y = 0; y < R; y++) for (int x = 0; x < R; x++) if (px[y * R + x].a > 8) { x0 = Mathf.Min(x0, x); x1 = Mathf.Max(x1, x); y0 = Mathf.Min(y0, y); y1 = Mathf.Max(y1, y); }
            int w = x1 - x0 + 1, h = y1 - y0 + 1;
            float k = (O - 12) / (float)Mathf.Max(w, h);
            var src = new Texture2D(R, R, TextureFormat.RGBA32, false); src.SetPixels32(px); src.Apply();
            var outT = new Texture2D(O, O, TextureFormat.RGBA32, false);
            var clear = new Color32[O * O]; outT.SetPixels32(clear);
            int ow = Mathf.RoundToInt(w * k), oh = Mathf.RoundToInt(h * k);
            int ox = (O - ow) / 2, oy = 6;
            for (int y = 0; y < oh; y++)
                for (int x = 0; x < ow; x++)
                {
                    // box filter over the source pixels this output pixel covers (premultiplied so edges stay clean)
                    float sx0 = x0 + x / k, sy0 = y0 + y / k, sx1 = x0 + (x + 1) / k, sy1 = y0 + (y + 1) / k;
                    Vector4 acc = Vector4.zero; int cnt = 0;
                    for (int sy = (int)sy0; sy < Mathf.CeilToInt(sy1); sy++)
                        for (int sx = (int)sx0; sx < Mathf.CeilToInt(sx1); sx++)
                        {
                            var c = (Color)px[Mathf.Clamp(sy, 0, R - 1) * R + Mathf.Clamp(sx, 0, R - 1)];
                            acc += new Vector4(c.r * c.a, c.g * c.a, c.b * c.a, c.a); cnt++;
                        }
                    acc /= Mathf.Max(1, cnt);
                    outT.SetPixel(ox + x, oy + y, acc.w > 0.001f ? new Color(acc.x / acc.w, acc.y / acc.w, acc.z / acc.w, acc.w) : Color.clear);
                }
            outT.Apply();
            File.WriteAllBytes(outPath, outT.EncodeToPNG());
            Object.DestroyImmediate(src); Object.DestroyImmediate(outT);
        }

        public static void PortraitHuman(P.HumanSpec h, string outPath) => Portrait(P.PaintHuman(h, P.HumanClips(h)[0].pose(0)), outPath);
        public static void PortraitBeast(P.BeastSpec b, string outPath) => Portrait(P.PaintBeast(b, P.BeastClips(b)[0].beast(0)), outPath);

        static Vector2 Frac(Vector2 w) => new Vector2((w.x - Min.x) / Span, (w.y - Min.y) / Span);

        static string Bake(string id, List<P.ClipDef> clips, System.Func<P.ClipDef, int, List<P.Layer>> paint, string atlasPath, string world,
                           float height, float ppu, float shadowWidth, Vector2 eyes, Vector2 muzzle)
        {
            var frames = new List<Color32[]>();
            var clipJson = new List<string>();
            foreach (var c in clips)
            {
                int n = Budget.TryGetValue(c.name, out var b) ? b : c.frames;
                var idx = new List<int>();
                for (int i = 0; i < n; i++)
                {
                    // sample the authored clip evenly; loops do not repeat the first pose at the end
                    float t = c.loop ? i / (float)n : (n == 1 ? 0f : i / (float)(n - 1));
                    int src = c.loop ? Mathf.RoundToInt(t * c.frames) % c.frames : Mathf.RoundToInt(t * (c.frames - 1));
                    frames.Add(P.RenderCell(paint(c, src), Min, Span, Cell));
                    idx.Add(frames.Count - 1);
                }
                // hold the last death pose and play attacks with the impact on the strongest frame
                if (c.name == "death") idx.Add(idx[idx.Count - 1]);
                float fps = c.name == "walk" ? 10f : c.name == "idle" ? 6f : c.name == "hit" ? 12f : c.name == "death" ? 9f : 11f;
                int impact = c.impact < 0 ? -1 : Mathf.Clamp(Mathf.RoundToInt(c.impact / (float)(c.frames - 1) * (n - 1)), 0, n - 1);
                clipJson.Add($"\"{c.name}\":{{\"frames\":[{string.Join(",", idx)}],\"fps\":{fps},\"loop\":{(c.loop ? "true" : "false")},\"impactFrame\":{impact}}}");
            }
            int rows = Mathf.CeilToInt(frames.Count / (float)Cols);
            int W = Cols * Cell, Hh = rows * Cell;
            var tex = new Texture2D(W, Hh, TextureFormat.RGBA32, false);
            tex.SetPixels32(new Color32[W * Hh]);
            var rects = new StringBuilder();
            for (int i = 0; i < frames.Count; i++)
            {
                int x = (i % Cols) * Cell, y = Hh - (i / Cols + 1) * Cell;
                tex.SetPixels32(x, y, Cell, Cell, frames[i]);
                rects.Append(i == 0 ? "" : ",").Append($"{{\"page\":0,\"x\":{x},\"y\":{y}}}");
            }
            Directory.CreateDirectory(Path.GetDirectoryName(atlasPath));
            File.WriteAllBytes(atlasPath, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);

            string atlasName = world + "/" + Path.GetFileName(atlasPath);
            string json = "{" + $"\"id\":\"{id}\",\"world\":\"{world}\",\"atlases\":[\"{atlasName}\"],\"atlasSizes\":[[{W},{Hh}]],\"cell\":[{Cell},{Cell}]," +
                          $"\"rects\":[{rects}],\"pivot\":[0.5,{(-Min.y / Span):0.#####}],\"pixelsPerUnit\":{ppu:0.###},\"height\":{height:0.#####}," +
                          $"\"eyes\":[{eyes.x:0.####},{eyes.y:0.####}],\"muzzle\":[{muzzle.x:0.####},{muzzle.y:0.####}],\"shadowWidth\":{shadowWidth:0.###}," +
                          $"\"clips\":{{{string.Join(",", clipJson)}}},\"painted\":true}}";
            Directory.CreateDirectory("ArtSource/Painted");
            File.WriteAllText($"ArtSource/Painted/{id}.json", json);
            return $"{id}: {frames.Count} frames, {W}x{Hh}";
        }
    }
}
