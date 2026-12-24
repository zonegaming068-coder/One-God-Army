using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace OneGodArmy
{
    /// <summary>Equipment screens: the god with six slots and the bag, and the item card (equip, upgrade, merge).</summary>
    public static class GearUI
    {
        static readonly GearSlot[] LeftSlots = { GearSlot.Weapon, GearSlot.Helmet, GearSlot.Armor };
        static readonly GearSlot[] RightSlots = { GearSlot.Amulet, GearSlot.Ring, GearSlot.Relic };

        /// <summary>Square item tile: rarity frame, painted icon, level. A null item draws an empty slot.</summary>
        public static RectTransform Tile(Transform parent, GearItem g, float size, System.Action onClick, GearSlot? emptySlot = null)
        {
            var rc = g != null ? Palette.Of(g.rarity) : new Color(0.3f, 0.33f, 0.45f);
            var frame = UI.Img(parent, SpriteFactory.UIRound(Mathf.RoundToInt(size * 0.16f), 1), rc, "gear", onClick != null);
            var rt = frame.rectTransform;
            rt.sizeDelta = new Vector2(size, size);
            var inner = UI.Img(frame.transform, SpriteFactory.UIRound(Mathf.RoundToInt(size * 0.13f), 2), g != null ? Color.Lerp(new Color(0.12f, 0.13f, 0.24f), rc, 0.35f) : new Color(0.08f, 0.09f, 0.16f), "inner");
            inner.rectTransform.Stretch(size * 0.06f, size * 0.06f, size * 0.06f, size * 0.06f);
            if (g != null)
            {
                var icon = UI.Img(frame.transform, BlessingIcons.Gear(g.slot, g.design), Color.white, "icon");
                icon.rectTransform.Stretch(size * 0.1f, size * 0.08f, size * 0.1f, size * 0.12f);
                icon.preserveAspect = true;
                var lv = UI.Text(frame.transform, "LV" + g.level, size * 0.2f, Color.white, true, TextAlignmentOptions.BottomRight);
                lv.rectTransform.Stretch(4, 4, size * 0.08f, size * 0.04f);
                if (Gear.IsUnique(g))
                {
                    var rays = UI.Img(frame.transform, SpriteFactory.Glow, new Color(1f, 0.85f, 0.3f, 0.45f), "uniqueGlow");
                    rays.rectTransform.Stretch(-size * 0.1f, -size * 0.1f, -size * 0.1f, -size * 0.1f);
                    rays.transform.SetSiblingIndex(1);
                    var star = UI.Img(frame.transform, BlessingIcons.Ui(BlessingIcons.UiIcon.Star), Color.white, "unique");
                    star.rectTransform.Place(new Vector2(1, 1), new Vector2(-size * 0.14f, -size * 0.14f), Vector2.one * size * 0.26f);
                    UIAnimator.On(star).spin = 30f;
                }
                if (Gear.IsEquipped(g))
                {
                    var e = UI.Img(frame.transform, SpriteFactory.Shaded(SpriteFactory.Shape.Circle), Palette.Positive, "equipped");
                    e.rectTransform.Place(new Vector2(0, 1), new Vector2(size * 0.14f, -size * 0.14f), Vector2.one * size * 0.22f);
                    UI.Text(e.transform, "E", size * 0.15f, Color.white, true).rectTransform.Stretch();
                }
            }
            else if (emptySlot.HasValue)
            {
                var icon = UI.Img(frame.transform, BlessingIcons.Gear(emptySlot.Value, 0), new Color(1, 1, 1, 0.18f), "ghost");
                icon.rectTransform.Stretch(size * 0.18f, size * 0.15f, size * 0.18f, size * 0.25f);
                icon.preserveAspect = true;
                var t = UI.Text(frame.transform, Gear.SlotName(emptySlot.Value), size * 0.14f, Palette.TextDim, true);
                t.rectTransform.HBand(0, 4, size * 0.22f, 2, 2, 0f);
            }
            if (onClick != null)
            {
                var b = frame.gameObject.AddComponent<Button>();
                b.transition = Selectable.Transition.None;
                b.onClick.AddListener(() => { UI.TweenScale(rt, Vector3.one * 0.9f, Vector3.one, 0.2f, Ease.OutBack); onClick(); });
            }
            return rt;
        }

        // ------------------------------------------------------------ inventory

        public static void Inventory(MainMenu m, float scroll = 1f)
        {
            Gear.EnsureSave();
            Profile.Data.gearNew = 0;
            var god = GameDatabase.Instance.God(Profile.Data.selectedGod);
            var p = Popup.Open(m.canvas.transform, "EQUIPMENT", 1000, 1720, new Color(0.13f, 0.12f, 0.26f));
            p.onClose += m.Rebuild;
            var b = p.body;

            // god in the middle, slots around
            var stage = UI.Rect(b, "stage");
            stage.Place(new Vector2(0.5f, 1), new Vector2(0, -470), new Vector2(940, 660));
            var glow = UI.Img(stage, SpriteFactory.Glow, god.accentColor.WithAlpha(0.5f), "glow");
            glow.rectTransform.Place(new Vector2(0.5f, 0.5f), new Vector2(0, 20), new Vector2(560, 560));
            GodAura.AddToUI(stage, new Vector2(0.5f, 0.08f), 360, Profile.Stage(Profile.God(god.id)), god.visual.glow);
            var pv = PortraitView.Create(stage, god.visual.Clone(), god.visual.glow, true, 380);
            pv.GetComponent<RectTransform>().Place(new Vector2(0.5f, 0.08f), Vector2.zero, new Vector2(380, 380), new Vector2(0.5f, 0f));
            UIAnimator.On(pv).bob = 8f;
            for (int i = 0; i < 3; i++)
            {
                SlotTile(m, p, stage, LeftSlots[i], new Vector2(0, 1), new Vector2(110, -110 - i * 215));
                SlotTile(m, p, stage, RightSlots[i], new Vector2(1, 1), new Vector2(-110, -110 - i * 215));
            }

            // bonuses
            string Bonus(GearStat s) { float v = Gear.Bonus(s) * 100f; return v > 0 ? $"<color=#4ADE80>+{v:0.#}%</color> {Gear.StatName(s)}" : null; }
            var lines = new[] { GearStat.GodDamage, GearStat.GodHealth, GearStat.ArmyDamage, GearStat.ArmyHealth, GearStat.ManaRegen, GearStat.GodCrit, GearStat.GodAttackSpeed, GearStat.Gold }
                .Select(Bonus).Where(x => x != null).ToList();
            var sum = UI.Text(b, lines.Count == 0 ? "Win chests and bosses to find equipment" : string.Join("   ", lines), 28, Palette.TextLight, false);
            sum.rectTransform.HBand(1, -800, 96, 30, 30, 1f);
            sum.enableAutoSizing = true; sum.fontSizeMax = 28; sum.fontSizeMin = 16;

            // bag
            var items = Profile.Data.gear.OrderByDescending(x => x.rarity).ThenBy(x => x.slot).ThenByDescending(Gear.Score).ToList();
            UI.Text(b, $"BAG  ({items.Count})", 40, Palette.Gold, true, TextAlignmentOptions.Left).rectTransform.HBand(1, -902, 56, 50, 50, 1f);
            var holder = UI.Rect(b, "bag");
            holder.Stretch(30, 960, 30, 30);
            var content = UI.ScrollList(holder, out var sr, 14, new RectOffset(6, 6, 6, 20));
            sr.GetComponent<RectTransform>().Stretch();
            const int cols = 5;
            const float size = 166;
            for (int i = 0; i < items.Count; i += cols)
            {
                var row = UI.Row(content, size);
                for (int c = 0; c < cols && i + c < items.Count; c++)
                {
                    var g = items[i + c];
                    var t = Tile(row, g, size, () => { p.Close(); Item(m, g); });
                    t.Place(new Vector2(0, 0.5f), new Vector2(size / 2 + c * (size + 16), 0), Vector2.one * size);
                    if (Gear.CanMerge(g))
                    {
                        var dot = UI.Img(t, SpriteFactory.Shaded(SpriteFactory.Shape.Circle), Palette.ButtonOrange, "merge");
                        dot.rectTransform.Place(new Vector2(1, 1), new Vector2(-14, -14), new Vector2(40, 40));
                        UI.Text(dot.transform, "3", 26, Color.white, true).rectTransform.Stretch();
                        UIAnimator.On(dot).pulse = 0.1f;
                    }
                }
            }
            if (items.Count == 0) UI.Text(UI.Row(content, 200), "Empty. Equipment drops from chests, the Daily Boss, Titan Hunt and long Endless runs.", 30, Palette.TextDim, false).rectTransform.Stretch(20, 0, 20, 0);
            Canvas.ForceUpdateCanvases();
            sr.verticalNormalizedPosition = scroll;
        }

        static void SlotTile(MainMenu m, Popup p, RectTransform stage, GearSlot s, Vector2 anchor, Vector2 pos)
        {
            var g = Gear.Equipped(s);
            var t = Tile(stage, g, 190, () =>
            {
                if (g != null) { p.Close(); Item(m, g); return; }
                var best = Profile.Data.gear.Where(x => x.slot == s).OrderByDescending(Gear.Score).FirstOrDefault();
                if (best == null) { Toaster.Show($"No {s.ToString().ToLower()} yet"); return; }
                Gear.Equip(best); p.Close(); Inventory(m);
            }, s);
            t.Place(anchor, pos, Vector2.one * 190);
        }

        // ------------------------------------------------------------ item card

        public static void Item(MainMenu m, GearItem g)
        {
            var rc = Palette.Of(g.rarity);
            var p = Popup.Open(m.canvas.transform, Gear.SlotName(g.slot), 900, 1500, Color.Lerp(new Color(0.13f, 0.12f, 0.26f), rc, 0.15f));
            bool reopen = true;
            p.onClose += () => { if (reopen) Inventory(m); };
            var b = p.body;
            var glow = UI.Img(b, SpriteFactory.Glow, rc.WithAlpha(0.55f), "glow");
            glow.rectTransform.Place(new Vector2(0.5f, 1), new Vector2(0, -330), new Vector2(520, 520));
            UIAnimator.On(glow).pulse = 0.06f;
            var tile = Tile(b, g, 300, null);
            tile.Place(new Vector2(0.5f, 1), new Vector2(0, -330), Vector2.one * 300);
            UIAnimator.On(tile).bob = 6f;
            var name = UI.Text(b, Gear.Name(g).ToUpperInvariant(), 64, Color.white, true);
            name.rectTransform.HBand(1, -520, 80, 30, 30, 1f);
            name.Gradient(Color.Lerp(rc, Color.white, 0.6f), rc);
            UI.Text(b, $"{Palette.Name(g.rarity)}   •   LEVEL {g.level}/{Gear.MaxLevel(g.rarity)}", 34, rc, true).rectTransform.HBand(1, -600, 50, 30, 30, 1f);
            string stats = Gear.Line(Gear.DesignOf(g).main, Gear.MainValue(g));
            if (Gear.HasSub(g)) stats += "\n" + Gear.Line(Gear.SubStat(g), Gear.SubValue(g));
            else stats += "\n<size=70%><color=#A9B4D6>Epic and higher items get a second stat</color></size>";
            var st = UI.Text(b, stats, 44, Palette.Positive, true);
            st.rectTransform.HBand(1, -660, 120, 40, 40, 1f);
            string extra;
            if (Gear.IsUnique(g))
            {
                var u = Gear.UniqueOf(g);
                extra = $"<color=#FFD54A>BOSS POWER: {u.power}</color>\n<size=80%><color=#A9B4D6>Dropped by {u.boss}</color></size>";
            }
            else
            {
                int set = Mathf.Clamp(g.design, 0, 2), worn = Gear.SetWorn(set);
                extra = $"<color=#FFD54A>{Gear.SetNames[set].ToUpper()} SET</color>  ({worn}/6 worn)";
                for (int k = 0; k < Gear.SetSteps.Length; k++)
                    extra += $"\n<color={(worn >= Gear.SetSteps[k] ? "#4ADE80" : "#7C86A8")}>{Gear.SetSteps[k]} pieces: {Gear.SetText(set, k)}</color>";
            }
            var ex = UI.Text(b, extra, 32, Palette.TextLight, false);
            ex.rectTransform.HBand(1, -790, 190, 40, 40, 1f);

            bool equipped = Gear.IsEquipped(g);
            var eq = UI.Button(b, equipped ? "UNEQUIP" : "EQUIP", equipped ? Palette.ButtonGray : Palette.ButtonGreen, () =>
            {
                if (Gear.IsEquipped(g)) Gear.Unequip(g.slot); else Gear.Equip(g);
                p.Close();
            }, 380, 120, 46);
            eq.GetComponent<RectTransform>().Place(new Vector2(0.5f, 0), new Vector2(-200, 380), new Vector2(380, 120));

            bool max = g.level >= Gear.MaxLevel(g.rarity);
            var up = UI.Button(b, max ? "MAX LEVEL" : $"UPGRADE\n<size=70%>{UI.Format(Gear.UpgradeCost(g))} Gold</size>", max ? Palette.ButtonGray : Palette.ButtonBlue, () =>
            {
                if (Gear.Upgrade(g)) { Fx.Shake(0.04f); reopen = false; p.Close(); Item(m, g); }
                else if (!max) Toaster.Show("Not enough Gold");
            }, 380, 120, 40);
            up.GetComponent<RectTransform>().Place(new Vector2(0.5f, 0), new Vector2(200, 380), new Vector2(380, 120));

            bool canMerge = Gear.CanMerge(g);
            int have = Gear.MergePartners(g).Count + 1;
            string mergeText = Gear.IsUnique(g) ? "Boss items cannot be merged" : g.rarity >= Rarity.Legendary ? "Legendary is the highest rarity"
                : $"Merge 3 {Palette.Name(g.rarity)} {g.slot.ToString().ToLower()}s ({Mathf.Min(have, 3)}/3) into 1 {Palette.Name(g.rarity + 1)}";
            UI.Text(b, mergeText, 30, Palette.TextDim, false).rectTransform.HBand(0, 215, 70, 40, 40, 0f);
            var mg = UI.Button(b, "MERGE", canMerge ? Palette.ButtonOrange : Palette.ButtonGray, () =>
            {
                if (!Gear.CanMerge(g)) { Toaster.Show("You need 3 items of this slot and rarity"); return; }
                var n = Gear.Merge(g);
                Fx.Shake(0.08f);
                Toaster.Show($"{Palette.Name(n.rarity)} {Gear.Name(n)}!");
                reopen = false; p.Close(); Item(m, n);
            }, 780, 120, 48);
            mg.GetComponent<RectTransform>().Place(new Vector2(0.5f, 0), new Vector2(0, 110), new Vector2(780, 120));
            if (canMerge) UIAnimator.On(mg.transform).pulse = 0.05f;
        }
    }
}
