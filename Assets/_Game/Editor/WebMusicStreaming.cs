using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;

namespace OneGodArmy.EditorTools
{
    /// <summary>
    /// Smaller first download on the web: music loops that have an .m4a copy in StreamingAssets/Music are left out
    /// of the WebGL game data (the game fetches them when they are first played). Other platforms keep the music
    /// packed in and leave the .m4a copies out. Sounds of gods that are not playable stay out too. The files are moved aside for the build and moved back after it.
    /// </summary>
    [InitializeOnLoad]
    public class WebMusicStreaming : IPreprocessBuildWithReport, IPostprocessBuildWithReport
    {
        const string MusicDir = "Assets/_Game/Audio/Resources/OGA_Audio/Music";
        const string StreamDir = "Assets/StreamingAssets/Music";
        const string SfxDir = "Assets/_Game/Audio/Resources/OGA_Audio/SFX";
        const string HoldDir = "Assets/_Game/Audio/BuildHold";
        // Poseidon is not playable yet: his sounds stay out of every build. Set to false when he is released.
        const bool HoldPoseidonSounds = true;

        public int callbackOrder => 0;

        static WebMusicStreaming()
        {
            // A build that failed leaves files aside: put them back once the editor is idle.
            EditorApplication.delayCall += () => { if (!BuildPipeline.isBuildingPlayer) Restore(); };
        }

        public void OnPreprocessBuild(BuildReport report)
        {
            Restore();
            EnsureHold();
            if (HoldPoseidonSounds && Directory.Exists(SfxDir))
                foreach (var f in Directory.GetFiles(SfxDir, "pos_*.ogg")) Move($"{SfxDir}/{Path.GetFileName(f)}", $"{HoldDir}/{Path.GetFileName(f)}");
            if (!Directory.Exists(StreamDir)) { AssetDatabase.Refresh(); return; }
            foreach (var m4a in Directory.GetFiles(StreamDir, "*.m4a"))
            {
                var id = Path.GetFileNameWithoutExtension(m4a);
                if (report.summary.platform == BuildTarget.WebGL)
                {
                    var ogg = $"{MusicDir}/{id}.ogg";
                    if (File.Exists(ogg)) Move(ogg, $"{HoldDir}/{id}.ogg");
                }
                else Move($"{StreamDir}/{id}.m4a", $"{HoldDir}/{id}.m4a");
            }
            AssetDatabase.Refresh();
        }

        public void OnPostprocessBuild(BuildReport report) => Restore();

        static void EnsureHold()
        {
            if (!AssetDatabase.IsValidFolder(HoldDir)) AssetDatabase.CreateFolder("Assets/_Game/Audio", "BuildHold");
        }

        static void Move(string from, string to)
        {
            var err = AssetDatabase.MoveAsset(from, to);
            if (!string.IsNullOrEmpty(err)) UnityEngine.Debug.LogWarning($"[WebMusicStreaming] {from}: {err}");
        }

        static void Restore()
        {
            if (!AssetDatabase.IsValidFolder(HoldDir)) return;
            foreach (var f in Directory.GetFiles(HoldDir))
            {
                if (f.EndsWith(".meta")) continue;
                var name = Path.GetFileName(f);
                var dir = name.EndsWith(".m4a") ? StreamDir : name.StartsWith("pos_") ? SfxDir : MusicDir;
                Move($"{HoldDir}/{name}", dir + "/" + name);
            }
            AssetDatabase.DeleteAsset(HoldDir);
            AssetDatabase.Refresh();
        }
    }
}
