using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace OneGodArmy
{
    /// <summary>Code-first uGUI kit: styled fantasy panels, glossy buttons, outlined text, bars, icons and tweens.</summary>
    public static class UI
    {
        public const float RefW = 1080, RefH = 1920;

        static Material titleMat, bodyMat;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { titleMat = null; bodyMat = null; }
        public static Material TitleMat
        {
            get
            {
                if (titleMat != null) return titleMat;
                titleMat = new Material(Fonts.Title.material) { name = "TitleOutline" };
                titleMat.EnableKeyword(ShaderUtilities.Keyword_Outline);
                titleMat.SetFloat(ShaderUtilities.ID_OutlineWidth, 0.24f);
                titleMat.SetColor(ShaderUtilities.ID_OutlineColor, new Color(0.06f, 0.04f, 0.12f, 1f));
                titleMat.EnableKeyword(ShaderUtilities.Keyword_Underlay);
                titleMat.SetColor(ShaderUtilities.ID_UnderlayColor, new Color(0, 0, 0, 0.6f));
                titleMat.SetFloat(ShaderUtilities.ID_UnderlayOffsetY, -0.9f);
                titleMat.SetFloat(ShaderUtilities.ID_UnderlaySoftness, 0.2f);
                titleMat.SetFloat(ShaderUtilities.ID_FaceDilate, 0.08f);
                return titleMat;
            }
        }

        public static Material BodyMat
        {
            get
            {
                if (bodyMat != null) return bodyMat;
                bodyMat = new Material(Fonts.Body.material) { name = "BodyOutline" };
                bodyMat.EnableKeyword(ShaderUtilities.Keyword_Outline);
                bodyMat.SetFloat(ShaderUtilities.ID_OutlineWidth, 0.14f);
                bodyMat.SetColor(ShaderUtilities.ID_OutlineColor, new Color(0.04f, 0.03f, 0.1f, 1f));
                return bodyMat;
            }
        }

        // ------------------------------------------------------------ canvas

        public static Canvas CreateCanvas(string name, int order, Transform parent = null)
        {
            var go = new GameObject(name, typeof(RectTransform));
            if (parent) go.transform.SetParent(parent, false);
            var c = go.AddComponent<Canvas>();
            c.renderMode = RenderMode.ScreenSpaceOverlay;
            c.sortingOrder = order;
            var scaler = go.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(RefW, RefH);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = Screen.width > Screen.height ? 1f : 0.35f;
            go.AddComponent<GraphicRaycaster>();
            EnsureEventSystem();
            return c;
        }

        public static void EnsureEventSystem()
        {
            if (EventSystem.current != null) return;
            var es = UnityEngine.Object.FindAnyObjectByType<EventSystem>();
            if (es != null) return;
            var go = new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
            UnityEngine.Object.DontDestroyOnLoad(go);
        }

        // ------------------------------------------------------------ rect helpers

        public static RectTransform Rect(Transform parent, string name = "rect")
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            return (RectTransform)go.transform;
        }

        public static RectTransform Stretch(this RectTransform rt, float left = 0, float top = 0, float right = 0, float bottom = 0)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(left, bottom);
            rt.offsetMax = new Vector2(-right, -top);
            return rt;
        }

        /// <summary>Place by anchor point (0..1), pivot, position offset and size.</summary>
        public static RectTransform Place(this RectTransform rt, Vector2 anchor, Vector2 pos, Vector2 size, Vector2? pivot = null)
        {
            rt.anchorMin = rt.anchorMax = anchor;
            rt.pivot = pivot ?? new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
            return rt;
        }

        public static RectTransform Place(this RectTransform rt, float ax, float ay, float x, float y, float w, float h)
            => rt.Place(new Vector2(ax, ay), new Vector2(x, y), new Vector2(w, h));

        /// <summary>Stretch horizontally between anchors, fixed height.</summary>
        public static RectTransform HBand(this RectTransform rt, float anchorY, float y, float height, float left = 0, float right = 0, float pivotY = 0.5f)
        {
            rt.anchorMin = new Vector2(0, anchorY);
            rt.anchorMax = new Vector2(1, anchorY);
            rt.pivot = new Vector2(0.5f, pivotY);
            rt.anchoredPosition = new Vector2((left - right) * 0.5f, y);
            rt.sizeDelta = new Vector2(-(left + right), height);
            return rt;
        }

        // ------------------------------------------------------------ graphics

        public static Image Img(Transform parent, Sprite s, Color c, string name = "img", bool raycast = false)
        {
            var rt = Rect(parent, name);
            var img = rt.gameObject.AddComponent<Image>();
            img.sprite = s;
            img.color = c;
            img.raycastTarget = raycast;
            if (s != null && s.border.sqrMagnitude > 0) img.type = Image.Type.Sliced;
            return img;
        }

        /// <summary>A rounded fantasy panel: dark gradient body, gold rim, inner glow.</summary>
        public static Image Panel(Transform parent, Color fill, string name = "panel", bool goldRim = true, int radius = 28)
        {
            var img = Img(parent, SpriteFactory.UIRound(radius, 2), fill, name, true);
            if (goldRim)
            {
                var rim = Img(img.transform, SpriteFactory.UIRound(radius, 3), Palette.Gold.WithAlpha(0.9f), "rim");
                rim.rectTransform.Stretch(-2, -2, -2, -2);
            }
            return img;
        }

        public static TextMeshProUGUI Text(Transform parent, string s, float size, Color c, bool title = true, TextAlignmentOptions align = TextAlignmentOptions.Center, string name = "text")
        {
            var rt = Rect(parent, name);
            var t = rt.gameObject.AddComponent<TextMeshProUGUI>();
            t.font = title ? Fonts.Title : Fonts.Body;
            t.fontSharedMaterial = title ? TitleMat : BodyMat;
            t.text = s;
            t.fontSize = size;
            t.color = c;
            t.alignment = align;
            t.raycastTarget = false;
            t.textWrappingMode = TextWrappingModes.Normal;
            t.overflowMode = TextOverflowModes.Overflow;
            t.enableAutoSizing = false;
            rt.gameObject.AddComponent<LocText>().Apply();
            return t;
        }

        public static TextMeshProUGUI Gradient(this TextMeshProUGUI t, Color top, Color bottom)
        {
            t.enableVertexGradient = true;
            t.colorGradient = new VertexGradient(top, top, bottom, bottom);
            t.color = Color.white;
            return t;
        }

        public static Button Button(Transform parent, string label, Color color, Action onClick, float w = 360, float h = 120, float fontSize = 54, string name = "button", string sfx = "button")
        {
            var img = Img(parent, SpriteFactory.UIRound(32, 1), color, name, true);
            img.rectTransform.sizeDelta = new Vector2(w, h);
            var b = img.gameObject.AddComponent<Button>();
            b.transition = Selectable.Transition.None;
            b.targetGraphic = img;
            img.gameObject.AddComponent<ButtonFx>();
            // top gloss
            var gloss = Img(img.transform, SpriteFactory.UIRound(24, 0), new Color(1, 1, 1, 0.1f), "gloss");
            gloss.rectTransform.anchorMin = new Vector2(0, 0.58f);
            gloss.rectTransform.anchorMax = new Vector2(1, 1);
            gloss.rectTransform.offsetMin = new Vector2(14, 0);
            gloss.rectTransform.offsetMax = new Vector2(-14, -7);
            // Divine Patron gets every ad reward without the ad, so the "AD" buttons say FREE
            if (label != null && Iap.Patron) label = label == "AD" ? "FREE" : label.StartsWith("AD: ") ? "FREE: " + label.Substring(4) : label;
            if (!string.IsNullOrEmpty(label))
            {
                var t = Text(img.transform, label, fontSize, Color.white, true, TextAlignmentOptions.Center, "label");
                t.rectTransform.Stretch(12, 6, 12, 14);
                t.textWrappingMode = TextWrappingModes.NoWrap;
                t.enableAutoSizing = true;
                t.fontSizeMin = 18;
                t.fontSizeMax = fontSize;
            }
            if (onClick != null) b.onClick.AddListener(() => { Sfx.Play(sfx); onClick(); });
            return b;
        }

        public static void SetLabel(this Button b, string s)
        {
            var t = b.transform.Find("label")?.GetComponent<TextMeshProUGUI>();
            if (t != null) t.text = s;
        }

        public static void SetInteractable(this Button b, bool on, Color baseColor)
        {
            b.interactable = on;
            ((Image)b.targetGraphic).color = on ? baseColor : Palette.ButtonGray.Mul(0.8f);
        }

        public static ProgressBar Bar(Transform parent, Color fill, float w, float h, string name = "bar")
        {
            var back = Img(parent, SpriteFactory.UIRound(Mathf.Clamp((int)(h * 0.5f), 6, 30), 0), new Color(0.03f, 0.03f, 0.08f, 0.85f), name);
            back.rectTransform.sizeDelta = new Vector2(w, h);
            var bar = back.gameObject.AddComponent<ProgressBar>();
            var fillImg = Img(back.transform, SpriteFactory.UIRound(Mathf.Clamp((int)(h * 0.5f), 6, 30), 1), fill, "fill");
            fillImg.rectTransform.anchorMin = new Vector2(0, 0);
            fillImg.rectTransform.anchorMax = new Vector2(1, 1);
            fillImg.rectTransform.offsetMin = new Vector2(4, 4);
            fillImg.rectTransform.offsetMax = new Vector2(-4, -4);
            var label = Text(back.transform, "", h * 0.62f, Color.white, false);
            label.rectTransform.Stretch();
            label.textWrappingMode = TextWrappingModes.NoWrap;
            bar.Init(fillImg, label);
            return bar;
        }

        public static RectTransform Icon(Transform parent, Currency c, float size)
        {
            var rt = Rect(parent, "icon_" + c);
            rt.sizeDelta = new Vector2(size, size);
            var col = Palette.Of(c);
            var painted = PremiumIcons.Currency(c);
            if (painted != null)
            {
                // painted currency art (gold coin, crystal, essence orb, divine shard)
                var pi = Img(rt, painted, Color.white, "art");
                pi.preserveAspect = true;
                pi.raycastTarget = false;
                pi.rectTransform.Stretch(-size * 0.12f, -size * 0.12f, -size * 0.12f, -size * 0.12f);
                return rt;
            }
            switch (c)
            {
                case Currency.Gold:
                {
                    var o = Img(rt, SpriteFactory.Shaded(SpriteFactory.Shape.Circle), col, "coin");
                    o.rectTransform.Stretch();
                    var inner = Img(rt, SpriteFactory.Shaded(SpriteFactory.Shape.Circle, 0f), col.Mul(0.85f), "inner");
                    inner.rectTransform.Stretch(size * 0.2f, size * 0.2f, size * 0.2f, size * 0.2f);
                    var star = Img(rt, SpriteFactory.Shaded(SpriteFactory.Shape.Star, 0f), new Color(1f, 0.95f, 0.7f), "star");
                    star.rectTransform.Stretch(size * 0.3f, size * 0.3f, size * 0.3f, size * 0.3f);
                    break;
                }
                case Currency.Crystals:
                {
                    var g = Img(rt, SpriteFactory.Glow, col.WithAlpha(0.6f), "glow");
                    g.rectTransform.Stretch(-size * 0.3f, -size * 0.3f, -size * 0.3f, -size * 0.3f);
                    var d = Img(rt, SpriteFactory.Shaded(SpriteFactory.Shape.Diamond), col, "gem");
                    d.rectTransform.Stretch(size * 0.05f, 0, size * 0.05f, 0);
                    break;
                }
                case Currency.DivineShards:
                {
                    var g = Img(rt, SpriteFactory.Glow, col.WithAlpha(0.6f), "glow");
                    g.rectTransform.Stretch(-size * 0.3f, -size * 0.3f, -size * 0.3f, -size * 0.3f);
                    var d = Img(rt, SpriteFactory.Shaded(SpriteFactory.Shape.Star), col, "shard");
                    d.rectTransform.Stretch();
                    break;
                }
                case Currency.Essence:
                {
                    var d = Img(rt, SpriteFactory.Shaded(SpriteFactory.Shape.Teardrop), col, "drop");
                    d.rectTransform.Stretch(size * 0.1f, 0, size * 0.1f, 0);
                    break;
                }
                default:
                {
                    var cup = Img(rt, BlessingIcons.Ui(BlessingIcons.UiIcon.Trophy), Color.white, "cup");
                    cup.rectTransform.Stretch(-size * 0.1f, -size * 0.1f, -size * 0.1f, -size * 0.1f);
                    cup.preserveAspect = true;
                    break;
                }
            }
            return rt;
        }

        public static RectTransform CurrencyLabel(Transform parent, Currency c, int amount, float height, out TextMeshProUGUI text)
        {
            var rt = Rect(parent, "cost");
            rt.sizeDelta = new Vector2(height * 3.2f, height);
            var icon = Icon(rt, c, height * 0.9f);
            icon.Place(new Vector2(0, 0.5f), new Vector2(height * 0.45f, 0), new Vector2(height * 0.9f, height * 0.9f));
            text = Text(rt, Format(amount), height * 0.8f, Color.white, true, TextAlignmentOptions.Left);
            text.rectTransform.Stretch(height * 1.05f, 0, 0, 0);
            text.textWrappingMode = TextWrappingModes.NoWrap;
            return rt;
        }

        /// <summary>Radiating light rays made of thin triangles (for victories and reveals).</summary>
        public static RectTransform Sunburst(Transform parent, Color c, float size, int count)
        {
            var root = Rect(parent, "sunburst");
            root.sizeDelta = new Vector2(size, size);
            var tri = SpriteFactory.Flat(SpriteFactory.Shape.Triangle);
            for (int i = 0; i < count; i++)
            {
                var arm = Rect(root, "ray");
                arm.Place(new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(10, 10));
                arm.localRotation = Quaternion.Euler(0, 0, i * 360f / count);
                var ray = Img(arm, tri, c, "tri");
                // apex at the centre, wide end outwards
                ray.rectTransform.Place(new Vector2(0.5f, 0.5f), new Vector2(0, size * 0.25f), new Vector2(size * 0.16f, size * 0.5f));
                ray.rectTransform.localRotation = Quaternion.Euler(0, 0, 180);
            }
            return root;
        }

        /// <summary>Maps a content glyph to a drawable shape so icons never depend on font coverage.</summary>
        public static SpriteFactory.Shape GlyphShape(string g) => g switch
        {
            "ϟ" or "⚡" or "◈" => SpriteFactory.Shape.Diamond,
            "▲" or "➶" or "»" or "⚔" => SpriteFactory.Shape.Triangle,
            "◉" or "◎" or "◷" or "☀" => SpriteFactory.Shape.Circle,
            "♥" or "♨" or "☣" or "≋" or "❄" => SpriteFactory.Shape.Teardrop,
            "☠" or "☂" or "♛" => SpriteFactory.Shape.Crescent,
            "✚" or "✟" => SpriteFactory.Shape.Box,
            _ => SpriteFactory.Shape.Star,
        };

        public static string Format(long n)
        {
            if (n >= 1_000_000) return (n / 1_000_000f).ToString("0.#") + "M";
            if (n >= 10_000) return (n / 1000f).ToString("0.#") + "K";
            return n.ToString("N0");
        }

        public static CanvasGroup Group(this Component c)
        {
            var g = c.GetComponent<CanvasGroup>();
            if (g == null) g = c.gameObject.AddComponent<CanvasGroup>();
            return g;
        }

        public static void Clear(this Transform t)
        {
            for (int i = t.childCount - 1; i >= 0; i--) UnityEngine.Object.Destroy(t.GetChild(i).gameObject);
        }

        /// <summary>A vertical scroll list. Returns the content transform.</summary>
        public static RectTransform ScrollList(Transform parent, out ScrollRect scroll, float spacing = 20, RectOffset padding = null, bool grid = false, Vector2 cell = default, int columns = 3)
        {
            var view = Rect(parent, "scroll");
            var vimg = view.gameObject.AddComponent<Image>();
            vimg.color = new Color(0, 0, 0, 0.001f);
            view.gameObject.AddComponent<RectMask2D>();
            scroll = view.gameObject.AddComponent<ScrollRect>();
            scroll.horizontal = false;
            scroll.movementType = ScrollRect.MovementType.Elastic;
            scroll.scrollSensitivity = 40f;
            var content = Rect(view, "content");
            content.anchorMin = new Vector2(0, 1);
            content.anchorMax = new Vector2(1, 1);
            content.pivot = new Vector2(0.5f, 1);
            content.sizeDelta = Vector2.zero;
            scroll.content = content;
            scroll.viewport = view;
            if (grid)
            {
                var g = content.gameObject.AddComponent<GridLayoutGroup>();
                g.cellSize = cell;
                g.spacing = new Vector2(spacing, spacing);
                g.padding = padding ?? new RectOffset(20, 20, 20, 40);
                g.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
                g.constraintCount = columns;
                g.childAlignment = TextAnchor.UpperCenter;
            }
            else
            {
                var v = content.gameObject.AddComponent<VerticalLayoutGroup>();
                v.spacing = spacing;
                v.padding = padding ?? new RectOffset(20, 20, 20, 40);
                v.childControlHeight = false;
                v.childControlWidth = true;
                v.childForceExpandHeight = false;
                v.childForceExpandWidth = true;
                v.childAlignment = TextAnchor.UpperCenter;
            }
            var fit = content.gameObject.AddComponent<ContentSizeFitter>();
            fit.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            return content;
        }

        public static RectTransform Row(Transform parent, float height, string name = "row")
        {
            var rt = Rect(parent, name);
            rt.sizeDelta = new Vector2(0, height);
            var le = rt.gameObject.AddComponent<LayoutElement>();
            le.preferredHeight = height;
            le.minHeight = height;
            return rt;
        }

        // ------------------------------------------------------------ tweens

        public static void TweenScale(Transform t, Vector3 from, Vector3 to, float dur, Ease ease = Ease.OutBack, float delay = 0f, Action done = null)
            => Tweener.Add(t, dur, delay, k => { if (t) t.localScale = Vector3.LerpUnclamped(from, to, k); }, ease, done);

        public static void TweenPos(RectTransform t, Vector2 from, Vector2 to, float dur, Ease ease = Ease.OutCubic, float delay = 0f, Action done = null)
            => Tweener.Add(t, dur, delay, k => { if (t) t.anchoredPosition = Vector2.LerpUnclamped(from, to, k); }, ease, done);

        public static void TweenAlpha(CanvasGroup g, float from, float to, float dur, float delay = 0f, Action done = null)
            => Tweener.Add(g, dur, delay, k => { if (g) g.alpha = Mathf.Lerp(from, to, k); }, Ease.Linear, done);

        public static void PopIn(Transform t, float delay = 0f) => TweenScale(t, Vector3.one * 0.6f, Vector3.one, 0.35f, Ease.OutBack, delay);
    }

    public enum Ease { Linear, OutCubic, OutBack, InOutSine, OutElastic, InCubic }

    /// <summary>Unscaled-time tween runner (works while the battle is paused).</summary>
    public class Tweener : MonoBehaviour
    {
        class Tw { public UnityEngine.Object owner; public float dur, delay, t; public Action<float> apply; public Ease ease; public Action done; }
        static Tweener inst;
        readonly List<Tw> list = new List<Tw>();

        public static void Add(UnityEngine.Object owner, float dur, float delay, Action<float> apply, Ease ease, Action done)
        {
            if (inst == null)
            {
                var go = new GameObject("[Tweener]");
                DontDestroyOnLoad(go);
                inst = go.AddComponent<Tweener>();
            }
            inst.list.Add(new Tw { owner = owner, dur = Mathf.Max(0.0001f, dur), delay = delay, apply = apply, ease = ease, done = done });
            if (delay <= 0f) apply(0f);
        }

        public static void Kill(UnityEngine.Object owner)
        {
            if (inst != null) inst.list.RemoveAll(x => x.owner == owner);
        }

        void Update()
        {
            float dt = Time.unscaledDeltaTime;
            for (int i = 0; i < list.Count; i++)
            {
                var tw = list[i];
                if (tw.owner == null) { list.RemoveAt(i--); continue; }
                if (tw.delay > 0) { tw.delay -= dt; if (tw.delay > 0) continue; }
                tw.t += dt;
                float k = Mathf.Clamp01(tw.t / tw.dur);
                tw.apply(Evaluate(tw.ease, k));
                if (k >= 1f)
                {
                    list.RemoveAt(i--);
                    tw.done?.Invoke();
                }
            }
        }

        public static float Evaluate(Ease e, float k)
        {
            switch (e)
            {
                case Ease.OutCubic: return 1f - Mathf.Pow(1f - k, 3);
                case Ease.InCubic: return k * k * k;
                case Ease.OutBack: { const float c1 = 1.70158f, c3 = c1 + 1; return 1 + c3 * Mathf.Pow(k - 1, 3) + c1 * Mathf.Pow(k - 1, 2); }
                case Ease.InOutSine: return -(Mathf.Cos(Mathf.PI * k) - 1) / 2;
                case Ease.OutElastic:
                    if (k <= 0 || k >= 1) return k;
                    return Mathf.Pow(2, -10 * k) * Mathf.Sin((k * 10 - 0.75f) * (2 * Mathf.PI / 3)) + 1;
                default: return k;
            }
        }
    }

    /// <summary>Press squash and hover feedback for buttons.</summary>
    public class ButtonFx : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
    {
        Vector3 baseScale = Vector3.one;
        bool down;
        void Awake() => baseScale = transform.localScale;
        public void OnPointerDown(PointerEventData e)
        {
            var b = GetComponent<Button>();
            if (b != null && !b.interactable) return;
            down = true;
            baseScale = transform.localScale == Vector3.zero ? Vector3.one : transform.localScale;
            Tweener.Kill(transform);
            UI.TweenScale(transform, baseScale, baseScale * 0.92f, 0.08f, Ease.OutCubic);
            Haptics.Light();
        }
        public void OnPointerUp(PointerEventData e) { if (down) Release(); }
        public void OnPointerExit(PointerEventData e) { if (down) Release(); }
        void Release()
        {
            down = false;
            Tweener.Kill(transform);
            UI.TweenScale(transform, transform.localScale, baseScale, 0.25f, Ease.OutBack);
        }
    }

    public class ProgressBar : MonoBehaviour
    {
        Image fill;
        public TextMeshProUGUI label;
        float value = -1;
        public void Init(Image f, TextMeshProUGUI l) { fill = f; label = l; Set(0); }
        public void Set(float v, string text = null)
        {
            v = Mathf.Clamp01(v);
            if (Mathf.Abs(v - value) > 0.0005f)
            {
                value = v;
                fill.rectTransform.anchorMax = new Vector2(Mathf.Max(0.001f, v), 1);
                fill.enabled = v > 0.005f;
            }
            if (text != null) label.text = text;
        }
        public void SetColor(Color c) => fill.color = c;
    }

    /// <summary>Gentle idle motion for UI elements.</summary>
    public class UIAnimator : MonoBehaviour
    {
        public float bob, bobSpeed = 1.5f, pulse, pulseSpeed = 2f, spin, sway, swaySpeed = 1f;
        Vector2 basePos;
        Vector3 baseScale;
        float t;
        RectTransform rt;
        void Start()
        {
            rt = transform as RectTransform;
            basePos = rt != null ? rt.anchoredPosition : Vector2.zero;
            baseScale = transform.localScale;
            t = UnityEngine.Random.value * 10f;
        }
        void Update()
        {
            t += Time.unscaledDeltaTime;
            if (bob != 0 && rt != null) rt.anchoredPosition = basePos + new Vector2(0, Mathf.Sin(t * bobSpeed) * bob);
            if (pulse != 0) transform.localScale = baseScale * (1f + Mathf.Sin(t * pulseSpeed) * pulse);
            if (spin != 0) transform.Rotate(0, 0, spin * Time.unscaledDeltaTime);
            if (sway != 0) transform.localRotation = Quaternion.Euler(0, 0, Mathf.Sin(t * swaySpeed) * sway);
        }
        public static UIAnimator On(Component c) => c.GetComponent<UIAnimator>() ?? c.gameObject.AddComponent<UIAnimator>();
    }

    /// <summary>Keeps content inside the device safe area.</summary>
    [RequireComponent(typeof(RectTransform))]
    public class SafeArea : MonoBehaviour
    {
        Rect last;
        void Update()
        {
            var sa = Screen.safeArea;
            if (sa == last) return;
            last = sa;
            var rt = (RectTransform)transform;
            var min = sa.position;
            var max = sa.position + sa.size;
            min.x /= Screen.width; min.y /= Screen.height;
            max.x /= Screen.width; max.y /= Screen.height;
            rt.anchorMin = min;
            rt.anchorMax = max;
            rt.offsetMin = rt.offsetMax = Vector2.zero;
        }
    }
}
