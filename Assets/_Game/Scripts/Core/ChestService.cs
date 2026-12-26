using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace OneGodArmy
{
    public class CardReward
    {
        public HeroDefinition hero;
        public int count;
        public bool isNew;
    }

    public class ChestReward
    {
        public ChestDefinition chest;
        public int gold, crystals, shards;
        public List<CardReward> cards = new List<CardReward>();
        public List<GearItem> gear = new List<GearItem>();
        public Rarity BestRarity => (Rarity)Mathf.Max(cards.Count == 0 ? 0 : (int)cards.Max(c => c.hero.rarity), gear.Count == 0 ? 0 : (int)gear.Max(g => g.rarity));
    }

    /// <summary>Rolls chest contents using each chest's configurable probabilities and the global guarantee rules.</summary>
    public static class ChestService
    {
        public static bool Buy(ChestDefinition chest, GodId god, out ChestReward reward)
        {
            reward = null;
            if (!Profile.TrySpend(Currency.Crystals, chest.costCrystals)) return false;
            reward = Open(chest, god, true);
            return true;
        }

        public static ChestReward Open(ChestDefinition chest, GodId god, bool purchased)
        {
            var cfg = Profile.Cfg;
            var data = Profile.Data;
            var reward = new ChestReward { chest = chest };
            reward.gold = Random.Range(chest.goldMin, chest.goldMax + 1);
            reward.shards = chest.shardsMax > 0 ? Random.Range(chest.shardsMin, chest.shardsMax + 1) : 0;
            reward.crystals = chest.crystalsMax > 0 ? Random.Range(chest.crystalsMin, chest.crystalsMax + 1) : 0;

            var godDef = Profile.DB.God(god);
            if (godDef == null || !godDef.playable) godDef = Profile.DB.God(GodId.Zeus);
            var pool = godDef.heroes;

            // Roll a rarity for each card.
            var rarities = new List<Rarity>();
            for (int i = 0; i < chest.cardCount; i++) rarities.Add(RollRarity(chest.rarityWeights));

            // Guarantee rule.
            if (chest.hasGuarantee)
            {
                int have = rarities.Count(r => r >= chest.guaranteedMinimum);
                for (int i = 0; have < chest.guaranteedCount && i < rarities.Count; i++)
                {
                    if (rarities[i] < chest.guaranteedMinimum) { rarities[i] = chest.guaranteedMinimum; have++; }
                }
            }

            // Pity rule for purchased chests.
            if (purchased)
            {
                if (rarities.Contains(Rarity.Legendary)) data.chestsSinceLegendary = 0;
                else if (++data.chestsSinceLegendary >= cfg.legendaryPity && rarities.Count > 0)
                {
                    rarities[0] = Rarity.Legendary;
                    data.chestsSinceLegendary = 0;
                }
            }

            // Group cards into a limited number of distinct heroes, preferring locked heroes (duplicate protection).
            var byRarity = rarities.GroupBy(r => r).OrderByDescending(g => g.Key);
            int distinctBudget = Mathf.Max(1, cfg.maxDistinctCardsPerChest);
            var map = new Dictionary<HeroDefinition, CardReward>();
            foreach (var group in byRarity)
            {
                int count = group.Count();
                var candidates = pool.Where(h => h.rarity == group.Key).ToList();
                if (candidates.Count == 0) continue;
                int stacks = Mathf.Clamp(Mathf.CeilToInt(count / 4f), 1, Mathf.Min(candidates.Count, Mathf.Max(1, distinctBudget)));
                distinctBudget -= stacks;
                var picks = new List<HeroDefinition>();
                for (int s = 0; s < stacks; s++)
                {
                    var locked = candidates.Where(h => !Profile.IsUnlocked(h) && !picks.Contains(h)).ToList();
                    var any = candidates.Where(h => !picks.Contains(h)).ToList();
                    HeroDefinition pick = locked.Count > 0 && Random.value < cfg.newHeroBias + (group.Key >= Rarity.Epic ? 0.25f : 0f)
                        ? locked[Random.Range(0, locked.Count)]
                        : any[Random.Range(0, any.Count)];
                    picks.Add(pick);
                }
                for (int i = 0; i < count; i++)
                {
                    var h = picks[i % picks.Count];
                    if (!map.TryGetValue(h, out var cr)) map[h] = cr = new CardReward { hero = h, isNew = !Profile.IsUnlocked(h) };
                    cr.count++;
                }
            }
            reward.cards = map.Values.OrderBy(c => c.hero.rarity).ToList();
            RollGear(chest.id, reward);
            Apply(reward);
            return reward;
        }

        /// <summary>Equipment inside a chest: better chests give more and rarer items.</summary>
        static void RollGear(ChestId id, ChestReward r)
        {
            switch (id)
            {
                case ChestId.Basic: if (Random.value < 0.4f) r.gear.Add(Gear.Drop(Gear.CommonDrop)); break;
                case ChestId.Battle: if (Random.value < 0.6f) r.gear.Add(Gear.Drop(Gear.CommonDrop)); break;
                case ChestId.Royal: case ChestId.Achievement: r.gear.Add(Gear.Drop(Gear.GoodDrop)); break;
                case ChestId.Epic: r.gear.Add(Gear.Drop(Gear.GreatDrop)); break;
                case ChestId.Mythic: r.gear.Add(Gear.Drop(Gear.GreatDrop)); r.gear.Add(Gear.Drop(Gear.GoodDrop)); break;
                default: r.gear.Add(Gear.Drop(Gear.SuperbDrop)); r.gear.Add(Gear.Drop(Gear.GreatDrop)); break;
            }
        }

        static Rarity RollRarity(float[] w)
        {
            float total = 0;
            for (int i = 0; i < w.Length; i++) total += w[i];
            float roll = Random.value * total;
            for (int i = 0; i < w.Length; i++)
            {
                if (roll < w[i]) return (Rarity)i;
                roll -= w[i];
            }
            return Rarity.Rare;
        }

        static void Apply(ChestReward r)
        {
            Profile.Add(Currency.Gold, r.gold);
            Profile.Add(Currency.Crystals, r.crystals);
            Profile.Add(Currency.DivineShards, r.shards);
            foreach (var c in r.cards) Profile.AddHeroCards(c.hero.id, c.count);
            Profile.Data.stats.chestsOpened++;
            Profile.Track(QuestType.OpenChests, 1);
            Profile.Save();
        }

        public static string ProbabilityText(ChestDefinition c)
        {
            float total = c.rarityWeights.Sum();
            var parts = new List<string>();
            for (int i = 0; i < c.rarityWeights.Length; i++)
            {
                if (c.rarityWeights[i] <= 0) continue;
                var col = ColorUtility.ToHtmlStringRGB(Palette.Of((Rarity)i));
                parts.Add($"<color=#{col}>{Palette.Name((Rarity)i)} {c.rarityWeights[i] / total * 100f:0.#}%</color>");
            }
            string s = string.Join("   ", parts);
            if (c.hasGuarantee) s += $"\nGuaranteed: {c.guaranteedCount}x {Palette.Name(c.guaranteedMinimum)} or better";
            return s;
        }
    }
}
