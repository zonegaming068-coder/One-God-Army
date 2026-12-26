#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;

namespace OneGodArmy.Audio.EditorTools
{
    /// <summary>
    /// Import settings for everything under Assets/_Game/Audio/Resources/OGA_Audio:
    /// music streams (Vorbis), long SFX stay compressed in memory, short SFX decompress on load (cheap to trigger).
    /// UI and combat SFX are forced to mono. Mobile/WebGL overrides use the same rules.
    /// </summary>
    public class OgaAudioImport : AssetPostprocessor
    {
        const string Root = "Assets/_Game/Audio/Resources/OGA_Audio/";

        void OnPreprocessAudio()
        {
            if (!assetPath.StartsWith(Root)) return;
            var imp = (AudioImporter)assetImporter;
            string file = System.IO.Path.GetFileNameWithoutExtension(assetPath);
            bool music = assetPath.Contains("/Music/");
            bool loop = file.Contains("_ult_loop") || file.Contains("_select");
            long bytes = new System.IO.FileInfo(assetPath).Length;

            var s = imp.defaultSampleSettings;
            s.compressionFormat = AudioCompressionFormat.Vorbis;
            s.sampleRateSetting = AudioSampleRateSetting.PreserveSampleRate;
            if (music)
            {
                s.loadType = AudioClipLoadType.Streaming;
                s.quality = 0.6f;
                s.preloadAudioData = false;
                imp.loadInBackground = true;
            }
            else if (bytes < 60 * 1024 && !loop)
            {
                s.loadType = AudioClipLoadType.DecompressOnLoad;
                s.quality = 0.7f;
                s.preloadAudioData = true;
            }
            else
            {
                s.loadType = AudioClipLoadType.CompressedInMemory;
                s.quality = 0.7f;
                s.preloadAudioData = false;
                imp.loadInBackground = true;
            }
            imp.defaultSampleSettings = s;
            imp.forceToMono = !music && (file.StartsWith("cb_") || file.StartsWith("ui_"));
            imp.ClearSampleSettingOverride("Android");
            imp.ClearSampleSettingOverride("iOS");
            imp.ClearSampleSettingOverride("WebGL");
        }
    }
}
#endif
