using System.Linq;
using UnityEngine;

namespace OneGodArmy
{
    /// <summary>Computes and grants battle rewards for every mode. All numbers come from GameConfig.</summary>
    public static class BattleRewards
    {
        public const int ChestMeterFull = 100;

        public static BattleResult Grant(BattleManager bm, bool victory)
        {
            var cfg = GameDatabase.Instance.config;
            var s = bm.setup;
            var r = new BattleResult { victory = victory, kills = bm.kills, time = bm.elapsed, wavesCleared = victory ? s.waveCount : bm.wave, title = s.Title };
            float rewardMul = 1f + bm.blessings.Sum(BlessingEffect.RewardPct) / 100f + Gear.Bonus(GearStat.Gold) + ProgressionBonuses.Get(s.god, MetaStat.GoldPct) / 100f;
            float frac = victory ? 1f : cfg.defeatRewardFraction;
            bool firstDaily = false;   // first daily boss / daily challenge win today: a pass bonus

            switch (s.mode)
            {
                case GameMode.Campaign:
                {
                    int stageNumber = s.world * 10 + s.stage;
                    r.gold = Mathf.RoundToInt((cfg.victoryGoldBase + cfg.victoryGoldPerStage * stageNumber) * frac * rewardMul) + bm.goldFromKills;
                    r.playerXp = Mathf.RoundToInt((cfg.victoryXpBase + stageNumber * 3) * frac);
                    r.godXp = Mathf.RoundToInt((cfg.godXpPerBattle + stageNumber * 4) * frac);
                    if (victory)
                    {
                        float hp = bm.god.HpFraction;
                        r.stars = hp > 0.7f ? 3 : hp > 0.35f ? 2 : 1;
                        r.firstClear = Profile.RecordStageWin(s.world, s.stage, r.stars);
                        if (s.IsWorldBossStage && Gear.GrantUnique(s.world) is GearItem bu) r.gear.Add(bu); // the boss's own item, once
                        if (r.firstClear)
                        {
                            r.crystals += cfg.crystalsFirstClear + (s.IsWorldBossStage ? cfg.bossStageCrystals : 0);
                            // Early heroes so a full deck can be built quickly.
                            int idx = s.world * 10 + s.stage;
                            if (s.world == 0 && idx < cfg.earlyRewardHeroes.Length && s.god == GodId.Zeus)
                            {
                                var h = GameDatabase.Instance.Hero(cfg.earlyRewardHeroes[idx]);
                                if (h != null && !Profile.IsUnlocked(h)) { Profile.AddHeroCards(h.id, 1); r.newHeroes.Add(h); }
                            }
                            else if (s.stage <= 2)
                            {
                                // other gods: unlock the next locked hero of their army
                                var h = GameDatabase.Instance.God(s.god).heroes.Where(x => !Profile.IsUnlocked(x)).OrderBy(x => x.rarity).FirstOrDefault();
                                if (h != null && h.rarity <= Rarity.Epic) { Profile.AddHeroCards(h.id, 1); r.newHeroes.Add(h); }
                            }
                            if (s.IsWorldBossStage)
                            {
                                var w = s.World;
                                var wp = Profile.World(s.world);
                                if (!wp.completionClaimed)
                                {
                                    wp.completionClaimed = true;
                                    r.gold += w.completionGold;
                                    r.crystals += w.completionCrystals;
                                    r.shards += w.completionShards;
                                    r.chest = ChestId.Royal;
                                    r.gear.Add(Gear.Drop(Gear.GoodDrop));
                                }
                            }
                        }
                        else if (Random.Range(0, 100) < cfg.crystalsReplayChance) r.crystals += cfg.crystalsReplay;
                        if (r.chest == null && (s.stage % 3 == 2 || Random.value < 0.25f)) r.chest = ChestId.Battle;
                        r.trophies = cfg.trophiesPerWin;
                        r.essence = 2 + s.world;
                    }
                    else r.trophies = -cfg.trophiesPerLoss;
                    break;
                }
                case GameMode.EndlessSurvival:
                {
                    int waves = bm.wave;
                    r.wavesCleared = waves;
                    r.startWave = Mathf.Max(1, s.startWave);
                    r.previousBest = Profile.Data.endlessBestWave;
                    // a checkpoint start pays for the waves played, plus a part of the skipped ones
                    int played = Mathf.Max(0, waves - (r.startWave - 1));
                    int paid = played + Mathf.RoundToInt((waves - played) * 0.25f);
                    r.gold = Mathf.RoundToInt(cfg.endlessGoldPerWave * paid * rewardMul) + bm.goldFromKills;
                    r.crystals = paid / 10 * cfg.endlessCrystalsPer10Waves;
                    r.playerXp = 10 + paid * 6;
                    r.godXp = 20 + paid * cfg.endlessGodXpPerWave;
                    r.essence = paid / 3;
                    if (waves > Profile.Data.endlessBestWave) { Profile.Data.endlessBestWave = waves; r.crystals += 10; }
                    Leaderboard.Submit(waves);
                    if (waves >= 10) r.chest = ChestId.Battle;
                    if (played >= 10) r.gear.Add(Gear.Drop(played >= 30 ? Gear.GreatDrop : played >= 20 ? Gear.GoodDrop : Gear.CommonDrop));
                    r.stars = waves >= 20 ? 3 : waves >= 10 ? 2 : waves >= 5 ? 1 : 0;
                    break;
                }
                case GameMode.TitanHunt when s.daily:
                {
                    // first win of the day pays a Royal Chest; later tries are for fun and a little gold
                    bool first = victory && Profile.Data.dailyBossWon != BattleSetup.DailyKey;
                    r.gold = Mathf.RoundToInt((first ? 600 : 150) * frac * rewardMul) + bm.goldFromKills;
                    r.playerXp = Mathf.RoundToInt(60 * frac);
                    r.godXp = Mathf.RoundToInt(90 * frac);
                    r.essence = victory ? 20 : 4;
                    if (victory) r.stars = 3;
                    if (first)
                    {
                        firstDaily = true;
                        Profile.Data.dailyBossWon = BattleSetup.DailyKey;
                        Profile.Data.dailyBossStreak = Profile.Data.dailyBossLast == System.DateTime.UtcNow.AddDays(-1).ToString("yyyyMMdd") ? Profile.Data.dailyBossStreak + 1 : 1;
                        Profile.Data.dailyBossLast = BattleSetup.DailyKey;
                        r.crystals = 20 + Mathf.Min(6, Profile.Data.dailyBossStreak) * 5;
                        r.chest = ChestId.Royal;
                        r.gear.Add(Gear.Drop(Gear.GreatDrop));
                        if (Random.value < 0.3f && Gear.GrantUnique(s.world) is GearItem du) r.gear.Add(du);
                    }
                    break;
                }
                case GameMode.DailyChallenge:
                {
                    // first win of the day pays crystals, a chest and an item; replays give a little gold
                    bool first = victory && !DailyChallenge.WonToday;
                    r.gold = Mathf.RoundToInt((first ? DailyChallenge.FirstWinGold : DailyChallenge.ReplayGold) * frac * rewardMul) + bm.goldFromKills;
                    r.playerXp = Mathf.RoundToInt(70 * frac);
                    r.godXp = Mathf.RoundToInt(90 * frac);
                    r.essence = victory ? 12 : 3;
                    if (victory)
                    {
                        r.stars = 3;
                        Profile.Data.challengesWon++;
                    }
                    if (first)
                    {
                        firstDaily = true;
                        Profile.Data.challengeWon = BattleSetup.DailyKey;
                        r.crystals = DailyChallenge.FirstWinCrystals;
                        r.chest = ChestId.Battle;
                        r.gear.Add(Gear.Drop(Gear.GoodDrop));
                    }
                    break;
                }
                case GameMode.TitanHunt:
                {
                    r.gold = Mathf.RoundToInt(400 * frac * rewardMul * (1 + Profile.Data.titanHuntBest * 0.2f));
                    r.playerXp = Mathf.RoundToInt(60 * frac);
                    r.godXp = Mathf.RoundToInt(90 * frac);
                    r.essence = victory ? 15 : 4;
                    if (victory)
                    {
                        Profile.Data.titanHuntBest++;
                        r.shards = 3 + s.world * 2;
                        r.crystals = 10;
                        r.stars = 3;
                        r.chest = ChestId.Battle;
                        r.gear.Add(Gear.Drop(Profile.Data.titanHuntBest >= 8 ? Gear.GreatDrop : Gear.GoodDrop));
                        if (Random.value < 0.25f && Gear.GrantUnique(s.world) is GearItem tu) r.gear.Add(tu);
                    }
                    break;
                }
                case GameMode.TowerOfGods:
                {
                    r.gold = Mathf.RoundToInt((150 + s.floor * 40) * frac * rewardMul) + bm.goldFromKills;
                    r.playerXp = Mathf.RoundToInt((40 + s.floor * 5) * frac);
                    r.godXp = Mathf.RoundToInt((50 + s.floor * 6) * frac);
                    if (victory)
                    {
                        r.stars = 3;
                        if (s.floor >= Profile.Data.towerFloor)
                        {
                            Profile.Data.towerFloor = s.floor + 1;
                            r.crystals = (s.floor + 1) % 5 == 0 ? 50 : 8;
                            r.shards = (s.floor + 1) % 5 == 0 ? 5 : 0;
                            r.firstClear = true;
                        }
                        if ((s.floor + 1) % 5 == 0) r.chest = ChestId.Royal;
                    }
                    break;
                }
                case GameMode.DivineDungeon:
                {
                    r.gold = Mathf.RoundToInt(300 * frac * rewardMul) + bm.goldFromKills;
                    r.playerXp = Mathf.RoundToInt(50 * frac);
                    r.godXp = Mathf.RoundToInt(70 * frac);
                    if (victory)
                    {
                        r.stars = 3;
                        r.crystals = 12;
                        r.essence = 8;
                        r.chest = ChestId.Battle;
                        Profile.Data.dungeonBest++;
                    }
                    break;
                }
            }

            if (victory)
            {
                Profile.Data.stats.battlesWon++;
                Profile.Track(QuestType.WinBattles, 1);
            }
            if (Weekend.Active) r.gold *= Weekend.GoldMultiplier;
            Profile.Add(Currency.Gold, r.gold);
            Profile.Add(Currency.Crystals, r.crystals);
            Profile.Add(Currency.DivineShards, r.shards);
            Profile.Add(Currency.Essence, r.essence);
            Profile.Add(Currency.Trophies, r.trophies);
            Profile.AddPlayerXp(r.playerXp);
            Profile.AddGodXp(s.god, r.godXp);
            if (r.chest.HasValue) Profile.Data.chestInventory.Add(r.chest.Value);
            // every battle fills the chest meter a little, a win more; a full meter is a free chest
            r.meterBefore = Profile.Data.chestMeter;
            int points = victory ? 34 : 12 + Mathf.Min(22, bm.wave * 2);
            Profile.Data.chestMeter += points;
            if (Profile.Data.chestMeter >= ChestMeterFull)
            {
                Profile.Data.chestMeter -= ChestMeterFull;
                Profile.Data.chestInventory.Add(ChestId.Battle);
                r.meterChest = true;
            }
            r.meterAfter = Profile.Data.chestMeter;
            r.passBefore = SeasonPass.Points;
            SeasonPass.AddPoints(SeasonPass.PointsFor(s, victory, firstDaily, Mathf.Max(0, bm.wave - (s.startWave - 1))));
            r.passAfter = SeasonPass.Points;
            if (!Profile.Data.tutorialDone && victory) Profile.Data.tutorialDone = true;
            Profile.Save();
            return r;
        }
    }
}
