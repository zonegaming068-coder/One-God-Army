using System.Collections;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace OneGodArmy
{
    /// <summary>Screens for the weekend event, leaderboard rewards, collection rewards, friend challenges and cosmetics.</summary>
    public static class LiveOpsUI
    {
        static bool menuChecked;

        /// <summary>Once per session, after the menu's own popups: an incoming challenge, then last week's leaderboard reward.</summary>
        public static void OnMenuOpen(MainMenu m)
        {
            Iap.Granted -= OnIapGranted; Iap.Granted += OnIapGranted;
            Iap.Changed -= OnIapChanged; Iap.Changed += OnIapChanged;
            if (menuChecked) return;
            menuChecked = true;
            m.StartCoroutine(MenuChecks(m));
        }

        static bool PopupOpen => Object.FindObjectsByType<Popup>().Length > 0;

        static IEnumerator MenuChecks(MainMenu m)
        {
            yield return new WaitForSecondsRealtime(1.2f);
            while (m != null && PopupOpen) yield return new WaitForSecondsRealtime(0.5f);
            if (m == null) yield break;
            if (Challenge.TakeIncoming(out int wave, out string from))
            {
                IncomingChallenge(m, wave, from);
                yield break;
            }
            if (!Leaderboard.Available) yield break;
            bool done = false;
            if (Leaderboard.Stale) Leaderboard.Refresh(() => done = true); else done = true;
            float t = 0;
            while (!done && t < 15f) { t += 0.25f; yield return new WaitForSecondsRealtime(0.25f); }
            while (m != null && PopupOpen) yield return new WaitForSecondsRealtime(0.5f);
            if (m != null && LeaderboardRewards.Pending > 0) LeaderboardReward(m);
        }

        // ------------------------------------------------------------------ weekend

        /// <summary>A ribbon on the Battle button while the weekend event runs.</summary>
        public static void WeekendTag(Transform battleButton)
        {
            if (!Weekend.Active) return;
            var tag = UI.Img(battleButton, SpriteFactory.UIRound(18, 0), new Color(0.1f, 0.65f, 0.25f), "weekend");
            tag.rectTransform.Place(new Vector2(0.5f, 0), new Vector2(0, 14), new Vector2(300, 52));
            tag.raycastTarget = false;
            var t = UI.Text(tag.transform, "WEEKEND: x2 GOLD", 28, Color.white, true);
            t.rectTransform.Stretch(6, 2, 6, 2);
            t.raycastTarget = false;
            UIAnimator.On(tag).pulse = 0.05f;
        }

        // ------------------------------------------------------------------ leaderboard

        public static void LeaderboardReward(MainMenu m)
        {
            int rank = LeaderboardRewards.Pending;
            if (rank == 0) return;
            var (crystals, chest) = LeaderboardRewards.For(rank);
            var chestDef = GameDatabase.Instance.Chest(chest);
            var p = Popup.Open(m.canvas.transform, "LAST WEEK'S RESULTS", 900, 1050, new Color(0.3f, 0.12f, 0.45f));
            var b = p.body;
            var glow = UI.Img(b, SpriteFactory.Glow, Palette.Gold.WithAlpha(0.5f), "glow");
            glow.rectTransform.Place(new Vector2(0.5f, 1), new Vector2(0, -330), new Vector2(520, 520));
            UI.Text(b, $"#{rank}", 150, Palette.Gold, true).rectTransform.Place(new Vector2(0.5f, 1), new Vector2(0, -250), new Vector2(600, 170));
            UI.Text(b, $"You finished in the top 10 of the Endless leaderboard!", 34, Color.white, true).rectTransform.HBand(1, -360, 100, 50, 50, 1f);
            if (chestDef != null)
            {
                var art = ChestArt.Create(b, chestDef, 220);
                art.Place(new Vector2(0.5f, 1), new Vector2(-150, -580), new Vector2(220, 220));
                UIAnimator.On(art).bob = 5;
            }
            UI.Icon(b, Currency.Crystals, 110).Place(new Vector2(0.5f, 1), new Vector2(110, -560), new Vector2(110, 110));
            UI.Text(b, $"+{crystals}", 56, Palette.Gold, true).rectTransform.Place(new Vector2(0.5f, 1), new Vector2(110, -660), new Vector2(260, 70));
            var claim = UI.Button(b, "CLAIM", Palette.ButtonGreen, () =>
            {
                if (LeaderboardRewards.Claim()) { Sfx.Play("ui_reward"); Fx.Shake(0.06f); Toaster.Show($"+{crystals} Crystals"); }
                p.Close(); m.Rebuild();
            }, 440, 140, 54);
            claim.GetComponent<RectTransform>().Place(new Vector2(0.5f, 0), new Vector2(0, 120), new Vector2(440, 140));
            UIAnimator.On(claim).pulse = 0.04f;
        }

        /// <summary>Rank page: the reward row (when there is one) and the friend challenge row.</summary>
        public static void RankExtras(RectTransform content, MainMenu m)
        {
            int rank = LeaderboardRewards.Pending;
            if (rank > 0)
            {
                var r = UI.Row(content, 150);
                var pnl = UI.Panel(r, new Color(0.1f, 0.4f, 0.2f, 0.95f), "lbReward");
                pnl.rectTransform.Stretch();
                UI.Text(pnl.transform, $"Last week you were #{rank}! Take your reward.", 34, Color.white, true, TextAlignmentOptions.Left).rectTransform.Stretch(30, 10, 330, 10);
                var bt = UI.Button(pnl.transform, "CLAIM", Palette.ButtonGreen, () => LeaderboardReward(m), 280, 110, 44);
                bt.GetComponent<RectTransform>().Place(new Vector2(1, 0.5f), new Vector2(-170, 0), new Vector2(280, 110));
                UIAnimator.On(bt).pulse = 0.05f;
            }
            int best = Profile.Data.endlessBestWave;
            if (Challenge.Supported && best > 0)
            {
                var r = UI.Row(content, 150);
                var pnl = UI.Panel(r, new Color(0.12f, 0.18f, 0.4f, 0.95f), "challenge");
                pnl.rectTransform.Stretch();
                UI.Text(pnl.transform, "CHALLENGE A FRIEND", 40, Palette.Gold, true, TextAlignmentOptions.Left).rectTransform.HBand(1, -20, 56, 30, 330, 1f);
                UI.Text(pnl.transform, $"Send a link: can they beat your wave {best}?", 28, Palette.TextLight, false, TextAlignmentOptions.Left).rectTransform.HBand(1, -80, 44, 30, 330, 1f);
                var bt = UI.Button(pnl.transform, "SHARE", Palette.ButtonOrange, () => Toaster.Show("Link ready to send!"), 280, 110, 44);
                bt.GetComponent<RectTransform>().Place(new Vector2(1, 0.5f), new Vector2(-170, 0), new Vector2(280, 110));
                bt.gameObject.AddComponent<ChallengeShare>().wave = best;
            }
        }

        public static void IncomingChallenge(MainMenu m, int wave, string from)
        {
            var p = Popup.Open(m.canvas.transform, "CHALLENGE!", 900, 900, new Color(0.35f, 0.12f, 0.12f));
            var b = p.body;
            var glow = UI.Img(b, SpriteFactory.Glow, new Color(1f, 0.4f, 0.2f, 0.45f), "glow");
            glow.rectTransform.Place(new Vector2(0.5f, 1), new Vector2(0, -280), new Vector2(480, 480));
            var sw = UI.Img(b, BlessingIcons.Ui(BlessingIcons.UiIcon.Swords), Color.white, "swords");
            sw.rectTransform.Place(new Vector2(0.5f, 1), new Vector2(0, -250), new Vector2(200, 200));
            sw.preserveAspect = true;
            UIAnimator.On(sw).bob = 5;
            UI.Text(b, $"{from} challenges you!", 50, Palette.Gold, true).rectTransform.HBand(1, -390, 70, 40, 40, 1f);
            UI.Text(b, $"Reach wave {wave} in Endless to beat them.", 36, Color.white, false).rectTransform.HBand(1, -470, 60, 40, 40, 1f);
            var go = UI.Button(b, "ACCEPT", Palette.ButtonGreen, () => { p.Close(); App.StartBattle(BattleSetup.Endless()); }, 420, 140, 54);
            go.GetComponent<RectTransform>().Place(new Vector2(0.5f, 0), new Vector2(0, 110), new Vector2(420, 140));
            UIAnimator.On(go).pulse = 0.04f;
        }

        /// <summary>Arms the share on pointer-down, so the browser lets it open the share sheet.</summary>
        public class ChallengeShare : MonoBehaviour, IPointerDownHandler
        {
            public int wave;
            public void OnPointerDown(PointerEventData e) => Challenge.Arm(wave);
        }

        // ------------------------------------------------------------------ collection

        public static void CollectionPopup(MainMenu m)
        {
            var p = Popup.Open(m.canvas.transform, "COLLECTION", 980, 1500, new Color(0.14f, 0.18f, 0.38f));
            var holder = UI.Rect(p.body, "content");
            holder.Stretch(20, 130, 20, 30);
            var content = UI.ScrollList(holder, out var scroll, 16, new RectOffset(10, 10, 6, 30));
            scroll.GetComponent<RectTransform>().Stretch();
            var intro = UI.Row(content, 90);
            UI.Text(intro, "Collect and level up every hero of a god to earn crystals and chests.", 30, Palette.TextLight, false).rectTransform.Stretch(10, 0, 10, 0);
            foreach (var g in Collection.Gods)
            {
                var head = UI.Row(content, 80);
                UI.Text(head, "ARMY OF " + g.displayName.ToUpperInvariant(), 46, Palette.Gold, true, TextAlignmentOptions.Left).rectTransform.Stretch(10, 0, 10, 0);
                foreach (var ms in Collection.For(g))
                {
                    var mm = ms;
                    var r = UI.Row(content, 150);
                    var pnl = UI.Panel(r, mm.Claimed ? new Color(0.06f, 0.14f, 0.08f, 0.9f) : new Color(0.07f, 0.09f, 0.2f, 0.92f), "ms", !mm.Claimed);
                    pnl.rectTransform.Stretch();
                    UI.Text(pnl.transform, mm.label.ToUpperInvariant(), 36, mm.Claimed ? Palette.Positive : Color.white, true, TextAlignmentOptions.Left).rectTransform.HBand(1, -16, 48, 30, 300, 1f);
                    var bar = UI.Bar(pnl.transform, Palette.Positive, 520, 26);
                    bar.GetComponent<RectTransform>().HBand(0, 22, 26, 30, 300, 0f);
                    bar.Set((float)Mathf.Min(mm.progress, mm.target) / mm.target, $"{Mathf.Min(mm.progress, mm.target)}/{mm.target}");
                    string reward = mm.crystals + (mm.chest.HasValue ? " +CHEST" : "");
                    var bt = UI.Button(pnl.transform, mm.Claimed ? "DONE" : reward, mm.Ready ? Palette.ButtonGreen : Palette.ButtonGray, () =>
                    {
                        if (Collection.Claim(mm)) { Sfx.Play("ui_reward"); Toaster.Show($"+{mm.crystals} Crystals" + (mm.chest.HasValue ? " and a chest!" : "")); p.Close(); CollectionPopup(m); m.Rebuild(); }
                    }, 250, 100, 34);
                    bt.GetComponent<RectTransform>().Place(new Vector2(1, 0.5f), new Vector2(-150, 0), new Vector2(250, 100));
                    if (mm.Ready) UIAnimator.On(bt).pulse = 0.05f;
                }
            }
        }

        // ------------------------------------------------------------------ olympus pass

        public static void PassPopup(MainMenu m)
        {
            var p = Popup.Open(m.canvas.transform, "OLYMPUS PASS", 980, 1640, new Color(0.16f, 0.09f, 0.3f));
            var b = p.body;
            int tier = SeasonPass.Tier, pts = SeasonPass.Points;
            bool maxed = tier >= SeasonPass.Tiers;
            int inTier = pts - tier * SeasonPass.PointsPerTier;

            // ---- header: season banner with the current tier medallion and progress
            var head = UI.Img(b, OrnateArt.GoldFrame(new Color(0.36f, 0.16f, 0.6f), new Color(0.13f, 0.05f, 0.26f)), Color.white, "passHeader");
            head.type = Image.Type.Sliced;
            head.raycastTarget = false;
            head.rectTransform.Place(new Vector2(0.5f, 1), new Vector2(0, -250), new Vector2(900, 250));
            var rays = UI.Img(head.transform, OrnateArt.Rays, new Color(1f, 0.8f, 0.45f, 0.22f), "rays");
            rays.raycastTarget = false;
            rays.rectTransform.Place(new Vector2(0, 0.5f), new Vector2(130, 0), new Vector2(420, 420));
            UIAnimator.On(rays).spin = 8f;
            head.gameObject.AddComponent<RectMask2D>().padding = new Vector4(14, 14, 14, 14);
            var med = UI.Img(head.transform, OrnateArt.Medallion, Color.white, "tierMedal");
            med.raycastTarget = false;
            med.rectTransform.Place(new Vector2(0, 0.5f), new Vector2(130, 0), new Vector2(190, 190));
            var core = UI.Img(med.transform, SpriteFactory.Shaded(SpriteFactory.Shape.Circle, 0f), new Color(0.45f, 0.2f, 0.75f), "core");
            core.rectTransform.Stretch(34, 34, 34, 34);
            UI.Text(med.transform, Loc.T("TIER"), 22, new Color(1f, 0.9f, 0.6f), true).rectTransform.Place(new Vector2(0.5f, 0.5f), new Vector2(0, 30), new Vector2(150, 30));
            var tn = UI.Text(med.transform, tier.ToString(), 66, Color.white, true);
            tn.rectTransform.Place(new Vector2(0.5f, 0.5f), new Vector2(0, -12), new Vector2(150, 80));
            tn.outlineWidth = 0.2f; tn.outlineColor = new Color32(40, 10, 60, 255);
            var left = SeasonPass.EndsIn;
            var sn = UI.Text(head.transform, string.Format(Loc.T("{0} SEASON"), Loc.T(SeasonPass.SeasonName)), 46, new Color(1f, 0.88f, 0.5f), true, TextAlignmentOptions.Left);
            sn.rectTransform.Place(new Vector2(0, 1), new Vector2(560, -62), new Vector2(620, 60));
            var ends = UI.Text(head.transform, string.Format(Loc.T("ends in {0}d {1}h"), left.Days, left.Hours), 28, new Color(0.85f, 0.78f, 1f), false, TextAlignmentOptions.Left);
            ends.rectTransform.Place(new Vector2(0, 1), new Vector2(560, -112), new Vector2(620, 40));
            var bar = UI.Bar(head.transform, new Color(1f, 0.72f, 0.2f), 600, 50, "passBar");
            bar.GetComponent<RectTransform>().Place(new Vector2(0, 0), new Vector2(560, 64), new Vector2(600, 50));
            bar.Set(maxed ? 1f : inTier / (float)SeasonPass.PointsPerTier, maxed ? Loc.T("SEASON COMPLETE!") : string.Format(Loc.T("{0}/{1} to tier {2}"), inTier, SeasonPass.PointsPerTier, tier + 1));
            UI.Text(b, string.Format(Loc.T("Win battles for {0} points, lose for {1}. First daily boss or challenge win: +{2}."), SeasonPass.WinPoints, SeasonPass.LossPoints, SeasonPass.DailyBonus), 25, Palette.TextLight, false)
                .rectTransform.HBand(1, -390, 60, 50, 50, 1f);

            // ---- reward track: a gold line runs through every tier medallion, lit up to the tier reached
            var holder = UI.Rect(b, "tiers");
            holder.Stretch(24, 460, 24, 210);
            var content = UI.ScrollList(holder, out var scroll, 0, new RectOffset(8, 8, 6, 20));
            scroll.GetComponent<RectTransform>().Stretch();
            int claimed = SeasonPass.Claimed;
            var cardDone = OrnateArt.GoldFrame(new Color(0.16f, 0.15f, 0.22f), new Color(0.09f, 0.08f, 0.13f));
            var cardReady = OrnateArt.GoldFrame(new Color(0.16f, 0.5f, 0.28f), new Color(0.06f, 0.26f, 0.13f));
            var cardBig = OrnateArt.GoldFrame(new Color(0.5f, 0.22f, 0.72f), new Color(0.22f, 0.07f, 0.36f));
            var cardLocked = OrnateArt.GoldFrame(new Color(0.22f, 0.15f, 0.38f), new Color(0.11f, 0.07f, 0.2f));
            for (int t = 1; t <= SeasonPass.Tiers; t++)
            {
                var r = SeasonPass.RewardOf(t);
                bool got = t <= claimed, ready = !got && t <= tier, reached = t <= tier;
                float h = r.big ? 150 : 124;
                var row = UI.Row(content, h);
                // track segment behind the medallion
                var line = UI.Img(row, SpriteFactory.Solid, reached ? new Color(1f, 0.76f, 0.25f) : new Color(0.22f, 0.16f, 0.32f), "track");
                line.raycastTarget = false;
                line.rectTransform.Place(new Vector2(0, 0.5f), new Vector2(66, 0), new Vector2(14, h + 2));
                var card = UI.Img(row, got ? cardDone : ready ? cardReady : r.big ? cardBig : cardLocked, Color.white, "tier" + t);
                card.type = Image.Type.Sliced;
                card.raycastTarget = false;
                card.rectTransform.Stretch(130, 8, 4, 8);
                var md = UI.Img(row, OrnateArt.Medallion, reached ? Color.white : new Color(0.6f, 0.55f, 0.7f), "medal");
                md.raycastTarget = false;
                md.rectTransform.Place(new Vector2(0, 0.5f), new Vector2(66, 0), new Vector2(r.big ? 112 : 96, r.big ? 112 : 96));
                var mc = UI.Img(md.transform, SpriteFactory.Shaded(SpriteFactory.Shape.Circle, 0f), reached ? new Color(0.95f, 0.55f, 0.1f) : new Color(0.25f, 0.2f, 0.36f), "core");
                mc.rectTransform.Stretch(r.big ? 20 : 17, r.big ? 20 : 17, r.big ? 20 : 17, r.big ? 20 : 17);
                var num = UI.Text(md.transform, t.ToString(), r.big ? 40 : 34, Color.white, true);
                num.rectTransform.Stretch();
                num.outlineWidth = 0.2f; num.outlineColor = new Color32(30, 15, 5, 255);
                // reward picture on a soft glow
                var halo = UI.Img(card.transform, SpriteFactory.Glow, got ? new Color(1, 1, 1, 0.08f) : r.big ? new Color(1f, 0.8f, 0.4f, 0.55f) : new Color(0.7f, 0.6f, 1f, 0.3f), "halo");
                halo.raycastTarget = false;
                halo.rectTransform.Place(new Vector2(0, 0.5f), new Vector2(90, 0), new Vector2(h * 1.15f, h * 1.15f));
                float isz = r.big ? 108 : 84;
                var icon = PassIcon(card.transform, r, isz);
                icon.Place(new Vector2(0, 0.5f), new Vector2(90, 0), new Vector2(isz, isz));
                if (got) foreach (var g in icon.GetComponentsInChildren<Graphic>()) g.color = g.color * new Color(0.55f, 0.55f, 0.6f, 1f);
                var lbl = UI.Text(card.transform, SeasonPass.Label(r), r.big ? 38 : 33, got ? Palette.TextDim : Color.white, true, TextAlignmentOptions.Left);
                lbl.rectTransform.Stretch(170, r.big && !got ? 30 : 6, 190, 6);
                if (r.big && !got)
                {
                    var tag = UI.Text(card.transform, Loc.T("GRAND REWARD"), 20, new Color(1f, 0.85f, 0.45f), true, TextAlignmentOptions.Left);
                    tag.rectTransform.Place(new Vector2(0, 1), new Vector2(170 + 150, -38), new Vector2(300, 28));
                }
                if (got)
                {
                    var ok = UI.Text(card.transform, "✓ " + Loc.T("CLAIMED"), 26, Palette.TextDim, true);
                    ok.rectTransform.Place(new Vector2(1, 0.5f), new Vector2(-100, 0), new Vector2(190, 50));
                }
                else if (ready)
                {
                    var pill = UI.Img(card.transform, SpriteFactory.UIRound(30, 0), new Color(0.25f, 0.85f, 0.4f), "ready");
                    pill.raycastTarget = false;
                    pill.rectTransform.Place(new Vector2(1, 0.5f), new Vector2(-100, 0), new Vector2(160, 58));
                    UI.Text(pill.transform, Loc.T("READY"), 28, Color.white, true).rectTransform.Stretch();
                    UIAnimator.On(pill).pulse = 0.06f;
                }
                else
                {
                    var lk = UI.Img(card.transform, BlessingIcons.Ui(BlessingIcons.UiIcon.Lock), new Color(1, 1, 1, 0.55f), "lock");
                    lk.raycastTarget = false;
                    lk.preserveAspect = true;
                    lk.rectTransform.Place(new Vector2(1, 0.5f), new Vector2(-80, 0), new Vector2(56, 56));
                }
            }
            // open the list near the first unclaimed tier
            Canvas.ForceUpdateCanvases();
            scroll.verticalNormalizedPosition = Mathf.Clamp01(1f - claimed / (float)(SeasonPass.Tiers - 4));

            int readyN = SeasonPass.ReadyCount;
            var claim = UI.Button(b, readyN > 0 ? string.Format(Loc.T("CLAIM ({0})"), readyN) : Loc.T("PLAY TO EARN TIERS"), readyN > 0 ? Palette.ButtonGreen : Palette.ButtonGray, () =>
            {
                if (SeasonPass.ReadyCount <= 0) return;
                ChestReward armory = null;
                int gotN = 0;
                while (SeasonPass.ReadyCount > 0)
                {
                    var opened = SeasonPass.ClaimNext(out bool ok);
                    if (!ok) break;
                    gotN++;
                    if (opened != null)
                    {
                        if (armory == null) armory = opened;
                        else { armory.gear.AddRange(opened.gear); }
                    }
                }
                Sfx.Play("ui_reward");
                p.Close();
                if (armory != null) ChestOpening.Show(m.canvas.transform, armory, () => { m.Rebuild(); PassPopup(m); });
                else { Toaster.Show(string.Format(Loc.T("{0} rewards claimed!"), gotN)); m.Rebuild(); PassPopup(m); }
            }, 560, 130, 50);
            claim.GetComponent<RectTransform>().Place(new Vector2(0.5f, 0), new Vector2(0, 100), new Vector2(560, 130));
            if (readyN > 0) UIAnimator.On(claim.transform).pulse = 0.05f;
        }

        static RectTransform PassIcon(Transform parent, SeasonPass.Reward r, float size)
        {
            switch (r.kind)
            {
                case SeasonPass.Kind.Gold: return UI.Icon(parent, Currency.Gold, size);
                case SeasonPass.Kind.Crystals: return UI.Icon(parent, Currency.Crystals, size);
                case SeasonPass.Kind.Essence: return UI.Icon(parent, Currency.Essence, size);
                case SeasonPass.Kind.Armory: return ChestArt.Create(parent, GearChests.Kinds[r.armory].Def, size);
                default: return ChestArt.Create(parent, GameDatabase.Instance.Chest(r.chest), size);
            }
        }

        // ------------------------------------------------------------------ daily challenge

        /// <summary>A small red "new" dot in a button's top-right corner.</summary>
        public static void Dot(Transform button)
        {
            var d = UI.Img(button, SpriteFactory.Circle, new Color(0.95f, 0.2f, 0.2f), "dot");
            d.rectTransform.Place(new Vector2(1, 1), new Vector2(-12, -12), new Vector2(30, 30));
            d.raycastTarget = false;
            UIAnimator.On(d).pulse = 0.12f;
        }

        public static void ChallengePopup(MainMenu m)
        {
            var s = BattleSetup.Challenge();
            var rule = s.challengeRule;
            bool done = DailyChallenge.WonToday;
            var tint = DailyChallenge.Tint(rule);
            var p = Popup.Open(m.canvas.transform, "DAILY CHALLENGE", 940, 1360, Color.Lerp(new Color(0.08f, 0.1f, 0.2f), tint, 0.25f));
            var b = p.body;
            var glow = UI.Img(b, SpriteFactory.Glow, tint.WithAlpha(0.5f), "glow");
            glow.rectTransform.Place(new Vector2(0.5f, 1), new Vector2(0, -230), new Vector2(520, 520));
            UIAnimator.On(glow).pulse = 0.06f;
            var star = UI.Img(b, SpriteFactory.Shaded(SpriteFactory.Shape.Star), tint.Lerp(Color.white, 0.35f), "icon");
            star.rectTransform.Place(new Vector2(0.5f, 1), new Vector2(0, -230), new Vector2(230, 230));
            UIAnimator.On(star).pulse = 0.05f;
            var name = UI.Text(b, DailyChallenge.Name(rule), 66, Color.white, true);
            name.rectTransform.HBand(1, -420, 90, 20, 20, 1f);
            name.Gradient(Color.white, tint.Lerp(Color.white, 0.4f));
            var box = UI.Img(b, SpriteFactory.UIRound(24, 1), tint.Mul(0.4f), "rule");
            box.rectTransform.HBand(1, -530, 150, 60, 60, 1f);
            UI.Text(box.transform, DailyChallenge.Describe(rule), 36, Color.white, false).rectTransform.Stretch(24, 10, 24, 10);
            UI.Text(b, string.Format(Loc.T("5 waves in {0}. Same challenge for every player today."), s.World.displayName), 30, Palette.TextLight, false)
                .rectTransform.HBand(1, -700, 80, 50, 50, 1f);
            // the army for today (role rules swap the deck)
            var deckRow = UI.Rect(b, "deck");
            deckRow.HBand(1, -790, 190, 40, 40, 1f);
            int n = Mathf.Min(6, s.deck.Count);
            for (int i = 0; i < n; i++)
            {
                var h = s.deck[i];
                var cell = UI.Rect(deckRow, "hero");
                cell.Place(new Vector2((i + 0.5f) / n, 0.5f), Vector2.zero, new Vector2(140, 190));
                var cv = CardView.Create(cell, h, 132, 180, false, false);
                cv.Rt.Place(new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(132, 180));
            }
            string reward = done
                ? string.Format(Loc.T("Won today! New challenge in {0}.\nPlay again for a little gold."), Popups.HoursToMidnight())
                : string.Format(Loc.T("First win today: {0} Crystals, {1} Gold, a chest and an item"), DailyChallenge.FirstWinCrystals, DailyChallenge.FirstWinGold);
            UI.Text(b, reward, 32, done ? Palette.TextLight : new Color(1f, 0.85f, 0.35f), false).rectTransform.HBand(1, -1000, 110, 40, 40, 1f);
            var fight = UI.Button(b, done ? "PLAY AGAIN" : "FIGHT", done ? Palette.ButtonGray : Palette.ButtonGreen, () => { p.Close(); App.StartBattle(BattleSetup.Challenge()); }, 480, 140, 56);
            fight.GetComponent<RectTransform>().Place(new Vector2(0.5f, 0), new Vector2(0, 110), new Vector2(480, 140));
            if (!done) UIAnimator.On(fight.transform).pulse = 0.05f;
        }

        // ------------------------------------------------------------------ real-money store

        static void OnIapGranted(Iap.Pack p, ChestReward reward)
        {
            var m = Object.FindAnyObjectByType<MainMenu>();
            Sfx.Play("ui_purchase");
            UIFx.Celebrate("hero_upgrade");
            Toaster.Show(string.Format(Loc.T("Thank you! {0} added"), Loc.T(p.name)));
            if (m == null) return;
            if (reward != null) ChestOpening.Show(m.canvas.transform, reward, () => m.Rebuild());
            else m.Rebuild();
        }

        static void OnIapChanged()
        {
            var m = Object.FindAnyObjectByType<MainMenu>();
            if (m != null && m.Current == 0 && Object.FindAnyObjectByType<ChestOpening>() == null) m.Rebuild();
        }

        /// <summary>Shop section for real money (phones only): starter pack, Divine Patron and crystal packs.</summary>
        public static void RealMoneyShop(RectTransform content, MainMenu m)
        {
            if (!Iap.Supported) return;
            var starter = Iap.Find("starter_pack");
            if (!Iap.Owns(starter.id)) BigOffer(content, starter, new Color(0.42f, 0.26f, 0.06f, 0.97f), new Color(1f, 0.82f, 0.3f), GearChests.Kinds[2].Def);
            var patron = Iap.Find("divine_patron");
            BigOffer(content, patron, new Color(0.25f, 0.12f, 0.42f, 0.97f), new Color(0.85f, 0.65f, 1f), null);

            var packs = Iap.Packs.Where(p => p.kind == Iap.Kind.Crystals).ToArray();
            for (int r = 0; r < packs.Length; r += 2)
            {
                var row = UI.Row(content, 360);
                for (int c = 0; c < 2 && r + c < packs.Length; c++)
                    CrystalTile(row, packs[r + c], new Vector2(c == 0 ? 0.25f : 0.75f, 0.5f), r + c);
            }
            if (Iap.NeedsRestoreButton)
            {
                var row = UI.Row(content, 100);
                var b = UI.Button(row, "RESTORE PURCHASES", Palette.ButtonGray, Iap.Restore, 460, 86, 34);
                b.GetComponent<RectTransform>().Place(new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(460, 86));
            }
        }

        static void BigOffer(RectTransform content, Iap.Pack p, Color fill, Color accent, ChestDefinition chest)
        {
            bool owned = p.OneTime && Iap.Owns(p.id);
            var row = UI.Row(content, 250);
            var panel = UI.Panel(row, fill, "offer_" + p.id);
            panel.rectTransform.Stretch();
            var glow = UI.Img(panel.transform, SpriteFactory.Glow, accent.WithAlpha(0.35f), "glow");
            glow.rectTransform.Place(new Vector2(0, 0.5f), new Vector2(120, 0), new Vector2(300, 300));
            if (chest != null)
            {
                var art = ChestArt.Create(panel.transform, chest, 170);
                art.Place(new Vector2(0, 0.5f), new Vector2(120, 0), new Vector2(170, 170));
                UIAnimator.On(art).bob = 5;
            }
            else
            {
                var star = UI.Img(panel.transform, SpriteFactory.Shaded(SpriteFactory.Shape.Star), accent, "star");
                star.rectTransform.Place(new Vector2(0, 0.5f), new Vector2(120, 0), new Vector2(150, 150));
                UIAnimator.On(star).pulse = 0.05f;
            }
            var title = UI.Text(panel.transform, p.name.ToUpperInvariant(), 46, Color.white, true, TextAlignmentOptions.Left);
            title.rectTransform.Stretch(240, 22, 300, 150);
            title.Gradient(Color.white, accent);
            var blurb = UI.Text(panel.transform, p.blurb, 26, Palette.TextLight, false, TextAlignmentOptions.TopLeft);
            blurb.rectTransform.Stretch(240, 92, 300, 20);
            var b = UI.Button(panel.transform, owned ? "ACTIVE" : Iap.Busy ? "..." : Iap.Price(p), owned ? Palette.ButtonGray : Palette.ButtonGreen,
                owned ? (System.Action)null : () => Iap.Buy(p), 250, 110, 46);
            b.GetComponent<RectTransform>().Place(new Vector2(1, 0.5f), new Vector2(-150, 0), new Vector2(250, 110));
            if (!owned) UIAnimator.On(b).pulse = 0.04f;
        }

        static void CrystalTile(RectTransform row, Iap.Pack p, Vector2 anchor, int index)
        {
            var tile = UI.Panel(row, new Color(0.1f, 0.2f, 0.36f, 0.97f), "pack_" + p.id);
            tile.rectTransform.Place(anchor, Vector2.zero, new Vector2(490, 350));
            var glow = UI.Img(tile.transform, SpriteFactory.Glow, new Color(0.4f, 0.85f, 1f, 0.3f + 0.08f * index), "glow");
            glow.rectTransform.Place(new Vector2(0.5f, 0.6f), Vector2.zero, new Vector2(280, 280));
            // more crystals in the pile for the bigger packs
            int n = index + 1;
            for (int i = 0; i < n; i++)
            {
                float x = (i - (n - 1) / 2f) * 46f, y = (i % 2) * 18f;
                UI.Icon(tile.transform, Currency.Crystals, 110 - 6 * n).Place(new Vector2(0.5f, 0.56f), new Vector2(x, y), new Vector2(110 - 6 * n, 110 - 6 * n));
            }
            UI.Text(tile.transform, UI.Format(p.crystals), 52, Color.white, true).rectTransform.HBand(1, -40, 60, 10, 10, 1f);
            UI.Text(tile.transform, p.name, 26, Palette.TextLight, false).rectTransform.HBand(0, 140, 40, 10, 10, 0f);
            if (index == 1 || index == 3)
            {
                var tag = UI.Panel(tile.transform, index == 3 ? Palette.ButtonRed : Palette.ButtonOrange, "tag", false, 16);
                tag.rectTransform.Place(new Vector2(1, 1), new Vector2(-80, -26), new Vector2(170, 46));
                UI.Text(tag.transform, index == 3 ? "BEST VALUE" : "POPULAR", 24, Color.white, true).rectTransform.Stretch(4, 2, 4, 2);
            }
            var b = UI.Button(tile.transform, Iap.Busy ? "..." : Iap.Price(p), Palette.ButtonGreen, () => Iap.Buy(p), 280, 96, 42);
            b.GetComponent<RectTransform>().Place(new Vector2(0.5f, 0), new Vector2(0, 66), new Vector2(280, 96));
        }

        // ------------------------------------------------------------------ armory chests

        /// <summary>Shop section: equipment-only chests, and a free Bronze one each day for an ad.</summary>
        public static void ArmoryShop(RectTransform content, MainMenu m)
        {
            var note = UI.Row(content, 60);
            UI.Text(note, "Weapons, helmets, armor and rings for your god. Better chests, rarer items.", 28, Palette.TextDim, false).rectTransform.Stretch();
            if (Ads.Available)
            {
                bool ready = GearChests.FreeAvailable;
                var k0 = GearChests.Kinds[0];
                var row = UI.Row(content, 170);
                var panel = UI.Panel(row, new Color(0.22f, 0.16f, 0.12f, 0.95f), "adArmory");
                panel.rectTransform.Stretch();
                var art = ChestArt.Create(panel.transform, k0.Def, 130);
                art.Place(new Vector2(0, 0.5f), new Vector2(90, 0), new Vector2(130, 130));
                UIAnimator.On(art).bob = 4;
                UI.Text(panel.transform, "FREE ARMORY CHEST", 42, Color.white, true, TextAlignmentOptions.Left).rectTransform.Stretch(180, 20, 400, 70);
                UI.Text(panel.transform, ready ? "Watch an ad, get a Bronze Armory. Once a day." : "Come back tomorrow for another one", 28, Palette.TextLight, false, TextAlignmentOptions.Left).rectTransform.Stretch(180, 90, 400, 16);
                var b = UI.Button(panel.transform, ready ? "AD: OPEN" : "TOMORROW", ready ? Palette.ButtonOrange : Palette.ButtonGray, () =>
                {
                    if (!GearChests.FreeAvailable) return;
                    Ads.Rewarded(ok =>
                    {
                        if (!ok) { Toaster.Show("No ad right now. Try again later."); return; }
                        var reward = GearChests.OpenFree();
                        ChestOpening.Show(m.canvas.transform, reward, () => m.Rebuild());
                    });
                }, 320, 120, 44);
                b.GetComponent<RectTransform>().Place(new Vector2(1, 0.5f), new Vector2(-190, 0), new Vector2(320, 120));
                if (ready) UIAnimator.On(b).pulse = 0.04f;
            }
            var kinds = GearChests.Kinds;
            var tiles = UI.Row(content, 470);
            for (int i = 0; i < kinds.Length; i++)
                ArmoryTile(tiles, kinds[i], new Vector2((i + 0.5f) / kinds.Length, 0.5f), m);
        }

        static void ArmoryTile(RectTransform row, GearChests.Kind k, Vector2 anchor, MainMenu m)
        {
            var tile = UI.Panel(row, Color.Lerp(Palette.PanelDark, k.wood, 0.45f), "armory_" + k.id);
            tile.rectTransform.Place(anchor, Vector2.zero, new Vector2(320, 460));
            var glow = UI.Img(tile.transform, SpriteFactory.Glow, k.trim.WithAlpha(0.45f), "glow");
            glow.rectTransform.Place(new Vector2(0.5f, 0.6f), Vector2.zero, new Vector2(300, 300));
            var chest = ChestArt.Create(tile.transform, k.Def, 170);
            chest.Place(new Vector2(0.5f, 0.6f), Vector2.zero, new Vector2(170, 170));
            UIAnimator.On(chest).bob = 5;
            var sw = UI.Img(tile.transform, BlessingIcons.Gear(GearSlot.Weapon, 0), Color.white, "item");
            sw.rectTransform.Place(new Vector2(0.5f, 0.6f), new Vector2(90, -50), new Vector2(90, 90));
            sw.preserveAspect = true;
            UI.Text(tile.transform, k.name.ToUpperInvariant(), 34, Color.white, true).rectTransform.HBand(1, -16, 50, 6, 6, 1f);
            UI.Text(tile.transform, k.blurb, 24, Palette.TextLight, false).rectTransform.HBand(0, 132, 56, 10, 10, 0f);
            var buy = UI.Button(tile.transform, k.price.ToString(), Palette.ButtonGreen, () =>
            {
                if (GearChests.Buy(k, out var reward)) { Sfx.Play("ui_purchase"); ChestOpening.Show(m.canvas.transform, reward, () => m.Rebuild()); }
            }, 260, 96, 42);
            buy.GetComponent<RectTransform>().Place(new Vector2(0.5f, 0), new Vector2(0, 66), new Vector2(260, 96));
            UI.Icon(buy.transform, Currency.Crystals, 50).Place(new Vector2(0, 0.5f), new Vector2(40, 0), new Vector2(50, 50));
        }

        // ------------------------------------------------------------------ cosmetics

        /// <summary>Shop section: card frames and arena themes.</summary>
        public static void CosmeticsShop(RectTransform content, MainMenu m)
        {
            var note = UI.Row(content, 60);
            UI.Text(note, "Looks only: they change how your cards and battlefield look.", 28, Palette.TextDim, false).rectTransform.Stretch();

            var sample = Collection.Gods.SelectMany(g => g.heroes).FirstOrDefault(h => h != null && Profile.IsUnlocked(h))
                         ?? Collection.Gods.SelectMany(g => g.heroes).FirstOrDefault(h => h != null);
            // card frames: the default plus the shop's frames, three to a row
            var ids = new System.Collections.Generic.List<string> { "" };
            ids.AddRange(Cosmetics.Frames.Select(f => f.id));
            for (int i = 0; i < ids.Count; i += 3)
            {
                var row = UI.Row(content, 470);
                for (int k = 0; k < 3 && i + k < ids.Count; k++)
                    FrameTile(row, ids[i + k], sample, new Vector2((k + 0.5f) / 3f, 0.5f), m);
            }

            var head = UI.Row(content, 70);
            UI.Text(head, "BATTLEFIELDS", 40, Palette.Gold, true, TextAlignmentOptions.Left).rectTransform.Stretch(10, 0, 10, 0);
            var worlds = GameDatabase.Instance.worlds;
            var all = new System.Collections.Generic.List<int> { -1 };
            all.AddRange(worlds.Select(w => w.index));
            for (int i = 0; i < all.Count; i += 3)
            {
                var row = UI.Row(content, 440);
                for (int k = 0; k < 3 && i + k < all.Count; k++)
                    ArenaTile(row, all[i + k], new Vector2((k + 0.5f) / 3f, 0.5f), m);
            }
        }

        static void FrameTile(RectTransform row, string id, HeroDefinition sample, Vector2 anchor, MainMenu m)
        {
            bool equipped = (Profile.Data.cardFrame ?? "") == id;
            bool owned = Cosmetics.OwnsFrame(id);
            var f = Cosmetics.Frames.FirstOrDefault(x => x.id == id);
            var tile = UI.Rect(row, "frame_" + (id == "" ? "default" : id));
            tile.Place(anchor, Vector2.zero, new Vector2(300, 460));
            if (sample != null)
            {
                Cosmetics.SuppressAuto = true;
                var cv = CardView.Create(tile, sample, 170, 230, false, false);
                Cosmetics.SuppressAuto = false;
                cv.Rt.Place(new Vector2(0.5f, 1), new Vector2(0, -135), new Vector2(170, 230));
                if (id != "") Cosmetics.Decorate(cv, 170, id);
            }
            UI.Text(tile, id == "" ? "Classic" : f.name, 30, Color.white, true).rectTransform.HBand(1, -270, 44, 0, 0, 1f);
            string label = equipped ? "EQUIPPED" : owned ? "EQUIP" : f.price.ToString();
            var color = equipped ? Palette.ButtonGray : owned ? Palette.ButtonBlue : Palette.ButtonGreen;
            var b = UI.Button(tile, label, color, () =>
            {
                if (equipped) return;
                if (!owned && !Cosmetics.BuyFrame(f)) return;
                Cosmetics.EquipFrame(id);
                Sfx.Play(owned ? "ui_tab" : "ui_purchase");
                m.Rebuild();
            }, 260, 100, 34);
            b.GetComponent<RectTransform>().Place(new Vector2(0.5f, 0), new Vector2(0, 70), new Vector2(260, 100));
            if (!owned) UI.Icon(b.transform, Currency.Crystals, 46).Place(new Vector2(0, 0.5f), new Vector2(38, 0), new Vector2(46, 46));
        }

        static void ArenaTile(RectTransform row, int world, Vector2 anchor, MainMenu m)
        {
            bool equipped = Profile.Data.arenaTheme == world;
            bool owned = Cosmetics.OwnsArena(world);
            var wd = world >= 0 ? GameDatabase.Instance.World(world) : null;
            var tile = UI.Rect(row, "arena_" + world);
            tile.Place(anchor, Vector2.zero, new Vector2(300, 430));
            var frame = UI.Img(tile, SpriteFactory.UIRound(20, 1), equipped ? Palette.Gold : new Color(0.3f, 0.32f, 0.45f), "frame");
            frame.rectTransform.Place(new Vector2(0.5f, 1), new Vector2(0, -120), new Vector2(230, 230));
            if (wd != null)
            {
                var floor = UI.Img(frame.transform, ArenaArt.Floor(wd), Color.white, "floor");
                floor.rectTransform.Stretch(8, 8, 8, 8);
                floor.preserveAspect = false;
            }
            else
            {
                var t = UI.Text(frame.transform, "Each world's own floor", 30, Color.white, true);
                t.rectTransform.Stretch(16, 16, 16, 16);
            }
            UI.Text(tile, wd != null ? wd.displayName : "Classic", 30, Color.white, true).rectTransform.HBand(1, -258, 44, 0, 0, 1f);
            string label = equipped ? "EQUIPPED" : owned ? "EQUIP" : Cosmetics.ArenaPrice.ToString();
            var color = equipped ? Palette.ButtonGray : owned ? Palette.ButtonBlue : Palette.ButtonGreen;
            var b = UI.Button(tile, label, color, () =>
            {
                if (equipped) return;
                if (!owned && !Cosmetics.BuyArena(world)) return;
                Cosmetics.EquipArena(world);
                Sfx.Play(owned ? "ui_tab" : "ui_purchase");
                m.Rebuild();
            }, 260, 100, 34);
            b.GetComponent<RectTransform>().Place(new Vector2(0.5f, 0), new Vector2(0, 70), new Vector2(260, 100));
            if (!owned) UI.Icon(b.transform, Currency.Crystals, 46).Place(new Vector2(0, 0.5f), new Vector2(38, 0), new Vector2(46, 46));
        }
    }
}
