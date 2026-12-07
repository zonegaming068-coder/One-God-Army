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

        public WorldDefinition World => GameDatabase.Instance.World(world);
        public bool IsWorldBossStage => mode == GameMode.Campaign && stage == World.stageCount - 1;

        public string Title => mode switch
        {
            GameMode.Campaign => $"{World.displayName} {world + 1}-{stage + 1}",
            GameMode.EndlessSurvival => "Endless Survival",
            GameMode.TitanHunt => $"Titan Hunt: {World.boss.displayName}",
            GameMode.TowerOfGods => $"Tower of Gods - Floor {floor + 1}",
            GameMode.DivineDungeon => "Divine Dungeon",
            _ => "Battle",
        };

        public static BattleSetup Campaign(int world, int stage)
        {
            var db = GameDatabase.Instance;
            var w = db.World(world);
            var s = new BattleSetup { mode = GameMode.Campaign, world = world, stage = stage, god = Profile.Data.selectedGod };
            s.power = w.difficulty * (1f + stage * 0.11f);
            s.waveCount = db.config.campaignWaves + (stage >= 5 ? 1 : 0);
            s.FillDeck();
            return s;
        }

        public static BattleSetup Endless()
        {
            var s = new BattleSetup { mode = GameMode.EndlessSurvival, god = Profile.Data.selectedGod, world = 0, endless = true, waveCount = 9999, power = 1f };
            s.FillDeck();
            return s;
        }

        public static BattleSetup TitanHunt(int world)
        {
            var s = new BattleSetup { mode = GameMode.TitanHunt, god = Profile.Data.selectedGod, world = world, waveCount = 1 };
            s.power = GameDatabase.Instance.World(world).difficulty * 1.2f;
            s.FillDeck();
            return s;
        }

        public static BattleSetup Tower(int floor)
        {
            var s = new BattleSetup { mode = GameMode.TowerOfGods, god = Profile.Data.selectedGod, floor = floor, waveCount = 3 };
            s.world = Mathf.Min(floor / 5, GameDatabase.Instance.worlds.Count - 1);
            s.power = 1f + floor * 0.28f;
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
    }

    public class WavePlan
    {
        public List<SpawnEntry> spawns = new List<SpawnEntry>();
        public bool hasBoss;
    }

    public static class WaveDirector
    {
        public static WavePlan Build(BattleSetup s, int waveIndex)
        {
            var plan = new WavePlan();
            var w = s.World;
            bool last = !s.endless && waveIndex == s.waveCount - 1;
            int stageForUnlocks = s.mode == GameMode.Campaign ? s.stage : 99;
            var pool = w.enemies.Where(e => e.unlockStage <= stageForUnlocks).ToList();
            if (pool.Count == 0) pool = w.enemies;

            float power = s.power;
            int count;
            switch (s.mode)
            {
                case GameMode.EndlessSurvival:
                    power = 1f + waveIndex * 0.14f + Mathf.Pow(waveIndex, 1.35f) * 0.02f;
                    count = 6 + waveIndex * 2;
                    w = GameDatabase.Instance.World(Mathf.Min(waveIndex / 10, GameDatabase.Instance.worlds.Count - 1));
                    pool = w.enemies;
                    break;
                case GameMode.TitanHunt:
                    count = 0;
                    break;
                default:
                    count = 8 + waveIndex * 4 + Mathf.Min(10, s.stage);
                    power *= 1f + waveIndex * 0.1f;
                    break;
            }
            count = Mathf.Min(count, 40);

            float t = 0.6f;
            for (int i = 0; i < count; i++)
            {
                var spec = PickEnemy(pool, waveIndex, i);
                plan.spawns.Add(new SpawnEntry { enemy = spec, delay = t, power = power });
                // spawn in small packs for a readable rhythm
                t += (i % 4 == 3) ? Random.Range(2.4f, 3.4f) : Random.Range(0.45f, 0.85f);
            }

            bool endlessBoss = s.endless && (waveIndex + 1) % 10 == 0;
            if (last || endlessBoss || s.mode == GameMode.TitanHunt)
            {
                plan.hasBoss = true;
                bool realBoss = s.mode == GameMode.TitanHunt || endlessBoss || s.IsWorldBossStage || (s.mode == GameMode.TowerOfGods && (s.floor + 1) % 5 == 0);
                if (realBoss)
                {
                    float bossPower = s.mode == GameMode.Campaign ? w.difficulty : power;
                    if (s.mode == GameMode.TitanHunt) bossPower = s.power * (1f + Profile.Data.titanHuntBest * 0.15f);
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
