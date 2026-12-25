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
