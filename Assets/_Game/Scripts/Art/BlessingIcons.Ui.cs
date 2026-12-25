using System.Collections.Generic;
using UnityEngine;

namespace OneGodArmy
{
    /// <summary>Menu and reward icons (nav bar, home side buttons, result rewards), painted in the blessing icon style.</summary>
    public static partial class BlessingIcons
    {
        public enum UiIcon { Chest, Swords, Battle, Crown, Trophy, Xp, GodXp, LevelUp, Scroll, Temple, Calendar, Skull, Boot, Gift, Star, Cog, Lock }

        public static Sprite Ui(UiIcon id)
        {
            string key = "ui_" + id;
            if (cache.TryGetValue(key, out var s) && s != null) return s;
            s = Paint(UiDesign(id), key);
            cache[key] = s;
            return s;
        }

        static readonly Color Marble = H("FFFFFF"), MarbleDark = H("B9C6DA");
        static readonly Color Paper = H("FFF3D1"), PaperDark = H("D9B977");

        static Sdf ChestBody => p => Box(p, V(0, -0.32f), V(0.82f, 0.42f), 0.08f);
        static Sdf ChestLid => p => Mathf.Max(Box(p, V(0, 0.3f), V(0.82f, 0.32f), 0.3f), -p.y + 0.02f);
        static Sdf ChestBands => Union(p => Box(p, V(-0.52f, -0.05f), V(0.09f, 0.68f), 0.02f), p => Box(p, V(0.52f, -0.05f), V(0.09f, 0.68f), 0.02f));
        static Sdf ChestLock => Minus(p => Box(p, V(0, 0.02f), V(0.17f, 0.2f), 0.06f), p => Mathf.Min(Circle(p, V(0, 0.06f), 0.05f), Box(p, V(0, -0.05f), V(0.025f, 0.08f))));

        static Sdf TrophyCup => p => Mathf.Max(Circle(p, V(0, 0.42f), 0.62f), p.y - 0.62f);
        static Sdf TrophyHandles => p => Mathf.Max(Mathf.Min(Mathf.Abs(Circle(p, V(-0.58f, 0.32f), 0.26f)), Mathf.Abs(Circle(p, V(0.58f, 0.32f), 0.26f))) - 0.07f, -p.y + 0.12f - 0.25f);
        static Sdf TrophyBase => Union(p => Box(p, V(0, -0.32f), V(0.1f, 0.22f), 0.03f), p => Box(p, V(0, -0.68f), V(0.48f, 0.14f), 0.06f));

        static Sdf ScrollPaper => p => Box(p, V(0, 0), V(0.58f, 0.68f), 0.04f);
        static Sdf ScrollRolls => Union(p => Box(p, V(0, 0.72f), V(0.72f, 0.12f), 0.12f), p => Box(p, V(0, -0.72f), V(0.72f, 0.12f), 0.12f));
        static Sdf ScrollLines => Union(p => Box(p, V(0, 0.3f), V(0.36f, 0.035f)), p => Box(p, V(0, 0.08f), V(0.36f, 0.035f)), p => Box(p, V(-0.08f, -0.14f), V(0.28f, 0.035f)), p => Box(p, V(0.05f, -0.36f), V(0.3f, 0.035f)));

        static Sdf TempleRoof => p => Poly(p, new[] { V(-0.92f, 0.38f), V(0, 0.88f), V(0.92f, 0.38f) });
        static Sdf TempleColumns => p => { float d = 9f; for (int i = -1; i <= 2; i++) d = Mathf.Min(d, Box(p, V(-0.66f + (i + 1) * 0.44f, -0.12f), V(0.1f, 0.44f), 0.02f)); return d; };
        static Sdf TempleBase => Union(p => Box(p, V(0, -0.66f), V(0.9f, 0.1f), 0.03f), p => Box(p, V(0, -0.84f), V(0.98f, 0.09f), 0.03f), p => Box(p, V(0, 0.33f), V(0.88f, 0.07f), 0.02f));

        static Sdf CalendarPage => p => Box(p, V(0, -0.12f), V(0.78f, 0.68f), 0.12f);
        static Sdf CalendarTop => p => Mathf.Max(Box(p, V(0, -0.12f), V(0.78f, 0.68f), 0.12f), -(p.y - 0.25f));
        static Sdf CalendarRings => Union(p => Box(p, V(-0.38f, 0.62f), V(0.07f, 0.2f), 0.06f), p => Box(p, V(0.38f, 0.62f), V(0.07f, 0.2f), 0.06f));

        static Sdf GiftBox => p => Box(p, V(0, -0.3f), V(0.7f, 0.5f), 0.06f);
        static Sdf GiftLid => p => Box(p, V(0, 0.28f), V(0.82f, 0.15f), 0.05f);
        static Sdf GiftRibbon => Union(p => Box(p, V(0, -0.15f), V(0.12f, 0.68f)), p => Mathf.Abs(Circle(p, V(-0.25f, 0.6f), 0.2f)) - 0.07f, p => Mathf.Abs(Circle(p, V(0.25f, 0.6f), 0.2f)) - 0.07f);

        static Sdf LockBody => p => Box(p, V(0, -0.3f), V(0.66f, 0.52f), 0.14f);
        static Sdf LockShackle => p => Mathf.Max(Mathf.Abs(Circle(p, V(0, 0.28f), 0.42f)) - 0.11f, -(p.y - 0.12f));
        static Sdf LockShackleLegs => Union(p => Box(p, V(-0.42f, 0.18f), V(0.11f, 0.14f)), p => Box(p, V(0.42f, 0.18f), V(0.11f, 0.14f)));
        static Sdf LockHole => Union(p => Circle(p, V(0, -0.2f), 0.13f), p => Box(p, V(0, -0.38f), V(0.05f, 0.16f), 0.03f));

        static List<Layer> UiDesign(UiIcon id)
        {
            switch (id)
            {
                case UiIcon.Lock:
                    return Icon(L(Union(LockShackle, LockShackleLegs), Steel, SteelDark), L(LockBody, Gold, GoldDark), L(LockHole, H("5A3410"), H("2A1606")));
                case UiIcon.Chest:
                    return Icon(L(ChestBody, Wood, WoodDark), L(ChestLid, H("E0A465"), Wood), L(ChestBands, Gold, GoldDark), L(ChestLock, Gold, GoldDark));
                case UiIcon.Swords:
                    return Icon(L(Xf(SwordShape, V(0, -0.02f), 0.92f, -40f), Steel, SteelDark), L(Xf(SwordShape, V(0, -0.02f), 0.92f, 40f), Steel, SteelDark));
                case UiIcon.Battle:
                    return Icon(L(Xf(BoltShape, V(0, 0), 1f), Gold, GoldDark));
                case UiIcon.Crown:
                    return Icon(L(Xf(CrownShape, V(0, 0.02f), 1f), Gold, GoldDark),
                        L(p => Box(p, V(0, -0.45f), V(0.8f, 0.1f), 0.04f), GoldDark, H("B06A0A")),
                        Small(L(p => Circle(p, Vector2.zero, 0.5f), Ruby, RubyDark), V(0, -0.06f), 0.32f),
                        Small(L(p => Circle(p, Vector2.zero, 0.5f), Gem, GemDark), V(-0.5f, -0.12f), 0.22f),
                        Small(L(p => Circle(p, Vector2.zero, 0.5f), Gem, GemDark), V(0.5f, -0.12f), 0.22f));
                case UiIcon.Trophy:
                    return Icon(L(TrophyHandles, Gold, GoldDark), L(TrophyBase, Gold, GoldDark), L(TrophyCup, Gold, GoldDark),
                        Small(L(StarShape(5, 0.9f, 0.4f), Marble, MarbleDark, false), V(0, 0.3f), 0.3f));
                case UiIcon.Xp:
                    return Icon(L(StarShape(5, 0.95f, 0.45f), Sky, SkyDark), Small(L(StarShape(5, 0.9f, 0.42f), Ice, Ice, false), V(0, 0.02f), 0.4f));
                case UiIcon.GodXp:
                    return Icon(L(StarShape(12, 0.9f, 0.68f), Leaf, LeafDark), Small(L(BoltShape, Gold, GoldDark), V(0, 0), 0.62f));
                case UiIcon.LevelUp:
                    return Icon(L(Xf(ShieldShape, V(0, 0), 0.95f), Mana, ManaDark), Small(L(ArrowUpShape, Gold, GoldDark), V(0, 0), 0.6f));
                case UiIcon.Scroll:
                    return Icon(L(ScrollPaper, Paper, PaperDark), L(ScrollRolls, Wood, WoodDark), L(ScrollLines, PaperDark, PaperDark, false),
                        Small(L(p => Circle(p, Vector2.zero, 0.5f), Red, RedDark), V(0.42f, -0.42f), 0.36f));
                case UiIcon.Temple:
                    return Icon(L(TempleRoof, Marble, MarbleDark), L(TempleColumns, Marble, MarbleDark), L(TempleBase, Marble, MarbleDark),
                        Small(L(p => Circle(p, Vector2.zero, 0.5f), Gold, GoldDark), V(0, 0.6f), 0.28f));
                case UiIcon.Calendar:
                    return Icon(L(CalendarPage, Paper, PaperDark), L(CalendarTop, Red, RedDark, false), L(CalendarRings, Steel, SteelDark),
                        Small(L(StarShape(5, 0.9f, 0.42f), Gold, GoldDark), V(0, -0.22f), 0.5f));
                case UiIcon.Skull:
                    return Icon(L(Xf(SkullShape, V(0, 0.02f), 1.05f), Bone, BoneDark), Small(L(CrownShape, Gold, GoldDark), V(0, 0.78f), 0.32f));
                case UiIcon.Boot:
                    return Icon(L(Xf(BootShape, V(-0.05f, 0), 0.95f), Wood, WoodDark), Small(L(WingShape, Marble, MarbleDark), V(-0.55f, 0.35f), 0.45f));
                case UiIcon.Gift:
                    return Icon(L(GiftBox, Red, RedDark), L(GiftLid, Ruby, RedDark), L(GiftRibbon, Gold, GoldDark));
                case UiIcon.Cog:
                    return Icon(L(Minus(p =>
                    {
                        float d = Circle(p, Vector2.zero, 0.62f);
                        for (int k = 0; k < 8; k++) d = Mathf.Min(d, Box(Rot(p, k * 45f), V(0, 0.74f), V(0.15f, 0.16f), 0.05f));
                        return d;
                    }, p => Circle(p, Vector2.zero, 0.26f)), Steel, SteelDark));
                case UiIcon.Star:
                    return Icon(L(Xf(StarShape(5, 0.98f, 0.5f), V(0, -0.04f), 1f), H("FFF0A0"), GoldDark), Small(L(StarShape(5, 0.9f, 0.45f), H("FFFBE0"), Gold, false), V(-0.12f, 0.12f), 0.32f));
                default: return Icon(L(StarShape(5, 0.9f, 0.4f), Gold, GoldDark));
            }
        }
    }
}
