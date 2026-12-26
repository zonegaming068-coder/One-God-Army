using System.Collections.Generic;
using UnityEngine;

namespace OneGodArmy
{
    /// <summary>Painted treasure chests: body and lid are separate sprites on the same canvas, so the lid can fly off
    /// when the chest opens. Brown chests are grained wood; coloured chests are lacquered; trims are real metal.</summary>
    public static partial class PremiumIcons
    {
        public const float LidHinge = 0.02f; // canvas y (-1..1) where the lid meets the body

        static Color[] MetalFrom(Color trim)
        {
            float mx = Mathf.Max(trim.r, Mathf.Max(trim.g, trim.b)), mn = Mathf.Min(trim.r, Mathf.Min(trim.g, trim.b));
            if (trim.r > 0.8f && trim.g > 0.6f && trim.b < 0.62f) return Gold;
            if (mn > 0.78f) return Silver;
            if (trim.r > 0.75f && trim.g > 0.5f && trim.g < 0.7f && trim.b < 0.45f) return Bronze;
            return new[] { Shade(trim, 0.28f), Shade(trim, 0.85f), Tint(trim, 0.75f) };
        }

        static bool IsWoody(Color c) => c.r > c.b + 0.15f && c.g < c.r * 0.8f && c.r < 0.7f;

        static Layer Panel(Sdf s, Color c) => IsWoody(c) ? Wood(s, c, 0.04f) : Gloss(s, c, 0.14f, 0.04f);

        /// <summary>(body, lid) for a chest of this colour and trim; fancy adds a jewel crest on the lid.</summary>
        public static (Sprite body, Sprite lid) Chest(Color wood, Color trim, bool fancy)
        {
            string key = "chest_" + ColorUtility.ToHtmlStringRGB(wood) + ColorUtility.ToHtmlStringRGB(trim) + (fancy ? "f" : "");
            var m = MetalFrom(trim);
            var gemCol = fancy ? H("FF3B5C") : H("3FC8FF");
            if (wood.r > 0.9f && wood.g > 0.9f) gemCol = H("3FC8FF");

            // ---- body
            var b = new List<Layer>();
            Sdf box = p => Box(p, new Vector2(0, -0.37f), new Vector2(0.8f, 0.37f), 0.07f);
            b.Add(Panel(box, wood));
            if (IsWoody(wood))
            {
                b.Add(Hole(p => Mathf.Max(Box(p, new Vector2(0, -0.37f), new Vector2(0.78f, 0.009f)), box(p)), Shade(wood, 0.5f)));
                b.Add(Hole(p => Mathf.Max(Box(p, new Vector2(0, -0.16f), new Vector2(0.78f, 0.009f)), box(p)), Shade(wood, 0.5f)));
                b.Add(Hole(p => Mathf.Max(Box(p, new Vector2(0, -0.58f), new Vector2(0.78f, 0.009f)), box(p)), Shade(wood, 0.5f)));
            }
            b.Add(Metal(p => Box(p, new Vector2(0, -0.69f), new Vector2(0.86f, 0.085f), 0.04f), m, 0.07f, 0.035f));
            b.Add(Metal(p => Box(p, new Vector2(0, -0.04f), new Vector2(0.86f, 0.075f), 0.04f), m, 0.07f, 0.035f));
            for (int s = -1; s <= 1; s += 2)
            {
                float x = s * 0.5f;
                b.Add(Metal(p => Box(p, new Vector2(x, -0.37f), new Vector2(0.085f, 0.36f), 0.03f), m, 0.06f, 0.03f));
                foreach (var yy in new[] { -0.2f, -0.54f })
                {
                    float y = yy;
                    b.Add(Metal(p => Circle(p, new Vector2(x, y), 0.035f), m, 0.04f, 0.015f));
                }
                // corner plates
                float cx = s * 0.8f, ix = s * 0.6f;
                var t1 = Pts(cx, -0.04f, ix, -0.04f, cx, -0.24f);
                var t2 = Pts(cx, -0.69f, ix, -0.69f, cx, -0.49f);
                b.Add(Metal(p => Poly(p, t1), m, 0.05f, 0.03f));
                b.Add(Metal(p => Poly(p, t2), m, 0.05f, 0.03f));
            }
            // lock plate, keyhole and a gem
            b.Add(Metal(p => Mathf.Min(Box(p, new Vector2(0, -0.18f), new Vector2(0.17f, 0.17f), 0.06f), Circle(p, new Vector2(0, -0.36f), 0.12f)), m, 0.07f, 0.035f));
            b.Add(Hole(p => Mathf.Min(Circle(p, new Vector2(0, -0.26f), 0.045f), Box(p, new Vector2(0, -0.34f), new Vector2(0.02f, 0.06f), 0.01f)), H("1A0E08")));
            b.Add(Gem(Pts(0f, -0.02f, 0.09f, -0.1f, 0f, -0.18f, -0.09f, -0.1f), gemCol, 0.4f, 0.025f));
            var body = Render(key + "_b", b, 0.55f);

            // ---- lid
            var l = new List<Layer>();
            Sdf dome = p => Mathf.Max(Box(new Vector2(p.x, (p.y - LidHinge) * 1.0f), new Vector2(0, 0.26f), new Vector2(0.8f, 0.3f), 0.28f), LidHinge - p.y);
            l.Add(Panel(dome, Color.Lerp(wood, Color.white, 0.06f)));
            if (IsWoody(wood))
                l.Add(Hole(p => Mathf.Max(Box(p, new Vector2(0, 0.3f), new Vector2(0.78f, 0.009f)), dome(p)), Shade(wood, 0.5f)));
            for (int s = -1; s <= 1; s += 2)
            {
                float x = s * 0.5f;
                l.Add(Metal(p => Mathf.Max(Box(p, new Vector2(x, 0.3f), new Vector2(0.085f, 0.4f), 0.03f), dome(p) - 0.0f), m, 0.06f, 0.03f));
            }
            l.Add(Metal(p => Box(p, new Vector2(0, 0.08f), new Vector2(0.86f, 0.065f), 0.04f), m, 0.06f, 0.035f));
            if (fancy)
            {
                l.Add(Metal(p => Mathf.Min(Box(p, new Vector2(0, 0.42f), new Vector2(0.2f, 0.14f), 0.08f), Circle(p, new Vector2(0, 0.56f), 0.1f)), m, 0.07f, 0.035f));
                l.Add(Gem(Pts(0f, 0.6f, 0.1f, 0.44f, 0f, 0.3f, -0.1f, 0.44f), gemCol, 0.38f, 0.025f));
                l.Add(Sparkle(new Vector2(-0.06f, 0.55f), 0.1f));
            }
            else
                l.Add(Metal(p => Box(p, new Vector2(0, 0.34f), new Vector2(0.11f, 0.1f), 0.05f), m, 0.06f, 0.03f));
            var lid = Render(key + "_l", l, 0f);
            return (body, lid);
        }
    }
}
