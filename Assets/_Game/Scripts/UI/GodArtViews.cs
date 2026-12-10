using UnityEngine;
using UnityEngine.UI;

namespace OneGodArmy
{
    /// <summary>
    /// UI version of an imported sprite character (menus, cards, HUD): shows the approved idle pose
    /// with the 60 fps breathing motion and flickering lightning glows. No Animator needed in UI.
    /// </summary>
    public class SpriteIdleImage : MonoBehaviour
    {
        SpriteAnimSet set;
        RectTransform art;
        Image[] glows;
        Image frameImg;
        float t;
        public bool animate = true;

        public static SpriteIdleImage Create(RectTransform parent, SpriteAnimSet set, float boxSize)
        {
            var v = parent.gameObject.AddComponent<SpriteIdleImage>();
            v.Build(set, boxSize);
            return v;
        }

        void Build(SpriteAnimSet s, float box)
        {
            set = s;
            var img = UI.Img(transform, s.idle.frames[0], Color.white, "art");
            img.preserveAspect = true;
            img.raycastTarget = false;
            art = img.rectTransform;
            float h = box * 1.08f;
            float w = h * s.cellPixels.x / s.cellPixels.y;
            art.anchorMin = art.anchorMax = new Vector2(0.5f, 0f);
            art.pivot = s.pivot;
            art.sizeDelta = new Vector2(w, h);
            art.anchoredPosition = new Vector2(0, box * 0.02f);
            if (!s.godIdleEffects)
            {
                // frame-animated idle (Hades: approved 240-frame / 60 fps loop), no Zeus glows or breathing
                glows = new Image[0];
                frameImg = img;
                t = Random.value * Mathf.Max(0.1f, s.idle.Length);
                return;
            }
            float px = h / s.cellPixels.y; // UI px per source pixel
            var pts = new[] { s.fistPoint, s.boltPoint, s.eyesPoint };
            var sizes = new[] { 0.75f, 0.9f, 0.45f };
            glows = new Image[3];
            for (int i = 0; i < 3; i++)
            {
                var g = UI.Img(art, SpriteFactory.Glow, new Color(0.45f, 0.8f, 1f, 0f), "glow" + i);
                g.raycastTarget = false;
                var rt = g.rectTransform;
                rt.anchorMin = rt.anchorMax = Vector2.zero;
                rt.anchoredPosition = new Vector2(pts[i].x * w, pts[i].y * h);
                rt.sizeDelta = Vector2.one * sizes[i] * s.pixelsPerUnit * px;
                glows[i] = g;
            }
            t = Random.value * 4f;
        }

        void Update()
        {
            if (!animate || art == null) return;
            t += Time.unscaledDeltaTime;
            if (frameImg != null)
            {
                var c = set.idle;
                float len = Mathf.Max(0.01f, c.Length);
                int f = Mathf.Min(FrameFx.FrameAt(c, t % len), c.frames.Length - 1);
                if (frameImg.sprite != c.frames[f]) frameImg.sprite = c.frames[f];
                return;
            }
            float breath = Mathf.Sin(t * Mathf.PI * 2f / Mathf.Max(0.5f, set.breathPeriod)) * set.breathAmount;
            art.localScale = new Vector3(1f, 1f + breath, 1f);
            for (int i = 0; i < glows.Length; i++)
            {
                float n = Mathf.PerlinNoise(t * (i == 2 ? 1.3f : 7f), i * 3.7f);
                var c = glows[i].color;
                c.a = i == 2 ? 0.18f + 0.12f * n : 0.12f + 0.38f * n * n;
                glows[i].color = c;
            }
        }
    }

    /// <summary>
    /// Epic Fantasy god portrait for God Selection / Upgrade. The figure breathes on the approved 4 s
    /// loop and original electric arcs crackle in its hands (shader OneGodArmy/UI/GodPortrait);
    /// the painted background is masked out of the motion and stays still.
    /// </summary>
    public static class EpicPortrait
    {
        static Shader shader;

        public static Image Create(RectTransform parent, SpriteAnimSet set, Vector2 size)
        {
            if (shader == null) shader = Shader.Find("OneGodArmy/UI/GodPortrait");
            var img = UI.Img(parent, set.portrait, Color.white, "epicPortrait");
            img.raycastTarget = false;
            img.rectTransform.sizeDelta = size;
            if (shader != null && set.portraitMask != null)
            {
                var m = new Material(shader) { name = "GodPortrait (instance)" };
                m.SetTexture("_MaskTex", set.portraitMask);
                var r = set.portrait.rect;
                m.SetFloat("_Aspect", r.width / r.height);
                var sp = set.portraitSparks;
                if (sp != null && sp.Length > 0) m.SetVector("_Spark0", new Vector4(sp[0].x, sp[0].y, 0.085f, 0));
                if (sp != null && sp.Length > 1) m.SetVector("_Spark1", new Vector4(sp[1].x, sp[1].y, 0.06f, 0));
                m.SetVector("_Bolt", set.portraitBolt);
                m.SetVector("_Eyes", set.portraitEyes);
                m.SetFloat("_Period", set.breathPeriod);
                img.material = m;
            }
            return img;
        }
    }
}
