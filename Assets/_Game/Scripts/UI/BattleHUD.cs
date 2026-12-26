using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace OneGodArmy
{
    /// <summary>The in-battle interface: cards, mana, god abilities, waves, boss bar, blessings, pause and results.</summary>
    public class BattleHUD : MonoBehaviour
    {
        BattleManager bm;
        Canvas canvas;
        RectTransform root, safe;
        readonly List<CardView> cards = new List<CardView>();
        ProgressBar manaBar;
        TextMeshProUGUI manaText, waveText, killsText, mergeHint;
        Image[] manaPips;
        Button activeBtn, ultBtn, speedBtn;
        Image activeFill, ultFill, ultGlow, activeGlow;
        bool ultWasReady;
        TextMeshProUGUI activeCdText, ultCdText;
        RectTransform bossPanel;
        ProgressBar bossBar;
        TextMeshProUGUI bossName;
        RectTransform blessingRow;
        int blessingCountShown = -1;
        RectTransform overlay;
        readonly BattleHudProgress extra = new BattleHudProgress();

        public static BattleHUD Create(BattleManager bm)
        {
            var c = UI.CreateCanvas("BattleHUD", 10);
            var hud = c.gameObject.AddComponent<BattleHUD>();
            hud.canvas = c;
            hud.bm = bm;
            hud.Build();
            return hud;
        }

        void Build()
        {
            root = (RectTransform)canvas.transform;
            // Field input catcher (behind everything)
            var catcher = UI.Img(root, null, new Color(0, 0, 0, 0), "fieldInput", true);
            catcher.rectTransform.Stretch();
            var fi = catcher.gameObject.AddComponent<FieldInput>();
            fi.bm = bm;
            fi.hud = this;

            safe = UI.Rect(root, "safe");
            safe.Stretch();
            safe.gameObject.AddComponent<SafeArea>();

            BuildTop();
            BuildBottom();
            extra.Build(this, bm, safe, ultCdText);

            // a dark pill behind the hint keeps it readable on bright floors
            var hintBack = UI.Img(safe, SpriteFactory.UIRound(30, 0), new Color(0.05f, 0.05f, 0.12f, 0.72f), "mergeHint");
            hintBack.rectTransform.HBand(0, 676, 68, 110, 110);
            hintBack.raycastTarget = false;
            mergeHint = UI.Text(hintBack.transform, "Drag a hero onto its twin to MERGE!", 34, new Color(1f, 0.92f, 0.6f), true);
            mergeHint.rectTransform.Stretch(10, 0, 10, 0);
            mergeHint.raycastTarget = false;
            UIAnimator.On(hintBack).pulse = 0.04f;
            hintBack.gameObject.SetActive(false);

            Toaster.Init(root);
            bm.WaveStarted += _ => { };
            bm.Banner += ShowBanner;
            ComboCounter.Create(safe, bm);
            bm.MergeUnlocked += OnMergeUnlocked;
            bm.BlessingOffered += ShowBlessings;
            bm.BossSpawned += ShowBoss;
            bm.Ended += ShowResult;
            if (Ads.Available) bm.ReviveOffer = OfferRevive;
            if (VsScreen.ShouldShow(bm.setup)) VsScreen.Battle(root, bm);
        }

        void OnDestroy()
        {
            if (bm == null) return;
            extra.Unbind();
            bm.Banner -= ShowBanner;
            bm.MergeUnlocked -= OnMergeUnlocked;
            bm.BlessingOffered -= ShowBlessings;
            bm.BossSpawned -= ShowBoss;
            bm.Ended -= ShowResult;
        }

        // ------------------------------------------------------------ top

        void BuildTop()
        {
            var top = UI.Rect(safe, "top");
            top.HBand(1, -20, 150, 20, 20, 1f);

            var wavePanel = UI.Panel(top, new Color(0.08f, 0.1f, 0.22f, 0.85f), "wave");
            wavePanel.rectTransform.Place(new Vector2(0, 0.5f), new Vector2(0, 0), new Vector2(330, 120), new Vector2(0, 0.5f));
            waveText = UI.Text(wavePanel.transform, "WAVE 1", 48, Color.white, true);
            waveText.rectTransform.Stretch(10, 8, 10, 40);
            killsText = UI.Text(wavePanel.transform, "", 30, Palette.TextDim, false);
            killsText.rectTransform.Stretch(10, 70, 10, 6);

            var title = UI.Text(top, bm.setup.Title.ToUpperInvariant(), 40, Palette.Gold, true);
            title.rectTransform.Place(new Vector2(0.5f, 0.5f), new Vector2(0, 32), new Vector2(380, 56));
            title.enableAutoSizing = true; title.fontSizeMin = 20; title.fontSizeMax = 40;

            var pause = UI.Button(top, "II", Palette.ButtonBlue, ShowPause, 120, 120, 54);
            pause.GetComponent<RectTransform>().Place(new Vector2(1, 0.5f), Vector2.zero, new Vector2(120, 120), new Vector2(1, 0.5f));
            speedBtn = UI.Button(top, bm.Speed + "x", Palette.ButtonOrange, ToggleSpeed, 120, 120, 50);
            speedBtn.GetComponent<RectTransform>().Place(new Vector2(1, 0.5f), new Vector2(-140, 0), new Vector2(120, 120), new Vector2(1, 0.5f));

            // boss bar
            bossPanel = UI.Rect(safe, "boss");
            bossPanel.HBand(1, -240, 110, 60, 60, 1f);
            var bp = UI.Panel(bossPanel, new Color(0.2f, 0.04f, 0.06f, 0.9f), "bossBack");
            bp.rectTransform.Stretch();
            bossName = UI.Text(bossPanel, "", 40, new Color(1f, 0.8f, 0.6f), true);
            bossName.rectTransform.HBand(1, -8, 50, 20, 20, 1f);
            bossBar = UI.Bar(bossPanel, new Color(0.9f, 0.15f, 0.15f), 800, 40);
            bossBar.GetComponent<RectTransform>().HBand(0, 14, 40, 24, 24, 0f);
            bossPanel.gameObject.SetActive(false);

            blessingRow = UI.Rect(safe, "blessings");
            blessingRow.HBand(1, -240, 70, 30, 30, 1f);
            var hl = blessingRow.gameObject.AddComponent<HorizontalLayoutGroup>();
            hl.spacing = 8; hl.childAlignment = TextAnchor.MiddleLeft; hl.childControlWidth = false; hl.childControlHeight = false; hl.childForceExpandWidth = false;
        }

        // ------------------------------------------------------------ bottom

        void BuildBottom()
        {
            var bottom = UI.Rect(safe, "bottom");
            bottom.HBand(0, 0, 470, 0, 0, 0f);
            var back = UI.Img(bottom, SpriteFactory.Gradient(new Color(0.05f, 0.05f, 0.12f, 0.0f), new Color(0.03f, 0.03f, 0.08f, 0.96f)), Color.white, "fade");
            back.rectTransform.Stretch(-40, -120, -40, -200);
            var panel = UI.Panel(bottom, new Color(0.07f, 0.08f, 0.18f, 0.92f), "panel", true, 36);
            panel.rectTransform.Stretch(14, 120, 14, 10);

            // Cards
            int n = bm.setup.deck.Count;
            float cw = 160, ch = 222, gap = 10;
            float totalW = n * cw + (n - 1) * gap;
            for (int i = 0; i < n; i++)
            {
                var cv = CardView.Create(panel.transform, bm.setup.deck[i], cw, ch, false, true);
                cv.Rt.Place(new Vector2(0.5f, 0), new Vector2(-totalW / 2 + cw / 2 + i * (cw + gap), 22 + ch / 2), new Vector2(cw, ch));
                cv.levelText.text = "LV " + bm.HeroLevel(cv.hero);
                var slot = cv.gameObject.AddComponent<CardSlot>();
                slot.Init(this, bm, i, cv);
                cards.Add(cv);
            }

            // Mana bar
            var manaBack = UI.Img(panel.transform, SpriteFactory.UIRound(22, 0), new Color(0.02f, 0.02f, 0.06f, 0.9f), "manaBack");
            manaBack.rectTransform.HBand(1, -14, 56, 110, 30, 1f);
            manaPips = new Image[bm.Cfg.maxMana];
            var pipRoot = UI.Rect(manaBack.transform, "pips");
            pipRoot.Stretch(8, 8, 8, 8);
            var hl = pipRoot.gameObject.AddComponent<HorizontalLayoutGroup>();
            hl.spacing = 5; hl.childForceExpandWidth = true; hl.childControlWidth = true; hl.childControlHeight = true;
            for (int i = 0; i < manaPips.Length; i++)
            {
                var pipBack = UI.Img(pipRoot, SpriteFactory.UIRound(12, 0), new Color(0.2f, 0.1f, 0.3f), "pip" + i);
                var pip = UI.Img(pipBack.transform, SpriteFactory.UIRound(12, 1), new Color(0.82f, 0.4f, 1f), "fill");
                pip.rectTransform.Stretch();
                pip.type = Image.Type.Filled;
                pip.fillMethod = Image.FillMethod.Horizontal;
                pip.sprite = SpriteFactory.Flat(SpriteFactory.Shape.Box);
                manaPips[i] = pip;
            }
            var gem = UI.Img(panel.transform, SpriteFactory.Shaded(SpriteFactory.Shape.Diamond), new Color(0.75f, 0.35f, 1f), "manaGem");
            gem.rectTransform.Place(new Vector2(0, 1), new Vector2(66, -42), new Vector2(90, 104));
            var gemGlow = UI.Img(gem.transform, SpriteFactory.Glow, new Color(0.8f, 0.4f, 1f, 0.6f), "glow");
            gemGlow.rectTransform.Stretch(-40, -40, -40, -40);
            gemGlow.transform.SetAsFirstSibling();
            manaText = UI.Text(gem.transform, "5", 54, Color.white, true);
            manaText.rectTransform.Stretch();

            // God abilities
            var god = bm.godDef;
            activeBtn = AbilityButton(bottom, god.active.name, god.themeColor, BlessingIcons.Ability(god, 1), new Vector2(0, 1), new Vector2(110, 60), () => bm.CastActive(), out activeFill, out activeGlow, out activeCdText);
            ultBtn = AbilityButton(bottom, god.ultimate.name, god.accentColor, BlessingIcons.Ability(god, 2), new Vector2(1, 1), new Vector2(-110, 60), () => bm.CastUltimate(), out ultFill, out ultGlow, out ultCdText);
        }

        Button AbilityButton(Transform parent, string label, Color color, Sprite art, Vector2 anchor, Vector2 pos, System.Action onClick, out Image fill, out Image glow, out TextMeshProUGUI cdText)
        {
            var holder = UI.Rect(parent, "ability_" + label);
            holder.Place(anchor, pos, new Vector2(170, 170));
            glow = UI.Img(holder, SpriteFactory.Glow, color.WithAlpha(0.9f), "glow");
            glow.rectTransform.Stretch(-60, -60, -60, -60);
            var ring = UI.Img(holder, SpriteFactory.Shaded(SpriteFactory.Shape.Circle), Palette.Gold, "ring", true);
            ring.rectTransform.Stretch();
            var btn = ring.gameObject.AddComponent<Button>();
            btn.transition = Selectable.Transition.None;
            ring.gameObject.AddComponent<ButtonFx>();
            btn.onClick.AddListener(() => onClick());
            var inner = UI.Img(holder, SpriteFactory.Shaded(SpriteFactory.Shape.Circle), color, "inner");
            inner.rectTransform.Stretch(12, 12, 12, 12);
            Image icon;
            if (art != null)
            {
                inner.gameObject.AddComponent<Mask>().showMaskGraphic = true;
                icon = UI.Img(inner.transform, art, Color.white, "icon");
                icon.rectTransform.Stretch(-4, -4, -4, -4);
                icon.preserveAspect = true;
                var shine = UI.Img(holder, SpriteFactory.Glow, new Color(1f, 1f, 1f, 0.18f), "shine");
                shine.rectTransform.Place(new Vector2(0.38f, 0.7f), Vector2.zero, new Vector2(90, 60));
                shine.raycastTarget = false;
            }
            else
            {
                icon = UI.Img(inner.transform, SpriteFactory.Shaded(bm.godDef.id == GodId.Hades ? SpriteFactory.Shape.Crescent : bm.godDef.id == GodId.Poseidon ? SpriteFactory.Shape.Teardrop : SpriteFactory.Shape.Star, 0.05f), Color.white, "icon");
                icon.rectTransform.Stretch(30, 30, 30, 30);
            }
            fill = UI.Img(holder, SpriteFactory.Circle, new Color(0, 0, 0, 0.65f), "cooldown");
            fill.rectTransform.Stretch(12, 12, 12, 12);
            fill.type = Image.Type.Filled;
            fill.fillMethod = Image.FillMethod.Radial360;
            fill.fillOrigin = (int)Image.Origin360.Top;
            fill.fillClockwise = false;
            cdText = UI.Text(holder, "", 52, Color.white, true);
            cdText.rectTransform.Stretch();
            var lbl = UI.Text(holder, label.ToUpperInvariant(), 26, Color.white, true);
            lbl.rectTransform.Place(new Vector2(0.5f, 0), new Vector2(0, -16), new Vector2(240, 40));
            lbl.enableAutoSizing = true; lbl.fontSizeMin = 14; lbl.fontSizeMax = 26;
            return btn;
        }

        void ToggleSpeed()
        {
            bm.SetSpeed(bm.Speed == 1 ? 2 : 1);
            speedBtn.SetLabel(bm.Speed + "x");
        }

        // ------------------------------------------------------------ update

        void Update()
        {
            if (bm == null) return;
            float mana = bm.mana;
            manaText.text = Mathf.FloorToInt(mana).ToString();
            for (int i = 0; i < manaPips.Length; i++) manaPips[i].fillAmount = Mathf.Clamp01(mana - i);

            for (int i = 0; i < cards.Count; i++)
            {
                var cv = cards[i];
                var h = bm.setup.deck[i];
                bool afford = bm.mana >= h.manaCost;
                float cd = bm.cardCooldowns[i];
                cv.cooldownOverlay.fillAmount = cd > 0 ? Mathf.Clamp01(cd / Mathf.Max(0.01f, bm.cardCooldownMax[i])) : (afford ? 0 : 1f - Mathf.Clamp01(bm.mana / h.manaCost));
                cv.costText.color = afford ? Color.white : new Color(1f, 0.6f, 0.6f);
                var slot = cv.GetComponent<CardSlot>();
                float lift = bm.CanSummon(i) && !slot.dragging ? 10f : 0f;
                var p = cv.Rt.anchoredPosition;
                p.y = Mathf.Lerp(p.y, 22 + 111 + lift, Time.unscaledDeltaTime * 12f);
                cv.Rt.anchoredPosition = p;
            }

            extra.Tick();
            bool activeReady = bm.ActiveReady;
            activeFill.fillAmount = bm.activeCooldown > 0 ? bm.activeCooldown / Mathf.Max(0.01f, bm.activeCooldownMax) : 0f;
            activeCdText.text = bm.activeCooldown > 0 ? Mathf.CeilToInt(bm.activeCooldown).ToString() : "";
            activeGlow.enabled = activeReady;
            activeGlow.transform.localScale = Vector3.one * (1f + Mathf.Sin(Time.unscaledTime * 5f) * 0.08f);
            ultFill.fillAmount = 1f - bm.ultCharge;
            bool ultFull = bm.ultCharge >= 1f; // once per charge: UltimateReady also flips whenever enemies come and go
            if (ultFull && !ultWasReady) Sfx.Play("ui_ult_ready");
            ultWasReady = ultFull;
            ultGlow.enabled = bm.UltimateReady;
            ultGlow.transform.localScale = Vector3.one * (1.1f + Mathf.Sin(Time.unscaledTime * 6f) * 0.12f);

            waveText.text = bm.setup.endless ? $"WAVE {bm.wave + 1}" : $"WAVE {bm.wave + 1}/{bm.setup.waveCount}";
            killsText.text = $"Defeated {bm.kills}";

            if (bm.currentBoss != null && bm.currentBoss.Alive)
            {
                bossPanel.gameObject.SetActive(true);
                int others = bm.enemies.Count(e => e.isBoss && e.Alive) - 1;
                if (others != otherBosses || bossShown != bm.currentBoss)
                {
                    otherBosses = others; bossShown = bm.currentBoss;
                    bossName.text = bm.currentBoss.displayName.ToUpperInvariant() + (others > 0 ? $"  +{others}" : "");
                }
                bossBar.Set(bm.currentBoss.HpFraction, $"{UI.Format(Mathf.CeilToInt(bm.currentBoss.hp))}");
            }
            else bossPanel.gameObject.SetActive(false);
            blessingRow.anchoredPosition = new Vector2(blessingRow.anchoredPosition.x, bossPanel.gameObject.activeSelf ? -360 : -240);

            bool canMerge = bm.state == BattleManager.State.Fighting && bm.MergeablePairs().Any();
            mergeHint.transform.parent.gameObject.SetActive(canMerge && Profile.Data.stats.merges < 5);

            if (bm.blessings.Count != blessingCountShown) RefreshBlessingRow();
        }

        Unit bossShown;
        int otherBosses;

        void RefreshBlessingRow()
        {
            blessingCountShown = bm.blessings.Count;
            blessingRow.Clear();
            foreach (var kv in bm.blessings.All)
            {
                var b = kv.Key;
                var chip = UI.Img(blessingRow, SpriteFactory.Shaded(SpriteFactory.Shape.Circle), Palette.Of(b.rarity), "chip");
                float cs = bm.blessings.All.Count() > 14 ? 46 : 60;
                chip.rectTransform.sizeDelta = new Vector2(cs, cs);
                var g = UI.Img(chip.transform, BlessingIcons.For(b), Color.white, "glyph");
                g.rectTransform.Place(new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(cs * 0.8f, cs * 0.8f));
                bool full = kv.Value >= b.maxStacks;
                var badge = UI.Img(chip.transform, SpriteFactory.UIRound(16, 0), Palette.PanelDark, "rank");
                badge.rectTransform.Place(new Vector2(0.78f, 0.12f), Vector2.zero, new Vector2(full ? 48 : 30, 28));
                var n = UI.Text(badge.transform, full ? "MAX" : kv.Value.ToString(), full ? 20 : 26, Palette.Gold, true);
                n.rectTransform.Stretch(0, 0, 0, 0);
            }
        }

        // ------------------------------------------------------------ banners & overlays

        public void ShowBanner(string text, Color color)
        {
            var b = UI.Rect(safe, "banner");
            b.HBand(0.62f, 0, 200);
            var back = UI.Img(b, SpriteFactory.Gradient(new Color(0, 0, 0, 0), new Color(0, 0, 0, 0)), Color.white, "back");
            var band = UI.Img(b, SpriteFactory.UIRound(40, 0), new Color(0.02f, 0.02f, 0.08f, 0.65f), "band");
            band.rectTransform.Stretch(60, 30, 60, 30);
            // Hero & Effects pack banner animation behind the text (wave announcements and the boss arrival).
            bool waveBanner = text.StartsWith("WAVE") || text == "FINAL WAVE" || text == "TITAN HUNT";
            bool bossBanner = bm.currentBoss != null && text == bm.currentBoss.displayName.ToUpperInvariant();
            if ((waveBanner || bossBanner) && UIFx.Behind(b, bossBanner ? "boss_banner" : "wave_banner", new Vector2(1000, 230), false, true, 1f, false) != null)
                band.color = band.color.WithAlpha(0f);
            var t = UI.Text(b, text, 96, Color.white, true);
            t.rectTransform.Stretch(40, 0, 40, 0);
            t.Gradient(Color.Lerp(color, Color.white, 0.6f), color);
            t.enableAutoSizing = true; t.fontSizeMin = 40; t.fontSizeMax = 96;
            t.textWrappingMode = TextWrappingModes.NoWrap;
            var g = b.Group();
            g.blocksRaycasts = false;
            UI.TweenScale(b, new Vector3(1.6f, 0.2f, 1), Vector3.one, 0.35f, Ease.OutBack);
            UI.TweenAlpha(g, 1, 0, 0.35f, 1.3f, () => { if (b) Destroy(b.gameObject); });
        }

        void ShowBoss(Unit boss)
        {
            bossName.text = boss.displayName.ToUpperInvariant();
            bossPanel.gameObject.SetActive(true);
            UI.TweenScale(bossPanel, Vector3.one * 0.5f, Vector3.one, 0.4f, Ease.OutBack);
        }

        RectTransform Overlay(string name, float dim = 0.75f)
        {
            if (overlay != null) Destroy(overlay.gameObject);
            overlay = UI.Rect(root, name);
            overlay.Stretch();
            var d = UI.Img(overlay, SpriteFactory.Solid, new Color(0.02f, 0.02f, 0.06f, dim), "dim", true);
            d.rectTransform.Stretch(-50, -50, -50, -50);
            var inner = UI.Rect(overlay, "safe");
            inner.Stretch();
            inner.gameObject.AddComponent<SafeArea>();
            overlay.Group().alpha = 0;
            UI.TweenAlpha(overlay.Group(), 0, 1, 0.2f);
            return inner;
        }

        void CloseOverlay()
        {
            if (overlay == null) return;
            var o = overlay;
            overlay = null;
            UI.TweenAlpha(o.Group(), 1, 0, 0.15f, 0, () => { if (o) Destroy(o.gameObject); });
        }

        void ShowBlessings(List<BlessingDefinition> offers)
        {
            var o = Overlay("blessings");
            Sfx.Play("ui_blessing_reveal");
            var title = UI.Text(o, "CHOOSE A DIVINE BLESSING", 76, Palette.Gold, true);
            title.rectTransform.HBand(0.82f, 0, 120, 40, 40);
            title.Gradient(new Color(1f, 0.97f, 0.8f), Palette.Gold);
            UI.PopIn(title.transform);
            var sub = UI.Text(o, $"Battle Level {bm.progress.Level - bm.progress.Pending} reached" + (bm.progress.Pending > 0 ? $"  ({bm.progress.Pending} more)" : ""), 44, Color.white, false);
            sub.rectTransform.HBand(0.82f, -90, 60);

            float w = 320, h = 600, gap = 22;
            float total = offers.Count * w + (offers.Count - 1) * gap;
            for (int i = 0; i < offers.Count; i++)
            {
                var b = offers[i];
                var rc = Palette.Of(b.rarity);
                // pennant card: rarity border, light body, rarity cap on top, painted icon of what the blessing gives
                var card = UI.Img(o, BlessingIcons.Pennant, rc.Lerp(Color.black, 0.15f), "blessing", true);
                card.rectTransform.Place(new Vector2(0.5f, 0.5f), new Vector2(-total / 2 + w / 2 + i * (w + gap), -10), new Vector2(w, h));
                var inner = UI.Img(card.transform, BlessingIcons.Pennant, Color.Lerp(new Color(0.97f, 0.97f, 1f), rc, 0.16f), "inner");
                inner.rectTransform.Place(new Vector2(0.5f, 0.5f), new Vector2(0, 3), new Vector2(w - 22, h - 26));
                var cap = UI.Img(card.transform, SpriteFactory.UIRound(16, 1), rc, "cap");
                cap.rectTransform.Place(new Vector2(0.5f, 1f), new Vector2(0, -4), new Vector2(w + 14, 58));
                int stacks = bm.blessings.Stacks(b);
                var st = UI.Text(cap.transform, stacks + 1 >= b.maxStacks ? "RANK MAX" : $"RANK {stacks + 1}/{b.maxStacks}", 28, Color.white, true);
                st.rectTransform.Stretch(8, 4, 8, 4);

                var tile = UI.Img(inner.transform, SpriteFactory.UIRound(26, 2), Color.Lerp(new Color(0.86f, 0.9f, 0.96f), rc, 0.28f), "tile");
                tile.rectTransform.Place(new Vector2(0.5f, 1f), new Vector2(0, -150), new Vector2(230, 200));
                var glow = UI.Img(tile.transform, SpriteFactory.Glow, Color.white.WithAlpha(0.55f), "glow");
                glow.rectTransform.Place(new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(240, 240));
                var icon = UI.Img(tile.transform, BlessingIcons.For(b), Color.white, "icon");
                icon.rectTransform.Place(new Vector2(0.5f, 0.5f), new Vector2(0, 2), new Vector2(178, 178));
                UIAnimator.On(icon).pulse = 0.04f;

                var name = UI.Text(inner.transform, b.displayName, 40, new Color(1f, 0.62f, 0.12f), true);
                name.rectTransform.HBand(1f, -298, 64, 12, 12);
                name.enableAutoSizing = true; name.fontSizeMin = 22; name.fontSizeMax = 40;
                name.Gradient(new Color(1f, 0.82f, 0.25f), new Color(1f, 0.5f, 0.08f));
                var desc = UI.Text(inner.transform, b.RichDescriptionAt(stacks + 1, "16A34A"), 30, new Color(0.2f, 0.17f, 0.32f), false);
                desc.rectTransform.HBand(1f, -400, 130, 18, 18);
                desc.enableAutoSizing = true; desc.fontSizeMin = 17; desc.fontSizeMax = 30;
                // an upgrade shows NOW/NEXT where the rarity tag sits (the rank badge already says it is an upgrade),
                // so the two lines never overlap on short phone screens
                var tag = stacks > 0
                    ? UI.Text(inner.transform, $"NOW {b.value * stacks:0.##}  \u2192  NEXT {b.value * (stacks + 1):0.##}", 24, new Color(0.09f, 0.55f, 0.25f), true)
                    : UI.Text(inner.transform, Palette.Name(b.rarity) + (b.hasGodRestriction ? "  \u2022  " + b.exclusiveGod.ToString().ToUpper() : ""), 24, rc.Lerp(Color.black, 0.35f), true);
                tag.rectTransform.HBand(0f, 92, 34);
                tag.enableAutoSizing = true; tag.fontSizeMin = 16; tag.fontSizeMax = 24;
                var btn = card.gameObject.AddComponent<Button>();
                btn.transition = Selectable.Transition.None;
                card.gameObject.AddComponent<ButtonFx>();
                var chosen = b;
                btn.onClick.AddListener(() =>
                {
                    Sfx.Play("ui_blessing_select");
                    CloseOverlay();
                    bm.ChooseBlessing(chosen);
                });
                card.transform.localScale = Vector3.zero;
                UI.TweenScale(card.transform, Vector3.zero, Vector3.one, 0.4f, Ease.OutBack, 0.15f + i * 0.12f);
                if (i == offers.Count - 1 && Ads.Available && !bm.adRerollUsed)
                {
                    var re = UI.Button(o, "AD: NEW CHOICES", Palette.ButtonOrange, () => Ads.Rewarded(ok =>
                    {
                        if (ok) bm.RerollBlessings();
                        else Toaster.Show("No ad right now.");
                    }), 520, 110, 40);
                    re.GetComponent<RectTransform>().Place(new Vector2(0.5f, 0.5f), new Vector2(0, -h / 2 - 90), new Vector2(520, 110));
                }
                // reveal flourish from the Hero & Effects pack, drawn over the card as it pops in
                var reveal = UIFx.Behind(card.rectTransform, "blessing_reveal", new Vector2(w * 1.25f, w * 1.25f), false, false, 0.75f);
                if (reveal != null) { reveal.transform.SetAsLastSibling(); ((RectTransform)reveal.transform).anchoredPosition = new Vector2(0, h * 0.22f); }
            }
        }

        void ShowPause()
        {
            if (bm.state == BattleManager.State.Victory || bm.state == BattleManager.State.Defeat) return;
            bm.SetPaused(true);
            var o = Overlay("pause");
            var panel = UI.Panel(o, Palette.PanelMid, "panel");
            panel.rectTransform.Place(new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(760, 900));
            var t = UI.Text(panel.transform, "PAUSED", 90, Palette.Gold, true);
            t.rectTransform.HBand(1, -90, 120);
            var resume = UI.Button(panel.transform, "RESUME", Palette.ButtonGreen, () => { CloseOverlay(); bm.SetPaused(false); }, 520, 140, 64);
            resume.GetComponent<RectTransform>().Place(new Vector2(0.5f, 1), new Vector2(0, -280), new Vector2(520, 140));
            var dmg = UI.Button(panel.transform, "DAMAGE NUMBERS: " + (Fx.DamageNumbers ? "ON" : "OFF"), Palette.ButtonBlue, null, 520, 110, 40);
            dmg.GetComponent<RectTransform>().Place(new Vector2(0.5f, 1), new Vector2(0, -430), new Vector2(520, 110));
            dmg.onClick.AddListener(() =>
            {
                Fx.DamageNumbers = !Fx.DamageNumbers;
                Profile.Data.settings.showDamageNumbers = Fx.DamageNumbers;
                dmg.SetLabel("DAMAGE NUMBERS: " + (Fx.DamageNumbers ? "ON" : "OFF"));
            });
            var fx = UI.Button(panel.transform, "EFFECTS: " + (Fx.HighQuality ? "HIGH" : "LOW"), Palette.ButtonBlue, null, 520, 110, 40);
            fx.GetComponent<RectTransform>().Place(new Vector2(0.5f, 1), new Vector2(0, -560), new Vector2(520, 110));
            fx.onClick.AddListener(() =>
            {
                Fx.HighQuality = !Fx.HighQuality;
                Profile.Data.settings.highQualityFx = Fx.HighQuality;
                fx.SetLabel("EFFECTS: " + (Fx.HighQuality ? "HIGH" : "LOW"));
            });
            var quit = UI.Button(panel.transform, "SURRENDER", Palette.ButtonRed, () => { CloseOverlay(); bm.Forfeit(); }, 520, 120, 52);
            quit.GetComponent<RectTransform>().Place(new Vector2(0.5f, 1), new Vector2(0, -730), new Vector2(520, 120));
            UI.PopIn(panel.transform);
        }

        // ------------------------------------------------------------ results

        void OnMergeUnlocked(Unit u, MergePowers.Power p)
        {
            if (!p.Valid || u == null || u.hero == null) return;
            Toaster.Show($"{u.hero.displayName} ({u.stars} stars) learned {p.name}: {p.description}");
        }

        /// <summary>After a victory: watch an ad to get the gold, crystals, shards and essence a second time.</summary>
        void DoubleRewards(Transform o, BattleResult r)
        {
            if (r.gold <= 0 && r.crystals <= 0 && r.shards <= 0 && r.essence <= 0) return;
            Button b = null;
            b = UI.Button(o, "WATCH AD: x2 REWARDS", Palette.ButtonOrange, () =>
            {
                b.interactable = false;
                Ads.Rewarded(ok =>
                {
                    if (b == null) return;
                    if (!ok) { b.interactable = true; Toaster.Show("No ad right now. Try again later."); return; }
                    Profile.Add(Currency.Gold, r.gold);
                    Profile.Add(Currency.Crystals, r.crystals);
                    Profile.Add(Currency.DivineShards, r.shards);
                    Profile.Add(Currency.Essence, r.essence);
                    Profile.Save();
                    b.GetComponentInChildren<TMPro.TextMeshProUGUI>().text = "REWARDS DOUBLED!";
                    Fx.Shake(0.08f);
                    Toaster.Show("Rewards doubled!");
                });
            }, 620, 88, 38);
            b.GetComponent<RectTransform>().Place(new Vector2(0.5f, 0.183f), Vector2.zero, new Vector2(620, 88));
            UIAnimator.On(b).pulse = 0.04f;
            b.transform.localScale = Vector3.zero;
            UI.TweenScale(b.transform, Vector3.zero, Vector3.one, 0.35f, Ease.OutBack, 1.6f);
        }

        /// <summary>The god fell: offer one revive for an ad, with a few seconds to decide.</summary>
        void OfferRevive(System.Action<bool> answer)
        {
            var o = Overlay("revive", 0.7f);
            bool done = false;
            void Answer(bool ok) { if (done) return; done = true; if (o != null) Destroy(o.gameObject); answer(ok); }
            var title = UI.Text(o, "YOUR GOD HAS FALLEN", 80, Color.white, true);
            title.rectTransform.HBand(0.66f, 0, 120);
            var sub = UI.Text(o, "Watch an ad to rise again with full health (once per battle)", 38, Palette.TextLight, false);
            sub.rectTransform.HBand(0.58f, 0, 110, 80, 80);
            var yes = UI.Button(o, "WATCH AD: REVIVE", Palette.ButtonGreen, () => Ads.Rewarded(ok =>
            {
                if (!ok) Toaster.Show("No ad right now.");
                Answer(ok);
            }), 720, 150, 52);
            yes.GetComponent<RectTransform>().Place(new Vector2(0.5f, 0.45f), Vector2.zero, new Vector2(720, 150));
            UIAnimator.On(yes).pulse = 0.05f;
            var no = UI.Button(o, "NO THANKS", Palette.ButtonGray, () => Answer(false), 440, 110, 40);
            no.GetComponent<RectTransform>().Place(new Vector2(0.5f, 0.34f), Vector2.zero, new Vector2(440, 110));
            var timer = UI.Text(o, "", 44, Palette.Gold, true);
            timer.rectTransform.HBand(0.26f, 0, 70);
            StartCoroutine(Countdown());
            System.Collections.IEnumerator Countdown()
            {
                for (int s = 8; s > 0; s--)
                {
                    if (done || Ads.Busy) { if (done) yield break; while (Ads.Busy) yield return null; continue; }
                    if (timer != null) timer.text = s.ToString();
                    yield return new WaitForSecondsRealtime(1f);
                }
                while (Ads.Busy) yield return null;
                Answer(false);
            }
        }

        /// <summary>After a defeat: how close the next goals are, so one more battle feels worth it.</summary>
        void OneMoreTry(Transform o, BattleResult r)
        {
            var lines = new List<string>();
            if (bm.setup.mode == GameMode.EndlessSurvival)
            {
                int gap = r.previousBest - r.wavesCleared;
                if (r.wavesCleared > r.previousBest) lines.Add($"<color=#FFD54A>NEW RECORD: WAVE {r.wavesCleared}!</color>");
                else if (r.previousBest == 0) lines.Add("Clear a wave to set your first <color=#FFD54A>record</color>");
                else if (gap == 0) lines.Add($"You matched your record of <color=#FFD54A>{r.previousBest}</color> waves");
                else lines.Add($"Only <color=#FFD54A>{gap} wave{(gap == 1 ? "" : "s")}</color> to your record ({r.previousBest})");
            }
            else if (bm.setup.mode == GameMode.Campaign || bm.setup.mode == GameMode.TowerOfGods || bm.setup.mode == GameMode.DailyChallenge)
            {
                int total = Mathf.Max(1, bm.setup.waveCount);
                lines.Add(bm.wave >= total - 1 ? "You reached the <color=#FFD54A>final wave</color>!" : $"You reached wave <color=#FFD54A>{bm.wave + 1}/{total}</color>");
            }
            var gp = Profile.God(bm.setup.god);
            int need = GameDatabase.Instance.config.GodXpForLevel(gp.level) - gp.xp;
            lines.Add(need <= 0 ? $"<color=#7CFFB2>God level {gp.level + 1} is ready: level up!</color>" : $"<color=#8FD8FF>{UI.Format(need)} XP</color> to god level {gp.level + 1}");
            var strip = UI.Panel(o, new Color(0.14f, 0.1f, 0.26f, 0.95f), "oneMoreTry");
            strip.rectTransform.Place(new Vector2(0.5f, 0.183f), Vector2.zero, new Vector2(900, 150));
            var t = UI.Text(strip.transform, string.Join("\n", lines), 40, Color.white, true);
            t.rectTransform.Stretch(24, 12, 24, 12);
            t.enableAutoSizing = true; t.fontSizeMin = 20; t.fontSizeMax = 40;
            strip.transform.localScale = Vector3.zero;
            UI.TweenScale(strip.transform, Vector3.zero, Vector3.one, 0.35f, Ease.OutBack, 1.4f);
        }

        /// <summary>Result screen extras: the chest meter filling up, then a Share button with a picture of the screen.</summary>
        /// <summary>A reward tile: dark glass with a thin gold rim and a light top edge.</summary>
        static Image RewardCell(RectTransform grid)
        {
            var cell = UI.Img(grid, SpriteFactory.UIRound(20, 0), new Color(0.1f, 0.12f, 0.28f, 0.85f), "cell");
            var shine = UI.Img(cell.transform, SpriteFactory.UIRound(16, 0), new Color(1f, 1f, 1f, 0.05f), "shine");
            shine.rectTransform.Stretch(6, 5, 6, 74);
            var rim = UI.Img(cell.transform, SpriteFactory.UIRound(20, 3), Palette.Gold.WithAlpha(0.35f), "rim");
            rim.rectTransform.Stretch();
            return cell;
        }

        System.Collections.IEnumerator ShareAndMeter(Transform o, BattleResult r)
        {
            Transform panel = null;
            for (float t = 0; t < 6f && o != null && (panel = o.Find("rewards")) == null; t += Time.unscaledDeltaTime) yield return null;
            if (panel != null)
            {
                var bar = UI.Bar(panel, new Color(1f, 0.72f, 0.2f), 640, 46, "chestMeter");
                bar.GetComponent<RectTransform>().Place(new Vector2(0.5f, 0f), new Vector2(40, 56), new Vector2(640, 46));
                var chest = UI.Img(panel, BlessingIcons.Ui(BlessingIcons.UiIcon.Chest), Color.white, "chestIcon");
                chest.rectTransform.Place(new Vector2(0.5f, 0f), new Vector2(-325, 58), new Vector2(96, 96));
                UIAnimator.On(chest).bob = 4f;
                float full = BattleRewards.ChestMeterFull;
                float from = r.meterBefore / full, to = (r.meterChest ? full : r.meterAfter) / full;
                bar.Set(from, $"FREE CHEST  {r.meterBefore}/{BattleRewards.ChestMeterFull}");
                yield return new WaitForSecondsRealtime(1.1f);
                for (float t = 0; t < 1f; t += Time.unscaledDeltaTime / 0.9f)
                {
                    float v = Mathf.Lerp(from, to, 1f - (1f - t) * (1f - t));
                    bar.Set(v, $"FREE CHEST  {Mathf.RoundToInt(v * full)}/{BattleRewards.ChestMeterFull}");
                    yield return null;
                }
                if (r.meterChest)
                {
                    bar.Set(1f, "FREE CHEST EARNED!");
                    UI.TweenScale(chest.transform, Vector3.one * 1.6f, Vector3.one, 0.5f, Ease.OutBack);
                    UIAnimator.On(chest).pulse = 0.08f;
                    Fx.Shake(0.05f);
                    yield return new WaitForSecondsRealtime(1.1f);
                    bar.Set(r.meterAfter / full, $"FREE CHEST EARNED!  next {r.meterAfter}/{BattleRewards.ChestMeterFull}");
                }
                else bar.Set(to, $"Only {BattleRewards.ChestMeterFull - r.meterAfter} more to a FREE CHEST!");
                if (r.passAfter > r.passBefore)
                {
                    var pass = UI.Text(panel, string.Format(Loc.T("OLYMPUS PASS +{0}  •  tier {1}/{2}"), r.passAfter - r.passBefore, r.passAfter / SeasonPass.PointsPerTier, SeasonPass.Tiers), 26, new Color(0.8f, 0.65f, 1f), true);
                    pass.rectTransform.Place(new Vector2(0.5f, 0f), new Vector2(40, 14), new Vector2(640, 34));
                    UI.PopIn(pass.transform, 0f);
                }
            }

            yield return new WaitForSecondsRealtime(0.8f);
            byte[] jpg = null;
            yield return ShareCard.Capture(b => jpg = b);
            if (jpg == null || o == null) yield break;
            var share = UI.Button(o, "SHARE", Palette.ButtonBlue, null, 250, 110, 46);
            share.GetComponent<RectTransform>().Place(new Vector2(1f, 0.64f), new Vector2(-150, 0), new Vector2(250, 110));
            var card = share.gameObject.AddComponent<ShareCard>();
            card.jpg = jpg;
            string god = bm.godDef.displayName;
            card.text = bm.setup.mode == GameMode.EndlessSurvival
                ? $"I reached wave {r.wavesCleared} with {god} in One God Army! Can you beat it?"
                : r.victory ? $"{god} won {bm.setup.Title} in One God Army!" : $"{god} fell in {bm.setup.Title}. One more try in One God Army!";
            UI.PopIn(share.transform);
            UIAnimator.On(share.transform).pulse = 0.04f;
        }

        void ShowResult(BattleResult r)
        {
            StartCoroutine(ResultRoutine(r));
        }

        System.Collections.IEnumerator ResultRoutine(BattleResult r)
        {
            yield return new WaitForSecondsRealtime(r.victory ? 1.2f : 1.4f);
            var o = Overlay("result", 0.82f);
            StartCoroutine(ShareAndMeter(o, r));
            var color = r.victory ? Palette.Gold : new Color(0.75f, 0.75f, 0.85f);

            var rays = UI.Sunburst(o, (r.victory ? Palette.Gold : Palette.ButtonGray).WithAlpha(r.victory ? 0.1f : 0.05f), 1500, 14);
            rays.Place(new Vector2(0.5f, 0.71f), Vector2.zero, new Vector2(1500, 1500));
            UIAnimator.On(rays).spin = 10f;
            var halo = UI.Img(o, SpriteFactory.Glow, color.WithAlpha(r.victory ? 0.45f : 0.2f), "halo");
            halo.rectTransform.Place(new Vector2(0.5f, 0.68f), Vector2.zero, new Vector2(900, 900));
            var title = UI.Text(o, r.victory ? "VICTORY!" : (bm.setup.mode == GameMode.EndlessSurvival ? "FALLEN" : "DEFEAT"), 150, Color.white, true);
            title.rectTransform.HBand(0.8f, 0, 200);
            title.Gradient(Color.Lerp(color, Color.white, 0.6f), color);
            var bannerSlot = UI.Rect(o, "resultBanner");
            bannerSlot.HBand(0.8f, 0, 200);
            bannerSlot.SetSiblingIndex(title.transform.GetSiblingIndex());
            UIFx.Behind(bannerSlot, r.victory ? "victory_banner" : "defeat_banner", new Vector2(1080, 330), false, true, 1f, false);
            UI.TweenScale(title.transform, Vector3.one * 2.2f, Vector3.one, 0.5f, Ease.OutBack);

            var god = PortraitView.Create(o, bm.godDef.visual, bm.godDef.visual.glow, true, 380);
            god.GetComponent<RectTransform>().Place(new Vector2(0.5f, 0.64f), new Vector2(0, -60), new Vector2(380, 380));

            // stars
            if (r.stars > 0 || r.victory)
            {
                for (int i = 0; i < 3; i++)
                {
                    bool got = i < r.stars;
                    var s = UI.Img(o, BlessingIcons.Ui(BlessingIcons.UiIcon.Star), got ? Color.white : new Color(0.3f, 0.3f, 0.42f), "star" + i);
                    float x = (i - 1) * 170;
                    s.rectTransform.Place(new Vector2(0.5f, 0.71f), new Vector2(x, i == 1 ? 30 : 0), new Vector2(i == 1 ? 170 : 140, i == 1 ? 170 : 140));
                    s.transform.localScale = Vector3.zero;
                    float at = 0.4f + i * 0.3f;
                    if (!got) { UI.TweenScale(s.transform, Vector3.zero, Vector3.one, 0.4f, Ease.OutBack, at); continue; }
                    // earned stars slam down from big, then a gold burst rings out where they land
                    var burst = UI.Img(o, SpriteFactory.Glow, new Color(1f, 0.85f, 0.3f, 0f), "starBurst" + i);
                    burst.rectTransform.Place(s.rectTransform.anchorMin, s.rectTransform.anchoredPosition, s.rectTransform.sizeDelta * 2.4f);
                    burst.transform.SetSiblingIndex(s.transform.GetSiblingIndex());
                    var st = s.transform;
                    Tweener.Add(st, 0.22f, at, k => { if (st) st.localScale = Vector3.one * Mathf.Lerp(3f, 1f, k); }, Ease.InCubic, () =>
                    {
                        if (st) UI.TweenScale(st, Vector3.one * 0.85f, Vector3.one, 0.25f, Ease.OutBack);
                        Fx.Shake(0.12f, 0.18f);
                        Haptics.Light();
                        if (burst) Tweener.Add(burst, 0.5f, 0f, k =>
                        {
                            if (!burst) return;
                            burst.color = new Color(1f, 0.85f, 0.3f, 0.9f * (1f - k));
                            burst.transform.localScale = Vector3.one * Mathf.Lerp(0.4f, 1.3f, k);
                        }, Ease.OutCubic, () => { if (burst) Object.Destroy(burst.gameObject); });
                    });
                }
            }

            var panel = UI.Panel(o, new Color(0.07f, 0.09f, 0.2f, 0.95f), "rewards");
            panel.rectTransform.Place(new Vector2(0.5f, 0.38f), Vector2.zero, new Vector2(900, 560));
            var head = UI.Text(panel.transform, r.victory ? "REWARDS" : "CONSOLATION REWARDS", 50, Palette.Gold, true);
            head.rectTransform.HBand(1, -55, 70);
            var grid = UI.Rect(panel.transform, "grid");
            grid.Stretch(30, 110, 30, 100);
            var gl = grid.gameObject.AddComponent<GridLayoutGroup>();
            gl.cellSize = new Vector2(260, 120);
            gl.spacing = new Vector2(16, 16);
            gl.childAlignment = TextAnchor.UpperCenter;
            gl.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            gl.constraintCount = 3;
            int idx = 0;
            void Reward(Currency c, int amount)
            {
                if (amount == 0) return;
                var cell = RewardCell(grid);
                var lbl = UI.CurrencyLabel(cell.transform, c, amount, 70, out var txt);
                lbl.Place(new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(230, 70));
                string sign = amount > 0 ? "+" : "";
                txt.text = sign + "0";
                cell.transform.localScale = Vector3.zero;
                float d = 0.8f + idx++ * 0.12f;
                UI.TweenScale(cell.transform, Vector3.zero, Vector3.one, 0.3f, Ease.OutBack, d);
                // the number counts up once the tile lands
                Tweener.Add(txt, 0.7f, d + 0.2f, k => { if (txt) txt.text = sign + UI.Format(Mathf.RoundToInt(amount * k)); }, Ease.OutCubic, null);
            }
            void TextReward(string s, Color c, Sprite icon = null)
            {
                var cell = RewardCell(grid);
                var t = UI.Text(cell.transform, s, 36, c, true);
                t.rectTransform.Stretch(icon != null ? 92 : 8, 8, 8, 8);
                if (icon != null)
                {
                    var ic = UI.Img(cell.transform, icon, Color.white, "icon");
                    ic.preserveAspect = true;
                    ic.rectTransform.Place(new Vector2(0, 0.5f), new Vector2(52, 0), new Vector2(84, 84));
                }
                t.enableAutoSizing = true; t.fontSizeMin = 16; t.fontSizeMax = icon != null ? 42 : 36;
                cell.transform.localScale = Vector3.zero;
                UI.TweenScale(cell.transform, Vector3.zero, Vector3.one, 0.3f, Ease.OutBack, 0.8f + idx++ * 0.12f);
            }
            Reward(Currency.Gold, r.gold);
            Reward(Currency.Crystals, r.crystals);
            Reward(Currency.DivineShards, r.shards);
            Reward(Currency.Essence, r.essence);
            Reward(Currency.Trophies, r.trophies);
            TextReward($"+{r.playerXp}\n<size=70%>XP</size>", new Color(0.6f, 0.9f, 1f), BlessingIcons.Ui(BlessingIcons.UiIcon.Xp));
            TextReward($"+{r.godXp}\n<size=70%>GOD XP</size>", new Color(0.55f, 1f, 0.6f), BlessingIcons.Ui(BlessingIcons.UiIcon.GodXp));
            if (r.chest.HasValue) TextReward(GameDatabase.Instance.Chest(r.chest.Value).displayName.ToUpper() + "!", Palette.Gold, BlessingIcons.Ui(BlessingIcons.UiIcon.Chest));
            if (bm.setup.mode == GameMode.EndlessSurvival) TextReward($"WAVES {r.wavesCleared}", Color.white, BlessingIcons.Ui(BlessingIcons.UiIcon.Swords));
            TextReward($"BATTLE\nLV {bm.progress.Level}", new Color(1f, 0.85f, 0.4f), BlessingIcons.Ui(BlessingIcons.UiIcon.LevelUp));
            foreach (var h in r.newHeroes) TextReward("NEW HERO\n" + h.displayName.ToUpper(), Palette.Of(h.rarity));
            foreach (var g in r.gear) TextReward("NEW GEAR\n" + Gear.Name(g).ToUpper(), Palette.Of(g.rarity), BlessingIcons.Gear(g.slot, g.design));

            // many rewards: shorter tiles so the last row stays clear of the free chest meter
            int rows = (grid.childCount + 2) / 3;
            float room = (panel.transform as RectTransform).rect.height - 210f;
            if (rows > 0 && room > 0) gl.cellSize = new Vector2(260, Mathf.Min(120f, (room - 16f * (rows - 1)) / rows));

            if (!r.victory) OneMoreTry(o, r);
            if (r.victory && Ads.Available) DoubleRewards(o, r);

            var btnRow = UI.Rect(o, "buttons");
            btnRow.HBand(0.08f, 40, 160, 40, 40);
            var home = UI.Button(btnRow, "CONTINUE", Palette.ButtonGreen, () => App.ReturnToMenu(), 440, 150, 60);
            bool canNext = r.victory && bm.setup.mode == GameMode.Campaign;
            bool canRetry = !r.victory && bm.setup.mode == GameMode.Campaign;
            if (canNext || canRetry || bm.setup.mode == GameMode.TowerOfGods || bm.setup.mode == GameMode.EndlessSurvival || bm.setup.mode == GameMode.DailyChallenge)
            {
                home.GetComponent<RectTransform>().Place(new Vector2(0.5f, 0.5f), new Vector2(-240, 0), new Vector2(440, 150));
                string label = canNext ? "NEXT" : r.victory ? "PLAY AGAIN" : "ONE MORE TRY";
                var setup = bm.setup;
                var next = UI.Button(btnRow, label, Palette.ButtonOrange, () =>
                {
                    BattleSetup s = setup;
                    if (setup.mode == GameMode.Campaign)
                    {
                        int world = setup.world, stage = setup.stage;
                        if (canNext)
                        {
                            stage++;
                            if (stage >= setup.World.stageCount) { stage = 0; world = Mathf.Min(world + 1, GameDatabase.Instance.worlds.Count - 1); }
                        }
                        s = BattleSetup.Campaign(world, stage);
                    }
                    else if (setup.mode == GameMode.TowerOfGods) s = BattleSetup.Tower(Profile.Data.towerFloor);
                    else if (setup.mode == GameMode.EndlessSurvival) s = BattleSetup.Endless(setup.startWave);
                    else if (setup.mode == GameMode.DailyChallenge) s = BattleSetup.Challenge();
                    App.StartBattle(s);
                }, 440, 150, r.victory ? 60 : 52);
                if (!r.victory) UIAnimator.On(next.transform).pulse = 0.05f;
                next.GetComponent<RectTransform>().Place(new Vector2(0.5f, 0.5f), new Vector2(240, 0), new Vector2(440, 150));
            }
            else home.GetComponent<RectTransform>().Place(new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(520, 150));

            // sounds follow the reward cells popping in
            yield return new WaitForSecondsRealtime(0.8f);
            if (r.gold > 0) Sfx.Play("ui_gold");
            yield return new WaitForSecondsRealtime(0.15f);
            if (r.crystals > 0) Sfx.Play("ui_crystal");
            yield return new WaitForSecondsRealtime(0.45f);
            if (r.newHeroes.Count > 0) Sfx.Play("ui_hero_unlock");
        }

        // ------------------------------------------------------------ helpers for card dragging

        public Vector3 ScreenToWorld(Vector2 screen)
        {
            var cam = bm.field.cam;
            var w = cam.ScreenToWorldPoint(new Vector3(screen.x, screen.y, 10));
            w.z = 0;
            return w;
        }

        public void SetDeployHighlight(bool on) => bm.field.ShowDeployZone(on);
    }

    /// <summary>Tap a card to summon at the front line, or drag it onto the battlefield to place it.</summary>
    public class CardSlot : MonoBehaviour, IPointerDownHandler, IBeginDragHandler, IDragHandler, IEndDragHandler, IPointerClickHandler
    {
        BattleHUD hud;
        BattleManager bm;
        int index;
        CardView card;
        public bool dragging;
        RectTransform ghost;

        public void Init(BattleHUD h, BattleManager b, int i, CardView cv)
        {
            hud = h; bm = b; index = i; card = cv;
        }

        public void OnPointerDown(PointerEventData e)
        {
            UI.TweenScale(transform, transform.localScale, Vector3.one * 1.06f, 0.1f, Ease.OutCubic);
        }

        public void OnPointerClick(PointerEventData e)
        {
            if (dragging) return;
            UI.TweenScale(transform, transform.localScale, Vector3.one, 0.2f, Ease.OutBack);
            if (bm.Summon(index)) Pulse();
            else Refuse();
        }

        public void OnBeginDrag(PointerEventData e)
        {
            dragging = true;
            hud.SetDeployHighlight(true);
            ghost = UI.Rect(hud.transform, "ghost");
            ghost.sizeDelta = new Vector2(150, 150);
            var g = UI.Img(ghost, SpriteFactory.Glow, Palette.Of(card.hero.rarity).WithAlpha(0.8f), "glow");
            g.rectTransform.Stretch(-40, -40, -40, -40);
            var pv = PortraitView.Create(ghost, card.hero.visual, Color.clear, false, 150);
            pv.GetComponent<RectTransform>().Stretch();
            ghost.Group().blocksRaycasts = false;
            ghost.Group().alpha = 0.85f;
            OnDrag(e);
        }

        public void OnDrag(PointerEventData e)
        {
            if (ghost == null) return;
            RectTransformUtility.ScreenPointToLocalPointInRectangle((RectTransform)hud.transform, e.position, null, out var local);
            ghost.anchoredPosition = local + new Vector2(0, 60);
            ghost.anchorMin = ghost.anchorMax = new Vector2(0.5f, 0.5f);
        }

        public void OnEndDrag(PointerEventData e)
        {
            hud.SetDeployHighlight(false);
            if (ghost) Destroy(ghost.gameObject);
            var world = hud.ScreenToWorld(e.position + new Vector2(0, 60));
            bool onField = world.y > bm.GodY && e.position.y > Screen.height * 0.24f;
            if (onField)
            {
                if (bm.Summon(index, world)) Pulse(); else Refuse();
            }
            transform.localScale = Vector3.one;
            dragging = false;
        }

        /// <summary>Says why nothing was summoned (no mana or cooldown is spent).</summary>
        void Refuse()
        {
            var block = bm.CheckSummon(index);
            if (block == BattleManager.SummonBlock.Mana) Sfx.Play("ui_no_mana");
            else if (block == BattleManager.SummonBlock.Capacity) Sfx.Play("ui_army_full");
            if (block == BattleManager.SummonBlock.Capacity)
                Toaster.Show($"Army full ({bm.UsedCapacity}/{bm.MaxCapacity}). Merge twins to make room");
            Deny();
        }

        void Pulse() => UI.TweenScale(transform, Vector3.one * 1.15f, Vector3.one, 0.3f, Ease.OutBack);

        void Deny()
        {
            var rt = (RectTransform)transform;
            var p = rt.anchoredPosition;
            Tweener.Add(rt, 0.3f, 0, k => { if (rt) rt.anchoredPosition = p + new Vector2(Mathf.Sin(k * 30f) * 12f * (1 - k), 0); }, Ease.Linear, null);
        }
    }

    /// <summary>Drag heroes on the battlefield: drop onto an identical hero to merge, elsewhere to reposition.</summary>
    public class FieldInput : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler
    {
        public BattleManager bm;
        public BattleHUD hud;
        Unit dragged;
        Unit hover;
        Vector3 offset;

        public void OnPointerDown(PointerEventData e)
        {
            if (bm == null || bm.state != BattleManager.State.Fighting) return;
            var w = hud.ScreenToWorld(e.position);
            var u = bm.HeroAt(w, 0.9f);
            if (u == null) return;
            dragged = u;
            dragged.dragging = true;
            offset = dragged.transform.position - w;
            Fx.Ring(dragged.Pos, Color.white, 1.6f, 0.3f);
        }

        public void OnDrag(PointerEventData e)
        {
            if (dragged == null) return;
            if (!dragged.Alive) { dragged = null; return; }
            var w = hud.ScreenToWorld(e.position) + offset;
            dragged.transform.position = w;
            var cand = bm.MergeCandidate(dragged);
            if (cand != hover)
            {
                hover = cand;
                if (hover != null) Fx.Ring(hover.Pos, new Color(1f, 0.85f, 0.3f), 2f, 0.4f);
            }
        }

        public void OnPointerUp(PointerEventData e)
        {
            if (dragged == null) return;
            dragged.dragging = false;
            if (dragged.Alive)
            {
                var cand = bm.MergeCandidate(dragged);
                if (cand != null) bm.Merge(cand, dragged);
                else bm.MoveHeroHome(dragged, dragged.Pos);
            }
            dragged = null;
            hover = null;
        }
    }
}
