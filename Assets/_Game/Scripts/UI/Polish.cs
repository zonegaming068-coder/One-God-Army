using UnityEngine;
using UnityEngine.UI;

namespace OneGodArmy
{
    /// <summary>Finishing touches shared by screens: shine sweeps on key buttons, ribbon titles and corner ornaments.</summary>
    public static class Polish
    {
        /// <summary>
        /// Page entrance: the page's blocks (and the first rows of any scroll list) pop in one after another,
        /// a slight scale-up with a fade, so a page assembles itself instead of appearing at once.
        /// </summary>
        public static void Entrance(RectTransform page, float step = 0.035f, int max = 16)
        {
            var targets = new System.Collections.Generic.List<Transform>();
            foreach (Transform c in page)
            {
                if (!c.gameObject.activeSelf) continue;
                var sr = c.GetComponentInChildren<ScrollRect>();
                if (sr != null && sr.content != null && sr.content.childCount > 0)
                    foreach (Transform r in sr.content) { if (r.gameObject.activeSelf) targets.Add(r); if (targets.Count >= max) break; }
                else targets.Add(c);
                if (targets.Count >= max) break;
            }
            for (int n = 0; n < targets.Count; n++)
            {
                var t = targets[n];
                float delay = n * step;
                // elements with their own fading group keep it; the rest get a temporary one
                if (t.GetComponent<CanvasGroup>() == null)
                {
                    var cg = t.gameObject.AddComponent<CanvasGroup>();
                    cg.alpha = 0f;
                    Tweener.Add(t, 0.22f, delay, k => { if (cg) cg.alpha = k; }, Ease.OutCubic, () => { if (cg) Object.Destroy(cg); });
                }
                // pulsing elements own their scale, so they only fade
                if (t.GetComponent<UIAnimator>() != null) continue;
                var to = t.localScale;
                UI.TweenScale(t, to * 0.86f, to, 0.32f, Ease.OutBack, delay);
            }
        }

        /// <summary>A diagonal band of light that sweeps across a button every few seconds.</summary>
        public static void Shine(Component target, float every = 3.2f, float inset = 10f)
        {
            if (target == null) return;
            var mask = UI.Rect(target.transform, "shineMask");
            mask.Stretch(inset, inset, inset, inset + 6f);
            mask.gameObject.AddComponent<RectMask2D>();
            var band = UI.Img(mask, Band, new Color(1f, 1f, 1f, 0.38f), "shine");
            band.rectTransform.anchorMin = band.rectTransform.anchorMax = new Vector2(0f, 0.5f);
            band.rectTransform.sizeDelta = new Vector2(70f, 400f);
            band.rectTransform.localRotation = Quaternion.Euler(0, 0, -22f);
            var sweep = band.gameObject.AddComponent<ShineSweep>();
            sweep.every = every;
            sweep.mask = mask;
            var label = target.transform.Find("label");
            if (label != null) label.SetAsLastSibling();
        }

        static Sprite band;
        static Sprite Band
        {
            get
            {
                if (band != null) return band;
                var tex = new Texture2D(32, 4, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, name = "shineBand" };
                for (int x = 0; x < 32; x++) { float a = Mathf.Sin((x + 0.5f) / 32f * Mathf.PI); a *= a; for (int y = 0; y < 4; y++) tex.SetPixel(x, y, new Color(1, 1, 1, a)); }
                tex.Apply(false, true);
                return band = Sprite.Create(tex, new Rect(0, 0, 32, 4), new Vector2(0.5f, 0.5f), 100);
            }
        }

        /// <summary>A ribbon banner sprite (white, to be tinted): a band with folded, forked tails. 9-sliced across.</summary>
        public static Sprite Ribbon => ribbon != null ? ribbon : (ribbon = MakeRibbon());
        static Sprite ribbon;

        static Sprite MakeRibbon()
        {
            const int w = 320, h = 128, tail = 70;
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear, name = "ribbon" };
            var px = new Color[w * h];
            for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                float fx = Mathf.Min(x, w - 1 - x) + 0.5f; // distance from the nearer side
                float fy = y + 0.5f;
                Color c = new Color(0, 0, 0, 0);
                // tails: lower, darker, with a V notch at the outer end
                bool inTailBand = fy > 10 && fy < h - 34;
                float notch = Mathf.Abs(fy - (h - 24) * 0.5f - 5f) * 0.55f;
                if (fx < tail + 10 && inTailBand && fx > notch)
                {
                    float v = 0.58f + 0.12f * (fy / h);
                    c = new Color(v, v, v, 1f);
                    if (fy < 13 || fy > h - 37) c = new Color(0.3f, 0.3f, 0.3f, 1f);
                }
                // fold shadow where the tail meets the band
                if (fx >= tail - 4 && fx < tail + 14 && fy > 6 && fy < 30) c = new Color(0.35f, 0.35f, 0.35f, 1f);
                // main band, raised
                if (fx >= tail && fy > 24 && fy < h - 6)
                {
                    float t = (fy - 24) / (h - 30);
                    float v = Mathf.Lerp(0.78f, 1f, t);
                    if (fy < 30 || fy > h - 12) v = 0.42f;                 // dark edge
                    else if (fy > h - 22) v = Mathf.Min(1f, v + 0.12f);   // top highlight
                    if (fx < tail + 4) v *= 0.7f;
                    c = new Color(v, v, v, 1f);
                }
                px[y * w + x] = c;
            }
            tex.SetPixels(px);
            tex.Apply(false, true);
            return Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 100, 0, SpriteMeshType.FullRect, new Vector4(tail + 20, 0, tail + 20, 0));
        }

        /// <summary>Small gold gems on the four corners of a framed panel.</summary>
        public static void Corners(RectTransform panel, float size = 46f)
        {
            for (int i = 0; i < 4; i++)
            {
                var a = new Vector2(i % 2, i / 2);
                var gem = UI.Img(panel, SpriteFactory.Shaded(SpriteFactory.Shape.Diamond, 0.06f), Palette.Gold, "corner" + i);
                gem.rectTransform.Place(a, new Vector2(a.x < 0.5f ? 10 : -10, a.y < 0.5f ? 10 : -10), new Vector2(size, size));
                var core = UI.Img(gem.transform, SpriteFactory.Shaded(SpriteFactory.Shape.Diamond, 0f), new Color(0.55f, 0.85f, 1f), "gem");
                core.rectTransform.Stretch(size * 0.3f, size * 0.3f, size * 0.3f, size * 0.3f);
            }
        }
    }

    /// <summary>Moves a light band across its mask, waits, repeats.</summary>
    public class ShineSweep : MonoBehaviour
    {
        public float every = 3f;
        public RectTransform mask;
        float t;
        RectTransform rt;

        void Start() { rt = (RectTransform)transform; t = Random.value * every; }

        void Update()
        {
            t += Time.unscaledDeltaTime;
            float cycle = t % every, run = 0.65f;
            float w = mask.rect.width;
            float k = Mathf.Clamp01(cycle / run);
            rt.anchoredPosition = new Vector2(Mathf.Lerp(-80f, w + 80f, k * k * (3f - 2f * k)), 0f);
        }
    }
}
