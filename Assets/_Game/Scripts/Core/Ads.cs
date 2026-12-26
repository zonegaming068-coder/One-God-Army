using System;
using System.Runtime.InteropServices;
using AOT;
using UnityEngine;
using UnityEngine.UI;

namespace OneGodArmy
{
    /// <summary>
    /// Video ads through the CrazyGames SDK (Plugins/WebGL/CrazyGames.jslib). Only on CrazyGames: everywhere else
    /// <see cref="Available"/> is false and the game hides every ad button.
    /// Rewarded ads are always the player's choice and pay only when the ad really finished.
    /// While an ad plays the game is muted, paused and the screen is blocked.
    /// </summary>
    public static class Ads
    {
#if UNITY_WEBGL && !UNITY_EDITOR
        [DllImport("__Internal")] static extern void OGA_CG_RequestAd(string type, Action<int> done);
#endif
        /// <summary>Editor only: pretend ads exist (each "ad" succeeds after a second) to see and test the ad buttons.</summary>
        public static bool EditorTest;

        public static bool Available
        {
            get
            {
                if (Iap.Patron) return true;   // Divine Patron: every ad reward without the ad
#if UNITY_EDITOR
                return EditorTest;
#else
                return CrazyGames.Active;
#endif
            }
        }

        public static bool Busy { get; private set; }
        static Action<bool> pending;
        static float savedVolume = 1f, savedTimeScale = 1f;
        static GameObject blocker;

        /// <summary>The player asked for an ad to get a reward. done(true) only when the ad finished.</summary>
        public static void Rewarded(Action<bool> done) => Request("rewarded", done);

        /// <summary>A short ad at a natural break. done always runs (the game goes on whether or not an ad showed).</summary>
        public static void Midgame(Action done) => Request("midgame", _ => done?.Invoke());

        // midgame pacing: at most one every few minutes and never before the player has warmed up
        const float MidgameGap = 180f;
        const int MidgameEveryBattles = 2;
        static float lastAdAt = -9999f;
        static int battlesSinceAd;

        /// <summary>Called when a battle is about to start from a result screen or the menu. Shows a midgame ad now and then.</summary>
        public static void BeforeBattle(Action start)
        {
            battlesSinceAd++;
            bool due = Available && !Iap.Patron && !Busy && Profile.Data.stats.battlesPlayed >= 3
                && battlesSinceAd > MidgameEveryBattles && Time.realtimeSinceStartup - lastAdAt > MidgameGap;
            if (!due) { start(); return; }
            battlesSinceAd = 0;
            Midgame(start);
        }

        static void Request(string type, Action<bool> done)
        {
            if (Iap.Patron && type == "rewarded") { done?.Invoke(true); return; }
            if (Iap.Patron) { done?.Invoke(false); return; }   // no midgame ads for a patron
            if (!Available || Busy) { done?.Invoke(false); return; }
            Busy = true;
            pending = done;
            savedVolume = AudioListener.volume;
            savedTimeScale = Time.timeScale;
            AudioListener.volume = 0f;
            Time.timeScale = 0f;
            ShowBlocker();
#if UNITY_WEBGL && !UNITY_EDITOR
            OGA_CG_RequestAd(type, OnDone);
#else
            Runner.Instance.Invoke(() => OnDone(1), 1f);
#endif
        }

        [MonoPInvokeCallback(typeof(Action<int>))]
        static void OnDone(int ok)
        {
            if (!Busy) return;
            Busy = false;
            lastAdAt = Time.realtimeSinceStartup;
            AudioListener.volume = savedVolume;
            Time.timeScale = savedTimeScale;
            if (blocker != null) UnityEngine.Object.Destroy(blocker);
            var d = pending; pending = null;
            d?.Invoke(ok == 1);
        }

        /// <summary>A dark full-screen layer so nothing can be tapped while the ad is up.</summary>
        static void ShowBlocker()
        {
            var c = UI.CreateCanvas("AdBlocker", 2000);
            blocker = c.gameObject;
            UnityEngine.Object.DontDestroyOnLoad(blocker);
            var bg = UI.Img(c.transform, null, new Color(0f, 0f, 0f, 0.75f), "dim", true);
            bg.rectTransform.Stretch();
            UI.Text(c.transform, "Loading ad…", 48, Color.white, true).rectTransform.Stretch();
        }

        /// <summary>Small helper object for the editor's pretend ads (Invoke needs a MonoBehaviour).</summary>
        class Runner : MonoBehaviour
        {
            static Runner inst;
            public static Runner Instance
            {
                get
                {
                    if (inst == null) { var go = new GameObject("AdsRunner"); DontDestroyOnLoad(go); inst = go.AddComponent<Runner>(); }
                    return inst;
                }
            }
            public void Invoke(Action a, float seconds) => StartCoroutine(After(a, seconds));
            System.Collections.IEnumerator After(Action a, float s) { yield return new WaitForSecondsRealtime(s); a(); }
        }
    }
}
