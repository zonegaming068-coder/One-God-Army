using System.Collections.Generic;
using UnityEngine;

namespace OneGodArmy
{
    /// <summary>Currency icons: gold coin with a lightning emblem, faceted crystal, essence orb, divine shard.</summary>
    public static partial class PremiumIcons
    {
        static readonly Vector2[] BoltPts = Pts(-0.02f, 0.62f, 0.34f, 0.62f, 0.1f, 0.14f, 0.34f, 0.14f, -0.22f, -0.64f, -0.04f, -0.08f, -0.28f, -0.08f);

        public static Sprite Currency(Currency c)
        {
            switch (c)
            {
                case OneGodArmy.Currency.Gold: return Render("cur_gold", CoinLayers());
                case OneGodArmy.Currency.Crystals: return Render("cur_crystal", CrystalLayers());
                case OneGodArmy.Currency.Essence: return Render("cur_essence", EssenceLayers());
                case OneGodArmy.Currency.DivineShards: return Render("cur_shard", ShardLayers());
                default: return null;
            }
        }

        static List<Layer> CoinLayers()
        {
            var l = new List<Layer>();
            var body = Metal(p => Circle(p, Vector2.zero, 0.84f), Gold, 0.2f, 0.05f);
            body.dome = 0.35f;
            l.Add(body);
            // milled edge: little notches all round the rim
            l.Add(Hole(p =>
            {
                float r = p.magnitude, a = Mathf.Atan2(p.y, p.x);
                float notch = Mathf.Abs(Mathf.Repeat(a * 36f / (2f * Mathf.PI), 1f) - 0.5f) * 2f;
                return Mathf.Max(Mathf.Abs(r - 0.8f) - 0.03f, notch - 0.35f) * 0.6f;
            }, Gold[0]));
            var inner = Metal(p => Circle(p, Vector2.zero, 0.6f), Gold, 0.1f, 0f);
            inner.inset = true; inner.dome = -0.15f;
            l.Add(inner);
            l.Add(Hole(p => Ring(p, Vector2.zero, 0.64f, 0.018f), Gold[0]));
            var bolt = Metal(p => Poly(p, Scale(BoltPts, 0.78f, new Vector2(0.01f, 0f))), new[] { H("8A4A08"), H("FFC63A"), H("FFFBE0") }, 0.07f, 0.03f);
            l.Add(bolt);
            l.Add(Sparkle(new Vector2(-0.42f, 0.46f), 0.2f));
            return l;
        }

        static List<Layer> CrystalLayers()
        {
            var col = H("38C8FF");
            var l = new List<Layer>
            {
                GlowL(p => Circle(p, Vector2.zero, 0.55f), new Color(0.4f, 0.85f, 1f, 0.45f), 0.45f),
                Gem(Pts(0f, 0.93f, 0.56f, 0.42f, 0.56f, -0.38f, 0f, -0.93f, -0.56f, -0.38f, -0.56f, 0.42f), col, 0.42f, 0.045f),
                Sparkle(new Vector2(-0.22f, 0.5f), 0.22f),
                Sparkle(new Vector2(0.3f, -0.3f), 0.12f),
            };
            return l;
        }

        static List<Layer> EssenceLayers()
        {
            var lime = H("8EE02A");
            var l = new List<Layer>
            {
                GlowL(p => Circle(p, new Vector2(0, 0.12f), 0.55f), new Color(0.7f, 1f, 0.3f, 0.5f), 0.4f),
            };
            // gold stand under the orb
            l.Add(Metal(p => Box(p, new Vector2(0, -0.76f), new Vector2(0.4f, 0.1f), 0.07f), Gold, 0.08f, 0.04f));
            l.Add(Metal(p => Box(p, new Vector2(0, -0.6f), new Vector2(0.26f, 0.08f), 0.05f), Gold, 0.07f, 0.04f));
            var orb = Gloss(p => Circle(p, new Vector2(0, 0.12f), 0.64f), lime, 0.55f, 0.045f);
            orb.dome = 0.6f;
            l.Add(orb);
            // swirling soul light inside the glass
            l.Add(GlowL(p =>
            {
                var q = p - new Vector2(0, 0.12f);
                float r = q.magnitude, a = Mathf.Atan2(q.y, q.x);
                float band = Mathf.Abs(Mathf.Repeat(a / (2f * Mathf.PI) + r * 1.6f, 0.5f) - 0.25f) * 4f; // 0 on the arm
                return Mathf.Max(band * 0.12f - 0.035f + r * 0.03f, r - 0.5f);
            }, new Color(0.95f, 1f, 0.7f, 0.85f), 0.06f));
            l.Add(GlowL(p => Circle(p, new Vector2(0, 0.12f), 0.08f), new Color(1f, 1f, 0.9f, 0.9f), 0.2f));
            // glass reflections
            l.Add(GlowL(p => Box(Rot(p - new Vector2(-0.26f, 0.42f), 35f), Vector2.zero, new Vector2(0.17f, 0.06f), 0.06f), new Color(1f, 1f, 1f, 0.8f), 0.04f));
            l.Add(GlowL(p => Circle(p, new Vector2(0.3f, -0.18f), 0.04f), new Color(1f, 1f, 1f, 0.6f), 0.04f));
            return l;
        }

        static List<Layer> ShardLayers()
        {
            var pink = H("FF5CB8");
            var big = Pts(0f, 0.95f, 0.36f, 0.22f, 0.24f, -0.85f, -0.24f, -0.85f, -0.36f, 0.22f);
            var r1 = new Vector2[big.Length];
            for (int i = 0; i < big.Length; i++) r1[i] = Rot(big[i], -14f) * 0.92f + new Vector2(0.1f, 0.02f);
            var r2 = new Vector2[big.Length];
            for (int i = 0; i < big.Length; i++) r2[i] = Rot(big[i], 32f) * 0.46f + new Vector2(-0.46f, -0.38f);
            return new List<Layer>
            {
                GlowL(p => Circle(p, Vector2.zero, 0.5f), new Color(1f, 0.5f, 0.85f, 0.45f), 0.45f),
                Gem(r2, H("C77DFF"), 0.4f, 0.04f),
                Gem(r1, pink, 0.38f, 0.045f),
                Sparkle(new Vector2(-0.05f, 0.55f), 0.2f),
            };
        }
    }
}
