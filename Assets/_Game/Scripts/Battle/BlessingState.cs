using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace OneGodArmy
{
    /// <summary>Active roguelike blessings for one battle and the modifiers they produce.</summary>
    public class BlessingState
    {
        readonly Dictionary<BlessingDefinition, int> stacks = new Dictionary<BlessingDefinition, int>();
        // summed values per effect: read many times per hit, changed only when a blessing is picked
        readonly float[] sums = new float[System.Enum.GetValues(typeof(BlessingEffect)).Length];
        public IEnumerable<KeyValuePair<BlessingDefinition, int>> All => stacks;
        public int Count { get; private set; }

        public int Stacks(BlessingDefinition b) => stacks.TryGetValue(b, out var n) ? n : 0;
        public bool Maxed(BlessingDefinition b) => Stacks(b) >= b.maxStacks;

        /// <summary>Total bonus of an effect. Ranks always add up, they never multiply each other.</summary>
        public float Sum(BlessingEffect e) => sums[(int)e];

        public bool Has(BlessingEffect e) => sums[(int)e] > 0f;

        /// <summary>A permanent effect from outside the blessing picks (unique equipment): counts in Sum, not in Count or ranks.</summary>
        public void AddInnate(BlessingEffect e, float v) => sums[(int)e] += v;

        /// <summary>Adds one rank. Returns false (and changes nothing) at the maximum rank.</summary>
        public bool Add(BlessingDefinition b)
        {
            if (b == null || Maxed(b)) return false;
            stacks.TryGetValue(b, out var n);
            stacks[b] = n + 1;
            sums[(int)b.effect] += b.value;
            Count++;
            return true;
        }

        /// <summary>Rolls distinct offers, weighted by rarity. Maxed blessings and those useless for this god / deck are left out.</summary>
        public List<BlessingDefinition> RollOffers(IList<BlessingDefinition> pool, GodId god, IList<HeroDefinition> deck, int count, bool luckyBoost)
        {
            var valid = pool.Where(b => b != null && (!b.hasGodRestriction || b.exclusiveGod == god) && !Maxed(b) && Useful(b, god, deck)).ToList();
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

        static bool Useful(BlessingDefinition b, GodId god, IList<HeroDefinition> deck)
        {
            bool Any(System.Func<HeroDefinition, bool> f) => deck != null && deck.Any(f);
            return b.effect switch
            {
                BlessingEffect.ElementDamagePct or BlessingEffect.ChainJumps => god == GodId.Zeus,
                BlessingEffect.LegendaryAwakening => Any(h => h.rarity == Rarity.Legendary),
                BlessingEffect.HumbleHeroes => Any(h => h.rarity <= Rarity.SuperRare),
                BlessingEffect.TankHealthPct => Any(h => h.role == CombatRole.Tank),
                BlessingEffect.RangedDamagePct => Any(h => IsRanged(h.role)),
                BlessingEffect.HealingPct => Any(h => h.ability == HeroAbility.HealAllies || h.ability == HeroAbility.ShieldAllies || h.secondary == HeroAbility.ShieldAllies),
                BlessingEffect.FlyingPct => Any(h => h.visual.flying),
                BlessingEffect.Phalanx => Any(h => IsFront(h.role)) && Any(h => IsRanged(h.role)),
                _ => true,
            };
        }

        public static bool IsRanged(CombatRole r) => r == CombatRole.RangedDPS || r == CombatRole.Mage || r == CombatRole.Summoner;
        public static bool IsFront(CombatRole r) => r == CombatRole.Tank || r == CombatRole.MeleeDPS;

        static float Weight(BlessingDefinition b, bool lucky)
        {
            float w = b.rarity switch { Rarity.Rare => 10f, Rarity.SuperRare => 7f, Rarity.Epic => 4.5f, Rarity.Mythic => 2f, _ => 0.8f };
            if (lucky && b.rarity >= Rarity.Epic) w *= 1.5f;
            if (b.hasGodRestriction) w *= 1.6f;
            return w;
        }
    }
}
