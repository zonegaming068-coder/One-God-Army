using UnityEditor;

namespace OneGodArmy.EditorTools
{
    /// <summary>
    /// Keeps the web download small (CrazyGames asks for an initial download of 50 MB or less): runs after the audio
    /// import rules and lowers the encode quality, makes all audio mono and plays effects at 22 kHz.
    /// </summary>
    public class WebAudioBudget : AssetPostprocessor
    {
        const string Root = "Assets/_Game/Audio/Resources/OGA_Audio/";

        public override int GetPostprocessOrder() => 100;

        void OnPreprocessAudio()
        {
            if (!assetPath.StartsWith(Root)) return;
            var imp = (AudioImporter)assetImporter;
            bool music = assetPath.Contains("/Music/");
            var s = imp.defaultSampleSettings;
            s.quality = music ? 0.05f : 0.2f;
            if (!music)
            {
                // effects are short and heard over the battle: 22 kHz is plenty
                s.sampleRateSetting = AudioSampleRateSetting.OverrideSampleRate;
                s.sampleRateOverride = 22050;
            }
            imp.defaultSampleSettings = s;
            imp.forceToMono = true;   // phone speakers; halves the download
        }
    }
}
