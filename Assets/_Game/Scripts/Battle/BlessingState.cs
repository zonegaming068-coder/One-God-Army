using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace OneGodArmy
{
    /// <summary>Active roguelike blessings for one battle and the modifiers they produce.</summary>
    public class BlessingState
    {
        readonly Dictionary<BlessingDefinition, int> stacks = new Dictionary<BlessingDefinition, int>();
        public IEnumerable<KeyValuePair<BlessingDefinition, int>> All => stacks;
        public int Count => stacks.Values.Sum();

        public int Stacks(BlessingDefinition b) => stacks.TryGetValue(b, out var n) ? n : 0;

        public float Sum(BlessingEffect e)
        {
            float v = 0;
            foreach (var kv in stacks) if (kv.Key.effect == e) v += kv.Key.value * kv.Value;
            return v;
        }

        public bool Has(BlessingEffect e) => stacks.Keys.Any(b => b.effect == e);

        public void Add(BlessingDefinition b)
        {
            stacks.TryGetValue(b, out var n);
            stacks[b] = n + 1;
        }

        /// <summary>Rolls three distinct offers, weighted by rarity, respecting stack limits and god restrictions.</summary>
        public List<BlessingDefinition> RollOffers(IList<BlessingDefinition> pool, GodId god, int count, bool luckyBoost)
        {
            var valid = pool.Where(b => (!b.hasGodRestriction || b.exclusiveGod == god) && Stacks(b) < b.maxStacks).ToList();
            // Only offer element-specific damage when it matters.
            valid.RemoveAll(b => b.effect == BlessingEffect.ElementDamagePct && god != GodId.Zeus);
            valid.RemoveAll(b => b.effect == BlessingEffect.ChainJumps && god != GodId.Zeus);
            var result = new List<BlessingDefinition>();
            for (int i = 0; i < count && valid.Count > 0; i++)
            {
                float total = 0;
                foreach (var b in valid) total += Weight(b, luckyBoost);
                float r = Random.value * total;
                BlessingDefinition pick = valid[valid.Count - 1];
                foreach (var b in valid)
                {
                    r -= Weight(b, luckyBoost);
                    if (r <= 0) { pick = b; break; }
                }
                result.Add(pick);
                valid.Remove(pick);
            }
            return result;
        }

        static float Weight(BlessingDefinition b, bool lucky)
        {
            float w = b.rarity switch { Rarity.Rare => 10f, Rarity.SuperRare => 7f, Rarity.Epic => 4.5f, Rarity.Mythic => 2f, _ => 0.8f };
            if (lucky && b.rarity >= Rarity.Epic) w *= 2f;
            if (b.hasGodRestriction) w *= 1.6f;
            return w;
        }
    }
}
