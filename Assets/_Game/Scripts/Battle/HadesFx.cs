using System;
using UnityEngine;

namespace OneGodArmy
{
    /// <summary>
    /// World VFX of the approved Hades Final pack. Purely visual: every caller keeps its own damage / heal /
    /// spawn logic and only asks for timings (<see cref="HandsImpactDelay"/>, <see cref="SwapDelay"/>).
    /// </summary>
    public static class HadesFx
    {
        static HadesVfxSet S => HadesVfxSet.Instance;
        /// <summary>Test hook: logs when the slam impact frame / fully hidden spawn frame is first shown.</summary>
        public static bool LogTimings;
        public static bool Ready => S != null && S.Complete;

        // source-pixel measurements of the pack art (384 px cells, see ArtSource/HadesFinal)
        const float SoulArtLengthPx = 315f;   // visible soul streak, head (left) to tail (right)
        const float FogWidthPx = 239f, FogHeightPx = 286f;
        const float HandsWidthPx = 295f;
        const float HandsHold = 0.12f;        // raised hands wait this long before the slam

        static float U => S != null ? S.unitsPerSourcePixel : 1f / 128f;

        // ------------------------------------------------------------------ Soul Drain

        /// <summary>
        /// A soul torn out of <paramref name="enemy"/> flies into Hades' hand. The art points left, so the sprite is
        /// rotated to put its head on the enemy→hand direction; its length follows the distance and it thins and
        /// fades on the way (later source frames are thinner, plus scale and alpha). Both endpoints are followed.
        /// </summary>
        public static void SoulDrain(Unit enemy, Func<Vector3> hand, Color tint, Action arrived = null)
        {
            if (!Ready || enemy == null || enemy.view == null || hand == null) { arrived?.Invoke(); return; }
            var clip = S.soulDrain;
            Vector3 lastE = enemy.view.CenterWorld;
            Vector3 h0 = hand();
            float dist0 = Vector3.Distance(lastE, h0);
            float dur = Mathf.Clamp(dist0 / 12f, 0.3f, 0.65f);
            var fx = FrameFx.Play(clip, lastE, Vector2.one, 21000, false, 0f, false, tint);
            if (fx == null) { arrived?.Invoke(); return; }
            int gen = fx.gen;
            fx.frame = 0;
            float artLen = SoulArtLengthPx * U;
            bool done = false;
            fx.update = x =>
            {
                if (x.gen != gen) return;
                if (enemy != null && enemy.view != null && !enemy.dead) lastE = enemy.view.CenterWorld; // follow while it lives
                Vector3 H = hand();
                float p = Mathf.Clamp01(x.t / dur);
                Vector3 d = H - lastE;
                float dist = Mathf.Max(0.01f, d.magnitude);
                Vector3 dir = d / dist;
                float eased = p * p * (3f - 2f * p);
                Vector3 head = lastE + d * eased;
                // streak length scales with the enemy distance; the tail catches up at the end
                float want = Mathf.Clamp(dist * 0.45f, 0.7f, 3.4f);
                float travelled = (head - lastE).magnitude;
                float len = Mathf.Min(want, travelled);
                if (p > 0.7f) len *= 1f - Mathf.SmoothStep(0f, 1f, (p - 0.7f) / 0.3f) * 0.85f;
                len = Mathf.Max(len, 0.25f);
                Vector3 tail = head - dir * len;
                x.r.transform.position = (head + tail) * 0.5f;
                // art head is on its left (-x): rotate so -x points along enemy -> Hades
                float ang = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg + 180f;
                x.r.transform.rotation = Quaternion.Euler(0, 0, ang);
                float thick = Mathf.Lerp(0.75f, 0.32f, p) * Mathf.Clamp(len / artLen + 0.35f, 0.45f, 1f);
                x.r.transform.localScale = new Vector3(len / artLen, thick, 1f);
                x.frame = Mathf.Min(clip.frames.Length - 1, Mathf.FloorToInt(p * (clip.frames.Length - 0.01f)));
                var c = tint; c.a = tint.a * Mathf.Lerp(1f, 0.25f, p * p);
                x.r.color = c;
                if (p >= 1f && !done)
                {
                    done = true;
                    x.Stop();
                    arrived?.Invoke();
                }
            };
        }

        // ------------------------------------------------------------------ Spectral hands (Grasp of the Dead)

        /// <summary>Seconds from the hands' spawn to the slam's ground impact (damage moment).</summary>
        public static float HandsImpactDelay
        {
            get
            {
                if (!Ready) return 0f;
                var rise = S.handsRise; var slam = S.handsSlam;
                int f = Mathf.Min(S.slamImpactFrame, slam.durations.Length - 1);
                return rise.Length + HandsHold + slam.TimeOfFrame(f) + slam.durations[f] * 0.35f;
            }
        }

        /// <summary>Hands emerge at <paramref name="center"/>, hold the raised pose, slam (impact after
        /// <see cref="HandsImpactDelay"/>) and sink back into the ground. World VFX, not attached to Hades.</summary>
        public static void SpectralHands(Vector3 center, float radius, Color tint)
        {
            if (!Ready) return;
            float s = Mathf.Max(0.6f, radius * 1.75f / (HandsWidthPx * U));
            var fx = FrameFx.Play(S.handsRise, center, new Vector2(s, s), Order(center.y, 40), false, 0f, true, tint);
            if (fx == null) return;
            int gen = fx.gen;
            float riseEnd = S.handsRise.Length + HandsHold;
            bool slammed = false;
            fx.update = x =>
            {
                if (x.gen != gen || slammed || x.t < riseEnd) return;
                slammed = true;
                float over = x.t - riseEnd;
                x.Switch(S.handsSlam, false);
                x.t = over;
                bool logged = false;
                x.update = LogTimings ? y =>
                {
                    if (logged || FrameFx.FrameAt(y.clip, y.t) < S.slamImpactFrame) return;
                    logged = true;
                    Debug.Log($"[HadesFx] slam impact frame shown t={Time.time:0.000}");
                } : (Action<FrameFx.Fx>)null;
            };
        }

        // ------------------------------------------------------------------ universal minion spawn

        /// <summary>Seconds from the ground crack to the frame where the fog fully hides the skeleton.</summary>
        public static float SwapDelay => Ready ? S.skeletonSpawn.TimeOfFrame(Mathf.Min(S.swapHiddenFrame, S.skeletonSpawn.frames.Length - 1)) : 0f;

        /// <summary>
        /// Ground cracks, an unarmoured skeleton rises and dense purple fog hides it (swap moment =
        /// <see cref="SwapDelay"/>), then MinionFogReveal thins the fog over the real hero. The skeleton is a
        /// visual only. The fog is sized to the hero (large heroes) and stretched upward for flying heroes.
        /// </summary>
        public static void MinionSpawn(Vector3 ground, float heroHeight, float heroWidth, bool flying, int sortingOrder)
        {
            if (!Ready) return;
            float s = Mathf.Max(0.55f, heroHeight * 1.18f / (FogHeightPx * U), heroWidth * 1.15f / (FogWidthPx * U));
            float sy = flying ? s * 1.3f : s;
            var fx = FrameFx.Play(S.skeletonSpawn, ground, new Vector2(s, sy), sortingOrder, false, 0f, false);
            if (fx == null) return;
            int gen = fx.gen;
            float spawnLen = S.skeletonSpawn.Length;
            bool revealed = false;
            bool loggedSwap = false;
            fx.update = x =>
            {
                if (LogTimings && !loggedSwap && x.gen == gen && !revealed && FrameFx.FrameAt(x.clip, x.t) >= S.swapHiddenFrame)
                {
                    loggedSwap = true;
                    Debug.Log($"[HadesFx] spawn fog frame {S.swapHiddenFrame} shown t={Time.time:0.000}");
                }
                if (x.gen != gen || revealed || x.t < spawnLen) return;
                revealed = true;
                float over = x.t - spawnLen;
                x.Switch(S.fogReveal, false); // first reveal frame = last spawn frame (dense fog)
                x.t = over;
                x.update = null;
            };
        }

        static int Order(float y, int bias) => Mathf.RoundToInt(-y * 100f) + bias;
    }
}
