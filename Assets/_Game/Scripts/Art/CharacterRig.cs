using System.Collections.Generic;
using UnityEngine;
using S = OneGodArmy.SpriteFactory.Shape;

namespace OneGodArmy
{
    /// <summary>
    /// Describes a stylized character as a list of layered parts built from the shape kit.
    /// The same description is rendered in the world (CharacterView) and in UI (PortraitView),
    /// so cards and battlefield units always match. Characters face right; views mirror them.
    /// </summary>
    public static class CharacterRig
    {
        public enum Bone { Root, Body, Head, Weapon, LegL, LegR, WingL, WingR, Aura }

        public struct Part
        {
            public string name;
            public Bone bone;
            public Sprite sprite;
            public Color color;
            public Vector2 pos;
            public Vector2 scale;
            public float rot;
            public int order;
            public bool additive;
        }

        /// <summary>Pivot positions of bones relative to the character's feet (before size scaling).</summary>
        public static Vector2 BonePivot(VisualSpec v, Bone b)
        {
            float lift = v.flying ? 0.55f : 0f;
            switch (b)
            {
                case Bone.Body: return new Vector2(0, 0.42f + lift);
                case Bone.Head: return HeadPos(v) + new Vector2(0, lift);
                case Bone.Weapon: return new Vector2(0.28f, 0.42f + lift);
                case Bone.LegL: return new Vector2(-0.1f, 0.18f + lift);
                case Bone.LegR: return new Vector2(0.1f, 0.18f + lift);
                case Bone.WingL: return new Vector2(-0.12f, 0.6f + lift);
                case Bone.WingR: return new Vector2(0.12f, 0.6f + lift);
                case Bone.Aura: return new Vector2(0, 0.5f + lift);
                default: return Vector2.zero;
            }
        }

        static Vector2 HeadPos(VisualSpec v) => v.body switch
        {
            BodyShape.Beast => new Vector2(0.38f, 0.62f),
            BodyShape.Golem or BodyShape.Titan or BodyShape.Brute => new Vector2(0, 0.98f),
            BodyShape.Bird => new Vector2(0.3f, 0.62f),
            BodyShape.Serpent => new Vector2(0.25f, 0.95f),
            BodyShape.Dragon => new Vector2(0.48f, 0.95f),
            BodyShape.Hydra => new Vector2(0.05f, 1.05f),
            BodyShape.Kraken => new Vector2(0, 0.72f),
            BodyShape.Ghost => new Vector2(0, 0.82f),
            BodyShape.Imp => new Vector2(0, 0.78f),
            _ => new Vector2(0, 0.86f),
        };

        public static List<Part> Describe(VisualSpec v, Color rarityGlow, bool isGod, bool enemy)
        {
            var parts = new List<Part>();
            Color p = v.primary, s = v.secondary, skin = v.skin;
            Color dark = p.Mul(0.55f); dark.a = 1;
            Color steelC = new Color(0.8f, 0.85f, 0.92f);
            Color eye = enemy ? new Color(1f, 0.25f, 0.2f) : new Color(0.08f, 0.08f, 0.14f);

            void Add(string name, Bone bone, Sprite sp, Color c, float x, float y, float sx, float sy, float rot = 0, int order = 0, bool add = false)
            {
                parts.Add(new Part { name = name, bone = bone, sprite = sp, color = c, pos = new Vector2(x, y), scale = new Vector2(sx, sy), rot = rot, order = order, additive = add });
            }

            var circle = SpriteFactory.Shaded(S.Circle);
            var capsule = SpriteFactory.Shaded(S.Capsule);
            var box = SpriteFactory.Shaded(S.Box);
            var tri = SpriteFactory.Shaded(S.Triangle);
            var diamond = SpriteFactory.Shaded(S.Diamond);
            var crescent = SpriteFactory.Shaded(S.Crescent);
            var tear = SpriteFactory.Shaded(S.Teardrop);
            var star = SpriteFactory.Shaded(S.Star);
            var glow = SpriteFactory.Glow;

            // Aura (rarity / god)
            if (isGod) Add("aura", Bone.Aura, glow, v.glow.WithAlpha(0.55f), 0, 0, 2.4f, 2.4f, 0, -20, true);
            else if (rarityGlow.a > 0.01f) Add("aura", Bone.Aura, glow, rarityGlow.WithAlpha(0.35f), 0, 0, 1.5f, 1.5f, 0, -20, true);

            bool humanoid = v.body is BodyShape.Knight or BodyShape.Archer or BodyShape.Mage or BodyShape.Emperor or BodyShape.Skeleton or BodyShape.Imp;

            if (v.wings || v.body == BodyShape.Bird || v.body == BodyShape.Dragon)
            {
                float ws = v.body == BodyShape.Dragon ? 1.0f : v.body == BodyShape.Bird ? 0.8f : 0.7f;
                Color wc = v.body == BodyShape.Bird ? s : p.Mul(0.85f);
                Add("wingBack", Bone.WingL, tear, wc.Mul(0.8f), -0.1f, 0.15f, 0.45f * ws, 0.75f * ws, 50, -8);
                Add("wingFront", Bone.WingR, tear, wc, 0.05f, 0.18f, 0.45f * ws, 0.8f * ws, -35, 12);
            }

            if (humanoid)
            {
                // Sizes below are in world units (feet at y = 0, head pivot at y = 0.86).
                var trap = SpriteFactory.Shaded(S.Trapezoid);
                bool robe = v.body == BodyShape.Mage || v.body == BodyShape.Emperor;
                bool skeleton = v.body == BodyShape.Skeleton;
                Color cloth = skeleton ? dark : p;
                Color hair = isGod ? s.Lerp(Color.white, 0.75f) : (v.body == BodyShape.Imp ? dark : new Color(0.32f, 0.2f, 0.12f));
                Color capeC = isGod ? v.glow.Mul(0.55f).Lerp(p, 0.15f) : s.Mul(0.7f);
                capeC.a = 1;
                void U(string n, Bone b, Sprite sp, Color c, float ax, float ay, float w, float h, float r, int o, float cw = 1.2f)
                {
                    var piv = BonePivot(new VisualSpec { body = v.body }, b);
                    Add(n, b, sp, c, ax - piv.x, ay - piv.y, w / cw, h / 1.2f, r, o);
                }

                if (v.cape || isGod) U("cape", Bone.Body, trap, capeC, -0.05f, 0.33f, 0.5f, 0.5f, 6, -6);
                U("armBack", Bone.Body, capsule, cloth.Mul(0.75f), -0.16f, 0.42f, 0.1f, 0.24f, -12, -3, 0.77f);
                U("handBack", Bone.Body, circle, skin.Mul(0.85f), -0.19f, 0.31f, 0.09f, 0.09f, 0, -2);
                if (!robe)
                {
                    U("legL", Bone.LegL, capsule, dark, -0.08f, 0.12f, 0.12f, 0.26f, 0, -2, 0.77f);
                    U("legR", Bone.LegR, capsule, dark.Mul(1.15f), 0.08f, 0.12f, 0.12f, 0.26f, 0, -1, 0.77f);
                    U("torso", Bone.Body, box, cloth, 0, 0.39f, 0.34f, 0.34f, 0, 0);
                    U("belt", Bone.Body, box, s, 0, 0.27f, 0.35f, 0.06f, 0, 1);
                    U("buckle", Bone.Body, box, s.Lerp(Color.white, 0.4f), 0.03f, 0.27f, 0.07f, 0.07f, 0, 2);
                    if (v.body == BodyShape.Knight) U("chestplate", Bone.Body, trap, s.Lerp(p, 0.3f), 0.01f, 0.43f, 0.24f, 0.2f, 180, 1);
                    if (skeleton)
                        for (int r = 0; r < 3; r++) U("rib" + r, Bone.Body, box, skin.Mul(0.9f), 0.01f, 0.36f + r * 0.065f, 0.22f, 0.035f, 0, 1);
                }
                else
                {
                    U("robe", Bone.Body, trap, p, 0, 0.27f, 0.44f, 0.56f, 0, 0);
                    U("robeHem", Bone.Body, box, s, 0, 0.04f, 0.44f, 0.07f, 0, 1);
                    U("sash", Bone.Body, box, s, 0.0f, 0.34f, 0.08f, 0.42f, 28, 1);
                }
                if (isGod || v.body == BodyShape.Knight)
                {
                    U("shoulderB", Bone.Body, circle, s.Mul(0.85f), -0.15f, 0.52f, 0.15f, 0.13f, 0, -1);
                    U("shoulderF", Bone.Body, circle, s, 0.16f, 0.52f, 0.16f, 0.14f, 0, 4);
                }

                float hw = v.body == BodyShape.Imp ? 0.44f : 0.4f; // oversized chibi heads
                if (v.body == BodyShape.Emperor || v.body == BodyShape.Archer || v.body == BodyShape.Imp)
                    U("hairBack", Bone.Head, circle, v.body == BodyShape.Archer ? p.Mul(0.85f) : hair.Mul(0.92f), -0.04f, 0.89f, hw * 1.12f, hw * 1.1f, 0, 3);
                U("head", Bone.Head, circle, skin, 0, 0.86f, hw, hw, 0, 5);
                U("eye", Bone.Head, SpriteFactory.Shaded(S.Circle, 0f), eye, 0.04f, 0.85f, skeleton ? 0.09f : 0.065f, skeleton ? 0.09f : 0.085f, 0, 7);
                U("eye2", Bone.Head, SpriteFactory.Shaded(S.Circle, 0f), eye, 0.14f, 0.85f, skeleton ? 0.08f : 0.058f, skeleton ? 0.08f : 0.078f, 0, 7);
                if (!enemy && !skeleton)
                {
                    U("shine", Bone.Head, SpriteFactory.Circle, Color.white, 0.05f, 0.87f, 0.025f, 0.025f, 0, 8);
                    U("shine2", Bone.Head, SpriteFactory.Circle, Color.white, 0.15f, 0.87f, 0.022f, 0.022f, 0, 8);
                    U("blush", Bone.Head, SpriteFactory.Circle, new Color(1f, 0.45f, 0.45f, 0.35f), 0.0f, 0.79f, 0.06f, 0.035f, 0, 6);
                }
                switch (v.body)
                {
                    case BodyShape.Knight:
                        U("helmet", Bone.Head, box, p.Lerp(steelC, 0.5f), -0.01f, 0.99f, 0.44f, 0.2f, 0, 6);
                        U("helmetRim", Bone.Head, box, s, 0.0f, 0.9f, 0.44f, 0.05f, 0, 7);
                        U("cheek", Bone.Head, box, p.Lerp(steelC, 0.5f), -0.15f, 0.8f, 0.1f, 0.2f, 0, 6);
                        U("plume", Bone.Head, tear, s, -0.06f, 1.16f, 0.12f, 0.24f, -25, 4);
                        break;
                    case BodyShape.Archer:
                        U("hood", Bone.Head, capsule, p.Mul(0.95f), -0.01f, 1.02f, 0.14f, 0.42f, 90, 6, 0.77f);
                        U("feather", Bone.Head, tear, s, -0.17f, 1.06f, 0.07f, 0.18f, 35, 4);
                        break;
                    case BodyShape.Mage:
                        U("brim", Bone.Head, capsule, p.Mul(0.85f), -0.01f, 1.0f, 0.1f, 0.54f, 90, 6, 0.77f);
                        U("hat", Bone.Head, tri, p, -0.04f, 1.2f, 0.36f, 0.4f, 12, 6);
                        U("hatBand", Bone.Head, box, s, -0.02f, 1.05f, 0.3f, 0.05f, 4, 7);
                        U("hatStar", Bone.Head, star, s.Lerp(Color.white, 0.3f), 0.0f, 1.15f, 0.09f, 0.09f, 0, 8);
                        break;
                    case BodyShape.Emperor:
                        U("fringe", Bone.Head, capsule, hair, 0.0f, 1.01f, 0.15f, 0.42f, 98, 6, 0.77f);
                        U("beard", Bone.Head, tear, hair, 0.06f, 0.72f, 0.3f, 0.3f, 180, 6);
                        U("moustache", Bone.Head, capsule, hair.Mul(0.95f), 0.09f, 0.79f, 0.06f, 0.18f, 90, 8, 0.77f);
                        break;
                    case BodyShape.Skeleton:
                        U("jaw", Bone.Head, box, skin.Mul(0.85f), 0.06f, 0.71f, 0.18f, 0.08f, 0, 6);
                        U("teeth", Bone.Head, box, dark, 0.06f, 0.72f, 0.14f, 0.015f, 0, 7);
                        break;
                    case BodyShape.Imp:
                        U("ear", Bone.Head, tri, skin.Mul(0.9f), -0.22f, 0.92f, 0.12f, 0.18f, 60, 4);
                        U("tail", Bone.Body, tear, skin.Mul(0.8f), -0.22f, 0.2f, 0.08f, 0.24f, 120, -4);
                        break;
                }
                // front arm + hand sit over the weapon grip so the weapon reads as held
                U("armFront", Bone.Weapon, capsule, cloth.Mul(1.05f), 0.22f, 0.45f, 0.1f, 0.24f, 35, 13, 0.77f);
                U("hand", Bone.Weapon, circle, skin, 0.29f, 0.39f, 0.1f, 0.1f, 0, 17);
            }
            else
            {
                switch (v.body)
                {
                    case BodyShape.Beast:
                        Add("tail", Bone.Body, tear, p.Mul(0.8f), -0.42f, 0.12f, 0.08f, 0.22f, 60, -3);
                        Add("legBL", Bone.LegL, capsule, dark, -0.2f, -0.05f, 0.1f, 0.16f, 0, -2);
                        Add("legBR", Bone.LegR, capsule, dark, 0.22f, -0.05f, 0.1f, 0.16f, 0, -2);
                        Add("body", Bone.Body, circle, p, 0, 0, 0.48f, 0.3f, 0, 0);
                        Add("mane", Bone.Body, circle, s.Mul(0.9f), 0.22f, 0.08f, 0.24f, 0.26f, 0, 1);
                        Add("head", Bone.Head, circle, p.Lerp(s, 0.15f), 0, 0, 0.26f, 0.24f, 0, 5);
                        Add("snout", Bone.Head, capsule, p.Mul(0.85f), 0.13f, -0.06f, 0.12f, 0.08f, 90, 6);
                        Add("ear", Bone.Head, tri, dark, -0.06f, 0.15f, 0.08f, 0.1f, 15, 4);
                        Add("eye", Bone.Head, SpriteFactory.Shaded(S.Circle, 0f), enemy ? eye : new Color(1f, 0.85f, 0.3f), 0.07f, 0.04f, 0.05f, 0.05f, 0, 7);
                        break;
                    case BodyShape.Golem:
                    case BodyShape.Titan:
                    case BodyShape.Brute:
                    {
                        bool titan = v.body == BodyShape.Titan;
                        Add("legL", Bone.LegL, box, dark, -0.04f, -0.06f, 0.15f, 0.2f, 0, -2);
                        Add("legR", Bone.LegR, box, dark, 0.04f, -0.06f, 0.15f, 0.2f, 0, -1);
                        Add("body", Bone.Body, box, p, 0, 0.12f, titan ? 0.42f : 0.46f, titan ? 0.44f : 0.4f, 0, 0);
                        Add("chest", Bone.Body, diamond, s, 0.02f, 0.18f, 0.2f, 0.18f, 0, 1);
                        Add("armBack", Bone.Body, circle, p.Mul(0.8f), -0.32f, 0.18f, 0.2f, 0.22f, 0, -1);
                        Add("armFront", Bone.Body, circle, p.Mul(1.05f), 0.33f, 0.1f, 0.2f, 0.22f, 0, 3);
                        Add("head", Bone.Head, v.body == BodyShape.Golem ? box : circle, v.body == BodyShape.Brute ? skin.Lerp(p, 0.5f) : p.Lerp(s, 0.2f), 0, 0, 0.24f, 0.22f, 0, 5);
                        Add("eye", Bone.Head, SpriteFactory.Shaded(S.Circle, 0f), v.body == BodyShape.Golem ? v.glow : eye, 0.06f, 0.02f, v.body == BodyShape.Brute ? 0.09f : 0.06f, 0.05f, 0, 7);
                        break;
                    }
                    case BodyShape.Bird:
                        Add("tail", Bone.Body, tri, s.Mul(0.85f), -0.32f, -0.05f, 0.16f, 0.2f, 100, -3);
                        Add("body", Bone.Body, tear, p, 0, 0, 0.34f, 0.3f, -90, 0);
                        Add("head", Bone.Head, circle, p.Lerp(Color.white, 0.2f), 0, 0, 0.2f, 0.2f, 0, 5);
                        Add("beak", Bone.Head, tri, new Color(1f, 0.75f, 0.2f), 0.13f, -0.02f, 0.07f, 0.1f, -90, 6);
                        Add("eye", Bone.Head, SpriteFactory.Shaded(S.Circle, 0f), eye, 0.05f, 0.03f, 0.045f, 0.05f, 0, 7);
                        break;
                    case BodyShape.Serpent:
                        Add("coil1", Bone.Body, circle, p.Mul(0.85f), -0.18f, -0.22f, 0.3f, 0.2f, 0, -1);
                        Add("coil2", Bone.Body, circle, p, 0.05f, -0.05f, 0.22f, 0.26f, 0, 0);
                        Add("belly", Bone.Body, capsule, s, 0.1f, 0.0f, 0.08f, 0.2f, 0, 1);
                        Add("neck", Bone.Body, capsule, p, 0.17f, 0.25f, 0.13f, 0.3f, -15, 2);
                        Add("head", Bone.Head, circle, p.Lerp(s, 0.2f), 0, 0, 0.22f, 0.18f, 0, 5);
                        Add("fin", Bone.Head, tri, s, -0.08f, 0.12f, 0.1f, 0.12f, 30, 4);
                        Add("eye", Bone.Head, SpriteFactory.Shaded(S.Circle, 0f), new Color(1f, 0.9f, 0.3f), 0.06f, 0.03f, 0.05f, 0.05f, 0, 7);
                        break;
                    case BodyShape.Dragon:
                        Add("tail", Bone.Body, tri, p.Mul(0.8f), -0.48f, -0.05f, 0.14f, 0.3f, 110, -3);
                        Add("legL", Bone.LegL, capsule, dark, -0.05f, -0.06f, 0.1f, 0.14f, 0, -2);
                        Add("body", Bone.Body, circle, p, 0, 0, 0.46f, 0.32f, 0, 0);
                        Add("belly", Bone.Body, circle, s, 0.06f, -0.06f, 0.3f, 0.18f, 0, 1);
                        Add("neck", Bone.Body, capsule, p, 0.3f, 0.26f, 0.13f, 0.3f, -30, 2);
                        Add("head", Bone.Head, capsule, p.Lerp(s, 0.1f), 0, 0, 0.18f, 0.28f, -75, 5);
                        Add("horn", Bone.Head, tri, s, -0.1f, 0.12f, 0.06f, 0.12f, 35, 4);
                        Add("eye", Bone.Head, SpriteFactory.Shaded(S.Circle, 0f), enemy ? eye : v.glow, 0.05f, 0.04f, 0.05f, 0.04f, 0, 7);
                        break;
                    case BodyShape.Ghost:
                        Add("body", Bone.Body, tear, p, 0, 0.05f, 0.34f, 0.46f, 180, 0);
                        Add("hood", Bone.Head, circle, p.Mul(0.75f), 0, 0, 0.3f, 0.3f, 0, 5);
                        Add("face", Bone.Head, circle, new Color(0.05f, 0.05f, 0.08f), 0.03f, -0.02f, 0.2f, 0.18f, 0, 6);
                        Add("eye", Bone.Head, SpriteFactory.Circle, v.secondary.Lerp(Color.white, 0.3f), 0.06f, 0.0f, 0.04f, 0.05f, 0, 7);
                        Add("eye2", Bone.Head, SpriteFactory.Circle, v.secondary.Lerp(Color.white, 0.3f), 0.14f, 0.0f, 0.035f, 0.045f, 0, 7);
                        break;
                    case BodyShape.Hydra:
                        Add("body", Bone.Body, circle, p, 0, -0.08f, 0.44f, 0.3f, 0, 0);
                        Add("neckL", Bone.Body, capsule, p.Mul(0.85f), -0.2f, 0.25f, 0.1f, 0.3f, 25, -1);
                        Add("neckR", Bone.Body, capsule, p.Mul(0.9f), 0.22f, 0.25f, 0.1f, 0.3f, -25, -1);
                        Add("neckM", Bone.Body, capsule, p, 0.02f, 0.3f, 0.11f, 0.34f, 0, 1);
                        Add("headL", Bone.Body, circle, p.Lerp(s, 0.2f), -0.32f, 0.5f, 0.15f, 0.13f, 0, 2);
                        Add("headR", Bone.Body, circle, p.Lerp(s, 0.2f), 0.34f, 0.5f, 0.15f, 0.13f, 0, 2);
                        Add("head", Bone.Head, circle, p.Lerp(s, 0.25f), 0, 0, 0.18f, 0.15f, 0, 5);
                        Add("eye", Bone.Head, SpriteFactory.Shaded(S.Circle, 0f), enemy ? eye : v.glow, 0.06f, 0.02f, 0.04f, 0.04f, 0, 7);
                        break;
                    case BodyShape.Kraken:
                        for (int i = 0; i < 6; i++)
                        {
                            float a = -70 + i * 28;
                            float x = Mathf.Sin(a * Mathf.Deg2Rad) * 0.36f;
                            Add("tentacle" + i, Bone.Body, capsule, i % 2 == 0 ? p : p.Mul(0.8f), x, -0.22f, 0.1f, 0.3f, a * 0.6f, i % 2 == 0 ? 1 : -1);
                        }
                        Add("head", Bone.Head, circle, p, 0, 0, 0.48f, 0.42f, 0, 3);
                        Add("spots", Bone.Head, circle, s.WithAlpha(0.8f), -0.15f, 0.12f, 0.1f, 0.1f, 0, 4);
                        Add("eye", Bone.Head, SpriteFactory.Shaded(S.Circle, 0f), new Color(1f, 0.85f, 0.2f), 0.12f, -0.02f, 0.09f, 0.11f, 0, 6);
                        Add("pupil", Bone.Head, SpriteFactory.Circle, Color.black, 0.14f, -0.02f, 0.03f, 0.08f, 0, 7);
                        break;
                }
            }

            if (v.horns) Add("horn", Bone.Head, tri, new Color(0.92f, 0.88f, 0.78f), -0.1f, 0.2f, 0.07f, 0.14f, 25, 9);
            if (v.crown || isGod)
            {
                Add("crown", Bone.Head, box, new Color(1f, 0.82f, 0.25f), 0, 0.2f, 0.26f, 0.07f, 0, 10);
                Add("crownTip", Bone.Head, tri, new Color(1f, 0.86f, 0.3f), -0.09f, 0.28f, 0.06f, 0.08f, 0, 10);
                Add("crownTipM", Bone.Head, tri, new Color(1f, 0.86f, 0.3f), 0f, 0.29f, 0.07f, 0.1f, 0, 10);
                Add("crownTip2", Bone.Head, tri, new Color(1f, 0.86f, 0.3f), 0.09f, 0.28f, 0.06f, 0.08f, 0, 10);
                Add("crownGem", Bone.Head, diamond, v.glow, 0, 0.2f, 0.06f, 0.07f, 0, 11);
            }

            AddWeapon(parts, v, s, box, tri, diamond, crescent, circle, glow);
            return parts;
        }

        static void AddWeapon(List<Part> parts, VisualSpec v, Color s, Sprite box, Sprite tri, Sprite diamond, Sprite crescent, Sprite circle, Sprite glow)
        {
            Color steel = new Color(0.86f, 0.9f, 0.96f);
            Color wood = new Color(0.55f, 0.36f, 0.2f);
            Color gold = new Color(1f, 0.82f, 0.3f);
            void W(string n, Sprite sp, Color c, float x, float y, float sx, float sy, float r = 0, int o = 14, bool add = false)
                => parts.Add(new Part { name = n, bone = Bone.Weapon, sprite = sp, color = c, pos = new Vector2(x, y), scale = new Vector2(sx, sy), rot = r, order = o, additive = add });

            switch (v.weapon)
            {
                case WeaponType.Sword:
                    W("blade", box, steel, 0.02f, 0.22f, 0.05f, 0.32f);
                    W("tip", tri, steel, 0.02f, 0.41f, 0.05f, 0.06f);
                    W("guard", box, gold, 0.02f, 0.06f, 0.14f, 0.035f);
                    W("hilt", box, wood, 0.02f, -0.02f, 0.035f, 0.08f);
                    break;
                case WeaponType.Bow:
                    W("bow", crescent, wood, 0.04f, 0.1f, 0.24f, 0.4f, 180);
                    W("string", box, new Color(1, 1, 1, 0.8f), -0.03f, 0.1f, 0.008f, 0.36f);
                    break;
                case WeaponType.Staff:
                    W("staff", box, wood, 0.02f, 0.16f, 0.035f, 0.48f);
                    W("orbGlow", glow, v.glow.WithAlpha(0.8f), 0.02f, 0.45f, 0.3f, 0.3f, 0, 15, true);
                    W("orb", circle, v.glow.Lerp(Color.white, 0.4f), 0.02f, 0.45f, 0.09f, 0.09f, 0, 16);
                    break;
                case WeaponType.Spear:
                    W("shaft", box, wood, 0.02f, 0.18f, 0.03f, 0.55f);
                    W("head", diamond, steel, 0.02f, 0.5f, 0.07f, 0.14f);
                    break;
                case WeaponType.Trident:
                    W("shaft", box, gold, 0.02f, 0.18f, 0.03f, 0.55f);
                    W("bar", box, gold, 0.02f, 0.44f, 0.14f, 0.03f);
                    W("p1", tri, gold, -0.04f, 0.51f, 0.035f, 0.09f);
                    W("p2", tri, gold, 0.02f, 0.53f, 0.04f, 0.11f);
                    W("p3", tri, gold, 0.08f, 0.51f, 0.035f, 0.09f);
                    break;
                case WeaponType.Scythe:
                    W("shaft", box, new Color(0.25f, 0.2f, 0.3f), 0.02f, 0.18f, 0.03f, 0.58f);
                    W("blade", crescent, steel.Lerp(v.glow, 0.3f), -0.1f, 0.44f, 0.26f, 0.22f, 200);
                    break;
                case WeaponType.Hammer:
                    W("shaft", box, wood, 0.02f, 0.14f, 0.04f, 0.42f);
                    W("head", box, steel.Mul(0.85f), 0.02f, 0.38f, 0.22f, 0.14f);
                    W("band", box, gold, 0.02f, 0.38f, 0.06f, 0.15f, 0, 15);
                    break;
                case WeaponType.Axe:
                    W("shaft", box, wood, 0.02f, 0.14f, 0.035f, 0.42f);
                    W("blade", crescent, steel, 0.1f, 0.34f, 0.2f, 0.22f, 20);
                    break;
                case WeaponType.Shield:
                    W("shield", circle, s, -0.05f, 0.08f, 0.24f, 0.24f);
                    W("boss", circle, new Color(1f, 0.85f, 0.4f), -0.05f, 0.08f, 0.08f, 0.08f, 0, 15);
                    break;
                case WeaponType.Bolt:
                    W("boltGlow", glow, v.glow.WithAlpha(0.9f), 0.04f, 0.26f, 0.55f, 0.7f, 0, 13, true);
                    W("bolt1", diamond, new Color(1f, 0.93f, 0.45f), 0.06f, 0.42f, 0.09f, 0.26f, -25, 15);
                    W("bolt2", diamond, new Color(1f, 0.93f, 0.45f), 0.0f, 0.27f, 0.08f, 0.22f, 30, 15);
                    W("bolt3", diamond, new Color(1f, 0.97f, 0.7f), 0.05f, 0.12f, 0.07f, 0.22f, -25, 15);
                    break;
                case WeaponType.Orb:
                    W("orbGlow", glow, v.glow.WithAlpha(0.9f), 0.05f, 0.2f, 0.4f, 0.4f, 0, 15, true);
                    W("orb", circle, v.glow.Lerp(Color.white, 0.3f), 0.05f, 0.2f, 0.12f, 0.12f, 0, 16);
                    break;
            }
        }
    }
}
