using System;
using System.Collections;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace OneGodArmy
{
    /// <summary>Placeholder chest drawn from shapes. Replace by assigning a sprite to the image named "override" later.</summary>
    public class ChestArt : MonoBehaviour
    {
        public RectTransform lid, body, gem;
        public Image glow;

        public static RectTransform Create(Transform parent, ChestDefinition c, float size) => Build(parent, c, size).transform as RectTransform;

        public static ChestArt Build(Transform parent, ChestDefinition c, float size)
        {
            var root = UI.Rect(parent, "chestArt");
            root.sizeDelta = new Vector2(size, size);
            var art = root.gameObject.AddComponent<ChestArt>();
            float s = size / 200f;
            Color wood = c != null ? c.color : new Color(0.55f, 0.35f, 0.2f);
            Color trim = c != null ? c.accent : Palette.Gold;

            art.glow = UI.Img(root, SpriteFactory.Glow, trim.WithAlpha(0f), "glow");
            art.glow.rectTransform.Place(new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(320 * s, 320 * s));
            var shadow = UI.Img(root, SpriteFactory.Shadow, new Color(0, 0, 0, 0.45f), "shadow");
            shadow.rectTransform.Place(new Vector2(0.5f, 0.5f), new Vector2(0, -78 * s), new Vector2(200 * s, 50 * s));

            art.body = UI.Img(root, SpriteFactory.UIRound(22, 1), wood, "body").rectTransform;
            art.body.Place(new Vector2(0.5f, 0.5f), new Vector2(0, -25 * s), new Vector2(170 * s, 105 * s));
            for (int i = -1; i <= 1; i += 2)
            {
                var band = UI.Img(art.body, SpriteFactory.UIRound(8, 1), trim, "band");
                band.rectTransform.Place(new Vector2(0.5f, 0.5f), new Vector2(i * 55 * s, 0), new Vector2(20 * s, 105 * s));
            }
            var rim = UI.Img(art.body, SpriteFactory.UIRound(8, 1), trim.Mul(0.85f), "rim");
            rim.rectTransform.Place(new Vector2(0.5f, 1f), Vector2.zero, new Vector2(176 * s, 16 * s));

            art.lid = UI.Rect(root, "lid");
            art.lid.Place(new Vector2(0.5f, 0.5f), new Vector2(0, 27 * s), new Vector2(170 * s, 60 * s), new Vector2(0.5f, 0f));
            var lidImg = UI.Img(art.lid, SpriteFactory.UIRound(30, 1), wood.Mul(1.1f), "lidBody");
            lidImg.rectTransform.Stretch();
            for (int i = -1; i <= 1; i += 2)
            {
                var band = UI.Img(art.lid, SpriteFactory.UIRound(8, 1), trim, "band");
                band.rectTransform.Place(new Vector2(0.5f, 0.5f), new Vector2(i * 55 * s, 0), new Vector2(20 * s, 60 * s));
            }
            var lockBack = UI.Img(root, SpriteFactory.UIRound(10, 1), trim, "lock");
            lockBack.rectTransform.Place(new Vector2(0.5f, 0.5f), new Vector2(0, 15 * s), new Vector2(44 * s, 50 * s));
            art.gem = UI.Img(lockBack.transform, SpriteFactory.Shaded(SpriteFactory.Shape.Diamond), Color.Lerp(trim, Color.white, 0.4f), "gem").rectTransform;
            art.gem.Place(new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(28 * s, 28 * s));
            if (c != null && c.id >= ChestId.Mythic && c.id <= ChestId.God)
            {
                var crown = UI.Img(art.lid, SpriteFactory.Shaded(SpriteFactory.Shape.Star), trim, "crown");
                crown.rectTransform.Place(new Vector2(0.5f, 1f), new Vector2(0, 8 * s), new Vector2(46 * s, 46 * s));
            }
            return art;
        }
    }

    /// <summary>Full-screen chest opening sequence: shake, burst, card flips, legendary moment, summary.</summary>
    public class ChestOpening : MonoBehaviour
    {
        ChestReward reward;
        Action onDone;
        RectTransform root, stage;
        bool tapped, skip;
        ChestArt chest;

        public static void Show(Transform canvas, ChestReward reward, Action onDone)
        {
            var root = UI.Rect(canvas, "chestOpening");
            root.Stretch();
            var co = root.gameObject.AddComponent<ChestOpening>();
            co.reward = reward; co.onDone = onDone; co.root = root;
            co.Build();
        }

        void Build()
        {
            var bg = UI.Img(root, SpriteFactory.Solid, new Color(0.02f, 0.02f, 0.07f, 0.94f), "dim", true);
            bg.rectTransform.Stretch(-60, -60, -60, -60);
            bg.gameObject.AddComponent<Button>().onClick.AddListener(() => tapped = true);
            stage = UI.Rect(root, "stage");
            stage.Stretch();
            var skipB = UI.Button(root, "SKIP", Palette.ButtonGray, () => { skip = true; tapped = true; }, 220, 100, 44);
            skipB.GetComponent<RectTransform>().Place(new Vector2(1, 1), new Vector2(-150, -120), new Vector2(220, 100));
            UI.TweenAlpha(root.Group(), 0, 1, 0.2f);
            if (Profile.Data.settings.skipChestAnimations) skip = true;
            StartCoroutine(Run());
        }

        IEnumerator Wait(float t)
        {
            float end = Time.unscaledTime + t;
            while (Time.unscaledTime < end && !skip) yield return null;
        }

        IEnumerator WaitTap(float max)
        {
            tapped = false;
            float end = Time.unscaledTime + max;
            while (!tapped && !skip && Time.unscaledTime < end) yield return null;
        }

        void Shake(float amount)
        {
            Tweener.Kill(stage);
            Tweener.Add(stage, 0.35f, 0, k =>
            {
                float a = amount * (1 - k);
                stage.anchoredPosition = new Vector2(UnityEngine.Random.Range(-a, a), UnityEngine.Random.Range(-a, a));
            }, Ease.Linear, () => stage.anchoredPosition = Vector2.zero);
            Haptics.Medium();
        }

        IEnumerator Run()
        {
            var best = reward.BestRarity;
            Color bc = Palette.Of(best);
            if (!skip)
            {
                var rays = UI.Img(stage, SpriteFactory.Glow, bc.WithAlpha(0.0f), "rays");
                rays.rectTransform.Place(new Vector2(0.5f, 0.55f), Vector2.zero, new Vector2(1400, 1400));
                chest = ChestArt.Build(stage, reward.chest, 420);
                var crt = (RectTransform)chest.transform;
                crt.Place(new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(420, 420));
                UI.TweenPos(crt, new Vector2(0, 1400), new Vector2(0, -60), 0.45f, Ease.OutBack);
                var title = UI.Text(stage, reward.chest.displayName.ToUpperInvariant(), 80, Color.white, true);
                title.rectTransform.HBand(0.78f, 0, 120);
                title.Gradient(Color.white, reward.chest.accent);
                var hint = UI.Text(stage, "TAP TO OPEN", 46, Palette.TextLight, true);
                hint.rectTransform.HBand(0.2f, 0, 80);
                UIAnimator.On(hint).pulse = 0.08f;
                Sfx.Play("chest_drop");
                yield return Wait(0.5f);
                Shake(20);
                yield return WaitTap(2.2f);
                hint.gameObject.SetActive(false);

                // charge up: three escalating shakes, glow tinted by best rarity
                int buildup = skip ? 0 : Sfx.PlayHandle("chest_buildup");
                for (int i = 0; i < 3 && !skip; i++)
                {
                    float k = (i + 1) / 3f;
                    chest.glow.color = bc.WithAlpha(0.35f + 0.3f * k);
                    rays.color = bc.WithAlpha(0.25f * k);
                    UI.TweenScale(crt, Vector3.one * (1.05f + 0.06f * i), Vector3.one, 0.25f, Ease.OutBack);
                    Shake(14 + 12 * i);
                    Sfx.Play("chest_shake");
                    yield return Wait(best >= Rarity.Mythic ? 0.45f : 0.3f);
                }

                Sfx.Stop(buildup, 0.2f);
                // burst
                if (!skip)
                {
                    // Hero & Effects pack: chest-opening sheet for the best rarity inside (replaces the lid tween when present)
                    var crt2 = (RectTransform)chest.transform;
                    var sheet = UISheet.Play(stage, UIFx.ChestKey(best), new Vector2(0.5f, 0.5f), crt2.anchoredPosition, new Vector2(560, 560), Color.white);
                    if (sheet != null) chest.gameObject.SetActive(false);
                    var lid = chest.lid;
                    var start = lid.anchoredPosition;
                    Tweener.Add(lid, 0.5f, 0, k =>
                    {
                        lid.anchoredPosition = start + new Vector2(120 * k, 520 * k - 300 * k * k);
                        lid.localRotation = Quaternion.Euler(0, 0, -100 * k);
                    }, Ease.OutCubic, null);
                    var flash = UI.Img(stage, SpriteFactory.Glow, Color.white, "flash");
                    flash.rectTransform.Place(new Vector2(0.5f, 0.5f), new Vector2(0, -40), new Vector2(300, 300));
                    UI.TweenScale(flash.transform, Vector3.one * 0.3f, Vector3.one * 6f, 0.5f, Ease.OutCubic);
                    UI.TweenAlpha(flash.Group(), 1, 0, 0.5f, 0, () => { if (flash) Destroy(flash.gameObject); });
                    for (int i = 0; i < 18; i++)
                    {
                        var sp = UI.Img(stage, SpriteFactory.Spark, Color.Lerp(bc, Color.white, 0.4f), "spark");
                        var srt = sp.rectTransform;
                        srt.Place(new Vector2(0.5f, 0.5f), new Vector2(0, -20), new Vector2(60, 60));
                        float ang = i / 18f * Mathf.PI * 2;
                        UI.TweenPos(srt, new Vector2(0, -20), new Vector2(Mathf.Cos(ang), Mathf.Sin(ang)) * UnityEngine.Random.Range(300, 600), 0.7f);
                        UI.TweenAlpha(sp.Group(), 1, 0, 0.7f, 0.1f, () => { if (sp) Destroy(sp.gameObject); });
                    }
                    Shake(40);
                    Sfx.Play("chest_open");
                    UIAnimator.On(rays).spin = 12;
                    yield return Wait(0.6f);
                }
                title.gameObject.SetActive(false);
                if (chest) chest.gameObject.SetActive(false);

                // card-by-card reveal
                foreach (var card in reward.cards)
                {
                    if (skip) break;
                    yield return Reveal(card, rays);
                }
                if (rays) rays.gameObject.SetActive(false);
            }
            Summary();
        }

        IEnumerator Reveal(CardReward card, Image rays)
        {
            stage.Clear();
            Color rc = Palette.Of(card.hero.rarity);
            bool legendary = card.hero.rarity == Rarity.Legendary;
            bool mythic = card.hero.rarity >= Rarity.Mythic;

            var glow = UI.Img(stage, SpriteFactory.Glow, rc.WithAlpha(0.7f), "glow");
            glow.rectTransform.Place(new Vector2(0.5f, 0.55f), Vector2.zero, new Vector2(1100, 1100));
            UIAnimator.On(glow).pulse = 0.05f;

            // card back
            var back = UI.Img(stage, SpriteFactory.UIRound(36, 1), Color.Lerp(Palette.PanelLight, rc, 0.5f), "back", false);
            back.rectTransform.Place(new Vector2(0.5f, 0.55f), Vector2.zero, new Vector2(500, 680));
            var sigil = UI.Img(back.transform, SpriteFactory.Shaded(SpriteFactory.Shape.Star), rc, "sigil");
            sigil.rectTransform.Place(new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(240, 240));
            UIAnimator.On(sigil).spin = 40;
            UI.TweenScale(back.transform, Vector3.one * 0.3f, Vector3.one, 0.3f, Ease.OutBack);

            if (mythic)
            {
                // dramatic build-up
                var banner = UI.Text(stage, legendary ? "SOMETHING LEGENDARY STIRS..." : "A MYTHIC POWER AWAKENS...", 56, rc, true);
                banner.rectTransform.HBand(0.85f, 0, 100, 40, 40);
                UIAnimator.On(banner).pulse = 0.06f;
                for (int i = 0; i < (legendary ? 4 : 2) && !skip; i++)
                {
                    UI.TweenScale(back.transform, Vector3.one * 1.08f, Vector3.one, 0.3f, Ease.OutBack);
                    Shake(10 + i * 8);
                    yield return Wait(0.35f);
                }
                banner.gameObject.SetActive(false);
            }
            else yield return Wait(0.25f);

            // flip
            bool half = false;
            Tweener.Add(back, 0.18f, 0, k => back.transform.localScale = new Vector3(1 - k, 1, 1), Ease.InCubic, () => half = true);
            while (!half && !skip) yield return null;
            if (skip) yield break;
            back.gameObject.SetActive(false);
            var cv = CardView.Create(stage, card.hero, 500, 680, false, true);
            cv.Rt.Place(new Vector2(0.5f, 0.55f), Vector2.zero, new Vector2(500, 680));
            Tweener.Add(cv, 0.22f, 0, k => cv.transform.localScale = new Vector3(k, 1, 1), Ease.OutBack, null);
            Sfx.Play(legendary ? "reveal_legendary" : "reveal");
            CombatAudio.PlayRarity(card.hero.rarity);

            if (mythic)
            {
                Shake(legendary ? 50 : 30);
                if (rays) { rays.color = rc.WithAlpha(0.6f); rays.transform.SetAsFirstSibling(); }
                var burst = UI.Img(stage, SpriteFactory.RingSprite, rc, "ring");
                burst.rectTransform.Place(new Vector2(0.5f, 0.55f), Vector2.zero, new Vector2(300, 300));
                burst.transform.SetSiblingIndex(1);
                UI.TweenScale(burst.transform, Vector3.one * 0.5f, Vector3.one * 5, 0.8f, Ease.OutCubic);
                UI.TweenAlpha(burst.Group(), 1, 0, 0.8f);
            }

            var rarity = UI.Text(stage, Palette.Name(card.hero.rarity), legendary ? 96 : 64, rc, true);
            rarity.rectTransform.HBand(0.86f, 0, 120, 40, 40);
            UI.PopIn(rarity.transform, 0.1f);
            var name = UI.Text(stage, card.hero.displayName.ToUpperInvariant(), 62, Color.white, true);
            name.rectTransform.HBand(0.2f, 0, 90, 40, 40);
            var count = UI.Text(stage, $"x{card.count}" + (card.isNew ? "   <color=#4ADE80>NEW HERO!</color>" : ""), 54, Palette.Gold, true);
            count.rectTransform.HBand(0.14f, 0, 80, 40, 40);
            UI.PopIn(count.transform, 0.2f);
            var hint = UI.Text(stage, "TAP TO CONTINUE", 34, Palette.TextDim, true);
            hint.rectTransform.HBand(0.07f, 0, 60);
            yield return Wait(0.3f);
            if (card.isNew && !skip) Sfx.Play("ui_hero_unlock");
            yield return WaitTap(legendary ? 6f : 3f);
        }

        void Summary()
        {
            StopAllCoroutines();
            stage.Clear();
            stage.anchoredPosition = Vector2.zero;
            foreach (Transform t in root) if (t.name == "button") t.gameObject.SetActive(false);
            var panel = UI.Panel(stage, Palette.PanelMid, "summary");
            panel.rectTransform.Place(new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1000, 1500));
            UI.PopIn(panel.transform);
            var title = UI.Text(panel.transform, "REWARDS", 80, Palette.Gold, true);
            title.rectTransform.HBand(1, -30, 110, 0, 0, 1f);
            title.Gradient(Color.white, Palette.Gold);

            var cur = UI.Rect(panel.transform, "currencies");
            cur.HBand(1, -160, 90, 60, 60, 1f);
            var hl = cur.gameObject.AddComponent<HorizontalLayoutGroup>();
            hl.childAlignment = TextAnchor.MiddleCenter; hl.spacing = 40; hl.childControlWidth = false; hl.childControlHeight = false;
            void AddCur(Currency c, int n)
            {
                if (n <= 0) return;
                var l = UI.CurrencyLabel(cur, c, n, 80, out _);
                l.sizeDelta = new Vector2(260, 80);
            }
            AddCur(Currency.Gold, reward.gold);
            AddCur(Currency.Crystals, reward.crystals);
            AddCur(Currency.DivineShards, reward.shards);
            bool gearOnly = reward.cards.Count == 0 && reward.gear.Count > 0;
            foreach (var g in reward.gear)
            {
                if (gearOnly) break;
                var tile = GearUI.Tile(cur, g, 90, null);
                tile.sizeDelta = new Vector2(90, 90);
            }

            var grid = UI.Rect(panel.transform, "grid");
            grid.Stretch(40, 270, 40, 200);
            var glg = grid.gameObject.AddComponent<GridLayoutGroup>();
            int n2 = reward.cards.Count;
            float cw = n2 <= 6 ? 270 : 210, ch = cw * 1.36f;
            glg.cellSize = new Vector2(cw, ch + 50);
            glg.spacing = new Vector2(20, 20);
            glg.childAlignment = TextAnchor.UpperCenter;
            glg.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            glg.constraintCount = n2 <= 6 ? 3 : 4;
            int i = 0;
            foreach (var card in reward.cards.OrderByDescending(c => c.hero.rarity))
            {
                var cell = UI.Rect(grid, "cell");
                var cv = CardView.Create(cell, card.hero, cw, ch, false, false);
                cv.Rt.Place(new Vector2(0.5f, 1), new Vector2(0, -ch / 2), new Vector2(cw, ch));
                UI.PopIn(cv.transform, 0.05f * i++);
                var t = UI.Text(cell, $"x{card.count}" + (card.isNew ? " NEW" : ""), 38, card.isNew ? Palette.Positive : Color.white, true);
                t.rectTransform.HBand(0, 0, 50, 0, 0, 0f);
            }
            if (gearOnly)
            {
                // an armory chest: big item tiles with name, rarity and main stat
                glg.cellSize = new Vector2(380, 420);
                glg.constraintCount = 2;
                glg.spacing = new Vector2(30, 30);
                foreach (var g in reward.gear.OrderByDescending(x => x.rarity))
                {
                    var cell = UI.Rect(grid, "item");
                    var rc = Palette.Of(g.rarity);
                    var glow = UI.Img(cell, SpriteFactory.Glow, rc.WithAlpha(0.55f), "glow");
                    glow.rectTransform.Place(new Vector2(0.5f, 1), new Vector2(0, -130), new Vector2(330, 330));
                    var tile = GearUI.Tile(cell, g, 220, null);
                    tile.Place(new Vector2(0.5f, 1), new Vector2(0, -130), new Vector2(220, 220));
                    UI.Text(cell, Gear.Name(g).ToUpperInvariant(), 32, Color.white, true).rectTransform.HBand(1, -260, 46, 0, 0, 1f);
                    UI.Text(cell, Palette.Name(g.rarity) + "  •  " + Gear.SlotName(g.slot), 26, rc.Lerp(Color.white, 0.3f), true).rectTransform.HBand(1, -306, 36, 0, 0, 1f);
                    UI.Text(cell, Gear.Line(Gear.DesignOf(g).main, Gear.MainValue(g)), 26, Palette.TextLight, false).rectTransform.HBand(1, -346, 36, 0, 0, 1f);
                    UI.PopIn(cell, 0.08f * i++);
                }
            }
            var ok = UI.Button(panel.transform, "COLLECT", Palette.ButtonGreen, Close, 520, 140, 58);
            ok.GetComponent<RectTransform>().Place(new Vector2(0.5f, 0), new Vector2(0, 110), new Vector2(520, 140));
            UIAnimator.On(ok).pulse = 0.04f;
        }

        void Close()
        {
            Sfx.Play("ui_reward");
            UI.TweenAlpha(root.Group(), 1, 0, 0.15f, 0, () =>
            {
                onDone?.Invoke();
                if (this) Destroy(gameObject);
            });
        }
    }
}
