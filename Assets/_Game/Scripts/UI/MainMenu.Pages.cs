using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace OneGodArmy
{
    public partial class MainMenu
    {
        static TextMeshProUGUI PageTitle(RectTransform p, string text)
        {
            var t = UI.Text(p, text, 84, Color.white, true);
            t.rectTransform.HBand(1, -16, 100, 0, 0, 1f);
            t.Gradient(new Color(1f, 0.97f, 0.85f), Palette.Gold);
            return t;
        }

        // ================================================================== ARMY

        GodId armyGod = GodId.Zeus;
        int rarityFilter = -1;

        void BuildArmy(RectTransform p)
        {
            if (!Profile.God(armyGod).unlocked) armyGod = Profile.Data.selectedGod;
            var godDef = GameDatabase.Instance.God(armyGod);
            PageTitle(p, "ARMY");

            // god tabs
            var tabs = UI.Rect(p, "godTabs");
            tabs.HBand(1, -125, 90, 30, 30, 1f);
            var hl = tabs.gameObject.AddComponent<HorizontalLayoutGroup>();
            hl.spacing = 12; hl.childControlWidth = true; hl.childForceExpandWidth = true; hl.childControlHeight = true;
            foreach (var g in GameDatabase.Instance.gods.Where(x => x.playable))
            {
                bool unlocked = Profile.God(g.id).unlocked;
                var gg = g;
                var b = UI.Button(tabs, g.displayName, g.id == armyGod ? g.themeColor : Palette.PanelLight, () =>
                {
                    if (!Profile.God(gg.id).unlocked) { Toaster.Show($"Unlock {gg.displayName} in the Gods page"); return; }
                    armyGod = gg.id; BuildPage(1);
                }, 0, 90, 40, sfx: unlocked ? "ui_tab" : "ui_locked");
                if (!unlocked) b.GetComponent<Image>().color = Palette.ButtonGray.Mul(0.6f);
            }

            // deck
            var deckPanel = UI.Panel(p, new Color(0.05f, 0.07f, 0.17f, 0.88f), "deck");
            deckPanel.rectTransform.HBand(1, -235, 300, 20, 20, 1f);
            var deck = Profile.Deck(armyGod);
            var deckTitle = UI.Text(deckPanel.transform, $"BATTLE DECK  {deck.heroes.Count}/{Profile.Cfg.deckSize}", 36, Palette.Gold, true, TextAlignmentOptions.Left);
            deckTitle.rectTransform.HBand(1, -6, 50, 30, 30, 1f);
            float avg = deck.heroes.Count == 0 ? 0 : (float)deck.heroes.Average(id => GameDatabase.Instance.Hero(id).manaCost);
            var avgT = UI.Text(deckPanel.transform, $"Avg mana {avg:0.0}", 30, new Color(0.85f, 0.6f, 1f), false, TextAlignmentOptions.Right);
            avgT.rectTransform.HBand(1, -6, 50, 30, 30, 1f);
            float cw = 150, ch = 205;
            for (int i = 0; i < Profile.Cfg.deckSize; i++)
            {
                float x = (i - (Profile.Cfg.deckSize - 1) / 2f) * (cw + 12);
                if (i < deck.heroes.Count)
                {
                    var h = GameDatabase.Instance.Hero(deck.heroes[i]);
                    var cv = CardView.Create(deckPanel.transform, h, cw, ch);
                    cv.Rt.Place(new Vector2(0.5f, 0), new Vector2(x, 16 + ch / 2), new Vector2(cw, ch));
                    cv.levelText.text = "LV " + Profile.Hero(h.id).level;
                    var btn = cv.frame.gameObject.AddComponent<Button>();
                    btn.transition = Selectable.Transition.None;
                    var hh = h;
                    btn.onClick.AddListener(() => Popups.HeroDetail(this, hh));
                }
                else
                {
                    var empty = UI.Img(deckPanel.transform, SpriteFactory.UIRound(24, 3), Palette.TextDim.WithAlpha(0.5f), "empty");
                    empty.rectTransform.Place(new Vector2(0.5f, 0), new Vector2(x, 16 + ch / 2), new Vector2(cw, ch));
                    var plus = UI.Text(empty.transform, "+", 80, Palette.TextDim, true);
                    plus.rectTransform.Stretch();
                }
            }

            // filters
            var filters = UI.Rect(p, "filters");
            filters.HBand(1, -555, 76, 24, 24, 1f);
            var fl = filters.gameObject.AddComponent<HorizontalLayoutGroup>();
            fl.spacing = 8; fl.childControlWidth = true; fl.childForceExpandWidth = true; fl.childControlHeight = true;
            UI.Button(filters, "ALL", rarityFilter < 0 ? Palette.Gold : Palette.PanelLight, () => { rarityFilter = -1; BuildPage(1); }, 0, 76, 30, sfx: "ui_tab");
            for (int r = 0; r < 5; r++)
            {
                int rr = r;
                var b = UI.Button(filters, Palette.Name((Rarity)r).Replace("SUPER ", "S."), rarityFilter == r ? Palette.Of((Rarity)r) : Palette.Of((Rarity)r).Mul(0.45f), () => { rarityFilter = rr; BuildPage(1); }, 0, 76, 28, sfx: "ui_tab");
            }

            // collection grid
            var listHolder = UI.Rect(p, "collection");
            listHolder.Stretch(0, 640, 0, 0);
            var content = UI.ScrollList(listHolder, out var scroll, 22, new RectOffset(30, 30, 10, 60), true, new Vector2(232, 340), 4);
            scroll.GetComponent<RectTransform>().Stretch();
            var heroes = godDef.heroes.Where(h => rarityFilter < 0 || (int)h.rarity == rarityFilter)
                .OrderByDescending(h => Profile.IsUnlocked(h)).ThenBy(h => h.rarity).ToList();
            foreach (var h in heroes)
            {
                var cell = UI.Rect(content, "cell");
                var cv = CardView.Create(cell, h, 232, 300, true);
                cv.Rt.Place(new Vector2(0.5f, 1), new Vector2(0, -150), new Vector2(232, 300));
                cv.ShowProgress();
                if (deck.heroes.Contains(h.id))
                {
                    var tag = UI.Img(cv.transform, SpriteFactory.UIRound(16, 1), Palette.ButtonGreen, "inDeck");
                    tag.rectTransform.Place(new Vector2(0.5f, 1), new Vector2(0, 8), new Vector2(150, 44));
                    var tt = UI.Text(tag.transform, "IN DECK", 26, Color.white, true);
                    tt.rectTransform.Stretch();
                }
                if (Profile.CanUpgradeHero(h))
                {
                    var up = UI.Img(cv.transform, SpriteFactory.Shaded(SpriteFactory.Shape.Triangle), Palette.ButtonGreen, "upgrade");
                    up.rectTransform.Place(new Vector2(1, 1), new Vector2(-10, -40), new Vector2(54, 54));
                    UIAnimator.On(up).bob = 6;
                }
                var btn = cv.frame.gameObject.AddComponent<Button>();
                btn.transition = Selectable.Transition.None;
                cv.frame.gameObject.AddComponent<ButtonFx>();
                var hh = h;
                btn.onClick.AddListener(() => Popups.HeroDetail(this, hh));
            }
            refreshables[1] = () => BuildPage(1);
        }

        // ================================================================== GODS

        int godIndex = -1;

        void BuildGods(RectTransform p)
        {
            // playable gods plus one locked "coming soon" teaser; a long row of locked gods reads as an unfinished game
            var all = GameDatabase.Instance.gods;
            var gods = all.Where(x => x.playable).Concat(all.Where(x => !x.playable).Take(1)).ToList();
            if (godIndex < 0) godIndex = gods.FindIndex(x => x.id == Profile.Data.selectedGod);
            godIndex = Mathf.Clamp(godIndex, 0, gods.Count - 1);
            var g = gods[godIndex];
            var gp = Profile.God(g.id);
            var cfg = Profile.Cfg;
            PageTitle(p, "GODS");

            var count = UI.Text(p, $"{godIndex + 1} / {gods.Count}", 32, Palette.TextDim, false);
            count.rectTransform.HBand(1, -110, 40, 0, 0, 1f);

            // preview
            var preview = UI.Rect(p, "preview");
            preview.Place(new Vector2(0.5f, 1f), new Vector2(0, -170), new Vector2(1000, 560), new Vector2(0.5f, 1f));
            var bg = UI.Img(preview, SpriteFactory.Glow, g.visual.glow.WithAlpha(0.7f), "glow");
            bg.rectTransform.Place(new Vector2(0.5f, 0.45f), Vector2.zero, new Vector2(760, 760));
            var v = g.visual.Clone();
            if (gp.unlocked && Profile.Stage(gp) >= EvolutionStage.Ascended) v.wings = true;
            Component portrait;
            var selArt = GodSelectionArt.Load(g.visual.animSet);
            var epic = selArt != null ? null : SpriteAnimSet.Load(g.visual.animSet);
            if (!g.playable)
            {
                // held-back god: no look yet, only the padlock and the COMING SOON ribbon (added below)
                var ph = UI.Rect(preview, "lockedGod");
                ph.Place(new Vector2(0.5f, 0), new Vector2(0, 20), new Vector2(470, 470), new Vector2(0.5f, 0f));
                portrait = ph;
            }
            else if (selArt != null && selArt.portrait != null)
            {
                // Hades: realistic Epic Fantasy portrait; the approved loop moves only the souls (static fallback).
                var frame = UI.Panel(preview, Color.Lerp(Palette.Gold, g.themeColor, 0.25f), "epicFrame", true, 26);
                frame.rectTransform.Place(new Vector2(0.5f, 0), new Vector2(0, 0), new Vector2(532, 560), new Vector2(0.5f, 0));
                var inner = UI.Rect(frame.transform, "inner");
                inner.Stretch(10, 10, 10, 10);
                inner.gameObject.AddComponent<RectMask2D>();
                GodSelectionVideo.Create(inner, selArt, new Vector2(512, 540));
                portrait = frame;
            }
            else if (epic != null && epic.portrait != null)
            {
                // Epic Fantasy portrait: the frame and painted sky stay put, only the god moves (shader).
                var frame = UI.Panel(preview, Color.Lerp(Palette.Gold, g.themeColor, 0.25f), "epicFrame", true, 26);
                frame.rectTransform.Place(new Vector2(0.5f, 0), new Vector2(0, 0), new Vector2(532, 560), new Vector2(0.5f, 0));
                var inner = UI.Rect(frame.transform, "inner");
                inner.Stretch(10, 10, 10, 10);
                inner.gameObject.AddComponent<RectMask2D>();
                var art = EpicPortrait.Create(inner, epic, new Vector2(512, 560));
                art.rectTransform.anchorMin = art.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
                art.rectTransform.anchoredPosition = Vector2.zero;
                portrait = frame;
            }
            else
            {
                var pv = PortraitView.Create(preview, v, g.visual.glow, true, 470);
                pv.GetComponent<RectTransform>().Place(new Vector2(0.5f, 0), new Vector2(0, 20), new Vector2(470, 470), new Vector2(0.5f, 0));
                UIAnimator.On(pv).bob = 10;
                portrait = pv;
            }
            if (!g.playable || !gp.unlocked) portrait.gameObject.AddComponent<CanvasGroup>().alpha = g.playable ? 0.85f : 0.45f;
            UI.PopIn(portrait.transform);
            if (!g.playable)
            {
                // held-back god: a big padlock and a COMING SOON ribbon over the portrait
                var lk = UI.Img(preview, BlessingIcons.Ui(BlessingIcons.UiIcon.Lock), Color.white, "lock");
                lk.preserveAspect = true;
                lk.rectTransform.Place(new Vector2(0.5f, 0), new Vector2(0, 330), new Vector2(300, 300));
                UIAnimator.On(lk).bob = 6f;
                var rb = UI.Img(preview, Polish.Ribbon, new Color(0.82f, 0.2f, 0.24f), "soonRibbon");
                rb.rectTransform.Place(new Vector2(0.5f, 0), new Vector2(0, 150), new Vector2(620, 120));
                UI.Text(rb.transform, "COMING SOON", 54, Color.white, true).rectTransform.Stretch(90, 14, 90, 12);
            }

            var left = UI.Button(preview, "<", Palette.PanelLight, () => { godIndex = (godIndex - 1 + gods.Count) % gods.Count; BuildPage(3); CombatAudio.GodPreview(gods[godIndex].id); }, 110, 150, 70);
            left.GetComponent<RectTransform>().Place(new Vector2(0, 0.5f), new Vector2(70, 0), new Vector2(110, 150));
            var right = UI.Button(preview, ">", Palette.PanelLight, () => { godIndex = (godIndex + 1) % gods.Count; BuildPage(3); CombatAudio.GodPreview(gods[godIndex].id); }, 110, 150, 70);
            right.GetComponent<RectTransform>().Place(new Vector2(1, 0.5f), new Vector2(-70, 0), new Vector2(110, 150));

            var name = UI.Text(p, g.displayName, 96, Color.white, true);
            name.rectTransform.HBand(1, -740, 110, 0, 0, 1f);
            name.Gradient(Color.Lerp(g.accentColor, Color.white, 0.6f), g.accentColor);
            var sub = UI.Text(p, $"{g.title.ToUpperInvariant()}  •  {g.element.ToString().ToUpperInvariant()}", 34, Palette.TextLight, false);
            sub.rectTransform.HBand(1, -840, 44, 0, 0, 1f);

            // action row
            var actions = UI.Rect(p, "actions");
            actions.HBand(1, -900, 120, 60, 60, 1f);
            if (!g.playable)
            {
                var b = UI.Button(actions, "COMING SOON", Palette.ButtonGray, () => Toaster.Show($"{g.displayName} arrives in a future update"), 760, 120, 46, sfx: "ui_locked");
                b.GetComponent<RectTransform>().Place(new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(760, 120));
            }
            else if (!gp.unlocked)
            {
                var b = UI.Button(actions, $"UNLOCK  {g.unlockCostCrystals}", Palette.ButtonGreen, () =>
                {
                    if (Profile.UnlockGod(g)) { Sfx.Play("ui_god_unlock"); bgGod = (GodId)(-1); BuildBackground(); BuildPage(3); Fx.Shake(0.1f); }
                }, 640, 120, 56);
                b.GetComponent<RectTransform>().Place(new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(640, 120));
                var ic = UI.Icon(b.transform, Currency.Crystals, 70);
                ic.Place(new Vector2(1, 0.5f), new Vector2(-60, 0), new Vector2(70, 70));
            }
            else
            {
                bool selected = Profile.Data.selectedGod == g.id;
                var sel = UI.Button(actions, selected ? "SELECTED" : "SELECT", selected ? Palette.ButtonGray : Palette.ButtonBlue, () =>
                {
                    Profile.Data.selectedGod = g.id; armyGod = g.id; Profile.Save(); CombatAudio.GodPreview(g.id); bgGod = (GodId)(-1); BuildBackground(); BuildPage(3);
                }, 400, 120, 50);
                sel.GetComponent<RectTransform>().Place(new Vector2(0.5f, 0.5f), new Vector2(-215, 0), new Vector2(400, 120));
                var cost = Profile.GodLevelCost(gp);
                bool evolve = Profile.NextLevelIsEvolution(gp, out _);
                string lbl = gp.level >= cfg.maxGodLevel ? "MAX LEVEL" : (evolve ? "EVOLVE" : "LEVEL UP") + $"  {UI.Format(cost.gold)}";
                var up = UI.Button(actions, lbl, Profile.CanLevelGod(gp, out _) ? Palette.ButtonGreen : Palette.ButtonGray.Mul(0.9f), () =>
                {
                    if (Profile.LevelGod(gp)) { Sfx.Play("ui_god_upgrade"); Fx.Shake(0.1f); UIFx.Celebrate("god_upgrade"); BuildPage(3); }
                    else Sfx.Play("ui_error");
                }, 400, 120, 42);
                up.GetComponent<RectTransform>().Place(new Vector2(0.5f, 0.5f), new Vector2(215, 0), new Vector2(400, 120));
            }

            // details scroll
            var holder = UI.Rect(p, "details");
            holder.Stretch(0, 1035, 0, 0);
            var content = UI.ScrollList(holder, out var scroll, 18, new RectOffset(30, 30, 10, 60));
            scroll.GetComponent<RectTransform>().Stretch();

            if (gp.unlocked && g.playable)
            {
                var row = UI.Row(content, 110);
                int need = cfg.GodXpForLevel(gp.level);
                var lvl = UI.Text(row, $"LEVEL {gp.level}/{cfg.maxGodLevel}   •   {cfg.evolutionNames[(int)Profile.Stage(gp)].ToUpperInvariant()}   •   MASTERY {gp.mastery}", 34, Palette.Gold, true);
                lvl.rectTransform.HBand(1, 0, 50, 0, 0, 1f);
                var bar = UI.Bar(row, g.accentColor, 900, 44);
                bar.GetComponent<RectTransform>().HBand(0, 6, 44, 20, 20, 0f);
                bar.Set((float)gp.xp / need, $"XP {gp.xp}/{need}");
                var cost = Profile.GodLevelCost(gp);
                if (cost.shards > 0)
                {
                    var r2 = UI.Row(content, 50);
                    var t = UI.Text(r2, $"Evolution requires {cost.shards} Divine Shards and {cost.crystals} Crystals (you have {Profile.Data.divineShards} / {Profile.Data.crystals})", 28, Palette.Shard, false);
                    t.rectTransform.Stretch();
                }
            }

            if (gp.unlocked && g.playable)
            {
                // ability upgrades cost Essence: show what the player has right above them
                var er = UI.Row(content, 92);
                var chip = UI.Img(er, SpriteFactory.UIRound(40, 0), new Color(0.05f, 0.06f, 0.16f, 0.92f), "essenceBalance", true);
                chip.rectTransform.Place(new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(620, 80));
                var eo = chip.gameObject.AddComponent<UnityEngine.UI.Outline>();
                eo.effectColor = Palette.Of(Currency.Essence).WithAlpha(0.8f); eo.effectDistance = new Vector2(3, -3);
                var eic = UI.Icon(chip.transform, Currency.Essence, 66);
                eic.Place(new Vector2(0, 0.5f), new Vector2(52, 0), new Vector2(66, 66));
                var et = UI.Text(chip.transform, $"ESSENCE  {UI.Format(Profile.Data.essence)}", 40, Color.white, true, TextAlignmentOptions.Left);
                et.rectTransform.Stretch(100, 0, 20, 0);
                var eh = UI.Text(chip.transform, "upgrades powers", 24, Palette.TextDim, false, TextAlignmentOptions.Right);
                eh.rectTransform.Stretch(100, 0, 26, 0);
            }

            AbilityRow(content, "PASSIVE", g.passive.name, g.passive.description, g.themeColor, null, 0, BlessingIcons.Ability(g, 0));
            AbilityRow(content, "ACTIVE", g.active.name, g.active.description + (g.playable ? $"  Cooldown {g.active.cooldown:0}s." : ""), g.themeColor, gp.unlocked && g.playable ? (System.Action)(() => { if (Profile.UpgradeGodAbility(gp, false)) { Sfx.Play("ui_god_upgrade"); BuildPage(3); } }) : null, gp.activeLevel, BlessingIcons.Ability(g, 1));
            AbilityRow(content, "ULTIMATE", g.ultimate.name, g.ultimate.description, g.accentColor, gp.unlocked && g.playable ? (System.Action)(() => { if (Profile.UpgradeGodAbility(gp, true)) { Sfx.Play("ui_god_upgrade"); BuildPage(3); } }) : null, gp.ultimateLevel, BlessingIcons.Ability(g, 2));

            // evolution preview
            var evoHead = UI.Row(content, 60);
            UI.Text(evoHead, "EVOLUTION", 44, Palette.Gold, true, TextAlignmentOptions.Left).rectTransform.Stretch(10, 0, 0, 0);
            var evoRow = UI.Row(content, 300);
            for (int i = 0; i < 4; i++)
            {
                bool reached = gp.unlocked && (int)Profile.Stage(gp) >= i;
                var cell = UI.Panel(evoRow, reached ? Color.Lerp(Palette.PanelMid, g.themeColor, 0.35f) : new Color(0.08f, 0.08f, 0.14f, 0.9f), "evo" + i, reached);
                cell.rectTransform.Place(new Vector2((i + 0.5f) / 4f, 0.5f), Vector2.zero, new Vector2(232, 290));
                var ev = g.visual.Clone();
                ev.wings = i >= 2;
                if (!g.playable)
                {
                    // no look for held-back gods: a small padlock stands in for each form
                    var lki = UI.Img(cell.transform, BlessingIcons.Ui(BlessingIcons.UiIcon.Lock), new Color(1f, 1f, 1f, 0.5f), "lock");
                    lki.preserveAspect = true;
                    lki.rectTransform.Place(new Vector2(0.5f, 1), new Vector2(0, -95), new Vector2(110, 110));
                }
                else
                {
                var pv = PortraitView.Create(cell.transform, ev, i >= 3 ? Palette.Gold : g.visual.glow.WithAlpha(i >= 1 ? 1 : 0), true, 150);
                pv.GetComponent<RectTransform>().Place(new Vector2(0.5f, 1), new Vector2(0, -95), new Vector2(150, 150));
                pv.animate = reached;
                if (!reached) pv.gameObject.AddComponent<CanvasGroup>().alpha = 0.35f;
                }
                var t = UI.Text(cell.transform, cfg.evolutionNames[i].ToUpperInvariant(), 26, reached ? Color.white : Palette.TextDim, true);
                t.rectTransform.HBand(0, 70, 60, 8, 8, 0f);
                var lv = UI.Text(cell.transform, "LV " + cfg.evolutionLevels[i], 26, Palette.Gold, true);
                lv.rectTransform.HBand(0, 20, 40, 8, 8, 0f);
            }
            for (int i = 0; i < 4; i++)
            {
                var r = UI.Row(content, 44);
                var t = UI.Text(r, "• " + g.evolutionPerks[i], 28, Palette.TextLight, false, TextAlignmentOptions.Left);
                t.rectTransform.Stretch(10, 0, 0, 0);
            }

            // army preview
            var armyHead = UI.Row(content, 60);
            UI.Text(armyHead, "EXCLUSIVE ARMY", 44, Palette.Gold, true, TextAlignmentOptions.Left).rectTransform.Stretch(10, 0, 0, 0);
            for (int row = 0; row < 2; row++)
            {
                var r = UI.Row(content, 230);
                for (int i = 0; i < 5; i++)
                {
                    int idx = row * 5 + i;
                    if (idx >= g.heroes.Count) break;
                    var h = g.heroes[idx];
                    var cv = CardView.Create(r, h, 170, 220, false, true);
                    cv.Rt.Place(new Vector2((i + 0.5f) / 5f, 0.5f), Vector2.zero, new Vector2(170, 220));
                    if (!g.playable) cv.dim.gameObject.SetActive(true);
                }
            }
            var lore = UI.Row(content, 120);
            var lt = UI.Text(lore, $"\"{g.lore}\"", 32, Palette.TextDim, false);
            lt.rectTransform.Stretch(20, 0, 20, 0);
            lt.fontStyle = FontStyles.Italic;
            refreshables[3] = () => BuildPage(3);
        }

        void AbilityRow(RectTransform content, string kind, string name, string desc, Color c, System.Action upgrade, int level = 0, Sprite icon = null)
        {
            var row = UI.Row(content, 170);
            var panel = UI.Panel(row, new Color(0.06f, 0.08f, 0.18f, 0.9f), "ability", false);
            panel.rectTransform.Stretch();
            var orb = UI.Img(panel.transform, SpriteFactory.Shaded(SpriteFactory.Shape.Circle), c, "orb");
            orb.rectTransform.Place(new Vector2(0, 0.5f), new Vector2(85, 0), new Vector2(120, 120));
            if (icon != null)
            {
                // painted picture of the power on a darker orb, with a small P / A / U tag
                orb.color = Color.Lerp(c, Color.black, 0.45f);
                var ic = UI.Img(orb.transform, icon, Color.white, "icon");
                ic.preserveAspect = true;
                ic.rectTransform.Stretch(10, 10, 10, 10);
                var tagBack = UI.Img(orb.transform, SpriteFactory.Shaded(SpriteFactory.Shape.Circle), c, "tag");
                tagBack.rectTransform.Place(new Vector2(0, 0), new Vector2(14, 14), new Vector2(46, 46));
                UI.Text(tagBack.transform, kind.Substring(0, 1), 30, Color.white, true).rectTransform.Stretch();
            }
            else
            {
                var k = UI.Text(orb.transform, kind.Substring(0, 1), 64, Color.white, true);
                k.rectTransform.Stretch();
            }
            var title = UI.Text(panel.transform, $"{kind}: {name.ToUpperInvariant()}" + (level > 0 ? $"  LV {level}" : ""), 36, Palette.Gold, true, TextAlignmentOptions.Left);
            title.rectTransform.HBand(1, -12, 50, 170, upgrade != null ? 220 : 20, 1f);
            var d = UI.Text(panel.transform, desc, 28, Palette.TextLight, false, TextAlignmentOptions.TopLeft);
            d.rectTransform.Stretch(170, 66, upgrade != null ? 220 : 20, 8);
            d.enableAutoSizing = true; d.fontSizeMin = 18; d.fontSizeMax = 28;
            if (upgrade != null)
            {
                var b = UI.Button(panel.transform, $"{Profile.AbilityUpgradeCost(level)}", Palette.ButtonGreen, upgrade, 190, 100, 38);
                b.GetComponent<RectTransform>().Place(new Vector2(1, 0.5f), new Vector2(-110, 0), new Vector2(190, 100));
                var ic = UI.Icon(b.transform, Currency.Essence, 44);
                ic.Place(new Vector2(0, 0.5f), new Vector2(34, 0), new Vector2(44, 44));
            }
        }

        // ================================================================== SHOP

        void BuildShop(RectTransform p)
        {
            PageTitle(p, "SHOP");
            var holder = UI.Rect(p, "shop");
            holder.Stretch(0, 120, 0, 0);
            var content = UI.ScrollList(holder, out var scroll, 20, new RectOffset(26, 26, 10, 80));
            scroll.GetComponent<RectTransform>().Stretch();

            // Real money (phones only)
            if (Iap.Supported) { Section(content, "OLYMPUS TREASURY"); LiveOpsUI.RealMoneyShop(content, this); Section(content, "FREE GIFTS"); }

            // Free daily reward
            var free = UI.Row(content, 170);
            var fp = UI.Panel(free, new Color(0.08f, 0.32f, 0.2f, 0.95f), "free");
            fp.rectTransform.Stretch();
            var ft = UI.Text(fp.transform, "FREE DAILY GIFT", 48, Color.white, true, TextAlignmentOptions.Left);
            ft.rectTransform.Stretch(30, 20, 400, 70);
            var fd = UI.Text(fp.transform, $"{Profile.Cfg.dailyFreeGold} Gold + {Profile.Cfg.dailyFreeCrystals} Crystals every day", 30, Palette.TextLight, false, TextAlignmentOptions.Left);
            fd.rectTransform.Stretch(30, 90, 400, 16);
            var fb = UI.Button(fp.transform, Profile.FreeRewardAvailable ? "CLAIM" : "TOMORROW", Profile.FreeRewardAvailable ? Palette.ButtonGreen : Palette.ButtonGray, () =>
            {
                if (Profile.ClaimFreeReward()) { Sfx.Play("ui_reward"); Toaster.Show("Gift claimed!"); BuildPage(0); }
            }, 320, 120, 48);
            fb.GetComponent<RectTransform>().Place(new Vector2(1, 0.5f), new Vector2(-190, 0), new Vector2(320, 120));
            if (Profile.FreeRewardAvailable) UIAnimator.On(fb).pulse = 0.04f;
            CrystalChainRow(content);
            if (Ads.Available) AdChestRow(content);

            // Chests
            Section(content, "DIVINE CHESTS");
            var chestGod = Profile.SelectedGodDef;
            var note = UI.Row(content, 50);
            UI.Text(note, $"Cards come from {chestGod.displayName}'s army. Change god in the Gods page.", 28, Palette.TextDim, false).rectTransform.Stretch();
            var chests = GameDatabase.Instance.chests.Where(c => c.purchasable).ToList();
            for (int i = 0; i < chests.Count; i += 2)
            {
                var row = UI.Row(content, 470);
                for (int k = 0; k < 2 && i + k < chests.Count; k++)
                {
                    var c = chests[i + k];
                    ChestTile(row, c, new Vector2(k == 0 ? 0.25f : 0.75f, 0.5f));
                }
            }

            // Gold packs
            Section(content, "GOLD");
            var goldRow = UI.Row(content, 330);
            var packs = Profile.Cfg.goldPacks;
            for (int i = 0; i < packs.Length; i++)
            {
                var pack = packs[i];
                var tile = UI.Panel(goldRow, new Color(0.25f, 0.18f, 0.05f, 0.95f), "gold" + i);
                tile.rectTransform.Place(new Vector2((i + 0.5f) / packs.Length, 0.5f), Vector2.zero, new Vector2(320, 320));
                for (int c = 0; c <= i + 1; c++)
                {
                    var coin = UI.Icon(tile.transform, Currency.Gold, 90 + i * 10);
                    coin.Place(new Vector2(0.5f, 0.62f), new Vector2((c - (i + 1) / 2f) * 40, c * 8), new Vector2(90 + i * 10, 90 + i * 10));
                }
                var amt = UI.Text(tile.transform, UI.Format(pack.gold), 54, Palette.Gold, true);
                amt.rectTransform.HBand(0.32f, 0, 70);
                var buy = UI.Button(tile.transform, pack.crystals.ToString(), Palette.ButtonBlue, () =>
                {
                    if (Profile.TrySpend(Currency.Crystals, pack.crystals)) { Sfx.Play("ui_purchase"); Profile.Add(Currency.Gold, pack.gold); Profile.Save(); Toaster.Show($"+{UI.Format(pack.gold)} Gold"); }
                }, 240, 90, 44);
                buy.GetComponent<RectTransform>().Place(new Vector2(0.5f, 0), new Vector2(0, 60), new Vector2(240, 90));
                UI.Icon(buy.transform, Currency.Crystals, 48).Place(new Vector2(0, 0.5f), new Vector2(40, 0), new Vector2(48, 48));
            }

            // Daily offers: hero cards for gold
            Section(content, "DAILY OFFERS");
            var offers = DailyOffers();
            var offerRow = UI.Row(content, 420);
            for (int i = 0; i < offers.Count; i++)
            {
                var (hero, count, price) = offers[i];
                string key = hero.id + "_" + i;
                bool bought = Profile.Data.dailyOffersBought.Contains(key);
                var cv = CardView.Create(offerRow, hero, 230, 300, false, false);
                cv.Rt.Place(new Vector2((i + 0.5f) / offers.Count, 1), new Vector2(0, -160), new Vector2(230, 300));
                var cnt = UI.Text(cv.transform, "x" + count, 48, Color.white, true);
                cnt.rectTransform.Place(new Vector2(1, 1), new Vector2(-20, -30), new Vector2(120, 60), new Vector2(1, 0.5f));
                var buy = UI.Button(offerRow, bought ? "SOLD" : UI.Format(price), bought ? Palette.ButtonGray : Palette.ButtonOrange, () =>
                {
                    if (Profile.Data.dailyOffersBought.Contains(key)) return;
                    if (Profile.TrySpend(Currency.Gold, price))
                    {
                        Sfx.Play("ui_purchase");
                        Profile.AddHeroCards(hero.id, count);
                        Profile.Data.dailyOffersBought.Add(key);
                        Profile.Save();
                        Toaster.Show($"+{count} {hero.displayName} cards");
                        BuildPage(0);
                    }
                }, 230, 90, 42);
                buy.GetComponent<RectTransform>().Place(new Vector2((i + 0.5f) / offers.Count, 0), new Vector2(0, 50), new Vector2(230, 90));
                if (!bought) UI.Icon(buy.transform, Currency.Gold, 44).Place(new Vector2(0, 0.5f), new Vector2(34, 0), new Vector2(44, 44));
            }

            // God offers
            Section(content, "GOD OFFERS");
            foreach (var g in GameDatabase.Instance.gods.Where(x => x.playable && !Profile.God(x.id).unlocked))
            {
                var row = UI.Row(content, 200);
                var panel = UI.Panel(row, Color.Lerp(Palette.PanelDark, g.themeColor, 0.4f), "godOffer");
                panel.rectTransform.Stretch();
                var pv = PortraitView.Create(panel.transform, g.visual, g.visual.glow, true, 180);
                pv.GetComponent<RectTransform>().Place(new Vector2(0, 0), new Vector2(120, 10), new Vector2(180, 180), new Vector2(0.5f, 0));
                var t = UI.Text(panel.transform, $"{g.displayName}\n<size=60%>{g.title} + 3 starter heroes</size>", 52, Color.white, true, TextAlignmentOptions.Left);
                t.rectTransform.Stretch(240, 10, 330, 10);
                var gg = g;
                var b = UI.Button(panel.transform, g.unlockCostCrystals.ToString(), Palette.ButtonGreen, () => { if (Profile.UnlockGod(gg)) { Sfx.Play("ui_god_unlock"); bgGod = (GodId)(-1); BuildBackground(); BuildPage(0); } }, 270, 110, 46);
                b.GetComponent<RectTransform>().Place(new Vector2(1, 0.5f), new Vector2(-160, 0), new Vector2(270, 110));
                UI.Icon(b.transform, Currency.Crystals, 54).Place(new Vector2(0, 0.5f), new Vector2(42, 0), new Vector2(54, 54));
            }

            Section(content, "ARMORY CHESTS");
            LiveOpsUI.ArmoryShop(content, this);

            Section(content, "COSMETICS");
            LiveOpsUI.CosmeticsShop(content, this);
            refreshables[0] = () => BuildPage(0);
        }

        void Section(RectTransform content, string title)
        {
            var r = UI.Row(content, 80);
            var t = UI.Text(r, title, 54, Palette.Gold, true, TextAlignmentOptions.Left);
            t.rectTransform.Stretch(10, 10, 0, 0);
            var line = UI.Img(r, SpriteFactory.Flat(SpriteFactory.Shape.Box), Palette.Gold.WithAlpha(0.4f), "line");
            line.rectTransform.HBand(0, 4, 4, 10, 10, 0f);
        }

        /// <summary>A free Basic chest once a day for an ad.</summary>
        void AdChestRow(RectTransform content)
        {
            var chestDef = GameDatabase.Instance.Chest(ChestId.Basic);
            if (chestDef == null) return;
            bool ready = Profile.AdChestAvailable;
            var row = UI.Row(content, 170);
            var panel = UI.Panel(row, new Color(0.36f, 0.2f, 0.06f, 0.95f), "adChest");
            panel.rectTransform.Stretch();
            var art = ChestArt.Create(panel.transform, chestDef, 130);
            art.Place(new Vector2(0, 0.5f), new Vector2(90, 0), new Vector2(130, 130));
            UIAnimator.On(art).bob = 4;
            var t = UI.Text(panel.transform, "FREE CHEST", 46, Color.white, true, TextAlignmentOptions.Left);
            t.rectTransform.Stretch(180, 20, 400, 70);
            var d = UI.Text(panel.transform, ready ? "Watch an ad, get a Basic Chest. Once a day." : "Come back tomorrow for another one", 28, Palette.TextLight, false, TextAlignmentOptions.Left);
            d.rectTransform.Stretch(180, 90, 400, 16);
            var b = UI.Button(panel.transform, ready ? "AD: OPEN" : "TOMORROW", ready ? Palette.ButtonOrange : Palette.ButtonGray, () =>
            {
                if (!Profile.AdChestAvailable) return;
                Ads.Rewarded(ok =>
                {
                    if (!ok) { Toaster.Show("No ad right now. Try again later."); return; }
                    Profile.MarkAdChest();
                    var reward = ChestService.Open(chestDef, Profile.Data.selectedGod, true);
                    ChestOpening.Show(canvas.transform, reward, () => BuildPage(0));
                });
            }, 320, 120, 44);
            b.GetComponent<RectTransform>().Place(new Vector2(1, 0.5f), new Vector2(-190, 0), new Vector2(320, 120));
            if (ready) UIAnimator.On(b).pulse = 0.04f;
        }

        /// <summary>Daily crystals: 10 free, then 20, 30, 40, 50, each for an ad (ads only where the site has them).</summary>
        void CrystalChainRow(RectTransform content)
        {
            int step = Profile.CrystalChainStep;
            var chain = Profile.CrystalChain;
            int shown = Ads.Available ? chain.Length : 1;
            var row = UI.Row(content, 300);
            var panel = UI.Panel(row, new Color(0.1f, 0.14f, 0.36f, 0.95f), "crystalChain");
            panel.rectTransform.Stretch();
            var head = UI.Text(panel.transform, "DAILY CRYSTALS", 44, Color.white, true, TextAlignmentOptions.Left);
            head.rectTransform.HBand(1, -16, 60, 30, 30, 1f);
            var sub = UI.Text(panel.transform, Ads.Available ? "First one free, then watch an ad for each next one" : "Free crystals every day", 26, Palette.TextLight, false, TextAlignmentOptions.Left);
            sub.rectTransform.HBand(1, -74, 36, 30, 30, 1f);
            float w = 180f, gap = 16f, total = shown * w + (shown - 1) * gap;
            for (int i = 0; i < shown; i++)
            {
                int idx = i;
                bool done = i < step, current = i == step;
                var col = done ? new Color(0.12f, 0.3f, 0.18f) : current ? (i == 0 ? Palette.ButtonGreen : Palette.ButtonOrange) : Palette.ButtonGray;
                string label = done ? "TAKEN" : i == 0 ? "FREE" : "AD";
                var b = UI.Button(panel.transform, label, col, () =>
                {
                    if (idx != Profile.CrystalChainStep) return;
                    void Take() { if (Profile.ClaimCrystalChain()) { Sfx.Play("ui_reward"); Toaster.Show($"+{chain[idx]} Crystals!"); BuildPage(0); } }
                    if (idx == 0) Take();
                    else Ads.Rewarded(ok => { if (ok) Take(); else Toaster.Show("No ad right now. Try again later."); });
                }, (int)w, 80, 30);
                var rt = b.GetComponent<RectTransform>();
                rt.Place(new Vector2(0.5f, 0), new Vector2(-total / 2 + w / 2 + i * (w + gap), 40), new Vector2(w, 80));
                b.interactable = current;
                var amt = UI.CurrencyLabel(panel.transform, Currency.Crystals, chain[i], 46, out _);
                amt.Place(new Vector2(0.5f, 0), new Vector2(-total / 2 + w / 2 + i * (w + gap), 140), new Vector2(w, 50));
                if (current) UIAnimator.On(b).pulse = 0.04f;
            }
        }


        void ChestTile(RectTransform row, ChestDefinition c, Vector2 anchor)
        {
            var tile = UI.Panel(row, Color.Lerp(Palette.PanelDark, c.color, 0.35f), "chest_" + c.id);
            tile.rectTransform.Place(anchor, Vector2.zero, new Vector2(490, 460));
            var glow = UI.Img(tile.transform, SpriteFactory.Glow, c.accent.WithAlpha(0.5f), "glow");
            glow.rectTransform.Place(new Vector2(0.5f, 0.62f), Vector2.zero, new Vector2(380, 380));
            var chest = ChestArt.Create(tile.transform, c, 210);
            chest.Place(new Vector2(0.5f, 0.62f), Vector2.zero, new Vector2(210, 210));
            UIAnimator.On(chest).bob = 6;
            var name = UI.Text(tile.transform, c.displayName.ToUpperInvariant(), 44, Color.white, true);
            name.rectTransform.HBand(1, -20, 60, 10, 10, 1f);
            var desc = UI.Text(tile.transform, c.cardCount + " cards" + (c.hasGuarantee ? $" • {Palette.Name(c.guaranteedMinimum)}+" : "") + (c.shardsMax > 0 ? " • Shards" : ""), 28, Palette.TextLight, false);
            desc.rectTransform.HBand(0, 150, 40, 10, 10, 0f);
            var info = UI.Button(tile.transform, "i", Palette.ButtonBlue, () => Popups.ChestOdds(this, c), 70, 70, 44);
            info.GetComponent<RectTransform>().Place(new Vector2(1, 1), new Vector2(-50, -100), new Vector2(70, 70));
            var buy = UI.Button(tile.transform, c.costCrystals.ToString(), Palette.ButtonGreen, () =>
            {
                if (ChestService.Buy(c, Profile.Data.selectedGod, out var reward)) { Sfx.Play("ui_purchase"); ChestOpening.Show(canvas.transform, reward, () => BuildPage(0)); }
            }, 300, 100, 48);
            buy.GetComponent<RectTransform>().Place(new Vector2(0.5f, 0), new Vector2(0, 70), new Vector2(300, 100));
            UI.Icon(buy.transform, Currency.Crystals, 56).Place(new Vector2(0, 0.5f), new Vector2(46, 0), new Vector2(56, 56));
        }

        List<(HeroDefinition, int, int)> DailyOffers()
        {
            var god = Profile.SelectedGodDef;
            var rnd = new System.Random(Profile.Today.GetHashCode() ^ (int)god.id);
            var pool = god.heroes.Where(h => Profile.IsUnlocked(h) && h.rarity <= Rarity.Epic).ToList();
            if (pool.Count == 0) pool = god.heroes.Where(h => h.rarity == Rarity.Rare).ToList();
            var list = new List<(HeroDefinition, int, int)>();
            for (int i = 0; i < 3; i++)
            {
                var h = pool[rnd.Next(pool.Count)];
                int count = h.rarity switch { Rarity.Rare => 10, Rarity.SuperRare => 5, _ => 2 };
                int price = h.rarity switch { Rarity.Rare => 200, Rarity.SuperRare => 500, _ => 1500 };
                list.Add((h, count, price));
            }
            return list;
        }

        // ================================================================== RANK

        void BuildRank(RectTransform p)
        {
            PageTitle(p, "RANK");
            var holder = UI.Rect(p, "rank");
            holder.Stretch(0, 120, 0, 0);
            var content = UI.ScrollList(holder, out var scroll, 18, new RectOffset(26, 26, 10, 80));
            scroll.GetComponent<RectTransform>().Stretch();
            var d = Profile.Data;

            var trophyRow = UI.Row(content, 230);
            var tp = UI.Panel(trophyRow, new Color(0.25f, 0.15f, 0.05f, 0.95f), "trophies");
            tp.rectTransform.Stretch();
            UI.Icon(tp.transform, Currency.Trophies, 150).Place(new Vector2(0, 0.5f), new Vector2(120, 0), new Vector2(150, 150));
            var tt = UI.Text(tp.transform, $"{d.trophies} TROPHIES\n<size=55%>Player level {d.playerLevel}  •  {Profile.TotalStars()} campaign stars</size>", 64, Palette.Gold, true, TextAlignmentOptions.Left);
            tt.rectTransform.Stretch(230, 10, 20, 10);

            LeaderboardRows(content);
            LiveOpsUI.RankExtras(content, this);

            Section(content, "RECORDS");
            var stats = new (string, string)[]
            {
                ("Battles won", $"{d.stats.battlesWon}/{d.stats.battlesPlayed}"),
                ("Enemies defeated", UI.Format(d.stats.enemiesKilled)),
                ("Bosses defeated", d.stats.bossesDefeated.ToString()),
                ("Endless best wave", d.endlessBestWave + (d.endlessBestWaveLegacy > 0 ? $"  (old rules: {d.endlessBestWaveLegacy})" : "")),
                ("Tower of Gods floor", (d.towerFloor + 1).ToString()),
                ("Titans hunted", d.titanHuntBest.ToString()),
                ("Heroes merged", d.stats.merges.ToString()),
                ("Ultimates unleashed", d.stats.ultimatesUsed.ToString()),
            };
            foreach (var (label, value) in stats)
            {
                var r = UI.Row(content, 70);
                var back = UI.Img(r, SpriteFactory.UIRound(20, 0), new Color(0, 0, 0, 0.3f), "back");
                back.rectTransform.Stretch();
                UI.Text(r, label, 34, Palette.TextLight, false, TextAlignmentOptions.Left).rectTransform.Stretch(24, 0, 0, 0);
                UI.Text(r, value, 38, Palette.Gold, true, TextAlignmentOptions.Right).rectTransform.Stretch(0, 0, 24, 0);
            }

            Section(content, "ACHIEVEMENTS");
            foreach (var a in GameDatabase.Instance.achievements)
            {
                var prog = d.achievements.Find(x => x.id == a.id);
                if (prog == null) continue;
                var r = UI.Row(content, 150);
                var panel = UI.Panel(r, prog.claimed ? new Color(0.06f, 0.12f, 0.08f, 0.9f) : new Color(0.07f, 0.09f, 0.2f, 0.92f), "ach", !prog.claimed);
                panel.rectTransform.Stretch();
                var title = UI.Text(panel.transform, a.displayName.ToUpperInvariant(), 40, prog.claimed ? Palette.Positive : Palette.Gold, true, TextAlignmentOptions.Left);
                title.rectTransform.HBand(1, -14, 50, 30, 300, 1f);
                var desc = UI.Text(panel.transform, a.description + $"  ({prog.progress}/{a.target})", 28, Palette.TextLight, false, TextAlignmentOptions.Left);
                desc.rectTransform.HBand(1, -64, 40, 30, 300, 1f);
                var bar = UI.Bar(panel.transform, Palette.Positive, 600, 26);
                bar.GetComponent<RectTransform>().HBand(0, 18, 26, 30, 300, 0f);
                bar.Set((float)prog.progress / a.target);
                bool ready = !prog.claimed && prog.progress >= a.target;
                var aa = a;
                var b = UI.Button(panel.transform, prog.claimed ? "DONE" : $"{a.rewardCrystals}" + (a.givesChest ? " +CHEST" : ""), ready ? Palette.ButtonGreen : Palette.ButtonGray, () =>
                {
                    if (Profile.ClaimAchievement(aa)) { Sfx.Play("ui_reward"); Toaster.Show($"+{aa.rewardCrystals} Crystals" + (aa.givesChest ? " and a chest!" : "")); BuildPage(4); }
                }, 250, 100, 36);
                b.GetComponent<RectTransform>().Place(new Vector2(1, 0.5f), new Vector2(-150, 0), new Vector2(250, 100));
                if (ready) UIAnimator.On(b).pulse = 0.05f;
            }
            refreshables[4] = () => BuildPage(4);
        }

        /// <summary>This week's Endless leaderboard (top 100 and the player's place), loaded from the server.</summary>
        void LeaderboardRows(RectTransform content)
        {
            if (!Leaderboard.Available) return;
            var board = Leaderboard.Last;
            if (Leaderboard.Stale && !Leaderboard.Loading)
                Leaderboard.Refresh(() => { if (this != null && current == 4) BuildPage(4); });

            var head = UI.Row(content, 200);
            var hp = UI.Panel(head, new Color(0.3f, 0.12f, 0.45f, 0.95f), "lbHead");
            hp.rectTransform.Stretch();
            var ti = UI.Img(hp.transform, BlessingIcons.Ui(BlessingIcons.UiIcon.Trophy), Color.white, "icon");
            ti.rectTransform.Place(new Vector2(0, 0.5f), new Vector2(100, 0), new Vector2(130, 130));
            ti.preserveAspect = true;
            UI.Text(hp.transform, "WEEKLY LEADERBOARD", 50, Palette.Gold, true, TextAlignmentOptions.Left).rectTransform.HBand(1, -20, 66, 190, 20, 1f);
            string sub = board != null ? $"Best Endless wave this week  •  ends in {Leaderboard.EndsIn(board.ends_in)}" : "Best Endless wave this week";
            UI.Text(hp.transform, sub, 28, Palette.TextLight, false, TextAlignmentOptions.Left).rectTransform.HBand(1, -88, 40, 190, 20, 1f);
            string me;
            if (!Leaderboard.CanJoin)
                me = CrazyGames.Active ? "Log in to CrazyGames to join the board" : "Sign in to join the board";
            else if (board != null && board.me != null && board.me.score > 0)
                me = $"Your place: #{board.me.rank} of {board.players}  •  wave {board.me.score}";
            else me = "Play Endless to get on the board";
            UI.Text(hp.transform, me, 32, Color.white, true, TextAlignmentOptions.Left).rectTransform.HBand(1, -134, 46, 190, 20, 1f);
            if (CrazyGames.Active && !Leaderboard.CanJoin)
            {
                var lb = UI.Button(hp.transform, "LOG IN", Palette.ButtonGreen, () => CrazyGames.ShowLogin(), 220, 90, 34);
                lb.GetComponent<RectTransform>().Place(new Vector2(1, 0.5f), new Vector2(-130, 0), new Vector2(220, 90));
            }

            if (board == null)
            {
                var r = UI.Row(content, 90);
                UI.Text(r, Leaderboard.Failed ? "Could not reach the leaderboard. Try again later." : "Loading...", 32, Palette.TextDim, false).rectTransform.Stretch();
                return;
            }
            if (board.top.Length == 0)
            {
                var r = UI.Row(content, 90);
                UI.Text(r, "Nobody is on the board yet this week. Be the first!", 32, Palette.TextDim, false).rectTransform.Stretch();
                return;
            }
            var medal = new[] { new Color(1f, 0.8f, 0.2f), new Color(0.82f, 0.85f, 0.92f), new Color(0.85f, 0.55f, 0.3f) };
            for (int i = 0; i < board.top.Length; i++)
            {
                var e = board.top[i];
                var r = UI.Row(content, 74);
                var back = UI.Img(r, SpriteFactory.UIRound(20, 0), e.mine ? new Color(0.2f, 0.45f, 0.2f, 0.75f) : new Color(0, 0, 0, i % 2 == 0 ? 0.32f : 0.2f), "back");
                back.rectTransform.Stretch();
                if (i < 3)
                {
                    var m = UI.Img(r, SpriteFactory.Shaded(SpriteFactory.Shape.Circle), medal[i], "medal");
                    m.rectTransform.Place(new Vector2(0, 0.5f), new Vector2(56, 0), new Vector2(58, 58));
                }
                UI.Text(r, (i + 1).ToString(), 34, i < 3 ? new Color(0.2f, 0.12f, 0.05f) : Palette.TextLight, true).rectTransform.Place(new Vector2(0, 0.5f), new Vector2(56, 0), new Vector2(90, 60));
                UI.Text(r, e.name, 34, e.mine ? Color.white : Palette.TextLight, e.mine, TextAlignmentOptions.Left).rectTransform.Stretch(110, 0, 330, 0);
                if (!string.IsNullOrEmpty(e.god))
                    UI.Text(r, e.god.ToUpperInvariant(), 26, Palette.TextDim, false, TextAlignmentOptions.Right).rectTransform.Stretch(0, 0, 180, 0);
                UI.Text(r, $"WAVE {e.score}", 34, Palette.Gold, true, TextAlignmentOptions.Right).rectTransform.Stretch(0, 0, 24, 0);
            }
        }
    }
}
