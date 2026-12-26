using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace OneGodArmy
{
    /// <summary>All modal popups used by the main menu.</summary>
    public static class Popups
    {
        static Transform Root(MainMenu m) => m.canvas.transform;

        static RectTransform Scroll(Popup p, float top = 130, float bottom = 30)
        {
            var holder = UI.Rect(p.body, "content");
            holder.Stretch(20, top, 20, bottom);
            var content = UI.ScrollList(holder, out var scroll, 16, new RectOffset(10, 10, 6, 30));
            scroll.GetComponent<RectTransform>().Stretch();
            return content;
        }

        static TextMeshProUGUI Line(RectTransform content, string s, float size, Color c, float h, bool title = false, TextAlignmentOptions a = TextAlignmentOptions.Center)
        {
            var r = UI.Row(content, h);
            var t = UI.Text(r, s, size, c, title, a);
            t.rectTransform.Stretch(10, 0, 10, 0);
            return t;
        }

        // ------------------------------------------------------------ hero detail

        public static void HeroDetail(MainMenu m, HeroDefinition h)
        {
            var hp = Profile.Hero(h.id);
            var rc = Palette.Of(h.rarity);
            var p = Popup.Open(Root(m), h.displayName.ToUpperInvariant(), 980, 1500, Color.Lerp(Palette.PanelMid, rc, 0.18f));
            var b = p.body;

            var glow = UI.Img(b, SpriteFactory.Glow, rc.WithAlpha(0.6f), "glow");
            glow.rectTransform.Place(new Vector2(0.5f, 1), new Vector2(0, -380), new Vector2(620, 620));
            var pv = PortraitView.Create(b, h.visual, rc, false, 400);
            pv.GetComponent<RectTransform>().Place(new Vector2(0.5f, 1), new Vector2(0, -360), new Vector2(400, 400));
            UIAnimator.On(pv).bob = 8;

            var tag = UI.Img(b, SpriteFactory.UIRound(20, 1), rc, "rarity");
            tag.rectTransform.Place(new Vector2(0.5f, 1), new Vector2(0, -590), new Vector2(560, 64));
            UI.Text(tag.transform, $"{Palette.Name(h.rarity)}  •  {Palette.RoleName(h.role).ToUpperInvariant()}", 32, Color.white, true).rectTransform.Stretch();

            var mana = UI.Img(b, SpriteFactory.Shaded(SpriteFactory.Shape.Diamond), new Color(0.75f, 0.35f, 1f), "mana");
            mana.rectTransform.Place(new Vector2(0, 1), new Vector2(110, -230), new Vector2(120, 120));
            UI.Text(mana.transform, h.manaCost.ToString(), 64, Color.white, true).rectTransform.Stretch();

            float mult = Profile.HeroLevelMultiplier(hp.level);
            var stats = UI.Rect(b, "stats");
            stats.Place(new Vector2(0.5f, 1), new Vector2(0, -760), new Vector2(880, 230));
            string Stat(string n, string v) => $"<color=#A9B4D6>{n}</color>  {v}";
            var left = UI.Text(stats, Stat("Health", $"{h.health * mult * GameDatabase.Instance.config.balance.heroHealth:0}") + "\n" + Stat("Damage", $"{h.damage * mult:0}") + "\n" + Stat("Attack speed", $"{h.attackSpeed:0.0}/s"), 34, Color.white, false, TextAlignmentOptions.TopLeft);
            left.rectTransform.Stretch(20, 0, 450, 0);
            var right = UI.Text(stats, Stat("Range", h.range > 1.5f ? "Ranged" : "Melee") + "\n" + Stat("Units", h.unitsPerSummon.ToString()) + "\n" + Stat("Cooldown", $"{h.summonCooldown:0.#}s"), 34, Color.white, false, TextAlignmentOptions.TopLeft);
            right.rectTransform.Stretch(470, 0, 10, 0);

            var ab = UI.Panel(b, new Color(0.05f, 0.06f, 0.14f, 0.85f), "ability", false);
            ab.rectTransform.Place(new Vector2(0.5f, 1), new Vector2(0, -1010), new Vector2(880, 250));
            var at = UI.Text(ab.transform, (h.abilityName ?? "Ability").ToUpperInvariant(), 40, Palette.Gold, true, TextAlignmentOptions.TopLeft);
            at.rectTransform.Stretch(24, 16, 24, 180);
            var evo = MergePowers.Evolved(h); var div = MergePowers.Divine(h);
            string merges = (evo.Valid ? $"\n<color=#8FD8FF>2 stars:</color> {evo.name}. {evo.description}" : "") + (div.Valid ? $"\n<color=#FFD54A>3 stars:</color> {div.name}. {div.description}" : "");
            var ad = UI.Text(ab.transform, (string.IsNullOrEmpty(h.abilityDescription) ? h.description : h.abilityDescription) + merges, 30, Palette.TextLight, false, TextAlignmentOptions.TopLeft);
            ad.rectTransform.Stretch(24, 70, 24, 14);
            ad.enableAutoSizing = true; ad.fontSizeMin = 18; ad.fontSizeMax = 30;

            if (hp == null || !hp.unlocked)
            {
                var lockT = UI.Text(b, hp != null && hp.cards > 0 ? $"Collect 1 card to unlock" : "Found in chests and battle rewards", 36, Palette.TextDim, false);
                lockT.rectTransform.HBand(0, 220, 60, 30, 30, 0f);
                if (!GameDatabase.Instance.God(h.god).playable)
                    UI.Text(b, "This god's army arrives in a future update", 30, Palette.Negative, false).rectTransform.HBand(0, 150, 50, 30, 30, 0f);
                return;
            }

            var lvl = UI.Text(b, $"LEVEL {hp.level}/{Profile.Cfg.maxHeroLevel}", 44, Color.white, true);
            lvl.rectTransform.HBand(0, 330, 60, 30, 30, 0f);
            bool maxed = hp.level >= Profile.Cfg.maxHeroLevel;
            int need = Profile.CardsNeeded(hp);
            var bar = UI.Bar(b, Palette.Positive, 760, 50);
            bar.GetComponent<RectTransform>().HBand(0, 260, 50, 110, 110, 0f);
            bar.Set(maxed ? 1 : (float)hp.cards / need, maxed ? "MAX" : $"{hp.cards}/{need} cards");

            var deck = Profile.Deck(h.god);
            bool inDeck = deck.heroes.Contains(h.id);
            var dBtn = UI.Button(b, inDeck ? "REMOVE" : "ADD TO DECK", inDeck ? Palette.ButtonRed : Palette.ButtonBlue, () =>
            {
                Profile.ToggleDeck(h.god, h.id); p.Close(); m.Rebuild();
            }, 400, 130, 44);
            dBtn.GetComponent<RectTransform>().Place(new Vector2(0.5f, 0), new Vector2(-215, 110), new Vector2(400, 130));

            string upLbl = maxed ? "MAX" : $"UPGRADE {UI.Format(Profile.GoldNeeded(h, hp))}";
            var uBtn = UI.Button(b, upLbl, Profile.CanUpgradeHero(h) ? Palette.ButtonGreen : Palette.ButtonGray, () =>
            {
                if (Profile.UpgradeHero(h))
                {
                    Sfx.Play("ui_hero_upgrade");
                    Fx.Shake(0.08f);
                    UIFx.Celebrate("hero_upgrade");
                    Toaster.Show($"{h.displayName} reached level {Profile.Hero(h.id).level}!");
                    p.Close(); m.Rebuild(); HeroDetail(m, h);
                }
                else if (!maxed) { Sfx.Play("ui_error"); Toaster.Show(hp.cards < need ? "Not enough cards" : "Not enough Gold"); }
            }, 400, 130, 40);
            uBtn.GetComponent<RectTransform>().Place(new Vector2(0.5f, 0), new Vector2(215, 110), new Vector2(400, 130));
            if (Profile.CanUpgradeHero(h)) UIAnimator.On(uBtn).pulse = 0.04f;
        }

        // ------------------------------------------------------------ chest odds

        public static void ChestOdds(MainMenu m, ChestDefinition c)
        {
            var p = Popup.Open(Root(m), c.displayName.ToUpperInvariant(), 940, 900);
            var chest = ChestArt.Create(p.body, c, 220);
            chest.Place(new Vector2(0.5f, 1), new Vector2(0, -270), new Vector2(220, 220));
            var content = UI.Rect(p.body, "odds");
            content.Stretch(40, 400, 40, 40);
            string s = $"<b>{c.cardCount} hero cards</b>\n{ChestService.ProbabilityText(c)}\n\n" +
                       $"Gold {c.goldMin}-{c.goldMax}" + (c.crystalsMax > 0 ? $"   Crystals {c.crystalsMin}-{c.crystalsMax}" : "") + (c.shardsMax > 0 ? $"   Divine Shards {c.shardsMin}-{c.shardsMax}" : "") +
                       $"\n\nNo Legendary in {Profile.Cfg.legendaryPity} purchased chests guarantees one. Cards favour heroes you don't own yet.";
            var t = UI.Text(content, s, 32, Palette.TextLight, false);
            t.rectTransform.Stretch();
            t.enableAutoSizing = true; t.fontSizeMin = 20; t.fontSizeMax = 32;
        }

        // ------------------------------------------------------------ chest inventory

        public static void ChestInventory(MainMenu m)
        {
            var p = Popup.Open(Root(m), "MY CHESTS", 960, 1300);
            var inv = Profile.Data.chestInventory;
            if (inv.Count == 0)
            {
                var t = UI.Text(p.body, "No chests yet.\nWin battles and finish achievements to earn them.", 38, Palette.TextDim, false);
                t.rectTransform.Stretch(40, 140, 40, 40);
                return;
            }
            var content = Scroll(p);
            foreach (var grp in inv.GroupBy(x => x).OrderBy(x => x.Key))
            {
                var def = GameDatabase.Instance.Chest(grp.Key);
                if (def == null) continue;
                var row = UI.Row(content, 220);
                var panel = UI.Panel(row, Color.Lerp(Palette.PanelDark, def.color, 0.3f), "chest", false);
                panel.rectTransform.Stretch();
                var art = ChestArt.Create(panel.transform, def, 170);
                art.Place(new Vector2(0, 0.5f), new Vector2(120, 0), new Vector2(170, 170));
                UI.Text(panel.transform, $"{def.displayName.ToUpperInvariant()}  x{grp.Count()}", 44, Color.white, true, TextAlignmentOptions.Left).rectTransform.Stretch(230, 20, 300, 20);
                var id = grp.Key;
                var b = UI.Button(panel.transform, "OPEN", Palette.ButtonGreen, () =>
                {
                    Profile.Data.chestInventory.Remove(id);
                    var reward = ChestService.Open(def, Profile.Data.selectedGod, false);
                    p.Close();
                    ChestOpening.Show(Root(m), reward, () => m.Rebuild());
                }, 240, 110, 46);
                b.GetComponent<RectTransform>().Place(new Vector2(1, 0.5f), new Vector2(-150, 0), new Vector2(240, 110));
                UIAnimator.On(b).pulse = 0.04f;
            }
        }

        // ------------------------------------------------------------ daily login

        public static void DailyLogin(MainMenu m)
        {
            var cfg = Profile.Cfg;
            var p = Popup.Open(Root(m), "DAILY BLESSINGS", 980, 1120);
            var sub = UI.Text(p.body, Profile.Data.loginStreak == 1 ? "Login streak: 1 day" : $"Login streak: {Profile.Data.loginStreak} days", 34, Palette.TextDim, false);
            sub.rectTransform.HBand(1, -130, 50, 30, 30, 1f);
            int today = Profile.LoginDayIndex;
            bool claimed = Profile.Data.loginClaimedToday;
            for (int i = 0; i < 7; i++)
            {
                int col = i < 4 ? i : i - 4;
                int rowI = i < 4 ? 0 : 1;
                float w = i == 6 ? 420 : 200;
                float x = i == 6 ? 215 : (col - 1.5f) * 215;
                bool done = i < today || (i == today && claimed);
                bool isToday = i == today && !claimed;
                var cell = UI.Panel(p.body, done ? new Color(0.1f, 0.25f, 0.15f) : isToday ? Color.Lerp(Palette.PanelMid, Palette.GoldDark, 0.7f) : Palette.PanelDark, "day" + i, isToday);
                cell.rectTransform.Place(new Vector2(0.5f, 1), new Vector2(x, -310 - rowI * 300), new Vector2(w, 270));
                UI.Text(cell.transform, "DAY " + (i + 1), 32, isToday ? Palette.Gold : Color.white, true).rectTransform.HBand(1, -10, 46, 0, 0, 1f);
                int g = cfg.loginRewardsGold[i], c = cfg.loginRewardsCrystals[i];
                if (i == 6)
                {
                    var art = ChestArt.Create(cell.transform, GameDatabase.Instance.Chest(ChestId.Royal), 120);
                    art.Place(new Vector2(0.3f, 0.45f), Vector2.zero, new Vector2(120, 120));
                    UI.Icon(cell.transform, Currency.Crystals, 80).Place(new Vector2(0.72f, 0.5f), Vector2.zero, new Vector2(80, 80));
                    UI.Text(cell.transform, $"Royal Chest + {c}", 28, Color.white, false).rectTransform.HBand(0, 30, 40, 0, 0, 0f);
                }
                else
                {
                    var cur = g > 0 ? Currency.Gold : Currency.Crystals;
                    UI.Icon(cell.transform, cur, 90).Place(new Vector2(0.5f, 0.5f), new Vector2(0, 5), new Vector2(90, 90));
                    UI.Text(cell.transform, (g > 0 ? g : c).ToString() + (g > 0 && c > 0 ? $" +{c}" : ""), 34, Color.white, true).rectTransform.HBand(0, 28, 44, 0, 0, 0f);
                }
                if (done)
                {
                    var tick = UI.Img(cell.transform, SpriteFactory.UIRound(20, 1), Palette.ButtonGreen, "claimed");
                    tick.rectTransform.Place(new Vector2(0.5f, 0.5f), new Vector2(0, 5), new Vector2(170, 56));
                    UI.Text(tick.transform, "CLAIMED", 30, Color.white, true).rectTransform.Stretch();
                }
                if (isToday) UIAnimator.On(cell).pulse = 0.03f;
            }
            var btn = UI.Button(p.body, claimed ? "COME BACK TOMORROW" : "CLAIM", claimed ? Palette.ButtonGray : Palette.ButtonGreen, () =>
            {
                if (Profile.ClaimLogin()) { Sfx.Play("ui_reward"); Fx.Shake(0.06f); p.Close(); m.Rebuild(); m.WelcomeAfterLogin(); Toaster.Show("Daily blessing received!"); }
                else p.Close();
            }, 600, 130, 50);
            btn.GetComponent<RectTransform>().Place(new Vector2(0.5f, 0), new Vector2(0, 110), new Vector2(600, 130));
            if (!claimed && Ads.Available)
            {
                // two choices: take it, or watch an ad for double
                btn.GetComponent<RectTransform>().Place(new Vector2(0.5f, 0), new Vector2(-215, 110), new Vector2(400, 130));
                var ad = UI.Button(p.body, "AD: x2", Palette.ButtonOrange, () =>
                {
                    Ads.Rewarded(ok =>
                    {
                        if (!ok) { Toaster.Show("No ad right now. Try again later."); return; }
                        if (Profile.ClaimLogin(2)) { Fx.Shake(0.06f); p.Close(); m.Rebuild(); m.WelcomeAfterLogin(); Toaster.Show("Double daily blessing!"); }
                    });
                }, 400, 130, 50);
                ad.GetComponent<RectTransform>().Place(new Vector2(0.5f, 0), new Vector2(215, 110), new Vector2(400, 130));
                UIAnimator.On(ad).pulse = 0.04f;
            }
        }

        // ------------------------------------------------------------ profile

        public static void ProfileStats(MainMenu m)
        {
            var d = Profile.Data;
            var p = Popup.Open(Root(m), "PROFILE", 940, 1200);
            var content = Scroll(p);
            Line(content, d.playerName, 64, Color.white, 90, true);
            int need = Profile.Cfg.PlayerXpForLevel(d.playerLevel);
            Line(content, $"Player level {d.playerLevel}   •   XP {d.playerXp}/{need}", 34, Palette.Gold, 60);
            Line(content, $"Gods unlocked {d.gods.Count(g => g.unlocked)}/{GameDatabase.Instance.gods.Count}   •   Heroes {d.heroes.Count(h => h.unlocked)}/{GameDatabase.Instance.AllHeroes.Count()}", 32, Palette.TextLight, 60);
            Line(content, $"Campaign stars {Profile.TotalStars()}   •   Trophies {d.trophies}", 32, Palette.TextLight, 60);
            Line(content, $"Divine Shards {d.divineShards}   •   Essence {d.essence}", 32, Palette.TextLight, 60);
            Line(content, $"Battles {d.stats.battlesWon} won of {d.stats.battlesPlayed}", 32, Palette.TextLight, 60);
            Line(content, $"Enemies defeated {UI.Format(d.stats.enemiesKilled)}   •   Bosses {d.stats.bossesDefeated}", 32, Palette.TextLight, 60);
            Line(content, $"Chests opened {d.stats.chestsOpened}   •   Hero upgrades {d.stats.heroUpgrades}", 32, Palette.TextLight, 60);
            Line(content, $"Heroes summoned {d.stats.heroesSummoned}   •   Merges {d.stats.merges}", 32, Palette.TextLight, 60);
            AccountRow(m, content, p);
        }

        /// <summary>Account line under the profile: log out (own accounts) or log in with CrazyGames (their guests).</summary>
        static void AccountRow(MainMenu m, RectTransform content, Popup p)
        {
            if (Account.Online && Account.LoggedIn)
            {
                Line(content, "Your progress is saved to your account.", 28, Palette.TextDim, 60);
                var row = UI.Row(content, 140);
                var b = UI.Button(row, "LOG OUT", Palette.ButtonGray, () =>
                {
                    var c = Popup.Open(Root(m), "LOG OUT?", 860, 600);
                    UI.Text(c.body, $"Your progress stays in the account {Account.Name}. Log in again with the same name and password to continue.", 34, Color.white, false).rectTransform.Stretch(50, 140, 50, 200);
                    var yes = UI.Button(c.body, "LOG OUT", Palette.ButtonRed, () => { c.Close(); p.Close(); App.LogOut(); }, 320, 120, 46);
                    yes.GetComponent<RectTransform>().Place(new Vector2(0.5f, 0), new Vector2(-180, 100), new Vector2(320, 120));
                    var no = UI.Button(c.body, "STAY", Palette.ButtonGreen, c.Close, 320, 120, 46);
                    no.GetComponent<RectTransform>().Place(new Vector2(0.5f, 0), new Vector2(180, 100), new Vector2(320, 120));
                }, 420, 110, 42);
                b.GetComponent<RectTransform>().Place(new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(420, 110));
                var delRow = UI.Row(content, 120);
                var del = UI.Button(delRow, "DELETE ACCOUNT", Palette.ButtonRed, () =>
                {
                    var c = Popup.Open(Root(m), "DELETE ACCOUNT?", 860, 660);
                    var msg = UI.Text(c.body, $"This deletes the account {Account.Name} and all its progress for good. It cannot be undone.", 34, Color.white, false);
                    msg.rectTransform.Stretch(50, 140, 50, 200);
                    Button yes = null;
                    yes = UI.Button(c.body, "DELETE", Palette.ButtonRed, () =>
                    {
                        yes.interactable = false;
                        msg.text = "Deleting…";
                        App.DeleteAccount(err =>
                        {
                            if (msg == null) return;
                            msg.text = Account.Explain(err);
                            if (yes != null) yes.interactable = true;
                        });
                        // on success the game goes back to the login screen and these popups go with it
                    }, 320, 120, 46);
                    yes.GetComponent<RectTransform>().Place(new Vector2(0.5f, 0), new Vector2(-180, 100), new Vector2(320, 120));
                    var no = UI.Button(c.body, "KEEP IT", Palette.ButtonGreen, c.Close, 320, 120, 46);
                    no.GetComponent<RectTransform>().Place(new Vector2(0.5f, 0), new Vector2(180, 100), new Vector2(320, 120));
                }, 420, 100, 34);
                del.GetComponent<RectTransform>().Place(new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(420, 100));
            }
            else if (CrazyGames.IsGuest)
            {
                Line(content, "Playing as a guest. Log in to keep your progress on every device.", 28, Palette.TextDim, 60);
                var row = UI.Row(content, 140);
                var b = UI.Button(row, "LOG IN WITH CRAZYGAMES", Palette.ButtonBlue, CrazyGames.ShowLogin, 620, 110, 40);
                b.GetComponent<RectTransform>().Place(new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(620, 110));
            }
        }

        // ------------------------------------------------------------ settings

        public static void Settings(MainMenu m)
        {
            var s = Profile.Data.settings;
            var p = Popup.Open(Root(m), "SETTINGS", 940, 1350);
            var content = Scroll(p);
            Slider(content, "Music", s.music, v => { s.music = v; App.ApplySettings(); Profile.MarkDirty(); });
            Slider(content, "Sound effects", s.sfx, v => { s.sfx = v; App.ApplySettings(); Profile.MarkDirty(); });
            Toggle(content, "Haptics", s.haptics, v => s.haptics = v);
            Toggle(content, "High quality effects", s.highQualityFx, v => s.highQualityFx = v);
            Toggle(content, "Damage numbers", s.showDamageNumbers, v => s.showDamageNumbers = v);
            Toggle(content, "Quick chest opening", s.skipChestAnimations, v => s.skipChestAnimations = v);
            Line(content, Account.Online && Account.LoggedIn ? $"Logged in as {Account.Name}. Progress is saved to your account."
                : CrazyGames.Active ? "Progress is saved to your CrazyGames account." : "Progress is saved on this device automatically.", 28, Palette.TextDim, 60);
            var row = UI.Row(content, 140);
            var reset = UI.Button(row, "RESET PROGRESS", Palette.ButtonRed, () =>
            {
                var c = Popup.Open(Root(m), "ARE YOU SURE?", 860, 620, new Color(0.3f, 0.08f, 0.1f));
                UI.Text(c.body, "This deletes all gods, heroes, currencies and campaign progress. It cannot be undone.", 34, Color.white, false).rectTransform.Stretch(50, 140, 50, 200);
                var yes = UI.Button(c.body, "DELETE", Palette.ButtonRed, () => { Profile.ResetAll(); c.Close(); p.Close(); App.ReturnToMenu(); }, 320, 120, 46);
                yes.GetComponent<RectTransform>().Place(new Vector2(0.5f, 0), new Vector2(-180, 100), new Vector2(320, 120));
                var no = UI.Button(c.body, "KEEP", Palette.ButtonGreen, c.Close, 320, 120, 46);
                no.GetComponent<RectTransform>().Place(new Vector2(0.5f, 0), new Vector2(180, 100), new Vector2(320, 120));
            }, 520, 110, 42);
            reset.GetComponent<RectTransform>().Place(new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(520, 110));
            var langRow = UI.Row(content, 120);
            TMP_Text langLabel = null;
            var lang = UI.Button(langRow, "LANGUAGE: " + Loc.Names[Loc.Index], Palette.ButtonBlue, () =>
            {
                Loc.Next();
                if (langLabel != null) langLabel.text = "LANGUAGE: " + Loc.Names[Loc.Index];
            }, 520, 100, 36);
            langLabel = lang.GetComponentInChildren<TMP_Text>();
            lang.GetComponent<RectTransform>().Place(new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(520, 100));
            var privRow = UI.Row(content, 120);
            var priv = UI.Button(privRow, "PRIVACY POLICY", Palette.ButtonGray, () => Application.OpenURL(OnlineConfig.PrivacyUrl), 520, 100, 36);
            priv.GetComponent<RectTransform>().Place(new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(520, 100));
            Line(content, "One God Army  •  offline build  •  no real-money purchases", 26, Palette.TextDim, 60);
        }

        static void Slider(RectTransform content, string label, float value, System.Action<float> set)
        {
            var row = UI.Row(content, 120);
            UI.Text(row, label, 38, Color.white, true, TextAlignmentOptions.Left).rectTransform.HBand(1, 0, 50, 10, 10, 1f);
            var bar = UI.Bar(row, Palette.ButtonBlue, 820, 44);
            var rt = bar.GetComponent<RectTransform>();
            rt.HBand(0, 10, 44, 10, 10, 0f);
            bar.Set(value, Mathf.RoundToInt(value * 100) + "%");
            var hit = UI.Img(rt, SpriteFactory.Flat(SpriteFactory.Shape.Box), Color.clear, "hit", true);
            hit.rectTransform.Stretch(0, -20, 0, -20);
            var drag = hit.gameObject.AddComponent<SliderDrag>();
            drag.onValue = v => { bar.Set(v, Mathf.RoundToInt(v * 100) + "%"); set(v); };
        }

        static void Toggle(RectTransform content, string label, bool value, System.Action<bool> set)
        {
            var row = UI.Row(content, 110);
            UI.Text(row, label, 38, Color.white, true, TextAlignmentOptions.Left).rectTransform.Stretch(10, 0, 260, 0);
            bool v = value;
            Button b = null;
            b = UI.Button(row, v ? "ON" : "OFF", v ? Palette.ButtonGreen : Palette.ButtonGray, () =>
            {
                v = !v; set(v); App.ApplySettings(); Profile.MarkDirty(); Profile.Save();
                b.SetLabel(v ? "ON" : "OFF");
                b.GetComponent<Image>().color = v ? Palette.ButtonGreen : Palette.ButtonGray;
            }, 220, 96, 40);
            b.GetComponent<RectTransform>().Place(new Vector2(1, 0.5f), new Vector2(-120, 0), new Vector2(220, 96));
        }

        // ------------------------------------------------------------ campaign map

        static int mapWorld = -1;

        public static void CampaignMap(MainMenu m)
        {
            var db = GameDatabase.Instance;
            if (mapWorld < 0) mapWorld = Profile.Data.selectedWorld;
            var w = db.World(mapWorld);
            var p = Popup.Open(Root(m), "CAMPAIGN", 1000, 1700, Color.Lerp(Palette.PanelDark, w.skyBottom, 0.35f));
            BuildMap(m, p);
        }

        static void BuildMap(MainMenu m, Popup p)
        {
            var db = GameDatabase.Instance;
            var w = db.World(mapWorld);
            var area = UI.Rect(p.body, "map");
            area.Stretch(0, 120, 0, 0);
            var wp = Profile.World(mapWorld);
            bool unlocked = Profile.WorldUnlocked(mapWorld);

            var bg = UI.Img(area, SpriteFactory.Gradient(w.skyTop, w.skyBottom), Color.white, "sky");
            bg.rectTransform.Stretch(24, 10, 24, 24);
            bg.gameObject.AddComponent<RectMask2D>();

            var prev = UI.Button(area, "<", Palette.PanelLight, () => { mapWorld = Mathf.Max(0, mapWorld - 1); area.gameObject.SetActive(false); Object.Destroy(area.gameObject); BuildMap(m, p); }, 100, 110, 60, sfx: "ui_tab");
            prev.GetComponent<RectTransform>().Place(new Vector2(0, 1), new Vector2(90, -70), new Vector2(100, 110));
            prev.gameObject.SetActive(mapWorld > 0);
            var next = UI.Button(area, ">", Palette.PanelLight, () => { mapWorld = Mathf.Min(db.worlds.Count - 1, mapWorld + 1); Object.Destroy(area.gameObject); BuildMap(m, p); }, 100, 110, 60, sfx: "ui_tab");
            next.GetComponent<RectTransform>().Place(new Vector2(1, 1), new Vector2(-90, -70), new Vector2(100, 110));
            next.gameObject.SetActive(mapWorld < db.worlds.Count - 1);

            var title = UI.Text(area, $"WORLD {mapWorld + 1}: {w.displayName.ToUpperInvariant()}", 50, Color.white, true);
            title.rectTransform.HBand(1, -40, 70, 140, 140, 1f);
            title.enableAutoSizing = true; title.fontSizeMin = 28; title.fontSizeMax = 50;
            var desc = UI.Text(area, unlocked ? w.description : $"Clear {db.World(mapWorld - 1).displayName} to unlock", 28, Palette.TextLight, false);
            desc.rectTransform.HBand(1, -120, 80, 60, 60, 1f);

            // winding path of stages, bottom to top
            int n = w.stageCount;
            Vector2 Pos(int i)
            {
                float t = i / (float)(n - 1);
                float y = 120 + t * 1080;
                float x = Mathf.Sin(i * 1.15f) * 260;
                return new Vector2(x, y);
            }
            for (int i = 0; i < n - 1; i++)
            {
                var a = Pos(i); var bpos = Pos(i + 1);
                for (int k = 1; k < 5; k++)
                {
                    var dot = UI.Img(area, SpriteFactory.Circle, Color.white.WithAlpha(i < wp.stagesCleared ? 0.8f : 0.3f), "dot");
                    dot.rectTransform.Place(new Vector2(0.5f, 0), Vector2.Lerp(a, bpos, k / 5f), new Vector2(16, 16));
                }
            }
            int myPower = CombatPower.Player();
            for (int i = 0; i < n; i++)
            {
                int stage = i;
                bool boss = i == n - 1;
                bool open = unlocked && i <= wp.stagesCleared;
                bool cleared = i < wp.stagesCleared;
                Color col = !open ? Palette.ButtonGray.Mul(0.6f) : boss ? Palette.ButtonRed : cleared ? Palette.ButtonGreen : Palette.Gold;
                float size = boss ? 170 : 120;
                var node = UI.Button(area, boss ? "BOSS" : (i + 1).ToString(), col, () =>
                {
                    if (!open) { Toaster.Show("Clear the previous stage first"); return; }
                    Profile.Data.selectedWorld = mapWorld;
                    p.Close();
                    App.StartBattle(BattleSetup.Campaign(mapWorld, stage));
                }, size, size, boss ? 40 : 52, sfx: open ? "button" : "ui_locked");
                node.GetComponent<RectTransform>().Place(new Vector2(0.5f, 0), Pos(i), new Vector2(size, size));
                if (open && !cleared) UIAnimator.On(node).pulse = 0.06f;
                int need = CombatPower.Recommended(mapWorld, i);
                var pw = UI.Text(area, $"POWER {need}", 24, open ? CombatPower.Rating(myPower, need) : Palette.TextDim, true);
                pw.rectTransform.Place(new Vector2(0.5f, 0), Pos(i) + new Vector2(Pos(i).x > 0 ? -(size / 2 + 90) : size / 2 + 90, 0), new Vector2(170, 34));
                if (cleared && i < wp.stars.Count)
                {
                    for (int sIdx = 0; sIdx < 3; sIdx++)
                    {
                        var st = UI.Img(node.transform, BlessingIcons.Ui(BlessingIcons.UiIcon.Star), sIdx < wp.stars[i] ? Color.white : new Color(0.25f, 0.25f, 0.35f), "star");
                        st.rectTransform.Place(new Vector2(0.5f, 0), new Vector2((sIdx - 1) * 40, -14 + (sIdx == 1 ? -6 : 0)), new Vector2(44, 44));
                    }
                }
            }
            if (unlocked)
            {
                var bossName = UI.Text(area, $"Boss: {w.boss.displayName}", 30, Palette.Negative, true);
                bossName.rectTransform.Place(new Vector2(0.5f, 0), Pos(n - 1) + new Vector2(0, 120), new Vector2(600, 44));
            }
        }

        // ------------------------------------------------------------ titan hunt

        /// <summary>Endless start: wave 1, or a checkpoint the record has unlocked (shorter runs for strong gods).</summary>
        public static void Endless(MainMenu m)
        {
            var points = BattleSetup.EndlessCheckpoints(Profile.Data.endlessBestWave);
            if (points.Count <= 1) { App.StartBattle(BattleSetup.Endless()); return; }
            var p = Popup.Open(Root(m), "ENDLESS", 980, 1400, new Color(0.18f, 0.1f, 0.3f));
            var content = Scroll(p);
            Line(content, $"Record: wave {Profile.Data.endlessBestWave}. Start from a later wave: you get the blessings and the army a full run would have by then, and a few calm seconds to place it.", 30, Palette.TextLight, 120);
            for (int i = points.Count - 1; i >= 0; i--)
            {
                int w = points[i];
                var row = UI.Row(content, 170);
                var panel = UI.Panel(row, Color.Lerp(Palette.PanelDark, Palette.ButtonPurple, i == points.Count - 1 ? 0.35f : 0.15f), "start", true);
                panel.rectTransform.Stretch();
                string sub = w == 1 ? "The full run" : i == points.Count - 1 ? "Your furthest checkpoint" : "Checkpoint";
                UI.Text(panel.transform, $"WAVE {w}\n<size=60%>{sub}</size>", 46, Color.white, true, TextAlignmentOptions.Left).rectTransform.Stretch(40, 10, 280, 10);
                var b = UI.Button(panel.transform, "START", Palette.ButtonGreen, () => { p.Close(); App.StartBattle(BattleSetup.Endless(w)); }, 230, 110, 44);
                b.GetComponent<RectTransform>().Place(new Vector2(1, 0.5f), new Vector2(-140, 0), new Vector2(230, 110));
            }
        }

        public static void DailyBoss(MainMenu m)
        {
            var s = BattleSetup.DailyBoss();
            var w = s.World;
            bool done = Profile.Data.dailyBossWon == BattleSetup.DailyKey;
            var p = Popup.Open(Root(m), "DAILY BOSS", 940, 1320, new Color(0.3f, 0.06f, 0.08f));
            var b = p.body;
            var glow = UI.Img(b, SpriteFactory.Glow, WaveInfo.Tint(s.dailyRule).WithAlpha(0.45f), "glow");
            glow.rectTransform.Place(new Vector2(0.5f, 1), new Vector2(0, -300), new Vector2(560, 560));
            UIAnimator.On(glow).pulse = 0.06f;
            var pv = PortraitView.Create(b, w.boss.visual, w.accent, false, 380, true);
            pv.GetComponent<RectTransform>().Place(new Vector2(0.5f, 1), new Vector2(0, -300), new Vector2(380, 380));
            UI.Text(b, $"{w.boss.displayName.ToUpperInvariant()}\n<size=55%>{w.displayName}</size>", 54, Color.white, true).rectTransform.HBand(1, -560, 130, 20, 20, 1f);
            var rule = UI.Img(b, SpriteFactory.UIRound(24, 1), WaveInfo.Tint(s.dailyRule).Mul(0.45f), "rule");
            rule.rectTransform.HBand(1, -700, 150, 60, 60, 1f);
            UI.Text(rule.transform, $"TODAY: {WaveInfo.Name(s.dailyRule)}\n<size=70%>{WaveInfo.Describe(s.dailyRule, 1f)}</size>", 40, Color.white, true).rectTransform.Stretch(20, 10, 20, 10);
            int streak = Profile.Data.dailyBossLast == System.DateTime.UtcNow.AddDays(-1).ToString("yyyyMMdd") || done ? Profile.Data.dailyBossStreak : 0;
            string reward = done
                ? $"Beaten today! New boss in {HoursToMidnight()}.\nYou can still fight it for fun."
                : $"First win today: <color=#FFD54A>Royal Chest</color> + <color=#7FE7FF>{20 + Mathf.Min(6, streak + 1) * 5} Crystals</color>\nWin streak: {streak} day{(streak == 1 ? "" : "s")} (more Crystals every day in a row)";
            UI.Text(b, reward, 32, Palette.TextLight, false).rectTransform.HBand(1, -880, 150, 50, 50, 1f);
            var fight = UI.Button(b, done ? "FIGHT AGAIN" : "FIGHT", done ? Palette.ButtonGray : Palette.ButtonRed, () => { p.Close(); App.StartBattle(BattleSetup.DailyBoss()); }, 480, 140, 56);
            fight.GetComponent<RectTransform>().Place(new Vector2(0.5f, 0), new Vector2(0, 120), new Vector2(480, 140));
            if (!done) UIAnimator.On(fight.transform).pulse = 0.05f;
        }

        public static string HoursToMidnight()
        {
            var left = System.DateTime.UtcNow.Date.AddDays(1) - System.DateTime.UtcNow;
            return left.TotalHours >= 1 ? $"{(int)left.TotalHours}h {left.Minutes}m" : $"{left.Minutes}m";
        }

        public static void TitanHunt(MainMenu m)
        {
            var db = GameDatabase.Instance;
            var p = Popup.Open(Root(m), "TITAN HUNT", 980, 1500, new Color(0.25f, 0.07f, 0.09f));
            var content = Scroll(p);
            Line(content, "Face a world boss and its guards. Better rewards, harder fights.", 30, Palette.TextLight, 70);
            for (int i = 0; i < db.worlds.Count; i++)
            {
                var w = db.worlds[i];
                bool open = Profile.WorldUnlocked(i);
                var row = UI.Row(content, 210);
                var panel = UI.Panel(row, Color.Lerp(Palette.PanelDark, w.accent, open ? 0.3f : 0.05f), "titan", open);
                panel.rectTransform.Stretch();
                var pv = PortraitView.Create(panel.transform, w.boss.visual, w.accent, false, 180, true);
                pv.GetComponent<RectTransform>().Place(new Vector2(0, 0), new Vector2(110, 10), new Vector2(180, 180), new Vector2(0.5f, 0));
                if (!open) pv.gameObject.AddComponent<CanvasGroup>().alpha = 0.3f;
                UI.Text(panel.transform, $"{w.boss.displayName.ToUpperInvariant()}\n<size=60%>{w.displayName}</size>", 44, open ? Color.white : Palette.TextDim, true, TextAlignmentOptions.Left).rectTransform.Stretch(220, 10, 280, 10);
                int wi = i;
                var b = UI.Button(panel.transform, open ? "HUNT" : "LOCKED", open ? Palette.ButtonRed : Palette.ButtonGray, () =>
                {
                    if (!Profile.WorldUnlocked(wi)) { Toaster.Show("Reach this world in the campaign first"); return; }
                    p.Close();
                    App.StartBattle(BattleSetup.TitanHunt(wi));
                }, 230, 110, 44, sfx: open ? "button" : "ui_locked");
                b.GetComponent<RectTransform>().Place(new Vector2(1, 0.5f), new Vector2(-140, 0), new Vector2(230, 110));
            }
        }

        // ------------------------------------------------------------ quests

        public static void Quests(MainMenu m)
        {
            var p = Popup.Open(Root(m), "QUESTS", 980, 1500);
            var content = Scroll(p);
            bool weeklyHeader = false;
            Line(content, "DAILY", 46, Palette.Gold, 70, true, TextAlignmentOptions.Left);
            foreach (var (spec, prog) in Profile.ActiveQuests().OrderBy(q => q.spec.weekly))
            {
                if (spec.weekly && !weeklyHeader) { weeklyHeader = true; Line(content, "WEEKLY", 46, Palette.Gold, 70, true, TextAlignmentOptions.Left); }
                var row = UI.Row(content, 160);
                var panel = UI.Panel(row, prog.claimed ? new Color(0.06f, 0.14f, 0.08f, 0.9f) : new Color(0.06f, 0.08f, 0.2f, 0.92f), "quest", false);
                panel.rectTransform.Stretch();
                UI.Text(panel.transform, spec.description, 34, Color.white, false, TextAlignmentOptions.Left).rectTransform.HBand(1, -16, 60, 30, 290, 1f);
                var bar = UI.Bar(panel.transform, Palette.Positive, 560, 36);
                bar.GetComponent<RectTransform>().HBand(0, 24, 36, 30, 290, 0f);
                bar.Set((float)prog.progress / spec.target, $"{Mathf.Min(prog.progress, spec.target)}/{spec.target}");
                bool ready = !prog.claimed && prog.progress >= spec.target;
                var s = spec;
                var b = UI.Button(panel.transform, prog.claimed ? "DONE" : $"{spec.rewardAmount}", ready ? Palette.ButtonGreen : Palette.ButtonGray, () =>
                {
                    if (Profile.ClaimQuest(s)) { Sfx.Play("ui_reward"); Toaster.Show($"+{s.rewardAmount} {s.rewardCurrency}"); p.Close(); Quests(m); m.Rebuild(); }
                }, 240, 100, 40);
                b.GetComponent<RectTransform>().Place(new Vector2(1, 0.5f), new Vector2(-145, 0), new Vector2(240, 100));
                if (!prog.claimed) UI.Icon(b.transform, spec.rewardCurrency, 48).Place(new Vector2(0, 0.5f), new Vector2(36, 0), new Vector2(48, 48));
                if (ready) UIAnimator.On(b).pulse = 0.05f;
            }
        }

        // ------------------------------------------------------------ temple

        /// <summary>Shown when the game opens after time away: what the temple gathered, collected with one tap.</summary>
        public static void WelcomeBack(MainMenu m)
        {
            int gold = Profile.TemplePending(), essence = Profile.TempleEssencePending(), crystals = Profile.TempleCrystalsPending();
            double hours = Profile.TempleHours;
            var p = Popup.Open(Root(m), "WELCOME BACK!", 900, 1080, new Color(0.2f, 0.12f, 0.3f));
            var b = p.body;
            var glow = UI.Img(b, SpriteFactory.Glow, Palette.Gold.WithAlpha(0.55f), "glow");
            glow.rectTransform.Place(new Vector2(0.5f, 1), new Vector2(0, -300), new Vector2(520, 520));
            UIAnimator.On(glow).pulse = 0.08f;
            var rays = UI.Sunburst(b, Palette.Gold.WithAlpha(0.05f), 700, 12);
            rays.Place(new Vector2(0.5f, 1), new Vector2(0, -300), new Vector2(700, 700));
            UIAnimator.On(rays).spin = 12f;
            string away = hours >= 1 ? $"{(int)hours} hour{((int)hours == 1 ? "" : "s")}" : $"{(int)(hours * 60)} minutes";
            UI.Text(b, $"Your temple gathered offerings for {away}" + (Profile.TempleFull ? $"\n<color=#FFD54A>It is full: collect every {GameDatabase.Instance.config.templeMaxHours} hours so nothing is lost!</color>" : ""), 34, Palette.TextLight, false)
                .rectTransform.HBand(1, -150, 110, 50, 50, 1f);
            var row = UI.Rect(b, "loot");
            row.Place(new Vector2(0.5f, 1), new Vector2(0, -420), new Vector2(820, 200));
            var hl = row.gameObject.AddComponent<HorizontalLayoutGroup>();
            hl.spacing = 20; hl.childAlignment = TextAnchor.MiddleCenter; hl.childControlWidth = false; hl.childControlHeight = false;
            int idx = 0;
            void Loot(Currency c, int n)
            {
                if (n <= 0) return;
                var cell = UI.Img(row, SpriteFactory.UIRound(24, 2), new Color(0, 0, 0, 0.35f), "cell");
                cell.rectTransform.sizeDelta = new Vector2(250, 170);
                var lbl = UI.CurrencyLabel(cell.transform, c, n, 80, out var txt);
                lbl.Place(new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(230, 80));
                txt.text = "+" + UI.Format(n);
                cell.transform.localScale = Vector3.zero;
                UI.TweenScale(cell.transform, Vector3.zero, Vector3.one, 0.35f, Ease.OutBack, 0.25f + idx++ * 0.15f);
            }
            Loot(Currency.Gold, gold);
            Loot(Currency.Essence, essence);
            Loot(Currency.Crystals, crystals);
            UI.Text(b, $"Temple level {Profile.Data.templeLevel}: {Profile.TempleRatePerHour} Gold an hour. Upgrade it for more.", 28, Palette.TextDim, false)
                .rectTransform.HBand(1, -600, 80, 60, 60, 1f);
            var collect = UI.Button(b, "COLLECT", Palette.ButtonGreen, () =>
            {
                int got = Profile.CollectTemple();
                if (got > 0) { Fx.Shake(0.05f); Toaster.Show($"+{UI.Format(got)} Gold"); }
                p.Close(); m.Rebuild();
            }, 480, 140, 56);
            collect.GetComponent<RectTransform>().Place(new Vector2(0.5f, 0), new Vector2(0, 120), new Vector2(480, 140));
            if (Ads.Available && gold > 0)
            {
                collect.GetComponent<RectTransform>().Place(new Vector2(0.5f, 0), new Vector2(-200, 120), new Vector2(380, 140));
                var ad = UI.Button(b, "AD: x2", Palette.ButtonOrange, () => Ads.Rewarded(ok =>
                {
                    if (!ok) { Toaster.Show("No ad right now. Try again later."); return; }
                    int got = Profile.CollectTemple(2);
                    if (got > 0) { Fx.Shake(0.06f); Toaster.Show($"+{UI.Format(got)} Gold"); }
                    p.Close(); m.Rebuild();
                }), 380, 140, 52);
                ad.GetComponent<RectTransform>().Place(new Vector2(0.5f, 0), new Vector2(200, 120), new Vector2(380, 140));
                UIAnimator.On(ad.transform).pulse = 0.05f;
            }
            UIAnimator.On(collect.transform).pulse = 0.05f;
        }

        public static void Temple(MainMenu m)
        {
            var p = Popup.Open(Root(m), "TEMPLE OF OFFERINGS", 940, 1150, new Color(0.2f, 0.12f, 0.3f));
            var b = p.body;
            var glow = UI.Img(b, SpriteFactory.Glow, Palette.Gold.WithAlpha(0.5f), "glow");
            glow.rectTransform.Place(new Vector2(0.5f, 1), new Vector2(0, -360), new Vector2(520, 520));
            // temple drawn from shapes
            var t = UI.Rect(b, "temple");
            t.Place(new Vector2(0.5f, 1), new Vector2(0, -370), new Vector2(400, 320));
            var roof = UI.Img(t, SpriteFactory.Shaded(SpriteFactory.Shape.Triangle), new Color(0.95f, 0.9f, 0.8f), "roof");
            roof.rectTransform.Place(new Vector2(0.5f, 1), new Vector2(0, -50), new Vector2(420, 110));
            for (int i = 0; i < 4; i++)
            {
                var col = UI.Img(t, SpriteFactory.Shaded(SpriteFactory.Shape.Box), new Color(0.92f, 0.88f, 0.8f), "col");
                col.rectTransform.Place(new Vector2(0.5f, 0), new Vector2(-135 + i * 90, 140), new Vector2(46, 200));
            }
            var stepI = UI.Img(t, SpriteFactory.Shaded(SpriteFactory.Shape.Box), new Color(0.8f, 0.75f, 0.68f), "step");
            stepI.rectTransform.Place(new Vector2(0.5f, 0), new Vector2(0, 25), new Vector2(420, 50));
            UIAnimator.On(t).bob = 5;

            int pending = Profile.TemplePending();
            UI.Text(b, $"LEVEL {Profile.Data.templeLevel}", 50, Palette.Gold, true).rectTransform.HBand(1, -560, 70, 0, 0, 1f);
            UI.Text(b, $"Gathers {Profile.TempleRatePerHour} Gold an hour, Hero Essence and a Crystal every 4 hours while you're away (up to {GameDatabase.Instance.config.templeMaxHours} hours).", 30, Palette.TextLight, false).rectTransform.HBand(1, -640, 100, 60, 60, 1f);
            UI.Text(b, $"Ready: {UI.Format(pending)} Gold, {Profile.TempleEssencePending()} Essence" + (Profile.TempleCrystalsPending() > 0 ? $", {Profile.TempleCrystalsPending()} Crystals" : ""), 40, Palette.Gold, true).rectTransform.HBand(1, -770, 70, 20, 20, 1f);

            var collect = UI.Button(b, "COLLECT", pending > 0 ? Palette.ButtonGreen : Palette.ButtonGray, () =>
            {
                int got = Profile.CollectTemple();
                if (got > 0) { Sfx.Play("ui_gold"); Toaster.Show($"+{got} Gold"); }
                p.Close(); m.Rebuild();
            }, 380, 130, 50);
            collect.GetComponent<RectTransform>().Place(new Vector2(0.5f, 0), new Vector2(-200, 110), new Vector2(380, 130));
            var up = UI.Button(b, $"UPGRADE {UI.Format(Profile.TempleUpgradeCost)}", Palette.ButtonPurple, () =>
            {
                if (Profile.UpgradeTemple()) { Fx.Shake(0.06f); p.Close(); Temple(m); }
                else Toaster.Show("Not enough Gold");
            }, 380, 130, 38);
            up.GetComponent<RectTransform>().Place(new Vector2(0.5f, 0), new Vector2(200, 110), new Vector2(380, 130));
            if (Ads.Available && pending > 0)
            {
                var ad = UI.Button(b, "WATCH AD: COLLECT x2", Palette.ButtonOrange, () => Ads.Rewarded(ok =>
                {
                    if (!ok) { Toaster.Show("No ad right now. Try again later."); return; }
                    int got = Profile.CollectTemple(2);
                    if (got > 0) { Fx.Shake(0.06f); Toaster.Show($"+{UI.Format(got)} Gold"); }
                    p.Close(); m.Rebuild();
                }), 780, 110, 42);
                ad.GetComponent<RectTransform>().Place(new Vector2(0.5f, 0), new Vector2(0, 250), new Vector2(780, 110));
                UIAnimator.On(ad.transform).pulse = 0.04f;
            }
        }
    }

    /// <summary>Horizontal drag on a bar to set a 0..1 value.</summary>
    public class SliderDrag : MonoBehaviour, UnityEngine.EventSystems.IPointerDownHandler, UnityEngine.EventSystems.IDragHandler
    {
        public System.Action<float> onValue;
        void Set(UnityEngine.EventSystems.PointerEventData e)
        {
            var rt = (RectTransform)transform;
            if (RectTransformUtility.ScreenPointToLocalPointInRectangle(rt, e.position, e.pressEventCamera, out var lp))
            {
                float v = Mathf.Clamp01((lp.x - rt.rect.xMin) / rt.rect.width);
                onValue?.Invoke(v);
            }
        }
        public void OnPointerDown(UnityEngine.EventSystems.PointerEventData e) => Set(e);
        public void OnDrag(UnityEngine.EventSystems.PointerEventData e) => Set(e);
    }
}
