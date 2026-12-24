using System;
using UnityEngine;

namespace OneGodArmy
{
    /// <summary>
    /// Every tuning value of the Divine Progression combat rules (Battle Level, Ultimates, caps, Endless scaling,
    /// Army Capacity). Lives inside GameConfig.asset; the measured effect of the current values is in BALANCE_REPORT.md.
    /// </summary>
    [Serializable]
    public class BalanceConfig
    {
        [Header("Battle XP")]
        [Tooltip("XP needed for Battle Level 2, 3, 4 ... 20. Levels 11-14 and 16-19 are interpolated geometrically.")]
        public int[] battleXp = { 100, 160, 250, 380, 550, 750, 1000, 1350, 1800, 2210, 2710, 3320, 4070, 5000, 5960, 7100, 8450, 10070, 12000 };
        public float xpGrunt = 10, xpFlyer = 10, xpRunner = 12, xpArcher = 12, xpShaman = 16, xpBrute = 28, xpChampion = 110, xpBoss = 220;
        public float xpEliteMult = 3f;
        [Tooltip("Extra XP per special trait (healer, drainer, ...)")] public float xpTraitBonus = 0.25f;
        [Tooltip("Endless: XP per kill grows by this fraction each wave")] public float xpPerEndlessWave = 0.12f;
        [Tooltip("After the last Battle Level every further level's worth of XP grants a small cache, at most this many times")]
        public int maxOverflowRewards = 10;
        public float overflowGodHeal = 0.05f;
        public int overflowGold = 25;
        [Tooltip("Seconds between the level-up and the blessing cards")] public float levelUpDelay = 0.35f;

        [Header("Ultimate")]
        [Range(0, 1)] public float maxUltCooldownReduction = 0.25f;
        [Range(0, 1)] public float awakenedUltCooldownReduction = 0.05f;
        [Tooltip("One Ultimate removes at most this share of a boss' maximum health")] [Range(0, 1)] public float ultBossDamageCap = 0.2f;
        public float ultSummonLifetime = 18f;
        public int maxUltimateSummons = 6;
        [Tooltip("Army of the Damned heals Hades for at most this share of his health")] public float ultMaxGodHeal = 0.2f;

        [Header("Healing and defence limits")]
        [Tooltip("Share of max health a hero can regain per second (all sources together)")] public float heroHealPerSecond = 0.05f;
        public float heroHealBurst = 0.15f;
        public float godHealPerSecond = 0.008f;
        public float godHealBurst = 0.04f;
        [Range(0, 1)] public float maxLifesteal = 0.3f;
        [Range(0, 1)] public float maxDamageReduction = 0.4f;
        [Tooltip("Healing received while Wounded")] [Range(0, 1)] public float woundHealing = 0.4f;
        public float waveHeal = 0.1f;

        [Header("Crowd control")]
        [Tooltip("Longest unbroken stun / freeze")] public float maxHardControl = 3.5f;
        [Tooltip("Immunity after a stun / freeze ends (no permanent lock)")] public float controlImmunity = 2f;
        public float bossControlImmunity = 6f;
        [Range(0, 1)] public float maxSlow = 0.5f;
        [Range(0, 1)] public float maxBossSlow = 0.2f;
        [Tooltip("Within this time after a knockback the next one is much weaker")] public float knockbackRecovery = 2f;

        [Header("Army Capacity")]
        public int capacityStart = 6;
        public int capacityMax = 16;
        public float minionLifetime = 14f;
        [Tooltip("Health of every hero summoned from a card (they used to outlast every wave)")] public float heroHealth = 0.85f;
        [Tooltip("Health of temporary summons (skeletons, minions, Ultimate army) compared with the hero they copy")] public float summonHealth = 0.42f;
        public int hadesMinionBonus = 3;
        [Tooltip("Summoning the same card again and again lengthens its cooldown by this much per repeat")] public float repeatCooldown = 0.6f;
        public int maxRepeatStacks = 6;

        [Header("Endless")]
        [Tooltip("Strength of wave 1 compared with the first campaign stage")] public float endlessBaseHp = 2.2f;
        public float endlessBaseDamage = 1.9f;
        [Tooltip("Enemy HP growth per wave at the start")] public float endlessHpGrowth = 1.12f;
        public float endlessDamageGrowth = 1.08f;
        [Tooltip("Growth per wave once the taper has finished")] public float endlessHpGrowthLate = 1.07f;
        public float endlessDamageGrowthLate = 1.07f;
        public int taperStart = 5, taperEnd = 25;
        [Tooltip("Boss strength relative to the wave: full at wave 10, this share from wave 40 on (bosses were walls, not challenges)")] [Range(0, 1)] public float endlessBossShareLate = 0.55f;
        public int endlessBaseCount = 7;
        public float endlessCountPerWave = 0.5f;
        public int endlessMaxCount = 22;
        public float intermission = 1.2f;
        [Tooltip("Seconds between enemy squads at wave 1; it shrinks by squadGapPerWave per wave down to squadGapMin")] public float squadGap = 4.2f;
        public float squadGapPerWave = 0.05f, squadGapMin = 2.4f;
        [Tooltip("Endless: seconds into a wave before the enemies grow furious")] public float furyAfter = 32f;
        [Tooltip("Enemy damage added per second of fury (0.02 = +2% a second)")] public float furyPerSecond = 0.035f;
        [Header("Endless checkpoints")]
        [Tooltip("Start points every this many waves (11, 21, ...), unlocked when the record is 5 waves past them")] public int endlessCheckpointStep = 10;
        [Tooltip("Share of the skipped waves' Battle XP given at a checkpoint start")] [Range(0, 1)] public float checkpointXpShare = 1f;
        [Tooltip("Extra seconds before the first enemies of a checkpoint start, to summon an army")] public float checkpointCalm = 8f;
        [Tooltip("Longer break before a wave with a modifier, so the announcement can be read")] public float modifierIntermission = 3.6f;

        [Header("Wave modifiers")]
        public float bloodMoonAttackSpeed = 0.3f;
        public float manaCurse = 0.35f;
        public float divineSilence = 0.5f;
        public float undeadLegionChance = 0.35f;
        public float undeadLegionHealth = 0.4f;
        [Tooltip("Share of each modifier's strength during Apocalypse combinations (grows after wave 30)")] public float apocalypseStrength = 0.75f;

        [Header("Special enemies")]
        public float eliteHealth = 2.6f;
        public float eliteDamage = 1.35f;
        public float shieldedShare = 0.5f;
        public float healerInterval = 4.5f, healerAmount = 0.07f, healerRadius = 2.6f;
        public float woundDuration = 4f;
        [Tooltip("Mana regeneration lost per living mana drainer on the field")] public float drainPerEnemy = 0.15f;
        [Range(0, 1)] public float maxDrain = 0.45f;
        public float bossWarningTime = 2.5f;

        [Header("Campaign")]
        [Tooltip("Enemy strength added per stage inside a world (worlds have their own base stats and difficulty)")] public float stagePowerStep = 0.055f;
        public float towerPowerStep = 0.045f;
        [Tooltip("What a regular player owns at the first and last campaign stage; recommended Combat Power comes from it")]
        public int campaignGodLevelEnd = 28;
        public int campaignHeroLevelEnd = 8;

        /// <summary>XP needed to go from this Battle Level to the next (the last entry repeats after the table).</summary>
        public int XpForNext(int level) => battleXp[Mathf.Clamp(level - 1, 0, battleXp.Length - 1)];
        /// <summary>Highest Battle Level that still grants a blessing.</summary>
        public int MaxBattleLevel => battleXp.Length + 1;


        public float EndlessHp(int waveIndex) => endlessBaseHp * Grow(waveIndex, endlessHpGrowth, endlessHpGrowthLate);
        public float EndlessDamage(int waveIndex) => endlessBaseDamage * Grow(waveIndex, endlessDamageGrowth, endlessDamageGrowthLate);

        float Grow(int waveIndex, float early, float late)
        {
            float m = 1f;
            for (int i = 1; i <= waveIndex; i++) m *= Mathf.Lerp(early, late, Mathf.InverseLerp(taperStart, Mathf.Max(taperStart + 1, taperEnd), i));
            return m;
        }
    }
}
