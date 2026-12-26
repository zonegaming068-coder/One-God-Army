using OneGodArmy.Audio;

namespace OneGodArmy
{
    /// <summary>
    /// Gameplay-facing audio hooks (replaces the empty stub that lived in Core/Fonts.cs). Gameplay code calls
    /// Sfx.Play("event") at animation events or gameplay events; the AudioManager does pooling, variations,
    /// priorities and anti-stacking. Old hook names ("button", "ability", ...) are mapped in AudioEventLibrary.Legacy.
    /// </summary>
    public static class Sfx
    {
        static readonly string[] WorldMusic =
            { "mus_olympus", "mus_underworld", "mus_atlantis", "mus_sparta", "mus_egypt", "mus_asgard", "mus_titans", "mus_chaos" };

        /// <summary>Event prefix of the god in the current battle: zeus, hades or pos.</summary>
        public static string God { get; private set; } = "zeus";
        static int world;
        static bool endless;

        /// <summary>Existing settings slider (Profile.settings.sfx): drives every SFX bus.</summary>
        public static float Volume
        {
            get => AudioManager.Ensure().GetVolume(AudioBus.CombatSfx);
            set
            {
                var a = AudioManager.Ensure();
                a.SetVolume(AudioBus.CombatSfx, value, false);
                a.SetVolume(AudioBus.UI, value, false);
                a.SetVolume(AudioBus.GodAbilities, value, false);
                a.SetVolume(AudioBus.Ambience, value, false);
                a.SetVolume(AudioBus.Voice, value, true);
            }
        }

        /// <summary>Existing settings slider (Profile.settings.music).</summary>
        public static float MusicVolume
        {
            get => AudioManager.Ensure().GetVolume(AudioBus.Music);
            set => AudioManager.Ensure().SetVolume(AudioBus.Music, value);
        }

        public static bool Muted
        {
            get => AudioManager.Ensure().IsMuted(AudioBus.Master);
            set => AudioManager.Ensure().SetMute(AudioBus.Master, value);
        }

        /// <summary>Call once at battle start so god-specific and world-specific audio resolves correctly.</summary>
        public static void BattleContext(GodId god, int worldIndex, bool isEndless)
        {
            God = GodPrefix(god);
            world = worldIndex;
            endless = isEndless;
            AudioEventLibrary.Preload(GodEvents(God));
        }

        public static string GodPrefix(GodId god) => god switch { GodId.Hades => "hades", GodId.Poseidon => "pos", _ => "zeus" };

        static System.Collections.Generic.IEnumerable<string> GodEvents(string g)
        {
            yield return g + "_attack"; yield return g + "_hit"; yield return g + "_special"; yield return g + "_spawn"; yield return g + "_summon";
            yield return g + "_ult_activate"; yield return g + "_ult_loop"; yield return g + "_ult_end";
            if (g == "zeus") { yield return "zeus_projectile"; yield return "zeus_impact"; }
            if (g == "hades") { yield return "hades_projectile"; yield return "hades_absorb"; yield return "hades_hands_rise"; yield return "hades_hands_slam"; }
            if (g == "pos") { yield return "pos_projectile"; yield return "pos_impact"; }
        }

        /// <summary>Play a sound event. "{god}" in the name is replaced with the current god prefix.</summary>
        public static void Play(string id) => PlayHandle(id, 1f);

        public static void Play(string id, float volume) => PlayHandle(id, volume);

        /// <summary>Like Play but returns a handle for Stop (used for loops such as ultimate loops).</summary>
        public static int PlayHandle(string id, float volume = 1f, float pitch = 1f)
        {
            if (string.IsNullOrEmpty(id)) return 0;
            if (AudioEventLibrary.Legacy.TryGetValue(id, out var mapped)) id = mapped;
            if (id.IndexOf('{') >= 0) id = id.Replace("{god}", God);
            return AudioManager.Ensure().Play(id, volume, pitch);
        }

        public static void Stop(int handle, float fade = 0.25f)
        {
            if (AudioManager.Instance != null) AudioManager.Instance.Stop(handle, fade);
        }

        /// <summary>Music hooks: menu, battle (world track or endless), boss, godselect, victory, defeat, or any mus_* id.</summary>
        public static void Music(string id)
        {
            var a = AudioManager.Ensure();
            switch (id)
            {
                case "menu": CombatAudio.BattleEnded(); a.PlayMusic("mus_menu"); break;
                case "battle": a.PlayMusic(endless ? "mus_endless" : WorldMusic[System.Math.Clamp(world, 0, WorldMusic.Length - 1)]); break;
                case "boss": a.PlayMusic("mus_boss", 0.8f); break;
                case "godselect": a.PlayMusic("mus_godselect"); break;
                case "victory": a.PlayStinger("mus_victory"); break;
                case "defeat": a.PlayStinger("mus_defeat"); break;
                case null: case "": a.StopMusic(); break;
                default: a.PlayMusic(id.StartsWith("mus_") ? id : "mus_" + id); break;
            }
        }

        public static void StopAll()
        {
            if (AudioManager.Instance != null) AudioManager.Instance.StopAllSfx();
        }

        /// <summary>Wrap a fullscreen ad with these so game audio pauses and resumes.</summary>
        public static void AdStarted() => AudioManager.Ensure().SetAdPlaying(true);
        public static void AdFinished() => AudioManager.Ensure().SetAdPlaying(false);
    }
}
