using System.Collections.Generic;
using UnityEngine;

namespace OneGodArmy
{
    /// <summary>Equipment icons, painted with the same cartoon style as the blessing icons (3 designs per slot).</summary>
    public static partial class BlessingIcons
    {
        public static Sprite Gear(GearSlot slot, int design)
        {
            var painted = PremiumIcons.Gear(slot, design);
            if (painted != null) return painted;
            string key = "gear_" + slot + design;
            if (cache.TryGetValue(key, out var s) && s != null) return s;
            s = Paint(GearDesign(slot, design), key);
            cache[key] = s;
            return s;
        }

        static readonly Color Bronze = H("F2B56B"), BronzeDark = H("9A5A1E");
        static readonly Color Cloth = H("FF6B8B"), ClothDark = H("B0244A");
        static readonly Color Gem = H("6BF0FF"), GemDark = H("1C8FD0");
        static readonly Color Ruby = H("FF7A7A"), RubyDark = H("B3122E");
        static readonly Color Emerald = H("7CFFA8"), EmeraldDark = H("15925A");

        // ---------------------------------------------------------------- shapes

        static Sdf SpearShape => Union(
            p => Segment(p, V(0, -0.92f), V(0, 0.4f), 0.07f),
            p => Poly(p, new[] { V(0, 0.95f), V(-0.2f, 0.45f), V(0, 0.32f), V(0.2f, 0.45f) }),
            p => Box(p, V(0, 0.32f), V(0.18f, 0.05f), 0.03f));

        static Sdf HammerHead => p => Box(p, V(0, 0.5f), V(0.55f, 0.28f), 0.1f);
        static Sdf HammerHandle => p => Segment(p, V(0, 0.3f), V(0, -0.9f), 0.09f);

        static Sdf BowArc => p => Mathf.Max(Mathf.Abs(Circle(p, V(-0.75f, 0), 1.05f)) - 0.08f, p.x - 0.4f + 0f, -p.x - 0.1f);
        static Sdf BowString => p => Segment(p, V(-0.2f, 0.86f), V(-0.2f, -0.86f), 0.025f);

        static Sdf HelmShape => p => Mathf.Min(
            Mathf.Max(Circle(p, V(0, -0.05f), 0.72f), -p.y - 0.45f),
            Box(p, V(0, -0.5f), V(0.72f, 0.1f), 0.05f));
        static Sdf HelmVisor => p => Union(q => Box(q, V(0, -0.15f), V(0.42f, 0.09f), 0.05f), q => Box(q, V(0, -0.32f), V(0.09f, 0.18f), 0.05f))(p);
        static Sdf Plume => p => Mathf.Max(Circle(p, V(0.1f, 0.15f), 0.75f), -Circle(p, V(0.35f, -0.15f), 0.75f));
        static Sdf LaurelLeaf(float deg, Vector2 c) => Xf(p => Mathf.Max(Circle(p, V(0, -0.12f), 0.22f), Circle(p, V(0, 0.12f), 0.22f)), c, 1f, deg);

        static Sdf ArmorShape => p => Poly(p, new[] { V(-0.75f, 0.6f), V(-0.35f, 0.82f), V(0, 0.55f), V(0.35f, 0.82f), V(0.75f, 0.6f), V(0.6f, 0.05f), V(0.55f, -0.8f), V(-0.55f, -0.8f), V(-0.6f, 0.05f) });
        static Sdf ArmorLines => Union(p => Segment(p, V(0, 0.45f), V(0, -0.7f), 0.035f), p => Segment(p, V(-0.45f, -0.15f), V(0.45f, -0.15f), 0.035f), p => Segment(p, V(-0.42f, -0.45f), V(0.42f, -0.45f), 0.035f));

        static Sdf ChainShape => Union(p => Segment(p, V(-0.5f, 0.85f), V(-0.12f, 0.2f), 0.045f), p => Segment(p, V(0.5f, 0.85f), V(0.12f, 0.2f), 0.045f), p => Segment(p, V(-0.5f, 0.85f), V(0.5f, 0.85f), 0.045f));
        static Sdf Pendant => p => Circle(p, V(0, -0.25f), 0.48f);
        static Sdf PendantGem => p => Poly(p, new[] { V(0, 0.08f), V(-0.24f, -0.25f), V(0, -0.58f), V(0.24f, -0.25f) });

        static Sdf RingBand => p => Mathf.Abs(Circle(p, V(0, -0.2f), 0.55f)) - 0.13f;
        static Sdf RingGem => p => Poly(p, new[] { V(0, 0.85f), V(-0.3f, 0.5f), V(0, 0.25f), V(0.3f, 0.5f) });

        static Sdf HornShape => p => Poly(p, new[] { V(-0.85f, -0.35f), V(-0.7f, -0.1f), V(-0.2f, 0.12f), V(0.35f, 0.25f), V(0.78f, 0.62f), V(0.9f, -0.25f), V(0.45f, -0.25f), V(-0.1f, -0.25f), V(-0.6f, -0.42f) });
        static Sdf HornBands => Union(p => Box(p, V(0.05f, 0f), V(0.06f, 0.24f), 0.02f), p => Box(p, V(0.5f, 0.1f), V(0.06f, 0.36f), 0.02f));
        static Sdf BannerCloth => p => Poly(p, new[] { V(-0.45f, 0.75f), V(0.6f, 0.75f), V(0.6f, -0.55f), V(0.08f, -0.25f), V(-0.45f, -0.55f) });
        static Sdf BannerPole => p => Segment(p, V(-0.55f, 0.92f), V(-0.55f, -0.92f), 0.06f);
        static Sdf ChaliceCup => p => Mathf.Max(Circle(p, V(0, 0.55f), 0.62f), p.y - 0.55f);
        static Sdf ChaliceStem => Union(p => Box(p, V(0, -0.3f), V(0.08f, 0.3f), 0.03f), p => Box(p, V(0, -0.68f), V(0.42f, 0.09f), 0.06f));

        // ---------------------------------------------------------------- designs

        static List<Layer> GearDesign(GearSlot slot, int d)
        {
            switch (slot)
            {
                case GearSlot.Weapon:
                    if (d == 0) return Icon(L(Xf(SpearShape, Vector2.zero, 1f, -35f), Steel, SteelDark), Small(L(BoltShape, Gold, GoldDark), V(-0.5f, 0.5f), 0.32f));
                    if (d == 1) return Icon(L(Xf(HammerHandle, Vector2.zero, 1f, -30f), Wood, WoodDark), L(Xf(HammerHead, Vector2.zero, 1f, -30f), Steel, SteelDark), L(Xf(p => Circle(p, V(0, 0.5f), 0.12f), Vector2.zero, 1f, -30f), Gem, GemDark));
                    return Icon(L(Xf(BowArc, V(0.1f, 0), 1f, -30f), Gold, GoldDark), L(Xf(BowString, V(0.1f, 0), 1f, -30f), Bone, BoneDark, false), L(Xf(ArrowShape, V(0f, 0f), 0.8f), Wood, WoodDark));
                case GearSlot.Helmet:
                    if (d == 0) return Icon(L(Xf(Plume, V(0, 0.55f), 0.6f), Cloth, ClothDark), L(HelmShape, Bronze, BronzeDark), L(HelmVisor, Ink, Ink, false));
                    if (d == 1) return Icon(L(Xf(WingShape, V(-0.55f, 0.35f), 0.55f, 0f), Bone, SkyDark), L(Xf(p => WingShape(V(-p.x, p.y)), V(0.55f, 0.35f), 0.55f), Bone, SkyDark), L(HelmShape, Steel, SteelDark), L(HelmVisor, Ink, Ink, false));
                    {
                        var leaves = new List<Layer>();
                        for (int i = 0; i < 5; i++)
                        {
                            float a = 235f - i * 28f, b = -55f + i * 28f;
                            leaves.Add(L(LaurelLeaf(a - 90f, V(Mathf.Cos(a * Mathf.Deg2Rad) * 0.6f, Mathf.Sin(a * Mathf.Deg2Rad) * 0.6f)), Leaf, LeafDark));
                            leaves.Add(L(LaurelLeaf(b + 90f, V(Mathf.Cos(b * Mathf.Deg2Rad) * 0.6f, Mathf.Sin(b * Mathf.Deg2Rad) * 0.6f)), Leaf, LeafDark));
                        }
                        leaves.Add(L(p => Circle(p, V(0, -0.62f), 0.14f), Gold, GoldDark));
                        return leaves;
                    }
                case GearSlot.Armor:
                    if (d == 0) return Icon(L(ArmorShape, Bronze, BronzeDark), L(ArmorLines, BronzeDark, BronzeDark, false));
                    if (d == 1) return Icon(L(ArmorShape, Gold, GoldDark), L(ArmorLines, GoldDark, GoldDark, false), L(p => Circle(p, V(0, 0.15f), 0.16f), Ruby, RubyDark));
                    return Icon(L(ArmorShape, Steel, SteelDark), L(Xf(ShieldShape, V(0, -0.05f), 0.42f), Sky, SkyDark));
                case GearSlot.Amulet:
                    {
                        var (top, bot) = d == 0 ? (Gem, GemDark) : d == 1 ? (Bone, BoneDark) : (Mana, ManaDark);
                        var l = Icon(L(ChainShape, Gold, GoldDark), L(Pendant, Gold, GoldDark), L(PendantGem, top, bot));
                        if (d == 0) l.Add(L(p => Mathf.Max(Circle(p, V(-0.08f, -0.25f), 0.3f), -Circle(p, V(0.05f, -0.2f), 0.26f)), Bone, BoneDark, false));
                        return l;
                    }
                case GearSlot.Ring:
                    {
                        var (top, bot) = d == 0 ? (Gem, GemDark) : d == 1 ? (Emerald, EmeraldDark) : (Ruby, RubyDark);
                        return Icon(L(RingBand, Gold, GoldDark), L(RingGem, top, bot));
                    }
                default:
                    if (d == 0) return Icon(L(HornShape, Bone, BoneDark), L(HornBands, Gold, GoldDark, false));
                    if (d == 1) return Icon(L(BannerPole, Wood, WoodDark), L(BannerCloth, Ruby, RubyDark), Small(L(StarShape(5, 0.9f, 0.4f), Gold, GoldDark), V(0.08f, 0.22f), 0.32f));
                    return Icon(L(ChaliceStem, Gold, GoldDark), L(ChaliceCup, Gold, GoldDark), Small(L(FlameShape, Fire, FireDark), V(0, 0.66f), 0.34f));
            }
        }
    }
}
