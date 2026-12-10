using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Random = UnityEngine.Random;

namespace OneGodArmy
{
    public class BattleResult
    {
        public bool victory;
        public int stars;
        public int gold, crystals, playerXp, godXp, shards, essence, trophies;
        public bool firstClear;
        public ChestId? chest;
        public List<HeroDefinition> newHeroes = new List<HeroDefinition>();
        public int wavesCleared, kills;
        public float time;
        public string title;
    }

    /// <summary>
    /// Runs one battle: mana, summoning, auto-combat, god abilities, waves, blessings, merging, bosses and rewards.
    /// All simulation is advanced from Tick so pause and 1x/2x speed apply uniformly.
    /// </summary>
    public partial class BattleManager : MonoBehaviour
    {
        public static BattleManager Instance { get; private set; }

        public enum State { Intro, Fighting, Blessing, Victory, Defeat }
        public State state;
        public BattleSetup setup;
        public GodDefinition godDef;
        public GodProgress godProg;
        public EvolutionStage evolution;
        public Unit god;
        public readonly List<Unit> players = new List<Unit>();
        public readonly List<Unit> enemies = new List<Unit>();
        readonly List<Projectile> projectiles = new List<Projectile>();
        readonly List<(float time, Action action)> scheduled = new List<(float, Action)>();
        public BlessingState blessings = new BlessingState();
        public GameConfig Cfg => GameDatabase.Instance.config;

        public float mana;
        public float[] cardCooldowns;
        public int wave;
        WavePlan plan;
        float waveTime;
        int spawnIndex;
        public float activeCooldown, activeCooldownMax, ultCharge;
        public int kills, goldFromKills;
        public float elapsed;
        bool godRevived;
        float shieldTimer, rainTimer, frozenTimer, stormTimer, tidalTimer, auraTimer;
        float simTime;
        public Unit currentBoss;
        public bool paused;
        int speed = 1;
        public BattlefieldView field;
        Transform unitRoot, projectileRoot;

        public event Action<int> WaveStarted;
        public event Action<List<BlessingDefinition>> BlessingOffered;
        public event Action<BattleResult> Ended;
        public event Action<Unit> BossSpawned;
        public event Action<string, Color> Banner;
        public event Action Changed;

        // ------------------------------------------------------------ field geometry

        public float HalfWidth => field.halfWidth;
        public float GodY => field.godY;
        public float TopY => field.topY;
        public float DeployMinY => GodY + 0.5f;
        public float DeployMaxY => field.midY;

        public static BattleManager Create()
        {
            var go = new GameObject("[Battle]");
            var bm = go.AddComponent<BattleManager>();
            return bm;
        }

        void Awake() => Instance = this;

        void OnDestroy()
        {
            if (Instance == this) Instance = null;
            Time.timeScale = 1f;
        }

        public void Begin(BattleSetup s)
        {
            setup = s;
            godDef = GameDatabase.Instance.God(s.god);
            godProg = Profile.God(s.god);
            evolution = Profile.Stage(godProg);
            field = BattlefieldView.Create(transform, s.World, godDef);
            unitRoot = new GameObject("Units").transform;
            unitRoot.SetParent(transform, false);
            projectileRoot = new GameObject("Projectiles").transform;
            projectileRoot.SetParent(transform, false);

            cardCooldowns = new float[s.deck.Count];
            mana = Cfg.startMana;
            activeCooldownMax = godDef.active.cooldown;
            activeCooldown = 2f;
            ultCharge = 0.15f;
            SpawnGod();
            state = State.Intro;
            SetSpeed(Mathf.Clamp(Profile.Data.settings.battleSpeed, 1, 2));
            Banner?.Invoke(s.Title, godDef.accentColor);
            Schedule(1.6f, () => StartWave(0));
            Profile.Data.stats.battlesPlayed++;
            Sfx.Music(s.IsWorldBossStage ? "boss" : "battle");
        }

        public void SetSpeed(int s)
        {
            speed = s;
            Profile.Data.settings.battleSpeed = s;
            ApplyTimeScale();
        }

        public int Speed => speed;

        public void SetPaused(bool p)
        {
            paused = p;
            ApplyTimeScale();
        }

        void ApplyTimeScale()
        {
            Time.timeScale = paused || state == State.Blessing ? 0f : speed;
        }

        void Schedule(float delay, Action a) => scheduled.Add((simTime + delay, a));

        // ------------------------------------------------------------ main loop

        void Update()
        {
            if (setup == null || cardCooldowns == null) return; // not started yet
            if (state == State.Victory || state == State.Defeat) { TickVisualsOnly(Time.deltaTime); return; }
            if (paused) return;
            if (state == State.Blessing) { TickVisualsOnly(Mathf.Min(Time.unscaledDeltaTime, 0.05f), true); return; }
            float dt = Mathf.Min(Time.deltaTime, 0.05f);
            if (dt <= 0f) return;
            simTime += dt;

            for (int i = 0; i < scheduled.Count; i++)
            {
                if (scheduled[i].time <= simTime)
                {
                    var a = scheduled[i].action;
                    scheduled.RemoveAt(i);
                    i--;
                    a?.Invoke();
                }
            }

            if (state != State.Fighting && state != State.Intro) return;
            elapsed += dt;
            TickMana(dt);
            TickWave(dt);
            TickBlessings(dt);
            if (activeCooldown > 0) activeCooldown -= dt;

            for (int i = players.Count - 1; i >= 0; i--) if (i < players.Count) TickUnit(players[i], dt);
            for (int i = enemies.Count - 1; i >= 0; i--) if (i < enemies.Count) TickUnit(enemies[i], dt);
            Separate(players);
            Separate(enemies);
            for (int i = 0; i < projectiles.Count; i++)
            {
                var p = projectiles[i];
                if (!p.active) continue;
                p.Tick(dt, p.owner != null && p.owner.team == Team.Player ? enemies : players);
            }
            Changed?.Invoke();
        }

        void TickVisualsOnly(float dt, bool dyingOnly = false)
        {
            for (int i = players.Count - 1; i >= 0; i--) { if (i >= players.Count) continue; var u = players[i]; if (u && u.view && (!dyingOnly || u.view.Dying)) u.view.Tick(dt, false); }
            for (int i = enemies.Count - 1; i >= 0; i--) { if (i >= enemies.Count) continue; var u = enemies[i]; if (u && u.view && (!dyingOnly || u.view.Dying)) u.view.Tick(dt, false); }
        }

        void TickMana(float dt)
        {
            float regen = Cfg.manaRegenPerSecond * (1f + blessings.Sum(BlessingEffect.ManaRegenPct) / 100f);
            mana = Mathf.Min(Cfg.maxMana, mana + regen * dt);
            float cdMul = 1f + blessings.Sum(BlessingEffect.SummonCooldownPct) / 100f;
            for (int i = 0; i < cardCooldowns.Length; i++) if (cardCooldowns[i] > 0) cardCooldowns[i] -= dt * cdMul;
        }

        // ------------------------------------------------------------ waves

        public bool IsLastWave => !setup.endless && wave >= setup.waveCount - 1;

        void StartWave(int i)
        {
            wave = i;
            plan = WaveDirector.Build(setup, i);
            waveTime = 0f;
            spawnIndex = 0;
            state = State.Fighting;
            ApplyTimeScale();
            if (i > 0) mana = Mathf.Min(Cfg.maxMana, mana + blessings.Sum(BlessingEffect.StartMana));
            WaveStarted?.Invoke(i);
            string label = setup.endless ? $"WAVE {i + 1}" : (IsLastWave ? "FINAL WAVE" : $"WAVE {i + 1}/{setup.waveCount}");
            if (setup.mode == GameMode.TitanHunt) label = "TITAN HUNT";
            Banner?.Invoke(label, IsLastWave ? new Color(1f, 0.4f, 0.3f) : Color.white);
            Sfx.Play("wave");
        }

        void TickWave(float dt)
        {
            if (state != State.Fighting || plan == null) return;
            waveTime += dt;
            while (spawnIndex < plan.spawns.Count && plan.spawns[spawnIndex].delay <= waveTime)
            {
                var e = plan.spawns[spawnIndex++];
                if (e.boss != null) SpawnBoss(e.boss, e.power, false, null);
                else if (e.champion) SpawnBoss(null, e.power, true, e.enemy);
                else SpawnEnemy(e.enemy, e.power, new Vector2(Random.Range(-HalfWidth + 0.7f, HalfWidth - 0.7f), TopY + Random.Range(0.2f, 1f)));
            }
            if (spawnIndex >= plan.spawns.Count && enemies.Count(u => u.Alive) == 0) WaveCleared();
        }

        void WaveCleared()
        {
            Profile.Data.stats.wavesCleared++;
            Profile.Track(QuestType.ClearWaves, 1);
            if (IsLastWave)
            {
                Finish(true);
                return;
            }
            // heroes catch their breath
            foreach (var p in players) if (p.Alive && !p.isGod) Heal(p, p.maxHp * 0.15f, false);
            var offers = blessings.RollOffers(GameDatabase.Instance.blessings, setup.god, 3, wave >= 2);
            if (offers.Count == 0)
            {
                Schedule(Cfg.waveIntermission, () => StartWave(wave + 1));
                return;
            }
            state = State.Blessing;
            ApplyTimeScale();
            BlessingOffered?.Invoke(offers);
        }

        public void ChooseBlessing(BlessingDefinition b)
        {
            if (state != State.Blessing) return;
            blessings.Add(b);
            Profile.Data.stats.blessingsPicked++;
            Profile.Track(QuestType.PickBlessings, 1);
            ApplyImmediateBlessing(b);
            state = State.Intro;
            ApplyTimeScale();
            Schedule(Cfg.waveIntermission, () => StartWave(wave + 1));
        }

        void ApplyImmediateBlessing(BlessingDefinition b)
        {
            switch (b.effect)
            {
                case BlessingEffect.StartMana:
                    mana = Mathf.Min(Cfg.maxMana, mana + b.value);
                    break;
                case BlessingEffect.GodHealthPct:
                {
                    float add = god.maxHp * b.value / 100f;
                    god.maxHp += add; god.hp += add; god.RefreshBar();
                    break;
                }
                case BlessingEffect.GodRangePct:
                    god.range *= 1f + b.value / 100f;
                    break;
                case BlessingEffect.GodDamagePct:
                    god.damage *= 1f + b.value / 100f;
                    break;
                case BlessingEffect.HeroHealthPct:
                case BlessingEffect.HeroDamagePct:
                case BlessingEffect.AttackSpeedPct:
                case BlessingEffect.MoveSpeedPct:
                case BlessingEffect.CritChance:
                case BlessingEffect.HumbleHeroes:
                    foreach (var u in players.ToList()) if (u.Alive && u.hero != null) RecalculateHero(u, true);
                    break;
            }
            Fx.Flash(god.view.CenterWorld, Palette.Of(b.rarity), 4f, 0.6f);
            Fx.Burst(god.view.CenterWorld, Palette.Of(b.rarity), 20, 5f, 0.3f, 0.8f, 1f);
        }

        // ------------------------------------------------------------ blessings over time

        void TickBlessings(float dt)
        {
            if (state != State.Fighting) return;
            float regen = blessings.Sum(BlessingEffect.GodRegen);
            if (regen > 0 && god.Alive) Heal(god, god.maxHp * regen / 100f * dt, false);

            if (blessings.Has(BlessingEffect.PeriodicShield) && (shieldTimer -= dt) <= 0)
            {
                shieldTimer = 8f;
                float pct = blessings.Sum(BlessingEffect.PeriodicShield) / 100f;
                foreach (var u in players) if (u.Alive && !u.isGod) AddShield(u, u.maxHp * pct);
            }
            if (blessings.Has(BlessingEffect.HealingRain) && (rainTimer -= dt) <= 0)
            {
                rainTimer = 5f;
                float pct = blessings.Sum(BlessingEffect.HealingRain) / 100f;
                foreach (var u in players) if (u.Alive) { Heal(u, u.maxHp * pct, true); Fx.Burst(u.view.CenterWorld + Vector3.up * 0.8f, new Color(0.5f, 1f, 0.6f), 4, 1f, 0.15f, 0.6f, 3f); }
            }
            if (blessings.Has(BlessingEffect.FrozenTime) && (frozenTimer -= dt) <= 0)
            {
                frozenTimer = 15f;
                float dur = blessings.Sum(BlessingEffect.FrozenTime);
                foreach (var e in enemies) if (e.Alive) e.AddStatus(StatusType.Freeze, dur, 1f);
                Fx.Flash(new Vector3(0, field.midY + 3, 0), new Color(0.6f, 0.9f, 1f), 14f, 0.6f);
            }
            if (blessings.Has(BlessingEffect.StormCaller) && (stormTimer -= dt) <= 0)
            {
                stormTimer = Mathf.Max(1f, 3f - (blessings.Stacks(GameDatabase.Instance.blessings.First(b => b.effect == BlessingEffect.StormCaller)) - 1) * 0.6f);
                var t = RandomEnemy();
                if (t != null)
                {
                    SkyBolt(t.view.CenterWorld, godDef.visual.glow, 1.1f);
                    DealDamage(god, t, god.damage * 1.5f, Element.Lightning, true, true);
                }
            }
            if (blessings.Has(BlessingEffect.TidalPulse) && (tidalTimer -= dt) <= 0)
            {
                tidalTimer = 6f;
                float pct = blessings.Sum(BlessingEffect.TidalPulse) / 100f;
                Vector2 c = ArmyCenter();
                Fx.Ring(c, new Color(0.4f, 0.9f, 1f, 0.9f), 6f, 0.6f);
                foreach (var e in enemies.ToList())
                {
                    if (!e.Alive || Vector2.Distance(e.Pos, c) > 3f) continue;
                    DealDamage(god, e, god.damage * pct, Element.Water, false, true);
                    Knockback(e, Vector2.up, 0.8f);
                    e.AddStatus(StatusType.Slow, 2f, 0.3f);
                }
            }
        }

        Vector2 ArmyCenter()
        {
            var alive = players.Where(p => p.Alive && !p.isGod).ToList();
            if (alive.Count == 0) return god.Pos + Vector2.up * 2f;
            Vector2 s = Vector2.zero;
            foreach (var a in alive) s += a.Pos;
            return s / alive.Count;
        }

        Unit RandomEnemy()
        {
            var alive = enemies.Where(e => e.Alive && e.Pos.y < TopY).ToList();
            return alive.Count == 0 ? null : alive[Random.Range(0, alive.Count)];
        }

        // ------------------------------------------------------------ end of battle

        void Finish(bool victory)
        {
            if (state == State.Victory || state == State.Defeat) return;
            state = victory ? State.Victory : State.Defeat;
            Time.timeScale = 1f;
            foreach (var p in projectiles) p.Deactivate();
            var result = BattleRewards.Grant(this, victory);
            if (victory)
            {
                Fx.Shake(0.15f, 0.4f);
                if (god != null && god.Alive) god.view.PlayMechanic("victory"); // Hades: victory pose, holds its last frame
                foreach (var u in players) if (u.Alive) Fx.Burst(u.view.CenterWorld, new Color(1f, 0.85f, 0.3f), 8, 3f, 0.2f, 1f, 2f);
                Sfx.Play("victory");
            }
            else Sfx.Play("defeat");
            Ended?.Invoke(result);
        }

        public void Forfeit()
        {
            if (state == State.Victory || state == State.Defeat) return;
            paused = false;
            Finish(false);
        }

        // ------------------------------------------------------------ helpers for UI

        public int FieldHeroes => players.Count(p => (p.Alive || p.spawning) && !p.isGod && !p.isSummon);
        public bool ArmyFull => FieldHeroes >= Cfg.maxFieldHeroes;
        public int Minions => players.Count(p => p.Alive && p.isSummon);

        public bool CanSummon(int card)
        {
            if (state != State.Fighting && state != State.Intro) return false;
            if (card < 0 || card >= setup.deck.Count) return false;
            if (ArmyFull) return false;
            var h = setup.deck[card];
            return mana >= h.manaCost && cardCooldowns[card] <= 0f;
        }

        public bool ActiveReady => activeCooldown <= 0f && state == State.Fighting && enemies.Any(e => e.Alive);
        public bool UltimateReady => ultCharge >= 1f && state == State.Fighting && enemies.Any(e => e.Alive);

        public int HeroLevel(HeroDefinition h)
        {
            if (setup.mode == GameMode.DivineDungeon)
            {
                var owned = Profile.Data.heroes.Where(x => x.unlocked).ToList();
                return owned.Count == 0 ? 1 : Mathf.Max(1, Mathf.RoundToInt((float)owned.Average(x => x.level)));
            }
            return Profile.Hero(h.id)?.level ?? 1;
        }

        public IEnumerable<(Unit a, Unit b)> MergeablePairs()
        {
            var list = players.Where(p => p.Alive && !p.isGod && !p.isSummon && p.hero != null && p.stars < 3).ToList();
            for (int i = 0; i < list.Count; i++)
                for (int j = i + 1; j < list.Count; j++)
                    if (list[i].hero == list[j].hero && list[i].stars == list[j].stars)
                        yield return (list[i], list[j]);
        }
    }
}
