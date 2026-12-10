using UnityEngine;

namespace OneGodArmy
{
    /// <summary>
    /// Lightweight selection-screen art for a god (kept apart from the battle SpriteAnimSet so browsing
    /// God Selection never loads battle atlases). Resources/Characters/&lt;animSet&gt;_Selection.
    /// </summary>
    public class GodSelectionArt : ScriptableObject
    {
        [Tooltip("Realistic Epic Fantasy portrait (opaque). Always shown first; it is also the static fallback.")]
        public Sprite portrait;
        [Tooltip("Seamless loop where only the souls move, relative to StreamingAssets (empty = static only).")]
        public string videoFile;
        public Vector2 videoSize = new Vector2(1086, 1448);
        [Tooltip("Portion of the portrait kept in view (0..1 from the top) when the frame crops it.")]
        public float focusFromTop = 0.42f;

        public static GodSelectionArt Load(string animSet)
        {
            if (string.IsNullOrEmpty(animSet)) return null;
            return Resources.Load<GodSelectionArt>("Characters/" + animSet + "_Selection");
        }
    }
}
