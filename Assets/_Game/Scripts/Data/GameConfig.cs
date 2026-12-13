using System;
using UnityEngine;

namespace OneGodArmy
{
    /// <summary>All tunable economy, progression and battle numbers live here.</summary>
    [CreateAssetMenu(menuName = "One God Army/Game Config", fileName = "GameConfig")]
    public class GameConfig : ScriptableObject
    {
        [Header("Starting balance")]
        public int startGold = 1000;
        public int startCrystals = 100;
        public string[] starterHeroes = { "zeus_thunder_knight", "zeus_storm_archer", "zeus_thunder_mage" };
        [Tooltip("Heroes granted by the tutorial/early rewards: stage index cleared -> hero id")]
        public string[] earlyRewardHeroes = { "zeus_storm_eagle", "zeus_divine_guardian", "zeus_lightning_golem" };

        [Header("Battle")]
        public int maxMana = 10;
        public float manaRegenPerSecond = 0.42f;
        public int startMana = 4;
        public int deckSize = 6;
        [Tooltip("Most summoned heroes on the field at once (god and minions not counted). Merging frees space.")] public int maxFieldHeroes = 16;
        public int maxMinions = 4;
        public int handSize = 4;
        public float waveIntermission = 1.2f;
        public int campaignWaves = 5;
        [Tooltip("Battle evolution multipliers per star (index 0 = 1 star)")]
        public float[] starHealthMult = { 1f, 1.6f, 2.35f };
        public float[] starDamageMult = { 1f, 1.5f, 2.05f };
        public float[] starAttackSpeedMult = { 1f, 1.08f, 1.18f };
        public float[] starAbilityMult = { 1f, 1.25f, 1.6f };

        [Header("Divine Progression combat rules")]
        public BalanceConfig balance = new BalanceConfig();

        [Header("Heroes")]
        public int maxHeroLevel = 15;
        [Tooltip("Cards needed to go from level N to N+1 (index 0 = level 1->2)")]
        public int[] heroCardsPerLevel = { 2, 4, 10, 20, 50, 100, 200, 400, 800, 1000, 1500, 2000, 3000, 5000 };
        public int[] heroGoldPerLevel = { 20, 50, 150, 400, 1000, 2000, 4000, 8000, 15000, 25000, 40000, 60000, 80000, 100000 };
        [Tooltip("Rarity multiplier on gold upgrade cost")]
        public float[] rarityGoldMult = { 1f, 1.5f, 2.5f, 4f, 6f };
        public float heroStatPerLevel = 0.1f;

        [Header("Gods")]
        public int maxGodLevel = 50;
        public int[] evolutionLevels = { 1, 10, 25, 50 };
        public string[] evolutionNames = { "Mortal God", "Awakened God", "Ascended God", "Supreme God" };
        public int godXpBase = 120;
        public float godXpGrowth = 1.13f;
        public int godLevelGoldBase = 150;
        public float godLevelGoldGrowth = 1.16f;
        [Tooltip("Divine Shards required to evolve into Awakened, Ascended, Supreme")]
        public int[] evolutionShardCost = { 0, 20, 80, 250 };
        public int[] evolutionCrystalCost = { 0, 50, 200, 600 };
        public int masteryMax = 20;
        public int masteryXpPerLevel = 10;
        public float masteryStatBonusPerLevel = 0.01f;

        [Header("Player")]
        public int playerXpBase = 100;
        public float playerXpGrowth = 1.2f;
        public int playerLevelUpCrystals = 20;

        [Header("Rewards")]
        public int victoryGoldBase = 120;
        public int victoryGoldPerStage = 18;
        public int victoryXpBase = 40;
        public int godXpPerBattle = 60;
        public int crystalsFirstClear = 15;
        public int crystalsReplayChance = 25;
        public int crystalsReplay = 3;
        public float defeatRewardFraction = 0.3f;
        public int bossStageCrystals = 40;
        public int trophiesPerWin = 12;
        public int trophiesPerLoss = 4;
        [Tooltip("Endless runs are shorter since the Divine Progression rebalance, so each wave is worth more")]
        public int endlessGoldPerWave = 45;
        public int endlessCrystalsPer10Waves = 20;
        public int endlessGodXpPerWave = 16;

        [Header("Shop")]
        public int dailyFreeGold = 200;
        public int dailyFreeCrystals = 10;
        public int[] loginRewardsGold = { 100, 150, 200, 300, 400, 500, 0 };
        public int[] loginRewardsCrystals = { 0, 5, 0, 10, 0, 15, 50 };
        public GoldPack[] goldPacks =
        {
            new GoldPack { gold = 1000, crystals = 60 },
            new GoldPack { gold = 5500, crystals = 300 },
            new GoldPack { gold = 12000, crystals = 600 },
        };

        [Header("Chest rules")]
        [Tooltip("Probability that a rolled card prefers a hero the player has not unlocked yet")]
        [Range(0, 1)] public float newHeroBias = 0.35f;
        [Tooltip("Guarantee a Legendary after this many purchased chests without one")]
        public int legendaryPity = 40;
        [Tooltip("Card stacks per chest (cards are grouped into this many distinct heroes)")]
        public int maxDistinctCardsPerChest = 6;

        [Header("Temples (passive income)")]
        public int templeGoldPerHourBase = 60;
        public int templeMaxHours = 8;
        public int templeUpgradeCostBase = 500;

        public int CardsForLevel(int level) => level - 1 < heroCardsPerLevel.Length && level >= 1 ? heroCardsPerLevel[level - 1] : int.MaxValue;
        public int GoldForLevel(int level, Rarity r) => level - 1 < heroGoldPerLevel.Length && level >= 1 ? Mathf.RoundToInt(heroGoldPerLevel[level - 1] * rarityGoldMult[(int)r]) : int.MaxValue;
        public int GodXpForLevel(int level) => Mathf.RoundToInt(godXpBase * Mathf.Pow(godXpGrowth, level - 1));
        public int GodGoldForLevel(int level) => Mathf.RoundToInt(godLevelGoldBase * Mathf.Pow(godLevelGoldGrowth, level - 1) / 10f) * 10;
        /// <summary>Army Capacity of a god at this level (6 at level 1, 16 at the maximum level).</summary>
        public int ArmyCapacity(int godLevel) => balance.capacityStart + UnityEngine.Mathf.FloorToInt((balance.capacityMax - balance.capacityStart) * Mathf.Clamp01((godLevel - 1f) / (maxGodLevel - 1f)) + 0.001f);
        public int PlayerXpForLevel(int level) => Mathf.RoundToInt(playerXpBase * Mathf.Pow(playerXpGrowth, level - 1));

        public EvolutionStage StageForLevel(int level)
        {
            for (int i = evolutionLevels.Length - 1; i >= 0; i--)
                if (level >= evolutionLevels[i]) return (EvolutionStage)i;
            return EvolutionStage.Mortal;
        }
    }

    [Serializable]
    public struct GoldPack
    {
        public int gold;
        public int crystals;
    }
}
