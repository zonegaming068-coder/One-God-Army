namespace OneGodArmy
{
    public enum GodId { Zeus, Hades, Poseidon, Ares, Athena, Anubis, Thor, Loki, Odin, Kronos }

    public enum Rarity { Rare = 0, SuperRare = 1, Epic = 2, Mythic = 3, Legendary = 4 }

    public enum CombatRole { Tank, MeleeDPS, RangedDPS, Mage, Support, Healer, Assassin, Summoner }

    public enum Element { Physical, Lightning, Undead, Water, Fire, Protection, Curse, Thunder, Illusion, Arcane, Time }

    public enum Team { Player, Enemy }

    public enum AttackStyle { Melee, Projectile, Beam }

    public enum ProjectileStyle { Arrow, Orb, Bolt, Bone, Water, Fireball, Spear, Feather }

    public enum StatusType { Poison, Burn, Freeze, Slow, Stun, Curse, AttackSpeedBuff, DamageBuff, Wound }

    public enum TargetPriority { Nearest, LowestHealth, Backline, Strongest, God }

    /// <summary>Per-hero special mechanic. Values are interpreted by HeroAbilityRunner.</summary>
    public enum HeroAbility
    {
        None,
        ChainLightning,   // v1 = jumps, v2 = damage multiplier per jump
        Cleave,           // v1 = radius, v2 = damage multiplier
        Splash,           // projectile explodes: v1 = radius, v2 = damage multiplier
        HealAllies,       // v1 = heal % of own damage stat, v2 = radius
        ShieldAllies,     // v1 = shield amount (% of max hp), v2 = radius
        Summon,           // v1 = count, v2 = summon power multiplier
        PoisonHit,        // v1 = dps multiplier, v2 = duration
        BurnHit,          // v1 = dps multiplier, v2 = duration
        FreezeHit,        // v1 = duration
        SlowHit,          // v1 = slow %, v2 = duration
        StunHit,          // v1 = duration
        Knockback,        // v1 = distance
        Lifesteal,        // v1 = % of damage
        Execute,          // v1 = hp threshold %
        Taunt,            // v1 = radius
        Multishot,        // v1 = extra projectiles
        Dash,             // leaps to backline target on spawn / cooldown
        RallyAura,        // v1 = attack speed bonus %, v2 = radius
        ReviveOnce,       // v1 = % hp on revive
        Rebirth,          // phoenix-like: explodes and revives, v1 = explosion multiplier
        Pierce,           // v1 = pierce count
        Thorns,           // v1 = reflect %
        CurseHit,         // enemies take +v1% damage, v2 = duration
        TimeWarp          // reserved for future gods
    }

    public enum GodAbilityType
    {
        // Zeus
        Thunderbolt, WrathOfOlympus,
        // Hades
        GraspOfTheDead, ArmyOfTheDamned,
        // Poseidon
        TidalWave, Maelstrom,
        // Future gods (data only for now)
        Generic
    }

    public enum GodPassiveType { StaticCharge, SoulReap, TidalBlessing, Generic }

    public enum EvolutionStage { Mortal = 0, Awakened = 1, Ascended = 2, Supreme = 3 }

    public enum Currency { Gold, Crystals, DivineShards, Essence, Trophies }

    public enum BlessingEffect
    {
        ElementDamagePct, GodDamagePct, HeroDamagePct, HeroHealthPct, GodHealthPct, AttackSpeedPct,
        ExtraSummonChance, RewardPct, GodRevive, PeriodicShield, ManaRegenPct, ChainJumps,
        ExecuteThreshold, HealingRain, FrozenTime, HeroResurrection, CritChance, CritDamage,
        LegendaryAwakening, MoveSpeedPct, AbilityCooldownPct, UltChargePct, StartMana, Thorns,
        Lifesteal, BurnOnHit, PoisonOnHit, SlowOnHit, GodRangePct, HumbleHeroes, SummonCooldownPct,
        GoldOnKill, StormCaller, SoulHarvest, TidalPulse, GodRegen, ManaOnKill,
        // Divine Progression update (append only: values are stored in assets)
        DamageReduction, TankHealthPct, RangedDamagePct, HealingPct, FlyingPct, ElementalResonance, Phalanx
    }

    public enum GameMode { Campaign, EndlessSurvival, TitanHunt, TowerOfGods, DivineDungeon, GodVsGod, DailyChallenge }

    public enum EnemyArchetype { Grunt, Brute, Archer, Flyer, Runner, Shaman, Boss }

    public enum BossMechanic { GroundSlam, SummonMinions, Charge, Enrage, Barrage, Regenerate, TimeStop }

    public enum BodyShape { Knight, Archer, Mage, Beast, Golem, Bird, Serpent, Dragon, Titan, Ghost, Skeleton, Hydra, Kraken, Emperor, Brute, Imp }

    public enum WeaponType { None, Sword, Bow, Staff, Spear, Trident, Scythe, Hammer, Axe, Claws, Shield, Orb, Bolt }

    public enum ChestId { Basic, Royal, Epic, Mythic, Legendary, God, Battle, Achievement }

    public enum QuestType { WinBattles, KillEnemies, SummonHeroes, OpenChests, UseUltimate, MergeHeroes, CollectGold, UpgradeHero, ClearWaves, PickBlessings }
}
