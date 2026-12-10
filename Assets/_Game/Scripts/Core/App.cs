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
            ApplySettings();
            Profile.Toast -= Toaster.Show;
            Profile.Toast += Toaster.Show;
            Profile.PlayerLevelUp -= OnPlayerLevelUp;
            Profile.PlayerLevelUp += OnPlayerLevelUp;
        }

        static void OnPlayerLevelUp(int level) => UIFx.Celebrate("level_up");

        void Start()
        {
            // Remove template objects that would fight our camera/UI.
            foreach (var cam in FindObjectsByType<Camera>())
                if (cam != Camera.main) Destroy(cam.gameObject);
            ShowMenu();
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

        public static void StartBattle(BattleSetup setup)
        {
            var a = Instance;
            a.Cleanup();
            Fx.ClearAll();
            UIFx.Transition();
            var bm = BattleManager.Create();
            a.battleRoot = bm.gameObject;
            bm.Begin(setup);
            a.hudRoot = BattleHUD.Create(bm).gameObject;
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
