using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.InteropServices;
using UnityEngine;

namespace OneGodArmy
{
    /// <summary>Weekend event: double battle gold on Saturday and Sunday (the player's own clock).</summary>
    public static class Weekend
    {
        public static bool Active
        {
            get { var d = DateTime.Now.DayOfWeek; return d == DayOfWeek.Saturday || d == DayOfWeek.Sunday; }
        }
        public const int GoldMultiplier = 2;

        /// <summary>Time left until Monday 00:00.</summary>
        public static string EndsIn
        {
            get
            {
                var now = DateTime.Now;
                int days = ((int)DayOfWeek.Monday - (int)now.DayOfWeek + 7) % 7;
                if (days == 0) days = 7;
                var left = now.Date.AddDays(days) - now;
                return left.TotalHours >= 24 ? $"{(int)left.TotalDays}d {left.Hours}h" : $"{left.Hours}h {left.Minutes}m";
            }
        }
    }

    /// <summary>Last week's top 10 on the Endless leaderboard get crystals and a chest, once per week.</summary>
    public static class LeaderboardRewards
    {
        public static (int crystals, ChestId chest) For(int rank) =>
            rank == 1 ? (500, ChestId.Legendary) :
            rank <= 3 ? (300, ChestId.Mythic) :
            (150, ChestId.Royal);

        /// <summary>Last week's place when it earns a reward that is not taken yet, else 0.</summary>
        public static int Pending
        {
            get
            {
                var b = Leaderboard.Last;
                if (b == null || b.last == null || b.last.rank < 1 || b.last.rank > 10 || string.IsNullOrEmpty(b.last.week)) return 0;
                return Profile.Data.lbRewardWeek == b.last.week ? 0 : b.last.rank;
            }
        }

        public static bool Claim()
        {
            int rank = Pending;
            if (rank == 0) return false;
            var (crystals, chest) = For(rank);
            Profile.Add(Currency.Crystals, crystals);
            Profile.Data.chestInventory.Add(chest);
            Profile.Data.lbRewardWeek = Leaderboard.Last.last.week;
            Profile.Save();
            return true;
        }
    }

    /// <summary>Collection rewards: milestones for each playable god's whole army.</summary>
    public static class Collection
    {
        public struct Milestone
        {
            public string key, label;
            public int crystals;
            public ChestId? chest;
            public int progress, target;
            public bool Done => progress >= target;
            public bool Claimed => Profile.Data.collectionClaimed.Contains(key);
            public bool Ready => Done && !Claimed;
        }

        static readonly (string id, string label, int level, int crystals, ChestId? chest)[] Steps =
        {
            ("all", "Unlock every hero", 1, 100, ChestId.Royal),
            ("lv5", "Every hero at level 5", 5, 200, ChestId.Epic),
            ("lv10", "Every hero at level 10", 10, 400, ChestId.Mythic),
            ("lv15", "Every hero at level 15", 15, 800, ChestId.Legendary),
        };

        public static IEnumerable<GodDefinition> Gods => GameDatabase.Instance.gods.Where(g => g.playable && g.heroes.Count > 0);

        public static List<Milestone> For(GodDefinition g)
        {
            var list = new List<Milestone>();
            foreach (var s in Steps)
            {
                int have = g.heroes.Count(h => h != null && (Profile.Hero(h.id)?.unlocked ?? false) && Profile.Hero(h.id).level >= s.level);
                list.Add(new Milestone { key = g.id + "_" + s.id, label = s.label, crystals = s.crystals, chest = s.chest, progress = have, target = g.heroes.Count });
            }
            return list;
        }

        public static int ReadyCount => Gods.Sum(g => For(g).Count(m => m.Ready));

        public static bool Claim(Milestone m)
        {
            if (!m.Ready) return false;
            Profile.Add(Currency.Crystals, m.crystals);
            if (m.chest.HasValue) Profile.Data.chestInventory.Add(m.chest.Value);
            Profile.Data.collectionClaimed.Add(m.key);
            Profile.Save();
            return true;
        }
    }

    /// <summary>Friend challenge: a link that opens the game with "beat my Endless wave".</summary>
    public static class Challenge
    {
#if UNITY_WEBGL && !UNITY_EDITOR
        [DllImport("__Internal")] static extern string OGA_InviteLink(string wave, string from);
        [DllImport("__Internal")] static extern string OGA_InviteParam(string name);
        [DllImport("__Internal")] static extern void OGA_ArmShareLink(string text, string url);
#endif
        /// <summary>Links work where the game runs in a browser.</summary>
        public static bool Supported => Application.platform == RuntimePlatform.WebGLPlayer || Application.isEditor;

        public static string PlayerName => CrazyGames.Active ? (CrazyGames.UserName ?? "A friend") : (Account.LoggedIn ? Account.Name : Profile.Data.playerName);

        public static string Link(int wave)
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            return OGA_InviteLink(wave.ToString(), PlayerName);
#else
            return "https://example.invalid/one-god-army?challenge=" + wave + "&from=" + Uri.EscapeDataString(PlayerName);
#endif
        }

        public static string Text(int wave) => $"I reached wave {wave} in One God Army. Can you beat me?";

        /// <summary>Called on pointer-down of the share button so the share runs inside the tap.</summary>
        public static void Arm(int wave)
        {
            var url = Link(wave);
#if UNITY_WEBGL && !UNITY_EDITOR
            OGA_ArmShareLink(Text(wave), url);
#else
            GUIUtility.systemCopyBuffer = Text(wave) + " " + url;
#endif
        }

        static bool read;
        static int wave;
        static string from;
        /// <summary>The challenge this page was opened with, if any (read once).</summary>
        public static bool Incoming(out int w, out string who)
        {
            if (!read)
            {
                read = true;
#if UNITY_WEBGL && !UNITY_EDITOR
                try
                {
                    int.TryParse(OGA_InviteParam("challenge"), out wave);
                    from = OGA_InviteParam("from");
                }
                catch (Exception e) { Debug.LogWarning("[Challenge] " + e.Message); }
#endif
                if (!string.IsNullOrEmpty(from))
                {
                    var clean = new string(from.Where(c => char.IsLetterOrDigit(c) || c == '_' || c == ' ' || c == '.' || c == '-').ToArray()).Trim();
                    from = clean.Length > 20 ? clean.Substring(0, 20) : clean;
                }
                if (string.IsNullOrEmpty(from)) from = "A friend";
                wave = Mathf.Clamp(wave, 0, 5000);
            }
            w = wave; who = from;
            return wave > 0;
        }

        static bool shown;
        /// <summary>True once per session, the first time the menu can show the challenge.</summary>
        public static bool TakeIncoming(out int w, out string who)
        {
            bool has = Incoming(out w, out who);
            if (!has || shown) return false;
            shown = true;
            return true;
        }
    }
}
