using TMPro;
using UnityEngine;

namespace OneGodArmy
{
    /// <summary>Talent tree popup for the selected god: three branches, four talents each, tap to learn.</summary>
    public static class TalentUI
    {
        public static void Open(MainMenu m)
        {
            var god = Profile.SelectedGodDef;
            var p = Popup.Open(m.canvas.transform, god.displayName.ToUpper() + " TALENTS", 1000, 1640, new Color(0.11f, 0.12f, 0.22f));
            p.onClose += m.Rebuild;
            var content = UI.Rect(p.body, "content");
            content.Stretch();
            Fill(content, god.id);
        }

        static void Fill(RectTransform c, GodId god)
        {
            c.Clear();
            var t = Talents.Instance;
            int free = t.PointsAvailable(god);
            var pts = UI.Text(c, $"POINTS <color=#FFD54A>{free}</color>  <size=70%><color=#A9B4D6>1 point for every {Profile.SelectedGodDef.displayName} level</color></size>", 44, Color.white, true, TextAlignmentOptions.Left);
            pts.rectTransform.HBand(1, -130, 80, 50, 260, 1f);
            if (free > 0) UIAnimator.On(pts).pulse = 0.03f;
            var reset = UI.Button(c, "RESET", Palette.ButtonGray, () => { t.Reset(god); Fill(c, god); }, 200, 80, 36);
            reset.GetComponent<RectTransform>().Place(new Vector2(1, 1), new Vector2(-150, -170), new Vector2(200, 80));
            if (t.Spent(god) == 0) reset.SetInteractable(false, Palette.ButtonGray);

            for (int b = 0; b < 3; b++)
            {
                float x = (b - 1) * 310f;
                var col = Talents.BranchColors[b];
                var head = UI.Img(c, SpriteFactory.UIRound(24, 1), col, "branch" + b);
                head.rectTransform.Place(new Vector2(0.5f, 1), new Vector2(x, -255), new Vector2(290, 80));
                UI.Text(head.transform, $"{Talents.BranchNames[b]}  <size=70%>{t.SpentInBranch(god, b)}</size>", 40, Color.white, true).rectTransform.Stretch(6, 4, 6, 8);
                // the branch line behind the talents
                var line = UI.Img(c, SpriteFactory.Solid, col.WithAlpha(0.45f), "line" + b);
                line.rectTransform.Place(new Vector2(0.5f, 1), new Vector2(x, -880), new Vector2(10, 1080));
            }

            foreach (var n in Talents.Nodes)
            {
                float x = (n.branch - 1) * 310f, y = -470 - n.tier * 300f;
                Tile(c, god, n, new Vector2(x, y));
            }
        }

        static void Tile(RectTransform c, GodId god, Talents.Node n, Vector2 pos)
        {
            var t = Talents.Instance;
            int rank = t.Rank(god, n.id);
            bool open = t.IsOpen(god, n), can = t.CanLearn(god, n), max = rank >= n.maxRank;
            var col = Talents.BranchColors[n.branch];
            var tile = UI.Img(c, SpriteFactory.UIRound(26, 2), open ? Color.Lerp(Palette.PanelDark, col, 0.35f) : new Color(0.16f, 0.17f, 0.24f), "talent_" + n.id, true);
            tile.rectTransform.Place(new Vector2(0.5f, 1), pos, new Vector2(280, 270));
            var rim = UI.Img(tile.transform, SpriteFactory.UIRound(26, 3), max ? Palette.Gold : open ? col.Lerp(Color.white, 0.3f) : new Color(0.3f, 0.3f, 0.4f), "rim");
            rim.rectTransform.Stretch();
            var icon = UI.Img(tile.transform, BlessingIcons.For(n.icon), open ? Color.white : new Color(0.45f, 0.45f, 0.55f), "icon");
            icon.preserveAspect = true;
            icon.rectTransform.Place(new Vector2(0.5f, 1), new Vector2(0, -12), new Vector2(110, 110), new Vector2(0.5f, 1));
            var name = UI.Text(tile.transform, n.name.ToUpper(), 30, open ? Color.white : new Color(0.6f, 0.6f, 0.7f), true);
            name.rectTransform.HBand(1, -125, 40, 8, 8, 1f);
            name.enableAutoSizing = true; name.fontSizeMin = 18; name.fontSizeMax = 30;
            string desc = open ? Talents.Describe(n, rank) : $"Spend {n.tier * Talents.PointsPerTier} in {Talents.BranchNames[n.branch]}";
            var d = UI.Text(tile.transform, desc, 24, open ? new Color(0.6f, 1f, 0.65f) : new Color(0.6f, 0.6f, 0.7f), false);
            d.rectTransform.HBand(1, -165, 56, 10, 10, 1f);
            d.enableAutoSizing = true; d.fontSizeMin = 16; d.fontSizeMax = 24;
            var r = UI.Text(tile.transform, $"{rank}/{n.maxRank}", 32, max ? Palette.Gold : Color.white, true);
            r.rectTransform.HBand(0, 8, 44, 10, 10, 0f);
            if (can)
            {
                var plus = UI.Img(tile.transform, SpriteFactory.Shaded(SpriteFactory.Shape.Circle), Palette.ButtonGreen, "plus");
                plus.rectTransform.Place(new Vector2(1, 1), new Vector2(-10, -10), new Vector2(64, 64), new Vector2(1, 1));
                UI.Text(plus.transform, "+", 52, Color.white, true).rectTransform.Stretch(0, 0, 0, 6);
                UIAnimator.On(plus).pulse = 0.08f;
            }
            var btn = tile.gameObject.AddComponent<UnityEngine.UI.Button>();
            btn.onClick.AddListener(() =>
            {
                if (t.Learn(god, n.id))
                {
                    Fx.Shake(0.02f);
                    Fill(c, god);
                }
                else if (!open) Toaster.Show($"Spend {n.tier * Talents.PointsPerTier} points in {Talents.BranchNames[n.branch]} first");
                else if (max) Toaster.Show("Talent at its highest rank");
                else Toaster.Show("No points: level up your god for more");
            });
        }
    }
}
