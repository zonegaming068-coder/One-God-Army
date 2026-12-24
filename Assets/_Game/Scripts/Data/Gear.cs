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
        /// <summary>Boss unique: index + 1 into <see cref="Gear.Uniques"/> (0 = a normal item).</summary>
        public int unique;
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

        // ------------------------------------------------------------ sets

        /// <summary>Items of the same design number form a set; 2, 4 and 6 pieces worn give a bonus.</summary>
        public static readonly string[] SetNames = { "Hoplite", "Olympian", "Celestial" };
        static readonly (GearStat stat, float pct)[][] SetBonuses =
        {
            new[] { (GearStat.ArmyHealth, 8f), (GearStat.ArmyDamage, 10f), (GearStat.GodHealth, 15f) },
            new[] { (GearStat.GodDamage, 8f), (GearStat.GodAttackSpeed, 6f), (GearStat.GodDamage, 15f) },
            new[] { (GearStat.ManaRegen, 10f), (GearStat.Gold, 10f), (GearStat.ManaRegen, 20f) },
        };
        public static readonly int[] SetSteps = { 2, 4, 6 };

        public static string SetName(GearItem g) => g.unique > 0 ? null : SetNames[Mathf.Clamp(g.design, 0, 2)];

        /// <summary>How many pieces of a set are worn.</summary>
        public static int SetWorn(int set)
        {
            int n = 0;
            for (int i = 0; i < SlotCount; i++) { var g = Equipped((GearSlot)i); if (g != null && g.unique == 0 && g.design == set) n++; }
            return n;
        }

        public static string SetText(int set, int step) => Line(SetBonuses[set][step].stat, SetBonuses[set][step].pct);

        static float SetBonus(GearStat stat)
        {
            float sum = 0f;
            for (int s = 0; s < SetNames.Length; s++)
            {
                int worn = SetWorn(s);
                for (int k = 0; k < SetSteps.Length; k++)
                    if (worn >= SetSteps[k] && SetBonuses[s][k].stat == stat) sum += SetBonuses[s][k].pct;
            }
            return sum;
        }

        // ------------------------------------------------------------ boss uniques

        public struct Unique { public string name, boss, power; public GearSlot slot; public int look; public BlessingEffect effect; public float value; }

        /// <summary>One unique item per world boss (world index order): Legendary, with a permanent battle power.</summary>
        public static readonly Unique[] Uniques =
        {
            U("Minotaur Horn", "Minotaur King", GearSlot.Relic, 0, BlessingEffect.Thorns, 12f, "Heroes reflect 12% of melee damage"),
            U("Collar of Cerberus", "Cerberus", GearSlot.Amulet, 2, BlessingEffect.Lifesteal, 4f, "Heroes heal for 4% of the damage they deal"),
            U("Kraken Pearl Ring", "Kraken", GearSlot.Ring, 0, BlessingEffect.PeriodicShield, 5f, "Every 10 s heroes gain a shield of 5% max health"),
            U("Titan's Maul", "Fallen Titan", GearSlot.Weapon, 1, BlessingEffect.CritDamage, 30f, "+30% critical damage"),
            U("Sphinx Crown", "Sphinx Pharaoh", GearSlot.Helmet, 2, BlessingEffect.ExecuteThreshold, 5f, "Normal enemies below 5% health are executed"),
            U("Jotun Frostplate", "Frost Jotun", GearSlot.Armor, 2, BlessingEffect.FrozenTime, 0.8f, "Every 20 s all enemies freeze for 0.8 s"),
            U("Hourglass of Kronos", "Kronos", GearSlot.Relic, 2, BlessingEffect.UltChargePct, 20f, "Ultimate charges 20% faster"),
            U("Heart of Chaos", "Chaos Primordial", GearSlot.Amulet, 1, BlessingEffect.GodRevive, 30f, "Your god revives once per battle with 30% health"),
        };

        static Unique U(string n, string boss, GearSlot s, int look, BlessingEffect e, float v, string power) => new Unique { name = n, boss = boss, slot = s, look = look, effect = e, value = v, power = power };

        public static bool IsUnique(GearItem g) => g != null && g.unique > 0 && g.unique <= Uniques.Length;
        public static Unique UniqueOf(GearItem g) => Uniques[g.unique - 1];
        public static bool OwnsUnique(int world) => Data.gear != null && Data.gear.Any(g => g.unique == world + 1);

        /// <summary>The unique of a world's boss, if the player does not have it yet.</summary>
        public static GearItem GrantUnique(int world)
        {
            if (world < 0 || world >= Uniques.Length || OwnsUnique(world)) return null;
            var u = Uniques[world];
            var g = Add(u.slot, u.look, Rarity.Legendary);
            g.unique = world + 1;
            return g;
        }

        /// <summary>Unique powers of the equipped items, added to a battle as permanent effects.</summary>
        public static void ApplyUniques(BlessingState b)
        {
            if (Data == null) return;
            for (int i = 0; i < SlotCount; i++)
            {
                var g = Equipped((GearSlot)i);
                if (IsUnique(g)) b.AddInnate(UniqueOf(g).effect, UniqueOf(g).value);
            }
        }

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
        public static string Name(GearItem g) => IsUnique(g) ? UniqueOf(g).name : DesignOf(g).name;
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
            return (sum + SetBonus(stat)) / 100f;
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
            return Data.gear.Where(x => x != g && x.slot == g.slot && x.rarity == g.rarity && !IsEquipped(x) && x.unique == 0)
                .OrderBy(x => x.level).Take(2).ToList();
        }

        public static bool CanMerge(GearItem g) => g.unique == 0 && g.rarity < Rarity.Legendary && MergePartners(g).Count >= 2;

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
        public static float Score(GearItem g) => MainValue(g) + SubValue(g) + (IsUnique(g) ? 100f : 0f);
    }
}
