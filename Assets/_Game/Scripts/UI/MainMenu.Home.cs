using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace OneGodArmy
{
    public partial class MainMenu
    {
        void BuildHome(RectTransform p)
        {
            var g = Profile.SelectedGodDef;
            var gp = Profile.God(g.id);
            var cfg = Profile.Cfg;

            // God showcase
            var stage = UI.Rect(p, "showcase");
            stage.Place(new Vector2(0.5f, 0.53f), new Vector2(0, 0), new Vector2(900, 900));
            var halo = UI.Img(stage, SpriteFactory.Glow, g.visual.glow.WithAlpha(0.8f), "halo");
            halo.rectTransform.Place(new Vector2(0.5f, 0.45f), Vector2.zero, new Vector2(900, 900));
            UIAnimator.On(halo).pulse = 0.06f;
            var ring = UI.Img(stage, SpriteFactory.RingSprite, g.accentColor.WithAlpha(0.5f), "ring");
            ring.rectTransform.Place(new Vector2(0.5f, 0.45f), Vector2.zero, new Vector2(640, 640));
            UIAnimator.On(ring).spin = -10f;
            var pedestal = UI.Img(stage, SpriteFactory.Shaded(SpriteFactory.Shape.Circle), new Color(0.92f, 0.88f, 0.78f), "pedestal");
            pedestal.rectTransform.Place(new Vector2(0.5f, 0.12f), Vector2.zero, new Vector2(520, 150));
            var pedRim = UI.Img(stage, SpriteFactory.RingSprite, Palette.Gold, "pedRim");
            pedRim.rectTransform.Place(new Vector2(0.5f, 0.12f), Vector2.zero, new Vector2(540, 160));
            var v = g.visual.Clone();
            if (Profile.Stage(gp) >= EvolutionStage.Ascended) v.wings = true;
            GodAura.AddToUI(stage, new Vector2(0.5f, 0.12f), 540, Profile.Stage(gp), g.visual.glow);
            var portrait = PortraitView.Create(stage, v, g.visual.glow, true, 540);
            portrait.GetComponent<RectTransform>().Place(new Vector2(0.5f, 0.12f), new Vector2(0, 10), new Vector2(540, 540), new Vector2(0.5f, 0f));
            UIAnimator.On(portrait).bob = 12f;
            var tap = portrait.gameObject.AddComponent<Button>();
            tap.transition = Selectable.Transition.None;
            var tapImg = portrait.gameObject.AddComponent<Image>();
            tapImg.color = new Color(0, 0, 0, 0);
            tap.onClick.AddListener(() =>
            {
                UI.TweenScale(portrait.transform, Vector3.one * 1.12f, Vector3.one, 0.4f, Ease.OutElastic);
                Toaster.Show($"\"{g.lore}\"");
            });

            // Name plate
            var name = UI.Text(p, g.displayName, 130, Color.white, true);
            name.rectTransform.HBand(1, -40, 150, 0, 0, 1f);
            name.Gradient(Color.Lerp(g.accentColor, Color.white, 0.7f), g.accentColor);
            var title = UI.Text(p, g.title.ToUpperInvariant(), 40, Palette.TextLight, false);
            title.rectTransform.HBand(1, -180, 50, 0, 0, 1f);

            var evo = Profile.Stage(gp);
            var info = UI.Panel(p, new Color(0.05f, 0.07f, 0.16f, 0.85f), "info");
            info.rectTransform.Place(new Vector2(0.5f, 1f), new Vector2(0, -300), new Vector2(720, 120));
            var lvl = UI.Text(info.transform, $"LEVEL {gp.level}  •  {cfg.evolutionNames[(int)evo].ToUpperInvariant()}", 38, Palette.Gold, true);
            lvl.rectTransform.HBand(1, -8, 50, 10, 10, 1f);
            var xpBar = UI.Bar(info.transform, g.accentColor, 640, 40);
            xpBar.GetComponent<RectTransform>().Place(new Vector2(0.5f, 0), new Vector2(0, 32), new Vector2(640, 40));
            int need = cfg.GodXpForLevel(gp.level);
            xpBar.Set((float)gp.xp / need, gp.level >= cfg.maxGodLevel ? "MAX" : $"XP {gp.xp}/{need}" + (gp.xp >= need ? "  - LEVEL UP READY!" : ""));

            // Campaign progress + battle button
            int world = Profile.Data.selectedWorld;
            if (!Profile.WorldUnlocked(world)) world = 0;
            var wdef = GameDatabase.Instance.World(world);
            int stageIdx = Profile.CurrentStage(world);
            var prog = UI.Rect(p, "campaign");
            prog.HBand(0, 360, 90, 100, 100, 0f);
            var progBack = UI.Img(prog, SpriteFactory.UIRound(30, 0), new Color(0, 0, 0, 0.45f), "back", true);
            progBack.rectTransform.Stretch();
            var progBtn = progBack.gameObject.AddComponent<Button>();
            progBtn.onClick.AddListener(() => Popups.CampaignMap(this));
            var progText = UI.Text(prog, $"{wdef.displayName.ToUpperInvariant()}  {world + 1}-{stageIdx + 1}   {Profile.TotalStars()} STARS   MAP >", 38, Color.white, true);
            progText.rectTransform.Stretch(10, 4, 10, 40);
            int powerNeed = CombatPower.Recommended(world, stageIdx), powerHave = CombatPower.Player();
            var power = UI.Text(prog, $"RECOMMENDED POWER {powerNeed}     YOUR POWER {powerHave}", 27, CombatPower.Rating(powerHave, powerNeed), true);
            power.rectTransform.Stretch(10, 50, 10, 6);

            var battle = UI.Button(p, "BATTLE", Palette.ButtonOrange, () =>
            {
                Profile.Data.selectedWorld = world;
                App.StartBattle(BattleSetup.Campaign(world, stageIdx));
            }, 560, 190, 110);
            battle.GetComponent<RectTransform>().Place(new Vector2(0.5f, 0), new Vector2(0, 240), new Vector2(560, 190));
            var bglow = UI.Img(battle.transform, SpriteFactory.Glow, new Color(1f, 0.7f, 0.2f, 0.6f), "glow");
            bglow.rectTransform.Stretch(-80, -80, -80, -80);
            bglow.transform.SetAsFirstSibling();
            UIAnimator.On(battle).pulse = 0.035f;
            var label = battle.transform.Find("label").GetComponent<TextMeshProUGUI>();
            label.Gradient(Color.white, new Color(1f, 0.92f, 0.6f));

            // Modes row
            var modes = UI.Rect(p, "modes");
            modes.HBand(0, 10, 120, 24, 24, 0f);
            var hl = modes.gameObject.AddComponent<HorizontalLayoutGroup>();
            hl.spacing = 14; hl.childControlWidth = true; hl.childForceExpandWidth = true; hl.childControlHeight = true;
            UI.Button(modes, "ENDLESS", Palette.ButtonPurple, () => Popups.Endless(this), 0, 110, 36);
            UI.Button(modes, "TITAN HUNT", Palette.ButtonRed, () => Popups.TitanHunt(this), 0, 110, 36);
            UI.Button(modes, "TOWER", Palette.ButtonBlue, () => App.StartBattle(BattleSetup.Tower(Profile.Data.towerFloor)), 0, 110, 36);
            UI.Button(modes, "DUNGEON", new Color(0.1f, 0.55f, 0.45f), () => App.StartBattle(BattleSetup.Dungeon()), 0, 110, 36);
            UI.Button(modes, "GOD vs GOD", Palette.ButtonGray, () => Toaster.Show("God vs God PvP arrives with online play"), 0, 110, 36);

            // Side buttons
            SideButton(p, new Vector2(0, 0.62f), "CHESTS", Palette.ButtonOrange, Profile.Data.chestInventory.Count, () => Popups.ChestInventory(this));
            SideButton(p, new Vector2(0, 0.5f), "QUESTS", Palette.ButtonBlue, Profile.ActiveQuests().Count(q => !q.prog.claimed && q.prog.progress >= q.spec.target), () => Popups.Quests(this));
            SideButton(p, new Vector2(1, 0.62f), "TEMPLE", Palette.ButtonPurple, Profile.TemplePending() > 0 ? 1 : 0, () => Popups.Temple(this));
            SideButton(p, new Vector2(0, 0.38f), "BOSS", Palette.ButtonRed, Profile.Data.dailyBossWon == BattleSetup.DailyKey ? 0 : 1, () => Popups.DailyBoss(this));
            SideButton(p, new Vector2(1, 0.74f), "MISSIONS", new Color(0.1f, 0.55f, 0.45f), Expeditions.ReadyCount + Expeditions.IdleCount, () => ExpeditionUI.Open(this));
            SideButton(p, new Vector2(1, 0.38f), "GEAR", Palette.ButtonBlue, Profile.Data.gearNew, () => GearUI.Inventory(this));
            SideButton(p, new Vector2(1, 0.5f), "DAILY", Palette.ButtonGreen, Profile.Data.loginClaimedToday ? 0 : 1, () => Popups.DailyLogin(this));
            refreshables[2] = () => { };
        }

        void SideButton(RectTransform p, Vector2 anchor, string label, Color c, int badge, System.Action onClick)
        {
            var b = UI.Button(p, label, c, onClick, 170, 130, 32);
            var rt = b.GetComponent<RectTransform>();
            rt.Place(anchor, new Vector2(anchor.x < 0.5f ? 105 : -105, 0), new Vector2(170, 130));
            var lbl = b.transform.Find("label").GetComponent<RectTransform>();
            lbl.Stretch(6, 80, 6, 10);
            var icon = UI.Rect(b.transform, "icon");
            icon.Stretch(50, 14, 50, 50);
            switch (label)
            {
                case "CHESTS": UI.Icon(icon, Currency.Gold, 60).Stretch(); break;
                case "QUESTS": UI.Img(icon, SpriteFactory.Shaded(SpriteFactory.Shape.Box), new Color(0.95f, 0.9f, 0.75f), "scroll").rectTransform.Stretch(4, 0, 4, 0); break;
                case "BOSS":
                {
                    UI.Img(icon, SpriteFactory.Shaded(SpriteFactory.Shape.Circle), new Color(0.95f, 0.9f, 0.85f), "skull").rectTransform.Stretch(6, 0, 6, 6);
                    for (int e = -1; e <= 1; e += 2)
                        UI.Img(icon, SpriteFactory.Shaded(SpriteFactory.Shape.Circle, 0f), new Color(0.25f, 0.05f, 0.08f), "eye").rectTransform.Place(new Vector2(0.5f, 0.5f), new Vector2(e * 11, 2), new Vector2(18, 20));
                    break;
                }
                case "GEAR": { var gi = UI.Img(icon, BlessingIcons.Gear(GearSlot.Helmet, 0), Color.white, "helm"); gi.rectTransform.Stretch(-6, -6, -6, -2); gi.preserveAspect = true; break; }
                case "MISSIONS": { var mi = UI.Img(icon, BlessingIcons.For(BlessingEffect.MoveSpeedPct), Color.white, "boot"); mi.rectTransform.Stretch(-6, -6, -6, -2); mi.preserveAspect = true; break; }
                case "TEMPLE": UI.Img(icon, SpriteFactory.Shaded(SpriteFactory.Shape.Triangle), Color.white, "roof").rectTransform.Stretch(); break;
                default: UI.Icon(icon, Currency.Crystals, 60).Stretch(); break;
            }
            if (badge > 0)
            {
                var dot = UI.Img(b.transform, SpriteFactory.Shaded(SpriteFactory.Shape.Circle), Palette.ButtonRed, "badge");
                dot.rectTransform.Place(new Vector2(1, 1), new Vector2(-8, -8), new Vector2(54, 54));
                var t = UI.Text(dot.transform, badge > 9 ? "9+" : badge.ToString(), 32, Color.white, true);
                t.rectTransform.Stretch();
                UIAnimator.On(dot).pulse = 0.1f;
            }
        }
    }
}
