#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Text;
using UnityEngine;

namespace OneGodArmy.Simulation
{
    /// <summary>Checks the Divine Progression rules on real battles (Play Mode, sandbox profile). Returns one line per rule.</summary>
    public static class RuleTests
    {
        static StringBuilder log;
        static int failed;
        const BindingFlags Priv = BindingFlags.NonPublic | BindingFlags.Instance;

        static void Check(string name, bool ok, string info = "")
        {
            if (!ok) failed++;
            log.AppendLine($"{(ok ? "PASS" : "FAIL")}  {name}{(info == "" ? "" : "  [" + info + "]")}");
        }

        static object Call(BattleManager bm, string m, params object[] a) => typeof(BattleManager).GetMethod(m, Priv).Invoke(bm, a);

        static BattleManager Start(GodId god, int level, out List<BlessingDefinition> offers)
        {
            BattleSimulator.Configure(Profile.BeginSandbox(), god, level, "balanced");
            var bm = BattleManager.Create();
            bm.manualStep = true;
            bm.Begin(BattleSetup.Endless());
            offers = new List<BlessingDefinition>();
            var l = offers;
            bm.BlessingOffered += o => { l.Clear(); l.AddRange(o); };
            return bm;
        }

        static void Run(BattleManager bm, float seconds) { for (float t = 0; t < seconds && bm.state != BattleManager.State.Blessing; t += 1f / 30f) bm.Step(1f / 30f); }

        static void End(BattleManager bm) { Object.DestroyImmediate(bm.gameObject); Profile.EndSandbox(); Time.timeScale = 1f; }

        static Unit Enemy(BattleManager bm) => bm.enemies.FirstOrDefault(e => e.Alive);

        public static string RunAll()
        {
            if (!Application.isPlaying) return "enter Play Mode first";
            if (BattleSimulator.Running) return "simulation running";
            log = new StringBuilder(); failed = 0;
            var seed = Random.state;
            Random.InitState(42);
            Fx.Suppressed = true;
            try
            {
                Progress();
                Combat();
                foreach (var g in new[] { GodId.Zeus, GodId.Hades, GodId.Poseidon }) Ultimate(g);
                Blessings();
                Capacity();
                Merges();
                Checkpoints();
                Equipment();
                Saves();
            }
            finally { Fx.Suppressed = false; Random.state = seed; if (Profile.InSandbox) Profile.EndSandbox(); Time.timeScale = 1f; }
            return $"{(failed == 0 ? "ALL PASSED" : failed + " FAILED")}\n{log}";
        }

        static void Progress()
        {
            var b = GameDatabase.Instance.config.balance;
            var p = new BattleProgress(b);
            p.Add(99.9f);
            Check("Battle Level starts at 1 and needs 100 XP", p.Level == 1 && p.Needed == 100);
            p.Add(0.2f);
            Check("100 XP gives Battle Level 2", p.Level == 2 && p.Pending == 1);
            p.Add(160 + 250);
            Check("Several level-ups are queued", p.Level == 4 && p.Pending == 3, "pending " + p.Pending);
            p.Add(1e6f);
            Check("No blessings after Battle Level 20", p.Level == 20 && p.Pending == 19 && p.Overflow > 0, $"level {p.Level}, pending {p.Pending}");
        }

        static void Combat()
        {
            var bm = Start(GodId.Zeus, 1, out var offers);
            Run(bm, 0.5f);
            Check("Ultimate starts at 0% and does not charge before the wave", bm.ultCharge == 0f);
            Run(bm, 3f);
            var e = Enemy(bm);
            float xp = bm.progress.TotalXp;
            float worth = e.xpValue;
            float charge = bm.ultCharge;
            Call(bm, "Die", e, null);
            float once = bm.progress.TotalXp - xp;
            Call(bm, "Die", e, null);
            Check("A kill pays its XP exactly once", Mathf.Approximately(once, worth) && Mathf.Approximately(bm.progress.TotalXp - xp, worth), $"{once} of {worth}");
            Check("A kill does not charge the Ultimate", bm.ultCharge == charge);

            Run(bm, 1f);
            e = Enemy(bm);
            e.traits |= EnemyTrait.Undying;
            xp = bm.progress.TotalXp;
            Call(bm, "Die", e, null);
            bool rose = e.Alive && bm.progress.TotalXp == xp;
            Call(bm, "Die", e, null);
            Check("Undying enemy rises once and pays XP only on its final death", rose && !e.Alive && bm.progress.TotalXp > xp);

            charge = bm.ultCharge; float mana = bm.mana, time = bm.elapsed;
            bm.progress.Add(100 + 160);
            Run(bm, 2f);
            Check("Level-up pauses the battle for the choice", bm.state == BattleManager.State.Blessing && Time.timeScale == 0f);
            Check("Three different blessings are offered", offers.Count == 3 && offers.Distinct().Count() == 3);
            var first = offers[0];
            bm.ChooseBlessing(first);
            Check("The second queued level-up is offered right after", bm.state == BattleManager.State.Blessing && bm.blessings.Count == 1);
            bm.ChooseBlessing(offers[0]);
            Check("The battle resumes after the last choice", bm.state == BattleManager.State.Fighting && Time.timeScale > 0f && bm.blessings.Count == 2);
            bm.ChooseBlessing(first);
            Check("A choice cannot be made twice", bm.blessings.Count == 2);

            bm.SetPaused(true);
            bool stopped = Time.timeScale == 0f;
            bm.SetPaused(false); bm.SetSpeed(2);
            bool fast = Time.timeScale == 2f;
            bm.SetSpeed(1);
            Check("Pause and battle speed set the time scale", stopped && fast && Time.timeScale == 1f);

            // permanent control and endless healing
            e = Enemy(bm);
            if (e != null)
            {
                e.maxHp = e.hp = 1e9f;
                float held = 0f, longest = 0f;
                for (int i = 0; i < 30 * 20; i++)
                {
                    e.AddStatus(StatusType.Stun, 2f, 1f);
                    bool was = e.Disabled;
                    foreach (var s in e.statuses) s.time -= 1f / 30f;
                    e.statuses.RemoveAll(s => s.time <= 0f);
                    e.TickLimits(1f / 30f, was);
                    held = e.Disabled ? held + 1f / 30f : 0f;
                    longest = Mathf.Max(longest, held);
                }
                Check("Stuns cannot hold an enemy forever", longest <= bm.Bal.maxHardControl + 0.2f, $"longest {longest:0.0}s");
            }
            var g = bm.god;
            g.hp = g.maxHp * 0.1f;
            float before = g.hp;
            for (int i = 0; i < 100; i++) bm.Heal(g, g.maxHp, false);
            Check("Healing is limited per moment", g.hp - before <= g.maxHp * (bm.Bal.godHealBurst + 0.001f), $"{(g.hp - before) / g.maxHp:P1} of max health");
            End(bm);

            bm = Start(GodId.Zeus, 1, out _);
            Check("A new battle starts with Level 1, no XP and no blessings", bm.progress.Level == 1 && bm.progress.TotalXp == 0f && bm.blessings.Count == 0);
            End(bm);
        }

        static void Ultimate(GodId god)
        {
            var bm = Start(god, 1, out _);
            bm.god.maxHp = bm.god.hp = 1e9f;
            Run(bm, 3f);
            foreach (var e in bm.enemies) e.maxHp = e.hp = 1e9f;
            float expect = god == GodId.Zeus ? 75f : god == GodId.Hades ? 90f : 80f;
            Check($"{god}: recharge is {expect}s", Mathf.Approximately(bm.UltCooldown, expect), bm.UltCooldown + "s");
            bm.ultCharge = 0f;
            float t = 0f;
            while (!bm.UltimateReady && t < 200f) { bm.Step(1f / 30f); t += 1f / 30f; if (bm.state == BattleManager.State.Blessing) break; }
            Check($"{god}: measured recharge in combat", Mathf.Abs(t - expect) < 1f, $"{t:0.0}s");

            foreach (var e in bm.enemies.Where(x => x.Alive).ToList()) e.ultDamageLeft = 0f;
            var boss = Enemy(bm);
            boss.isBoss = true; boss.maxHp = boss.hp = 1000f; boss.statuses.Clear();
            bm.god.damage = 1e5f;
            bool cast = bm.CastUltimate(), again = bm.CastUltimate();
            bm.ultCharge = 1f;
            bool early = bm.CastUltimate();
            bm.ultCharge = 0f;
            Check($"{god}: cannot be cast again while active", cast && !again && !early);
            float left = boss.ultDamageLeft;
            bool charged = false;
            for (int i = 0; i < 30 * 5; i++) { bool active = bm.UltimateActive; float c0 = bm.ultCharge; bm.Step(1f / 30f); if (active && bm.UltimateActive && bm.ultCharge > c0) charged = true; }
            Check($"{god}: no charging while active", !charged);
            Check($"{god}: boss loses at most 20% to one Ultimate", left <= 200.5f && boss.ultDamageLeft >= -0.5f, $"used {left - boss.ultDamageLeft:0} of 1000");
            if (god == GodId.Hades) Check("Hades: temporary army is limited to 6", bm.UltimateSummons <= 6 && bm.UltimateSummons > 0, bm.UltimateSummons + " alive");
            if (god == GodId.Hades)
            {
                Run(bm, bm.Bal.ultSummonLifetime + 1f);
                Check("Hades: temporary army fades", bm.UltimateSummons == 0);
            }
            End(bm);
        }

        static void Blessings()
        {
            var all = GameDatabase.Instance.blessings;
            float V(BlessingEffect e) { var b = all.First(x => x.effect == e); return b.value * 100 + b.maxStacks; }
            Check("Design caps (damage 8x5, health 10x5, attack speed 5x5, mana 5x4, ultimate 5x3, crit 3x5, lifesteal 2x5, reduction 4x5)",
                V(BlessingEffect.HeroDamagePct) == 805 && V(BlessingEffect.HeroHealthPct) == 1005 && V(BlessingEffect.AttackSpeedPct) == 505 && V(BlessingEffect.ManaRegenPct) == 504 &&
                V(BlessingEffect.UltChargePct) == 503 && V(BlessingEffect.CritChance) == 305 && V(BlessingEffect.Lifesteal) == 205 && V(BlessingEffect.DamageReduction) == 405);
            foreach (var g in new[] { GodId.Zeus, GodId.Hades, GodId.Poseidon })
            {
                var bm = Start(g, 50, out _);
                var st = bm.blessings;
                bool clean = true; int picks = 0;
                while (picks < 500)
                {
                    var o = st.RollOffers(all, g, bm.setup.deck, 3, true);
                    if (o.Count == 0) break;
                    if (o.Any(st.Maxed) || o.Distinct().Count() != o.Count) clean = false;
                    st.Add(o[0]); picks++;
                }
                bool over = st.All.Any(k => k.Value > k.Key.maxStacks);
                Check($"{g}: maxed blessings are never offered, no rank above its cap", clean && !over && picks < 500, picks + " picks until empty");
                Check($"{g}: ultimate cooldown reduction stays within 25%", bm.UltCooldownReduction <= 0.2501f, $"{bm.UltCooldownReduction:P0}");
                End(bm);
            }
        }

        static void Merges()
        {
            var db = GameDatabase.Instance; var b = db.config.balance;
            Check("Every hero learns a new ability at 2 and at 3 stars", db.AllHeroes.All(h => MergePowers.Evolved(h).Valid && MergePowers.Divine(h).Valid
                && MergePowers.Evolved(h).ability != h.ability && MergePowers.Divine(h).ability != h.ability && MergePowers.Divine(h).ability != MergePowers.Evolved(h).ability));
            var bm = Start(GodId.Zeus, 1, out _);
            Run(bm, 2f);
            bm.god.maxHp = bm.god.hp = 1e9f;
            for (int i = 0; i < 4; i++) { for (int c = 0; c < bm.cardCooldowns.Length; c++) bm.cardCooldowns[c] = 0f; bm.mana = 10f; bm.Summon(0); }
            foreach (var p in bm.players) p.spawning = false;
            var units = bm.players.Where(p => p.Alive && !p.isGod && !p.isSummon && p.hero == bm.setup.deck[0]).ToList();
            var h = bm.setup.deck[0];
            var one = units[0];
            Check("Card heroes have less health than before", Mathf.Abs(one.maxHp - h.health * Profile.HeroLevelMultiplier(one.heroLevel) * b.heroHealth) < 1f && b.heroHealth < 1f, $"{one.maxHp:0} of {h.health:0}");
            Check("A 1-star hero has no second ability yet", one.secondary == HeroAbility.None && one.divine == HeroAbility.None);
            bool m1 = units.Count >= 4 && bm.Merge(units[0], units[1]) && bm.Merge(units[2], units[3]);
            Check("A 2-star merge teaches the second ability", m1 && units[0].stars == 2 && units[0].secondary == MergePowers.Evolved(h).ability, units[0].secondary.ToString());
            bool m2 = m1 && bm.Merge(units[0], units[2]);
            Check("A 3-star merge adds the Divine power", m2 && units[0].stars == 3 && units[0].divine == MergePowers.Divine(h).ability && units[0].secondary == MergePowers.Evolved(h).ability, units[0].divine.ToString());
            End(bm);
            Check("Temporary summons are weaker than before", b.summonHealth < 0.6f, b.summonHealth.ToString("0.00"));
        }

        static void Checkpoints()
        {
            Check("Endless checkpoints open 5 waves after them", BattleSetup.EndlessCheckpoints(0).SequenceEqual(new[] { 1 }) && BattleSetup.EndlessCheckpoints(24).SequenceEqual(new[] { 1, 11 }) && BattleSetup.EndlessCheckpoints(25).SequenceEqual(new[] { 1, 11, 21 }));
            BattleSimulator.Configure(Profile.BeginSandbox(), GodId.Zeus, 20, "balanced");
            var bm = BattleManager.Create();
            bm.manualStep = true;
            bm.Begin(BattleSetup.Endless(21));
            float mana = bm.mana;
            bm.BlessingOffered += o => bm.ChooseBlessing(o[0]); // the skipped waves' blessings are picked first
            for (int i = 0; i < 40 && bm.wave == 0; i++) Run(bm, 0.25f);
            Check("A checkpoint start begins at its wave with full mana and Battle XP", bm.wave == 20 && mana >= GameDatabase.Instance.config.maxMana - 0.01f && bm.progress.Level >= 8, $"wave {bm.wave + 1}, level {bm.progress.Level}");
            Run(bm, 4f);
            Check("A checkpoint gives calm seconds before its first enemies", !bm.enemies.Any(e => e.Alive), bm.enemies.Count + " enemies");
            End(bm);
        }

        static void Equipment()
        {
            BattleSimulator.Configure(Profile.BeginSandbox(), GodId.Zeus, 10, "balanced");
            var gp = Profile.God(GodId.Zeus);
            float before = Profile.GodStatMultiplier(gp, false);
            var w = Gear.Add(GearSlot.Weapon, 0, Rarity.Rare);
            Check("A new item fills an empty slot", Gear.IsEquipped(w));
            Check("An equipped weapon raises god damage", Profile.GodStatMultiplier(gp, false) > before * 1.03f, $"{before:0.00} -> {Profile.GodStatMultiplier(gp, false):0.00}");
            Gear.Add(GearSlot.Weapon, 1, Rarity.Rare); Gear.Add(GearSlot.Weapon, 2, Rarity.Rare);
            var m = Gear.Merge(w);
            Check("Three items of a slot and rarity merge into one of the next rarity, still equipped",
                m != null && m.rarity == Rarity.SuperRare && Gear.IsEquipped(m) && Profile.Data.gear.Count == 1, Profile.Data.gear.Count + " items");
            float armyHp = Gear.Bonus(GearStat.ArmyHealth);
            Gear.Add(GearSlot.Helmet, 0, Rarity.Rare); Gear.Add(GearSlot.Armor, 1, Rarity.Rare);
            Gear.Equip(Gear.Add(GearSlot.Armor, 0, Rarity.Rare));
            Check("Two pieces of a set add the set bonus", Gear.SetWorn(0) >= 2 && Gear.Bonus(GearStat.ArmyHealth) >= armyHp + 0.08f + 0.039f, $"worn {Gear.SetWorn(0)}");
            var u = Gear.GrantUnique(7);
            var bs = new BlessingState();
            Gear.ApplyUniques(bs);
            Check("A boss unique is given once and its power works in battle", u != null && Gear.GrantUnique(7) == null && bs.Has(BlessingEffect.GodRevive) && bs.Count == 0);
            Check("An expedition sends the best free heroes and pays when back", ExpeditionCheck());
            Check("Talents: a god level gives a point, learning adds the bonus, deep talents wait for the branch, reset refunds", TalentCheck());
            Profile.EndSandbox();
        }

        static bool TalentCheck()
        {
            var t = Talents.Instance;
            var g = Profile.God(GodId.Zeus);
            g.level = 10;
            t.Reset(GodId.Zeus);
            if (t.PointsAvailable(GodId.Zeus) != 9) return false;
            if (t.Learn(GodId.Zeus, "god_hp")) return false; // tier 1 still closed
            for (int i = 0; i < 4; i++) t.Learn(GodId.Zeus, "god_dmg");
            if (!Mathf.Approximately(ProgressionBonuses.Get(GodId.Zeus, MetaStat.GodDamagePct), 12f)) return false;
            if (!t.Learn(GodId.Zeus, "god_hp")) return false;
            bool closedOk = !t.Learn(GodId.Zeus, "start_mana"); // ARMY has no points yet: its third talent is closed
            var bs = new BlessingState();
            t.ApplyEffects(GodId.Zeus, bs);
            closedOk &= !bs.Has(BlessingEffect.StartMana);
            t.Reset(GodId.Zeus);
            return closedOk && t.PointsAvailable(GodId.Zeus) == 9 && ProgressionBonuses.Get(GodId.Zeus, MetaStat.GodDamagePct) == 0f;
        }

        static bool ExpeditionCheck()
        {
            if (!Expeditions.Send(2) || Expeditions.Send(2)) return false;
            var run = Expeditions.Running(2);
            if (run.heroes.Count == 0 || Expeditions.Claim(2).gold != 0) return false; // not back yet
            run.endTicks = System.DateTime.UtcNow.AddSeconds(-1).Ticks;
            int gold = Profile.Data.gold;
            var loot = Expeditions.Claim(2);
            return loot.gold > 0 && Profile.Data.gold == gold + loot.gold && Expeditions.Running(2) == null && loot.gear != null;
        }

        static void Capacity()
        {
            var cfg = GameDatabase.Instance.config;
            Check("Army Capacity is 6 at god level 1 and 16 at level 50", cfg.ArmyCapacity(1) == 6 && cfg.ArmyCapacity(50) == 16);
            var bm = Start(GodId.Zeus, 1, out _);
            Check("Every hero takes one place, whatever its rarity", GameDatabase.Instance.AllHeroes.All(h => bm.CardCapacity(h) == Mathf.Max(1, h.unitsPerSummon)), GameDatabase.Instance.AllHeroes.Count() + " heroes");
            Run(bm, 2f);
            bm.god.maxHp = bm.god.hp = 1e9f;
            int max = 0;
            for (int i = 0; i < 12; i++)
            {
                for (int c = 0; c < bm.cardCooldowns.Length; c++) bm.cardCooldowns[c] = 0f;
                bm.mana = 10f;
                bm.Summon(0);
                max = Mathf.Max(max, bm.UsedCapacity);
            }
            Check("The army never exceeds its capacity", max == 6 && bm.UsedCapacity == 6, max + "/6");
            bm.cardCooldowns[0] = 0f; bm.mana = 10f;
            bool ok = bm.Summon(0);
            Check("A refused summon costs no mana and no cooldown", !ok && bm.mana == 10f && bm.cardCooldowns[0] == 0f && bm.CheckSummon(0) == BattleManager.SummonBlock.Capacity);
            foreach (var p in bm.players) p.spawning = false;
            var pair = bm.MergeablePairs().FirstOrDefault();
            bool merged = pair.Item1 != null && bm.Merge(pair.Item1, pair.Item2);
            Check("Merging two units frees the capacity of one", merged && bm.UsedCapacity == 5, bm.UsedCapacity + "/6");
            var hero = bm.players.First(p => p.Alive && !p.isGod);
            hero.reviveAvailable = false; hero.resurrected = true;
            Call(bm, "Die", hero, null);
            Check("A dead unit frees its capacity", bm.UsedCapacity == 4, bm.UsedCapacity + "/6");
            End(bm);

            bm = Start(GodId.Hades, 1, out _);
            Run(bm, 3f);
            for (int i = 0; i < 40; i++)
                if (bm.Minions < bm.MaxMinions) typeof(BattleManager).GetMethod("SpawnSummon", Priv).Invoke(bm, new object[] { null, Vector2.zero, 1f, SummonPool.Minion });
            Check("Temporary summons use no capacity", bm.Minions == bm.MaxMinions && bm.UsedCapacity == 0, bm.Minions + " minions");
            End(bm);
        }

        static void Saves()
        {
            var d = JsonUtility.FromJson<SaveData>("{\"version\":1,\"gold\":777,\"endlessBestWave\":34,\"towerFloor\":3}");
            SaveSystem.Migrate(d);
            Check("Old saves are migrated without losing anything", d.version == 2 && d.gold == 777 && d.towerFloor == 3 && d.endlessBestWave == 0 && d.endlessBestWaveLegacy == 34);
            SaveSystem.Migrate(d);
            Check("Migration runs only once", d.endlessBestWaveLegacy == 34);
        }
    }
}
#endif
