using System;
using System.Globalization;
using UnityEngine;

namespace OneGodArmy
{
    /// <summary>
    /// Olympus Pass: a free season track that runs for one calendar month (UTC). Every battle gives pass points
    /// (a win more, the daily challenge and daily boss a bonus), every 100 points is a tier, and each of the 30 tiers
    /// has a reward to claim. A new month starts a new season from tier 0.
    /// </summary>
    public static class SeasonPass
    {
        public const int Tiers = 30, PointsPerTier = 100;
        public const int WinPoints = 25, LossPoints = 8, DailyBonus = 60;

        public enum Kind { Gold, Crystals, Essence, Chest, Armory }

        public struct Reward
        {
            public Kind kind;
            public int amount;          // gold / crystals / essence
            public ChestId chest;       // Chest
            public int armory;          // Armory: index into GearChests.Kinds
            public bool big;            // milestone tiers
        }

        public static string Season => DateTime.UtcNow.ToString("yyyyMM", CultureInfo.InvariantCulture);
        public static string SeasonName => DateTime.UtcNow.ToString("MMMM", CultureInfo.InvariantCulture).ToUpperInvariant();

        public static TimeSpan EndsIn
        {
            get
            {
                var now = DateTime.UtcNow;
                return new DateTime(now.Year, now.Month, 1, 0, 0, 0, DateTimeKind.Utc).AddMonths(1) - now;
            }
        }

        static void Roll()
        {
            var d = Profile.Data;
            if (d.passSeason == Season) return;
            d.passSeason = Season;
            d.passPoints = 0;
            d.passClaimed = 0;
        }

        public static int Points { get { Roll(); return Profile.Data.passPoints; } }
        public static int Tier => Mathf.Min(Tiers, Points / PointsPerTier);
        public static int Claimed { get { Roll(); return Profile.Data.passClaimed; } }
        public static int ReadyCount => Mathf.Max(0, Tier - Claimed);

        public static void AddPoints(int n)
        {
            if (n <= 0) return;
            Roll();
            int before = Tier;
            Profile.Data.passPoints = Mathf.Min(Tiers * PointsPerTier, Profile.Data.passPoints + n);
            if (Tier > before) Profile.Notify(string.Format(Loc.T("Olympus Pass tier {0} reached!"), Tier));
        }

        /// <summary>Tier rewards (1-based). Every 5th tier is a milestone with a chest or an Armory.</summary>
        public static Reward RewardOf(int tier)
        {
            switch (tier)
            {
                case 5: return new Reward { kind = Kind.Chest, chest = ChestId.Royal, big = true };
                case 10: return new Reward { kind = Kind.Armory, armory = 1, big = true };
                case 15: return new Reward { kind = Kind.Chest, chest = ChestId.Epic, big = true };
                case 20: return new Reward { kind = Kind.Armory, armory = 2, big = true };
                case 25: return new Reward { kind = Kind.Chest, chest = ChestId.Mythic, big = true };
                case 30: return new Reward { kind = Kind.Chest, chest = ChestId.Legendary, big = true };
            }
            int k = tier % 5;
            int step = tier / 5;
            return k switch
            {
                1 => new Reward { kind = Kind.Gold, amount = 400 + step * 150 },
                2 => new Reward { kind = Kind.Crystals, amount = 15 + step * 5 },
                3 => new Reward { kind = Kind.Essence, amount = 25 + step * 10 },
                _ => step % 2 == 0 ? new Reward { kind = Kind.Chest, chest = ChestId.Basic } : new Reward { kind = Kind.Armory, armory = 0 },
            };
        }

        public static string Label(Reward r) => r.kind switch
        {
            Kind.Gold => string.Format(Loc.T("{0} Gold"), UI.Format(r.amount)),
            Kind.Crystals => string.Format(Loc.T("{0} Crystals"), r.amount),
            Kind.Essence => string.Format(Loc.T("{0} Essence"), r.amount),
            Kind.Armory => Loc.T(GearChests.Kinds[r.armory].name),
            _ => Loc.T(GameDatabase.Instance.Chest(r.chest)?.displayName ?? "Chest"),
        };

        /// <summary>Claims the next ready tier. Returns the opened armory (shown by the caller) or null.</summary>
        public static ChestReward ClaimNext(out bool ok)
        {
            ok = false;
            if (ReadyCount <= 0) return null;
            var d = Profile.Data;
            int tier = d.passClaimed + 1;
            var r = RewardOf(tier);
            ChestReward opened = null;
            switch (r.kind)
            {
                case Kind.Gold: Profile.Add(Currency.Gold, r.amount); break;
                case Kind.Crystals: Profile.Add(Currency.Crystals, r.amount); break;
                case Kind.Essence: Profile.Add(Currency.Essence, r.amount); break;
                case Kind.Chest: d.chestInventory.Add(r.chest); break;
                case Kind.Armory: opened = GearChests.Open(GearChests.Kinds[r.armory]); break;
            }
            d.passClaimed = tier;
            Profile.Save();
            ok = true;
            return opened;
        }

        /// <summary>Pass points for a finished battle.</summary>
        public static int PointsFor(BattleSetup s, bool victory, bool firstDaily, int wavesPlayed)
        {
            int p = victory ? WinPoints : LossPoints;
            if (s.mode == GameMode.EndlessSurvival) p = LossPoints + Mathf.Min(42, wavesPlayed * 2);
            if (firstDaily) p += DailyBonus;
            return p;
        }
    }
}
