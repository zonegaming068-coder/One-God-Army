using UnityEngine;

namespace OneGodArmy
{
    /// <summary>Entry point and screen flow (menu <-> battle). Boots automatically in any scene.</summary>
    public class App : MonoBehaviour
    {
        public static App Instance { get; private set; }
        GameObject menuRoot, battleRoot, hudRoot;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void AutoBoot()
        {
            if (Instance != null || FindAnyObjectByType<App>() != null) return;
            new GameObject("[OneGodArmy]").AddComponent<App>();
        }

        void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
            DontDestroyOnLoad(gameObject);
            Application.targetFrameRate = 60;
            QualitySettings.vSyncCount = 0;
            Screen.sleepTimeout = SleepTimeout.NeverSleep;
            Profile.Init();
            Iap.Init();
            ApplySettings();
            Profile.Toast -= Toaster.Show;
            Profile.Toast += Toaster.Show;
            Profile.PlayerLevelUp -= OnPlayerLevelUp;
            Profile.PlayerLevelUp += OnPlayerLevelUp;
        }

        static void OnPlayerLevelUp(int level) { Sfx.Play("ui_player_levelup"); UIFx.Celebrate("level_up"); }

        void Start()
        {
            // Remove template objects that would fight our camera/UI.
            foreach (var cam in FindObjectsByType<Camera>())
                if (cam != Camera.main) Destroy(cam.gameObject);
            CrazyGames.ApplyUserName();
            if (Account.NeedsLogin) { ShowLogin(); return; }
            FirstScreen();
            Account.Resume(OnAccountChanged);
        }

        /// <summary>Accounts: the name / login screen in front of the menu (the menu is built behind it once it closes).</summary>
        void ShowLogin()
        {
            Time.timeScale = 1f;
            BattlefieldView.SetupCamera(5.2f);
            LoginScreen.Show(FirstScreen);
        }

        /// <summary>A brand-new player lands straight in the first battle (with its hints); everyone else sees the menu.</summary>
        void FirstScreen()
        {
            var d = Profile.Data;
            if (!d.tutorialDone && d.stats.battlesPlayed == 0) { StartBattle(BattleSetup.Campaign(0, 0)); return; }
            ShowMenu();
        }

        /// <summary>After the account answered at start: a newer save came down (rebuild the menu) or the session is gone (ask again).</summary>
        void OnAccountChanged(bool askAgain)
        {
            if (battleRoot != null) return;   // already fighting: the next menu shows the new data
            Cleanup();
            if (askAgain) ShowLogin(); else ShowMenu();
        }

        /// <summary>Logs out: saves to the account, clears this device and shows the login screen.</summary>
        public static void LogOut()
        {
            Account.Logout(() => { var a = Instance; a.Cleanup(); a.ShowLogin(); });
        }

        /// <summary>Deletes the account for good and goes back to the login screen. done gets the error code when it failed.</summary>
        public static void DeleteAccount(System.Action<string> failed)
        {
            Account.Delete(err =>
            {
                if (err != null) { failed?.Invoke(err); return; }
                var a = Instance; a.Cleanup(); a.ShowLogin();
            });
        }

        public static void ApplySettings()
        {
            var s = Profile.Data.settings;
            Fx.HighQuality = s.highQualityFx;
            Fx.DamageNumbers = s.showDamageNumbers;
            Haptics.Enabled = s.haptics;
            Sfx.Volume = s.sfx;
            Sfx.MusicVolume = s.music;
        }

        void ShowMenu()
        {
            Time.timeScale = 1f;
            BattlefieldView.SetupCamera(5.2f);
            menuRoot = MainMenu.Create().gameObject;
            Sfx.Music("menu");
        }

        public static void StartBattle(BattleSetup setup) => Ads.BeforeBattle(() => StartBattleNow(setup));

        static void StartBattleNow(BattleSetup setup)
        {
            var a = Instance;
            a.Cleanup();
            Fx.ClearAll();
            UIFx.Transition();
            var bm = BattleManager.Create();
            a.battleRoot = bm.gameObject;
            bm.Begin(setup);
            var hud = BattleHUD.Create(bm);
            a.hudRoot = hud.gameObject;
            if (BattleTutorial.ShouldRun(setup)) BattleTutorial.Attach(hud, bm);
            Profile.Save();
        }

        public static void ReturnToMenu()
        {
            var a = Instance;
            a.Cleanup();
            Fx.ClearAll();
            UIFx.Transition();
            Profile.Save();
            a.ShowMenu();
        }

        void Cleanup()
        {
            if (menuRoot) Destroy(menuRoot);
            if (battleRoot) Destroy(battleRoot);
            if (hudRoot) Destroy(hudRoot);
            menuRoot = battleRoot = hudRoot = null;
            Time.timeScale = 1f;
        }

        void OnApplicationPause(bool paused) { if (paused) Profile.Save(); }
        void OnApplicationQuit() => Profile.Save();

        float saveTimer;
        void Update()
        {
            saveTimer += Time.unscaledDeltaTime;
            if (saveTimer > 10f) { saveTimer = 0; Profile.SaveIfDirty(); }
        }
    }
}
