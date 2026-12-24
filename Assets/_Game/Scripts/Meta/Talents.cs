using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace OneGodArmy
{
    [Serializable]
    public class TalentRank
    {
        public GodId god;
        public string node;
        public int rank;
    }

    /// <summary>
    /// Talent tree, one per god: every god level after the first gives a point. Three branches (Might, Army, Fortune)
    /// of four talents; a deeper talent opens once enough points are spent in its branch. Reset is free.
    /// Bonuses reach the battle through <see cref="ProgressionBonuses"/> and, for battle effects, permanent blessing sums.
    /// </summary>
    public class Talents : ITalentTree
    {
        public struct Node
        {
            public string id, name;
            public int branch, tier, maxRank;
            public float perRank;
            public MetaStat? stat;
            public BlessingEffect? effect;
            public string unit;
            public BlessingEffect icon;
        }

        public static readonly string[] BranchNames = { "MIGHT", "ARMY", "FORTUNE" };
        public static readonly Color[] BranchColors = { new Color(0.85f, 0.25f, 0.25f), new Color(0.25f, 0.5f, 0.95f), new Color(0.95f, 0.7f, 0.15f) };
        /// <summary>Points that must be spent in a branch before its tier opens.</summary>
        public const int PointsPerTier = 4;

        public static readonly Node[] Nodes =
        {
            N("god_dmg", "Divine Strength", 0, 0, 5, 3f, MetaStat.GodDamagePct, null, "% god damage", BlessingEffect.GodDamagePct),
            N("god_hp", "Titan Body", 0, 1, 5, 4f, MetaStat.GodHealthPct, null, "% god health", BlessingEffect.GodHealthPct),
            N("crit", "Keen Eye", 0, 2, 5, 1f, null, BlessingEffect.CritChance, "% hero critical chance", BlessingEffect.CritChance),
            N("ult", "Wrath of Olympus", 0, 3, 5, 2f, MetaStat.UltCooldownPct, null, "% faster Ultimate", BlessingEffect.UltChargePct),
            N("hero_dmg", "Drill", 1, 0, 5, 3f, MetaStat.HeroDamagePct, null, "% hero damage", BlessingEffect.HeroDamagePct),
            N("hero_hp", "Bronze Shields", 1, 1, 5, 4f, MetaStat.HeroHealthPct, null, "% hero health", BlessingEffect.HeroHealthPct),
            N("start_mana", "Quick March", 1, 2, 3, 1f, null, BlessingEffect.StartMana, " mana at the start of each wave", BlessingEffect.StartMana),
            N("capacity", "Legion", 1, 3, 2, 1f, MetaStat.ArmyCapacity, null, " Army Capacity", BlessingEffect.ExtraSummonChance),
            N("gold", "Tribute", 2, 0, 5, 4f, MetaStat.GoldPct, null, "% battle gold", BlessingEffect.RewardPct),
            N("xp", "Wisdom", 2, 1, 5, 5f, MetaStat.BattleXpPct, null, "% battle XP", BlessingEffect.ElementDamagePct),
            N("mana", "Flowing Mana", 2, 2, 5, 3f, MetaStat.ManaRegenPct, null, "% mana regeneration", BlessingEffect.ManaRegenPct),
            N("mana_kill", "Soul Tithe", 2, 3, 5, 0.1f, null, BlessingEffect.ManaOnKill, " mana per kill", BlessingEffect.ManaOnKill),
        };

        static Node N(string id, string name, int branch, int tier, int max, float per, MetaStat? stat, BlessingEffect? effect, string unit, BlessingEffect icon)
            => new Node { id = id, name = name, branch = branch, tier = tier, maxRank = max, perRank = per, stat = stat, effect = effect, unit = unit, icon = icon };

        public static readonly Talents Instance = new Talents();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Init() => ProgressionBonuses.Register(Instance);

        public string SourceId => "talents";

        static List<TalentRank> Ranks
        {
            get
            {
                if (Profile.Data.talents == null) Profile.Data.talents = new List<TalentRank>();
                return Profile.Data.talents;
            }
        }

        public static Node? Find(string id) { foreach (var n in Nodes) if (n.id == id) return n; return null; }

        public int Rank(GodId god, string nodeId) => Profile.Data == null ? 0 : Ranks.Find(r => r.god == god && r.node == nodeId)?.rank ?? 0;

        public int Spent(GodId god) => Profile.Data == null ? 0 : Ranks.Where(r => r.god == god).Sum(r => r.rank);
        public int SpentInBranch(GodId god, int branch) => Nodes.Where(n => n.branch == branch).Sum(n => Rank(god, n.id));
        public int PointsTotal(GodId god) { var gp = Profile.God(god); return gp == null ? 0 : Mathf.Max(0, gp.level - 1); }
        public int PointsAvailable(GodId god) => PointsTotal(god) - Spent(god);

        public bool IsOpen(GodId god, Node n) => SpentInBranch(god, n.branch) >= n.tier * PointsPerTier;

        public bool CanLearn(GodId god, Node n) => PointsAvailable(god) > 0 && Rank(god, n.id) < n.maxRank && IsOpen(god, n);

        public bool Learn(GodId god, string nodeId)
        {
            var n = Find(nodeId);
            if (n == null || !CanLearn(god, n.Value)) return false;
            var r = Ranks.Find(x => x.god == god && x.node == nodeId);
            if (r == null) Ranks.Add(r = new TalentRank { god = god, node = nodeId });
            r.rank++;
            Profile.Save();
            return true;
        }

        public void Reset(GodId god)
        {
            Ranks.RemoveAll(r => r.god == god);
            Profile.Save();
        }

        public float Bonus(GodId god, MetaStat stat)
        {
            if (Profile.Data == null) return 0f;
            float v = 0f;
            foreach (var n in Nodes) if (n.stat == stat) v += Rank(god, n.id) * n.perRank;
            return v;
        }

        /// <summary>Talents that work as battle effects (crit chance, mana) are added to the battle's blessing sums.</summary>
        public void ApplyEffects(GodId god, BlessingState b)
        {
            if (Profile.Data == null) return;
            foreach (var n in Nodes)
                if (n.effect.HasValue) { int r = Rank(god, n.id); if (r > 0) b.AddInnate(n.effect.Value, r * n.perRank); }
        }

        public static string Describe(Node n, int rank) => $"+{Fmt(n.perRank * Mathf.Max(1, rank))}{n.unit}";
        static string Fmt(float v) => Mathf.Approximately(v, Mathf.Round(v)) ? Mathf.RoundToInt(v).ToString() : v.ToString("0.#");
    }
}
