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
            foreach (var p in new[] { PathMain, PathBackup })
            {
                try
                {
                    if (!File.Exists(p)) continue;
                    var json = File.ReadAllText(p);
                    var data = JsonUtility.FromJson<SaveData>(json);
                    if (data != null) return data;
                }
                catch (Exception e)
                {
                    Debug.LogWarning($"[Save] Could not read {p}: {e.Message}");
                }
            }
            return null;
        }

        public static void Save(SaveData data)
        {
            try
            {
                data.lastSaveTicks = DateTime.UtcNow.Ticks;
                var json = JsonUtility.ToJson(data, false);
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
