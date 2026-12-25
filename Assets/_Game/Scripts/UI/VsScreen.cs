using UnityEngine;
using UnityEngine.UI;

namespace OneGodArmy
{
    /// <summary>
    /// Versus intro, in the spirit of card-battler match intros: the enemy slides in on a red band from the top right,
    /// your god on a blue band from the bottom left, a big VS slams in the middle with a flash, then both slide away.
    /// Shown before boss fights (world bosses, Titan Hunt, Daily Boss, every fifth Tower floor), and as the God vs God teaser.
    /// </summary>
    public static class VsScreen
    {
        /// <summary>Editor capture helper: stretches how long the screen stays up.</summary>
        public static float HoldScale = 1f;

        public static bool ShouldShow(BattleSetup s) =>
            s.IsWorldBossStage || s.mode == GameMode.TitanHunt || (s.mode == GameMode.TowerOfGods && (s.floor + 1) % 5 == 0);

        /// <summary>Battle intro: your god against the world's boss.</summary>
        public static void Battle(RectTransform root, BattleManager bm)
        {
            var s = bm.setup;
            var boss = s.World.boss;
            string tag = s.daily ? "DAILY BOSS" : s.mode == GameMode.TitanHunt ? "TITAN HUNT" : s.mode == GameMode.TowerOfGods ? "TOWER GUARDIAN" : "WORLD BOSS";
            Play(root, bm.godDef, null, boss.visual, boss.displayName, tag, $"LV {Profile.God(s.god)?.level ?? 1}", 2.1f, null);
        }

        /// <summary>God vs God teaser: your god against a rival god, with the online notice.</summary>
        public static void Teaser(Transform canvas)
        {
            var db = GameDatabase.Instance;
            var mine = Profile.SelectedGodDef;
            GodDefinition rival = null;
            foreach (var g in db.gods) if (g.id != mine.id && (GodSelectionArt.Load(g.visual.animSet)?.portrait != null || SpriteAnimSet.Load(g.visual.animSet)?.portrait != null)) { rival = g; break; }
            if (rival == null) foreach (var g in db.gods) if (g.id != mine.id) { rival = g; break; }
            var rt = UI.Rect(canvas, "vsTeaser");
            rt.Stretch();
            Play(rt, mine, rival, rival.visual, rival.displayName, "RIVAL GOD", "LV " + (Profile.God(mine.id)?.level ?? 1), 3.2f,
                "GOD vs GOD arrives with online play");
        }

        static void Play(RectTransform root, GodDefinition god, GodDefinition rivalGod, VisualSpec enemyVisual, string enemyName, string enemyTag, string godTag, float hold, string footer)
        {
            var o = UI.Rect(root, "vs");
            o.Stretch();
            var group = o.Group();
            var dim = UI.Img(o, SpriteFactory.Solid, new Color(0.02f, 0.02f, 0.07f, 0.88f), "dim", true);
            dim.rectTransform.Stretch(-60, -60, -60, -60);

            // enemy band (top) and god band (bottom), tilted
            var topBand = Band(o, new Color(0.75f, 0.12f, 0.16f), new Color(0.35f, 0.03f, 0.08f), 0.73f, 1, out var top);
            var bottomBand = Band(o, new Color(0.15f, 0.35f, 0.9f), new Color(0.05f, 0.1f, 0.35f), 0.29f, -1, out var bottom);

            // enemy art
            var eArt = UI.Rect(top, "art");
            eArt.Place(new Vector2(0.68f, 0.5f), new Vector2(0, 10), new Vector2(560, 560));
            if (rivalGod != null) GodArt(eArt, rivalGod, 620, true);
            else PortraitView.Create(eArt, enemyVisual, new Color(1f, 0.3f, 0.3f), false, 520, true).GetComponent<RectTransform>().Stretch();
            var eName = UI.Text(top, $"<size=55%><color=#FFB4B4>{enemyTag}</color></size>\n{enemyName.ToUpper()}", 84, Color.white, true, TMPro.TextAlignmentOptions.Left);
            eName.rectTransform.Place(new Vector2(0, 0.5f), new Vector2(70, -40), new Vector2(560, 260), new Vector2(0, 0.5f));
            eName.enableAutoSizing = true; eName.fontSizeMin = 40; eName.fontSizeMax = 84;

            // god art
            var gArt = UI.Rect(bottom, "art");
            gArt.Place(new Vector2(0.32f, 0.5f), new Vector2(0, 10), new Vector2(560, 560));
            GodArt(gArt, god, 620, false);
            var gName = UI.Text(bottom, $"<size=55%><color=#BFD4FF>YOU  •  {godTag}</color></size>\n{god.displayName.ToUpper()}", 84, Color.white, true, TMPro.TextAlignmentOptions.Right);
            gName.rectTransform.Place(new Vector2(1, 0.5f), new Vector2(-70, -40), new Vector2(560, 260), new Vector2(1, 0.5f));

            // VS
            var flash = UI.Img(o, SpriteFactory.Glow, new Color(1f, 0.85f, 0.4f, 0f), "flash");
            flash.rectTransform.Place(new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1400, 900));
            var slash = UI.Img(o, SpriteFactory.Solid, new Color(1f, 0.95f, 0.7f, 0.9f), "slash");
            slash.rectTransform.Place(new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(2200, 10));
            slash.rectTransform.localRotation = Quaternion.Euler(0, 0, 8f);
            slash.rectTransform.localScale = new Vector3(0f, 1f, 1f);
            var vs = UI.Text(o, "VS", 300, Color.white, true);
            vs.rectTransform.Place(new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(700, 360));
            vs.Gradient(new Color(1f, 0.97f, 0.75f), new Color(1f, 0.62f, 0.1f));
            vs.transform.localScale = Vector3.zero;
            if (!string.IsNullOrEmpty(footer))
            {
                var fb = UI.Img(o, SpriteFactory.UIRound(40, 0), new Color(0, 0, 0, 0.75f), "footer");
                fb.rectTransform.HBand(0, 260, 90, 120, 120);
                var f = UI.Text(fb.transform, footer, 44, Palette.Gold, true);
                f.rectTransform.Stretch();
                UIAnimator.On(f).pulse = 0.04f;
            }

            // motion
            float w = 1500f;
            var topRt = topBand.rectTransform; var botRt = bottomBand.rectTransform;
            Vector2 topHome = topRt.anchoredPosition, botHome = botRt.anchoredPosition;
            topRt.anchoredPosition = topHome + new Vector2(w, 0); botRt.anchoredPosition = botHome - new Vector2(w, 0);
            group.alpha = 0f;
            UI.TweenAlpha(group, 0, 1, 0.12f);
            Tweener.Add(o, 0.35f, 0.05f, k => topRt.anchoredPosition = Vector2.LerpUnclamped(topHome + new Vector2(w, 0), topHome, k), Ease.OutCubic, null);
            Tweener.Add(o, 0.35f, 0.15f, k => botRt.anchoredPosition = Vector2.LerpUnclamped(botHome - new Vector2(w, 0), botHome, k), Ease.OutCubic, null);
            Tweener.Add(o, 0.3f, 0.45f, k => slash.rectTransform.localScale = new Vector3(k, 1f - k * 0.6f, 1f), Ease.OutCubic, null);
            UI.TweenScale(vs.transform, Vector3.one * 3f, Vector3.one, 0.28f, Ease.OutBack, 0.5f);
            Tweener.Add(o, 0.5f, 0.55f, k => flash.color = new Color(1f, 0.85f, 0.4f, 0.8f * (1f - k)), Ease.OutCubic, () =>
            {
                Fx.Shake(0.25f, 0.3f);
                Haptics.Medium();
            });
            // leave
            Tweener.Add(o, 0.3f, hold * HoldScale, k =>
            {
                topRt.anchoredPosition = Vector2.LerpUnclamped(topHome, topHome - new Vector2(w, 0), k);
                botRt.anchoredPosition = Vector2.LerpUnclamped(botHome, botHome + new Vector2(w, 0), k);
                group.alpha = 1f - k;
            }, Ease.InCubic, () => { if (o) Object.Destroy(root.name == "vsTeaser" ? root.gameObject : o.gameObject); });
            if (!string.IsNullOrEmpty(footer)) dim.gameObject.AddComponent<Button>().onClick.AddListener(() => { if (o) Object.Destroy(root.gameObject); });
        }

        static Image Band(RectTransform o, Color a, Color b, float anchorY, int dir, out RectTransform content)
        {
            var band = UI.Img(o, SpriteFactory.Gradient(a, b), Color.white, dir > 0 ? "enemyBand" : "godBand");
            band.rectTransform.Place(new Vector2(0.5f, anchorY), Vector2.zero, new Vector2(1500, 620));
            band.rectTransform.localRotation = Quaternion.Euler(0, 0, 8f);
            var edge = UI.Img(band.transform, SpriteFactory.Solid, Palette.Gold, "edge");
            edge.rectTransform.HBand(dir > 0 ? 0 : 1, 0, 12, 0, 0, dir > 0 ? 0 : 1);
            var edge2 = UI.Img(band.transform, SpriteFactory.Solid, new Color(0, 0, 0, 0.5f), "edge2");
            edge2.rectTransform.HBand(dir > 0 ? 1 : 0, 0, 8, 0, 0, dir > 0 ? 1 : 0);
            // counter-rotate the content so art and names stay level
            content = UI.Rect(band.transform, "content");
            content.Stretch(210, 0, 210, 0);
            content.localRotation = Quaternion.Euler(0, 0, -8f);
            return band;
        }

        static void GodArt(RectTransform box, GodDefinition g, float size, bool rival)
        {
            var sel = GodSelectionArt.Load(g.visual.animSet);
            if (sel != null && sel.portrait != null)
            {
                // painted selection portrait (Hades): cover the box, keep the face in view
                var mask = UI.Img(box, SpriteFactory.UIRound(40, 0), Color.white, "mask");
                mask.rectTransform.Stretch();
                mask.gameObject.AddComponent<Mask>().showMaskGraphic = false;
                var r = sel.portrait.rect;
                float h = size * r.height / r.width;
                var img = UI.Img(mask.rectTransform, sel.portrait, Color.white, "selectionPortrait");
                img.rectTransform.anchorMin = img.rectTransform.anchorMax = new Vector2(0.5f, 1f);
                img.rectTransform.pivot = new Vector2(0.5f, 1f);
                img.rectTransform.sizeDelta = new Vector2(size, h);
                img.rectTransform.anchoredPosition = new Vector2(0, Mathf.Max(0f, h * sel.focusFromTop * 0.5f - box.rect.height * 0.5f));
                if (rival) img.rectTransform.localScale = new Vector3(-1, 1, 1);
                var rim = UI.Img(box, SpriteFactory.UIRound(40, 3), Palette.Gold, "rim");
                rim.rectTransform.Stretch();
                return;
            }
            var set = SpriteAnimSet.Load(g.visual.animSet);
            if (set != null && set.portrait != null)
            {
                var mask = UI.Img(box, SpriteFactory.UIRound(40, 0), Color.white, "mask");
                mask.rectTransform.Stretch();
                mask.gameObject.AddComponent<Mask>().showMaskGraphic = false;
                var img = EpicPortrait.Create(mask.rectTransform, set, new Vector2(size, size * set.portrait.rect.height / set.portrait.rect.width));
                img.rectTransform.anchorMin = img.rectTransform.anchorMax = new Vector2(0.5f, 1f);
                img.rectTransform.pivot = new Vector2(0.5f, 1f);
                img.rectTransform.anchoredPosition = Vector2.zero;
                var rim = UI.Img(box, SpriteFactory.UIRound(40, 3), Palette.Gold, "rim");
                rim.rectTransform.Stretch();
                if (rival) img.rectTransform.localScale = new Vector3(-1, 1, 1);
            }
            else PortraitView.Create(box, g.visual, g.visual.glow, true, size * 0.85f).GetComponent<RectTransform>().Stretch();
        }
    }
}
