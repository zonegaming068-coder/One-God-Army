using System;
using System.Collections.Generic;

namespace OneGodArmy
{
    // Extension points for the systems planned after Phase 1. Nothing here is active yet: no source is registered, so
    // every bonus is 0 and every service is the empty default. Battle code already reads ProgressionBonuses, so a new
    // system only has to register a source (and its own save data and UI).

    /// <summary>Permanent stats a meta system may raise. Percent values are additive with each other (10 = +10%).</summary>
    public enum MetaStat { GodHealthPct, GodDamagePct, HeroHealthPct, HeroDamagePct, ManaRegenPct, UltCooldownPct, ArmyCapacity, BattleXpPct, GoldPct }

    /// <summary>A permanent source of bonuses (equipment set, talent tree, god evolution, temple building).</summary>
    public interface IProgressionBonusSource
    {
        string SourceId { get; }
        float Bonus(GodId god, MetaStat stat);
    }

    public static class ProgressionBonuses
    {
        static readonly List<IProgressionBonusSource> sources = new List<IProgressionBonusSource>();

        public static void Register(IProgressionBonusSource s) { if (s != null && !sources.Contains(s)) sources.Add(s); }
        public static void Unregister(IProgressionBonusSource s) => sources.Remove(s);

        /// <summary>Sum over all sources, limited so that no combination can break the battle balance.</summary>
        public static float Get(GodId god, MetaStat stat)
        {
            if (sources.Count == 0) return 0f;
            float v = 0f;
            foreach (var s in sources) v += s.Bonus(god, stat);
            return Math.Max(0f, Math.Min(v, Cap(stat)));
        }

        public static float Cap(MetaStat s) => s switch { MetaStat.ArmyCapacity => 4f, MetaStat.UltCooldownPct => 10f, MetaStat.ManaRegenPct => 20f, _ => 100f };
    }

    public enum EquipmentSlot { Weapon, Armor, Relic, Artifact }

    public interface IEquipmentSystem : IProgressionBonusSource
    {
        string Equipped(GodId god, EquipmentSlot slot);
        bool Equip(GodId god, EquipmentSlot slot, string itemId);
    }

    public interface ITalentTree : IProgressionBonusSource
    {
        int PointsAvailable(GodId god);
        int Rank(GodId god, string nodeId);
        bool Learn(GodId god, string nodeId);
    }

    public interface IGodEvolution : IProgressionBonusSource
    {
        EvolutionStage Stage(GodId god);
        bool CanEvolve(GodId god, out string reason);
        bool Evolve(GodId god);
    }

    public interface IDivineTemple : IProgressionBonusSource
    {
        int BuildingLevel(string buildingId);
        bool Upgrade(string buildingId);
    }

    /// <summary>Feature gates ("endless", "tower", "talents", ...).</summary>
    public interface IContentUnlocks
    {
        bool IsUnlocked(string contentId);
        string Requirement(string contentId);
    }

    public enum RewardedPlacement { DoubleBattleRewards, ReviveGod, FreeChest }

    /// <summary>Rewarded advertisements. No SDK is integrated; nothing in the game depends on an ad to progress.</summary>
    public interface IRewardedAds
    {
        bool IsAvailable(RewardedPlacement placement);
        /// <summary>Calls back with true only when the reward was really earned.</summary>
        void Show(RewardedPlacement placement, Action<bool> finished);
    }

    public sealed class EverythingUnlocked : IContentUnlocks
    {
        public bool IsUnlocked(string contentId) => true;
        public string Requirement(string contentId) => "";
    }

    public sealed class NoAds : IRewardedAds
    {
        public bool IsAvailable(RewardedPlacement placement) => false;
        public void Show(RewardedPlacement placement, Action<bool> finished) => finished?.Invoke(false);
    }

    /// <summary>Where the game looks up the future systems (null = not implemented yet).</summary>
    public static class MetaServices
    {
        public static IEquipmentSystem Equipment;
        public static ITalentTree Talents;
        public static IGodEvolution Evolution;
        public static IDivineTemple Temple;
        public static IContentUnlocks Unlocks = new EverythingUnlocked();
        public static IRewardedAds Ads = new NoAds();
    }
}
