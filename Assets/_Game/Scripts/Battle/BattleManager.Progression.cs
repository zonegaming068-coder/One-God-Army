using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Random = UnityEngine.Random;

namespace OneGodArmy
{
    /// <summary>Divine Progression rules: Battle Level, Ultimate charge, Army Capacity, wave modifiers, special enemies.</summary>
    public partial class BattleManager
    {
        public BalanceConfig Bal => Cfg.balance;

        // ------------------------------------------------------------ battle level

        public BattleProgress progress;
        float levelUpTimer;
        State resumeState = State.Intro;
        List<BlessingDefinition> currentOffers;

        public event Action<int> LeveledUp;
        public event Action<float> XpGained;

        void InitProgress()
        {
            progress = new BattleProgress(Bal);
            progress.LevelUp += lv =>
            {
                levelUpTimer = Bal.levelUpDelay;
                if (god != null && god.Alive)
                {
                    Fx.Ring(god.Pos, new Color(1f, 0.85f, 0.3f), 4f, 0.6f);
                    Fx.Burst(god.view.CenterWorld, new Color(1f, 0.88f, 0.4f), 16, 4f, 0.25f, 0.7f, 1f);
                }
                LeveledUp?.Invoke(lv);
            };
            progress.OverflowReward += n =>
            {
                // past the last Battle Level: small limited caches instead of more combat stats
                goldFromKills += Bal.overflowGold;
                if (god.Alive) Heal(god, god.maxHp * Bal.overflowGodHeal, true, true);
                Banner?.Invoke("DIVINE CACHE", new Color(1f, 0.85f, 0.3f));
            };
        }

        static float BaseXp(BalanceConfig b, EnemyArchetype a) => a switch
        {
            EnemyArchetype.Flyer => b.xpFlyer, EnemyArchetype.Runner => b.xpRunner, EnemyArchetype.Archer => b.xpArcher, EnemyArchetype.Shaman => b.xpShaman,
            EnemyArchetype.Brute => b.xpBrute, EnemyArchetype.Boss => b.xpBoss, _ => b.xpGrunt,
        };

        float XpOf(EnemySpec e, EnemyTrait traits, float mult)
        {
            float x = BaseXp(Bal, e.archetype);
            if ((traits & EnemyTrait.Elite) != 0) x *= Bal.xpEliteMult;
            foreach (var t in WaveInfo.Traits) if ((traits & t) != 0) x *= 1f + Bal.xpTraitBonus;
            return x * mult;
        }

        /// <summary>Pays an enemy's Battle XP exactly once, whoever landed the kill.</summary>
        void GrantXp(Unit e)
        {
            if (e.team != Team.Enemy || e.xpValue <= 0f) return;
            float x = e.xpValue * (1f + ProgressionBonuses.Get(setup.god, MetaStat.BattleXpPct) / 100f);
            e.xpValue = 0f;
            progress.Add(x);
            XpGained?.Invoke(x);
        }

        /// <summary>Endless from a later wave: the Battle XP a full run would have earned by then (its blessings are
        /// chosen before the first wave), full mana and a calm first wave to build the army.</summary>
        void StartFromCheckpoint(int firstWave)
        {
            var rng = Random.state;
            float xp = 0f;
            for (int i = 0; i < firstWave; i++)
                foreach (var sp in WaveDirector.Build(setup, i).spawns)
                    xp += sp.boss != null || sp.champion ? (sp.champion ? Bal.xpChampion : Bal.xpBoss) * sp.xpMult : sp.enemy != null ? XpOf(sp.enemy, sp.traits, sp.xpMult) : 0f;
            Random.state = rng;
            progress.Add(xp * Bal.checkpointXpShare);
            mana = Cfg.maxMana;
            checkpointCalm = Bal.checkpointCalm;
        }

        /// <summary>A checkpoint start comes with the army a full run would have built by then: the deck fills the
        /// Army Capacity and twins merge (2 stars from wave 11, 3 stars from wave 31). The player still commands it.</summary>
        void BuildCheckpointArmy(int firstWave)
        {
            int maxStars = firstWave >= 30 ? 3 : 2;
            buildingArmy = true;
            for (int round = 0; round < 30; round++)
            {
                bool any = false;
                foreach (int c in Enumerable.Range(0, setup.deck.Count).OrderByDescending(i => setup.deck[i].manaCost))
                {
                    cardCooldowns[c] = 0f; mana = Cfg.maxMana;
                    if (Summon(c)) any = true;
                }
                foreach (var p in players) p.spawning = false;
                foreach (var (a, b) in MergeablePairs().ToList())
                    if (a.Alive && b.Alive && a.stars < maxStars && Merge(a, b)) any = true;
                if (!any) break;
            }
            buildingArmy = false;
            for (int c = 0; c < cardCooldowns.Length; c++) cardCooldowns[c] = 0f;
            lastCard = -1; repeats = 0;
            mana = Cfg.maxMana;
            ultCharge = 1f;
        }

        bool buildingArmy;

        /// <summary>Seconds of the checkpoint's first wave before its enemies start to arrive.</summary>
        float checkpointCalm;

        void TickProgress(float dt)
        {
            if (progress.Pending == 0 || state == State.Blessing || !god.Alive) return;
            if (IsLastWave && plan != null && spawnIndex >= plan.spawns.Count && !enemies.Any(e => e.Alive)) return; // battle already won
            if ((levelUpTimer -= dt) > 0f) return;
            OfferBlessing();
        }

        void OfferBlessing()
        {
            var offers = blessings.RollOffers(GameDatabase.Instance.blessings, setup.god, setup.deck, 3, progress.Level >= 5);
            progress.ConsumePending();
            if (offers.Count == 0) { goldFromKills += Bal.overflowGold; return; }
            if (state != State.Blessing) resumeState = state;
            currentOffers = offers;
            state = State.Blessing;
            ApplyTimeScale();
            BlessingOffered?.Invoke(offers);
        }

        /// <summary>Once per battle (for an ad): three new blessings in place of the ones on offer.</summary>
        public bool adRerollUsed;
        public void RerollBlessings()
        {
            if (state != State.Blessing || currentOffers == null) return;
            var offers = blessings.RollOffers(GameDatabase.Instance.blessings, setup.god, setup.deck, 3, progress.Level >= 5);
            if (offers.Count == 0) return;
            adRerollUsed = true;
            currentOffers = offers;
            BlessingOffered?.Invoke(offers);
        }

        public void ChooseBlessing(BlessingDefinition b)
        {
            if (state != State.Blessing || currentOffers == null || !currentOffers.Contains(b)) return;
            currentOffers = null;
            if (blessings.Add(b))
            {
                Profile.Data.stats.blessingsPicked++;
                Profile.Track(QuestType.PickBlessings, 1);
                ApplyBlessings(b);
            }
            if (progress.Pending > 0) OfferBlessing(); // several levels at once: next choice before the fight goes on
            if (currentOffers != null) return;
            state = resumeState;
            ApplyTimeScale();
        }

        /// <summary>Stats are always rebuilt from their base values, so ranks add up and never multiply.</summary>
        void ApplyBlessings(BlessingDefinition b)
        {
            RecalculateGod();
            foreach (var u in players.ToList()) if (!u.dead && u.hero != null) RecalculateHero(u, true);
            Fx.Flash(god.view.CenterWorld, Palette.Of(b.rarity), 4f, 0.6f);
            Fx.Burst(god.view.CenterWorld, Palette.Of(b.rarity), 20, 5f, 0.3f, 0.8f, 1f);
        }

        void RecalculateGod()
        {
            var id = setup.god;
            float frac = god.maxHp > 0 ? god.hp / god.maxHp : 1f;
            float max = godDef.health * Profile.GodStatMultiplier(godProg, true) * (1f + (blessings.Sum(BlessingEffect.GodHealthPct) + ProgressionBonuses.Get(id, MetaStat.GodHealthPct)) / 100f);
            god.maxHp = max;
            god.hp = max * frac;
            god.damage = godDef.damage * Profile.GodStatMultiplier(godProg, false) * (1f + (blessings.Sum(BlessingEffect.GodDamagePct) + ProgressionBonuses.Get(id, MetaStat.GodDamagePct)) / 100f);
            god.range = godDef.range * (1f + blessings.Sum(BlessingEffect.GodRangePct) / 100f);
            god.RefreshBar();
        }

        /// <summary>Additive percent bonuses already inside a player unit's damage (other additive bonuses join this group).</summary>
        float DamageBonusPct(Unit u)
        {
            if (u.isGod) return blessings.Sum(BlessingEffect.GodDamagePct) + ProgressionBonuses.Get(setup.god, MetaStat.GodDamagePct);
            var h = u.hero;
            if (h == null) return 0f;
            float p = blessings.Sum(BlessingEffect.HeroDamagePct) + ProgressionBonuses.Get(setup.god, MetaStat.HeroDamagePct);
            if (h.rarity <= Rarity.SuperRare) p += blessings.Sum(BlessingEffect.HumbleHeroes);
            if (h.rarity == Rarity.Legendary) p += blessings.Sum(BlessingEffect.LegendaryAwakening);
            if (BlessingState.IsRanged(h.role)) p += blessings.Sum(BlessingEffect.RangedDamagePct);
            if (h.visual.flying) p += blessings.Sum(BlessingEffect.FlyingPct);
            return p;
        }

        float HealthBonusPct(HeroDefinition h)
        {
            float p = blessings.Sum(BlessingEffect.HeroHealthPct) + ProgressionBonuses.Get(setup.god, MetaStat.HeroHealthPct);
            if (h.rarity <= Rarity.SuperRare) p += blessings.Sum(BlessingEffect.HumbleHeroes);
            if (h.role == CombatRole.Tank) p += blessings.Sum(BlessingEffect.TankHealthPct);
            return p;
        }

        bool phalanxActive;
        float phalanxTimer;

        void TickPhalanx(float dt)
        {
            if (!blessings.Has(BlessingEffect.Phalanx) || (phalanxTimer -= dt) > 0f) return;
            phalanxTimer = 0.5f;
            bool front = false, ranged = false, support = false;
            foreach (var p in players)
            {
                if (!p.Alive || p.isGod || p.isSummon) continue;
                front |= BlessingState.IsFront(p.role);
                ranged |= BlessingState.IsRanged(p.role);
                support |= p.role == CombatRole.Healer || p.role == CombatRole.Support;
            }
            phalanxActive = front && ranged && support;
        }

        /// <summary>Damage multiplier from situational blessings, in the same additive group as the unit's own bonuses.</summary>
        float OutgoingMul(Unit src, Unit t, Element el)
        {
            float extra = 0f;
            if (el == Element.Lightning) extra += blessings.Sum(BlessingEffect.ElementDamagePct);
            if (phalanxActive && !src.isGod) extra += blessings.Sum(BlessingEffect.Phalanx);
            if (t.statuses.Count > 0 && blessings.Has(BlessingEffect.ElementalResonance)) extra += blessings.Sum(BlessingEffect.ElementalResonance);
            if (extra <= 0f) return 1f;
            float have = DamageBonusPct(src);
            return (100f + have + extra) / (100f + have);
        }

        float IncomingMul(Unit t)
        {
            float r = blessings.Sum(BlessingEffect.DamageReduction);
            if (phalanxActive && !t.isGod) r += blessings.Sum(BlessingEffect.Phalanx);
            return 1f - Mathf.Min(Bal.maxDamageReduction, r / 100f);
        }

        // ------------------------------------------------------------ ultimate

        const float UltChargeCue = 0.8f; // the build-up sound plays when the charge passes this
        float ultActiveUntil;
        /// <summary>The Ultimate is still doing its work (no charging, no second cast).</summary>
        public bool UltimateActive => simTime < ultActiveUntil || UltimateSummons > 0;
        public float UltCooldownReduction => Mathf.Min(Bal.maxUltCooldownReduction, (blessings.Sum(BlessingEffect.UltChargePct) + ProgressionBonuses.Get(setup.god, MetaStat.UltCooldownPct)) / 100f + (evolution >= EvolutionStage.Awakened ? Bal.awakenedUltCooldownReduction : 0f));
        /// <summary>Recharge time in seconds of active combat, without wave modifiers.</summary>
        public float UltCooldown => Mathf.Max(10f, godDef.ultimate.cooldown) * (1f - UltCooldownReduction);
        float UltRate => HasModifier(WaveModifier.DivineSilence) ? 1f - Bal.divineSilence * modifierStrength : 1f;
        public bool UltimateCharging => state == State.Fighting && !UltimateActive && ultCharge < 1f && combatActive;
        public float UltSecondsLeft => (1f - ultCharge) * UltCooldown / Mathf.Max(0.05f, UltRate);
        bool combatActive;

        void TickUltimate(float dt)
        {
            combatActive = false;
            if (state != State.Fighting) return;
            foreach (var e in enemies) if (e.Alive) { combatActive = true; break; }
            if (!combatActive || UltimateActive || ultCharge >= 1f) return;
            float before = ultCharge;
            ultCharge = Mathf.Min(1f, ultCharge + dt * UltRate / UltCooldown);
            if (before < UltChargeCue && ultCharge >= UltChargeCue) Sfx.Play("{god}_ult_charge"); // once per charge
        }

        /// <summary>One hit of an Ultimate: a boss never loses more than the configured share of its health per cast.</summary>
        float UltHit(Unit e, float amount, Element el, bool canCrit, bool silent = false)
        {
            if (!e.isBoss) return DealDamage(god, e, amount, el, canCrit, true, silent);
            if (e.ultDamageLeft <= 0f) return 0f;
            hitLimit = e.ultDamageLeft;
            float d = DealDamage(god, e, amount, el, false, true, silent);
            hitLimit = float.MaxValue;
            e.ultDamageLeft -= d;
            return d;
        }

        // ------------------------------------------------------------ army capacity

        /// <summary>A merge unlocked a new ability (the HUD shows it).</summary>
        public event System.Action<Unit, MergePowers.Power> MergeUnlocked;

        public enum SummonBlock { None, State, Capacity, Cooldown, Mana }

        public int MaxCapacity => Cfg.ArmyCapacity(godProg.level) + Mathf.RoundToInt(ProgressionBonuses.Get(setup.god, MetaStat.ArmyCapacity));
        public int UsedCapacity
        {
            get
            {
                int n = 0;
                foreach (var p in players) if (!p.dead && !p.isGod && p.pool == SummonPool.Army) n += p.capacityCost;
                return n;
            }
        }
        /// <summary>Every hero takes one place in the army, whatever its rarity.</summary>
        public int CapacityCost(HeroDefinition h) => 1;
        /// <summary>Points one press of the card needs (cards that summon two units need room for both).</summary>
        public int CardCapacity(HeroDefinition h) => CapacityCost(h) * Mathf.Max(1, h.unitsPerSummon);

        public int PoolCount(SummonPool pool) { int n = 0; foreach (var p in players) if (!p.dead && p.pool == pool && !p.isGod) n++; return n; }
        public int Minions => PoolCount(SummonPool.Minion);
        public int UltimateSummons => PoolCount(SummonPool.Ultimate);
        public int MaxMinions => Cfg.maxMinions + (setup.god == GodId.Hades ? Bal.hadesMinionBonus : 0);

        public SummonBlock CheckSummon(int card)
        {
            if ((state != State.Fighting && state != State.Intro) || card < 0 || card >= setup.deck.Count) return SummonBlock.State;
            var h = setup.deck[card];
            if (UsedCapacity + CardCapacity(h) > MaxCapacity || FieldHeroes + h.unitsPerSummon > Cfg.maxFieldHeroes) return SummonBlock.Capacity;
            if (cardCooldowns[card] > 0f) return SummonBlock.Cooldown;
            return mana >= h.manaCost ? SummonBlock.None : SummonBlock.Mana;
        }

        public bool CanSummon(int card) => CheckSummon(card) == SummonBlock.None;

        int lastCard = -1, repeats;
        public float[] cardCooldownMax;

        /// <summary>The same card in a row recovers more slowly; any other card resets it.</summary>
        void StartCardCooldown(int card)
        {
            repeats = card == lastCard ? Mathf.Min(Bal.maxRepeatStacks, repeats + 1) : 0;
            lastCard = card;
            cardCooldownMax[card] = cardCooldowns[card] = setup.deck[card].summonCooldown * (1f + repeats * Bal.repeatCooldown);
        }

        // ------------------------------------------------------------ wave modifiers

        WaveModifier modifiers;
        float modifierStrength = 1f;
        public WaveModifier Modifiers => modifiers;
        public float ModifierStrength => modifierStrength;
        public bool HasModifier(WaveModifier m) => (modifiers & m) != 0;
        /// <summary>Raised in the break before the wave, so the player can prepare.</summary>
        public event Action<WaveModifier, float> ModifierAnnounced;
        public event Action<string> BossWarning;
        public event Action<EnemyTrait> NewThreat;
        bool bossWarned;

        void Intermission()
        {
            state = State.Intro;
            modifiers = WaveModifier.None;
            int next = wave + 1;
            var m = setup.endless ? EndlessDirector.ModifiersFor(next) : WaveModifier.None;
            float wait = setup.endless ? Bal.intermission : Cfg.waveIntermission;
            if (m != WaveModifier.None)
            {
                wait = Bal.modifierIntermission;
                Schedule(0.5f, () => ModifierAnnounced?.Invoke(m, EndlessDirector.StrengthFor(next)));
            }
            Schedule(wait, () => StartWave(next));
        }

        void TickBossWarning()
        {
            if (bossWarned || plan == null || !plan.hasBoss) return;
            foreach (var s in plan.spawns)
            {
                if (s.boss == null && !s.champion) continue;
                if (s.delay - waveTime > Bal.bossWarningTime) return;
                bossWarned = true;
                int n = plan.spawns.Count(x => x.boss != null);
                BossWarning?.Invoke(n > 1 ? n + " BOSSES APPROACH" : s.champion ? "A CHAMPION APPROACHES" : s.boss.displayName.ToUpperInvariant() + " APPROACHES");
                Sfx.Play("boss_warning");
                return;
            }
        }

        // ------------------------------------------------------------ special enemies

        void SetupTraits(Unit u)
        {
            if (u.HasTrait(EnemyTrait.Elite))
            {
                u.maxHp = u.hp = u.maxHp * Bal.eliteHealth;
                u.damage *= Bal.eliteDamage;
                u.radius *= 1.15f;
            }
            if (u.HasTrait(EnemyTrait.Shielded)) u.shield = u.maxHp * Bal.shieldedShare;
            u.traitTimer = Random.Range(1.5f, 3f);
            int seen = Profile.Data.seenThreats;
            if (u.traits != EnemyTrait.None && ((int)u.traits & ~seen) != 0)
            {
                int fresh = (int)u.traits & ~seen;
                Profile.Data.seenThreats = seen | fresh;
                foreach (EnemyTrait t in Enum.GetValues(typeof(EnemyTrait))) if (((int)t & fresh) != 0) NewThreat?.Invoke(t);
            }
        }

        void TickTraits(Unit u, float dt)
        {
            if (u.traits == EnemyTrait.None || u.Pos.y > TopY) return;
            bool heal = u.HasTrait(EnemyTrait.Healer), drain = u.HasTrait(EnemyTrait.ManaDrain);
            if (!heal && !drain) return;
            if ((u.traitTimer -= dt) > 0f) return;
            u.traitTimer = heal ? Bal.healerInterval : 2.5f;
            if (heal)
            {
                Fx.Ring(u.Pos, new Color(0.4f, 1f, 0.5f, 0.9f), Bal.healerRadius * 2f, 0.5f);
                foreach (var a in InRadius(enemies, u.Pos, Bal.healerRadius)) Heal(a, a.maxHp * Bal.healerAmount * (a.isBoss ? 0.2f : 1f), true);
            }
            else Fx.Lightning(god.view.CenterWorld, u.view.CenterWorld, new Color(0.8f, 0.45f, 1f, 0.8f), 0.1f, 0.4f, 7);
        }

        /// <summary>Share of mana regeneration lost to living drainers (capped).</summary>
        public float ManaDrain
        {
            get
            {
                int n = 0;
                foreach (var e in enemies) if (e.Alive && e.HasTrait(EnemyTrait.ManaDrain) && e.Pos.y < TopY && !e.Disabled) n++;
                return Mathf.Min(Bal.maxDrain, n * Bal.drainPerEnemy);
            }
        }

        public float ManaRegenNow
        {
            get
            {
                float r = Cfg.manaRegenPerSecond * (1f + (blessings.Sum(BlessingEffect.ManaRegenPct) + ProgressionBonuses.Get(setup.god, MetaStat.ManaRegenPct)) / 100f) * (1f - ManaDrain) * (1f + gearMana);
                if (HasModifier(WaveModifier.ManaCurse)) r *= 1f - Bal.manaCurse * modifierStrength;
                return r * DailyChallenge.ManaRegenMul(setup);
            }
        }

        /// <summary>Endless bosses call help at two thirds and one third of their health.</summary>
        void TickReinforcements(Unit b)
        {
            if (!setup.endless || b.reinforcementsCalled >= 2) return;
            if (b.HpFraction > (b.reinforcementsCalled == 0 ? 0.66f : 0.33f)) return;
            b.reinforcementsCalled++;
            Fx.Number(b.view.HeadWorld, "REINFORCEMENTS!", new Color(1f, 0.5f, 0.3f), 1f, 1.2f);
            SpawnBossMinions(b, 2 + Mathf.Min(3, wave / 15), 1f);
        }

        void SpawnBossMinions(Unit b, int count, float power)
        {
            if (enemies.Count(e => e.Alive) >= 30) return;
            var world = plan != null && plan.world != null ? plan.world : setup.World;
            var pool = world.enemies.Where(e => e.archetype != EnemyArchetype.Brute).ToList();
            float norm = 1f, normDmg = 1f;
            if (setup.endless)
            {
                var g0 = GameDatabase.Instance.worlds[0].enemies.First(e => e.archetype == EnemyArchetype.Grunt);
                var g = world.enemies.First(e => e.archetype == EnemyArchetype.Grunt);
                norm = g0.health / g.health; normDmg = g0.damage / g.damage;
            }
            for (int i = 0; i < count; i++)
            {
                var spec = pool[Random.Range(0, pool.Count)];
                var pos = b.Pos + new Vector2(Random.Range(-1.5f, 1.5f), Random.Range(0.3f, 1f));
                Fx.Smoke(pos, new Color(0.5f, 0.2f, 0.2f, 0.6f), 3, 0.6f);
                // summoned helpers give only a little XP, so stalling a boss is never a way to farm levels
                SpawnEnemy(new SpawnEntry { enemy = spec, power = plan.hpPower * norm * power, damagePower = plan.damagePower * normDmg * power, xpMult = 0.25f }, pos);
            }
        }
    }
}
