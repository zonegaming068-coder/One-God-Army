using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace OneGodArmy
{
    /// <summary>
    /// A set of short frame-sheet animations (VFX or UI) imported from the Hero &amp; Effects pack by
    /// "One God Army/Art/Rebuild Hero + Effects Sprites". Two small libraries live in Resources/Sheets:
    /// FxSheets (white masks, tinted per element at runtime) and UISheets. Replacing the art = new PNGs
    /// + the menu; the code addresses sheets by key only.
    /// </summary>
    public class SheetLibrary : ScriptableObject
    {
        [Serializable]
        public class Sheet
        {
            public string key;
            public Sprite[] frames;
            public float fps = 12f;
            public bool loop;
            [Tooltip("World size of one full source frame at scale 1 (VFX).")]
            public float frameWorld = 1.7f;
            [Tooltip("Full-colour art (PVFX pixel effects): played untinted with alpha blending.")]
            public bool fullColor;
            public float Length => frames == null ? 0f : frames.Length / Mathf.Max(1f, fps);
        }

        public Sheet[] sheets;
        Dictionary<string, Sheet> map;

        public Sheet Get(string key)
        {
            if (map == null)
            {
                map = new Dictionary<string, Sheet>();
                if (sheets != null) foreach (var s in sheets) if (s != null && s.frames != null && s.frames.Length > 0) map[s.key] = s;
            }
            return key != null && map.TryGetValue(key, out var r) ? r : null;
        }

        static SheetLibrary fx, ui;
        static bool fxTried, uiTried;
        public static SheetLibrary Fx { get { if (!fxTried) { fxTried = true; fx = Resources.Load<SheetLibrary>("Sheets/FxSheets"); } return fx; } }
        public static SheetLibrary UI { get { if (!uiTried) { uiTried = true; ui = Resources.Load<SheetLibrary>("Sheets/UISheets"); } return ui; } }
    }

}
