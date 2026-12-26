using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace OneGodArmy
{
    public enum ChallengeRule { RangedOnly, MeleeOnly, ManaRush, NoGodPowers, GlassArmy, Giants, Swarm }

    /// <summary>
    /// Daily Challenge: one 5-wave battle a day with a twist that changes how you play (only ranged heroes, no god
    /// powers, giant enemies...). Same rule for everyone, picked by the UTC date. The first win of the day pays well.
    /// </summary>
    public static class DailyChallenge
    {
        static readonly ChallengeRule[] Rules = (ChallengeRule[])System.Enum.GetValues(typeof(ChallengeRule));

        public static ChallengeRule Today => Rules[(int.Parse(BattleSetup.DailyKey) * 11 + 2) % Rules.Length];
        public static bool WonToday => Profile.Data.challengeWon == BattleSetup.DailyKey;

        public const int FirstWinCrystals = 30, FirstWinGold = 500, ReplayGold = 120;

        public static string Name(ChallengeRule r) => r switch
        {
            ChallengeRule.RangedOnly => "ARCHERS & MAGES",
            ChallengeRule.MeleeOnly => "SHIELD WALL",
            ChallengeRule.ManaRush => "MANA RUSH",
            ChallengeRule.NoGodPowers => "SILENT GODS",
            ChallengeRule.GlassArmy => "GLASS ARMY",
            ChallengeRule.Giants => "LAND OF GIANTS",
            _ => "THE SWARM",
        };

        public static string Describe(ChallengeRule r) => r switch
        {
            ChallengeRule.RangedOnly => "Only ranged heroes and mages join your army.",
            ChallengeRule.MeleeOnly => "Only tanks and melee fighters join your army.",
            ChallengeRule.ManaRush => "Mana flows twice as fast, but half again as many enemies come.",
            ChallengeRule.NoGodPowers => "Your god's powers are sealed. Mana flows 30% faster.",
            ChallengeRule.GlassArmy => "Your heroes hit 60% harder but have half their health.",
            ChallengeRule.Giants => "Half as many enemies, but each is huge and strong.",
            _ => "Twice as many enemies, each with half the health.",
        };

        public static Color Tint(ChallengeRule r) => r switch
        {
            ChallengeRule.RangedOnly => new Color(0.3f, 0.75f, 0.35f),
            ChallengeRule.MeleeOnly => new Color(0.75f, 0.55f, 0.25f),
            ChallengeRule.ManaRush => new Color(0.55f, 0.35f, 0.95f),
            ChallengeRule.NoGodPowers => new Color(0.45f, 0.5f, 0.6f),
            ChallengeRule.GlassArmy => new Color(0.4f, 0.85f, 1f),
            ChallengeRule.Giants => new Color(0.9f, 0.35f, 0.25f),
            _ => new Color(0.95f, 0.6f, 0.15f),
        };

        static bool On(BattleSetup s, ChallengeRule r) => s != null && s.challenge && s.challengeRule == r;

        public static float ManaRegenMul(BattleSetup s) => On(s, ChallengeRule.ManaRush) ? 2f : On(s, ChallengeRule.NoGodPowers) ? 1.3f : 1f;
        public static bool GodPowersSealed(BattleSetup s) => On(s, ChallengeRule.NoGodPowers);
        public static float EnemyCountMul(BattleSetup s) => On(s, ChallengeRule.ManaRush) ? 1.5f : On(s, ChallengeRule.Giants) ? 0.5f : On(s, ChallengeRule.Swarm) ? 2f : 1f;
        public static float EnemyHealthMul(BattleSetup s) => On(s, ChallengeRule.Giants) ? 2.6f : On(s, ChallengeRule.Swarm) ? 0.5f : 1f;
        public static float EnemyDamageMul(BattleSetup s) => On(s, ChallengeRule.Giants) ? 1.6f : 1f;
        public static float EnemyScale(BattleSetup s) => On(s, ChallengeRule.Giants) ? 1.35f : 1f;
        public static float HeroDamageMul(BattleSetup s) => On(s, ChallengeRule.GlassArmy) ? 1.6f : 1f;
        public static float HeroHealthMul(BattleSetup s) => On(s, ChallengeRule.GlassArmy) ? 0.5f : 1f;

        static readonly CombatRole[] Ranged = { CombatRole.RangedDPS, CombatRole.Mage, CombatRole.Healer, CombatRole.Support, CombatRole.Summoner };
        static readonly CombatRole[] Melee = { CombatRole.Tank, CombatRole.MeleeDPS, CombatRole.Assassin };

        /// <summary>The army for a role rule: owned heroes of those roles first, then others of those roles to fill it.</summary>
        public static List<HeroDefinition> Deck(GodId god, ChallengeRule rule, List<HeroDefinition> normal)
        {
            var roles = rule == ChallengeRule.RangedOnly ? Ranged : rule == ChallengeRule.MeleeOnly ? Melee : null;
            if (roles == null) return normal;
            var db = GameDatabase.Instance;
            var all = db.God(god).heroes.Where(h => roles.Contains(h.role)).ToList();
            var deck = all.Where(Profile.IsUnlocked).OrderByDescending(h => Profile.Hero(h.id)?.level ?? 1).Take(db.config.deckSize).ToList();
            foreach (var h in all.Where(h => !deck.Contains(h) && h.rarity <= Rarity.Epic).OrderBy(h => h.rarity))
            {
                if (deck.Count >= Mathf.Min(db.config.deckSize, 4)) break;
                deck.Add(h);
            }
            return deck.Count > 0 ? deck : normal;
        }
    }
}
