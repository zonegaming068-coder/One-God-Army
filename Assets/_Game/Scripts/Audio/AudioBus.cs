using System;
using UnityEngine;

namespace OneGodArmy.Audio
{
    /// <summary>Mixer buses. Each AudioSource is routed to one bus; final volume = master * bus * event volume.</summary>
    public enum AudioBus { Master = 0, Music = 1, CombatSfx = 2, UI = 3, GodAbilities = 4, Ambience = 5, Voice = 6 }

    /// <summary>Per-bus volume and mute, persisted in PlayerPrefs (the music/sfx sliders of the existing settings are mirrored in).</summary>
    [Serializable]
    public class AudioSettingsData
    {
        public float[] volume = { 1f, 0.7f, 0.9f, 0.9f, 1f, 0.8f, 1f };
        public bool[] mute = new bool[7];
        public bool masterMute;

        const string Key = "oga_audio_settings_v1";

        public static AudioSettingsData Load()
        {
            try
            {
                var json = PlayerPrefs.GetString(Key, "");
                if (!string.IsNullOrEmpty(json))
                {
                    var d = JsonUtility.FromJson<AudioSettingsData>(json);
                    if (d != null && d.volume != null && d.volume.Length == 7 && d.mute != null && d.mute.Length == 7) return d;
                }
            }
            catch (Exception e) { Debug.LogWarning("[Audio] settings reset: " + e.Message); }
            return new AudioSettingsData();
        }

        public void Save()
        {
            PlayerPrefs.SetString(Key, JsonUtility.ToJson(this));
            PlayerPrefs.Save();
        }

        public float Effective(AudioBus bus)
        {
            if (masterMute || mute[0]) return 0f;
            int i = (int)bus;
            if (i != 0 && mute[i]) return 0f;
            return volume[0] * (i == 0 ? 1f : volume[i]);
        }
    }
}
