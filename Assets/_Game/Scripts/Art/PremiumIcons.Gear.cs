using System.Collections.Generic;
using UnityEngine;

namespace OneGodArmy
{
    /// <summary>Painted equipment: three designs for each slot (weapon, helmet, armor, amulet, ring, relic).</summary>
    public static partial class PremiumIcons
    {
        static readonly Color WoodC = H("9A5B2A"), Ivory = H("F4E6C4"), RedCloth = H("D9263F"), BlueEnamel = H("2F7BFF"), Leaf = H("4CC24A");

        public static Sprite Gear(GearSlot slot, int design)
        {
            design = Mathf.Clamp(design, 0, 2);
            return Render("gear_" + slot + design, GearLayers(slot, design));
        }

        static Sdf R(Sdf s, float deg, Vector2 at = default, float scale = 1f) => Xf(s, at, scale, deg);

        static List<Layer> GearLayers(GearSlot slot, int d)
        {
            var l = new List<Layer>();
            switch (slot)
            {
                case GearSlot.Weapon:
                    if (d == 0)
                    {
                        // Spear of the storm: ash shaft, golden guard, steel head crackling with light
                        const float a = -38f;
                        l.Add(GlowL(R(p => Circle(p, new Vector2(0, 0.62f), 0.2f), a), new Color(0.5f, 0.85f, 1f, 0.6f), 0.35f));
                        l.Add(Wood(R(p => Seg(p, new Vector2(0, -0.92f), new Vector2(0, 0.42f), 0.055f), a), WoodC));
                        l.Add(Cloth(R(p => Box(p, new Vector2(0, -0.35f), new Vector2(0.075f, 0.16f), 0.03f), a), RedCloth));
                        l.Add(Metal(R(p => Poly(p, Pts(0f, 1.0f, 0.19f, 0.58f, 0.07f, 0.4f, -0.07f, 0.4f, -0.19f, 0.58f)), a), Silver, 0.1f, 0.035f));
                        l.Add(Metal(R(p => Box(p, new Vector2(0, 0.38f), new Vector2(0.2f, 0.05f), 0.03f), a), Gold, 0.05f, 0.03f));
                        l.Add(Metal(R(p => Circle(p, new Vector2(0, -0.92f), 0.08f), a), Gold, 0.06f, 0.03f));
                        l.Add(Metal(p => Poly(p, Scale(BoltPts, 0.42f, new Vector2(-0.48f, 0.42f))), Gold, 0.05f, 0.025f));
                        l.Add(Sparkle(RotPt(new Vector2(0.05f, 0.7f), a), 0.16f));
                    }
                    else if (d == 1)
                    {
                        const float a = 32f;
                        l.Add(Wood(R(p => Seg(p, new Vector2(0, -0.9f), new Vector2(0, 0.3f), 0.075f), a), WoodC));
                        l.Add(Cloth(R(p => Box(p, new Vector2(0, -0.62f), new Vector2(0.095f, 0.2f), 0.04f), a), H("5A3A8C")));
                        l.Add(Metal(R(p => Circle(p, new Vector2(0, -0.92f), 0.1f), a), Gold, 0.06f, 0.03f));
                        l.Add(Metal(R(p => Box(p, new Vector2(0, 0.46f), new Vector2(0.52f, 0.25f), 0.07f), a), Silver, 0.12f, 0.04f));
                        l.Add(Metal(R(p => Mathf.Min(Box(p, new Vector2(-0.48f, 0.46f), new Vector2(0.08f, 0.29f), 0.04f), Box(p, new Vector2(0.48f, 0.46f), new Vector2(0.08f, 0.29f), 0.04f)), a), Gold, 0.06f, 0.035f));
                        l.Add(Gem(RotPts(Pts(0f, 0.62f, 0.13f, 0.46f, 0f, 0.3f, -0.13f, 0.46f), a), H("3FC8FF"), 0.4f, 0.025f));
                        l.Add(Sparkle(RotPt(new Vector2(-0.3f, 0.6f), a), 0.12f));
                    }
                    else
                    {
                        const float a = -28f;
                        // limbs: an arc of a big circle, cut top and bottom
                        Sdf limb = p => Mathf.Max(Mathf.Max(Ring(p, new Vector2(-0.82f, 0), 1.12f, 0.065f), -(p.x + 0.02f)), Mathf.Abs(p.y) - 0.9f);
                        l.Add(Metal(R(limb, a), Gold, 0.08f, 0.035f));
                        l.Add(Hole(R(p => Seg(p, new Vector2(0.02f, 0.87f), new Vector2(0.02f, -0.87f), 0.016f), a), H("F2E8D0")));
                        l.Add(Cloth(R(p => Box(p, new Vector2(0.3f, 0), new Vector2(0.075f, 0.16f), 0.04f), a), RedCloth));
                        // arrow nocked on the string
                        l.Add(Wood(R(p => Seg(p, new Vector2(-0.55f, 0f), new Vector2(0.7f, 0f), 0.03f), a), H("C08A4A"), 0.025f));
                        l.Add(Metal(R(p => Poly(p, Pts(0.92f, 0f, 0.66f, 0.12f, 0.7f, 0f, 0.66f, -0.12f)), a), Silver, 0.06f, 0.03f));
                        l.Add(Cloth(R(p => Poly(p, Pts(-0.36f, 0.02f, -0.6f, 0.17f, -0.7f, 0.15f, -0.52f, 0.02f)), a), H("2FA8FF"), 0.025f));
                        l.Add(Cloth(R(p => Poly(p, Pts(-0.36f, -0.02f, -0.6f, -0.17f, -0.7f, -0.15f, -0.52f, -0.02f)), a), H("2FA8FF"), 0.025f));
                    }
                    break;

                case GearSlot.Helmet:
                    if (d == 0)
                    {
                        // Corinthian bronze helm with a red crest
                        l.Add(Cloth(p => Mathf.Max(Circle(p, new Vector2(0, 0.1f), 0.9f), 0.42f - p.y), RedCloth));
                        l.Add(Hole(p => Mathf.Max(Mathf.Max(Circle(p, new Vector2(0, 0.1f), 0.9f), 0.42f - p.y), Mathf.Abs(Mathf.Repeat(p.x * 7f, 1f) - 0.5f) - 0.06f), H("8A1022")));
                        Sdf helm = Union(p => Mathf.Max(Circle(p, new Vector2(0, 0.06f), 0.62f), -0.2f - p.y), p => Box(p, new Vector2(-0.38f, -0.32f), new Vector2(0.22f, 0.36f), 0.12f), p => Box(p, new Vector2(0.38f, -0.32f), new Vector2(0.22f, 0.36f), 0.12f));
                        l.Add(Metal(helm, Bronze, 0.14f, 0.045f));
                        l.Add(Hole(Union(p => Box(p, new Vector2(0, -0.06f), new Vector2(0.44f, 0.075f), 0.05f), p => Box(p, new Vector2(0, -0.34f), new Vector2(0.075f, 0.3f), 0.04f)), H("1A0E08")));
                        l.Add(Metal(p => Box(p, new Vector2(0, 0.22f), new Vector2(0.6f, 0.035f), 0.02f), Gold, 0.04f, 0.02f));
                    }
                    else if (d == 1)
                    {
                        // winged helm of Hermes-style swiftness
                        for (int s = -1; s <= 1; s += 2)
                        {
                            float sg = s;
                            Sdf wing = Union(
                                p => Box(Rot(p - new Vector2(sg * 0.66f, 0.5f), sg * 38f), Vector2.zero, new Vector2(0.3f, 0.085f), 0.085f),
                                p => Box(Rot(p - new Vector2(sg * 0.72f, 0.3f), sg * 22f), Vector2.zero, new Vector2(0.27f, 0.08f), 0.08f),
                                p => Box(Rot(p - new Vector2(sg * 0.72f, 0.1f), sg * 8f), Vector2.zero, new Vector2(0.22f, 0.075f), 0.075f));
                            l.Add(Gloss(wing, H("F2F7FF"), 0.1f, 0.035f));
                        }
                        Sdf helm = Union(p => Mathf.Max(Circle(p, new Vector2(0, 0.0f), 0.6f), -0.25f - p.y), p => Box(p, new Vector2(0, -0.3f), new Vector2(0.6f, 0.1f), 0.06f));
                        l.Add(Metal(helm, Silver, 0.14f, 0.045f));
                        l.Add(Metal(p => Box(p, new Vector2(0, 0.0f), new Vector2(0.08f, 0.58f), 0.04f), Gold, 0.05f, 0.03f));
                        l.Add(Gem(Pts(0f, -0.16f, 0.1f, -0.3f, 0f, -0.44f, -0.1f, -0.3f), H("3FC8FF"), 0.4f, 0.025f));
                    }
                    else
                    {
                        // golden laurel wreath
                        l.Add(Metal(p => Mathf.Max(Ring(p, new Vector2(0, 0.05f), 0.62f, 0.025f), -0.5f - p.y + 0f), Gold, 0.03f, 0.02f));
                        for (int i = 0; i < 7; i++)
                            for (int s = -1; s <= 1; s += 2)
                            {
                                float ang = (-70f + i * 24f) * Mathf.Deg2Rad, sg = s;
                                var c = new Vector2(sg * Mathf.Cos(ang) * 0.62f, Mathf.Sin(ang) * 0.62f + 0.05f);
                                float rot = sg * (90f - (-70f + i * 24f)) + (sg > 0 ? 0f : 180f) - sg * 40f;
                                Sdf leaf = p => { var q = Rot(p - c, rot); return Mathf.Max(Circle(q, new Vector2(0, -0.1f), 0.2f), Circle(q, new Vector2(0, 0.1f), 0.2f)); };
                                l.Add(Metal(leaf, Gold, 0.07f, 0.028f));
                            }
                        l.Add(Cloth(p => Mathf.Min(Poly(p, Pts(0f, -0.58f, -0.3f, -0.92f, -0.14f, -0.95f, 0f, -0.7f)), Poly(p, Pts(0f, -0.58f, 0.3f, -0.92f, 0.14f, -0.95f, 0f, -0.7f))), RedCloth));
                        l.Add(Gem(Pts(0f, -0.44f, 0.12f, -0.58f, 0f, -0.72f, -0.12f, -0.58f), H("FF3B5C"), 0.4f, 0.03f));
                    }
                    break;

                case GearSlot.Armor:
                {
                    Sdf torso = p => Poly(p, Pts(-0.78f, 0.58f, -0.34f, 0.78f, 0f, 0.6f, 0.34f, 0.78f, 0.78f, 0.58f, 0.62f, 0.08f, 0.56f, -0.82f, -0.56f, -0.82f, -0.62f, 0.08f));
                    var met = d == 0 ? Bronze : d == 1 ? Gold : Silver;
                    var t = Metal(torso, met, 0.2f, 0.045f);
                    t.dome = 0.45f;
                    l.Add(t);
                    // sculpted muscles
                    l.Add(Hole(p => Mathf.Max(Ring(p, new Vector2(-0.24f, 0.22f), 0.25f, 0.016f), p.y - 0.2f), met[0]));
                    l.Add(Hole(p => Mathf.Max(Ring(p, new Vector2(0.24f, 0.22f), 0.25f, 0.016f), p.y - 0.2f), met[0]));
                    l.Add(Hole(p => Box(p, new Vector2(0, -0.32f), new Vector2(0.016f, 0.3f)), met[0]));
                    l.Add(Hole(p => Box(p, new Vector2(0, -0.3f), new Vector2(0.3f, 0.014f)), met[0]));
                    l.Add(Hole(p => Box(p, new Vector2(0, -0.55f), new Vector2(0.3f, 0.014f)), met[0]));
                    l.Add(Cloth(p => Box(p, new Vector2(0, -0.86f), new Vector2(0.6f, 0.07f), 0.03f), d == 2 ? BlueEnamel : RedCloth));
                    if (d == 1) l.Add(Gem(Pts(0f, 0.36f, 0.14f, 0.2f, 0f, 0.04f, -0.14f, 0.2f), H("FF3B5C"), 0.4f, 0.03f));
                    if (d == 2)
                    {
                        l.Add(Gloss(p => Circle(p, new Vector2(0, 0.12f), 0.24f), BlueEnamel, 0.1f, 0.035f));
                        l.Add(Metal(p => Poly(p, Scale(BoltPts, 0.3f, new Vector2(0, 0.12f))), Gold, 0.04f, 0.02f));
                    }
                    l.Add(Metal(p => Mathf.Min(Circle(p, new Vector2(-0.56f, 0.6f), 0.07f), Circle(p, new Vector2(0.56f, 0.6f), 0.07f)), Gold, 0.05f, 0.025f));
                    break;
                }

                case GearSlot.Amulet:
                {
                    var gc = d == 0 ? H("3FC8FF") : d == 1 ? H("FF3B5C") : H("B44CFF");
                    // chain of links down to the pendant
                    for (int i = 0; i < 7; i++)
                        for (int s = -1; s <= 1; s += 2)
                        {
                            float k = i / 6f, sg = s;
                            var c = Vector2.Lerp(new Vector2(sg * 0.6f, 0.86f), new Vector2(sg * 0.16f, 0.12f), k);
                            l.Add(Metal(p => Ring(p, c, 0.055f, 0.022f), Gold, 0.03f, 0.02f));
                        }
                    l.Add(Metal(p => Circle(p, new Vector2(0, -0.32f), 0.5f), Gold, 0.14f, 0.045f));
                    l.Add(Metal(p => Box(p, new Vector2(0, 0.17f), new Vector2(0.1f, 0.09f), 0.05f), Gold, 0.05f, 0.03f));
                    var ins = Metal(p => Circle(p, new Vector2(0, -0.32f), 0.36f), Gold, 0.06f, 0f);
                    ins.inset = true;
                    l.Add(ins);
                    var oct = new Vector2[8];
                    for (int i = 0; i < 8; i++) { float a = (22.5f + i * 45f) * Mathf.Deg2Rad; oct[i] = new Vector2(Mathf.Cos(a) * 0.3f, Mathf.Sin(a) * 0.34f - 0.32f); }
                    l.Add(Gem(oct, gc, 0.45f, 0.03f));
                    l.Add(Sparkle(new Vector2(-0.1f, -0.2f), 0.13f));
                    break;
                }

                case GearSlot.Ring:
                {
                    var gc = d == 0 ? H("3FC8FF") : d == 1 ? H("2EE07A") : H("FF3B5C");
                    var band = Metal(p => Ring(p, new Vector2(0, -0.22f), 0.52f, 0.12f), Gold, 0.1f, 0.045f);
                    l.Add(band);
                    l.Add(Metal(p => Poly(p, Pts(-0.3f, 0.2f, 0.3f, 0.2f, 0.2f, 0.42f, -0.2f, 0.42f)), Gold, 0.07f, 0.035f));
                    var oct = new Vector2[8];
                    for (int i = 0; i < 8; i++) { float a = (22.5f + i * 45f) * Mathf.Deg2Rad; oct[i] = new Vector2(Mathf.Cos(a) * 0.36f, Mathf.Sin(a) * 0.3f + 0.58f); }
                    l.Add(Gem(oct, gc, 0.45f, 0.035f));
                    l.Add(Sparkle(new Vector2(-0.14f, 0.7f), 0.15f));
                    break;
                }

                default: // relic
                    if (d == 0)
                    {
                        // war horn: an ivory horn swept along a curve, banded in gold
                        Sdf horn = p =>
                        {
                            float best = 9f;
                            Vector2 prev = Vector2.zero;
                            for (int i = 0; i <= 12; i++)
                            {
                                float k = i / 12f;
                                var c = new Vector2(Mathf.Lerp(-0.78f, 0.55f, k), 0.42f - 0.9f * k + 0.55f * k * k);
                                float r = Mathf.Lerp(0.04f, 0.3f, k * k);
                                best = Mathf.Min(best, Circle(p, c, r));
                                if (i > 0) best = Mathf.Min(best, Seg(p, prev, c, Mathf.Lerp(0.04f, 0.3f, Mathf.Pow((i - 0.5f) / 12f, 2f))));
                                prev = c;
                            }
                            return best;
                        };
                        l.Add(Gloss(horn, Ivory, 0.2f, 0.045f));
                        l.Add(Metal(p => Mathf.Max(Box(Rot(p - new Vector2(-0.18f, 0.0f), 40f), Vector2.zero, new Vector2(0.05f, 0.3f), 0.02f), horn(p) - 0.03f), Gold, 0.05f, 0.03f));
                        l.Add(Metal(p => Mathf.Max(Box(Rot(p - new Vector2(0.3f, -0.08f), 15f), Vector2.zero, new Vector2(0.055f, 0.4f), 0.02f), horn(p) - 0.03f), Gold, 0.05f, 0.03f));
                        l.Add(Metal(p => Mathf.Max(Box(Rot(p - new Vector2(0.55f, 0.0f), 0f), Vector2.zero, new Vector2(0.06f, 0.5f), 0.02f), horn(p) - 0.03f), Gold, 0.05f, 0.03f));
                    }
                    else if (d == 1)
                    {
                        l.Add(Wood(p => Seg(p, new Vector2(-0.55f, -0.92f), new Vector2(-0.55f, 0.82f), 0.05f), WoodC));
                        Sdf flag = p => Poly(p, Pts(-0.5f, 0.74f, 0.66f, 0.74f, 0.66f, -0.62f, 0.08f, -0.3f, -0.5f, -0.62f));
                        l.Add(Cloth(flag, RedCloth, 0.04f));
                        l.Add(Metal(p => Mathf.Max(Box(p, new Vector2(0.08f, 0.62f), new Vector2(0.6f, 0.05f)), flag(p)), Gold, 0.04f, 0f));
                        l.Add(Metal(Star(5, 0.3f, 0.13f, new Vector2(0.08f, 0.16f)), Gold, 0.07f, 0.03f));
                        l.Add(Metal(p => Mathf.Min(Box(p, new Vector2(-0.55f, 0.76f), new Vector2(0.62f, 0.04f), 0.03f), Circle(p, new Vector2(-0.55f, 0.88f), 0.08f)), Gold, 0.05f, 0.03f));
                    }
                    else
                    {
                        // chalice of eternal flame
                        l.Add(GlowL(p => Circle(p, new Vector2(0, 0.55f), 0.3f), new Color(1f, 0.6f, 0.2f, 0.6f), 0.35f));
                        l.Add(GlowL(p => Mathf.Min(Circle(p, new Vector2(0, 0.42f), 0.2f), Poly(p, Pts(0f, 0.95f, 0.18f, 0.45f, -0.18f, 0.45f))), new Color(1f, 0.45f, 0.1f, 0.95f), 0.05f));
                        l.Add(GlowL(p => Mathf.Min(Circle(p, new Vector2(0, 0.4f), 0.11f), Poly(p, Pts(0.02f, 0.75f, 0.1f, 0.42f, -0.1f, 0.42f))), new Color(1f, 0.92f, 0.5f, 1f), 0.04f));
                        l.Add(Metal(p => Mathf.Max(Circle(p, new Vector2(0, 0.42f), 0.56f), p.y - 0.36f), Gold, 0.14f, 0.045f));
                        l.Add(Metal(p => Box(p, new Vector2(0, 0.36f), new Vector2(0.58f, 0.05f), 0.03f), Gold, 0.05f, 0.035f));
                        l.Add(Metal(p => Box(p, new Vector2(0, -0.32f), new Vector2(0.08f, 0.24f), 0.03f), Gold, 0.06f, 0.035f));
                        l.Add(Metal(p => Circle(p, new Vector2(0, -0.3f), 0.11f), Gold, 0.06f, 0.03f));
                        l.Add(Metal(p => Box(p, new Vector2(0, -0.66f), new Vector2(0.4f, 0.1f), 0.07f), Gold, 0.07f, 0.04f));
                        l.Add(Gem(Pts(0f, 0.18f, 0.1f, 0.06f, 0f, -0.06f, -0.1f, 0.06f), H("FF3B5C"), 0.4f, 0.025f));
                        l.Add(Gem(Pts(-0.32f, 0.16f, -0.24f, 0.07f, -0.32f, -0.02f, -0.4f, 0.07f), H("3FC8FF"), 0.4f, 0.02f));
                        l.Add(Gem(Pts(0.32f, 0.16f, 0.4f, 0.07f, 0.32f, -0.02f, 0.24f, 0.07f), H("3FC8FF"), 0.4f, 0.02f));
                    }
                    break;
            }
            return l;
        }

        static Vector2 RotPt(Vector2 v, float deg) => Rot(v, -deg);
        static Vector2[] RotPts(Vector2[] v, float deg) { var o = new Vector2[v.Length]; for (int i = 0; i < v.Length; i++) o[i] = RotPt(v[i], deg); return o; }
    }
}
