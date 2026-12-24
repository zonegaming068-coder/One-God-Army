using System.Collections.Generic;
using UnityEngine;

namespace OneGodArmy
{
    /// <summary>
    /// The god's look grows with its evolution (god level 10 / 25 / 50):
    /// Awakened - a glowing rune circle under the feet; Ascended - plus wings of light and rising sparks;
    /// Supreme - plus golden sun rays behind and a halo crown. Used on the battlefield (world sprites) and,
    /// through <see cref="AddToUI"/>, on the home stage.
    /// </summary>
    public class GodAura : MonoBehaviour
    {
        readonly List<(Transform t, float spin, float pulse, float baseScale, SpriteRenderer r, float baseAlpha)> parts = new();
        float time;

        public static GodAura Create(CharacterView view, EvolutionStage stage, Color glow)
        {
            if (stage < EvolutionStage.Awakened || view == null) return null;
            var go = new GameObject("godAura");
            go.transform.SetParent(view.transform, false);
            var a = go.AddComponent<GodAura>();
            float h = view.Height;
            var gold = new Color(1f, 0.82f, 0.3f);
            // rune circle on the ground
            a.Part("runes", RuneRing, Color.Lerp(glow, Color.white, 0.2f).WithAlpha(0.85f), new Vector3(0, 0.05f, 0), new Vector2(2.6f, 1.0f), -60, 18f, 0.04f);
            a.Part("groundGlow", SpriteFactory.Glow, glow.WithAlpha(0.45f), new Vector3(0, 0.05f, 0), new Vector2(3.2f, 1.3f), -61, 0, 0.08f);
            if (stage >= EvolutionStage.Ascended)
            {
                for (int s = -1; s <= 1; s += 2)
                {
                    var w = a.Part("lightWing", Wing, Color.Lerp(glow, Color.white, 0.55f).WithAlpha(0.95f), new Vector3(s * h * 0.1f, h * 0.55f, 0), new Vector2(s * h * 0.9f, h * 0.9f), -55, 0, 0.04f, false);
                    a.Part("wingGlow", Wing, glow.WithAlpha(0.6f), new Vector3(s * h * 0.1f, h * 0.55f, 0), new Vector2(s * h * 1.0f, h * 1.0f), -56, 0, 0.08f);
                    w.gameObject.AddComponent<WingFlap>().side = s;
                }
                Fx.CreateAura(go.transform, Color.Lerp(glow, Color.white, 0.5f), 1.9f);
            }
            if (stage >= EvolutionStage.Supreme)
            {
                a.Part("sunRays", Rays, new Color(1f, 0.78f, 0.2f, 0.8f), new Vector3(0, h * 0.55f, 0), Vector2.one * h * 2.1f, -70, 9f, 0.05f, false);
                a.Part("sunGlow", SpriteFactory.Glow, gold.WithAlpha(0.35f), new Vector3(0, h * 0.55f, 0), Vector2.one * h * 1.5f, -71, 0, 0.07f);
                a.Part("halo", HaloRing, new Color(1f, 0.8f, 0.2f, 1f), new Vector3(0, h * 0.86f, 0), new Vector2(h * 0.62f, h * 0.62f), -50, 0, 0.04f, false);
                Fx.CreateAura(go.transform, gold, 2.4f);
            }
            return a;
        }

        SpriteRenderer Part(string n, Sprite sp, Color c, Vector3 pos, Vector2 scale, int order, float spin, float pulse, bool additive = true)
        {
            var go = new GameObject(n);
            go.transform.SetParent(transform, false);
            go.transform.localPosition = pos;
            go.transform.localScale = new Vector3(scale.x, scale.y, 1);
            var r = go.AddComponent<SpriteRenderer>();
            r.sprite = sp; r.color = c; r.sortingOrder = order;
            r.sharedMaterial = additive ? Mats.Additive : Mats.Sprite;
            // a spinning flat ring is drawn in its own child so it can be squashed into perspective
            if (spin != 0)
            {
                var inner = new GameObject(n + "Spin");
                inner.transform.SetParent(go.transform, false);
                var ri = inner.AddComponent<SpriteRenderer>();
                ri.sprite = sp; ri.color = c; ri.sortingOrder = order; ri.sharedMaterial = additive ? Mats.Additive : Mats.Sprite;
                r.enabled = false;
                parts.Add((inner.transform, spin, pulse, 1f, ri, c.a));
                // the parent carries the squash; the child spins inside it
                return ri;
            }
            parts.Add((go.transform, 0, pulse, 1f, r, c.a));
            return r;
        }

        void Update()
        {
            time += Time.deltaTime;
            foreach (var p in parts)
            {
                if (p.t == null) continue;
                if (p.spin != 0) p.t.localRotation = Quaternion.Euler(0, 0, time * p.spin);
                if (p.pulse > 0 && p.r != null) p.r.color = p.r.color.WithAlpha(p.baseAlpha * (1f - p.pulse * 4f * (0.5f + 0.5f * Mathf.Sin(time * 2.4f))));
            }
        }

        // ------------------------------------------------------------ UI (home stage)

        /// <summary>Adds the same look behind/under a UI portrait (sizes in UI pixels).</summary>
        public static void AddToUI(RectTransform stage, Vector2 anchor, float size, EvolutionStage evo, Color glow)
        {
            if (evo < EvolutionStage.Awakened) return;
            var gold = new Color(1f, 0.82f, 0.3f);
            if (evo >= EvolutionStage.Supreme)
            {
                var rays = UI.Img(stage, Rays, gold.WithAlpha(0.45f), "evoRays");
                rays.rectTransform.Place(anchor, new Vector2(0, size * 0.55f), Vector2.one * size * 1.6f);
                UIAnimator.On(rays).spin = 8f;
            }
            var squash = UI.Rect(stage, "evoRunes");
            squash.Place(anchor, new Vector2(0, size * 0.02f), new Vector2(size * 1.05f, size * 0.38f));
            var runes = UI.Img(squash, RuneRing, Color.Lerp(glow, Color.white, 0.2f).WithAlpha(0.9f), "runes");
            runes.rectTransform.Place(new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(size * 1.05f, size * 1.05f));
            squash.localScale = new Vector3(1f, 0.36f, 1f);
            squash.sizeDelta = new Vector2(size * 1.05f, size * 1.05f);
            UIAnimator.On(runes).spin = 18f;
        }

        // ------------------------------------------------------------ sprites

        static Sprite runeRing, wing, rays, halo;

        static Sprite Tex(int size, System.Func<float, float, float> alpha, float pivotX = 0.5f, float pivotY = 0.5f)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            var px = new Color32[size * size];
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float u = (x + 0.5f) / size * 2f - 1f, v = (y + 0.5f) / size * 2f - 1f;
                    px[y * size + x] = new Color(1, 1, 1, Mathf.Clamp01(alpha(u, v)));
                }
            tex.SetPixels32(px);
            tex.Apply(false, true);
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(pivotX, pivotY), size);
        }

        static float Band(float d, float r, float w) => Mathf.Clamp01(1f - Mathf.Abs(d - r) / w);

        /// <summary>Two rings with rune marks between them.</summary>
        static Sprite RuneRing => runeRing ??= Tex(256, (u, v) =>
        {
            float d = Mathf.Sqrt(u * u + v * v), a = Mathf.Atan2(v, u);
            float rings = Mathf.Max(Band(d, 0.92f, 0.03f), Band(d, 0.7f, 0.025f));
            float seg = Mathf.Repeat(a / (Mathf.PI * 2f) * 16f, 1f);
            float rune = d > 0.74f && d < 0.88f && seg > 0.3f && seg < 0.7f ? (Mathf.Abs(seg - 0.5f) < 0.06f || Mathf.Abs(d - 0.81f) < 0.02f ? 1f : 0f) : 0f;
            float inner = Mathf.Clamp01(1f - d / 0.7f) * 0.25f;
            return Mathf.Max(rings, Mathf.Max(rune, inner));
        });

        /// <summary>A wing of light pointing right and up (mirrored by negative x scale): long feathers fanned from the shoulder.</summary>
        static Sprite Wing => wing ??= Tex(256, (u, v) =>
        {
            float x = (u + 1f) * 0.5f, y = (v + 1f) * 0.5f; // 0..1, shoulder at (0.05, 0.35)
            float best = 0f;
            for (int k = 0; k < 5; k++)
            {
                float ang = (8f + k * 17f) * Mathf.Deg2Rad, len = 0.95f - k * 0.14f, wid = 0.075f + k * 0.006f;
                float dx = x - 0.05f, dy = y - 0.35f;
                float along = dx * Mathf.Cos(ang) + dy * Mathf.Sin(ang);
                float across = -dx * Mathf.Sin(ang) + dy * Mathf.Cos(ang);
                if (along < 0f || along > len) continue;
                float taper = wid * (1f - Mathf.Pow(along / len, 2.5f)) + 0.01f;
                float a = Mathf.Clamp01((taper - Mathf.Abs(across)) / 0.02f);
                best = Mathf.Max(best, a * (0.75f + 0.25f * (1f - along / len)));
            }
            return best;
        }, 0.05f, 0.35f);

        static Sprite Rays => rays ??= Tex(256, (u, v) =>
        {
            float d = Mathf.Sqrt(u * u + v * v), a = Mathf.Atan2(v, u);
            float ray = Mathf.Pow(Mathf.Abs(Mathf.Cos(a * 6f)), 3f);
            return ray * Mathf.Clamp01(1f - d) * Mathf.Clamp01(d * 3f);
        });

        static Sprite HaloRing => halo ??= Tex(128, (u, v) =>
        {
            float d = Mathf.Sqrt(u * u + v * v);
            return Band(d, 0.8f, 0.12f) + Band(d, 0.8f, 0.35f) * 0.4f;
        });
    }

    /// <summary>Slow beat of a wing of light.</summary>
    public class WingFlap : MonoBehaviour
    {
        public int side = 1;
        float t;
        Quaternion baseRot;
        void Start() => baseRot = transform.localRotation;
        void Update()
        {
            t += Time.deltaTime;
            transform.localRotation = baseRot * Quaternion.Euler(0, 0, side * Mathf.Sin(t * 2.2f) * 8f);
        }
    }
}
