using TMPro;
using UnityEngine;

namespace OneGodArmy
{
    /// <summary>Runtime TMP font assets built from the bundled OFL fonts (Bangers for titles, Oswald for body text).</summary>
    public static class Fonts
    {
        static TMP_FontAsset title, body;

        // Unity-null checks (not ??=): with domain reload disabled for Play Mode, statics survive
        // while the runtime objects they point to are destroyed when Play Mode exits.
        public static TMP_FontAsset Title { get { if (title == null) title = Create("Fonts/Bangers") ?? TMP_Settings.defaultFontAsset; return title; } }
        public static TMP_FontAsset Body { get { if (body == null) body = Create("Fonts/Oswald-Bold") ?? Title; return body; } }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { title = null; body = null; }

        static TMP_FontAsset Create(string path)
        {
            var font = Resources.Load<Font>(path);
            if (font == null)
            {
                Debug.LogWarning($"[Fonts] Missing font at Resources/{path}");
                return null;
            }
            var fa = TMP_FontAsset.CreateFontAsset(font, 72, 9, UnityEngine.TextCore.LowLevel.GlyphRenderMode.SDFAA, 1024, 1024, AtlasPopulationMode.Dynamic, true);
            fa.name = font.name + " SDF (runtime)";
            if (TMP_Settings.defaultFontAsset != null) fa.fallbackFontAssetTable = new System.Collections.Generic.List<TMP_FontAsset> { TMP_Settings.defaultFontAsset };
            return fa;
        }
    }

    /// <summary>Audio hooks. Clips can be assigned later without touching gameplay code.</summary>
    // Sfx moved to Scripts/Audio/Sfx.cs (Divine Audio update).
}
