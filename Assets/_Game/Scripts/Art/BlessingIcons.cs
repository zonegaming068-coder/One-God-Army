using System;
using System.Collections.Generic;
using UnityEngine;

namespace OneGodArmy
{
    /// <summary>
    /// Painted blessing icons, generated at run time from what each blessing gives: a cartoon object (sword, heart, mana
    /// drop, shield, clock, flame...) with a thick dark outline, top light, a rim highlight and a soft shadow, plus a small
    /// badge (green plus, up arrow, skull...) where it helps. One texture per effect, made the first time it is shown.
    /// </summary>
    public static partial class BlessingIcons
    {
        delegate float Sdf(Vector2 p);

        struct Layer
        {
            public Sdf sdf;
            public Color top, bottom;
            public bool outline;
        }

        const int Size = 192;
        /// <summary>Editor checks: keep the pixels readable (contact sheets).</summary>
        public static bool KeepReadable;
        public static void ClearCache() => cache.Clear();
        static readonly Dictionary<string, Sprite> cache = new Dictionary<string, Sprite>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetCache() => cache.Clear();

        public static Sprite For(BlessingDefinition b) => b == null ? null : For(b.effect, b.hasGodRestriction ? b.exclusiveGod.ToString() : "");

        public static Sprite For(BlessingEffect e, string variant = "")
        {
            string key = e + variant;
            if (cache.TryGetValue(key, out var s) && s != null) return s;
            s = Paint(Design(e), key);
            cache[key] = s;
            return s;
        }

        // ------------------------------------------------------------ palette

        static Color H(string hex) => ColorUtility.TryParseHtmlString("#" + hex, out var c) ? c : Color.magenta;
        static readonly Color Steel = H("E7EEF6"), SteelDark = H("8FA3B8");
        static readonly Color Gold = H("FFE066"), GoldDark = H("E79A12");
        static readonly Color Red = H("FF6B6B"), RedDark = H("C81E3A");
        static readonly Color Mana = H("F08CFF"), ManaDark = H("9B2CCB");
        static readonly Color Ice = H("BFF6FF"), IceDark = H("43B5E8");
        static readonly Color Leaf = H("8DF07A"), LeafDark = H("1FA34A");
        static readonly Color Fire = H("FFD15A"), FireDark = H("FF4D1A");
        static readonly Color Wood = H("C98A4B"), WoodDark = H("7A4A22");
        static readonly Color Bone = H("FFF6E0"), BoneDark = H("C9B793");
        static readonly Color Sky = H("8FC8FF"), SkyDark = H("3A6FE0");
        static readonly Color Ink = H("2A2140");

        static Layer L(Sdf s, Color top, Color bottom, bool outline = true) => new Layer { sdf = s, top = top, bottom = bottom, outline = outline };

        // ------------------------------------------------------------ shapes (coordinates -1..1, y up)

        static float Circle(Vector2 p, Vector2 c, float r) => (p - c).magnitude - r;

        static float Box(Vector2 p, Vector2 c, Vector2 half, float round = 0f)
        {
            var d = new Vector2(Mathf.Abs(p.x - c.x), Mathf.Abs(p.y - c.y)) - half + new Vector2(round, round);
            return new Vector2(Mathf.Max(d.x, 0), Mathf.Max(d.y, 0)).magnitude + Mathf.Min(Mathf.Max(d.x, d.y), 0) - round;
        }

        static float Segment(Vector2 p, Vector2 a, Vector2 b, float r)
        {
            Vector2 pa = p - a, ba = b - a;
            float h = Mathf.Clamp01(Vector2.Dot(pa, ba) / Vector2.Dot(ba, ba));
            return (pa - ba * h).magnitude - r;
        }

        static float Poly(Vector2 p, Vector2[] v)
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

        static Vector2 V(float x, float y) => new Vector2(x, y);
        static Vector2 Rot(Vector2 p, float deg) { float r = deg * Mathf.Deg2Rad, c = Mathf.Cos(r), s = Mathf.Sin(r); return new Vector2(c * p.x + s * p.y, -s * p.x + c * p.y); }

        /// <summary>Moves, scales and turns a shape: the shape is drawn at center c, scale k, rotated by deg.</summary>
        static Sdf Xf(Sdf s, Vector2 c, float k = 1f, float deg = 0f) => p => s(Rot((p - c) / k, deg)) * k;
        static Sdf Union(params Sdf[] s) => p => { float d = 9f; foreach (var f in s) d = Mathf.Min(d, f(p)); return d; };
        static Sdf Minus(Sdf a, Sdf b) => p => Mathf.Max(a(p), -b(p));

        static Sdf HeartShape => p =>
        {
            p = new Vector2(Mathf.Abs(p.x), p.y + 0.05f);
            float c = Circle(p, V(0.36f, 0.28f), 0.4f);
            float t = Poly(p, new[] { V(0f, -0.82f), V(0.62f, 0.05f), V(0.05f, 0.5f), V(-0.3f, 0.5f), V(-0.3f, -0.5f) });
            return Mathf.Min(c, t);
        };

        static Sdf DropShape => p => Mathf.Min(Circle(p, V(0, -0.25f), 0.55f), Poly(p, new[] { V(0, 0.9f), V(-0.48f, -0.02f), V(0.48f, -0.02f) }));

        static Sdf BoltShape => p => Poly(p, new[] { V(0.18f, 0.92f), V(-0.5f, -0.05f), V(-0.05f, -0.05f), V(-0.22f, -0.92f), V(0.52f, 0.12f), V(0.07f, 0.12f), V(0.28f, 0.92f) });

        static Sdf ShieldShape => p => Poly(p, new[] { V(-0.7f, 0.72f), V(0f, 0.88f), V(0.7f, 0.72f), V(0.68f, 0.05f), V(0.45f, -0.45f), V(0f, -0.88f), V(-0.45f, -0.45f), V(-0.68f, 0.05f) });

        static Sdf StarShape(int n, float outer, float inner) => p =>
        {
            var v = new Vector2[n * 2];
            for (int i = 0; i < n * 2; i++)
            {
                float a = Mathf.PI / 2 + i * Mathf.PI / n;
                float r = i % 2 == 0 ? outer : inner;
                v[i] = new Vector2(Mathf.Cos(a) * r, Mathf.Sin(a) * r);
            }
            return Poly(p, v);
        };

        static Sdf FlameShape => p => Mathf.Min(Circle(p, V(0, -0.35f), 0.5f),
            Poly(p, new[] { V(0.05f, 0.95f), V(-0.5f, -0.25f), V(-0.2f, 0.05f), V(-0.12f, 0.35f), V(0.2f, 0.1f), V(0.5f, -0.25f) }));

        static Sdf SkullShape => Minus(
            Union(p => Circle(p, V(0, 0.12f), 0.62f), p => Box(p, V(0, -0.45f), V(0.38f, 0.25f), 0.12f)),
            Union(p => Circle(p, V(-0.25f, 0.05f), 0.17f), p => Circle(p, V(0.25f, 0.05f), 0.17f),
                  p => Poly(p, new[] { V(0, -0.12f), V(-0.08f, -0.28f), V(0.08f, -0.28f) }),
                  p => Box(p, V(-0.13f, -0.6f), V(0.035f, 0.12f)), p => Box(p, V(0.13f, -0.6f), V(0.035f, 0.12f))));

        static Sdf ClockFace => p => Circle(p, Vector2.zero, 0.8f);
        static Sdf ClockHands => Union(p => Segment(p, Vector2.zero, V(0, 0.5f), 0.07f), p => Segment(p, Vector2.zero, V(0.35f, -0.15f), 0.07f), p => Circle(p, Vector2.zero, 0.11f));

        static Sdf SwordShape => Union(
            p => Poly(p, new[] { V(0, 0.95f), V(-0.14f, 0.75f), V(-0.14f, -0.35f), V(0.14f, -0.35f), V(0.14f, 0.75f) }),
            p => Box(p, V(0, -0.42f), V(0.42f, 0.08f), 0.06f),
            p => Box(p, V(0, -0.68f), V(0.08f, 0.2f), 0.04f),
            p => Circle(p, V(0, -0.9f), 0.11f));

        static Sdf SnowShape => p =>
        {
            float d = 9f;
            for (int i = 0; i < 3; i++)
            {
                var q = Rot(p, i * 60f);
                d = Mathf.Min(d, Segment(q, V(0, -0.82f), V(0, 0.82f), 0.09f));
                q = new Vector2(Mathf.Abs(q.x), Mathf.Abs(q.y));
                d = Mathf.Min(d, Segment(q, V(0, 0.5f), V(0.22f, 0.72f), 0.07f));
            }
            return d;
        };

        static Sdf CoinShape => p => Circle(p, Vector2.zero, 0.75f);
        static Sdf CoinInner => p => Mathf.Abs(Circle(p, Vector2.zero, 0.52f)) - 0.05f;

        static Sdf CloudShape => Union(p => Circle(p, V(-0.38f, 0.05f), 0.36f), p => Circle(p, V(0.05f, 0.25f), 0.46f), p => Circle(p, V(0.45f, 0.02f), 0.33f), p => Box(p, V(0.02f, -0.12f), V(0.75f, 0.2f), 0.2f));

        static Sdf CrownShape => p => Poly(p, new[] { V(-0.8f, -0.5f), V(-0.85f, 0.45f), V(-0.4f, 0.05f), V(0, 0.6f), V(0.4f, 0.05f), V(0.85f, 0.45f), V(0.8f, -0.5f) });

        static Sdf AnkhShape => Union(p => Mathf.Abs(Circle(p, V(0, 0.42f), 0.3f)) - 0.11f, p => Box(p, V(0, -0.35f), V(0.12f, 0.55f)), p => Box(p, V(0, 0.02f), V(0.55f, 0.11f)));

        static Sdf CrossShape => Union(p => Box(p, Vector2.zero, V(0.24f, 0.72f), 0.1f), p => Box(p, Vector2.zero, V(0.72f, 0.24f), 0.1f));

        static Sdf ArrowUpShape => p => Poly(p, new[] { V(0, 0.85f), V(-0.6f, 0.1f), V(-0.24f, 0.1f), V(-0.24f, -0.8f), V(0.24f, -0.8f), V(0.24f, 0.1f), V(0.6f, 0.1f) });

        static Sdf ChevronShape => p =>
        {
            var q = new Vector2(p.x, Mathf.Abs(p.y));
            return Mathf.Min(Segment(q, V(-0.75f, 0.55f), V(-0.15f, 0f), 0.13f), Segment(q, V(0.05f, 0.55f), V(0.65f, 0f), 0.13f));
        };

        static Sdf HourglassShape => Union(p => Poly(p, new[] { V(-0.55f, 0.75f), V(0.55f, 0.75f), V(0.05f, 0f), V(-0.05f, 0f) }),
            p => Poly(p, new[] { V(-0.55f, -0.75f), V(-0.05f, 0f), V(0.05f, 0f), V(0.55f, -0.75f) }));

        static Sdf HourglassFrame => Union(p => Box(p, V(0, 0.82f), V(0.68f, 0.09f), 0.04f), p => Box(p, V(0, -0.82f), V(0.68f, 0.09f), 0.04f));

        static Sdf SpikeRing => p =>
        {
            float a = Mathf.Atan2(p.y, p.x), r = p.magnitude;
            float t = Mathf.Abs(Mathf.Repeat(a * 8f / (2f * Mathf.PI) + 0.5f, 1f) - 0.5f) * 2f;
            float spikes = 0.55f + 0.33f * (1f - t);
            return Mathf.Max(r - spikes, -(r - 0.28f)) * 0.8f;
        };

        static Sdf WingShape => p =>
        {
            float d = 9f;
            for (int i = 0; i < 4; i++) d = Mathf.Min(d, Segment(p, V(-0.5f, 0.35f - i * 0.05f), V(0.55f - i * 0.1f, 0.6f - i * 0.38f), 0.2f - i * 0.025f));
            return d;
        };

        static Sdf BootShape => p => Mathf.Min(Circle(p, V(0.48f, -0.52f), 0.24f), Poly(p, new[] { V(-0.35f, 0.75f), V(0.15f, 0.75f), V(0.15f, -0.2f), V(0.7f, -0.35f), V(0.72f, -0.75f), V(-0.4f, -0.75f) }));

        static Sdf EyeShape => p => Mathf.Max(Circle(p, V(0, -0.55f), 0.95f), Circle(p, V(0, 0.55f), 0.95f));

        static Sdf BottleShape => Union(p => Circle(p, V(0, -0.3f), 0.55f), p => Box(p, V(0, 0.35f), V(0.2f, 0.3f), 0.05f));

        static Sdf WaveShape => p =>
        {
            float y = 0.22f * Mathf.Sin(p.x * 4.2f);
            return Mathf.Max(Mathf.Abs(p.y - y) - 0.2f, Mathf.Abs(p.x) - 0.85f);
        };

        static Sdf ArrowShape => Union(p => Segment(p, V(-0.65f, -0.65f), V(0.45f, 0.45f), 0.08f),
            p => Poly(p, new[] { V(0.75f, 0.75f), V(0.2f, 0.6f), V(0.6f, 0.2f) }),
            p => Poly(p, new[] { V(-0.7f, -0.45f), V(-0.45f, -0.7f), V(-0.85f, -0.85f) }));

        static Sdf TargetRings => p => { float r = p.magnitude; return Mathf.Min(Mathf.Abs(r - 0.7f) - 0.1f, Mathf.Abs(r - 0.38f) - 0.1f); };

        // ------------------------------------------------------------ icons

        static List<Layer> Icon(params Layer[] l) => new List<Layer>(l);
        static Layer Small(Layer l, Vector2 c, float k) { l.sdf = Xf(l.sdf, c, k); return l; }
        static readonly Vector2 BadgeAt = V(0.5f, -0.5f);

        static Layer[] Plus(Color top, Color bottom) => new[] { Small(L(CrossShape, top, bottom), BadgeAt, 0.42f) };
        static Layer[] Up() => new[] { Small(L(ArrowUpShape, Leaf, LeafDark), BadgeAt, 0.42f) };
        static Layer[] SkullBadge() => new[] { Small(L(SkullShape, Bone, BoneDark), BadgeAt, 0.42f) };

        static List<Layer> With(List<Layer> l, params Layer[] more) { l.AddRange(more); return l; }

        static List<Layer> Sword(Color top, Color bottom, float deg = -35f) => Icon(L(Xf(SwordShape, Vector2.zero, 0.95f, deg), top, bottom));
        static List<Layer> Heart(Color top, Color bottom) => Icon(L(Xf(HeartShape, V(-0.05f, 0.05f), 0.95f), top, bottom));
        static List<Layer> Drop(Color top, Color bottom) => Icon(L(Xf(DropShape, V(-0.08f, 0.05f), 0.9f), top, bottom));
        static List<Layer> Bolt(Color top, Color bottom) => Icon(L(BoltShape, top, bottom));
        static List<Layer> Shield(Color top, Color bottom) => Icon(L(Xf(ShieldShape, Vector2.zero, 0.95f), top, bottom));
        static List<Layer> Clock(Color face, Color rim) => Icon(L(ClockFace, face, rim), L(ClockHands, Ink, Ink, false));

        static List<Layer> Design(BlessingEffect e)
        {
            switch (e)
            {
                case BlessingEffect.HeroDamagePct: return With(Sword(Steel, SteelDark), Plus(Leaf, LeafDark));
                case BlessingEffect.GodDamagePct: return With(Bolt(Gold, GoldDark), Small(L(CrownShape, Gold, GoldDark), V(-0.55f, 0.66f), 0.34f));
                case BlessingEffect.HeroHealthPct: return With(Heart(Red, RedDark), Plus(Leaf, LeafDark));
                case BlessingEffect.GodHealthPct: return With(Heart(Gold, GoldDark), Plus(Leaf, LeafDark));
                case BlessingEffect.AttackSpeedPct: return Icon(L(Xf(ChevronShape, Vector2.zero, 0.9f), Fire, FireDark));
                case BlessingEffect.ManaRegenPct: return With(Drop(Mana, ManaDark), Plus(Leaf, LeafDark));
                case BlessingEffect.UltChargePct: return Icon(L(StarShape(12, 0.88f, 0.62f), Fire, FireDark), L(p => Circle(p, Vector2.zero, 0.48f), Gold, GoldDark));
                case BlessingEffect.CritChance: return With(Icon(L(StarShape(8, 0.9f, 0.42f), Gold, GoldDark)), Plus(Leaf, LeafDark));
                case BlessingEffect.CritDamage: return Icon(L(StarShape(8, 0.9f, 0.42f), Red, RedDark), L(Xf(StarShape(4, 0.4f, 0.16f), Vector2.zero), Bone, Gold));
                case BlessingEffect.Lifesteal: return With(Drop(Red, RedDark), Small(L(HeartShape, Leaf, LeafDark), BadgeAt, 0.42f));
                case BlessingEffect.DamageReduction: return Shield(Steel, SteelDark);
                case BlessingEffect.TankHealthPct: return With(Shield(Sky, SkyDark), Small(L(HeartShape, Red, RedDark), V(0, 0.02f), 0.45f));
                case BlessingEffect.RangedDamagePct: return Icon(L(ArrowShape, Wood, WoodDark), Small(L(BoltShape, Gold, GoldDark), V(-0.45f, 0.5f), 0.3f));
                case BlessingEffect.HealingPct: return Icon(L(Xf(CrossShape, Vector2.zero, 1.05f), Leaf, LeafDark));
                case BlessingEffect.FlyingPct: return Icon(L(Xf(WingShape, V(0, 0.05f), 1.05f), Bone, SkyDark));
                case BlessingEffect.ElementalResonance:
                    return Icon(L(p => Circle(p, V(-0.38f, 0.32f), 0.33f), Fire, FireDark), L(p => Circle(p, V(0.38f, 0.32f), 0.33f), Ice, IceDark),
                        L(p => Circle(p, V(0f, -0.32f), 0.33f), Leaf, LeafDark));
                case BlessingEffect.Phalanx: return Icon(L(Xf(SwordShape, V(0.1f, 0.05f), 0.95f, 25f), Steel, SteelDark), L(Xf(ShieldShape, V(-0.2f, -0.1f), 0.62f), Sky, SkyDark));
                case BlessingEffect.HumbleHeroes: return With(Shield(Wood, WoodDark), Small(L(StarShape(5, 0.9f, 0.4f), Gold, GoldDark), V(0, 0.05f), 0.5f));
                case BlessingEffect.LegendaryAwakening: return Icon(L(Xf(CrownShape, V(0, 0.05f), 0.95f), Gold, GoldDark), L(p => Circle(p, V(0, -0.2f), 0.14f), Red, RedDark));
                case BlessingEffect.ElementDamagePct: return With(Bolt(Sky, SkyDark), Up());
                case BlessingEffect.ChainJumps: return Icon(L(Xf(BoltShape, V(-0.3f, 0.1f), 0.75f), Sky, SkyDark), L(Xf(BoltShape, V(0.35f, -0.1f), 0.75f), Gold, GoldDark));
                case BlessingEffect.ExecuteThreshold: return Icon(L(Xf(SkullShape, Vector2.zero, 1.05f), Bone, BoneDark), L(Xf(SwordShape, V(0.55f, -0.5f), 0.45f, 40f), Red, RedDark));
                case BlessingEffect.BurnOnHit: return Icon(L(Xf(FlameShape, V(0, 0.02f), 0.95f), Fire, FireDark), L(p => Circle(p, V(0, -0.4f), 0.24f), H("FFF6C0"), Fire, false));
                case BlessingEffect.PoisonOnHit:
                    return Icon(L(BottleShape, Leaf, LeafDark), L(p => Box(p, V(0, 0.72f), V(0.15f, 0.1f), 0.04f), Wood, WoodDark),
                        L(p => Circle(p, V(-0.15f, -0.25f), 0.1f), H("D8FFD0"), Leaf, false), L(p => Circle(p, V(0.18f, -0.42f), 0.07f), H("D8FFD0"), Leaf, false));
                case BlessingEffect.Thorns: return Icon(L(SpikeRing, H("A0E070"), H("3C8A2A")));
                case BlessingEffect.GodRevive: return Icon(L(Xf(AnkhShape, V(0, 0.05f), 1f), Gold, GoldDark));
                case BlessingEffect.PeriodicShield: return With(Shield(Sky, SkyDark), Small(L(ClockFace, Bone, BoneDark), BadgeAt, 0.4f), Small(L(ClockHands, Ink, Ink, false), BadgeAt, 0.4f));
                case BlessingEffect.HealingRain:
                    return Icon(L(Xf(CloudShape, V(0, 0.3f), 0.85f), Bone, SkyDark),
                        L(Xf(DropShape, V(-0.4f, -0.5f), 0.28f), Leaf, LeafDark), L(Xf(DropShape, V(0.05f, -0.62f), 0.28f), Leaf, LeafDark), L(Xf(DropShape, V(0.48f, -0.48f), 0.28f), Leaf, LeafDark));
                case BlessingEffect.GodRegen: return With(Heart(Gold, GoldDark), Small(L(CrossShape, Leaf, LeafDark), V(0, 0.02f), 0.38f));
                case BlessingEffect.HeroResurrection: return Icon(L(Xf(AnkhShape, V(0, 0.05f), 1f), Leaf, LeafDark), Small(L(StarShape(4, 0.9f, 0.3f), Bone, Gold), V(0.55f, 0.55f), 0.32f));
                case BlessingEffect.FrozenTime: return Icon(L(Xf(HourglassShape, Vector2.zero, 0.95f), Ice, IceDark), L(Xf(HourglassFrame, Vector2.zero, 0.95f), Wood, WoodDark));
                case BlessingEffect.SlowOnHit: return Icon(L(Xf(EyeShape, Vector2.zero, 0.95f), Bone, BoneDark), L(p => Circle(p, Vector2.zero, 0.34f), Leaf, LeafDark), L(p => Box(p, Vector2.zero, V(0.07f, 0.26f), 0.06f), Ink, Ink, false));
                case BlessingEffect.ExtraSummonChance: return Icon(L(Xf(SwordShape, V(-0.05f, 0f), 0.95f, -35f), Steel, SteelDark), L(Xf(SwordShape, V(0.05f, 0f), 0.95f, 35f), Steel, SteelDark));
                case BlessingEffect.StartMana: return With(Drop(Mana, ManaDark), Up());
                case BlessingEffect.ManaOnKill: return With(Drop(Mana, ManaDark), SkullBadge());
                case BlessingEffect.SummonCooldownPct: return With(Clock(Bone, SkyDark), Small(L(ChevronShape, Leaf, LeafDark), BadgeAt, 0.4f));
                case BlessingEffect.AbilityCooldownPct: return With(Clock(Bone, ManaDark), Small(L(BoltShape, Gold, GoldDark), BadgeAt, 0.4f));
                case BlessingEffect.MoveSpeedPct: return Icon(L(Xf(BootShape, V(0.05f, -0.05f), 0.95f), Wood, WoodDark), Small(L(WingShape, Bone, SkyDark), V(-0.45f, 0.35f), 0.5f));
                case BlessingEffect.GodRangePct: return Icon(L(TargetRings, Red, RedDark), L(p => Circle(p, Vector2.zero, 0.14f), Red, RedDark), Small(L(ArrowUpShape, Leaf, LeafDark), BadgeAt, 0.4f));
                case BlessingEffect.RewardPct: return Icon(L(Xf(CoinShape, V(-0.25f, -0.2f), 0.75f), Gold, GoldDark), L(Xf(CoinShape, V(0.2f, 0.2f), 0.75f), Gold, GoldDark), L(Xf(CoinInner, V(0.2f, 0.2f), 0.75f), GoldDark, GoldDark, false), Small(L(CrossShape, Leaf, LeafDark), BadgeAt, 0.4f));
                case BlessingEffect.GoldOnKill: return With(Icon(L(CoinShape, Gold, GoldDark), L(CoinInner, GoldDark, GoldDark, false)), SkullBadge());
                case BlessingEffect.StormCaller: return Icon(L(Xf(CloudShape, V(0, 0.32f), 0.85f), Steel, SteelDark), L(Xf(BoltShape, V(0.05f, -0.42f), 0.55f), Gold, GoldDark));
                case BlessingEffect.SoulHarvest: return Icon(L(Xf(SkullShape, V(0, -0.05f), 1f), Leaf, LeafDark), L(Xf(FlameShape, V(0.5f, 0.55f), 0.3f), H("C9FFE6"), Leaf));
                case BlessingEffect.TidalPulse: return Icon(L(Xf(WaveShape, V(0, 0.3f), 1f), Sky, SkyDark), L(Xf(WaveShape, V(0, -0.3f), 1f), Ice, IceDark));
                default: return Icon(L(StarShape(5, 0.9f, 0.4f), Gold, GoldDark));
            }
        }

        // ------------------------------------------------------------ painter

        static Sprite Paint(List<Layer> layers, string name)
        {
            var tex = new Texture2D(Size, Size, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear, name = "blessing_" + name };
            var px = new Color[Size * Size];
            float pxw = 2f / Size, ow = 0.07f;
            Sdf all = p => { float d = 9f; foreach (var l in layers) d = Mathf.Min(d, l.sdf(p) - (l.outline ? ow : 0f)); return d; };
            var shadowOff = new Vector2(0.03f, -0.06f);
            for (int y = 0; y < Size; y++)
            for (int x = 0; x < Size; x++)
            {
                // 0.9 leaves room for the outline and shadow inside the texture
                var p = new Vector2((x + 0.5f) / Size * 2f - 1f, (y + 0.5f) / Size * 2f - 1f) / 0.88f;
                float k = pxw / 0.88f;
                // soft drop shadow of the whole icon
                float sd = all(p + shadowOff);
                Color c = new Color(0, 0, 0, 0.32f * Mathf.Clamp01(0.5f - sd / (k * 6f)));
                foreach (var l in layers)
                {
                    float d = l.sdf(p);
                    if (l.outline)
                    {
                        float ao = Mathf.Clamp01(0.5f - (d - ow) / k);
                        if (ao > 0f) c = Over(c, new Color(Ink.r, Ink.g, Ink.b, ao));
                    }
                    float af = Mathf.Clamp01(0.5f - d / k);
                    if (af <= 0f) continue;
                    Color fill = Color.Lerp(l.bottom, l.top, Mathf.Clamp01((p.y + 0.9f) / 1.5f));
                    // rim light along the upper-left inside edge, darker lower-right edge
                    float hi = Mathf.Clamp01((l.sdf(p + new Vector2(0.05f, -0.07f)) - d) / 0.06f) * Mathf.Clamp01(-d / 0.03f) * Mathf.Clamp01(1f - (-d) / 0.12f);
                    float lo = Mathf.Clamp01((l.sdf(p + new Vector2(-0.05f, 0.07f)) - d) / 0.06f) * Mathf.Clamp01(1f - (-d) / 0.1f);
                    fill = Color.Lerp(fill, Color.white, hi * 0.55f);
                    fill = Color.Lerp(fill, l.bottom * 0.75f, lo * 0.35f);
                    fill.a = af;
                    c = Over(c, fill);
                }
                px[y * Size + x] = c;
            }
            tex.SetPixels(px);
            tex.Apply(false, !KeepReadable);
            return Sprite.Create(tex, new Rect(0, 0, Size, Size), new Vector2(0.5f, 0.5f), 100f);
        }

        static Color Over(Color dst, Color src)
        {
            float a = src.a + dst.a * (1f - src.a);
            if (a <= 0f) return new Color(0, 0, 0, 0);
            Color c = (src * src.a + dst * dst.a * (1f - src.a)) / a;
            c.a = a;
            return c;
        }

        /// <summary>Pennant card shape: rounded top, straight sides, a notch-free point at the bottom. White, to be tinted.</summary>
        public static Sprite Pennant => Pennants("pennant", 0f);
        /// <summary>The same shape, outline only, for the rarity border.</summary>
        public static Sprite PennantBevel => Pennants("pennant_bevel", 1f);

        static Sprite Pennants(string key, float bevel)
        {
            if (cache.TryGetValue(key, out var s) && s != null) return s;
            int w = 160, h = 280;
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear, name = key };
            var px = new Color[w * h];
            var shape = new[] { V(-0.94f, 0.96f), V(0.94f, 0.96f), V(0.94f, -0.62f), V(0f, -0.97f), V(-0.94f, -0.62f) };
            for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                var p = new Vector2((x + 0.5f) / w * 2f - 1f, (y + 0.5f) / h * 2f - 1f);
                var q = new Vector2(p.x, p.y * h / w); // square units for the distance
                var sq = new Vector2[shape.Length];
                for (int i = 0; i < shape.Length; i++) sq[i] = new Vector2(shape[i].x, shape[i].y * h / w);
                float d = Poly(q, sq) + 0.04f;
                float a = Mathf.Clamp01(0.5f - d / (2f / w));
                float v = 1f;
                if (bevel > 0f) v = Mathf.Lerp(1f, 0.82f, Mathf.Clamp01((-d - 0.02f) / 0.05f)) + 0.12f * Mathf.Clamp01(1f - Mathf.Abs(d + 0.03f) / 0.02f);
                else v = Mathf.Lerp(0.9f, 1f, (p.y + 1f) * 0.5f);
                px[y * w + x] = new Color(v, v, v, a);
            }
            tex.SetPixels(px);
            tex.Apply(false, true);
            s = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 100f);
            cache[key] = s;
            return s;
        }
    }
}
