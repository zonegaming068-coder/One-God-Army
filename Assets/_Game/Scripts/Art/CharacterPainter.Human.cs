#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEngine;

namespace OneGodArmy
{
    public static partial class PremiumIcons
    {
        public enum Helm { None, Greek, Hood, WizardHat, Horned, Crown, Winged, Skull, Nemes }
        public enum Weapon { None, Sword, Spear, Bow, Staff, Hammer, Axe, Scythe }

        /// <summary>What a humanoid wears and carries. Colours are mid tones; shading is derived.</summary>
        public class HumanSpec
        {
            public string id;
            public Build build = new Build();
            public Color skin = H("F2B98C"), hair = H("6B3B1F"), eyes = H("2E8CFF"), brows = H("4A2A14");
            public bool beard, longHair, bald;
            public Helm helm = Helm.Greek; public Color[] helmMetal = Gold; public Color crest = H("2B6CFF");
            public Color[] armor = Gold; public Color cloth = H("2B5BE0"), trim = H("FFD54A"), leather = H("7A4A26");
            public bool cuirass = true, cape = true, robe, skirt = true;
            public Color cape1 = H("2346C8");
            public Weapon weapon = Weapon.Sword; public Color[] blade = Silver; public Color[] hilt = Gold;
            public bool shield; public Color shieldFace = H("2B6CFF"); public Color[] shieldRim = Gold;
            public Color magic = H("7FE7FF");       // glow of eyes/weapon on abilities
            public Color gem = H("3FE0FF");
            public bool emblemBolt = true;
            public bool skeleton;                   // bones instead of skin
            public bool glowEyes;
            public bool cracks;                     // stone/golem body with glowing veins
            // creature features (enemies)
            public bool ghost;                      // no legs: the robe trails into a wisp
            public bool cyclops;                    // one big eye
            public bool goatHorns, hooves, bareLegs;
            public Color horns = Color.clear;       // small devil horns when alpha > 0
            public Color hornCol = H("E8DCC0");
            public bool fishFin;
            public bool wrapped;                    // mummy bandages
            public bool extraArms;                  // hekatoncheir
            public bool noLegs;                     // centaur rider: the horse body carries the torso
            public Color wings = Color.clear; public bool featherWings;
        }

        static Color Body(Color c, bool back) => back ? Dk(c, 0.72f) : c;
        static Color[] Body(Color[] c, bool back) => back ? Dk(c, 0.72f) : c;

        public static List<Layer> PaintHuman(HumanSpec h, Pose p)
        {
            var b = h.build;
            if (h.ghost) { p = p.Clone(); p.bob += 0.09f; }
            var s = Solve(p, b);
            var L = new List<Layer>();
            float bk = b.bulk;

            // ---------------- wings (behind everything)
            if (h.wings.a > 0f)
            {
                var ws = new BeastSpec { wing = h.wings, body = Dk(h.wings, 0.8f), horn = h.hornCol, size = 0.9f * bk, undead = false };
                float flap = 5f + 25f * Mathf.Sin(p.bob * 260f) + 25f * p.glow;
                var sh = s.torso.Child(new Vector2(-0.04f, 0.2f), 0f);
                Wing(L, ws, sh, flap + 12f, 0f, true, !h.featherWings);
                Wing(L, ws, s.torso.Child(new Vector2(-0.02f, 0.21f), 0f), flap, 0f, false, !h.featherWings);
            }
            // ---------------- extra arms (hekatoncheir): copies of the back arm fanned out behind the body
            if (h.extraArms)
            {
                float fu = (s.faB.a - s.uaB.a) * Mathf.Rad2Deg, fh = (s.handB.a - s.faB.a) * Mathf.Rad2Deg;
                for (int i = 0; i < 2; i++)
                {
                    var ua = new Bone(s.uaB.o + new Vector2(-0.01f, 0.02f - i * 0.03f), s.uaB.a + (i == 0 ? -2.3f : -1.3f));
                    var fa = ua.Child(0, b.upper, fu + (i == 0 ? -50f : -35f));
                    var hn = fa.Child(0, b.fore, fh);
                    Arm(L, h, ua, fa, hn, true);
                }
            }
            // ---------------- cape (behind everything)
            if (h.cape)
            {
                float fl = p.cape;
                var capePts = Pts(-0.02f, 0.245f, -0.085f, 0.24f, -0.2f - fl * 0.06f, -0.08f + fl * 0.05f, -0.12f - fl * 0.03f, -0.13f + fl * 0.03f, -0.02f, -0.09f);
                L.Add(On(s.torso, Bev(Cloth(q => Poly(q, capePts) - 0.012f, Dk(h.cape1, 0.85f)), 0.05f), new Vector2(-0.1f, 0.06f), 0.24f));
                L.Add(On(s.torso, Solid(q => Mathf.Max(Poly(q, capePts) - 0.012f, -(Poly(q, capePts) - 0.012f) - 0.018f) , Dk(h.trim, 0.8f)), new Vector2(-0.1f, 0.06f), 0.24f));
            }

            // ---------------- back arm (and what it holds behind the body)
            Arm(L, h, s.uaB, s.faB, s.handB, true);

            // ---------------- back leg
            if (!h.ghost && !h.noLegs) Leg(L, h, s.thB, s.shB, s.footB, true);
            else if (h.ghost) Wisp(L, h, s, p);

            // ---------------- torso
            Torso(L, h, s, p);

            // ---------------- front leg
            if (!h.ghost && !h.noLegs) Leg(L, h, s.thF, s.shF, s.footF, false);

            // skirt / robe front drapes over the front thigh
            Skirt(L, h, s);

            // ---------------- head
            Head(L, h, s.head, p);

            // ---------------- shield in the back hand, carried in front of the body
            if (h.shield) Shield(L, h, s.handB);

            // ---------------- front arm + weapon
            HeldWeapon(L, h, s.wpnF, false, p, true);
            Arm(L, h, s.uaF, s.faF, s.handF, false);
            if (h.weapon == Weapon.Sword || h.weapon == Weapon.Axe || h.weapon == Weapon.Hammer) Fist(L, h, s.handF, false);

            if (p.glow > 0f)
                L.Add(On(s.wpnF, GlowL(q => Seg(q, new Vector2(0, 0.06f), new Vector2(0, 0.33f), 0.02f), new Color(h.magic.r, h.magic.g, h.magic.b, 0.85f * p.glow), 0.07f), new Vector2(0, 0.2f), 0.2f));
            return L;
        }

        static void Arm(List<Layer> L, HumanSpec h, Bone ua, Bone fa, Bone hand, bool back)
        {
            float bk = h.build.bulk;
            var skin = Body(h.skin, back);
            if (h.skeleton && !h.robe)
            {
                var bone = Body(H("E8E2CC"), back);
                L.Add(On(ua, Bev(Gloss(q => Cone(q, Vector2.zero, new Vector2(0, h.build.upper), 0.018f * bk, 0.016f * bk), bone, 0.02f), 0.02f), new Vector2(0, 0.05f), 0.08f));
                L.Add(On(fa, Bev(Gloss(q => Cone(q, Vector2.zero, new Vector2(0, h.build.fore), 0.016f * bk, 0.014f * bk), bone, 0.02f), 0.02f), new Vector2(0, 0.05f), 0.08f));
                L.Add(On(ua, Bev(Gloss(q => Circle(q, Vector2.zero, 0.026f * bk), bone, 0.02f), 0.02f), Vector2.zero, 0.04f));
            }
            else if (h.robe)
            {
                var c = Body(h.cloth, back);
                L.Add(On(ua, Bev(Cloth(q => Cone(q, Vector2.zero, new Vector2(0, h.build.upper), 0.036f * bk, 0.04f * bk), c), 0.03f), new Vector2(0, 0.05f), 0.09f));
                L.Add(On(fa, Bev(Cloth(q => Cone(q, new Vector2(0, -0.01f), new Vector2(0, h.build.fore - 0.01f), 0.04f * bk, 0.05f * bk), c), 0.03f), new Vector2(0, 0.05f), 0.1f));
                L.Add(On(fa, Solid(q => Mathf.Max(Cone(q, new Vector2(0, -0.01f), new Vector2(0, h.build.fore - 0.01f), 0.04f * bk, 0.05f * bk), -(q.y - (h.build.fore - 0.03f))), Body(h.trim, back)), new Vector2(0, 0.08f), 0.06f));
            }
            else
            {
                L.Add(On(ua, SkinL(q => Cone(q, Vector2.zero, new Vector2(0, h.build.upper), 0.034f * bk, 0.029f * bk), skin), new Vector2(0, 0.05f), 0.08f));
                L.Add(On(fa, SkinL(q => Cone(q, Vector2.zero, new Vector2(0, h.build.fore), 0.029f * bk, 0.026f * bk), skin), new Vector2(0, 0.05f), 0.08f));
                if (h.wrapped)
                {
                    Wrap(L, ua, q => Cone(q, Vector2.zero, new Vector2(0, h.build.upper), 0.034f * bk, 0.029f * bk), skin, new Vector2(0, 0.05f), 0.08f);
                    Wrap(L, fa, q => Cone(q, Vector2.zero, new Vector2(0, h.build.fore), 0.029f * bk, 0.026f * bk), skin, new Vector2(0, 0.05f), 0.08f);
                }
                if (h.cracks)
                {
                    var mg = new Color(h.magic.r, h.magic.g, h.magic.b, 0.95f);
                    L.Add(On(ua, GlowL(q => Mathf.Min(Seg(q, new Vector2(-0.01f, 0.02f), new Vector2(0.01f, 0.06f), 0.002f), Seg(q, new Vector2(0.01f, 0.06f), new Vector2(-0.005f, 0.09f), 0.002f)), mg, 0.012f), new Vector2(0, 0.05f), 0.08f));
                    L.Add(On(fa, GlowL(q => Mathf.Min(Seg(q, new Vector2(0.008f, 0.0f), new Vector2(-0.006f, 0.03f), 0.002f), Seg(q, new Vector2(-0.006f, 0.03f), new Vector2(0.004f, 0.05f), 0.002f)), mg, 0.012f), new Vector2(0, 0.03f), 0.07f));
                }
                // leather bracer with a metal band
                if (!h.wrapped && !h.bareLegs) L.Add(On(fa, Bev(Gloss(q => Cone(q, new Vector2(0, 0.035f), new Vector2(0, h.build.fore - 0.012f), 0.031f * bk, 0.029f * bk), Body(h.leather, back), 0.03f), 0.02f), new Vector2(0, 0.06f), 0.06f));
                if (!h.wrapped) L.Add(On(fa, Bev(Metal(q => Box(q, new Vector2(0, h.build.fore - 0.02f), new Vector2(0.032f * bk, 0.009f), 0.006f), Body(h.armor, back), 0.012f), 0.012f), new Vector2(0, h.build.fore - 0.02f), 0.04f));
            }
            // shoulder guard
            if (h.cuirass && !h.robe)
            {
                L.Add(On(ua, Bev(Metal(q => Mathf.Max(Circle(q, new Vector2(0, 0.012f), 0.05f * bk), q.y - 0.055f), Body(h.armor, back), 0.03f), 0.025f, 0.012f, 0.6f), new Vector2(0, 0.012f), 0.055f));
                L.Add(On(ua, Solid(q => Mathf.Max(Ring(q, new Vector2(0, 0.012f), 0.036f * bk, 0.0035f), q.y - 0.05f), Dk(Body(h.armor, back)[0], 1.3f)), new Vector2(0, 0.012f), 0.045f));
                L.Add(On(ua, Bev(Metal(q => Circle(q, new Vector2(0.0f, 0.03f), 0.011f), Body(h.armor, back), 0.01f), 0.01f, 0.005f), new Vector2(0, 0.03f), 0.015f));
            }
            if (!(h.weapon == Weapon.Sword || h.weapon == Weapon.Axe || h.weapon == Weapon.Hammer) || back) Fist(L, h, hand, back);
        }

        static void Fist(List<Layer> L, HumanSpec h, Bone hand, bool back)
        {
            float bk = h.build.bulk;
            if (h.skeleton)
            {
                L.Add(On(hand, Bev(Gloss(q => Circle(q, new Vector2(0, 0.012f), 0.024f * bk), Body(H("E8E2CC"), back), 0.02f), 0.015f), new Vector2(0, 0.012f), 0.03f));
                return;
            }
            var skin = Body(h.skin, back);
            L.Add(On(hand, SkinL(q => Box(q, new Vector2(0.004f, 0.016f), new Vector2(0.026f * bk, 0.024f * bk), 0.018f * bk), skin, 0.025f), new Vector2(0, 0.016f), 0.04f));
            L.Add(On(hand, Solid(q => Mathf.Min(Seg(q, new Vector2(0.012f, 0.004f), new Vector2(0.012f, 0.03f), 0.0035f), Seg(q, new Vector2(-0.004f, 0.006f), new Vector2(-0.004f, 0.032f), 0.0035f)), Dk(skin, 0.55f)), new Vector2(0, 0.016f), 0.04f));
        }

        static void Leg(List<Layer> L, HumanSpec h, Bone th, Bone sh, Bone foot, bool back)
        {
            var b = h.build; float bk = b.bulk;
            if (h.skeleton)
            {
                var bone = Body(H("E8E2CC"), back);
                L.Add(On(th, Bev(Gloss(q => Cone(q, Vector2.zero, new Vector2(0, b.thigh), 0.022f * bk, 0.018f * bk), bone, 0.02f), 0.02f), new Vector2(0, 0.06f), 0.09f));
                L.Add(On(sh, Bev(Gloss(q => Cone(q, Vector2.zero, new Vector2(0, b.shin), 0.019f * bk, 0.016f * bk), bone, 0.02f), 0.02f), new Vector2(0, 0.06f), 0.09f));
                L.Add(On(sh, Bev(Gloss(q => Circle(q, Vector2.zero, 0.025f * bk), bone, 0.02f), 0.02f), Vector2.zero, 0.04f));
            }
            else
            {
                var thighC = h.hooves ? Body(h.hair, back) : h.bareLegs || h.wrapped ? Body(h.skin, back) : Body(Dk(h.cloth, 0.7f), back);
                if (h.hooves) L.Add(On(th, HairL(q => Cone(q, Vector2.zero, new Vector2(0, b.thigh), 0.05f * bk, 0.036f * bk), thighC), new Vector2(0, 0.06f), 0.1f));
                else if (h.bareLegs || h.wrapped) L.Add(On(th, SkinL(q => Cone(q, Vector2.zero, new Vector2(0, b.thigh), 0.045f * bk, 0.036f * bk), thighC), new Vector2(0, 0.06f), 0.1f));
                else L.Add(On(th, Bev(Cloth(q => Cone(q, Vector2.zero, new Vector2(0, b.thigh), 0.045f * bk, 0.036f * bk), thighC), 0.03f), new Vector2(0, 0.06f), 0.1f));
                if (h.hooves) L.Add(On(sh, HairL(q => Cone(q, Vector2.zero, new Vector2(0, b.shin), 0.034f * bk, 0.022f * bk), Body(h.hair, back)), new Vector2(0, 0.06f), 0.09f));
                else L.Add(On(sh, SkinL(q => Cone(q, Vector2.zero, new Vector2(0, b.shin), 0.034f * bk, 0.028f * bk), Body(h.skin, back)), new Vector2(0, 0.06f), 0.09f));
                if (h.wrapped)
                {
                    Wrap(L, th, q => Cone(q, Vector2.zero, new Vector2(0, b.thigh), 0.045f * bk, 0.036f * bk), Body(h.skin, back), new Vector2(0, 0.06f), 0.1f);
                    Wrap(L, sh, q => Cone(q, Vector2.zero, new Vector2(0, b.shin), 0.034f * bk, 0.028f * bk), Body(h.skin, back), new Vector2(0, 0.06f), 0.09f);
                }
                // greave over the shin
                if (!h.bareLegs && !h.hooves && !h.wrapped) L.Add(On(sh, Bev(Metal(q => Mathf.Max(Cone(q, new Vector2(0, 0.012f), new Vector2(0, b.shin - 0.01f), 0.039f * bk, 0.032f * bk), -q.x - 0.012f * bk), Body(h.armor, back), 0.03f), 0.025f), new Vector2(0, 0.06f), 0.08f));
                // knee cap
                if (!h.bareLegs && !h.hooves && !h.wrapped) L.Add(On(sh, Bev(Metal(q => Circle(q, new Vector2(0.006f, 0.008f), 0.03f * bk), Body(h.armor, back), 0.025f), 0.02f), new Vector2(0, 0.008f), 0.04f));
            }
            // boot (foot frame: +x forward, +y up)
            var bootC = h.skeleton ? H("E8E2CC") : h.hooves ? H("2A2020") : h.bareLegs || h.wrapped ? h.skin : h.leather;
            Sdf boot = h.hooves
                ? (Sdf)(q => Poly(q, Pts(-0.022f * bk, 0.03f, 0.022f * bk, 0.03f, 0.04f * bk, -0.035f, -0.03f * bk, -0.035f)))
                : q => Mathf.Min(Box(q, new Vector2(0.022f, -0.012f), new Vector2(0.052f * bk, 0.024f), 0.02f), Box(q, new Vector2(0.0f, 0.012f), new Vector2(0.032f * bk, 0.03f), 0.014f));
            L.Add(On(foot, Bev(Gloss(boot, Body(bootC, back), 0.03f), 0.025f), new Vector2(0.02f, 0f), 0.07f));
            if (!h.skeleton && !h.hooves && !h.bareLegs && !h.wrapped)
            {
                L.Add(On(foot, Solid(q => Mathf.Max(boot(q), -(q.y + 0.03f)), Body(Dk(h.leather, 0.45f), back)), new Vector2(0.02f, -0.03f), 0.06f));
                L.Add(On(foot, Bev(Metal(q => Box(q, new Vector2(0.0f, 0.03f), new Vector2(0.034f * bk, 0.008f), 0.005f), Body(h.armor, back), 0.01f), 0.01f), new Vector2(0, 0.03f), 0.04f));
            }
        }

        static void Torso(List<Layer> L, HumanSpec h, Skeleton s, Pose p)
        {
            var b = h.build; float bk = b.bulk;
            var t = s.torso;
            if (h.skeleton && !h.robe)
            {
                var bone = H("E8E2CC");
                // spine, rib cage, pelvis
                L.Add(On(t, Bev(Gloss(q => Seg(q, new Vector2(-0.01f, 0.0f), new Vector2(-0.01f, 0.22f), 0.015f), Dk(bone, 0.8f), 0.02f), 0.015f), new Vector2(0, 0.11f), 0.13f));
                for (int i = 0; i < 4; i++)
                {
                    float y = 0.2f - i * 0.035f, w = 0.075f - i * 0.006f;
                    L.Add(On(t, Bev(Gloss(q => Mathf.Max(Ring(q, new Vector2(0.0f, y + 0.03f), w, 0.009f), q.y - (y + 0.03f) + 0.012f), bone, 0.015f), 0.012f), new Vector2(0, y), 0.09f));
                }
                L.Add(On(s.pelvis, Bev(Gloss(q => Ell(q, new Vector2(0, 0.01f), 0.07f, 0.035f), bone, 0.02f), 0.015f), new Vector2(0, 0.01f), 0.08f));
            }
            else if (h.robe)
            {
                // long robe from shoulders to the ankles, flaring
                float hem = h.ghost ? -0.14f : -0.25f;
                var robe = Pts(-0.085f * bk, 0.235f, 0.085f * bk, 0.235f, 0.15f * bk, hem, 0.05f * bk, hem + (h.ghost ? 0.04f : 0f), -0.15f * bk, hem);
                L.Add(On(t, Bev(Cloth(q => Poly(q, robe) - 0.02f, h.cloth), 0.06f, 0.012f, 0.4f), new Vector2(0, 0.0f), 0.3f));
                // centre trim + belt
                L.Add(On(t, Bev(Cloth(q => Mathf.Max(Box(q, new Vector2(0.03f, -0.02f), new Vector2(0.025f, 0.25f)), Poly(q, robe) - 0.02f), h.trim), 0.02f, 0f), new Vector2(0.03f, -0.02f), 0.26f));
                L.Add(On(t, Solid(q => Mathf.Max(Mathf.Abs(Poly(q, robe) - 0.02f + 0.012f) - 0.008f, -(q.y + 0.2f)), h.trim), new Vector2(0, -0.23f), 0.18f));
                L.Add(On(t, Bev(Gloss(q => Box(q, new Vector2(0, 0.06f), new Vector2(0.1f * bk, 0.018f), 0.01f), h.leather, 0.02f), 0.015f), new Vector2(0, 0.06f), 0.11f));
                L.Add(On(t, Gem(Pts(0.0f, 0.085f, 0.018f, 0.06f, 0.0f, 0.035f, -0.018f, 0.06f), h.gem, 0.4f, 0.007f), new Vector2(0, 0.06f), 0.03f));
                // collar
                L.Add(On(t, Bev(Metal(q => Mathf.Max(Ell(q, new Vector2(0, 0.225f), 0.09f * bk, 0.04f), -(q.y - 0.205f)), h.armor, 0.02f), 0.015f), new Vector2(0, 0.225f), 0.1f));
            }
            else
            {
                // tunic under the armour (bare chest for brutes)
                Sdf tun = q => Box(q, new Vector2(0, 0.11f), new Vector2(0.085f * bk, 0.12f), 0.05f);
                if ((h.bareLegs || h.wrapped) && !h.cuirass)
                {
                    L.Add(On(t, SkinL(tun, h.skin, 0.05f), new Vector2(0, 0.11f), 0.15f));
                    if (h.wrapped) Wrap(L, t, tun, h.skin, new Vector2(0, 0.11f), 0.15f);
                    else
                    {
                        // pecs and abs
                        L.Add(On(t, Solid(q => Mathf.Max(Ring(q, new Vector2(0.035f, 0.175f), 0.045f, 0.003f), q.y - 0.165f), Dk(h.skin, 0.7f)), new Vector2(0.035f, 0.16f), 0.06f));
                        L.Add(On(t, Solid(q => Mathf.Min(Box(q, new Vector2(0.04f, 0.09f), new Vector2(0.003f, 0.04f)), Box(q, new Vector2(0.035f, 0.1f), new Vector2(0.03f, 0.0025f))), Dk(h.skin, 0.72f)), new Vector2(0.04f, 0.09f), 0.06f));
                        // strap across the chest
                        L.Add(On(t, Bev(Gloss(q => Mathf.Max(Seg(q, new Vector2(-0.07f, 0.04f), new Vector2(0.07f, 0.22f), 0.014f), tun(q)), h.leather, 0.015f), 0.012f), new Vector2(0, 0.13f), 0.13f));
                    }
                }
                else
                L.Add(On(t, Bev(Cloth(tun, h.cloth), 0.05f), new Vector2(0, 0.11f), 0.15f));
                if (h.cuirass)
                {
                    // muscled cuirass: chest bulge leaning forward
                    Sdf cu = q => Mathf.Min(Box(q, new Vector2(0.005f, 0.125f), new Vector2(0.088f * bk, 0.1f), 0.05f), Ell(q, new Vector2(0.03f, 0.16f), 0.085f * bk, 0.07f));
                    L.Add(On(t, Bev(Metal(cu, h.armor, 0.05f), 0.05f, 0.012f, 0.5f), new Vector2(0.01f, 0.13f), 0.14f));
                    // sculpted pecs and abs
                    L.Add(On(t, Solid(q => Mathf.Max(Ring(q, new Vector2(0.035f, 0.175f), 0.045f, 0.0035f), q.y - 0.165f), Dk(h.armor[0], 1.2f)), new Vector2(0.035f, 0.16f), 0.06f));
                    L.Add(On(t, Solid(q => Mathf.Min(Box(q, new Vector2(0.04f, 0.09f), new Vector2(0.0035f, 0.045f)), Box(q, new Vector2(0.035f, 0.095f), new Vector2(0.035f, 0.003f))), Dk(h.armor[0], 1.2f)), new Vector2(0.04f, 0.09f), 0.06f));
                    if (h.emblemBolt)
                        L.Add(On(t, Bev(Metal(q => Poly(q, Scale(BoltPts, 0.055f, new Vector2(0.03f, 0.14f))), new[] { H("0B4FB8"), H("39C6FF"), H("E6FBFF") }, 0.01f, 0.006f), 0.01f, 0.006f), new Vector2(0.03f, 0.14f), 0.05f));
                    else
                        L.Add(On(t, Gem(Pts(0.03f, 0.17f, 0.05f, 0.145f, 0.03f, 0.12f, 0.01f, 0.145f), h.gem, 0.4f, 0.007f), new Vector2(0.03f, 0.145f), 0.035f));
                }
                if (h.cracks && !h.cuirass)
                    L.Add(On(t, GlowL(q => Mathf.Min(Mathf.Min(Seg(q, new Vector2(-0.03f, 0.2f), new Vector2(0.01f, 0.14f), 0.003f), Seg(q, new Vector2(0.01f, 0.14f), new Vector2(-0.02f, 0.07f), 0.003f)), Seg(q, new Vector2(0.01f, 0.14f), new Vector2(0.06f, 0.11f), 0.003f)), new Color(h.magic.r, h.magic.g, h.magic.b, 0.95f), 0.016f), new Vector2(0, 0.14f), 0.1f));
                // belt with buckle
                L.Add(On(t, Bev(Gloss(q => Box(q, new Vector2(0.0f, 0.03f), new Vector2(0.092f * bk, 0.02f), 0.012f), h.leather, 0.02f), 0.015f), new Vector2(0, 0.03f), 0.1f));
                L.Add(On(t, Bev(Metal(q => Box(q, new Vector2(0.045f, 0.03f), new Vector2(0.018f, 0.018f), 0.006f), h.hilt, 0.012f), 0.012f, 0.008f), new Vector2(0.045f, 0.03f), 0.03f));
            }
        }

        static void Skirt(List<Layer> L, HumanSpec h, Skeleton s)
        {
            if (!h.skirt || h.robe || h.skeleton || h.noLegs || h.ghost) return;
            float bk = h.build.bulk;
            var t = s.pelvis;
            // pteruges: leather strips with metal tips, hanging from the belt
            for (int i = 0; i < 5; i++)
            {
                float x = -0.075f * bk + i * 0.037f * bk;
                var c = i % 2 == 0 ? h.cloth : Dk(h.cloth, 0.8f);
                L.Add(On(t, Bev(Cloth(q => Box(q, new Vector2(x, -0.035f), new Vector2(0.017f * bk, 0.045f), 0.012f), c), 0.02f, 0.01f), new Vector2(x, -0.035f), 0.05f));
                L.Add(On(t, Bev(Metal(q => Box(q, new Vector2(x, -0.074f), new Vector2(0.017f * bk, 0.008f), 0.005f), h.armor, 0.01f), 0.01f, 0.008f), new Vector2(x, -0.074f), 0.025f));
                L.Add(On(t, Solid(q => Mathf.Max(Box(q, new Vector2(x, -0.03f), new Vector2(0.0025f, 0.035f)), 0f), Dk(c, 0.7f)), new Vector2(x, -0.03f), 0.04f));
            }
        }

        static void Head(List<Layer> L, HumanSpec h, Bone hd, Pose p)
        {
            float sc = h.build.headScale;
            Vector2 F(float x, float y) => new Vector2(x, y) * sc;
            // neck
            if (!h.skeleton) L.Add(On(hd, SkinL(q => Seg(q, F(0, -0.02f), F(0, 0.05f), 0.034f * sc), Dk(h.skin, 0.8f)), F(0, 0.02f), 0.05f * sc));
            // hair at the back (under the helmet)
            if (!h.bald && !h.skeleton && h.helm != Helm.Hood)
            {
                Sdf hairBack = h.longHair
                    ? (Sdf)(q => Mathf.Min(Circle(q, F(-0.03f, 0.16f), 0.15f * sc), Box(q, F(-0.08f, 0.02f), F(0.08f, 0.12f), 0.06f * sc)))
                    : q => Mathf.Min(Circle(q, F(-0.03f, 0.16f), 0.15f * sc), Box(q, F(-0.09f, 0.08f), F(0.06f, 0.06f), 0.05f * sc));
                L.Add(On(hd, HairL(hairBack, Dk(h.hair, 0.85f)), F(-0.04f, 0.12f), 0.2f * sc));
            }
            // skull / face
            Sdf face = q => Mathf.Min(Ell(q, F(0.015f, 0.16f), 0.145f * sc, 0.14f * sc), Ell(q, F(0.05f, 0.095f), 0.095f * sc, 0.075f * sc));
            if (h.skeleton)
            {
                var bone = H("EDE7D2");
                L.Add(On(hd, Bev(Gloss(face, bone, 0.04f), 0.04f, 0.012f, 0.5f), F(0.02f, 0.14f), 0.17f * sc));
                // eye sockets + nose + teeth
                L.Add(On(hd, Solid(q => Mathf.Min(Ell(q, F(0.075f, 0.15f), 0.035f * sc, 0.042f * sc), Ell(q, F(-0.005f, 0.15f), 0.028f * sc, 0.038f * sc)), H("1C1426")), F(0.04f, 0.15f), 0.08f * sc));
                L.Add(On(hd, Solid(q => Poly(q, Pts(0.115f * sc, 0.11f * sc, 0.1f * sc, 0.085f * sc, 0.128f * sc, 0.085f * sc)), H("1C1426")), F(0.11f, 0.1f), 0.03f * sc));
                for (int i = 0; i < 4; i++) { float x = (0.03f + i * 0.024f) * sc; L.Add(On(hd, Solid(q => Box(q, new Vector2(x, 0.052f * sc), F(0.0025f, 0.018f)), H("6D6352")), new Vector2(x, 0.052f * sc), 0.025f * sc)); }
                var eg = h.magic;
                L.Add(On(hd, GlowL(q => Mathf.Min(Circle(q, F(0.078f, 0.148f), 0.012f * sc), Circle(q, F(-0.003f, 0.148f), 0.009f * sc)), new Color(eg.r, eg.g, eg.b, 0.95f), 0.03f * sc), F(0.04f, 0.15f), 0.09f * sc));
            }
            else
            {
                L.Add(On(hd, SkinL(face, h.skin, 0.05f), F(0.02f, 0.14f), 0.17f * sc));
                if (h.cracks)
                    L.Add(On(hd, GlowL(q => Mathf.Min(Mathf.Min(Seg(q, F(-0.06f, 0.24f), F(-0.02f, 0.19f), 0.002f), Seg(q, F(-0.02f, 0.19f), F(-0.05f, 0.12f), 0.002f)), Seg(q, F(0.04f, 0.27f), F(0.02f, 0.22f), 0.002f)), new Color(h.magic.r, h.magic.g, h.magic.b, 0.95f), 0.014f), F(0.0f, 0.2f), 0.12f * sc));
                // cheek blush
                L.Add(On(hd, GlowL(q => Circle(q, F(0.085f, 0.1f), 0.008f * sc), new Color(1f, 0.45f, 0.4f, 0.28f), 0.03f * sc), F(0.085f, 0.1f), 0.04f * sc));
                // ear
                L.Add(On(hd, SkinL(q => Ell(q, F(-0.04f, 0.14f), 0.03f * sc, 0.036f * sc), Dk(h.skin, 0.95f), 0.02f, 0.01f), F(-0.04f, 0.14f), 0.04f * sc));
                L.Add(On(hd, Solid(q => Ell(q, F(-0.038f, 0.138f), 0.012f * sc, 0.018f * sc), Dk(h.skin, 0.65f)), F(-0.04f, 0.14f), 0.03f * sc));
                if (h.wrapped) Wrap(L, hd, face, h.skin, F(0.02f, 0.14f), 0.17f * sc);
                if (h.cyclops)
                {
                    Eye(L, h, hd, F(0.07f, 0.165f), 1.55f * sc, p.blink);
                    L.Add(On(hd, Bev(HairL(q => Cone(q, F(0.0f, 0.245f), F(0.13f, 0.215f), 0.016f * sc, 0.01f * sc), h.brows, 0.006f), 0.01f, 0.006f), F(0.06f, 0.23f), 0.09f * sc));
                }
                else
                {
                    Eye(L, h, hd, F(0.083f, 0.152f), 1f * sc, p.blink);
                    Eye(L, h, hd, F(0.0f, 0.153f), 0.72f * sc, p.blink);
                    // brows: determined
                    if (!h.wrapped) L.Add(On(hd, Bev(HairL(q => Mathf.Min(Cone(q, F(0.045f, 0.215f), F(0.122f, 0.185f), 0.014f * sc, 0.008f * sc), Cone(q, F(-0.025f, 0.2f), F(0.022f, 0.205f), 0.008f * sc, 0.012f * sc)), h.brows, 0.006f), 0.01f, 0.006f), F(0.05f, 0.2f), 0.09f * sc));
                }
                if (h.fishFin)
                {
                    // gills on the cheek and a spiny fin over the skull
                    for (int i = 0; i < 3; i++) { float x = (-0.005f + i * 0.016f) * sc; L.Add(On(hd, Solid(q => Seg(q, new Vector2(x, 0.075f * sc), new Vector2(x - 0.008f * sc, 0.115f * sc), 0.0028f * sc), Dk(h.skin, 0.55f)), new Vector2(x, 0.095f * sc), 0.03f * sc)); }
                }
                // nose and mouth
                if (!h.wrapped) L.Add(On(hd, Solid(q => Cone(q, F(0.128f, 0.108f), F(0.118f, 0.104f), 0.004f * sc, 0.002f * sc), Dk(h.skin, 0.6f)), F(0.125f, 0.106f), 0.02f * sc));
                L.Add(On(hd, Solid(q => Mathf.Max(Ring(q, F(0.103f, 0.05f), 0.024f * sc, 0.004f * sc), -(q.y - 0.064f * sc)), H("5A1E1A")), F(0.1f, 0.07f), 0.03f * sc));
                if (h.beard)
                {
                    Sdf beard = q => Mathf.Max(Mathf.Min(Ell(q, F(0.075f, 0.025f), 0.07f * sc, 0.08f * sc), Ell(q, F(0.04f, 0.065f), 0.085f * sc, 0.045f * sc)), q.y - 0.085f * sc);
                    L.Add(On(hd, HairL(q => Mathf.Min(Ell(q, F(0.09f, 0.083f), 0.035f * sc, 0.014f * sc), Ell(q, F(0.125f, 0.08f), 0.025f * sc, 0.012f * sc)), Tint(h.hair, 0.1f)), F(0.1f, 0.08f), 0.06f * sc));
                    L.Add(On(hd, HairL(beard, h.hair), F(0.06f, 0.04f), 0.12f * sc));
                    L.Add(On(hd, Solid(q => Cone(q, F(0.085f, 0.072f), F(0.122f, 0.078f), 0.005f * sc, 0.004f * sc), H("4A1A16")), F(0.1f, 0.075f), 0.03f * sc));
                }
                if (!h.bald && h.helm == Helm.None)
                {
                    // fringe over the forehead
                    Sdf fringe = q => Mathf.Max(Ell(q, F(0.005f, 0.2f), 0.15f * sc, 0.105f * sc), -(q.y - (0.19f + 0.06f * Mathf.Sin(q.x * 40f / sc) * 0.25f) * sc));
                    L.Add(On(hd, HairL(fringe, h.hair), F(0.01f, 0.24f), 0.16f * sc));
                }
            }
            Helmet(L, h, hd, p);
            if (h.fishFin)
            {
                Sdf fin = q => Poly(q, Pts(-0.13f * sc, 0.2f * sc, -0.06f * sc, 0.31f * sc, 0.02f * sc, 0.33f * sc, 0.08f * sc, 0.3f * sc, 0.03f * sc, 0.27f * sc, -0.08f * sc, 0.24f * sc));
                L.Add(On(hd, Bev(Cloth(fin, Tint(h.cape1, 0.1f)), 0.03f, 0.012f, 0.3f), F(-0.03f, 0.27f), 0.12f * sc));
                for (int i = 0; i < 4; i++) { float x = (-0.1f + i * 0.045f) * sc; L.Add(On(hd, Solid(q => Mathf.Max(Seg(q, new Vector2(x, 0.24f * sc), new Vector2(x + 0.02f * sc, 0.33f * sc), 0.003f * sc), fin(q)), Dk(h.cape1, 0.6f)), new Vector2(x, 0.28f * sc), 0.06f * sc)); }
            }
            if (h.goatHorns)
            {
                // ram horns curling back and down around the ear
                var pts = Curve(F(0.0f, 0.28f), new Vector2(-1f, 0.7f), 0.24f * sc, 230f, 9);
                L.Add(On(hd, Bev(Gloss(q => Tube(q, pts, 0.034f * sc, 0.012f * sc), h.hornCol, 0.03f), 0.025f, 0.012f, 0.5f), F(-0.07f, 0.22f), 0.16f * sc));
                for (int i = 1; i < 7; i++) { var c = pts[i]; L.Add(On(hd, Solid(q => Mathf.Max(Circle(q, c, 0.03f * sc), Mathf.Abs((q - c).magnitude - 0.026f * sc) - 0.002f * sc), Dk(h.hornCol, 0.6f)), c, 0.035f * sc)); }
            }
            if (h.horns.a > 0f)
            {
                for (int sgn = -1; sgn <= 1; sgn += 2)
                {
                    var a0 = F(sgn < 0 ? -0.06f : 0.06f, 0.27f); var a1 = a0 + F(sgn * 0.035f + 0.01f, 0.11f);
                    L.Add(On(hd, Bev(Gloss(q => Cone(q, a0, a1, 0.026f * sc, 0.004f * sc), sgn < 0 ? Dk(h.horns, 0.75f) : h.horns, 0.02f), 0.02f, 0.012f), (a0 + a1) * 0.5f, 0.08f * sc));
                }
            }
        }

        /// <summary>Bandage stripes over a limb or the face (mummies).</summary>
        static void Wrap(List<Layer> L, Bone b, Sdf shape, Color c, Vector2 centre, float r)
        {
            L.Add(On(b, Solid(q => Mathf.Max(shape(q) + 0.002f, Mathf.Abs(Mathf.Repeat(q.y * 42f + q.x * 18f, 1f) - 0.5f) * 0.024f - 0.0018f), Dk(c, 0.62f)), centre, r));
        }

        /// <summary>Ghost tail: the robe trails into a wavy wisp instead of legs.</summary>
        static void Wisp(List<Layer> L, HumanSpec h, Skeleton s, Pose p)
        {
            var top = s.pelvis.W(0f, 0f);
            float sway = Mathf.Sin(p.bob * 300f);
            var pts = new[] { top + new Vector2(0, 0.04f), top + new Vector2(-0.02f, -0.12f), top + new Vector2(-0.06f + 0.02f * sway, -0.23f), top + new Vector2(-0.15f + 0.03f * sway, -0.3f) };
            Sdf tail = q => Tube(q, pts, 0.11f * h.build.bulk, 0.012f);
            var cen = top + new Vector2(-0.06f, -0.12f);
            L.Add(World(Bev(Cloth(tail, h.cloth), 0.05f, 0.012f, 0.35f), cen, 0.25f));
            L.Add(World(GlowL(tail, new Color(h.magic.r, h.magic.g, h.magic.b, 0.22f), 0.06f), cen, 0.3f));
        }

        static void Eye(List<Layer> L, HumanSpec h, Bone hd, Vector2 c, float k, float blink)
        {
            float open = Mathf.Clamp01(1f - blink);
            if (open < 0.2f)
            {
                L.Add(On(hd, Solid(q => Cone(q, c + new Vector2(-0.03f, 0) * k, c + new Vector2(0.03f, 0.004f) * k, 0.005f * k, 0.004f * k), H("2A1410")), c, 0.04f * k));
                return;
            }
            float ry = 0.04f * k * open;
            L.Add(On(hd, Solid(q => Ell(q, c, 0.03f * k, ry), Color.white, 0.007f * k), c, 0.05f * k));
            if (h.glowEyes)
            {
                L.Add(On(hd, GlowL(q => Ell(q, c, 0.028f * k, ry * 0.9f), new Color(h.magic.r, h.magic.g, h.magic.b, 1f), 0.025f * k), c, 0.06f * k));
                return;
            }
            var ic = c + new Vector2(0.008f, -0.004f) * k;
            L.Add(On(hd, Bev(Gloss(Inter(q => Ell(q, ic, 0.022f * k, 0.03f * k * open), q => Ell(q, c, 0.03f * k, ry)), h.eyes, 0.02f), 0.02f, 0f, 0.6f), c, 0.05f * k));
            L.Add(On(hd, Solid(q => Mathf.Max(Ell(q, ic + new Vector2(0.002f, 0) * k, 0.011f * k, 0.017f * k * open), Ell(q, c, 0.03f * k, ry)), H("10121C")), c, 0.04f * k));
            L.Add(On(hd, Solid(q => Circle(q, c + new Vector2(-0.002f, 0.014f * open) * k, 0.0075f * k), Color.white), c, 0.03f * k));
            L.Add(On(hd, Solid(q => Circle(q, c + new Vector2(0.016f, -0.012f * open) * k, 0.0035f * k), new Color(1, 1, 1, 0.8f)), c, 0.03f * k));
            // upper lid line
            L.Add(On(hd, Solid(q => Mathf.Max(Ring(q, c, 0.031f * k, 0.0045f * k), -(q.y - c.y - 0.012f * k)), H("2A1410")), c, 0.045f * k));
        }

        static void Helmet(List<Layer> L, HumanSpec h, Bone hd, Pose p)
        {
            float sc = h.build.headScale;
            Vector2 F(float x, float y) => new Vector2(x, y) * sc;
            switch (h.helm)
            {
                case Helm.Greek:
                {
                    // dome with cheek guards; the face opening is cut out at the front
                    Sdf dome = q => Minus(r => Mathf.Min(Ell(r, F(0.0f, 0.195f), 0.158f * sc, 0.142f * sc), Box(r, F(-0.06f, 0.12f), F(0.09f, 0.06f), 0.05f * sc)),
                                          r => Mathf.Min(Box(r, F(0.14f, 0.1f), F(0.115f, 0.118f), 0.06f * sc), Box(r, F(0.18f, 0.0f), F(0.12f, 0.08f))))(q);
                    L.Add(On(hd, Bev(Metal(dome, h.helmMetal, 0.04f), 0.045f, 0.012f, 0.6f), F(0.0f, 0.17f), 0.19f * sc));
                    // brow band
                    L.Add(On(hd, Solid(q => Mathf.Max(Mathf.Abs(Mathf.Min(Box(q, F(0.14f, 0.1f), F(0.115f, 0.118f), 0.06f * sc), Box(q, F(0.18f, 0.0f), F(0.12f, 0.08f))) - 0.014f * sc) - 0.007f * sc, dome(q)), Dk(h.helmMetal[0], 1.4f)), F(0.07f, 0.15f), 0.14f * sc));
                    // crest holder + plume arching front to back
                    L.Add(On(hd, Bev(Metal(q => Box(q, F(0.0f, 0.335f), F(0.03f, 0.022f), 0.01f * sc), h.helmMetal, 0.015f), 0.015f), F(0, 0.335f), 0.04f * sc));
                    Sdf plume = q =>
                    {
                        var c = F(-0.01f, 0.2f);
                        var v = q - c; float r = v.magnitude, ang = Mathf.Atan2(v.y, v.x) * Mathf.Rad2Deg;
                        float band = Mathf.Abs(r - 0.175f * sc) - (0.045f + 0.01f * Mathf.Sin(ang * 0.2f)) * sc;
                        float cut = Mathf.Max(25f - ang, ang - 175f) * 0.002f;
                        return Mathf.Min(Mathf.Max(band, cut), Cone(q, F(-0.17f, 0.24f), F(-0.215f, 0.09f), 0.045f * sc, 0.02f * sc));
                    };
                    var pc = h.crest;
                    L.Add(On(hd, Bev(Cloth(plume, pc), 0.035f, 0.012f, 0.4f), F(-0.03f, 0.33f), 0.2f * sc));
                    L.Add(On(hd, Solid(q => Mathf.Max(plume(q) + 0.012f * sc, Mathf.Abs(Mathf.Repeat(Mathf.Atan2(q.y - 0.2f * sc, q.x + 0.01f * sc) * 9f, 1f) - 0.5f) - 0.12f), Tint(pc, 0.3f)), F(-0.03f, 0.33f), 0.2f * sc));
                    break;
                }
                case Helm.Hood:
                {
                    Sdf hood = q => Minus(r => Mathf.Min(Ell(r, F(-0.005f, 0.17f), 0.175f * sc, 0.175f * sc), Poly(r, Pts(-0.17f * sc, 0.1f * sc, -0.12f * sc, 0.35f * sc, -0.26f * sc, 0.0f))),
                                          r => Ell(r, F(0.085f, 0.13f), 0.1f * sc, 0.11f * sc))(q);
                    L.Add(On(hd, Bev(Cloth(hood, h.cape1), 0.05f, 0.012f, 0.5f), F(-0.02f, 0.17f), 0.22f * sc));
                    L.Add(On(hd, Solid(q => Mathf.Max(Mathf.Abs(Ell(q, F(0.085f, 0.13f), 0.1f * sc, 0.11f * sc) - 0.006f) - 0.004f, hood(q) - 0.001f), Dk(h.trim, 0.7f)), F(0.08f, 0.13f), 0.13f * sc));
                    L.Add(On(hd, Solid(q => Mathf.Max(Ell(q, F(0.085f, 0.13f), 0.1f * sc, 0.11f * sc) - 0.0f, -(Ell(q, F(0.06f, 0.12f), 0.1f * sc, 0.11f * sc))), new Color(0.05f, 0.02f, 0.08f, 0.55f)), F(0.08f, 0.13f), 0.13f * sc));
                    break;
                }
                case Helm.WizardHat:
                {
                    Sdf brim = q => Ell(q, F(0.01f, 0.25f), 0.2f * sc, 0.035f * sc);
                    Sdf cone = q => Poly(q, Pts(-0.12f * sc, 0.25f * sc, 0.13f * sc, 0.25f * sc, 0.02f * sc, 0.47f * sc, -0.14f * sc, 0.56f * sc, -0.06f * sc, 0.42f * sc));
                    L.Add(On(hd, Bev(Cloth(cone, h.cape1), 0.04f, 0.012f, 0.4f), F(-0.01f, 0.4f), 0.2f * sc));
                    L.Add(On(hd, Bev(Cloth(q => Mathf.Max(cone(q), Mathf.Abs(q.y - 0.3f * sc) - 0.022f * sc), h.trim), 0.02f, 0f), F(0, 0.3f), 0.15f * sc));
                    L.Add(On(hd, Bev(Cloth(brim, Dk(h.cape1, 0.9f)), 0.03f, 0.012f), F(0.01f, 0.25f), 0.21f * sc));
                    L.Add(On(hd, Sparkle(F(-0.13f, 0.55f), 0.035f * sc), F(-0.13f, 0.55f), 0.04f * sc));
                    break;
                }
                case Helm.Horned:
                {
                    Sdf dome = q => Minus(r => Ell(r, F(0.0f, 0.19f), 0.158f * sc, 0.14f * sc), r => Box(r, F(0.13f, 0.08f), F(0.11f, 0.1f), 0.05f * sc))(q);
                    for (int sgn = -1; sgn <= 1; sgn += 2)
                    {
                        float sx = sgn;
                        Sdf horn = q =>
                        {
                            float best = 9f;
                            for (int i = 0; i <= 8; i++)
                            {
                                float k = i / 8f;
                                var c = new Vector2(sx * (0.11f + 0.07f * k) + (sx < 0 ? -0.03f : 0.0f), 0.24f + 0.16f * k - 0.05f * k * k) * sc;
                                best = Mathf.Min(best, Circle(q, c, Mathf.Lerp(0.032f, 0.008f, k) * sc));
                            }
                            return best;
                        };
                        L.Add(On(hd, Bev(Gloss(horn, sgn < 0 ? H("C9BC9A") : H("F2E8CC"), 0.03f), 0.025f), F(sx * 0.14f, 0.32f), 0.13f * sc));
                    }
                    L.Add(On(hd, Bev(Metal(dome, h.helmMetal, 0.04f), 0.045f, 0.012f, 0.6f), F(0f, 0.19f), 0.18f * sc));
                    L.Add(On(hd, Bev(Metal(q => Mathf.Max(Box(q, F(0.03f, 0.2f), F(0.14f, 0.016f), 0.01f * sc), dome(q) - 0.004f), Dk(h.helmMetal, 0.8f), 0.012f), 0.012f, 0f), F(0.03f, 0.2f), 0.15f * sc));
                    L.Add(On(hd, Bev(Metal(q => Mathf.Max(Box(q, F(0.06f, 0.12f), F(0.012f, 0.07f), 0.006f), dome(q) + 0.002f), Dk(h.helmMetal, 0.9f), 0.01f), 0.01f, 0.006f), F(0.06f, 0.12f), 0.08f * sc));
                    break;
                }
                case Helm.Crown:
                {
                    Sdf crown = q => Mathf.Min(Box(q, F(0.01f, 0.27f), F(0.12f, 0.025f), 0.01f * sc), Poly(q, Pts(-0.11f * sc, 0.28f * sc, -0.09f * sc, 0.36f * sc, -0.05f * sc, 0.29f * sc, 0.01f * sc, 0.38f * sc, 0.07f * sc, 0.29f * sc, 0.11f * sc, 0.36f * sc, 0.13f * sc, 0.28f * sc)));
                    if (!h.bald && !h.skeleton) L.Add(On(hd, HairL(q => Mathf.Max(Ell(q, F(0.005f, 0.2f), 0.152f * sc, 0.11f * sc), -(q.y - 0.18f * sc)), h.hair), F(0.0f, 0.25f), 0.16f * sc));
                    L.Add(On(hd, Bev(Metal(crown, h.helmMetal, 0.02f), 0.02f, 0.012f), F(0.01f, 0.31f), 0.15f * sc));
                    L.Add(On(hd, Gem(Pts(0.01f * sc, 0.29f * sc, 0.025f * sc, 0.27f * sc, 0.01f * sc, 0.25f * sc, -0.005f * sc, 0.27f * sc), h.gem, 0.4f, 0.006f), F(0.01f, 0.27f), 0.03f * sc));
                    break;
                }
                case Helm.Winged:
                {
                    Sdf dome = q => Minus(r => Ell(r, F(0.0f, 0.19f), 0.158f * sc, 0.14f * sc), r => Box(r, F(0.13f, 0.08f), F(0.11f, 0.1f), 0.05f * sc))(q);
                    for (int i = 0; i < 3; i++)
                    {
                        float k = i;
                        L.Add(On(hd, Bev(Gloss(q => Ell(Rot(q - F(-0.12f - 0.03f * k, 0.25f + 0.05f * k), 35f + 12f * k), Vector2.zero, 0.075f * sc, 0.022f * sc), H("F4F8FF"), 0.02f), 0.02f, 0.01f), F(-0.15f, 0.3f), 0.12f * sc));
                    }
                    L.Add(On(hd, Bev(Metal(dome, h.helmMetal, 0.04f), 0.045f, 0.012f, 0.6f), F(0f, 0.19f), 0.18f * sc));
                    break;
                }
                case Helm.Skull:
                    break;
                case Helm.Nemes:
                {
                    // striped royal headcloth falling behind the ears, gold band and cobra
                    Sdf cloth = q => Minus(r => Mathf.Min(Ell(r, F(0.0f, 0.2f), 0.16f * sc, 0.13f * sc), Poly(r, Pts(-0.13f * sc, 0.2f * sc, -0.02f * sc, 0.2f * sc, -0.02f * sc, -0.02f * sc, -0.17f * sc, -0.04f * sc))),
                                           r => Box(r, F(0.14f, 0.1f), F(0.115f, 0.12f), 0.06f * sc))(q);
                    L.Add(On(hd, Bev(Cloth(cloth, h.cape1), 0.04f, 0.012f, 0.5f), F(-0.03f, 0.13f), 0.22f * sc));
                    L.Add(On(hd, Solid(q => Mathf.Max(cloth(q) + 0.004f, Mathf.Abs(Mathf.Repeat(q.y * 30f / sc, 1f) - 0.5f) * 0.04f - 0.007f), h.trim), F(-0.03f, 0.13f), 0.22f * sc));
                    L.Add(On(hd, Bev(Metal(q => Mathf.Max(Box(q, F(0.03f, 0.23f), F(0.14f, 0.017f), 0.008f * sc), Ell(q, F(0.0f, 0.2f), 0.165f * sc, 0.14f * sc)), h.helmMetal, 0.012f), 0.012f, 0.01f), F(0.03f, 0.23f), 0.15f * sc));
                    L.Add(On(hd, Bev(Metal(q => Mathf.Min(Ell(q, F(0.13f, 0.27f), 0.014f * sc, 0.03f * sc), Circle(q, F(0.138f, 0.3f), 0.016f * sc)), h.helmMetal, 0.01f), 0.01f, 0.008f), F(0.13f, 0.28f), 0.04f * sc));
                    break;
                }
            }
        }

        static void Shield(List<Layer> L, HumanSpec h, Bone hand)
        {
            // round hoplon held facing the viewer, centred a little in front of the fist
            var c = hand.W(0.01f, 0.03f);
            var w = new Bone(c, 0f);
            float r = 0.105f * h.build.bulk;
            L.Add(On(w, Bev(Metal(q => Circle(q, Vector2.zero, r), h.shieldRim, 0.03f), 0.03f, 0.013f, 0.6f), Vector2.zero, r));
            L.Add(On(w, Bev(Gloss(q => Circle(q, Vector2.zero, r - 0.02f), h.shieldFace, 0.035f), 0.035f, 0.006f, 0.7f), Vector2.zero, r));
            if (h.emblemBolt)
                L.Add(On(w, Bev(Metal(q => Poly(q, Scale(BoltPts, 0.075f, new Vector2(0.005f, 0f))), h.shieldRim, 0.012f, 0.007f), 0.012f, 0.007f), Vector2.zero, 0.08f));
            else
                L.Add(On(w, Bev(Metal(q => Circle(q, Vector2.zero, 0.03f), h.shieldRim, 0.02f), 0.02f, 0.008f), Vector2.zero, 0.04f));
            for (int i = 0; i < 8; i++)
            {
                float a = i * 45f * Mathf.Deg2Rad; var sp = new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * (r - 0.01f);
                L.Add(On(w, Bev(Metal(q => Circle(q, sp, 0.008f), h.shieldRim, 0.008f), 0.008f, 0.004f), sp, 0.012f));
            }
        }

        static void HeldWeapon(List<Layer> L, HumanSpec h, Bone wp, bool back, Pose p, bool front)
        {
            var blade = Body(h.blade, back); var hilt = Body(h.hilt, back);
            switch (h.weapon)
            {
                case Weapon.Sword:
                    L.Add(On(wp, Bev(Gloss(q => Seg(q, new Vector2(0, -0.035f), new Vector2(0, 0.04f), 0.014f), h.leather, 0.015f), 0.015f, 0.008f), new Vector2(0, 0), 0.05f));
                    L.Add(On(wp, Bev(Metal(q => Circle(q, new Vector2(0, -0.045f), 0.017f), hilt, 0.015f), 0.015f, 0.008f), new Vector2(0, -0.045f), 0.02f));
                    L.Add(On(wp, Bev(Metal(q => Poly(q, Pts(-0.022f, 0.052f, 0.022f, 0.052f, 0.019f, 0.34f, 0f, 0.39f, -0.019f, 0.34f)), blade, 0.025f), 0.022f, 0.01f, 0.2f), new Vector2(0, 0.22f), 0.18f));
                    L.Add(On(wp, Solid(q => Seg(q, new Vector2(0, 0.07f), new Vector2(0, 0.32f), 0.0035f), Dk(blade[1], 0.7f)), new Vector2(0, 0.17f), 0.12f));
                    L.Add(On(wp, Bev(Metal(q => Mathf.Min(Box(q, new Vector2(0, 0.048f), new Vector2(0.052f, 0.012f), 0.008f), Circle(q, new Vector2(0, 0.048f), 0.017f)), hilt, 0.015f), 0.015f, 0.009f), new Vector2(0, 0.048f), 0.06f));
                    L.Add(On(wp, Gem(Pts(0f, 0.06f, 0.01f, 0.048f, 0f, 0.036f, -0.01f, 0.048f), h.gem, 0.4f, 0.004f), new Vector2(0, 0.048f), 0.015f));
                    break;
                case Weapon.Spear:
                    L.Add(On(wp, Bev(Wood(q => Seg(q, new Vector2(0, -0.22f), new Vector2(0, 0.34f), 0.012f), H("8A5A2E"), 0.009f), 0.012f, 0.009f), new Vector2(0, 0.06f), 0.3f));
                    L.Add(On(wp, Bev(Metal(q => Poly(q, Pts(0f, 0.47f, 0.035f, 0.38f, 0.012f, 0.33f, -0.012f, 0.33f, -0.035f, 0.38f)), blade, 0.02f), 0.02f, 0.01f), new Vector2(0, 0.4f), 0.08f));
                    L.Add(On(wp, Bev(Metal(q => Box(q, new Vector2(0, 0.325f), new Vector2(0.018f, 0.012f), 0.005f), hilt, 0.01f), 0.01f, 0.008f), new Vector2(0, 0.325f), 0.025f));
                    L.Add(On(wp, Bev(Cloth(q => Box(q, new Vector2(0, 0.29f), new Vector2(0.016f, 0.025f), 0.008f), h.cape1), 0.015f, 0.008f), new Vector2(0, 0.29f), 0.03f));
                    break;
                case Weapon.Staff:
                    L.Add(On(wp, Bev(Wood(q => Seg(q, new Vector2(0, -0.25f), new Vector2(0, 0.3f), 0.013f), H("7A4A22"), 0.009f), 0.012f, 0.009f), new Vector2(0, 0.03f), 0.3f));
                    L.Add(On(wp, Bev(Metal(q => Mathf.Max(Ring(q, new Vector2(0, 0.35f), 0.045f, 0.01f), -(q.y - 0.31f)), hilt, 0.012f), 0.012f, 0.008f), new Vector2(0, 0.36f), 0.06f));
                    L.Add(On(wp, GlowL(q => Circle(q, new Vector2(0, 0.355f), 0.03f), new Color(h.magic.r, h.magic.g, h.magic.b, 0.7f + 0.3f * p.glow), 0.06f + 0.05f * p.glow), new Vector2(0, 0.355f), 0.12f));
                    L.Add(On(wp, Gem(Pts(0f, 0.395f, 0.026f, 0.355f, 0f, 0.315f, -0.026f, 0.355f), h.gem, 0.4f, 0.006f), new Vector2(0, 0.355f), 0.04f));
                    break;
                case Weapon.Bow:
                {
                    // bow held upright in the hand; limbs arc away from the archer
                    Sdf limb = q => Mathf.Max(Mathf.Max(Ring(q, new Vector2(-0.24f, 0f), 0.27f, 0.011f), -(q.x - 0.0f) - 0.02f), Mathf.Abs(q.y) - 0.24f);
                    var bw = new Bone(wp.o, wp.a); // local y = up the bow
                    L.Add(On(bw, Bev(Wood(limb, H("8A5228"), 0.009f), 0.012f, 0.009f), new Vector2(0.02f, 0), 0.26f));
                    L.Add(On(bw, Bev(Metal(q => Mathf.Max(limb(q) - 0.004f, Mathf.Abs(q.y) - 0.03f), hilt, 0.01f), 0.01f, 0.006f), new Vector2(0.03f, 0), 0.04f));
                    float pull = Mathf.Clamp01(p.glow);
                    var top = new Vector2(-0.0f, 0.235f); var bot = new Vector2(0.0f, -0.235f); var mid = new Vector2(-0.06f - 0.07f * pull, 0f);
                    L.Add(On(bw, Solid(q => Mathf.Min(Seg(q, top, mid, 0.003f), Seg(q, mid, bot, 0.003f)), H("EDE6D6")), new Vector2(-0.04f, 0), 0.25f));
                    break;
                }
                case Weapon.Hammer:
                    L.Add(On(wp, Bev(Wood(q => Seg(q, new Vector2(0, -0.05f), new Vector2(0, 0.24f), 0.014f), H("7A4A22"), 0.009f), 0.012f, 0.009f), new Vector2(0, 0.1f), 0.16f));
                    L.Add(On(wp, Bev(Metal(q => Box(q, new Vector2(0, 0.28f), new Vector2(0.085f, 0.05f), 0.015f), blade, 0.03f), 0.03f, 0.011f, 0.4f), new Vector2(0, 0.28f), 0.1f));
                    L.Add(On(wp, Bev(Metal(q => Mathf.Min(Box(q, new Vector2(-0.085f, 0.28f), new Vector2(0.012f, 0.06f), 0.006f), Box(q, new Vector2(0.085f, 0.28f), new Vector2(0.012f, 0.06f), 0.006f)), hilt, 0.012f), 0.012f, 0.009f), new Vector2(0, 0.28f), 0.11f));
                    break;
                case Weapon.Axe:
                    L.Add(On(wp, Bev(Wood(q => Seg(q, new Vector2(0, -0.05f), new Vector2(0, 0.27f), 0.013f), H("7A4A22"), 0.009f), 0.012f, 0.009f), new Vector2(0, 0.11f), 0.17f));
                    L.Add(On(wp, Bev(Metal(q => Mathf.Max(Circle(q, new Vector2(0.03f, 0.24f), 0.09f), -(q.x - 0.0f)), blade, 0.03f), 0.03f, 0.011f, 0.4f), new Vector2(0.06f, 0.24f), 0.1f));
                    break;
                case Weapon.Scythe:
                    L.Add(On(wp, Bev(Wood(q => Seg(q, new Vector2(0, -0.22f), new Vector2(0, 0.32f), 0.012f), H("3A2A3A"), 0.009f), 0.012f, 0.009f), new Vector2(0, 0.05f), 0.28f));
                    L.Add(On(wp, Bev(Metal(q => Mathf.Max(Mathf.Max(Circle(q, new Vector2(-0.13f, 0.3f), 0.15f), -Circle(q, new Vector2(-0.15f, 0.25f), 0.14f)), q.x - 0.01f), blade, 0.02f), 0.02f, 0.01f), new Vector2(-0.12f, 0.33f), 0.15f));
                    L.Add(On(wp, GlowL(q => Mathf.Max(Mathf.Max(Circle(q, new Vector2(-0.13f, 0.3f), 0.15f), -Circle(q, new Vector2(-0.15f, 0.25f), 0.14f)), q.x - 0.01f), new Color(h.magic.r, h.magic.g, h.magic.b, 0.35f + 0.4f * p.glow), 0.04f), new Vector2(-0.12f, 0.33f), 0.18f));
                    break;
            }
        }
    }
}
#endif
