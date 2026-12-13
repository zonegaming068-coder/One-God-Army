using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace OneGodArmy
{
    /// <summary>
    /// HUD parts of the Divine Progression rules: Battle Level + XP bar, Ultimate percentage and time, Army Capacity,
    /// wave modifiers and warnings. Texts are only rebuilt when their number changes (no per-frame garbage).
    /// </summary>
    public class BattleHudProgress
    {
        BattleHUD hud;
        BattleManager bm;
        RectTransform safe;

        // xp
        RectTransform badge, xpFill;
        Image xpGlow;
        TextMeshProUGUI levelText, xpText;
        float shownFill;
        int shownLevel = 1, shownXp = -1;

        // ultimate
        TextMeshProUGUI ultText, ultTime;
        int shownPct = -1, shownSec = -1, shownUltState = -1;

        // capacity
        TextMeshProUGUI capText;
        Image capFrame;
        Image[] capPips;
        int shownUsed = -1, shownMax = -1;

        // modifiers
        RectTransform chip;
        TextMeshProUGUI chipText;
        Image chipBack;
        WaveModifier shownMod;

        public void Build(BattleHUD h, BattleManager b, RectTransform safeArea, TextMeshProUGUI ultLabel)
        {
            hud = h; bm = b; safe = safeArea; ultText = ultLabel;
            BuildXp();
            BuildCapacity();
            BuildChip();
            ultText.rectTransform.Stretch(0, 34, 0, 56);
            ultText.enableAutoSizing = true; ultText.fontSizeMin = 20; ultText.fontSizeMax = 50;
            ultTime = UI.Text(ultText.transform.parent, "", 30, new Color(1f, 1f, 1f, 0.9f), true);
            ultTime.rectTransform.Stretch(0, 92, 0, 34);
            bm.LeveledUp += OnLevel;
            bm.ModifierAnnounced += Announce;
            bm.BossWarning += Warn;
            bm.NewThreat += Threat;
        }

        public void Unbind()
        {
            bm.LeveledUp -= OnLevel;
            bm.ModifierAnnounced -= Announce;
            bm.BossWarning -= Warn;
            bm.NewThreat -= Threat;
        }

        // ------------------------------------------------------------ battle level

        void BuildXp()
        {
            var band = UI.Rect(safe, "battleXp");
            band.HBand(1, -180, 48, 30, 30, 1f);
            var back = UI.Img(band, SpriteFactory.UIRound(22, 0), new Color(0.03f, 0.04f, 0.1f, 0.9f), "back");
            back.rectTransform.Stretch(34, 5, 0, 5);
            var inner = UI.Rect(back.transform, "inner");
            inner.Stretch(34, 5, 6, 5);
            var fill = UI.Img(inner, SpriteFactory.UIRound(16, 1), new Color(0.3f, 0.75f, 1f), "fill");
            xpFill = fill.rectTransform;
            xpFill.Stretch();
            xpFill.anchorMax = new Vector2(0.001f, 1);
            xpText = UI.Text(back.transform, "", 26, Color.white, true);
            xpText.rectTransform.Stretch(34, 0, 6, 0);
            var b = UI.Img(band, SpriteFactory.Shaded(SpriteFactory.Shape.Circle), Palette.Gold, "level");
            badge = b.rectTransform;
            badge.Place(new Vector2(0, 0.5f), new Vector2(38, 0), new Vector2(78, 78));
            xpGlow = UI.Img(b.transform, SpriteFactory.Glow, new Color(1f, 0.85f, 0.35f, 0f), "glow");
            xpGlow.rectTransform.Stretch(-50, -50, -50, -50);
            var core = UI.Img(b.transform, SpriteFactory.Shaded(SpriteFactory.Shape.Circle), new Color(0.14f, 0.2f, 0.45f), "core");
            core.rectTransform.Stretch(8, 8, 8, 8);
            levelText = UI.Text(b.transform, "1", 40, Color.white, true);
            levelText.rectTransform.Stretch();
        }

        void OnLevel(int level)
        {
            if (badge == null) return;
            levelText.text = level.ToString();
            UI.TweenScale(badge, Vector3.one * 1.7f, Vector3.one, 0.5f, Ease.OutBack);
            xpGlow.color = xpGlow.color.WithAlpha(1f);
        }

        // ------------------------------------------------------------ capacity

        void BuildCapacity()
        {
            capFrame = UI.Img(safe, SpriteFactory.UIRound(26, 0), new Color(0.04f, 0.06f, 0.14f, 0.92f), "capacity");
            capFrame.rectTransform.Place(new Vector2(0.5f, 0), new Vector2(0, 396), new Vector2(500, 62));
            var icon = UI.Img(capFrame.transform, SpriteFactory.Shaded(SpriteFactory.Shape.Diamond), new Color(1f, 0.78f, 0.3f), "icon");
            icon.rectTransform.Place(new Vector2(0, 0.5f), new Vector2(36, 0), new Vector2(40, 46));
            capText = UI.Text(capFrame.transform, "", 34, Color.white, true);
            capText.rectTransform.Place(new Vector2(1, 0.5f), new Vector2(-62, 0), new Vector2(112, 50));
            var row = UI.Rect(capFrame.transform, "pips");
            row.Stretch(66, 17, 122, 17);
            var hl = row.gameObject.AddComponent<HorizontalLayoutGroup>();
            hl.spacing = 4; hl.childForceExpandWidth = true; hl.childControlWidth = true; hl.childControlHeight = true;
            capPips = new Image[bm.MaxCapacity];
            for (int i = 0; i < capPips.Length; i++) capPips[i] = UI.Img(row, SpriteFactory.UIRound(8, 0), PipEmpty, "pip");
        }

        static readonly Color PipEmpty = new Color(0.2f, 0.22f, 0.36f), PipUsed = new Color(1f, 0.75f, 0.28f), PipFull = new Color(1f, 0.4f, 0.3f);

        /// <summary>Capacity points a card needs, next to its mana cost.</summary>
        public static void CapacityBadge(CardView cv, int cost)
        {
            var b = UI.Img(cv.transform, SpriteFactory.Shaded(SpriteFactory.Shape.Circle), new Color(1f, 0.7f, 0.2f), "capacityCost");
            b.rectTransform.Place(new Vector2(0, 1), new Vector2(24, -78), new Vector2(40, 40));
            var t = UI.Text(b.transform, cost.ToString(), 25, Color.white, true);
            t.rectTransform.Stretch();
        }

        // ------------------------------------------------------------ modifiers and warnings

        void BuildChip()
        {
            chipBack = UI.Img(safe, SpriteFactory.UIRound(20, 0), Color.white, "modifier");
            chip = chipBack.rectTransform;
            chip.Place(new Vector2(0.5f, 1), new Vector2(0, -130), new Vector2(376, 46));
            chipText = UI.Text(chip, "", 28, Color.white, true);
            chipText.rectTransform.Stretch(12, 2, 12, 2);
            chipText.enableAutoSizing = true; chipText.fontSizeMin = 13; chipText.fontSizeMax = 28;
            chip.gameObject.SetActive(false);
        }

        void Announce(WaveModifier m, float strength)
        {
            if (safe == null) return;
            var parts = WaveInfo.Split(m).ToList();
            var tint = WaveInfo.Tint((m & WaveModifier.Apocalypse) != 0 ? WaveModifier.Apocalypse : parts[0]);
            var p = UI.Rect(safe, "modifierAnnounce");
            float height = 190 + parts.Count * 52;
            p.Place(new Vector2(0.5f, 0.62f), Vector2.zero, new Vector2(900, height));
            var frame = UI.Img(p, SpriteFactory.UIRound(36, 1), tint, "frame");
            frame.rectTransform.Stretch();
            var inner = UI.Img(p, SpriteFactory.UIRound(30, 0), Color.Lerp(new Color(0.03f, 0.03f, 0.09f, 0.97f), tint, 0.12f).WithAlpha(0.97f), "inner");
            inner.rectTransform.Stretch(8, 8, 8, 8);
            var head = UI.Text(p, "NEXT WAVE", 30, Palette.TextLight, true);
            head.rectTransform.HBand(1, -36, 40);
            var title = UI.Text(p, WaveInfo.Title(m), 74, Color.white, true);
            title.rectTransform.HBand(1, -98, 90, 24, 24);
            title.enableAutoSizing = true; title.fontSizeMin = 30; title.fontSizeMax = 74;
            title.Gradient(Color.Lerp(tint, Color.white, 0.6f), tint);
            for (int i = 0; i < parts.Count; i++)
            {
                var line = UI.Text(p, WaveInfo.Describe(parts[i], strength), 34, parts.Count > 1 ? Color.Lerp(WaveInfo.Tint(parts[i]), Color.white, 0.45f) : Color.white, false);
                line.rectTransform.HBand(1, -172 - i * 52, 48, 24, 24);
                line.enableAutoSizing = true; line.fontSizeMin = 20; line.fontSizeMax = 34;
            }
            var g = p.Group();
            g.blocksRaycasts = false;
            UI.TweenScale(p, new Vector3(1.3f, 0.2f, 1f), Vector3.one, 0.35f, Ease.OutBack);
            UI.TweenAlpha(g, 1, 0, 0.35f, 2.7f, () => { if (p) Object.Destroy(p.gameObject); });
            Sfx.Play("boss_warning");
        }

        void Warn(string text)
        {
            if (safe == null) return;
            var p = UI.Rect(safe, "bossWarning");
            p.HBand(0.7f, 0, 170);
            var band = UI.Img(p, SpriteFactory.Solid, new Color(0.45f, 0.02f, 0.04f, 0.8f), "band");
            band.rectTransform.Stretch(-60, 10, -60, 10);
            foreach (float y in new[] { 0f, 1f })
            {
                var edge = UI.Img(p, SpriteFactory.Solid, new Color(1f, 0.35f, 0.2f), "edge");
                edge.rectTransform.HBand(y, y < 0.5f ? 10 : -10, 6, -60, -60);
            }
            var w = UI.Text(p, "WARNING", 34, new Color(1f, 0.75f, 0.3f), true);
            w.rectTransform.HBand(1, -42, 44);
            UIAnimator.On(w).pulse = 0.08f; UIAnimator.On(w).pulseSpeed = 9f;
            var t = UI.Text(p, text, 64, Color.white, true);
            t.rectTransform.HBand(0, 62, 84, 30, 30);
            t.enableAutoSizing = true; t.fontSizeMin = 26; t.fontSizeMax = 64;
            var g = p.Group();
            g.blocksRaycasts = false;
            UI.TweenScale(p, new Vector3(1f, 0.1f, 1f), Vector3.one, 0.25f, Ease.OutBack);
            UI.TweenAlpha(g, 1, 0, 0.35f, 1.7f, () => { if (p) Object.Destroy(p.gameObject); });
        }

        void Threat(EnemyTrait t)
        {
            var (title, hint, _) = WaveInfo.Trait(t);
            if (title != "") Toaster.Show($"{title}: {hint}");
        }

        // ------------------------------------------------------------ update

        public void Tick()
        {
            float dt = Time.unscaledDeltaTime;

            // xp: the bar runs to the end before it restarts on a new level
            var pr = bm.progress;
            float target = pr.Fraction;
            if (shownLevel < pr.Level)
            {
                shownFill = Mathf.MoveTowards(shownFill, 1f, dt * 3f);
                if (shownFill >= 0.999f) { shownFill = 0f; shownLevel = pr.Level; }
            }
            else shownFill = target < shownFill - 0.01f ? target : Mathf.Lerp(shownFill, target, 1f - Mathf.Exp(-dt * 9f));
            xpFill.anchorMax = new Vector2(Mathf.Max(0.001f, shownFill), 1f);
            int xp = Mathf.FloorToInt(pr.Xp);
            if (xp != shownXp) { shownXp = xp; xpText.SetText("XP {0} / {1}", (float)xp, (float)pr.Needed); }
            if (xpGlow.color.a > 0f) xpGlow.color = xpGlow.color.WithAlpha(Mathf.Max(0f, xpGlow.color.a - dt * 0.9f));

            // ultimate: percentage and seconds, ACTIVE, or READY
            int st = bm.UltimateActive ? 1 : bm.ultCharge >= 1f ? 2 : 0;
            if (st != shownUltState)
            {
                shownUltState = st; shownPct = shownSec = -1;
                ultText.text = st == 1 ? "ACTIVE" : st == 2 ? "READY" : "";
                ultText.color = st == 2 ? new Color(1f, 0.92f, 0.45f) : Color.white;
                ultTime.text = "";
                if (st == 2) UI.TweenScale(ultText.transform.parent, Vector3.one * 1.3f, Vector3.one, 0.45f, Ease.OutBack);
            }
            if (st == 0)
            {
                int pct = Mathf.FloorToInt(bm.ultCharge * 100f), sec = Mathf.CeilToInt(bm.UltSecondsLeft);
                if (pct != shownPct) { shownPct = pct; ultText.SetText("{0}%", (float)pct); }
                if (sec != shownSec) { shownSec = sec; ultTime.SetText("{0}s", (float)sec); }
                ultTime.alpha = bm.UltimateCharging ? 0.95f : 0.45f; // dimmed while charging is paused
            }

            // capacity
            int used = bm.UsedCapacity, max = bm.MaxCapacity;
            if (used != shownUsed || max != shownMax)
            {
                bool grew = used > shownUsed && shownUsed >= 0;
                shownUsed = used; shownMax = max;
                capText.SetText("{0}/{1}", (float)used, (float)max);
                bool full = used >= max;
                capText.color = full ? new Color(1f, 0.6f, 0.45f) : Color.white;
                for (int i = 0; i < capPips.Length; i++) capPips[i].color = i < used ? (full ? PipFull : PipUsed) : PipEmpty;
                if (grew) UI.TweenScale(capFrame.transform, Vector3.one * 1.08f, Vector3.one, 0.2f, Ease.OutCubic);
            }

            // active modifier
            if (bm.Modifiers != shownMod)
            {
                shownMod = bm.Modifiers;
                chip.gameObject.SetActive(shownMod != WaveModifier.None);
                if (shownMod != WaveModifier.None)
                {
                    var tint = WaveInfo.Tint((shownMod & WaveModifier.Apocalypse) != 0 ? WaveModifier.Apocalypse : WaveInfo.Split(shownMod).First());
                    chipBack.color = Color.Lerp(tint, Color.black, 0.45f).WithAlpha(0.95f);
                    chipText.text = WaveInfo.Title(shownMod);
                    UI.TweenScale(chip, Vector3.one * 0.3f, Vector3.one, 0.35f, Ease.OutBack);
                }
            }
        }
    }
}
