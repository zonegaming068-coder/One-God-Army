using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace OneGodArmy
{
    /// <summary>
    /// Armory chests: equipment only (weapons, helmets, armor, rings...). Bought with crystals; the Bronze one is free
    /// once a day for an ad. Each opens with the usual chest animation and shows its items.
    /// </summary>
    public static class GearChests
    {
        public class Kind
        {
            public string id, name, blurb;
            public int price, items;
            public float[] weights;
            public Rarity guarantee;      // at least one item of this rarity or better
            public Color wood, trim;
            ChestDefinition def;

            public ChestDefinition Def
            {
                get
                {
                    if (def != null) return def;
                    def = ScriptableObject.CreateInstance<ChestDefinition>();
                    def.id = ChestId.Basic;
                    def.displayName = name;
                    def.purchasable = false;
                    def.cardCount = 0;
                    def.goldMin = def.goldMax = 0;
                    def.color = wood;
                    def.accent = trim;
                    def.hideFlags = HideFlags.DontSave;
                    return def;
                }
            }
        }

        public static readonly Kind[] Kinds =
        {
            new Kind { id = "bronze", name = "Bronze Armory", blurb = "2 items", price = 120, items = 2, weights = Gear.CommonDrop, guarantee = Rarity.Rare,
                       wood = new Color(0.45f, 0.3f, 0.2f), trim = new Color(0.85f, 0.55f, 0.3f) },
            new Kind { id = "silver", name = "Silver Armory", blurb = "3 items, one Epic or better", price = 320, items = 3, weights = Gear.GoodDrop, guarantee = Rarity.Epic,
                       wood = new Color(0.3f, 0.36f, 0.48f), trim = new Color(0.85f, 0.9f, 1f) },
            new Kind { id = "gold", name = "Golden Armory", blurb = "4 items, one Mythic or better", price = 750, items = 4, weights = Gear.GreatDrop, guarantee = Rarity.Mythic,
                       wood = new Color(0.5f, 0.32f, 0.1f), trim = new Color(1f, 0.85f, 0.3f) },
        };

        public static bool FreeAvailable => Profile.Data.adGearChestDate != Profile.Today;

        /// <summary>Rolls the items (they go straight into the inventory) and returns the reward to show.</summary>
        public static ChestReward Open(Kind k)
        {
            var r = new ChestReward { chest = k.Def };
            for (int i = 0; i < k.items; i++)
            {
                bool last = i == k.items - 1;
                bool needGuarantee = last && !r.gear.Any(g => g.rarity >= k.guarantee);
                var w = k.weights;
                if (needGuarantee)
                {
                    w = (float[])k.weights.Clone();
                    for (int j = 0; j < (int)k.guarantee && j < w.Length; j++) w[j] = 0;
                    if (w.Sum() <= 0) w[Mathf.Min((int)k.guarantee, w.Length - 1)] = 1;
                }
                r.gear.Add(Gear.Drop(w));
            }
            Profile.Data.stats.chestsOpened++;
            Profile.Track(QuestType.OpenChests, 1);
            Profile.Save();
            return r;
        }

        public static bool Buy(Kind k, out ChestReward reward)
        {
            reward = null;
            if (!Profile.TrySpend(Currency.Crystals, k.price)) return false;
            reward = Open(k);
            return true;
        }

        public static ChestReward OpenFree()
        {
            Profile.Data.adGearChestDate = Profile.Today;
            return Open(Kinds[0]);
        }
    }
}
