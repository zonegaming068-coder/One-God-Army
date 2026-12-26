using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace OneGodArmy
{
    public class BattleSetup
    {
        public GameMode mode = GameMode.Campaign;
        public GodId god;
        public List<HeroDefinition> deck = new List<HeroDefinition>();
        public int world;
        public int stage;
        public int floor;
        public int waveCount = 5;
        public float power = 1f;
        public bool endless;
        /// <summary>Endless: wave to start from (1 or a checkpoint unlocked by the record).</summary>
        public int startWave = 1;
        /// <summary>Daily Boss: today's boss fight (Titan Hunt rules plus a daily rule and guards).</summary>
        public bool daily;
        public WaveModifier dailyRule;
        /// <summary>Daily Challenge: 5 waves in a reached world with the rule of the day.</summary>
        public bool challenge;
        public ChallengeRule challengeRule;

        public WorldDefinition World => GameDatabase.Instance.World(world);
        public bool IsWorldBossStage => mode == GameMode.Campaign && stage == World.stageCount - 1;

        public string Title => mode switch
        {
            GameMode.Campaign => $"{World.displayName} {world + 1}-{stage + 1}",
            GameMode.EndlessSurvival => "Endless Survival",
            GameMode.TitanHunt => daily ? $"Daily Boss: {World.boss.displayName}" : $"Titan Hunt: {World.boss.displayName}",
            GameMode.TowerOfGods => $"Tower of Gods - Floor {floor + 1}",
            GameMode.DivineDungeon => "Divine Dungeon",
            GameMode.DailyChallenge => "Daily Challenge",
            _ => "Battle",
        };

        public static BattleSetup Campaign(int world, int stage)
        {
            var db = GameDatabase.Instance;
            var w = db.World(world);
            var s = new BattleSetup { mode = GameMode.Campaign, world = world, stage = stage, god = Profile.Data.selectedGod };
            s.power = w.difficulty * (1f + stage * db.config.balance.stagePowerStep);
            s.waveCount = db.config.campaignWaves + (stage >= 5 ? 1 : 0);
            s.FillDeck();
            return s;
        }

        public static BattleSetup Endless(int startWave = 1)
        {
            var s = new BattleSetup { mode = GameMode.EndlessSurvival, god = Profile.Data.selectedGod, world = 0, endless = true, waveCount = 9999, power = 1f, startWave = Mathf.Max(1, startWave) };
            s.FillDeck();
            return s;
        }

        /// <summary>Endless checkpoints the record has unlocked: wave 1, then 11, 21, ... once the record is 5 waves past them.</summary>
        public static List<int> EndlessCheckpoints(int bestWave)
        {
            var step = GameDatabase.Instance.config.balance.endlessCheckpointStep;
            var l = new List<int> { 1 };
            for (int w = step; w + 5 <= bestWave; w += step) l.Add(w + 1);
            return l;
        }

        public static BattleSetup TitanHunt(int world)
        {
            var s = new BattleSetup { mode = GameMode.TitanHunt, god = Profile.Data.selectedGod, world = world, waveCount = 1 };
            s.power = GameDatabase.Instance.World(world).difficulty * 1.2f;
            s.FillDeck();
            return s;
        }

        static readonly WaveModifier[] DailyRules = { WaveModifier.BloodMoon, WaveModifier.ManaCurse, WaveModifier.DivineSilence, WaveModifier.UndeadLegion };

        /// <summary>Today's key (UTC date), the same for every player.</summary>
        public static string DailyKey => System.DateTime.UtcNow.ToString("yyyyMMdd");

        /// <summary>Today's boss: a world the player has reached, picked by the date, with one rule of the day.</summary>
        public static BattleSetup DailyBoss()
        {
            var db = GameDatabase.Instance;
            int seed = int.Parse(DailyKey);
            int open = 0;
            for (int i = 0; i < db.worlds.Count; i++) if (Profile.WorldUnlocked(i)) open = i + 1;
            var s = new BattleSetup { mode = GameMode.TitanHunt, daily = true, god = Profile.Data.selectedGod, waveCount = 1 };
            s.world = (seed * 7 + 3) % Mathf.Max(1, open);
            s.dailyRule = DailyRules[(seed * 13 + 5) % DailyRules.Length];
            s.power = db.World(s.world).difficulty * 1.25f;
            s.FillDeck();
            return s;
        }

        /// <summary>Today's challenge: a reached world picked by the date, 5 waves, one twist for everyone.</summary>
        public static BattleSetup Challenge()
        {
            var db = GameDatabase.Instance;
            int seed = int.Parse(DailyKey);
            int open = 0;
            for (int i = 0; i < db.worlds.Count; i++) if (Profile.WorldUnlocked(i)) open = i + 1;
            var s = new BattleSetup { mode = GameMode.DailyChallenge, challenge = true, god = Profile.Data.selectedGod, waveCount = 5 };
            s.world = (seed * 5 + 1) % Mathf.Max(1, open);
            s.stage = 4;
            s.challengeRule = DailyChallenge.Today;
            s.power = db.World(s.world).difficulty * (1f + 4 * db.config.balance.stagePowerStep);
            s.FillDeck();
            s.deck = DailyChallenge.Deck(s.god, s.challengeRule, s.deck);
            return s;
        }

        public static BattleSetup Tower(int floor)
        {
            var db = GameDatabase.Instance;
            var s = new BattleSetup { mode = GameMode.TowerOfGods, god = Profile.Data.selectedGod, floor = floor, waveCount = 3 };
            s.world = Mathf.Min(floor / 5, GameDatabase.Instance.worlds.Count - 1);
            s.power = 1f + floor * db.config.balance.towerPowerStep;
            s.FillDeck();
            return s;
        }

        public static BattleSetup Dungeon()
        {
            var db = GameDatabase.Instance;
            var s = new BattleSetup { mode = GameMode.DivineDungeon, god = Profile.Data.selectedGod, waveCount = 6 };
            int maxWorld = 0;
            for (int i = 0; i < db.worlds.Count; i++) if (Profile.WorldUnlocked(i)) maxWorld = i;
            s.world = Random.Range(0, maxWorld + 1);
            s.power = db.World(s.world).difficulty * 1.15f;
            // Randomized army: any hero of the god, owned or not, at the player's average level.
            var pool = db.God(s.god).heroes.OrderBy(_ => Random.value).Take(db.config.deckSize).ToList();
            s.deck = pool;
            return s;
        }

        void FillDeck()
        {
            var db = GameDatabase.Instance;
            Profile.EnsureDeck(god);
            deck = Profile.Deck(god).heroes.Select(db.Hero).Where(h => h != null).ToList();
        }
    }

    public class SpawnEntry
    {
        public EnemySpec enemy;
        public BossSpec boss;
        public bool champion;
        public float delay;
        public float power;
        /// <summary>Damage multiplier; below 0 = derived from power (power^0.85).</summary>
        public float damagePower = -1f;
        public float xpMult = 1f;
        public EnemyTrait traits;
        /// <summary>Formation slot: x from -1 (left edge) to 1 (right edge), y = world units behind the spawn line.</summary>
        public Vector2? pos;
    }

    public class WavePlan
    {
        public List<SpawnEntry> spawns = new List<SpawnEntry>();
        public bool hasBoss;
        public WaveModifier modifiers;
        public float modifierStrength = 1f;
        public float hpPower = 1f, damagePower = 1f;
        /// <summary>World whose enemies fight in this wave (boss reinforcements come from it).</summary>
        public WorldDefinition world;
    }

    public static class WaveDirector
    {
        public static WavePlan Build(BattleSetup s, int waveIndex)
        {
            if (s.endless) return EndlessDirector.Build(waveIndex);
            var w = s.World;
            var plan = new WavePlan { world = w };
            bool last = waveIndex == s.waveCount - 1;
            int stageForUnlocks = s.mode == GameMode.Campaign ? s.stage : 99;
            var pool = w.enemies.Where(e => e.unlockStage <= stageForUnlocks).ToList();
            if (pool.Count == 0) pool = w.enemies;

            float power = s.power;
            int count;
            switch (s.mode)
            {
                case GameMode.TitanHunt:
                    count = s.daily ? 8 : 0; // the daily boss brings a guard
                    break;
                default:
                    count = 7 + waveIndex * 3 + Mathf.Min(6, s.stage * 2 / 3);
                    power *= 1f + waveIndex * 0.07f;
                    break;
            }
            count = Mathf.Min(Mathf.RoundToInt(count * DailyChallenge.EnemyCountMul(s)), 60);

            float t = 0.6f;
            for (int i = 0; i < count; i++)
            {
                var spec = PickEnemy(pool, waveIndex, i);
                plan.spawns.Add(new SpawnEntry { enemy = spec, delay = t, power = power });
                // spawn in small packs for a readable rhythm
                t += (i % 4 == 3) ? Random.Range(2.4f, 3.4f) : Random.Range(0.45f, 0.85f);
            }

            plan.hpPower = power;
            plan.damagePower = Mathf.Pow(power, 0.85f);
            AssignCampaignTraits(s, plan, waveIndex);
            if (s.daily) plan.modifiers = s.dailyRule;
            if (last || s.mode == GameMode.TitanHunt)
            {
                plan.hasBoss = true;
                bool realBoss = s.mode == GameMode.TitanHunt || s.IsWorldBossStage || (s.mode == GameMode.TowerOfGods && (s.floor + 1) % 5 == 0);
                if (realBoss)
                {
                    float bossPower = s.mode == GameMode.Campaign ? w.difficulty : power;
                    if (s.mode == GameMode.TitanHunt) bossPower = s.daily ? s.power : s.power * (1f + Profile.Data.titanHuntBest * 0.15f);
                    plan.spawns.Add(new SpawnEntry { boss = w.boss, delay = t + 1.5f, power = bossPower });
                }
                else
                {
                    var brute = pool.Where(e => e.archetype == EnemyArchetype.Brute).DefaultIfEmpty(pool[pool.Count - 1]).First();
                    plan.spawns.Add(new SpawnEntry { enemy = brute, champion = true, delay = t + 1.2f, power = power });
                }
            }
            return plan;
        }

        /// <summary>Stage number (0 = very first stage) from which a special enemy appears outside Endless.</summary>
        static readonly (EnemyTrait trait, int from)[] CampaignThreats =
        {
            (EnemyTrait.Shielded, 3), (EnemyTrait.Healer, 5), (EnemyTrait.Elite, 6), (EnemyTrait.Infiltrator, 8), (EnemyTrait.Wounding, 12), (EnemyTrait.ManaDrain, 16),
        };

        /// <summary>Special enemies arrive one kind at a time, so early stages teach them; later stages mix them.</summary>
        static void AssignCampaignTraits(BattleSetup s, WavePlan plan, int waveIndex)
        {
            if (s.mode == GameMode.TitanHunt) return;
            int n = s.mode == GameMode.TowerOfGods ? s.floor * 2 : s.mode == GameMode.DivineDungeon ? s.world * 10 + 8 : s.world * 10 + s.stage;
            foreach (var (trait, from) in CampaignThreats)
            {
                if (n < from || waveIndex == 0) continue;
                float c = Mathf.Lerp(0.04f, 0.11f, (n - from) / 40f);
                bool any = false;
                foreach (var e in plan.spawns) if (Random.value < c && EndlessDirector.Fits(e, trait)) { e.traits |= trait; any = true; }
                if (any || n != from) continue;
                var first = plan.spawns.Where(e => EndlessDirector.Fits(e, trait)).OrderBy(_ => Random.value).FirstOrDefault();
                if (first != null) first.traits |= trait;
            }
        }

        static EnemySpec PickEnemy(List<EnemySpec> pool, int wave, int i)
        {
            // Mix: grunts most common; brutes and shamans rarer and later.
            float r = Random.value;
            var grunts = pool.Where(e => e.archetype == EnemyArchetype.Grunt || e.archetype == EnemyArchetype.Runner || e.archetype == EnemyArchetype.Flyer).ToList();
            var ranged = pool.Where(e => e.archetype == EnemyArchetype.Archer || e.archetype == EnemyArchetype.Shaman).ToList();
            var brutes = pool.Where(e => e.archetype == EnemyArchetype.Brute).ToList();
            if (brutes.Count > 0 && wave >= 1 && r < 0.08f + wave * 0.02f) return brutes[Random.Range(0, brutes.Count)];
            if (ranged.Count > 0 && r < 0.38f) return ranged[Random.Range(0, ranged.Count)];
            if (grunts.Count > 0) return grunts[Random.Range(0, grunts.Count)];
            return pool[Random.Range(0, pool.Count)];
        }
    }
}
