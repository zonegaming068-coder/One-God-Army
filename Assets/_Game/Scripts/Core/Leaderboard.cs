using System;
using UnityEngine;

namespace OneGodArmy
{
    /// <summary>
    /// Weekly Endless leaderboard on the game's Supabase server (Tools/supabase_leaderboard.sql).
    /// Account players are known by their token; CrazyGames players by a random player id and their CrazyGames username.
    /// A run's wave is kept in the save until the server has it, so a score made offline is sent later.
    /// </summary>
    public static class Leaderboard
    {
        [Serializable] public class Entry { public string name; public int score; public string god; public bool mine; }
        [Serializable] public class Me { public int score; public int rank; }
        [Serializable] public class LastWeek { public string week; public int score; public int rank; }
        [Serializable] public class Board { public int ends_in; public int players; public Entry[] top; public Me me; public LastWeek last; }

        public static bool Available => !string.IsNullOrEmpty(OnlineConfig.Url) && !string.IsNullOrEmpty(OnlineConfig.Key);

        /// <summary>Who the board knows the player as: a game account, or a CrazyGames username. Guests can only look.</summary>
        public static bool CanJoin => Available && (Account.LoggedIn || (CrazyGames.Active && CrazyGames.UserName != null));

        public static Board Last { get; private set; }
        public static float LastTime { get; private set; } = -999f;
        public static bool Loading { get; private set; }
        public static bool Failed { get; private set; }

        static string PlayerId
        {
            get
            {
                var d = Profile.Data;
                if (string.IsNullOrEmpty(d.playerId)) { d.playerId = Guid.NewGuid().ToString(); Profile.Save(); }
                return d.playerId;
            }
        }

        static string Ids => "\"p_token\":" + (Account.LoggedIn ? Account.Q(Account.Token) : "null") + ",\"p_player\":" + Account.Q(PlayerId);

        /// <summary>Called when an Endless run ends.</summary>
        public static void Submit(int wave)
        {
            if (SaveSystem.Suspended || wave < 1 || !CanJoin) return;
            if (wave > Profile.Data.lbPending) { Profile.Data.lbPending = wave; Profile.Save(); }
            Flush(null);
        }

        static void Flush(Action done)
        {
            int wave = Profile.Data.lbPending;
            if (wave < 1 || !CanJoin) { done?.Invoke(); return; }
            string name = CrazyGames.Active ? CrazyGames.UserName : Account.Name;
            var json = "{" + Ids + ",\"p_name\":" + Account.Q(name) + ",\"p_score\":" + wave + ",\"p_god\":" + Account.Q(Profile.Data.selectedGod.ToString()) + "}";
            Account.Runner.StartCoroutine(Account.Rpc("oga_submit_score", json, (ok, body) =>
            {
                if (ok && Profile.Data.lbPending == wave) { Profile.Data.lbPending = 0; Profile.Save(); LastTime = -999f; }
                done?.Invoke();
            }));
        }

        /// <summary>Sends any waiting score, then loads this week's board. done runs on the main thread.</summary>
        public static void Refresh(Action done)
        {
            if (!Available || Loading) return;
            Loading = true;
            Flush(() =>
            {
                Account.Runner.StartCoroutine(Account.Rpc("oga_leaderboard", "{" + Ids + "}", (ok, body) =>
                {
                    Loading = false;
                    Failed = !ok;
                    if (ok)
                    {
                        try
                        {
                            var b = JsonUtility.FromJson<Board>(body);
                            if (b != null) { b.top ??= new Entry[0]; Last = b; }
                        }
                        catch (Exception e) { Debug.LogWarning("[Leaderboard] bad answer: " + e.Message); Failed = true; }
                    }
                    LastTime = Time.realtimeSinceStartup;
                    done?.Invoke();
                }));
            });
        }

        /// <summary>True when the board should be loaded again (older than a minute).</summary>
        public static bool Stale => Time.realtimeSinceStartup - LastTime > 60f;

        public static string EndsIn(int seconds)
        {
            seconds = Mathf.Max(0, seconds - Mathf.RoundToInt(Time.realtimeSinceStartup - LastTime));
            int d = seconds / 86400, h = seconds % 86400 / 3600, m = seconds % 3600 / 60;
            return d > 0 ? $"{d}d {h}h" : h > 0 ? $"{h}h {m}m" : $"{m}m";
        }
    }
}
