using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using UnityEngine;

namespace OneGodArmy
{
    /// <summary>
    /// The player's persistent state and every rule that changes it (economy, upgrades, progression).
    /// UI and battle code never touch SaveData directly.
    /// </summary>
    public static class Profile
    {
        public static SaveData Data { get; private set; }
        public static GameDatabase DB => GameDatabase.Instance;
        public static GameConfig Cfg => DB.config;

        public static event Action Changed;
        public static event Action<string> Toast;
        /// <summary>Raised after a player level-up (UI animation only).</summary>
        public static event Action<int> PlayerLevelUp;

        static bool dirty;

        public static void Init()
        {
            Data = SaveSystem.Load();
            bool fresh = Data == null;
            if (fresh) Data = CreateNew();
            Migrate();
            DailyReset();
            Save();
        }

        // ------------------------------------------------------------ sandbox (simulations / tests)

        static SaveData realData;
        public static bool InSandbox => realData != null;

        /// <summary>Swaps in a throw-away profile. The player's data stays in memory untouched and saving is off until <see cref="EndSandbox"/>.</summary>
        public static SaveData BeginSandbox()
        {
            if (realData == null) realData = Data;
            SaveSystem.Suspended = true;
            Data = CreateNew();
            Migrate();
            return Data;
        }

        public static void EndSandbox()
        {
            if (realData == null) return;
            Data = realData;
            realData = null;
            SaveSystem.Suspended = false;
        }

        static SaveData CreateNew()
        {
            var d = new SaveData
            {
                version = SaveSystem.CurrentVersion,
                gold = Cfg.startGold,
                crystals = Cfg.startCrystals,
                createdTicks = DateTime.UtcNow.Ticks,
                templeLastCollectTicks = DateTime.UtcNow.Ticks,
                selectedGod = GodId.Zeus,
            };
            return d;
        }

        /// <summary>Makes sure every god, hero, world, quest and deck has an entry (also after content updates).</summary>
        static void Migrate()
        {
            foreach (var g in DB.gods)
            {
                if (Data.gods.All(x => x.id != g.id))
                    Data.gods.Add(new GodProgress { id = g.id, unlocked = g.unlockCostCrystals == 0 && g.playable });
                foreach (var h in g.heroes)
                    if (Data.heroes.All(x => x.id != h.id))
                        Data.heroes.Add(new HeroProgress { id = h.id, unlocked = false, level = 1 });
            }
            foreach (var id in Cfg.starterHeroes)
            {
                var hp = Hero(id);
                if (hp != null && !hp.unlocked && Data.stats.battlesPlayed == 0) { hp.unlocked = true; hp.seen = true; }
            }
            for (int i = 0; i < DB.worlds.Count; i++)
                if (Data.worlds.All(w => w.world != i)) Data.worlds.Add(new WorldProgress { world = i });
            foreach (var a in DB.achievements)
                if (Data.achievements.All(x => x.id != a.id)) Data.achievements.Add(new QuestProgress { id = a.id });
            foreach (var g in DB.gods)
                if (g.playable) EnsureDeck(g.id);
            if (!God(Data.selectedGod).unlocked || !DB.God(Data.selectedGod).playable) Data.selectedGod = GodId.Zeus;
        }

        /// <summary>Takes a save from elsewhere (the player's account) in place of the device's.</summary>
        public static void Replace(SaveData d)
        {
            if (d == null) return;
            SaveSystem.Migrate(d);
            Data = d;
            Migrate();
            DailyReset();
            Changed?.Invoke();
        }

        public static void MarkDirty() { dirty = true; Changed?.Invoke(); }

        public static void Save()
        {
            SaveSystem.Save(Data);
            dirty = false;
        }

        public static void SaveIfDirty() { if (dirty) Save(); }

        public static void Notify(string msg) { if (!InSandbox) Toast?.Invoke(msg); }

        public static void ResetAll()
        {
            SaveSystem.Delete();
            Data = CreateNew();
            Migrate();
            DailyReset();
            Save();
            Changed?.Invoke();
        }

        // ------------------------------------------------------------ currencies

        public static int Get(Currency c) => c switch
        {
            Currency.Gold => Data.gold,
            Currency.Crystals => Data.crystals,
            Currency.DivineShards => Data.divineShards,
            Currency.Essence => Data.essence,
            _ => Data.trophies,
        };

        public static void Add(Currency c, int amount)
        {
            if (amount == 0) return;
            switch (c)
            {
                case Currency.Gold: Data.gold = Mathf.Max(0, Data.gold + amount); break;
                case Currency.Crystals: Data.crystals = Mathf.Max(0, Data.crystals + amount); break;
                case Currency.DivineShards: Data.divineShards = Mathf.Max(0, Data.divineShards + amount); break;
                case Currency.Essence: Data.essence = Mathf.Max(0, Data.essence + amount); break;
                case Currency.Trophies: Data.trophies = Mathf.Max(0, Data.trophies + amount); break;
            }
            if (c == Currency.Gold && amount > 0) Track(QuestType.CollectGold, amount);
            MarkDirty();
        }

        public static bool CanAfford(Currency c, int amount) => Get(c) >= amount;

        public static bool TrySpend(Currency c, int amount)
        {
            if (!CanAfford(c, amount))
            {
                Notify($"Not enough {Palette.Glyph(c)}");
                if (!InSandbox) Sfx.Play("ui_error");
                return false;
            }
            Add(c, -amount);
            return true;
        }

        // ------------------------------------------------------------ player level

        public static void AddPlayerXp(int xp)
        {
            Data.playerXp += xp;
            while (Data.playerXp >= Cfg.PlayerXpForLevel(Data.playerLevel))
            {
                Data.playerXp -= Cfg.PlayerXpForLevel(Data.playerLevel);
                Data.playerLevel++;
                Add(Currency.Crystals, Cfg.playerLevelUpCrystals);
                Notify($"Player level {Data.playerLevel}! +{Cfg.playerLevelUpCrystals} Crystals");
                if (!InSandbox) PlayerLevelUp?.Invoke(Data.playerLevel);
            }
            MarkDirty();
        }

        // ------------------------------------------------------------ heroes

        public static HeroProgress Hero(string id) => Data.heroes.Find(h => h.id == id);

        public static bool IsUnlocked(HeroDefinition h) => Hero(h.id)?.unlocked ?? false;

        public static void AddHeroCards(string id, int count)
        {
            var hp = Hero(id);
            if (hp == null) return;
            if (!hp.unlocked)
            {
                hp.unlocked = true;
                hp.seen = false;
                count -= 1;
            }
            hp.cards += Mathf.Max(0, count);
            MarkDirty();
        }

        public static int CardsNeeded(HeroProgress hp) => Cfg.CardsForLevel(hp.level);
        public static int GoldNeeded(HeroDefinition def, HeroProgress hp) => Cfg.GoldForLevel(hp.level, def.rarity);

        public static bool CanUpgradeHero(HeroDefinition def)
        {
            var hp = Hero(def.id);
            return hp != null && hp.unlocked && hp.level < Cfg.maxHeroLevel && hp.cards >= CardsNeeded(hp) && Data.gold >= GoldNeeded(def, hp);
        }

        public static bool UpgradeHero(HeroDefinition def)
        {
            var hp = Hero(def.id);
            if (hp == null || !hp.unlocked || hp.level >= Cfg.maxHeroLevel) return false;
            if (hp.cards < CardsNeeded(hp)) { Notify("Not enough cards"); return false; }
            if (!TrySpend(Currency.Gold, GoldNeeded(def, hp))) return false;
            hp.cards -= CardsNeeded(hp);
            hp.level++;
            Data.stats.heroUpgrades++;
            Track(QuestType.UpgradeHero, 1);
            AddPlayerXp(10 + hp.level * 4);
            Save();
            return true;
        }

        public static float HeroLevelMultiplier(int level) => 1f + (level - 1) * Cfg.heroStatPerLevel;

        // ------------------------------------------------------------ gods

        public static GodProgress God(GodId id) => Data.gods.Find(g => g.id == id);
        public static GodDefinition SelectedGodDef => DB.God(Data.selectedGod);

        public static bool UnlockGod(GodDefinition def)
        {
            var gp = God(def.id);
            if (gp.unlocked) return true;
            if (!def.playable) { Notify($"{def.displayName} arrives in a future update"); return false; }
            if (!TrySpend(Currency.Crystals, def.unlockCostCrystals)) return false;
            gp.unlocked = true;
            // Give the god's two rare heroes and one super rare so a deck can be formed quickly.
            var starters = def.heroes.Where(h => h.rarity == Rarity.Rare).Concat(def.heroes.Where(h => h.rarity == Rarity.SuperRare).Take(1));
            foreach (var h in starters) AddHeroCards(h.id, 1);
            EnsureDeck(def.id);
            Data.selectedGod = def.id;
            Notify($"{def.displayName} has joined you!");
            Save();
            return true;
        }

        public static EvolutionStage Stage(GodProgress gp) => Cfg.StageForLevel(gp.level);

        public static void AddGodXp(GodId id, int xp)
        {
            var gp = God(id);
            if (gp.level >= Cfg.maxGodLevel) return;
            gp.xp = Mathf.Min(gp.xp + xp, Cfg.GodXpForLevel(gp.level) * 3);
            gp.masteryXp += 1;
            while (gp.masteryXp >= Cfg.masteryXpPerLevel && gp.mastery < Cfg.masteryMax)
            {
                gp.masteryXp -= Cfg.masteryXpPerLevel;
                gp.mastery++;
                Notify($"{DB.God(id).displayName} Mastery {gp.mastery}!");
            }
            MarkDirty();
        }

        public static bool NextLevelIsEvolution(GodProgress gp, out int stageIndex)
        {
            stageIndex = Array.IndexOf(Cfg.evolutionLevels, gp.level + 1);
            return stageIndex > 0;
        }

        public static (int gold, int shards, int crystals) GodLevelCost(GodProgress gp)
        {
            int gold = Cfg.GodGoldForLevel(gp.level);
            if (NextLevelIsEvolution(gp, out int s))
                return (gold, Cfg.evolutionShardCost[s], Cfg.evolutionCrystalCost[s]);
            return (gold, 0, 0);
        }

        public static bool CanLevelGod(GodProgress gp, out string reason)
        {
            reason = null;
            if (!gp.unlocked) { reason = "Locked"; return false; }
            if (gp.level >= Cfg.maxGodLevel) { reason = "Max level"; return false; }
            if (gp.xp < Cfg.GodXpForLevel(gp.level)) { reason = "Earn more XP in battle"; return false; }
            var cost = GodLevelCost(gp);
            if (Data.gold < cost.gold) { reason = "Not enough Gold"; return false; }
            if (Data.divineShards < cost.shards) { reason = "Not enough Divine Shards"; return false; }
            if (Data.crystals < cost.crystals) { reason = "Not enough Crystals"; return false; }
            return true;
        }

        public static bool LevelGod(GodProgress gp)
        {
            if (!CanLevelGod(gp, out var reason)) { Notify(reason); return false; }
            var cost = GodLevelCost(gp);
            Add(Currency.Gold, -cost.gold);
            Add(Currency.DivineShards, -cost.shards);
            Add(Currency.Crystals, -cost.crystals);
            gp.xp -= Cfg.GodXpForLevel(gp.level);
            var before = Stage(gp);
            gp.level++;
            if (Stage(gp) != before) Notify($"EVOLUTION! {Cfg.evolutionNames[(int)Stage(gp)]}");
            AddPlayerXp(20);
            Save();
            return true;
        }

        public static int AbilityUpgradeCost(int level) => 20 * level * level;

        public static bool UpgradeGodAbility(GodProgress gp, bool ultimate)
        {
            int lvl = ultimate ? gp.ultimateLevel : gp.activeLevel;
            if (lvl >= 10) { Notify("Ability at max level"); return false; }
            if (!TrySpend(Currency.Essence, AbilityUpgradeCost(lvl))) return false;
            if (ultimate) gp.ultimateLevel++; else gp.activeLevel++;
            Save();
            return true;
        }

        /// <summary>Total stat multiplier for a god from level, evolution and mastery.</summary>
        public static float GodStatMultiplier(GodProgress gp, bool health)
        {
            var def = DB.God(gp.id);
            float lvl = 1f + (gp.level - 1) * (health ? def.healthPerLevel : def.damagePerLevel);
            float evo = Stage(gp) >= EvolutionStage.Awakened ? 1.15f : 1f;
            float mastery = 1f + gp.mastery * Cfg.masteryStatBonusPerLevel;
            float gear = 1f + Gear.Bonus(health ? GearStat.GodHealth : GearStat.GodDamage);
            return lvl * evo * mastery * gear;
        }

        // ------------------------------------------------------------ decks

        public static DeckData Deck(GodId god)
        {
            var d = Data.decks.Find(x => x.god == god);
            if (d == null) { d = new DeckData { god = god }; Data.decks.Add(d); }
            return d;
        }

        public static void EnsureDeck(GodId god)
        {
            var deck = Deck(god);
            var def = DB.God(god);
            deck.heroes.RemoveAll(id => DB.Hero(id) == null || !Hero(id).unlocked || DB.Hero(id).god != god);
            deck.heroes = deck.heroes.Distinct().ToList();
            foreach (var h in def.heroes.OrderBy(h => h.rarity))
            {
                if (deck.heroes.Count >= Cfg.deckSize) break;
                if (Hero(h.id).unlocked && !deck.heroes.Contains(h.id)) deck.heroes.Add(h.id);
            }
        }

        public static void ToggleDeck(GodId god, string heroId)
        {
            var deck = Deck(god);
            if (deck.heroes.Contains(heroId))
            {
                if (deck.heroes.Count <= 1) { Notify("Your deck needs at least one hero"); return; }
                deck.heroes.Remove(heroId);
            }
            else
            {
                if (deck.heroes.Count >= Cfg.deckSize) { Notify($"Deck is full ({Cfg.deckSize}). Remove a hero first"); return; }
                deck.heroes.Add(heroId);
            }
            MarkDirty();
            Save();
        }

        public static void SwapDeck(GodId god, string removeId, string addId)
        {
            var deck = Deck(god);
            int i = deck.heroes.IndexOf(removeId);
            if (i < 0) return;
            deck.heroes[i] = addId;
            MarkDirty();
            Save();
        }

        // ------------------------------------------------------------ campaign

        public static WorldProgress World(int i) => Data.worlds.Find(w => w.world == i);

        public static bool WorldUnlocked(int i) => i == 0 || (World(i - 1)?.stagesCleared ?? 0) >= DB.World(i - 1).stageCount;

        public static int CurrentStage(int world) => Mathf.Min(World(world).stagesCleared, DB.World(world).stageCount - 1);

        public static bool RecordStageWin(int world, int stage, int stars)
        {
            var wp = World(world);
            bool firstClear = stage >= wp.stagesCleared;
            while (wp.stars.Count <= stage) wp.stars.Add(0);
            wp.stars[stage] = Mathf.Max(wp.stars[stage], stars);
            if (firstClear) wp.stagesCleared = stage + 1;
            MarkDirty();
            return firstClear;
        }

        public static int TotalStars() => Data.worlds.Sum(w => w.stars.Sum());

        // ------------------------------------------------------------ quests & achievements

        public static IEnumerable<(QuestSpec spec, QuestProgress prog)> ActiveQuests()
        {
            foreach (var q in DB.quests)
            {
                var p = Data.quests.Find(x => x.id == q.id);
                if (p == null) { p = new QuestProgress { id = q.id }; Data.quests.Add(p); }
                yield return (q, p);
            }
        }

        public static void Track(QuestType type, int amount)
        {
            foreach (var q in DB.quests)
            {
                if (q.type != type) continue;
                var p = Data.quests.Find(x => x.id == q.id);
                if (p == null) { p = new QuestProgress { id = q.id }; Data.quests.Add(p); }
                p.progress = Mathf.Min(q.target, p.progress + amount);
            }
            foreach (var a in DB.achievements)
            {
                if (a.type != type) continue;
                var p = Data.achievements.Find(x => x.id == a.id);
                if (p == null) continue;
                bool wasDone = p.progress >= a.target;
                p.progress = Mathf.Min(a.target, p.progress + amount);
                if (!wasDone && p.progress >= a.target) Notify($"Achievement unlocked: {a.displayName}");
            }
            dirty = true;
        }

        public static bool ClaimQuest(QuestSpec q)
        {
            var p = Data.quests.Find(x => x.id == q.id);
            if (p == null || p.claimed || p.progress < q.target) return false;
            p.claimed = true;
            Add(q.rewardCurrency, q.rewardAmount);
            Save();
            return true;
        }

        public static bool ClaimAchievement(AchievementSpec a)
        {
            var p = Data.achievements.Find(x => x.id == a.id);
            if (p == null || p.claimed || p.progress < a.target) return false;
            p.claimed = true;
            Add(Currency.Crystals, a.rewardCrystals);
            if (a.givesChest) Data.chestInventory.Add(a.rewardChest);
            Save();
            return true;
        }

        // ------------------------------------------------------------ dailies

        public static string Today => DateTime.Now.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
        static string ThisWeek
        {
            get
            {
                var now = DateTime.Now;
                return now.Year + "-W" + CultureInfo.InvariantCulture.Calendar.GetWeekOfYear(now, CalendarWeekRule.FirstFourDayWeek, DayOfWeek.Monday);
            }
        }

        public static void DailyReset()
        {
            if (Data.lastLoginDate != Today)
            {
                var yesterday = DateTime.Now.AddDays(-1).ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
                Data.loginStreak = Data.lastLoginDate == yesterday ? Data.loginStreak + 1 : 1;
                Data.lastLoginDate = Today;
                Data.loginClaimedToday = false;
            }
            if (Data.dailyQuestDate != Today)
            {
                Data.dailyQuestDate = Today;
                foreach (var q in DB.quests.Where(q => !q.weekly))
                {
                    var p = Data.quests.Find(x => x.id == q.id);
                    if (p != null) { p.progress = 0; p.claimed = false; }
                }
            }
            if (Data.weeklyQuestWeek != ThisWeek)
            {
                Data.weeklyQuestWeek = ThisWeek;
                foreach (var q in DB.quests.Where(q => q.weekly))
                {
                    var p = Data.quests.Find(x => x.id == q.id);
                    if (p != null) { p.progress = 0; p.claimed = false; }
                }
            }
            if (Data.dailyOfferDate != Today)
            {
                Data.dailyOfferDate = Today;
                Data.dailyOffersBought.Clear();
            }
        }

        public static int LoginDayIndex => (Mathf.Max(1, Data.loginStreak) - 1) % 7;

        public static bool ClaimLogin(int mult = 1)
        {
            if (Data.loginClaimedToday) return false;
            int i = LoginDayIndex;
            Add(Currency.Gold, Cfg.loginRewardsGold[i] * mult);
            Add(Currency.Crystals, Cfg.loginRewardsCrystals[i] * mult);
            if (i == 6) Data.chestInventory.Add(ChestId.Royal);
            Data.loginClaimedToday = true;
            Save();
            return true;
        }


        /// <summary>Daily crystals, one step after another: the first is free, the rest each need an ad. Starts over every day.</summary>
        public static readonly int[] CrystalChain = { 10, 20, 30, 40, 50 };
        public static int CrystalChainStep => Data.crystalChainDate == Today ? Data.crystalChainStep : 0;

        /// <summary>One free Basic chest a day for an ad.</summary>
        public static bool AdChestAvailable => Data.adChestDate != Today;
        public static void MarkAdChest() { Data.adChestDate = Today; Save(); }

        public static bool ClaimCrystalChain()
        {
            int step = CrystalChainStep;
            if (step >= CrystalChain.Length) return false;
            Add(Currency.Crystals, CrystalChain[step]);
            Data.crystalChainDate = Today;
            Data.crystalChainStep = step + 1;
            Save();
            return true;
        }

        public static bool FreeRewardAvailable => Data.lastFreeRewardDate != Today;

        public static bool ClaimFreeReward()
        {
            if (!FreeRewardAvailable) return false;
            Data.lastFreeRewardDate = Today;
            Add(Currency.Gold, Cfg.dailyFreeGold);
            Add(Currency.Crystals, Cfg.dailyFreeCrystals);
            Save();
            return true;
        }

        // ------------------------------------------------------------ temple

        public static int TempleRatePerHour => Cfg.templeGoldPerHourBase * Data.templeLevel;
        public static int TempleUpgradeCost => Cfg.templeUpgradeCostBase * Data.templeLevel * Data.templeLevel;

        /// <summary>Hours the temple has been gathering, up to its limit.</summary>
        public static double TempleHours => Math.Max(0, Math.Min((DateTime.UtcNow - new DateTime(Data.templeLastCollectTicks, DateTimeKind.Utc)).TotalHours, Cfg.templeMaxHours));
        public static bool TempleFull => TempleHours >= Cfg.templeMaxHours - 0.01;

        public static int TemplePending() => Mathf.Max(0, (int)(TempleHours * TempleRatePerHour));
        /// <summary>Hero essence gathered with the gold.</summary>
        public static int TempleEssencePending() => (int)(TempleHours * (2 + Data.templeLevel));
        /// <summary>One crystal for every 4 full hours away.</summary>
        public static int TempleCrystalsPending() => (int)(TempleHours / 4.0);

        public static int CollectTemple(int mult = 1)
        {
            int g = TemplePending() * mult;
            if (g <= 0) return 0;
            Add(Currency.Gold, g);
            Add(Currency.Essence, TempleEssencePending() * mult);
            Add(Currency.Crystals, TempleCrystalsPending() * mult);
            Data.templeLastCollectTicks = DateTime.UtcNow.Ticks;
            Save();
            return g;
        }

        public static bool UpgradeTemple()
        {
            if (Data.templeLevel >= 10) { Notify("Temple at max level"); return false; }
            CollectTemple();
            if (!TrySpend(Currency.Gold, TempleUpgradeCost)) return false;
            Data.templeLevel++;
            Save();
            return true;
        }
    }
}
