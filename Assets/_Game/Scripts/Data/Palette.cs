using UnityEngine;

namespace OneGodArmy
{
    public static class Palette
    {
        public static readonly Color Rare = Hex("3B82F6");
        public static readonly Color SuperRare = Hex("22D3EE");
        public static readonly Color Epic = Hex("A855F7");
        public static readonly Color Mythic = Hex("EF4444");
        public static readonly Color Legendary = Hex("FBBF24");

        public static readonly Color Gold = Hex("FFD54A");
        public static readonly Color GoldDark = Hex("B8860B");
        public static readonly Color Crystal = Hex("6EE7FF");
        public static readonly Color Shard = Hex("F472B6");
        public static readonly Color Essence = Hex("A3E635");
        public static readonly Color Trophy = Hex("FDBA74");

        public static readonly Color PanelDark = Hex("141A33");
        public static readonly Color PanelMid = Hex("1F2A52");
        public static readonly Color PanelLight = Hex("2E3D73");
        public static readonly Color Ink = Hex("0B0F22");
        public static readonly Color TextLight = Hex("F8F4E3");
        public static readonly Color TextDim = Hex("A9B4D6");
        public static readonly Color Positive = Hex("4ADE80");
        public static readonly Color Negative = Hex("F87171");
        public static readonly Color ButtonGreen = Hex("22C55E");
        public static readonly Color ButtonBlue = Hex("3B82F6");
        public static readonly Color ButtonOrange = Hex("F59E0B");
        public static readonly Color ButtonRed = Hex("EF4444");
        public static readonly Color ButtonPurple = Hex("8B5CF6");
        public static readonly Color ButtonGray = Hex("64748B");

        public static Color Of(Rarity r) => r switch
        {
            Rarity.Rare => Rare,
            Rarity.SuperRare => SuperRare,
            Rarity.Epic => Epic,
            Rarity.Mythic => Mythic,
            _ => Legendary,
        };

        public static string Name(Rarity r) => r switch
        {
            Rarity.Rare => "RARE",
            Rarity.SuperRare => "SUPER RARE",
            Rarity.Epic => "EPIC",
            Rarity.Mythic => "MYTHIC",
            _ => "LEGENDARY",
        };

        public static Color Of(Currency c) => c switch
        {
            Currency.Gold => Gold,
            Currency.Crystals => Crystal,
            Currency.DivineShards => Shard,
            Currency.Essence => Essence,
            _ => Trophy,
        };

        public static string Glyph(Currency c) => c switch
        {
            Currency.Gold => "Gold",
            Currency.Crystals => "Crystals",
            Currency.DivineShards => "Shards",
            Currency.Essence => "Essence",
            _ => "Trophies",
        };

        public static string RoleName(CombatRole r) => r switch
        {
            CombatRole.MeleeDPS => "Melee DPS",
            CombatRole.RangedDPS => "Ranged DPS",
            _ => r.ToString(),
        };

        public static Color Hex(string hex)
        {
            ColorUtility.TryParseHtmlString("#" + hex, out var c);
            return c;
        }

        public static Color WithAlpha(this Color c, float a) { c.a = a; return c; }
        public static Color Mul(this Color c, float m) => new Color(c.r * m, c.g * m, c.b * m, c.a);
        public static Color Lerp(this Color a, Color b, float t) => Color.Lerp(a, b, t);
    }
}
