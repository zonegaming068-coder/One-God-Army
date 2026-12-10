using UnityEngine;

namespace OneGodArmy
{
    /// <summary>
    /// Hades Final pack world VFX (built by One God Army &gt; Art &gt; Rebuild Hades Sprites + Animator).
    /// Sprites carry the pack pivots (ground pivot for hands / skeleton / fog, centre for the soul) and are
    /// imported at 128 px per world unit of the 384 px source cell (one source cell = 3 world units).
    /// Lives in Resources/Sheets/HadesVfx.
    /// </summary>
    public class HadesVfxSet : ScriptableObject
    {
        public SpriteAnimSet.Clip soulDrain, handsRise, handsSlam, skeletonSpawn, fogReveal;
        [Tooltip("SpectralHandsRise: last raised frame (held until the slam).")]
        public int handsReadyFrame = 7;
        [Tooltip("SpectralHandsSlam: ground impact frame (damage).")]
        public int slamImpactFrame = 4;
        [Tooltip("MinionSkeletonSpawn: frame fully hidden by fog (skeleton -> selected hero).")]
        public int swapHiddenFrame = 19;
        [Tooltip("World units per source pixel (1/128).")]
        public float unitsPerSourcePixel = 1f / 128f;

        static HadesVfxSet cached;
        static bool looked;
        public static HadesVfxSet Instance
        {
            get
            {
                if (!looked) { cached = Resources.Load<HadesVfxSet>("Sheets/HadesVfx"); looked = true; }
                return cached;
            }
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { cached = null; looked = false; }

        public bool Complete => SpriteAnimSet.Has(soulDrain) && SpriteAnimSet.Has(handsRise) && SpriteAnimSet.Has(handsSlam)
                                && SpriteAnimSet.Has(skeletonSpawn) && SpriteAnimSet.Has(fogReveal);
    }
}
