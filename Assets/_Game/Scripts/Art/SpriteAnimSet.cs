using System;
using UnityEngine;

namespace OneGodArmy
{
    /// <summary>
    /// Imported frame-by-frame art for one character (built by the editor asset builder, e.g.
    /// "One God Army/Art/Rebuild Zeus Sprites"). Battle views play it through the Animator controller;
    /// UI views cycle the sprites directly. Lives in Resources/Characters/&lt;id&gt;_AnimSet.
    /// </summary>
    [CreateAssetMenu(menuName = "One God Army/Sprite Anim Set")]
    public class SpriteAnimSet : ScriptableObject
    {
        [Serializable]
        public class Clip
        {
            public string name;
            public Sprite[] frames;
            public float[] durations;
            public bool loop;
            public float Length { get { float t = 0; if (durations != null) foreach (var d in durations) t += d; return t; } }
            public float TimeOfFrame(int f) { float t = 0; for (int i = 0; i < f && i < durations.Length; i++) t += durations[i]; return t; }
        }

        public RuntimeAnimatorController controller;
        public Clip idle, attack, hit, death;
        [Tooltip("Optional locomotion loop (enemies). Empty = the character idles while moving.")]
        public Clip walk;
        [Tooltip("Optional one-shot for boss mechanics.")]
        public Clip special;
        public int specialImpactFrame = 6;
        [Tooltip("Optional: hero summon entrance (one-shot).")]
        public Clip spawn;
        [Tooltip("Optional: hero ability cast (one-shot, raises Impact on abilityImpactFrame).")]
        public Clip ability;
        public int abilityImpactFrame = 6;
        [Tooltip("Optional boss clips: arrival and the Enrage transformation.")]
        public Clip entrance, enrage;

        [Serializable]
        public class MechanicClip
        {
            [Tooltip("ground_slam, summon, charge, volley, regeneration or time_stop")]
            public string mechanic;
            public Clip clip;
            public int impactFrame = 4;
        }
        [Tooltip("Optional per-mechanic boss specials (only the mechanics the boss really has).")]
        public MechanicClip[] mechanicSpecials;

        [Tooltip("Death plays once and holds its last frame (no fade-out); used by gods with an approved death clip.")]
        public bool holdDeathFrame;

        [Header("Kind")]
        [Tooltip("Zeus-style idle extras: breathing stretch, lightning glows, bolt hand-swap sparks.")]
        public bool godIdleEffects = true;
        /// <summary>Pixel-art sheets (free boss packs): no volume shading, which smears thin pixel detail.</summary>
        public bool flatArt;
        [Tooltip("VisualSpec.size at which the art shows at worldScale (gods 1.6; enemies 1 = their relative size applies once).")]
        public float referenceSize = 1.6f;
        [Tooltip("Ground shadow width in world units at scale 1.")]
        public float shadowWidth = 1.25f;

        [Header("Placement (cell space: 0..1, y from the bottom)")]
        public Vector2 pivot = new Vector2(0.5f, 0.05f);
        public Vector2 cellPixels = new Vector2(368, 320);
        public float pixelsPerUnit = 128f;
        [Tooltip("World scale applied for a VisualSpec.size of 1.6 (gods).")]
        public float worldScale = 1f;
        [Tooltip("Visible character height in world units at scale 1 (used for health bars, hit points).")]
        public float characterHeight = 2.15f;

        [Header("Attack")]
        public int impactFrame = 8;
        public Vector2 muzzle = new Vector2(0.96f, 0.5f);
        public int[] swapFrames;
        [Tooltip("Cell point where the bolt re-appears at each swap frame (spark that hides the hand change).")]
        public Vector2[] swapPoints = { new Vector2(0.36f, 0.86f), new Vector2(0.72f, 0.46f) };

        [Header("Idle (approved 60 fps reference motion)")]
        [Tooltip("Breathing loop length in seconds (approved reference: 4 s).")]
        public float breathPeriod = 4f;
        [Tooltip("Vertical stretch from the feet at the top of the breath (approved reference ~0.4%).")]
        public float breathAmount = 0.006f;
        public Vector2 fistPoint = new Vector2(0.24f, 0.40f);
        public Vector2 boltPoint = new Vector2(0.79f, 0.66f);
        public Vector2 boltHandPoint = new Vector2(0.73f, 0.48f);
        public Vector2 eyesPoint = new Vector2(0.48f, 0.70f);

        [Header("God selection / upgrade portrait (Epic Fantasy art)")]
        public Sprite portrait;
        [Tooltip("Soft figure mask: white = character (animated), black = background (kept still).")]
        public Texture2D portraitMask;
        [Tooltip("Portrait-space (0..1, y from bottom) centres of the animated electric effects.")]
        public Vector2[] portraitSparks = { new Vector2(0.20f, 0.30f), new Vector2(0.87f, 0.62f) };
        public Vector4 portraitBolt = new Vector4(0.79f, 0.30f, 0.97f, 0.98f);
        public Vector2 portraitEyes = new Vector2(0.455f, 0.905f);

        public static bool Has(Clip c) => c != null && c.frames != null && c.frames.Length > 0 && c.frames[0] != null;
        public MechanicClip Mechanic(string m)
        {
            if (string.IsNullOrEmpty(m) || mechanicSpecials == null) return null;
            foreach (var x in mechanicSpecials) if (x != null && x.mechanic == m && Has(x.clip)) return x;
            return null;
        }
        public bool HasWalk => walk != null && walk.frames != null && walk.frames.Length > 0;
        public bool HasSpecial => special != null && special.frames != null && special.frames.Length > 0;
        public float ImpactTime => attack != null ? attack.TimeOfFrame(impactFrame) : 0f;

        /// <summary>Cell-space point (0..1) to local units relative to the ground pivot, at scale 1.</summary>
        public Vector2 Local(Vector2 cell) => new Vector2((cell.x - pivot.x) * cellPixels.x, (cell.y - pivot.y) * cellPixels.y) / pixelsPerUnit;

        /// <summary>Full-resolution idle-only set for big menu portraits (Characters/&lt;id&gt;_Menu_AnimSet), or null.</summary>
        public static SpriteAnimSet LoadMenu(string id)
        {
            if (string.IsNullOrEmpty(id) || id.Contains("/")) return null;
            return Resources.Load<SpriteAnimSet>("Characters/" + id + "_Menu_AnimSet");
        }

        public static SpriteAnimSet Load(string id)
        {
            if (string.IsNullOrEmpty(id)) return null;
            // Lightweight mode: sets that ship a "_Lite" variant (Hades: 120-frame 30 fps idle, one idle page
            // instead of two) load it instead. Only the selected character's set is ever loaded.
            if (GodArtQuality.Lite && !id.Contains("/"))
            {
                var lite = Resources.Load<SpriteAnimSet>("Characters/" + id + "_Lite_AnimSet");
                if (lite != null) return lite;
            }
            return Resources.Load<SpriteAnimSet>("Characters/" + id + "_AnimSet");
        }
    }

    /// <summary>
    /// Memory mode for high-frame-count god idles. Full = approved 240-frame 60 fps idle (2 atlas pages);
    /// Lite = every second frame at 30 fps (1 page, ~4 MB less VRAM on WebGL). Auto picks Lite on devices
    /// reporting under 3 GB RAM. Override with PlayerPrefs "oga_god_idle" = 1 (full) / 2 (lite).
    /// </summary>
    public static class GodArtQuality
    {
        public static bool Lite
        {
            get
            {
                int pref = PlayerPrefs.GetInt("oga_god_idle", 0);
                if (pref == 1) return false;
                if (pref == 2) return true;
                int mb = SystemInfo.systemMemorySize;
                return mb > 0 && mb < 3072;
            }
        }
    }
}
