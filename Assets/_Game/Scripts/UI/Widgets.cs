using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace OneGodArmy
{
    /// <summary>Hero card: rarity frame, animated portrait, name, mana gem, level and progress.</summary>
    public class CardView : MonoBehaviour
    {
        public HeroDefinition hero;
        public Image frame, back, dim;
        public TextMeshProUGUI nameText, costText, levelText;
        public ProgressBar cardBar;
        public PortraitView portrait;
        public Image cooldownOverlay;
        public RectTransform Rt => (RectTransform)transform;

        public static CardView Create(Transform parent, HeroDefinition h, float w, float h2, bool showProgress = false, bool showCost = true)
        {
            var root = UI.Rect(parent, "card_" + h.id);
            root.sizeDelta = new Vector2(w, h2);
            var cv = root.gameObject.AddComponent<CardView>();
            cv.hero = h;
            var rc = Palette.Of(h.rarity);

            cv.frame = UI.Img(root, SpriteFactory.UIRound(26, 1), rc, "frame", true);
            cv.frame.rectTransform.Stretch();
            cv.back = UI.Img(root, SpriteFactory.UIRound(20, 2), Color.Lerp(Palette.PanelDark, rc, 0.35f), "back");
            cv.back.rectTransform.Stretch(w * 0.05f, w * 0.05f, w * 0.05f, w * 0.05f);
            var shine = UI.Img(cv.back.transform, SpriteFactory.Glow, rc.WithAlpha(0.55f), "shine");
            shine.rectTransform.Place(new Vector2(0.5f, 0.62f), Vector2.zero, new Vector2(w * 1.1f, w * 1.1f));
            if (h.rarity == Rarity.Legendary)
            {
                var rays = UI.Img(cv.back.transform, SpriteFactory.Shaded(SpriteFactory.Shape.Star, 0f), new Color(1f, 0.9f, 0.5f, 0.25f), "rays");
                rays.rectTransform.Place(new Vector2(0.5f, 0.62f), Vector2.zero, new Vector2(w * 1.2f, w * 1.2f));
                UIAnimator.On(rays).spin = 20f;
            }

            // inner rim in a lighter rarity tone, and a soft floor shadow the hero stands on
            var innerRim = UI.Img(cv.back.transform, SpriteFactory.UIRound(20, 3), rc.Lerp(Color.white, 0.45f).WithAlpha(0.7f), "innerRim");
            innerRim.rectTransform.Stretch();
            var floor = UI.Img(cv.back.transform, SpriteFactory.Shadow, new Color(1f, 1f, 1f, 0.8f), "floor");
            floor.rectTransform.Place(new Vector2(0.5f, 0.27f), new Vector2(0, h2 * 0.02f), new Vector2(w * 0.62f, h2 * 0.08f));
            cv.portrait = PortraitView.Create(cv.back.transform, h.visual, rc.WithAlpha(0f), false, h2 * 0.55f);
            cv.portrait.GetComponent<RectTransform>().Place(new Vector2(0.5f, 0.27f), Vector2.zero, new Vector2(w * 0.9f, h2 * 0.55f), new Vector2(0.5f, 0f));

            var nameBand = UI.Img(cv.back.transform, SpriteFactory.UIRound(14, 0), new Color(0, 0, 0, 0.55f), "nameBand");
            nameBand.rectTransform.HBand(0, h2 * 0.03f, h2 * 0.2f, 4, 4, 0f);
            cv.nameText = UI.Text(nameBand.transform, h.displayName.ToUpperInvariant(), h2 * 0.085f, Color.white, true);
            cv.nameText.rectTransform.Stretch(4, 2, 4, 2);
            cv.nameText.enableAutoSizing = true;
            cv.nameText.fontSizeMin = 10;
            cv.nameText.fontSizeMax = h2 * 0.085f;
            cv.nameText.lineSpacing = -20;

            if (showCost)
            {
                var gem = UI.Img(root, SpriteFactory.Shaded(SpriteFactory.Shape.Diamond), new Color(0.75f, 0.35f, 1f), "mana");
                gem.rectTransform.Place(new Vector2(0, 1), new Vector2(w * 0.17f, -w * 0.17f), new Vector2(w * 0.36f, w * 0.42f));
                cv.costText = UI.Text(gem.transform, h.manaCost.ToString(), w * 0.24f, Color.white, true);
                cv.costText.rectTransform.Stretch();
            }

            cv.levelText = UI.Text(root, "", h2 * 0.075f, Color.white, true, TextAlignmentOptions.Right);
            cv.levelText.rectTransform.Place(new Vector2(1, 1), new Vector2(-w * 0.1f, -h2 * 0.07f), new Vector2(w * 0.6f, h2 * 0.1f), new Vector2(1f, 0.5f));

            var rarityTag = UI.Text(cv.back.transform, Palette.Name(h.rarity), h2 * 0.05f, rc.Lerp(Color.white, 0.35f), false);
            rarityTag.rectTransform.HBand(0, h2 * 0.21f, h2 * 0.07f, 0, 0, 0f);
            // the rarest cards catch the light now and then
            if (h.rarity >= Rarity.Mythic) Polish.Shine(cv.back, h.rarity == Rarity.Legendary ? 2.6f : 3.6f, 2f);

            if (showProgress)
            {
                cv.cardBar = UI.Bar(root, Palette.ButtonGreen, w * 0.86f, h2 * 0.09f);
                cv.cardBar.GetComponent<RectTransform>().Place(new Vector2(0.5f, 0), new Vector2(0, -h2 * 0.06f), new Vector2(w * 0.86f, h2 * 0.09f));
            }

            cv.cooldownOverlay = UI.Img(root, SpriteFactory.UIRound(26, 0), new Color(0, 0, 0, 0.6f), "cooldown");
            cv.cooldownOverlay.rectTransform.Stretch();
            cv.cooldownOverlay.type = Image.Type.Filled;
            cv.cooldownOverlay.fillMethod = Image.FillMethod.Vertical;
            cv.cooldownOverlay.fillOrigin = 1;
            cv.cooldownOverlay.fillAmount = 0;
            cv.cooldownOverlay.sprite = SpriteFactory.Flat(SpriteFactory.Shape.Box);

            cv.dim = UI.Img(root, SpriteFactory.UIRound(26, 0), new Color(0.05f, 0.05f, 0.1f, 0.55f), "dim");
            cv.dim.rectTransform.Stretch();
            cv.dim.gameObject.SetActive(false);
            Cosmetics.Decorate(cv, w);
            return cv;
        }

        public void ShowProgress()
        {
            var hp = Profile.Hero(hero.id);
            if (hp == null) return;
            bool locked = !hp.unlocked;
            dim.gameObject.SetActive(locked);
            if (locked)
            {
                levelText.text = "";
                cardBar?.Set(0, "LOCKED");
                return;
            }
            levelText.text = "LV " + hp.level;
            if (cardBar != null)
            {
                if (hp.level >= Profile.Cfg.maxHeroLevel) { cardBar.Set(1, "MAX"); cardBar.SetColor(Palette.Gold); }
                else
                {
                    int need = Profile.CardsNeeded(hp);
                    cardBar.Set((float)hp.cards / need, $"{hp.cards}/{need}");
                    cardBar.SetColor(hp.cards >= need ? Palette.ButtonGreen : Palette.ButtonBlue);
                }
            }
        }
    }

    /// <summary>Top bar currency counter with count-up animation.</summary>
    public class CurrencyCounter : MonoBehaviour
    {
        public Currency currency;
        TextMeshProUGUI text;
        float shown = -1;
        int lastTarget;
        float lastFly = -10f;

        public static CurrencyCounter Create(Transform parent, Currency c, float w, float h, Action onPlus = null)
        {
            var back = UI.Img(parent, SpriteFactory.UIRound(Mathf.RoundToInt(h * 0.45f), 0), new Color(0.03f, 0.04f, 0.1f, 0.75f), "counter_" + c, true);
            back.rectTransform.sizeDelta = new Vector2(w, h);
            var cc = back.gameObject.AddComponent<CurrencyCounter>();
            cc.currency = c;
            var icon = UI.Icon(back.transform, c, h * 1.05f);
            icon.Place(new Vector2(0, 0.5f), new Vector2(h * 0.25f, 0), new Vector2(h * 1.05f, h * 1.05f));
            cc.text = UI.Text(back.transform, "0", h * 0.62f, Color.white, true, TextAlignmentOptions.Center);
            cc.text.rectTransform.Stretch(h * 0.8f, 0, onPlus != null ? h * 0.8f : h * 0.2f, 0);
            cc.text.textWrappingMode = TextWrappingModes.NoWrap;
            if (onPlus != null)
            {
                var plus = UI.Button(back.transform, "+", Palette.ButtonGreen, onPlus, h * 0.8f, h * 0.8f, h * 0.6f);
                plus.GetComponent<RectTransform>().Place(new Vector2(1, 0.5f), new Vector2(-h * 0.45f, 0), new Vector2(h * 0.78f, h * 0.78f));
            }
            return cc;
        }

        void Update()
        {
            int target = Profile.Get(currency);
            if (shown < 0) { shown = target; lastTarget = target; }
            if (target > lastTarget && gameObject.activeInHierarchy && Time.unscaledTime - lastFly > 0.5f)
            {
                // rewards arriving: coins / crystals fly into this counter (display only)
                lastFly = Time.unscaledTime;
                UIFx.FlyTo((RectTransform)transform, currency, Mathf.Clamp((target - lastTarget) / 20, 4, 10));
            }
            lastTarget = target;
            if (Mathf.Abs(shown - target) > 0.5f)
            {
                shown = Mathf.Lerp(shown, target, Time.unscaledDeltaTime * 8f);
                if (Mathf.Abs(shown - target) < 1f) shown = target;
            }
            text.text = UI.Format(Mathf.RoundToInt(shown));
        }
    }

    /// <summary>Simple modal popup with dim background.</summary>
    public class Popup : MonoBehaviour
    {
        public RectTransform body;
        public Action onClose;

        public static Popup Open(Transform canvas, string title, float w, float h, Color? color = null)
        {
            var root = UI.Rect(canvas, "popup_" + title);
            root.Stretch();
            var p = root.gameObject.AddComponent<Popup>();
            var dim = UI.Img(root, SpriteFactory.Solid, new Color(0.02f, 0.02f, 0.06f, 0.8f), "dim", true);
            dim.rectTransform.Stretch(-50, -50, -50, -50);
            dim.gameObject.AddComponent<Button>().onClick.AddListener(p.Close);
            var panel = UI.Panel(root, color ?? Palette.PanelMid, "panel");
            panel.rectTransform.Place(new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(w, h));
            p.body = panel.rectTransform;
            Polish.Corners(panel.rectTransform);
            var titleBack = UI.Img(panel.transform, Polish.Ribbon, new Color(0.82f, 0.2f, 0.24f), "titleBack");
            titleBack.type = Image.Type.Sliced;
            titleBack.rectTransform.Place(new Vector2(0.5f, 1f), new Vector2(0, 14), new Vector2(Mathf.Min(w + 40, 920), 140));
            var t = UI.Text(titleBack.transform, title, 62, Palette.Gold, true);
            t.rectTransform.Stretch(120, 18, 120, 14);
            t.Gradient(new Color(1f, 0.96f, 0.75f), Palette.Gold);
            t.enableAutoSizing = true; t.fontSizeMax = 62; t.fontSizeMin = 24;
            var close = UI.Button(panel.transform, "X", Palette.ButtonRed, p.Close, 90, 90, 50);
            close.GetComponent<RectTransform>().Place(new Vector2(1, 1), new Vector2(-10, -10), new Vector2(90, 90));
            root.Group().alpha = 0;
            UI.TweenAlpha(root.Group(), 0, 1, 0.15f);
            // tall, narrow phones: shrink the panel so its edge and the close button stay on screen
            float room = ((RectTransform)root.GetComponentInParent<Canvas>().transform).rect.width;
            var fit = Vector3.one * (room > 0f ? Mathf.Min(1f, (room - 80f) / w) : 1f);
            UI.TweenScale(panel.transform, fit * 0.85f, fit, 0.3f, Ease.OutBack);
            return p;
        }

        public void Close()
        {
            onClose?.Invoke();
            onClose = null;
            UI.TweenAlpha(this.Group(), 1, 0, 0.12f, 0, () => { if (this) Destroy(gameObject); });
        }
    }

    /// <summary>Floating toast messages.</summary>
    public class Toaster : MonoBehaviour
    {
        static Toaster inst;
        RectTransform root;

        public static void Init(Transform canvas)
        {
            if (inst != null) Destroy(inst.gameObject);
            var rt = UI.Rect(canvas, "toaster");
            rt.Stretch();
            rt.SetAsLastSibling();
            inst = rt.gameObject.AddComponent<Toaster>();
            inst.root = rt;
        }

        public static void Show(string msg)
        {
            if (inst == null) { Debug.Log("[Toast] " + msg); return; }
            var back = UI.Img(inst.root, SpriteFactory.UIRound(30, 2), new Color(0.08f, 0.1f, 0.22f, 0.95f), "toast");
            back.rectTransform.Place(new Vector2(0.5f, 0.72f), Vector2.zero, new Vector2(900, 110));
            var rim = UI.Img(back.transform, SpriteFactory.UIRound(30, 3), Palette.Gold, "rim");
            rim.rectTransform.Stretch();
            var t = UI.Text(back.transform, msg, 44, Color.white, false);
            t.rectTransform.Stretch(20, 6, 20, 6);
            t.enableAutoSizing = true; t.fontSizeMin = 22; t.fontSizeMax = 44;
            inst.root.SetAsLastSibling();
            var g = back.Group();
            g.blocksRaycasts = false;
            UI.TweenScale(back.transform, Vector3.one * 0.7f, Vector3.one, 0.3f, Ease.OutBack);
            UI.TweenPos(back.rectTransform, Vector2.zero, new Vector2(0, 90), 1.8f, Ease.OutCubic);
            UI.TweenAlpha(g, 1, 0, 0.4f, 1.6f, () => { if (back) Destroy(back.gameObject); });
        }
    }
}
