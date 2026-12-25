using System;
using System.IO;
using UnityEngine;

namespace OneGodArmy
{
    /// <summary>Local JSON save with atomic writes and a rolling backup.</summary>
    public static class SaveSystem
    {
        const string FileName = "onegodarmy_save.json";
        static string PathMain => Path.Combine(Application.persistentDataPath, FileName);
        static string PathBackup => PathMain + ".bak";
        static string PathTemp => PathMain + ".tmp";

        public static SaveData Load()
        {
            // On CrazyGames the save lives in their data module (synced to the player's account); a local file is
            // only used the first time, to carry over progress made before.
            var cloud = CrazyGames.GetItem(CrazyGames.SaveKey);
            if (!string.IsNullOrEmpty(cloud))
            {
                try
                {
                    var data = JsonUtility.FromJson<SaveData>(cloud);
                    if (data != null) { Migrate(data); return data; }
                }
                catch (Exception e) { Debug.LogWarning($"[Save] Could not read the CrazyGames save: {e.Message}"); }
            }
            foreach (var p in new[] { PathMain, PathBackup })
            {
                try
                {
                    if (!File.Exists(p)) continue;
                    var json = File.ReadAllText(p);
                    var data = JsonUtility.FromJson<SaveData>(json);
                    if (data != null) { Migrate(data); return data; }
                }
                catch (Exception e)
                {
                    Debug.LogWarning($"[Save] Could not read {p}: {e.Message}");
                }
            }
            return null;
        }

        public const int CurrentVersion = 2;

        /// <summary>Upgrades older saves in memory. Nothing is ever removed.</summary>
        public static void Migrate(SaveData d)
        {
            if (d.version < 2)
            {
                // Divine Progression: Endless has new rules, so the record starts again; the old one is kept beside it.
                d.endlessBestWaveLegacy = Mathf.Max(d.endlessBestWaveLegacy, d.endlessBestWave);
                d.endlessBestWave = 0;
            }
            d.version = Mathf.Max(d.version, CurrentVersion);
        }

        /// <summary>While true nothing is written to disk (battle simulations run on a sandbox profile).</summary>
        public static bool Suspended;

        public static void Save(SaveData data)
        {
            if (Suspended) return;
            try
            {
                data.lastSaveTicks = DateTime.UtcNow.Ticks;
                var json = JsonUtility.ToJson(data, false);
                CrazyGames.SetItem(CrazyGames.SaveKey, json);
                Account.Queue(json);
                File.WriteAllText(PathTemp, json);
                if (File.Exists(PathMain))
                {
                    File.Copy(PathMain, PathBackup, true);
                    File.Delete(PathMain);
                }
                File.Move(PathTemp, PathMain);
            }
            catch (Exception e)
            {
                Debug.LogError($"[Save] Failed: {e.Message}");
            }
        }

        public static void Delete()
        {
            foreach (var p in new[] { PathMain, PathBackup, PathTemp })
                if (File.Exists(p)) File.Delete(p);
        }
    }
}
