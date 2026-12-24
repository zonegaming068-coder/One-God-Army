using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Random = UnityEngine.Random;

namespace OneGodArmy
{
    [Flags]
    public enum EnemyTrait { None = 0, Elite = 1, Shielded = 2, Healer = 4, Wounding = 8, ManaDrain = 16, Infiltrator = 32, Undying = 64 }

    [Flags]
    public enum WaveModifier { None = 0, BloodMoon = 1, ManaCurse = 2, DivineSilence = 4, UndeadLegion = 8, TitanInvasion = 16, Apocalypse = 32 }

    public enum Formation { Line, Wedge, ShieldWall, Pincer, Swarm }

    public static class WaveInfo
    {
        public static readonly EnemyTrait[] Traits = { EnemyTrait.Shielded, EnemyTrait.Healer, EnemyTrait.Wounding, EnemyTrait.ManaDrain, EnemyTrait.Infiltrator, EnemyTrait.Undying };

        public static string Name(WaveModifier m) => m switch
        {
            WaveModifier.BloodMoon => "BLOOD MOON", WaveModifier.ManaCurse => "MANA CURSE", WaveModifier.DivineSilence => "DIVINE SILENCE",
            WaveModifier.UndeadLegion => "UNDEAD LEGION", WaveModifier.TitanInvasion => "TITAN INVASION", WaveModifier.Apocalypse => "APOCALYPSE", _ => "",
        };

        public static string Describe(WaveModifier m, float strength)
        {
            var b = GameDatabase.Instance.config.balance;
            string P(float v) => Mathf.RoundToInt(v * strength * 100f) + "%";
            return m switch
            {
                WaveModifier.BloodMoon => $"Enemies attack {P(b.bloodMoonAttackSpeed)} faster",
                WaveModifier.ManaCurse => $"Mana regeneration -{P(b.manaCurse)}",
                WaveModifier.DivineSilence => $"Ultimate charges {P(b.divineSilence)} slower",
                WaveModifier.UndeadLegion => $"{P(b.undeadLegionChance)} of enemies rise once after death",
                WaveModifier.TitanInvasion => "Several bosses attack together",
                _ => "",
            };
        }

        public static Color Tint(WaveModifier m) => m switch
        {
            WaveModifier.BloodMoon => new Color(1f, 0.28f, 0.25f), WaveModifier.ManaCurse => new Color(0.75f, 0.4f, 1f), WaveModifier.DivineSilence => new Color(0.65f, 0.75f, 0.95f),
            WaveModifier.UndeadLegion => new Color(0.4f, 1f, 0.6f), WaveModifier.TitanInvasion => new Color(1f, 0.6f, 0.2f), _ => new Color(1f, 0.35f, 0.15f),
        };

        /// <summary>The single modifiers contained in a combination, for display.</summary>
        public static IEnumerable<WaveModifier> Split(WaveModifier m)
        {
            foreach (WaveModifier x in Enum.GetValues(typeof(WaveModifier)))
                if (x != WaveModifier.None && x != WaveModifier.Apocalypse && (m & x) != 0) yield return x;
        }

        public static string Title(WaveModifier m) => (m & WaveModifier.Apocalypse) != 0 ? "APOCALYPSE" : string.Join(" + ", Split(m).Select(Name));

        public static (string title, string hint, Color color) Trait(EnemyTrait t) => t switch
        {
            EnemyTrait.Elite => ("ELITE", "Much tougher, worth three times the Battle XP", new Color(1f, 0.8f, 0.2f)),
            EnemyTrait.Shielded => ("SHIELDED", "Break the shield first: burst damage works best", new Color(0.45f, 0.8f, 1f)),
            EnemyTrait.Healer => ("HEALER", "Keeps the others alive: take it down first", new Color(0.4f, 1f, 0.5f)),
            EnemyTrait.Wounding => ("WOUNDING", "Its hits weaken healing: do not rely on sustain", new Color(1f, 0.35f, 0.45f)),
            EnemyTrait.ManaDrain => ("MANA DRAINER", "Slows your mana while it lives", new Color(0.8f, 0.45f, 1f)),
            EnemyTrait.Infiltrator => ("INFILTRATOR", "Runs past the front line: guard your ranged heroes", new Color(1f, 0.6f, 0.2f)),
            EnemyTrait.Undying => ("UNDYING", "Rises once after death", new Color(0.65f, 1f, 0.75f)),
            _ => ("", "", Color.white),
        };
    }

    /// <summary>Builds Endless waves: scaling, enemy mix from several worlds, squads in formation, special enemies, modifiers and bosses.</summary>
    public static class EndlessDirector
    {
        /// <summary>Modifiers of a wave (index from 0). Known in advance so they can be announced.</summary>
        public static WaveModifier ModifiersFor(int waveIndex)
        {
            int w = waveIndex + 1;
            if (w < 5) return WaveModifier.None;
            if (w <= 30)
            {
                return w switch
                {
                    5 => WaveModifier.BloodMoon, 10 => WaveModifier.ManaCurse, 15 => WaveModifier.DivineSilence, 20 => WaveModifier.UndeadLegion, 25 => WaveModifier.TitanInvasion,
                    30 => WaveModifier.Apocalypse | WaveModifier.BloodMoon | WaveModifier.ManaCurse | WaveModifier.UndeadLegion | WaveModifier.TitanInvasion, _ => WaveModifier.None,
                };
            }
            // After wave 30: fixed escalating rotation (same for every run, so it can be learned).
            var single = new[] { WaveModifier.BloodMoon, WaveModifier.ManaCurse, WaveModifier.DivineSilence, WaveModifier.UndeadLegion };
            if (w % 10 == 0) return WaveModifier.Apocalypse | WaveModifier.BloodMoon | WaveModifier.ManaCurse | WaveModifier.DivineSilence | WaveModifier.UndeadLegion | WaveModifier.TitanInvasion;
            if (w % 5 == 0) return WaveModifier.TitanInvasion | single[w / 5 % 4] | single[(w / 5 + 1) % 4];
            if (w >= 45 && w % 2 == 1) return single[w / 2 % 4] | (w >= 60 ? single[(w / 2 + 2) % 4] : WaveModifier.None);
            return w % 3 == 0 ? single[w / 3 % 4] : WaveModifier.None;
        }

        /// <summary>1 for single modifiers; combinations start weaker and grow with the wave, capped at 1.4.</summary>
        public static float StrengthFor(int waveIndex)
        {
            var b = GameDatabase.Instance.config.balance;
            int w = waveIndex + 1;
            if (w < 30 || Split(ModifiersFor(waveIndex)) < 2) return 1f;
            return Mathf.Min(1.4f, b.apocalypseStrength + (w - 30) * 0.015f);
        }

        static int Split(WaveModifier m) => WaveInfo.Split(m).Count();

        /// <summary>World enemies differ in base stats; Endless divides that out so its own curve is the only scaling.</summary>
        static (float hp, float dmg) WorldScale(WorldDefinition w)
        {
            var w0 = GameDatabase.Instance.worlds[0];
            float Avg(WorldDefinition x, Func<EnemySpec, float> f) => x.enemies.Where(e => e.archetype == EnemyArchetype.Grunt || e.archetype == EnemyArchetype.Archer || e.archetype == EnemyArchetype.Brute).Average(f);
            return (Avg(w0, e => e.health) / Avg(w, e => e.health), Avg(w0, e => e.damage) / Avg(w, e => e.damage));
        }

        public static WavePlan Build(int waveIndex)
        {
            var db = GameDatabase.Instance;
            var b = db.config.balance;
            int wave = waveIndex + 1;
            var plan = new WavePlan { modifiers = ModifiersFor(waveIndex), modifierStrength = StrengthFor(waveIndex) };
            float hp = b.EndlessHp(waveIndex), dmg = b.EndlessDamage(waveIndex);
            plan.hpPower = hp; plan.damagePower = dmg;
            float xp = 1f + b.xpPerEndlessWave * waveIndex;

            // Enemy diversity: the current world plus its neighbours.
            int tier = Mathf.Min(db.worlds.Count - 1, waveIndex / 6);
            var worlds = new List<WorldDefinition> { db.worlds[tier] };
            if (wave >= 4 && tier > 0) worlds.Add(db.worlds[tier - 1]);
            if (wave >= 6 && tier < db.worlds.Count - 1) worlds.Add(db.worlds[tier + 1]);
            plan.world = db.worlds[tier];

            int count = Mathf.Min(b.endlessMaxCount, Mathf.RoundToInt(b.endlessBaseCount + waveIndex * b.endlessCountPerWave));
            bool bossWave = wave % 10 == 0 || (plan.modifiers & WaveModifier.TitanInvasion) != 0;
            if (bossWave) count = Mathf.RoundToInt(count * 0.7f);

            float t = 0.6f;
            int left = count, squadIndex = 0;
            while (left > 0)
            {
                int size = Mathf.Min(left, Random.Range(4, 6 + Mathf.Min(3, wave / 10)));
                if (left - size == 1) size++;
                var formation = PickFormation(wave);
                var world = worlds[squadIndex == 0 ? 0 : Random.Range(0, worlds.Count)];
                BuildSquad(plan, world, formation, size, t, wave, hp, dmg, xp);
                left -= size;
                squadIndex++;
                t += Mathf.Max(b.squadGapMin, b.squadGap - wave * b.squadGapPerWave) + size * 0.15f;
            }
            AssignTraits(plan, wave, b);

            if (bossWave)
            {
                plan.hasBoss = true;
                int bosses = (plan.modifiers & WaveModifier.TitanInvasion) == 0 ? 1 : wave >= 50 ? 3 : 2;
                for (int i = 0; i < bosses; i++)
                {
                    var w = db.worlds[(tier + i) % db.worlds.Count];
                    float k = db.worlds[0].boss.health / w.boss.health, kd = db.worlds[0].boss.damage / w.boss.damage;
                    float share = (bosses == 1 ? 1f : 0.7f) * Mathf.Lerp(1f, b.endlessBossShareLate, (wave - 10) / 30f);
                    plan.spawns.Add(new SpawnEntry { boss = w.boss, delay = t * 0.5f + 2f + i * 5f, power = hp * k * share, damagePower = dmg * kd * share, xpMult = xp, pos = new Vector2(bosses == 1 ? 0 : (i - (bosses - 1) * 0.5f) * 0.9f, 0) });
                }
            }
            plan.spawns = plan.spawns.OrderBy(s => s.delay).ToList();
            return plan;
        }

        static Formation PickFormation(int wave)
        {
            var f = new List<Formation> { Formation.Line };
            if (wave >= 3) f.Add(Formation.Wedge);
            if (wave >= 4) f.Add(Formation.ShieldWall);
            if (wave >= 6) f.Add(Formation.Pincer);
            if (wave >= 8) f.Add(Formation.Swarm);
            return f[Random.Range(0, f.Count)];
        }

        static void BuildSquad(WavePlan plan, WorldDefinition world, Formation f, int size, float t, int wave, float hp, float dmg, float xp)
        {
            List<EnemySpec> Of(params EnemyArchetype[] a) { var l = world.enemies.Where(e => a.Contains(e.archetype)).ToList(); return l.Count > 0 ? l : world.enemies; }
            var melee = Of(EnemyArchetype.Grunt);
            var fast = Of(EnemyArchetype.Runner, EnemyArchetype.Flyer);
            var ranged = Of(EnemyArchetype.Archer, EnemyArchetype.Shaman);
            var brutes = Of(EnemyArchetype.Brute);
            EnemySpec Any(List<EnemySpec> l) => l[Random.Range(0, l.Count)];
            var scale = WorldScale(world);
            float cx = Random.Range(-0.35f, 0.35f);
            for (int i = 0; i < size; i++)
            {
                float k = size == 1 ? 0f : i / (float)(size - 1) * 2f - 1f;
                EnemySpec spec; Vector2 p;
                switch (f)
                {
                    case Formation.Wedge:
                        spec = i == size / 2 && wave >= 4 ? Any(brutes) : Any(melee);
                        p = new Vector2(cx + k * 0.45f, Mathf.Abs(k) * 1.6f);
                        break;
                    case Formation.ShieldWall:
                    {
                        bool front = i < (size + 1) / 2;
                        spec = front ? (i == 0 ? Any(brutes) : Any(melee)) : Any(ranged);
                        int n = front ? (size + 1) / 2 : size / 2, idx = front ? i : i - (size + 1) / 2;
                        p = new Vector2(cx + (n == 1 ? 0 : (idx / (float)(n - 1) * 2f - 1f) * 0.4f), front ? 0f : 1.7f);
                        break;
                    }
                    case Formation.Pincer:
                        spec = i % 3 == 2 ? Any(ranged) : Any(fast);
                        p = new Vector2((i % 2 == 0 ? -1f : 1f) * 0.85f, i / 2 * 0.8f);
                        break;
                    case Formation.Swarm:
                        spec = Any(fast);
                        p = new Vector2(cx + Random.Range(-0.4f, 0.4f), Random.Range(0f, 1.6f));
                        break;
                    default:
                        spec = Random.value < 0.3f ? Any(ranged) : wave >= 3 && Random.value < 0.1f ? Any(brutes) : Any(melee);
                        p = new Vector2(cx * 0.5f + k * 0.65f, spec.archetype == EnemyArchetype.Archer ? 1.2f : 0f);
                        break;
                }
                plan.spawns.Add(new SpawnEntry { enemy = spec, delay = t + p.y * 0.1f, power = hp * scale.hp, damagePower = dmg * scale.dmg, xpMult = xp, pos = new Vector2(Mathf.Clamp(p.x, -1f, 1f), p.y) });
            }
        }

        static void AssignTraits(WavePlan plan, int wave, BalanceConfig b)
        {
            // first wave each special enemy can appear on, and its chance per enemy there / at wave +20
            void Roll(EnemyTrait t, int from, float a, float z)
            {
                if (wave < from) return;
                float c = Mathf.Lerp(a, z, (wave - from) / 20f);
                bool any = false;
                foreach (var s in plan.spawns) if (s.enemy != null && Random.value < c && Fits(s, t)) { s.traits |= t; any = true; }
                if (any || wave != from) return;
                var first = plan.spawns.Where(s => s.enemy != null && Fits(s, t)).OrderBy(_ => Random.value).FirstOrDefault();
                if (first != null) first.traits |= t; // every new threat is really met on its first wave
            }
            Roll(EnemyTrait.Elite, 3, 0.05f, 0.16f);
            Roll(EnemyTrait.Shielded, 4, 0.1f, 0.22f);
            Roll(EnemyTrait.Healer, 6, 0.06f, 0.12f);
            Roll(EnemyTrait.Infiltrator, 7, 0.07f, 0.16f);
            Roll(EnemyTrait.Wounding, 8, 0.08f, 0.18f);
            Roll(EnemyTrait.ManaDrain, 9, 0.05f, 0.1f);
            if ((plan.modifiers & WaveModifier.UndeadLegion) != 0)
                foreach (var s in plan.spawns) if (s.enemy != null && Random.value < b.undeadLegionChance * plan.modifierStrength) s.traits |= EnemyTrait.Undying;
        }

        /// <summary>At most one special role per enemy (Elite and Undying combine with it), and only where it can be read.</summary>
        public static bool Fits(SpawnEntry s, EnemyTrait t)
        {
            const EnemyTrait roles = EnemyTrait.Shielded | EnemyTrait.Healer | EnemyTrait.Wounding | EnemyTrait.ManaDrain | EnemyTrait.Infiltrator;
            if (t == EnemyTrait.Elite) return (s.traits & EnemyTrait.Elite) == 0;
            if ((s.traits & roles) != 0) return false;
            var a = s.enemy.archetype;
            return t switch
            {
                EnemyTrait.Healer or EnemyTrait.ManaDrain => a == EnemyArchetype.Shaman || a == EnemyArchetype.Archer,
                EnemyTrait.Infiltrator => a == EnemyArchetype.Grunt || a == EnemyArchetype.Runner || a == EnemyArchetype.Flyer,
                EnemyTrait.Shielded => a == EnemyArchetype.Grunt || a == EnemyArchetype.Brute,
                _ => true,
            };
        }
    }
}
