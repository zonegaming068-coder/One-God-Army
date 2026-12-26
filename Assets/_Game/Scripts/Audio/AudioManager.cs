using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Audio;

namespace OneGodArmy.Audio
{
    /// <summary>
    /// Runtime audio for One God Army: pooled SFX voices with variations, pitch randomization, priority and
    /// anti-stacking; two-source music with crossfades and stingers; ducking during god ultimates; bus volumes and
    /// mute persisted between sessions; pause, ads and focus handling; WebGL autoplay unlock.
    /// All clips are local assets (no network or API calls at runtime).
    /// </summary>
    [DefaultExecutionOrder(-500)]
    public sealed class AudioManager : MonoBehaviour
    {
        public static AudioManager Instance { get; private set; }

        const int VoiceCount = 24;          // hard cap of simultaneous SFX voices (mobile friendly)
        const int CombatDensityLimit = 10;  // above this many combat voices new ones are attenuated
        const float DuckLevel = 0.4f, DuckAttack = 0.12f, DuckRelease = 0.8f;

        sealed class Voice
        {
            public AudioSource src;
            public AudioEventDef def;
            public float baseVolume;
            public float startTime;
            public int handle;
            public bool paused;
            public float fadeOutLeft, fadeOutTotal;
        }

        readonly Voice[] voices = new Voice[VoiceCount];
        AudioSource musicA, musicB, stinger;
        AudioSource activeMusic;
        string currentMusic;
        float musicFade = 1f, musicFadeTimer, musicFadeDuration;
        AudioSource fadingOut;
        float fadingOutStart;
        float duck = 1f;
        int duckHolds;              // looping duckers (ultimate loops)
        float duckUntil;            // one-shot duckers
        int nextHandle = 1;
        bool gameplayPaused, adPlaying, focusLost;
#if UNITY_WEBGL && !UNITY_EDITOR
        bool webglNeedsUnlock, webglUnlockPending;
#endif
        AudioMixer mixer;
        readonly AudioMixerGroup[] groups = new AudioMixerGroup[7];

        public AudioSettingsData Settings { get; private set; }
        public string CurrentMusic => currentMusic;

        public static AudioManager Ensure()
        {
            if (Instance != null) return Instance;
            var go = new GameObject("[Audio]");
            DontDestroyOnLoad(go);
            return go.AddComponent<AudioManager>();
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { Instance = null; }

        void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
            AudioEventLibrary.MusicReady += OnMusicReady;
            Settings = AudioSettingsData.Load();

            mixer = Resources.Load<AudioMixer>("OGA_Audio/OGA_Mixer");
            if (mixer != null)
            {
                string[] names = { "Master", "Music", "Combat SFX", "UI", "God Abilities", "Ambience", "Voice" };
                for (int i = 0; i < names.Length; i++)
                {
                    var g = mixer.FindMatchingGroups(names[i]);
                    groups[i] = g != null && g.Length > 0 ? g[0] : null;
                }
            }

            for (int i = 0; i < VoiceCount; i++)
                voices[i] = new Voice { src = NewSource("SFX " + i) };
            musicA = NewSource("Music A", AudioBus.Music); musicA.loop = true; musicA.priority = 0;
            musicB = NewSource("Music B", AudioBus.Music); musicB.loop = true; musicB.priority = 0;
            stinger = NewSource("Stinger", AudioBus.Music); stinger.priority = 0;
            activeMusic = musicA;
#if UNITY_WEBGL && !UNITY_EDITOR
            // Browsers block audio until the first user gesture; restart the current track once it is allowed.
            webglNeedsUnlock = true;
            UnityEngine.InputSystem.Utilities.Observable.CallOnce(UnityEngine.InputSystem.InputSystem.onAnyButtonPress, _ => webglUnlockPending = true);
#endif
            EnsureListener();
        }

        /// <summary>All sounds are 2D, so a listener anywhere works; add one only if the scene has none.</summary>
        void EnsureListener()
        {
            if (FindAnyObjectByType<AudioListener>() == null) gameObject.AddComponent<AudioListener>();
        }

        AudioSource NewSource(string n, AudioBus bus = AudioBus.CombatSfx)
        {
            var go = new GameObject(n);
            go.transform.SetParent(transform, false);
            var s = go.AddComponent<AudioSource>();
            s.playOnAwake = false;
            s.spatialBlend = 0f;
            s.dopplerLevel = 0f;
            s.outputAudioMixerGroup = groups[(int)bus];
            return s;
        }

        // ------------------------------------------------------------------ SFX

        /// <summary>Play a one-shot (or loop) event. Returns a handle (0 if skipped) usable with Stop().</summary>
        public int Play(string id, float volumeScale = 1f, float pitchScale = 1f)
        {
            var def = AudioEventLibrary.Get(id);
            if (def == null || def.clips == null || def.clips.Length == 0) return 0;
            float now = Time.unscaledTime;
            if (now - def.lastStart < def.minInterval) return 0;          // anti-stacking

            // Per-event voice limit: steal the oldest voice of the same event.
            int same = 0; Voice oldestSame = null;
            int combat = 0;
            for (int i = 0; i < VoiceCount; i++)
            {
                var v = voices[i];
                if (!v.src.isPlaying && !v.paused) continue;
                if (v.def == def) { same++; if (oldestSame == null || v.startTime < oldestSame.startTime) oldestSame = v; }
                if (v.def != null && v.def.bus == AudioBus.CombatSfx) combat++;
            }
            Voice voice;
            if (same >= def.maxConcurrent) voice = def.loop ? null : oldestSame;
            else voice = FreeVoice(def.priority);
            if (voice == null) return 0;

            // Random variation, never the same twice in a row when there is a choice.
            int idx = def.clips.Length == 1 ? 0 : Random.Range(0, def.clips.Length);
            if (def.clips.Length > 1 && idx == def.lastIndex) idx = (idx + 1) % def.clips.Length;
            def.lastIndex = idx;
            def.lastStart = now;

            float density = def.bus == AudioBus.CombatSfx && combat >= CombatDensityLimit ? 0.7f : 1f;
            var s = voice.src;
            s.Stop();
            s.clip = def.clips[idx];
            s.loop = def.loop;
            s.priority = def.priority;
            s.pitch = pitchScale * (1f + Random.Range(-def.pitchJitter, def.pitchJitter));
            s.outputAudioMixerGroup = groups[(int)def.bus];
            voice.def = def;
            voice.baseVolume = def.volume * volumeScale * density;
            voice.startTime = now;
            voice.handle = nextHandle++;
            voice.paused = false;
            voice.fadeOutLeft = 0f;
            s.volume = VoiceVolume(voice);
            s.Play();
            if (gameplayPaused && PausesWithGameplay(def.bus)) { s.Pause(); voice.paused = true; }

            if (def.ducksMusic)
            {
                if (def.loop) duckHolds++;
                else duckUntil = Mathf.Max(duckUntil, now + s.clip.length * 0.9f);
            }
            return voice.handle;
        }

        Voice FreeVoice(int priority)
        {
            Voice steal = null;
            for (int i = 0; i < VoiceCount; i++)
            {
                var v = voices[i];
                if (!v.src.isPlaying && !v.paused) return v;
                if (v.def != null && v.def.loop) continue;
                // Steal the least important (highest priority number), oldest voice that is not more important than us.
                if (v.src.priority >= priority && (steal == null || v.src.priority > steal.src.priority ||
                    (v.src.priority == steal.src.priority && v.startTime < steal.startTime))) steal = v;
            }
            return steal;
        }

        /// <summary>Stop a voice started by Play (fades out loops).</summary>
        public void Stop(int handle, float fade = 0.25f)
        {
            if (handle == 0) return;
            for (int i = 0; i < VoiceCount; i++)
            {
                var v = voices[i];
                if (v.handle != handle) continue;
                if (fade <= 0f) StopVoice(v);
                else { v.fadeOutLeft = v.fadeOutTotal = fade; }
                return;
            }
        }

        public void StopAllSfx()
        {
            for (int i = 0; i < VoiceCount; i++) StopVoice(voices[i]);
        }

        void StopVoice(Voice v)
        {
            if (v.def != null && v.def.loop && v.def.ducksMusic && (v.src.isPlaying || v.paused)) duckHolds = Mathf.Max(0, duckHolds - 1);
            v.src.Stop();
            v.paused = false;
            v.def = null;
            v.handle = 0;
            v.fadeOutLeft = 0f;
        }

        float VoiceVolume(Voice v)
        {
            float f = v.fadeOutLeft > 0f && v.fadeOutTotal > 0f ? v.fadeOutLeft / v.fadeOutTotal : 1f;
            return v.def == null ? 0f : v.baseVolume * Settings.Effective(v.def.bus) * f;
        }

        // ------------------------------------------------------------------ Music

        /// <summary>Crossfade to a looping music track (no-op if it is already playing).</summary>
        public void PlayMusic(string id, float crossfade = 1.2f)
        {
            if (id == currentMusic && activeMusic.isPlaying) return;
            var clip = AudioEventLibrary.GetMusic(id);
            if (clip == null) { wantedMusic = id; wantedFade = crossfade; return; }   // still downloading
            wantedMusic = null;
            EnsureListener();
            currentMusic = id;
            if (stinger.isPlaying) stinger.Stop();
            var next = activeMusic == musicA ? musicB : musicA;
            fadingOut = activeMusic.isPlaying ? activeMusic : null;
            fadingOutStart = fadingOut != null ? fadingOut.volume : 0f;
            next.clip = clip;
            next.volume = 0f;
            next.loop = true;
            next.Play();
            activeMusic = next;
            musicFadeDuration = Mathf.Max(0.01f, crossfade);
            musicFadeTimer = 0f;
            musicFade = 0f;
        }

        string wantedMusic;
        float wantedFade;

        void OnDestroy() { AudioEventLibrary.MusicReady -= OnMusicReady; }

        void OnMusicReady(string id)
        {
            if (this != null && id == wantedMusic) PlayMusic(id, wantedFade);
        }

        public void StopMusic(float fade = 1f)
        {
            wantedMusic = null;
            currentMusic = null;
            fadingOut = activeMusic.isPlaying ? activeMusic : null;
            fadingOutStart = fadingOut != null ? fadingOut.volume : 0f;
            activeMusic = activeMusic == musicA ? musicB : musicA;
            activeMusic.Stop();
            musicFadeDuration = Mathf.Max(0.01f, fade);
            musicFadeTimer = 0f;
        }

        /// <summary>Short music cue (victory/defeat) that replaces the loop.</summary>
        public void PlayStinger(string id)
        {
            var clip = AudioEventLibrary.GetMusic(id);
            if (clip == null) return;
            StopMusic(0.4f);
            stinger.clip = clip;
            stinger.loop = false;
            stinger.volume = Settings.Effective(AudioBus.Music);
            stinger.Play();
        }

        // ------------------------------------------------------------------ State

        /// <summary>Battle pause: combat/god/ambience voices pause, UI and music keep going.</summary>
        public void SetGameplayPaused(bool paused)
        {
            if (gameplayPaused == paused) return;
            gameplayPaused = paused;
            for (int i = 0; i < VoiceCount; i++)
            {
                var v = voices[i];
                if (v.def == null || !PausesWithGameplay(v.def.bus)) continue;
                if (paused && v.src.isPlaying) { v.src.Pause(); v.paused = true; }
                else if (!paused && v.paused) { v.src.UnPause(); v.paused = false; }
            }
        }

        static bool PausesWithGameplay(AudioBus b) => b == AudioBus.CombatSfx || b == AudioBus.GodAbilities;

        /// <summary>Call around a fullscreen ad: all audio is silenced and resumes afterwards.</summary>
        public void SetAdPlaying(bool playing) { adPlaying = playing; ApplyListenerPause(); }

        void ApplyListenerPause() => AudioListener.pause = adPlaying || focusLost;

        void OnApplicationFocus(bool focus)
        {
#if !UNITY_EDITOR
            focusLost = !focus;
            ApplyListenerPause();
#endif
        }

        void OnApplicationPause(bool pause)
        {
#if !UNITY_EDITOR
            focusLost = pause;
            ApplyListenerPause();
#endif
        }

        // ------------------------------------------------------------------ Settings

        public float GetVolume(AudioBus bus) => Settings.volume[(int)bus];
        public bool IsMuted(AudioBus bus) => Settings.mute[(int)bus];

        public void SetVolume(AudioBus bus, float v, bool save = true)
        {
            Settings.volume[(int)bus] = Mathf.Clamp01(v);
            if (save) Settings.Save();
        }

        public void SetMute(AudioBus bus, bool m, bool save = true)
        {
            Settings.mute[(int)bus] = m;
            if (save) Settings.Save();
        }

        // ------------------------------------------------------------------ Update

        void Update()
        {
            float dt = Time.unscaledDeltaTime;

            // Battle pause follows the game clock (pause menu and blessing pick set timeScale to 0).
            SetGameplayPaused(Time.timeScale <= 0f);

            for (int i = 0; i < VoiceCount; i++)
            {
                var v = voices[i];
                if (v.def == null) continue;
                if (!v.src.isPlaying && !v.paused) { if (!v.def.loop) { v.def = null; v.handle = 0; } else StopVoice(v); continue; }
                if (v.fadeOutLeft > 0f)
                {
                    v.fadeOutLeft -= dt;
                    if (v.fadeOutLeft <= 0f) { StopVoice(v); continue; }
                }
                v.src.volume = VoiceVolume(v);
            }

            // Ducking.
            float target = duckHolds > 0 || Time.unscaledTime < duckUntil ? DuckLevel : 1f;
            float rate = target < duck ? dt / DuckAttack : dt / DuckRelease;
            duck = Mathf.MoveTowards(duck, target, rate * (1f - DuckLevel));

            // Music crossfade.
            float mv = Settings.Effective(AudioBus.Music) * duck;
            if (musicFadeTimer < musicFadeDuration)
            {
                musicFadeTimer += dt;
                musicFade = Mathf.Clamp01(musicFadeTimer / musicFadeDuration);
                if (fadingOut != null)
                {
                    fadingOut.volume = fadingOutStart * (1f - musicFade);
                    if (musicFade >= 1f) { fadingOut.Stop(); fadingOut = null; }
                }
            }
            if (activeMusic.isPlaying) activeMusic.volume = mv * musicFade;
            if (stinger.isPlaying) stinger.volume = Settings.Effective(AudioBus.Music);

#if UNITY_WEBGL && !UNITY_EDITOR
            if (webglNeedsUnlock && webglUnlockPending)
            {
                webglNeedsUnlock = false;
                if (!string.IsNullOrEmpty(currentMusic) && !activeMusic.isPlaying) { activeMusic.Play(); }
            }
#endif
        }
    }
}
