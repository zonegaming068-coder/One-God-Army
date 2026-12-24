using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Random = UnityEngine.Random;

namespace OneGodArmy
{
    public enum GearSlot { Weapon = 0, Helmet = 1, Armor = 2, Amulet = 3, Ring = 4, Relic = 5 }

    public enum GearStat { GodDamage, GodHealth, ArmyHealth, ManaRegen, GodCrit, ArmyDamage, GodAttackSpeed, Gold }

    /// <summary>One piece of equipment the player owns (saved).</summary>
    [Serializable]
    public class GearItem
    {
        public int uid;
        public GearSlot slot;
        /// <summary>Which design of the slot (name, look).</summary>
        public int design;
        public Rarity rarity;
        public int level = 1;
    }

    /// <summary>
    /// God equipment: six slots (weapon, helmet, armor, amulet, ring, relic). Items drop from chests and boss fights,
    /// level up with gold and merge three of a kind into the next rarity. Equipped items add their stats to every battle.
    /// </summary>
    public static class Gear
    {
        public const int SlotCount = 6;

        public struct Design { public string name; public GearStat main; }

        /// <summary>Three designs per slot.</summary>
        public static readonly Design[][] Designs =
        {
            new[] { D("Storm Spear", GearStat.GodDamage), D("Titan Hammer", GearStat.GodDamage), D("Sun Bow", GearStat.GodDamage) },
            new[] { D("Bronze Helm", GearStat.GodHealth), D("Winged Helm", GearStat.GodHealth), D("Laurel Crown", GearStat.GodHealth) },
            new[] { D("Hoplite Plate", GearStat.ArmyHealth), D("Golden Cuirass", GearStat.ArmyHealth), D("Aegis Mail", GearStat.ArmyHealth) },
            new[] { D("Moon Amulet", GearStat.ManaRegen), D("Owl Pendant", GearStat.ManaRegen), D("Nectar Charm", GearStat.ManaRegen) },
            new[] { D("Ring of Fate", GearStat.GodCrit), D("Serpent Ring", GearStat.GodCrit), D("Comet Band", GearStat.GodCrit) },
            new[] { D("War Horn", GearStat.ArmyDamage), D("Olympian Banner", GearStat.ArmyDamage), D("Ember Chalice", GearStat.ArmyDamage) },
        };

        static Design D(string n, GearStat s) => new Design { name = n, main = s };

        static readonly float[] RarityMult = { 1f, 1.6f, 2.4f, 3.5f, 5f };

        static float Base(GearStat s) => s switch
        {
            GearStat.GodDamage => 4f, GearStat.GodHealth => 5f, GearStat.ArmyHealth => 4f, GearStat.ManaRegen => 4f,
            GearStat.GodCrit => 2f, GearStat.ArmyDamage => 4f, GearStat.GodAttackSpeed => 2.5f, GearStat.Gold => 4f, _ => 3f,
        };

        public static string StatName(GearStat s) => s switch
        {
            GearStat.GodDamage => "god damage", GearStat.GodHealth => "god health", GearStat.ArmyHealth => "army health",
            GearStat.ManaRegen => "mana regeneration", GearStat.GodCrit => "god crit chance", GearStat.ArmyDamage => "army damage",
            GearStat.GodAttackSpeed => "god attack speed", GearStat.Gold => "battle gold", _ => "",
        };

        public static string SlotName(GearSlot s) => s.ToString().ToUpperInvariant();
        public static Design DesignOf(GearItem g) => Designs[(int)g.slot][Mathf.Clamp(g.design, 0, 2)];
        public static string Name(GearItem g) => DesignOf(g).name;
        public static int MaxLevel(Rarity r) => 5 + 5 * (int)r;
        public static int UpgradeCost(GearItem g) => Mathf.RoundToInt(60 * (1 + (int)g.rarity) * g.level * (1f + g.level * 0.15f));

        /// <summary>Main stat value in percent.</summary>
        public static float MainValue(GearItem g) => Base(DesignOf(g).main) * RarityMult[(int)g.rarity] * (1f + (g.level - 1) * 0.08f);

        /// <summary>Epic and above carry a second stat: attack speed on weapons and rings, battle gold on the rest.</summary>
        public static bool HasSub(GearItem g) => g.rarity >= Rarity.Epic;
        public static GearStat SubStat(GearItem g) => g.slot == GearSlot.Weapon || g.slot == GearSlot.Ring ? GearStat.GodAttackSpeed : GearStat.Gold;
        public static float SubValue(GearItem g) => HasSub(g) ? Base(SubStat(g)) * RarityMult[(int)g.rarity] * 0.5f * (1f + (g.level - 1) * 0.05f) : 0f;

        public static string Line(GearStat s, float v) => $"+{v:0.#}% {StatName(s)}";

        // ------------------------------------------------------------ owned items

        static SaveData Data => Profile.Data;

        public static GearItem Equipped(GearSlot s)
        {
            EnsureSave();
            int uid = Data.gearEquipped[(int)s];
            return uid == 0 ? null : Data.gear.Find(g => g.uid == uid);
        }

        public static bool IsEquipped(GearItem g) => g != null && Equipped(g.slot) == g;

        public static void Equip(GearItem g)
        {
            EnsureSave();
            Data.gearEquipped[(int)g.slot] = g.uid;
            Profile.Save();
        }

        public static void Unequip(GearSlot s)
        {
            EnsureSave();
            Data.gearEquipped[(int)s] = 0;
            Profile.Save();
        }

        /// <summary>Total bonus of a stat from equipped items, as a fraction (0.12 = +12%).</summary>
        public static float Bonus(GearStat stat)
        {
            if (Data == null) return 0f;
            EnsureSave();
            float sum = 0f;
            for (int i = 0; i < SlotCount; i++)
            {
                var g = Equipped((GearSlot)i);
                if (g == null) continue;
                if (DesignOf(g).main == stat) sum += MainValue(g);
                if (HasSub(g) && SubStat(g) == stat) sum += SubValue(g);
            }
            return sum / 100f;
        }

        public static void EnsureSave()
        {
            if (Data.gear == null) Data.gear = new List<GearItem>();
            if (Data.gearEquipped == null || Data.gearEquipped.Length != SlotCount) Data.gearEquipped = new int[SlotCount];
        }

        public static GearItem Add(GearSlot slot, int design, Rarity rarity, int level = 1)
        {
            EnsureSave();
            var g = new GearItem { uid = ++Data.gearNextUid, slot = slot, design = design, rarity = rarity, level = level };
            Data.gear.Add(g);
            // an empty slot is filled at once, so a new player feels the item straight away
            if (Data.gearEquipped[(int)slot] == 0) Data.gearEquipped[(int)slot] = g.uid;
            Data.gearNew++;
            return g;
        }

        /// <summary>Random item of a rarity rolled from weights (Rare..Legendary).</summary>
        public static GearItem Drop(float[] weights)
        {
            float total = weights.Sum(), roll = Random.value * total;
            int r = 0;
            for (; r < weights.Length - 1; r++) { if (roll < weights[r]) break; roll -= weights[r]; }
            return Add((GearSlot)Random.Range(0, SlotCount), Random.Range(0, 3), (Rarity)r);
        }

        public static readonly float[] CommonDrop = { 60, 28, 10, 2, 0 };
        public static readonly float[] GoodDrop = { 35, 37, 20, 7, 1 };
        public static readonly float[] GreatDrop = { 0, 40, 42, 15, 3 };
        public static readonly float[] SuperbDrop = { 0, 0, 45, 42, 13 };

        // ------------------------------------------------------------ upgrade & merge

        public static bool Upgrade(GearItem g)
        {
            if (g.level >= MaxLevel(g.rarity)) { Profile.Notify("Max level - merge to raise its rarity"); return false; }
            if (!Profile.TrySpend(Currency.Gold, UpgradeCost(g))) return false;
            g.level++;
            Profile.Save();
            return true;
        }

        /// <summary>Items that can merge with this one: same slot and rarity, not equipped (this one may be).</summary>
        public static List<GearItem> MergePartners(GearItem g)
        {
            EnsureSave();
            return Data.gear.Where(x => x != g && x.slot == g.slot && x.rarity == g.rarity && !IsEquipped(x))
                .OrderBy(x => x.level).Take(2).ToList();
        }

        public static bool CanMerge(GearItem g) => g.rarity < Rarity.Legendary && MergePartners(g).Count >= 2;

        /// <summary>Three of a slot and rarity become one of the next rarity; it keeps this item's design and the best level.</summary>
        public static GearItem Merge(GearItem g)
        {
            if (!CanMerge(g)) return null;
            var partners = MergePartners(g);
            bool wasEquipped = IsEquipped(g);
            int level = Mathf.Min(MaxLevel(g.rarity + 1), Mathf.Max(g.level, partners.Max(p => p.level)));
            foreach (var p in partners) Data.gear.Remove(p);
            Data.gear.Remove(g);
            var n = new GearItem { uid = ++Data.gearNextUid, slot = g.slot, design = g.design, rarity = g.rarity + 1, level = level };
            Data.gear.Add(n);
            if (wasEquipped || Data.gearEquipped[(int)g.slot] == 0) Data.gearEquipped[(int)g.slot] = n.uid;
            Profile.Save();
            return n;
        }

        /// <summary>Score used to sort the bag and to suggest the best item.</summary>
        public static float Score(GearItem g) => MainValue(g) + SubValue(g);
    }
}
