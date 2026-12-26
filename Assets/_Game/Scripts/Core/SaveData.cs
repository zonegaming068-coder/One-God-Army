using System;
using System.Collections.Generic;

namespace OneGodArmy
{
    [Serializable]
    public class GodProgress
    {
        public GodId id;
        public bool unlocked;
        public int level = 1;
        public int xp;
        public int mastery;
        public int masteryXp;
        public int activeLevel = 1;
        public int ultimateLevel = 1;
        public int skin;
    }

    [Serializable]
    public class HeroProgress
    {
        public string id;
        public bool unlocked;
        public int level = 1;
        public int cards;
        public int mastery;
        public bool seen;
    }

    [Serializable]
    public class DeckData
    {
        public GodId god;
        public List<string> heroes = new List<string>();
    }

    [Serializable]
    public class WorldProgress
    {
        public int world;
        public int stagesCleared;
        public List<int> stars = new List<int>();
        public bool completionClaimed;
    }

    [Serializable]
    public class QuestProgress
    {
        public string id;
        public int progress;
        public bool claimed;
    }

    [Serializable]
    public class SettingsData
    {
        public float music = 0.7f;
        public float sfx = 0.9f;
        public bool haptics = true;
        public bool highQualityFx = true;
        public bool showDamageNumbers = true;
        public int battleSpeed = 1;
        public bool skipChestAnimations;
    }

    [Serializable]
    public class StatsData
    {
        public int battlesPlayed;
        public int battlesWon;
        public int enemiesKilled;
        public int heroesSummoned;
        public int merges;
        public int ultimatesUsed;
        public int chestsOpened;
        public int heroUpgrades;
        public int wavesCleared;
        public int blessingsPicked;
        public int bossesDefeated;
    }

    [Serializable]
    public class SaveData
    {
        /// <summary>Saves written before versioning mattered read as 1. Kept at 1 here so a missing field is migrated too.</summary>
        public int version = 1;
        public string playerName = "Demigod";
        public string playerId = "";      // random id for the weekly leaderboard (players without a game account)
        public int lbPending;              // best Endless wave not yet sent to the leaderboard
        public string lbRewardWeek = "";   // the leaderboard week whose top-10 reward was taken
        public List<string> collectionClaimed = new List<string>();
        public List<string> cosmetics = new List<string>();
        public string cardFrame = "";
        public int arenaTheme = -1;        // -1: each world's own floor
        public int playerLevel = 1;
        public int playerXp;
        public int gold;
        public int crystals;
        public int divineShards;
        public int essence;
        public int trophies;
        public GodId selectedGod = GodId.Zeus;
        public List<GodProgress> gods = new List<GodProgress>();
        public List<HeroProgress> heroes = new List<HeroProgress>();
        public List<DeckData> decks = new List<DeckData>();
        public List<WorldProgress> worlds = new List<WorldProgress>();
        public int selectedWorld;
        public int endlessBestWave;
        /// <summary>Best Endless wave under the rules before the Divine Progression rebalance (kept, not comparable).</summary>
        public int endlessBestWaveLegacy;
        /// <summary>EnemyTrait bits the player has already been told about.</summary>
        public int seenThreats;
        public int titanHuntBest;
        /// <summary>Daily Boss: UTC date key of the last first-win, the day before's key and the win streak in days.</summary>
        public string dailyBossWon = "", dailyBossLast = "";
        public string challengeWon = "";
        // Olympus Pass (monthly season)
        public string passSeason = "";
        public int passPoints, passClaimed;
        public int challengesWon;
        public int dailyBossStreak;
        public int towerFloor;
        public int dungeonBest;
        public SettingsData settings = new SettingsData();
        public StatsData stats = new StatsData();

        // Daily systems
        public string lastLoginDate = "";
        public int loginStreak;
        public bool loginClaimedToday;
        public string lastFreeRewardDate = "";
        public string crystalChainDate = "";
        public int crystalChainStep;
        public string adChestDate = "";
        public string adGearChestDate = "";
        // real-money store: one-time packs owned, transaction ids already paid out (no double grants), total spent
        public List<string> iapOwned = new List<string>();
        public List<string> iapTx = new List<string>();
        public int iapSpentCents;
        public string wheelDate = "";
        public int wheelSpins;
        public string dailyOfferDate = "";
        public List<string> dailyOffersBought = new List<string>();
        public string dailyQuestDate = "";
        public string weeklyQuestWeek = "";
        public List<QuestProgress> quests = new List<QuestProgress>();
        public List<QuestProgress> achievements = new List<QuestProgress>();

        // Chests
        public List<ChestId> chestInventory = new List<ChestId>();
        public int chestsSinceLegendary;
        /// <summary>Points toward the next free chest (every battle adds some; 100 = a chest).</summary>
        public int chestMeter;

        // God equipment
        public List<GearItem> gear = new List<GearItem>();
        /// <summary>Equipped item uid per slot (0 = empty).</summary>
        public int[] gearEquipped = new int[6];
        public int gearNextUid;
        /// <summary>Items received since the inventory was last opened (badge).</summary>
        public int gearNew;
        public List<ExpeditionData> expeditions = new List<ExpeditionData>();
        public List<TalentRank> talents = new List<TalentRank>();

        // Temple (passive income)
        public int templeLevel = 1;
        public long templeLastCollectTicks;

        public bool tutorialDone;
        public int tutorialStep;
        public long createdTicks;
        public long lastSaveTicks;
    }
}
