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
        /// <summary>Equipment won in this battle.</summary>
        public List<GearItem> gear = new List<GearItem>();
        public List<HeroDefinition> newHeroes = new List<HeroDefinition>();
        public int wavesCleared, kills;
        /// <summary>Endless: the record before this run, and the wave the run started from.</summary>
        public int previousBest, startWave = 1;
        /// <summary>Chest meter before and after this battle (0..100), and whether it paid a chest.</summary>
        public int meterBefore, meterAfter;
        public int passBefore, passAfter;
        public bool meterChest;
        public float time;
        public string title;
    }

    /// <summary>
    /// Runs one battle: mana, summoning, auto-combat, god abilities, waves, merging, bosses and rewards.
    /// Battle Level, Ultimate charge, capacity and wave modifiers live in BattleManager.Progression.cs.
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
        /// <summary>Equipment bonuses for this battle (fractions), read once at the start.</summary>
        public float gearMana, gearArmyDamage, gearArmyHealth;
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
            gearMana = Gear.Bonus(GearStat.ManaRegen);
            gearArmyDamage = Gear.Bonus(GearStat.ArmyDamage);
            gearArmyHealth = Gear.Bonus(GearStat.ArmyHealth);
            Gear.ApplyUniques(blessings);
            Talents.Instance.ApplyEffects(setup.god, blessings);
            field = BattlefieldView.Create(transform, s.World, godDef);
            unitRoot = new GameObject("Units").transform;
            unitRoot.SetParent(transform, false);
            projectileRoot = new GameObject("Projectiles").transform;
            projectileRoot.SetParent(transform, false);

            cardCooldowns = new float[s.deck.Count];
            cardCooldownMax = new float[s.deck.Count];
            InitProgress();
            mana = Cfg.startMana;
            activeCooldownMax = godDef.active.cooldown;
            activeCooldown = 2f;
            ultCharge = 0f;
            SpawnGod();
            state = State.Intro;
            SetSpeed(Mathf.Clamp(Profile.Data.settings.battleSpeed, 1, 2));
            Banner?.Invoke(s.Title, godDef.accentColor);
            int first = s.endless ? Mathf.Max(0, s.startWave - 1) : 0;
            if (first > 0) StartFromCheckpoint(first);
            Schedule(VsScreen.ShouldShow(s) ? 2.5f : 1.6f, () => { StartWave(first); if (first > 0) BuildCheckpointArmy(first); });
            Profile.Data.stats.battlesPlayed++;
            Sfx.BattleContext(s.god, s.world, s.endless || s.mode == GameMode.EndlessSurvival);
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
            if (setup == null || cardCooldowns == null || manualStep) return; // not started yet, or driven by the simulator
            if (state == State.Victory || state == State.Defeat) { TickVisualsOnly(Time.deltaTime); return; }
            if (paused) return;
            hitStopCooldown -= Time.unscaledDeltaTime;
            if (hitStop > 0f && state == State.Fighting) { hitStop -= Time.unscaledDeltaTime; return; } // a heavy hit holds the frame
            if (state == State.Blessing) { TickVisualsOnly(Mathf.Min(Time.unscaledDeltaTime, 0.05f), true); return; }
            // Time.deltaTime already contains the battle speed. Slow frames are split into small steps instead of
            // being cut off, so 2x really is 2x on a slow phone.
            float left = Mathf.Min(Time.deltaTime, MaxFrameStep);
            while (left > 0.0001f && (state == State.Fighting || state == State.Intro) && !paused)
            {
                float dt = Mathf.Min(left, 1f / 30f);
                left -= dt;
                Step(dt);
            }
        }

        float hitStop, hitStopCooldown;

        /// <summary>Freezes the fight for a few frames so a heavy hit lands with weight (visual only: the simulator never calls Update).</summary>
        public void HitStop(float seconds)
        {
            if (manualStep || hitStopCooldown > 0f) return;
            hitStop = Mathf.Max(hitStop, seconds);
            hitStopCooldown = seconds + 0.35f;
        }

        /// <summary>The battle simulator advances the battle itself through <see cref="Step"/>.</summary>
        public bool manualStep;
        /// <summary>Longest time one rendered frame may simulate.</summary>
        public const float MaxFrameStep = 0.12f;

        /// <summary>One simulation step.</summary>
        public void Step(float dt)
        {
            simTime += dt;

            for (int i = 0; i < scheduled.Count; i++)
            {
                if (state == State.Blessing) return;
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
            TickUltimate(dt);
            TickPhalanx(dt);
            TickBlessings(dt);
            TickCombo(dt);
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
            TickProgress(dt);
            Changed?.Invoke();
        }

        void TickVisualsOnly(float dt, bool dyingOnly = false)
        {
            for (int i = players.Count - 1; i >= 0; i--) { if (i >= players.Count) continue; var u = players[i]; if (u && u.view && (!dyingOnly || u.view.Dying)) u.view.Tick(dt, false); }
            for (int i = enemies.Count - 1; i >= 0; i--) { if (i >= enemies.Count) continue; var u = enemies[i]; if (u && u.view && (!dyingOnly || u.view.Dying)) u.view.Tick(dt, false); }
        }

        void TickMana(float dt)
        {
            mana = Mathf.Min(Cfg.maxMana, mana + ManaRegenNow * dt);
            float cdMul = 1f + blessings.Sum(BlessingEffect.SummonCooldownPct) / 100f;
            for (int i = 0; i < cardCooldowns.Length; i++) if (cardCooldowns[i] > 0) cardCooldowns[i] -= dt * cdMul;
        }

        // ------------------------------------------------------------ waves

        public bool IsLastWave => !setup.endless && wave >= setup.waveCount - 1;

        /// <summary>Endless: a wave that drags on makes the enemies hit harder, so runs stay short and never stall.</summary>
        public float HordeFury => setup != null && setup.endless && waveTime > FuryStart ? 1f + (waveTime - FuryStart) * Bal.furyPerSecond : 1f;
        float FuryStart => Bal.furyAfter + (plan != null && plan.hasBoss ? 30f : 0f);
        bool furyWarned;

        void StartWave(int i)
        {
            furyWarned = false;
            wave = i;
            plan = WaveDirector.Build(setup, i);
            modifiers = plan.modifiers;
            modifierStrength = plan.modifierStrength;
            bossWarned = false;
            waveTime = 0f;
            spawnIndex = 0;
            state = State.Fighting;
            ApplyTimeScale();
            if (i > 0) mana = Mathf.Min(Cfg.maxMana, mana + blessings.Sum(BlessingEffect.StartMana));
            WaveStarted?.Invoke(i);
            string label = setup.endless ? $"WAVE {i + 1}" : (IsLastWave ? "FINAL WAVE" : $"WAVE {i + 1}/{setup.waveCount}");
            if (setup.mode == GameMode.TitanHunt) label = setup.daily ? "DAILY BOSS" : "TITAN HUNT";
            if (setup.challenge && i == 0) label = DailyChallenge.Name(setup.challengeRule);
            Banner?.Invoke(label, IsLastWave ? new Color(1f, 0.4f, 0.3f) : Color.white);
            Sfx.Play("wave");
        }

        void TickWave(float dt)
        {
            if (state != State.Fighting || plan == null) return;
            if (checkpointCalm > 0f) { checkpointCalm -= dt; return; }
            waveTime += dt;
            if (!furyWarned && HordeFury > 1f) { furyWarned = true; Banner?.Invoke("THE HORDE GROWS FURIOUS", new Color(1f, 0.45f, 0.3f)); }
            TickBossWarning();
            while (spawnIndex < plan.spawns.Count && plan.spawns[spawnIndex].delay <= waveTime)
            {
                var e = plan.spawns[spawnIndex++];
                if (e.boss != null || e.champion) SpawnBoss(e);
                else if (e.pos.HasValue) SpawnEnemy(e, new Vector2(e.pos.Value.x * (HalfWidth - 0.8f), TopY + 0.4f + e.pos.Value.y));
                else SpawnEnemy(e, new Vector2(Random.Range(-HalfWidth + 0.7f, HalfWidth - 0.7f), TopY + Random.Range(0.2f, 1f)));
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
            Sfx.Play("ui_wave_done");
            // heroes catch their breath (the god does not)
            foreach (var p in players) if (p.Alive && !p.isGod) Heal(p, p.maxHp * Bal.waveHeal, false, true);
            Intermission();
        }

        // ------------------------------------------------------------ blessings over time

        void TickBlessings(float dt)
        {
            if (state != State.Fighting) return;
            float regen = blessings.Sum(BlessingEffect.GodRegen);
            if (regen > 0 && god.Alive) Heal(god, god.maxHp * regen / 100f * dt, false);

            if (blessings.Has(BlessingEffect.PeriodicShield) && (shieldTimer -= dt) <= 0)
            {
                shieldTimer = 10f;
                float pct = blessings.Sum(BlessingEffect.PeriodicShield) / 100f;
                foreach (var u in players) if (u.Alive && !u.isGod) AddShield(u, u.maxHp * pct);
            }
            if (blessings.Has(BlessingEffect.HealingRain) && (rainTimer -= dt) <= 0)
            {
                rainTimer = 8f;
                float pct = blessings.Sum(BlessingEffect.HealingRain) / 100f;
                foreach (var u in players) if (u.Alive) { Heal(u, u.maxHp * pct * (u.isGod ? 0.25f : 1f), true); Fx.Burst(u.view.CenterWorld + Vector3.up * 0.8f, new Color(0.5f, 1f, 0.6f), 4, 1f, 0.15f, 0.6f, 3f); }
            }
            if (blessings.Has(BlessingEffect.FrozenTime) && (frozenTimer -= dt) <= 0)
            {
                frozenTimer = 20f;
                float dur = blessings.Sum(BlessingEffect.FrozenTime);
                foreach (var e in enemies) if (e.Alive) e.AddStatus(StatusType.Freeze, dur, 1f);
                Fx.Flash(new Vector3(0, field.midY + 3, 0), new Color(0.6f, 0.9f, 1f), 14f, 0.6f);
            }
            if (blessings.Has(BlessingEffect.StormCaller) && (stormTimer -= dt) <= 0)
            {
                stormTimer = 6f;
                var t = RandomEnemy();
                if (t != null)
                {
                    SkyBolt(t.view.CenterWorld, godDef.visual.glow, 1.1f);
                    Sfx.Play("zeus_impact");
                    DealDamage(god, t, god.damage * blessings.Sum(BlessingEffect.StormCaller) / 100f, Element.Lightning, true, true);
                }
            }
            if (blessings.Has(BlessingEffect.TidalPulse) && (tidalTimer -= dt) <= 0)
            {
                tidalTimer = 8f;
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
            CombatAudio.BattleEnded();
            Sfx.Music(victory ? "victory" : "defeat");
            if (victory)
            {
                Fx.Shake(0.15f, 0.4f);
                if (god != null && god.Alive) god.view.PlayMechanic("victory"); // Hades: victory pose, holds its last frame
                foreach (var u in players) if (u.Alive) Fx.Burst(u.view.CenterWorld, new Color(1f, 0.85f, 0.3f), 8, 3f, 0.2f, 1f, 2f);
                Sfx.Play("victory");
                if (god != null && god.Alive) Sfx.Play("{god}_victory");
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
        public bool ArmyFull => UsedCapacity >= MaxCapacity || FieldHeroes >= Cfg.maxFieldHeroes;

        public bool ActiveReady => !DailyChallenge.GodPowersSealed(setup) && activeCooldown <= 0f && state == State.Fighting && enemies.Any(e => e.Alive);
        public bool UltimateReady => !DailyChallenge.GodPowersSealed(setup) && ultCharge >= 1f && !UltimateActive && state == State.Fighting && enemies.Any(e => e.Alive);

        public int HeroLevel(HeroDefinition h)
        {
            if (setup.mode == GameMode.DivineDungeon || (setup.challenge && !Profile.IsUnlocked(h)))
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
