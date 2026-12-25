using System;
using System.Runtime.InteropServices;
using UnityEngine;

namespace OneGodArmy
{
    /// <summary>
    /// CrazyGames integration through their HTML5 SDK (Plugins/WebGL/CrazyGames.jslib). Only active in the CrazyGames copy
    /// of the web build; everywhere else (editor, Netlify, phones) every call does nothing.
    /// Reports gameplay start/stop (fighting = gameplay; menus, pauses and result screens = breaks) and keeps the
    /// save in the CrazyGames data module so progress follows the player.
    /// </summary>
    public class CrazyGames : MonoBehaviour
    {
#if UNITY_WEBGL && !UNITY_EDITOR
        [DllImport("__Internal")] static extern int OGA_CG_Active();
        [DllImport("__Internal")] static extern void OGA_CG_Gameplay(int on);
        [DllImport("__Internal")] static extern int OGA_CG_SetItem(string key, string value);
        [DllImport("__Internal")] static extern string OGA_CG_GetItem(string key);
        [DllImport("__Internal")] static extern string OGA_CG_UserName();
        [DllImport("__Internal")] static extern void OGA_CG_ShowLogin();
#endif
        public const string SaveKey = "oga_save";

        public static bool Active
        {
            get
            {
#if UNITY_WEBGL && !UNITY_EDITOR
                try { return OGA_CG_Active() == 1; } catch { return false; }
#else
                return false;
#endif
            }
        }

        public static string GetItem(string key)
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            if (!Active) return null;
            return OGA_CG_GetItem(key);   // the runtime copies and frees the returned buffer
#else
            return null;
#endif
        }

        public static bool SetItem(string key, string value)
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            return Active && OGA_CG_SetItem(key, value) == 1;
#else
            return false;
#endif
        }

        /// <summary>The CrazyGames username (unique on their site), or null for a guest or off CrazyGames.</summary>
        public static string UserName
        {
            get
            {
#if UNITY_WEBGL && !UNITY_EDITOR
                if (!Active) return null;
                var n = OGA_CG_UserName();
                return string.IsNullOrEmpty(n) ? null : n;
#else
                return null;
#endif
            }
        }

        public static bool IsGuest => Active && UserName == null;

        /// <summary>CrazyGames' own login window (guests only). The page reloads after a login, bringing the account's save.</summary>
        public static void ShowLogin()
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            if (Active) OGA_CG_ShowLogin();
#endif
        }

        /// <summary>On CrazyGames the player's name is their CrazyGames username; guests are "Guest".</summary>
        public static void ApplyUserName()
        {
            if (!Active) return;
            var n = UserName ?? "Guest";
            if (Profile.Data.playerName != n) { Profile.Data.playerName = n; Profile.Save(); }
        }

        static void Gameplay(bool on)
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            OGA_CG_Gameplay(on ? 1 : 0);
#endif
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            if (!Active) return;
            var go = new GameObject("CrazyGames");
            DontDestroyOnLoad(go);
            go.AddComponent<CrazyGames>();
        }

        bool playing;
        BattleManager bm;

        void Update()
        {
            if (bm == null) bm = FindAnyObjectByType<BattleManager>();
            bool now = bm != null && !bm.paused && Time.timeScale > 0f
                && (bm.state == BattleManager.State.Fighting || bm.state == BattleManager.State.Intro);
            if (now == playing) return;
            playing = now;
            Gameplay(now);
        }
    }
}
