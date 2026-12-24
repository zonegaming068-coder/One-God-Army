#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using UnityEngine;

namespace OneGodArmy.Simulation
{
    public class SimJob
    {
        public string label = "";
        public GameMode mode = GameMode.EndlessSurvival;
        public GodId god = GodId.Zeus;
        public int godLevel = 1;
        /// <summary>0 = HeroLevelFor(godLevel).</summary>
        public int heroLevel;
        public int world, stage;
        public BotSkill skill = BotSkill.Skilled;
        /// <summary>"balanced" (default deck for the level), "rares", "legendaries".</summary>
        public string army = "balanced";
        public int seed = 1;
        public int maxWave = 90;
        public float maxMinutes = 45f;
        /// <summary>Endless: wave to start from (a checkpoint).</summary>
        public int startWave = 1;
    }

    /// <summary>
    /// Automated balance tests: plays real battles (the real BattleManager, AI, abilities and blessings) as fast as the
    /// machine allows on a sandbox profile. Effects are off and nothing is written to the player's save.
    /// Usage (Play Mode): BattleSimulator.Run("tag", jobs). Results: Logs/BattleSim/tag.csv and <see cref="Status"/>.
    /// </summary>
    public class BattleSimulator : MonoBehaviour
    {
        static BattleSimulator inst;
        public static string Status { get; private set; } = "idle";
        public static bool Running => inst != null;
        /// <summary>Simulation step: 30 Hz, i.e. the step of a battle running at 30 FPS.</summary>
        public const float Dt = 1f / 30f;
        const float FrameBudget = 0.25f;

        public static string Run(string tag, IEnumerable<SimJob> jobs)
        {
            if (!Application.isPlaying) return "enter Play Mode first";
            if (Running) return "busy: " + Status;
            inst = new GameObject("[BattleSimulator]").AddComponent<BattleSimulator>();
            inst.StartCoroutine(inst.Main(tag, jobs.ToList()));
            return "started";
        }

        /// <summary>Endless matrix: every god x level x seed.</summary>
        public static string Endless(string tag, string gods, string levels, int seeds, BotSkill skill = BotSkill.Skilled, string army = "balanced")
        {
            var jobs = new List<SimJob>();
            foreach (var l in levels.Split(','))
                foreach (var g in gods.Split(','))
                    for (int s = 1; s <= seeds; s++)
                        jobs.Add(new SimJob { god = (GodId)System.Enum.Parse(typeof(GodId), g), godLevel = int.Parse(l), seed = s, skill = skill, army = army });
            return Run(tag, jobs);
        }

        /// <summary>Campaign at the reference progression of each stage. levelScale below 1 = an under-upgraded player.</summary>
        public static string Campaign(string tag, string gods, string stages, BotSkill skill = BotSkill.Skilled, float levelScale = 1f)
        {
            var jobs = new List<SimJob>();
            foreach (var st in stages.Split(','))
                foreach (var g in gods.Split(','))
                {
                    int n = int.Parse(st);
                    var r = CombatPower.ReferenceLevels(n / 10, n % 10);
                    jobs.Add(new SimJob { mode = GameMode.Campaign, god = (GodId)System.Enum.Parse(typeof(GodId), g), world = n / 10, stage = n % 10, skill = skill,
                        godLevel = Mathf.Max(1, Mathf.RoundToInt(r.god * levelScale)), heroLevel = Mathf.Max(1, Mathf.RoundToInt(r.hero * levelScale)), seed = n + 1 });
                }
            return Run(tag, jobs);
        }

        // ------------------------------------------------------------ sandbox profile

        /// <summary>Hero level an "appropriately upgraded" army has at this god level.</summary>
        public static int HeroLevelFor(int godLevel) => Mathf.Clamp(Mathf.RoundToInt(Mathf.Lerp(1, 15, Mathf.Pow((godLevel - 1) / 49f, 0.75f))), 1, 15);

        public static void Configure(SaveData d, GodId god, int godLevel, string army, int heroLevel = 0)
        {
            d.selectedGod = god;
            var gp = Profile.God(god);
            gp.unlocked = true; gp.level = godLevel;
            gp.mastery = Mathf.Min(20, godLevel * 2 / 5);
            gp.activeLevel = gp.ultimateLevel = Mathf.Clamp(1 + godLevel / 6, 1, 10);
            var def = GameDatabase.Instance.God(god);
            var deck = Profile.Deck(god);
            deck.heroes.Clear();
            int hl = heroLevel > 0 ? heroLevel : HeroLevelFor(godLevel);
            var byR = def.heroes.GroupBy(h => h.rarity).ToDictionary(g => g.Key, g => g.ToList());
            List<HeroDefinition> H(params (Rarity r, int i)[] p) => p.Select(x => byR[x.r][x.i]).ToList();
            List<HeroDefinition> picks;
            if (army == "rares") picks = H((Rarity.Rare, 0), (Rarity.Rare, 1), (Rarity.SuperRare, 0), (Rarity.SuperRare, 1));
            else if (army == "legendaries") picks = H((Rarity.Legendary, 0), (Rarity.Legendary, 1), (Rarity.Mythic, 0), (Rarity.Mythic, 1));
            else if (godLevel < 4) picks = H((Rarity.Rare, 0), (Rarity.Rare, 1), (Rarity.SuperRare, 0));
            else if (godLevel < 8) picks = H((Rarity.Rare, 0), (Rarity.Rare, 1), (Rarity.SuperRare, 0), (Rarity.SuperRare, 1), (Rarity.Epic, 0), (Rarity.Epic, 1));
            else if (godLevel < 18) picks = H((Rarity.Rare, 0), (Rarity.Rare, 1), (Rarity.SuperRare, 0), (Rarity.Epic, 0), (Rarity.Epic, 1), (Rarity.Mythic, 0));
            else picks = H((Rarity.Rare, 0), (Rarity.Rare, 1), (Rarity.SuperRare, 0), (Rarity.Epic, 1), (Rarity.Mythic, 1), (Rarity.Legendary, 0));
            foreach (var h in picks)
            {
                var hp = Profile.Hero(h.id);
                hp.unlocked = true; hp.level = hl;
                deck.heroes.Add(h.id);
            }
        }

        // ------------------------------------------------------------ runner

        bool oldSheet, oldFrame, oldRunBg;

        IEnumerator Main(string tag, List<SimJob> jobs)
        {
            string dir = Path.Combine(Application.dataPath, "../Logs/BattleSim");
#if !UNITY_EDITOR
            dir = Path.Combine(Application.persistentDataPath, "BattleSim");
#endif
            Directory.CreateDirectory(dir);
            string file = Path.Combine(dir, tag + ".csv");
            File.WriteAllText(file, "mode,god,godLevel,world,stage,skill,army,seed,result,wave,seconds,kills,summons,merges,ults,avgUltGap,blessings,maxHeroes,maxMinions,maxEnemies,godHp,blessingList,waveTimes,battleLevel,maxCapacity,maxUltSummons\n");
            oldSheet = SheetFx.Enabled; oldFrame = FrameFx.Enabled; oldRunBg = Application.runInBackground;
            Application.runInBackground = true;
            Fx.Suppressed = true; SheetFx.Enabled = false; FrameFx.Enabled = false;
            int n = 0;
            foreach (var j in jobs)
            {
                n++;
                yield return RunOne(j, file, $"{n}/{jobs.Count}");
                yield return null;
            }
            Restore();
            Status = $"done {tag}: {jobs.Count} battles";
            Debug.Log("[BattleSim] " + Status);
            Destroy(gameObject);
        }

        void Restore()
        {
            Fx.Suppressed = false; SheetFx.Enabled = oldSheet; FrameFx.Enabled = oldFrame; Application.runInBackground = oldRunBg;
            Profile.EndSandbox();
            Time.timeScale = 1f;
            if (inst == this) inst = null;
        }

        void OnDestroy() { if (inst == this) Restore(); }

        IEnumerator RunOne(SimJob j, string file, string progress)
        {
            Random.InitState(j.seed * 7919 + j.godLevel * 31 + (int)j.god);
            var d = Profile.BeginSandbox();
            Configure(d, j.god, j.godLevel, j.army, j.heroLevel);
            BattleSetup setup = j.mode switch
            {
                GameMode.Campaign => BattleSetup.Campaign(j.world, j.stage),
                GameMode.TitanHunt => BattleSetup.TitanHunt(j.world),
                GameMode.TowerOfGods => BattleSetup.Tower(j.stage),
                GameMode.DivineDungeon => BattleSetup.Dungeon(),
                _ => BattleSetup.Endless(j.startWave),
            };
            var bm = BattleManager.Create();
            bm.manualStep = true;
            BattleResult result = null;
            List<BlessingDefinition> offers = null;
            var waveTimes = new List<float>();
            bm.Ended += r => result = r;
            bm.BlessingOffered += o => offers = o;
            bm.WaveStarted += _ => waveTimes.Add(bm.elapsed);
            bm.Begin(setup);
            var bot = new BattleBot(bm, j.skill, j.seed);
            int maxCap = 0, maxUlt = 0, maxHeroes = 0, maxMin = 0, maxEn = 0;
            float tick = 0;
            while (result == null && bm.wave < j.maxWave && bm.elapsed < j.maxMinutes * 60f)
            {
                float stop = Time.realtimeSinceStartup + FrameBudget;
                while (Time.realtimeSinceStartup < stop && result == null && bm.wave < j.maxWave)
                {
                    if (bm.state == BattleManager.State.Blessing)
                    {
                        if (offers == null) break;
                        var pick = bot.Pick(offers);
                        offers = null;
                        bm.ChooseBlessing(pick);
                        continue;
                    }
                    bm.Step(Dt);
                    bot.Tick(Dt);
                    if ((tick += Dt) > 0.5f)
                    {
                        tick = 0;
                        maxHeroes = Mathf.Max(maxHeroes, bm.FieldHeroes); maxMin = Mathf.Max(maxMin, bm.Minions); maxCap = Mathf.Max(maxCap, bm.UsedCapacity); maxUlt = Mathf.Max(maxUlt, bm.UltimateSummons); maxEn = Mathf.Max(maxEn, bm.enemies.Count(e => e.Alive));
                    }
                }
                Time.timeScale = 1f;
                Status = $"{progress} {j.mode} {j.god} L{j.godLevel} {j.skill} wave {bm.wave + 1} t={bm.elapsed:0}s";
                yield return null;
            }
            var ci = CultureInfo.InvariantCulture;
            float gap = 0;
            if (bot.ultTimes.Count > 0) gap = bot.ultTimes.Count == 1 ? bot.ultTimes[0] : (bot.ultTimes[bot.ultTimes.Count - 1] - bot.ultTimes[0]) / (bot.ultTimes.Count - 1);
            var sb = new StringBuilder();
            string res = result == null ? "CAP" : result.victory ? "WIN" : "LOSS";
            string bl = string.Join(" ", bm.blessings.All.Select(k => k.Key.id + "x" + k.Value));
            sb.Append($"{j.mode},{j.god},{j.godLevel},{j.world},{j.stage},{j.skill},{j.army},{j.seed},{res},{bm.wave + 1},{bm.elapsed.ToString("0", ci)},{bm.kills},{bot.summons},{bot.merges},{bot.ults},{gap.ToString("0", ci)},{bm.blessings.Count},{maxHeroes},{maxMin},{maxEn},{bm.god.HpFraction.ToString("0.00", ci)},{bl},{string.Join(" ", waveTimes.Select(t => t.ToString("0", ci)))},{bm.progress.Level},{maxCap}/{bm.MaxCapacity},{maxUlt}\n");
            File.AppendAllText(file, sb.ToString());
            Destroy(bm.gameObject);
            Profile.EndSandbox();
        }
    }
}
#endif
