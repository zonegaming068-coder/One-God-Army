using System.Collections.Generic;
using UnityEngine;

namespace OneGodArmy.Audio
{
    /// <summary>How one sound event plays: bus, volume, pitch spread, priority and anti-stacking limits.</summary>
    public sealed class AudioEventDef
    {
        public string id;
        public AudioBus bus = AudioBus.CombatSfx;
        public float volume = 1f;
        public float pitchJitter = 0.05f;   // +/- random pitch
        public int priority = 128;          // Unity AudioSource priority: 0 = most important
        public int maxConcurrent = 3;       // voices of this event at once
        public float minInterval = 0.04f;   // seconds between two starts (anti-stacking)
        public bool loop;
        public bool ducksMusic;             // god ultimates etc.
        public AudioClip[] clips;           // variations, loaded lazily from Resources
        internal float lastStart = -99f;
        internal int lastIndex = -1;
    }

    /// <summary>
    /// Data for every sound event. Clips live in Assets/_Game/Audio/Resources/OGA_Audio/{SFX,Music}/ and are named
    /// &lt;event&gt;__&lt;n&gt;.ogg (SFX variations) or &lt;event&gt;.ogg (music). Rules are derived from the event name so a new
    /// clip only needs the right file name; special cases are overridden below.
    /// </summary>
    public static class AudioEventLibrary
    {
        public const string SfxPath = "OGA_Audio/SFX/";
        public const string MusicPath = "OGA_Audio/Music/";
        const int MaxVariations = 4;

        static readonly Dictionary<string, AudioEventDef> defs = new Dictionary<string, AudioEventDef>(256);
        static readonly Dictionary<string, AudioClip> music = new Dictionary<string, AudioClip>(16);
        static readonly List<AudioClip> tmp = new List<AudioClip>(4);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { defs.Clear(); music.Clear(); }

        /// <summary>Old hook names used by gameplay code (Sfx.Play) mapped to library events. "{god}" = zeus/hades/pos.</summary>
        public static readonly Dictionary<string, string> Legacy = new Dictionary<string, string>
        {
            { "button", "ui_click" },
            { "ability", "{god}_special" },
            { "ultimate", "{god}_ult_activate" },
            { "summon", "{god}_summon" },
            { "wave", "ui_wave_start" },
            { "victory", "ui_victory" },
            { "defeat", "ui_defeat" },
            { "boss_warning", "ui_boss_warning" },
            { "crit", "cb_hit_flesh" },
            { "merge", "merge_2star" },
            { "chest_drop", "chest_cardflip" },
            { "chest_shake", "chest_shake" },
            { "chest_open", "chest_open" },
            { "reveal", "chest_reveal" },
            { "reveal_legendary", "chest_legendary" },
            { "blessing", "ui_blessing_reveal" },
            { "lightning", "zeus_impact" },
            { "hit", "cb_hit_flesh" },
        };

        /// <summary>God events whose name differs per god (e.g. Hades has no plain "_special"/"_spawn").</summary>
        public static readonly Dictionary<string, string> Alias = new Dictionary<string, string>
        {
            { "hades_special", "hades_special_cast" },
            { "hades_spawn", "hades_skeleton_spawn" },
            { "hades_impact", "hades_absorb" },
            { "zeus_special_cast", "zeus_special" },
            { "pos_special_cast", "pos_special" },
        };

        public static AudioEventDef Get(string id)
        {
            if (string.IsNullOrEmpty(id)) return null;
            if (Alias.TryGetValue(id, out var alias)) id = alias;
            if (defs.TryGetValue(id, out var d)) return d;
            d = Build(id);
            tmp.Clear();
            for (int i = 1; i <= MaxVariations; i++)
            {
                var c = Resources.Load<AudioClip>(SfxPath + id + "__" + i);
                if (c != null) tmp.Add(c);
            }
            d.clips = tmp.ToArray();
            if (d.clips.Length == 0) Debug.LogWarning($"[Audio] no clips for event '{id}'");
            defs[id] = d;
            return d;
        }

        /// <summary>
        /// The music clip, or null while it is still downloading. In the web build most loops are not packed in the
        /// game data (they would make the first download much bigger): they come from StreamingAssets/Music the
        /// first time they are needed, and <see cref="MusicReady"/> fires when one is ready.
        /// </summary>
        public static AudioClip GetMusic(string id)
        {
            if (music.TryGetValue(id, out var c) && c != null) return c;
            c = Resources.Load<AudioClip>(MusicPath + id);
            if (c != null) { music[id] = c; return c; }
            RequestStreamed(id);
            return null;
        }

        public static event System.Action<string> MusicReady;
        static readonly HashSet<string> streaming = new HashSet<string>();
        static readonly HashSet<string> missing = new HashSet<string>();

        static void RequestStreamed(string id)
        {
            if (streaming.Contains(id) || missing.Contains(id)) return;
            var host = AudioManager.Instance;
            if (host == null) return;
            streaming.Add(id);
            host.StartCoroutine(LoadStreamed(id));
        }

        static System.Collections.IEnumerator LoadStreamed(string id)
        {
            var url = Application.streamingAssetsPath + "/Music/" + id + ".m4a";
            if (!url.Contains("://")) url = "file://" + url;
            using (var req = UnityEngine.Networking.UnityWebRequestMultimedia.GetAudioClip(url, AudioType.ACC))
            {
                yield return req.SendWebRequest();
                streaming.Remove(id);
                AudioClip clip = null;
                if (req.result == UnityEngine.Networking.UnityWebRequest.Result.Success)
                    clip = UnityEngine.Networking.DownloadHandlerAudioClip.GetContent(req);
                if (clip == null) { missing.Add(id); Debug.LogWarning($"[Audio] no music '{id}' ({req.error})"); yield break; }
                clip.name = id;
                music[id] = clip;
                MusicReady?.Invoke(id);
            }
        }

        /// <summary>Preload (decompress) the clips of these events, e.g. the current god's set at battle start.</summary>
        public static void Preload(IEnumerable<string> ids)
        {
            foreach (var id in ids)
            {
                var d = Get(id);
                if (d?.clips == null) continue;
                foreach (var c in d.clips) if (c != null && c.loadState == AudioDataLoadState.Unloaded) c.LoadAudioData();
            }
        }

        static AudioEventDef Build(string id)
        {
            var d = new AudioEventDef { id = id };
            bool god = id.StartsWith("zeus_") || id.StartsWith("hades_") || id.StartsWith("pos_");
            if (id.StartsWith("ui_") || id.StartsWith("chest_") || id.StartsWith("rarity_") || id.StartsWith("merge_"))
            {
                d.bus = AudioBus.UI; d.priority = 32; d.maxConcurrent = 2; d.pitchJitter = 0.02f; d.minInterval = 0.05f;
            }
            else if (id.StartsWith("boss_"))
            {
                d.bus = AudioBus.CombatSfx; d.priority = 40; d.maxConcurrent = 2; d.pitchJitter = 0.03f; d.minInterval = 0.15f;
            }
            else if (god)
            {
                d.bus = AudioBus.GodAbilities; d.priority = 48; d.maxConcurrent = 2; d.pitchJitter = 0.04f; d.minInterval = 0.06f;
            }
            else if (id.StartsWith("cb_"))
            {
                d.bus = AudioBus.CombatSfx; d.priority = 160; d.maxConcurrent = 4; d.pitchJitter = 0.08f; d.minInterval = 0.035f; d.volume = 0.8f;
            }

            // Suffix rules.
            if (id.EndsWith("_ult_loop")) { d.loop = true; d.maxConcurrent = 1; d.pitchJitter = 0f; d.ducksMusic = true; }
            else if (id.EndsWith("_ult_activate") || id.EndsWith("_ult_charge")) { d.ducksMusic = true; d.maxConcurrent = 1; d.priority = 20; }
            else if (god && id.EndsWith("_select")) { d.bus = AudioBus.Ambience; d.maxConcurrent = 1; d.pitchJitter = 0f; d.minInterval = 0.3f; }
            else if (id.EndsWith("_victory") || id.EndsWith("_death") || id.EndsWith("_revive")) { d.maxConcurrent = 1; d.priority = Mathf.Min(d.priority, 30); }
            else if (id.EndsWith("_hit")) { d.maxConcurrent = 1; d.minInterval = 0.18f; }
            else if (id.EndsWith("_entrance") || id.EndsWith("_enrage")) { d.maxConcurrent = 1; d.priority = 24; d.ducksMusic = true; }

            // Busy, frequent combat sounds: keep them quiet and rate-limited so big armies don't clip.
            switch (id)
            {
                case "cb_skeleton_move": case "cb_titan_step": case "cb_wings": d.maxConcurrent = 2; d.minInterval = 0.2f; d.volume = 0.6f; break;
                case "cb_arrow_release": case "cb_sword": case "cb_hit_flesh": case "cb_armor_impact": d.maxConcurrent = 5; break;
                case "zeus_attack": case "hades_attack": case "pos_attack": d.maxConcurrent = 2; d.minInterval = 0.08f; break;
                // several minions or bolts can land within a few frames: let each sound ring out instead of cutting it off
                case "hades_fog": case "hades_reveal": case "hades_skeleton_spawn": case "zeus_spawn": case "pos_spawn": case "zeus_impact": d.minInterval = 0.35f; break;
                case "ui_countdown": d.pitchJitter = 0f; break;
                case "ui_click": d.maxConcurrent = 1; d.minInterval = 0.03f; break;
            }
            return d;
        }
    }
}
