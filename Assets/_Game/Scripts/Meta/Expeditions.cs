using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Random = UnityEngine.Random;

namespace OneGodArmy
{
    /// <summary>A running expedition (saved): three heroes away on a mission until endTicks.</summary>
    [Serializable]
    public class ExpeditionData
    {
        public int mission;
        public List<string> heroes = new List<string>();
        public long endTicks;
        public float power = 1f;
    }

    /// <summary>
    /// Expeditions: send your best three free heroes on a 1, 4 or 8 hour mission; they come back with gold, Hero Essence,
    /// Crystals and equipment. Stronger heroes bring more. Heroes away still fight in battles: this is extra loot, not a cost.
    /// </summary>
    public static class Expeditions
    {
        public struct Mission { public string name, place; public float hours; public int gold, essence, crystals; public float[] gear; public float gearChance; }

        public static readonly Mission[] Missions =
        {
            new Mission { name = "Scout the Labyrinth", place = "Crete", hours = 1, gold = 160, essence = 6, crystals = 0, gear = Gear.CommonDrop, gearChance = 0.15f },
            new Mission { name = "Guard the Oracle", place = "Delphi", hours = 4, gold = 520, essence = 22, crystals = 3, gear = Gear.CommonDrop, gearChance = 0.6f },
            new Mission { name = "Raid the Titan Forge", place = "Mount Etna", hours = 8, gold = 950, essence = 45, crystals = 8, gear = Gear.GoodDrop, gearChance = 1f },
        };

        static SaveData Data => Profile.Data;

        public static ExpeditionData Running(int mission)
        {
            if (Data.expeditions == null) Data.expeditions = new List<ExpeditionData>();
            return Data.expeditions.Find(e => e.mission == mission);
        }

        public static TimeSpan Left(ExpeditionData e) => new DateTime(e.endTicks, DateTimeKind.Utc) - DateTime.UtcNow;
        public static bool Done(ExpeditionData e) => e != null && Left(e) <= TimeSpan.Zero;
        public static int ReadyCount => Data.expeditions == null ? 0 : Data.expeditions.Count(Done);
        public static int IdleCount => Missions.Length - (Data.expeditions?.Count ?? 0);

        static float HeroPower(HeroDefinition h)
        {
            var hp = Profile.Hero(h.id);
            return 1f + (int)h.rarity * 0.35f + (hp != null ? (hp.level - 1) * 0.06f : 0f);
        }

        /// <summary>The strongest three owned heroes not away on another expedition.</summary>
        public static List<HeroDefinition> BestFree()
        {
            var busy = new HashSet<string>((Data.expeditions ?? new List<ExpeditionData>()).SelectMany(e => e.heroes));
            return GameDatabase.Instance.AllHeroes.Where(h => Profile.IsUnlocked(h) && !busy.Contains(h.id))
                .OrderByDescending(HeroPower).Take(3).ToList();
        }

        public static float TeamPower(IEnumerable<HeroDefinition> team) { var l = team.ToList(); return l.Count == 0 ? 0f : l.Sum(HeroPower) / 3f; }

        public static bool Send(int mission)
        {
            if (Running(mission) != null) return false;
            var team = BestFree();
            if (team.Count == 0) { Profile.Notify("Unlock heroes first"); return false; }
            Data.expeditions.Add(new ExpeditionData
            {
                mission = mission,
                heroes = team.Select(h => h.id).ToList(),
                endTicks = DateTime.UtcNow.AddHours(Missions[mission].hours).Ticks,
                power = TeamPower(team),
            });
            Profile.Save();
            return true;
        }

        public struct Loot { public int gold, essence, crystals; public GearItem gear; }

        public static Loot Preview(int mission, float power)
        {
            var m = Missions[mission];
            return new Loot { gold = Mathf.RoundToInt(m.gold * power), essence = Mathf.RoundToInt(m.essence * power), crystals = Mathf.RoundToInt(m.crystals * Mathf.Sqrt(power)) };
        }

        public static Loot Claim(int mission)
        {
            var e = Running(mission);
            if (!Done(e)) return default;
            var loot = Preview(mission, e.power);
            Profile.Add(Currency.Gold, loot.gold);
            Profile.Add(Currency.Essence, loot.essence);
            Profile.Add(Currency.Crystals, loot.crystals);
            if (Random.value < Missions[mission].gearChance) loot.gear = Gear.Drop(Missions[mission].gear);
            Data.expeditions.Remove(e);
            Profile.Save();
            return loot;
        }

        public static string Format(TimeSpan t) => t.TotalHours >= 1 ? $"{(int)t.TotalHours}h {t.Minutes:00}m" : $"{t.Minutes}m {t.Seconds:00}s";
    }
}
