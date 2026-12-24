using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace OneGodArmy
{
    /// <summary>Main menu shell: animated themed background, top bar, five swipeable pages and bottom navigation.</summary>
    public partial class MainMenu : MonoBehaviour
    {
        public static MainMenu Instance { get; private set; }
        public Canvas canvas;
        public RectTransform root, safe, pagesRoot;
        RectTransform bgRoot;
        readonly RectTransform[] pages = new RectTransform[5];
        readonly Button[] navButtons = new Button[5];
        readonly string[] navNames = { "SHOP", "ARMY", "BATTLE", "GODS", "RANK" };
        int current = 2;
        float pageWidth = UI.RefW;
        TextMeshProUGUI playerLevelText, playerNameText;
        ProgressBar playerXpBar;
        bool dirty;

        public static MainMenu Create()
        {
            var c = UI.CreateCanvas("MainMenu", 0);
            var m = c.gameObject.AddComponent<MainMenu>();
            m.canvas = c;
            m.Build();
            return m;
        }

        void Awake() => Instance = this;

        void OnEnable() => Profile.Changed += MarkDirty;
        void OnDisable() => Profile.Changed -= MarkDirty;
        void MarkDirty() => dirty = true;

        void Build()
        {
            root = (RectTransform)canvas.transform;
            bgRoot = UI.Rect(root, "background");
            bgRoot.Stretch();
            BuildBackground();

            safe = UI.Rect(root, "safe");
            safe.Stretch();
            safe.gameObject.AddComponent<SafeArea>();

            var viewport = UI.Rect(safe, "pagesViewport");
            viewport.Stretch(0, 190, 0, 210);
            viewport.gameObject.AddComponent<RectMask2D>();
            pagesRoot = UI.Rect(viewport, "pages");
            pagesRoot.Stretch();
            var swipe = viewport.gameObject.AddComponent<PageSwipe>();
            swipe.menu = this;

            for (int i = 0; i < 5; i++)
            {
                pages[i] = UI.Rect(pagesRoot, "page_" + navNames[i]);
                pages[i].Stretch();
            }
            BuildTopBar();
            BuildNav();
            Toaster.Init(root);
            ShowPage(2, true);
            if (!Profile.Data.loginClaimedToday) Invoke(nameof(OpenLogin), 0.6f);
            else if (!welcomeShown && Profile.TempleHours >= 0.5) { welcomeShown = true; Invoke(nameof(OpenWelcome), 0.6f); }
        }

        void OpenLogin() => Popups.DailyLogin(this);
        void OpenWelcome() => Popups.WelcomeBack(this);
        /// <summary>The welcome-back popup shows once per session.</summary>
        public static bool welcomeShown;
        /// <summary>After the daily login popup: the temple's offerings, if there are any worth showing.</summary>
        public void WelcomeAfterLogin() { if (!welcomeShown && Profile.TempleHours >= 0.5) { welcomeShown = true; Invoke(nameof(OpenWelcome), 0.4f); } }

        void LateUpdate()
        {
            pageWidth = pagesRoot.rect.width > 0 ? pagesRoot.rect.width : UI.RefW;
            for (int i = 0; i < 5; i++)
            {
                var p = pages[i];
                p.anchoredPosition = new Vector2((i - pageOffset) * pageWidth, 0);
                p.gameObject.SetActive(Mathf.Abs(i - pageOffset) < 1.01f);
            }
            if (dirty)
            {
                dirty = false;
                RefreshTop();
                if (refreshables.TryGetValue(current, out var r)) r?.Invoke();
            }
        }

        // pageOffset is animated for smooth transitions and follows swipes.
        public float pageOffset = 2f;
        readonly Dictionary<int, System.Action> refreshables = new Dictionary<int, System.Action>();

        public void ShowPage(int i, bool instant = false)
        {
            i = Mathf.Clamp(i, 0, 4);
            current = i;
            BuildPage(i);
            float from = pageOffset;
            if (instant) pageOffset = i;
            else Tweener.Add(this, 0.3f, 0, k => pageOffset = Mathf.LerpUnclamped(from, i, k), Ease.OutCubic, null);
            for (int n = 0; n < 5; n++)
            {
                bool sel = n == i;
                var rt = navButtons[n].GetComponent<RectTransform>();
                UI.TweenScale(rt, rt.localScale, Vector3.one * (sel ? 1.12f : 0.92f), 0.25f, Ease.OutBack);
                ((Image)navButtons[n].targetGraphic).color = sel ? Palette.Gold : Palette.PanelLight;
                navButtons[n].transform.Find("label").GetComponent<TextMeshProUGUI>().color = sel ? Palette.Ink : Color.white;
            }
            BuildBackground();
        }

        public int Current => current;

        public void Rebuild() => BuildPage(current);

        void BuildPage(int i)
        {
            var p = pages[i];
            p.Clear();
            refreshables.Remove(i);
            switch (i)
            {
                case 0: BuildShop(p); break;
                case 1: BuildArmy(p); break;
                case 2: BuildHome(p); break;
                case 3: BuildGods(p); break;
                case 4: BuildRank(p); break;
            }
            // neighbours prebuilt for swipe preview
            foreach (int n in new[] { i - 1, i + 1 })
                if (n >= 0 && n < 5 && pages[n].childCount == 0) BuildPageQuiet(n);
        }

        void BuildPageQuiet(int n)
        {
            switch (n)
            {
                case 0: BuildShop(pages[n]); break;
                case 1: BuildArmy(pages[n]); break;
                case 2: BuildHome(pages[n]); break;
                case 3: BuildGods(pages[n]); break;
                case 4: BuildRank(pages[n]); break;
            }
        }

        // ------------------------------------------------------------ background

        GodId bgGod = (GodId)(-1);

        void BuildBackground()
        {
            var g = Profile.SelectedGodDef;
            if (bgGod == g.id) return;
            bgGod = g.id;
            bgRoot.Clear();
            var grad = UI.Img(bgRoot, SpriteFactory.Gradient(g.backgroundTop, g.backgroundBottom), Color.white, "gradient");
            grad.rectTransform.Stretch(-20, -20, -20, -20);
            var rays = UI.Img(bgRoot, SpriteFactory.Shaded(SpriteFactory.Shape.Star, 0f), g.accentColor.WithAlpha(0.08f), "rays");
            rays.rectTransform.Place(new Vector2(0.5f, 0.6f), Vector2.zero, new Vector2(2600, 2600));
            UIAnimator.On(rays).spin = 4f;
            var glow = UI.Img(bgRoot, SpriteFactory.Glow, g.visual.glow.WithAlpha(0.45f), "glow");
            glow.rectTransform.Place(new Vector2(0.5f, 0.6f), Vector2.zero, new Vector2(1600, 1600));
            UIAnimator.On(glow).pulse = 0.05f;
            // floating islands silhouettes
            var rnd = new System.Random((int)g.id + 3);
            for (int i = 0; i < 6; i++)
            {
                var isl = UI.Rect(bgRoot, "island");
                float x = (float)rnd.NextDouble();
                float y = 0.3f + (float)rnd.NextDouble() * 0.55f;
                float s = 120 + (float)rnd.NextDouble() * 180;
                isl.Place(new Vector2(x, y), Vector2.zero, new Vector2(s, s));
                var rock = UI.Img(isl, SpriteFactory.Shaded(SpriteFactory.Shape.Triangle), g.backgroundBottom.Lerp(g.themeColor, 0.25f).WithAlpha(0.85f), "rock");
                rock.rectTransform.Place(new Vector2(0.5f, 0.5f), new Vector2(0, -s * 0.2f), new Vector2(s, s * 0.7f));
                rock.rectTransform.localRotation = Quaternion.Euler(0, 0, 180);
                var top = UI.Img(isl, SpriteFactory.Shaded(SpriteFactory.Shape.Circle), g.themeColor.Lerp(Color.white, 0.4f).WithAlpha(0.85f), "top");
                top.rectTransform.Place(new Vector2(0.5f, 0.5f), new Vector2(0, s * 0.12f), new Vector2(s * 1.15f, s * 0.28f));
                for (int c = 0; c < 3; c++)
                {
                    var col = UI.Img(isl, SpriteFactory.Shaded(SpriteFactory.Shape.Box, 0.03f), new Color(1f, 0.97f, 0.9f, 0.8f), "col");
                    col.rectTransform.Place(new Vector2(0.5f, 0.5f), new Vector2((c - 1) * s * 0.25f, s * 0.32f), new Vector2(s * 0.08f, s * 0.35f));
                }
                var roof = UI.Img(isl, SpriteFactory.Shaded(SpriteFactory.Shape.Triangle, 0.03f), g.accentColor.Lerp(Color.white, 0.5f).WithAlpha(0.85f), "roof");
                roof.rectTransform.Place(new Vector2(0.5f, 0.5f), new Vector2(0, s * 0.55f), new Vector2(s * 0.75f, s * 0.2f));
                var a = UIAnimator.On(isl);
                a.bob = 10 + (float)rnd.NextDouble() * 12;
                a.bobSpeed = 0.5f + (float)rnd.NextDouble() * 0.6f;
                isl.Group().alpha = 0.55f;
            }
            // floating motes
            for (int i = 0; i < 26; i++)
            {
                var m = UI.Img(bgRoot, SpriteFactory.SoftDot, g.accentColor.WithAlpha(0.5f + (float)rnd.NextDouble() * 0.4f), "mote");
                float s = 10 + (float)rnd.NextDouble() * 22;
                m.rectTransform.Place(new Vector2((float)rnd.NextDouble(), (float)rnd.NextDouble()), Vector2.zero, new Vector2(s, s));
                var a = UIAnimator.On(m);
                a.bob = 20 + (float)rnd.NextDouble() * 40;
                a.bobSpeed = 0.3f + (float)rnd.NextDouble();
                a.pulse = 0.3f;
                a.pulseSpeed = 1 + (float)rnd.NextDouble() * 2;
            }
            var vignette = UI.Img(bgRoot, SpriteFactory.RadialVignette, new Color(0, 0, 0, 0.7f), "vignette");
            vignette.rectTransform.Stretch(-100, -100, -100, -100);
        }

        // ------------------------------------------------------------ top bar

        void BuildTopBar()
        {
            var bar = UI.Rect(safe, "topBar");
            bar.HBand(1, -10, 170, 16, 16, 1f);
            var back = UI.Img(bar, SpriteFactory.UIRound(40, 2), new Color(0.04f, 0.05f, 0.12f, 0.75f), "back");
            back.rectTransform.Stretch(0, 0, 0, 0);

            var profileBtn = UI.Img(bar, SpriteFactory.Shaded(SpriteFactory.Shape.Circle), Palette.Gold, "profile", true);
            profileBtn.rectTransform.Place(new Vector2(0, 0.5f), new Vector2(85, 0), new Vector2(130, 130));
            var b = profileBtn.gameObject.AddComponent<Button>();
            b.transition = Selectable.Transition.None;
            profileBtn.gameObject.AddComponent<ButtonFx>();
            b.onClick.AddListener(() => Popups.ProfileStats(this));
            var inner = UI.Img(profileBtn.transform, SpriteFactory.Shaded(SpriteFactory.Shape.Circle), Profile.SelectedGodDef.themeColor, "inner");
            inner.rectTransform.Stretch(10, 10, 10, 10);
            playerLevelText = UI.Text(profileBtn.transform, "1", 60, Color.white, true);
            playerLevelText.rectTransform.Stretch();

            playerNameText = UI.Text(bar, Profile.Data.playerName, 38, Color.white, true, TextAlignmentOptions.Left);
            playerNameText.rectTransform.Place(new Vector2(0, 0.5f), new Vector2(165, 28), new Vector2(260, 50), new Vector2(0, 0.5f));
            playerXpBar = UI.Bar(bar, new Color(0.4f, 0.8f, 1f), 250, 34);
            playerXpBar.GetComponent<RectTransform>().Place(new Vector2(0, 0.5f), new Vector2(165, -24), new Vector2(250, 34), new Vector2(0, 0.5f));

            var gold = CurrencyCounter.Create(bar, Currency.Gold, 250, 74, () => ShowPage(0));
            gold.GetComponent<RectTransform>().Place(new Vector2(1, 0.5f), new Vector2(-400, 0), new Vector2(250, 74), new Vector2(1, 0.5f));
            var crystals = CurrencyCounter.Create(bar, Currency.Crystals, 230, 74, () => ShowPage(0));
            crystals.GetComponent<RectTransform>().Place(new Vector2(1, 0.5f), new Vector2(-140, 0), new Vector2(230, 74), new Vector2(1, 0.5f));

            var settings = UI.Button(bar, "", Palette.ButtonGray, () => Popups.Settings(this), 110, 110);
            settings.GetComponent<RectTransform>().Place(new Vector2(1, 0.5f), new Vector2(-12, 0), new Vector2(110, 110), new Vector2(1, 0.5f));
            var gear = UI.Img(settings.transform, SpriteFactory.Shaded(SpriteFactory.Shape.Star, 0.05f), Color.white, "gear");
            gear.rectTransform.Stretch(22, 22, 22, 22);
            var hole = UI.Img(gear.transform, SpriteFactory.Circle, Palette.ButtonGray, "hole");
            hole.rectTransform.Stretch(22, 22, 22, 22);
            RefreshTop();
        }

        void RefreshTop()
        {
            var d = Profile.Data;
            playerLevelText.text = d.playerLevel.ToString();
            playerNameText.text = d.playerName;
            int need = Profile.Cfg.PlayerXpForLevel(d.playerLevel);
            playerXpBar.Set((float)d.playerXp / need, $"{d.playerXp}/{need}");
        }

        // ------------------------------------------------------------ nav

        void BuildNav()
        {
            var nav = UI.Rect(safe, "nav");
            nav.HBand(0, 0, 200, 0, 0, 0f);
            var back = UI.Img(nav, SpriteFactory.UIRound(44, 2), new Color(0.05f, 0.06f, 0.15f, 0.95f), "back");
            back.rectTransform.Stretch(8, 0, 8, 6);
            var rim = UI.Img(back.transform, SpriteFactory.UIRound(44, 3), Palette.Gold.WithAlpha(0.7f), "rim");
            rim.rectTransform.Stretch();
            for (int i = 0; i < 5; i++)
            {
                int idx = i;
                bool battle = i == 2;
                float w = battle ? 230 : 190, h = battle ? 170 : 140;
                var btn = UI.Button(nav, navNames[i], Palette.PanelLight, () => ShowPage(idx), w, h, battle ? 48 : 36);
                var rt = btn.GetComponent<RectTransform>();
                rt.Place(new Vector2((i + 0.5f) / 5f, 0.5f), new Vector2(0, battle ? 18 : 0), new Vector2(w, h));
                var label = btn.transform.Find("label").GetComponent<RectTransform>();
                label.Stretch(6, h * 0.55f, 6, 10);
                var icon = UI.Rect(btn.transform, "icon");
                icon.Stretch(w * 0.3f, 14, w * 0.3f, h * 0.42f);
                NavIcon(icon, i);
                navButtons[i] = btn;
            }
        }

        void NavIcon(RectTransform icon, int i)
        {
            switch (i)
            {
                case 0: // shop: chest
                {
                    var body = UI.Img(icon, SpriteFactory.Shaded(SpriteFactory.Shape.Box), new Color(0.7f, 0.42f, 0.2f), "chest");
                    body.rectTransform.Stretch(0, 20, 0, 0);
                    var band = UI.Img(icon, SpriteFactory.Flat(SpriteFactory.Shape.Box), Palette.Gold, "band");
                    band.rectTransform.Stretch(0, 30, 0, 22);
                    break;
                }
                case 1: // army: sword
                {
                    var s = UI.Img(icon, SpriteFactory.Shaded(SpriteFactory.Shape.Diamond, 0.04f), new Color(0.85f, 0.9f, 1f), "sword");
                    s.rectTransform.Stretch(18, -6, 18, 0);
                    s.rectTransform.localRotation = Quaternion.Euler(0, 0, 35);
                    break;
                }
                case 2: // battle: lightning bolt
                {
                    var s = UI.Img(icon, SpriteFactory.Shaded(SpriteFactory.Shape.Star), Palette.Gold, "star");
                    s.rectTransform.Stretch(-6, -8, -6, -2);
                    UIAnimator.On(s).pulse = 0.08f;
                    break;
                }
                case 3: // gods: crown
                {
                    var b = UI.Img(icon, SpriteFactory.Shaded(SpriteFactory.Shape.Box, 0.05f), Palette.Gold, "crown");
                    b.rectTransform.Stretch(0, 26, 0, 0);
                    for (int k = -1; k <= 1; k++)
                    {
                        var t = UI.Img(icon, SpriteFactory.Shaded(SpriteFactory.Shape.Triangle, 0.05f), Palette.Gold, "tip");
                        t.rectTransform.Place(new Vector2(0.5f + k * 0.33f, 0.62f), Vector2.zero, new Vector2(26, 30));
                    }
                    break;
                }
                default: // rank: trophy
                {
                    var c = UI.Icon(icon, Currency.Trophies, 60);
                    c.Stretch();
                    break;
                }
            }
        }
    }

    /// <summary>Horizontal swipe between main menu pages.</summary>
    public class PageSwipe : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler
    {
        public MainMenu menu;
        float startOffset;
        bool horizontal;
        Vector2 start;

        public void OnBeginDrag(PointerEventData e)
        {
            start = e.position;
            horizontal = false;
            startOffset = menu.Current;
            Tweener.Kill(menu);
        }

        public void OnDrag(PointerEventData e)
        {
            var d = e.position - start;
            if (!horizontal && Mathf.Abs(d.x) > 30 && Mathf.Abs(d.x) > Mathf.Abs(d.y) * 1.5f) horizontal = true;
            if (!horizontal) return;
            menu.pageOffset = Mathf.Clamp(startOffset - d.x / Screen.width, -0.2f, 4.2f);
        }

        public void OnEndDrag(PointerEventData e)
        {
            if (!horizontal) return;
            var d = e.position - start;
            int target = menu.Current;
            if (d.x < -Screen.width * 0.15f) target++;
            else if (d.x > Screen.width * 0.15f) target--;
            menu.ShowPage(target);
        }
    }
}
