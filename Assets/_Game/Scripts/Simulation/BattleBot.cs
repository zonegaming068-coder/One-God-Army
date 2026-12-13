#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace OneGodArmy.Simulation
{
    /// <summary>How the simulated player behaves.</summary>
    public enum BotSkill
    {
        Skilled, // balanced army, merges, good blessings, abilities on clusters
        Casual,  // slow, random cards and blessings, abilities as soon as they are ready
        Spam,    // only ever presses the first card
        Afk,     // never summons (the god fights alone)
    }

    /// <summary>Plays a battle through the same public API the HUD uses.</summary>
    public class BattleBot
    {
        readonly BattleManager bm;
        readonly BotSkill skill;
        readonly System.Random rng;
        float think, mergeTimer;
        public int summons, merges, ults, actives;
        public readonly List<float> ultTimes = new List<float>();

        public BattleBot(BattleManager bm, BotSkill skill, int seed)
        {
            this.bm = bm; this.skill = skill; rng = new System.Random(seed);
        }

        public void Tick(float dt)
        {
            if (skill == BotSkill.Afk) { Abilities(); return; }
            think -= dt; mergeTimer -= dt;
            if (think > 0f) return;
            think = skill == BotSkill.Skilled ? 0.35f : skill == BotSkill.Casual ? 1.3f : 0.2f;
            Abilities();
            if (skill == BotSkill.Skilled || (skill == BotSkill.Casual && mergeTimer <= 0f))
            {
                mergeTimer = 6f;
                foreach (var (a, b) in bm.MergeablePairs().ToList())
                {
                    if (!a.Alive || !b.Alive) continue;
                    if (bm.Merge(a, b)) { merges++; break; }
                }
            }
            switch (skill)
            {
                case BotSkill.Spam:
                    if (bm.Summon(0)) summons++;
                    break;
                case BotSkill.Casual:
                {
                    int c = rng.Next(bm.setup.deck.Count);
                    if (bm.Summon(c)) summons++;
                    break;
                }
                default: SkilledSummon(); break;
            }
        }

        static bool Frontline(CombatRole r) => r == CombatRole.Tank || r == CombatRole.MeleeDPS || r == CombatRole.Assassin;
        static bool Sustain(CombatRole r) => r == CombatRole.Healer || r == CombatRole.Support;

        void SkilledSummon()
        {
            var army = bm.players.Where(p => p.Alive && !p.isGod && !p.isSummon).ToList();
            int front = army.Count(a => Frontline(a.role)), sustain = army.Count(a => Sustain(a.role)), back = army.Count - front - sustain;
            int best = -1; float bestScore = float.MinValue;
            for (int i = 0; i < bm.setup.deck.Count; i++)
            {
                var h = bm.setup.deck[i];
                if (bm.cardCooldowns[i] > 1.5f) continue;
                float s = (int)h.rarity * 0.5f;
                if (Frontline(h.role)) s += front <= back ? 1.6f : 0f;
                else if (Sustain(h.role)) s += army.Count >= 2 && sustain == 0 ? 2f : -0.5f;
                else s += back < front ? 1.6f : 0f;
                if (army.Any(a => a.hero == h && a.stars == 1)) s += 1.1f; // merge fodder
                if (s > bestScore) { bestScore = s; best = i; }
            }
            if (best < 0) return;
            if (!bm.CanSummon(best))
            {
                // save for the wanted card unless the line is thin, then take anything that fits
                if (bm.mana < bm.Cfg.maxMana - 1 && army.Count >= 3) return;
                best = Enumerable.Range(0, bm.setup.deck.Count).Where(bm.CanSummon).OrderByDescending(i => bm.setup.deck[i].manaCost).DefaultIfEmpty(-1).First();
                if (best < 0) return;
            }
            var hero = bm.setup.deck[best];
            float y = Mathf.Lerp(bm.DeployMinY, bm.DeployMaxY, Frontline(hero.role) ? 0.8f : 0.2f);
            var threat = bm.enemies.Where(e => e.Alive).OrderBy(e => e.Pos.y).FirstOrDefault();
            float x = (threat != null ? threat.Pos.x * 0.5f : 0f) + (float)(rng.NextDouble() * 2 - 1);
            if (bm.Summon(best, new Vector2(x, y))) summons++;
        }

        void Abilities()
        {
            int foes = bm.enemies.Count(e => e.Alive && e.Pos.y < bm.TopY);
            bool boss = bm.currentBoss != null && bm.currentBoss.Alive;
            bool eager = skill != BotSkill.Skilled;
            if (bm.ActiveReady && (eager || foes >= 3 || boss || bm.god.HpFraction < 0.6f) && bm.CastActive()) actives++;
            if (bm.UltimateReady && (eager || foes >= 6 || boss || bm.god.HpFraction < 0.5f) && bm.CastUltimate()) { ults++; ultTimes.Add(bm.elapsed); }
        }

        static readonly Dictionary<BlessingEffect, float> Value = new Dictionary<BlessingEffect, float>
        {
            { BlessingEffect.HeroDamagePct, 9 }, { BlessingEffect.AttackSpeedPct, 8.5f }, { BlessingEffect.HeroHealthPct, 8 }, { BlessingEffect.ManaRegenPct, 8 },
            { BlessingEffect.CritChance, 7 }, { BlessingEffect.Lifesteal, 7.5f }, { BlessingEffect.GodRevive, 9.5f }, { BlessingEffect.PeriodicShield, 7 },
            { BlessingEffect.HealingRain, 7 }, { BlessingEffect.ExtraSummonChance, 7 }, { BlessingEffect.FrozenTime, 8 }, { BlessingEffect.ExecuteThreshold, 7 },
            { BlessingEffect.HeroResurrection, 7 }, { BlessingEffect.UltChargePct, 6 }, { BlessingEffect.BurnOnHit, 6.5f }, { BlessingEffect.PoisonOnHit, 6.5f },
            { BlessingEffect.StormCaller, 7 }, { BlessingEffect.SoulHarvest, 7 }, { BlessingEffect.TidalPulse, 7 }, { BlessingEffect.GodDamagePct, 6 },
            { BlessingEffect.RewardPct, 1 }, { BlessingEffect.GoldOnKill, 0.5f }, { BlessingEffect.GodRangePct, 2 }, { BlessingEffect.MoveSpeedPct, 2 },
        };

        public BlessingDefinition Pick(List<BlessingDefinition> offers)
        {
            if (skill != BotSkill.Skilled) return offers[rng.Next(offers.Count)];
            return offers.OrderByDescending(b => Value.TryGetValue(b.effect, out var v) ? v : 5f).First();
        }
    }
}
#endif
