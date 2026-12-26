using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace OneGodArmy
{
    /// <summary>
    /// Lucky wheel: one free spin a day, plus one more for an ad where the site has ads.
    /// The prize is decided and paid when the spin starts, then the wheel turns to show it.
    /// </summary>
    public static class LuckyWheel
    {
        public struct Prize
        {
            public string label;
            public Currency currency;
            public int amount;
            public ChestId chest;
            public bool isChest;
            public int weight;
            public Color color;
        }

        public static readonly Prize[] Prizes =
        {
            new Prize { label = "300 Gold", currency = Currency.Gold, amount = 300, weight = 22, color = new Color(0.86f, 0.62f, 0.12f) },
            new Prize { label = "10 Crystals", currency = Currency.Crystals, amount = 10, weight = 18, color = new Color(0.16f, 0.5f, 0.85f) },
            new Prize { label = "60 Essence", currency = Currency.Essence, amount = 60, weight = 14, color = new Color(0.55f, 0.28f, 0.78f) },
            new Prize { label = "800 Gold", currency = Currency.Gold, amount = 800, weight = 14, color = new Color(0.86f, 0.62f, 0.12f) },
            new Prize { label = "Basic Chest", isChest = true, chest = ChestId.Basic, weight = 10, color = new Color(0.55f, 0.33f, 0.16f) },
            new Prize { label = "25 Crystals", currency = Currency.Crystals, amount = 25, weight = 10, color = new Color(0.16f, 0.5f, 0.85f) },
            new Prize { label = "2000 Gold", currency = Currency.Gold, amount = 2000, weight = 8, color = new Color(0.86f, 0.62f, 0.12f) },
            new Prize { label = "Royal Chest", isChest = true, chest = ChestId.Royal, weight = 4, color = new Color(0.85f, 0.2f, 0.25f) },
        };

        public const int FreeSpins = 1, AdSpins = 1;

        static int UsedToday => Profile.Data.wheelDate == Profile.Today ? Profile.Data.wheelSpins : 0;
        public static bool FreeAvailable => UsedToday < FreeSpins;
        public static bool AdAvailable => Ads.Available && UsedToday >= FreeSpins && UsedToday < FreeSpins + AdSpins;

        /// <summary>Picks a prize, pays it and saves. Returns its index on the wheel.</summary>
        public static int Spin()
        {
            int total = 0;
            foreach (var p in Prizes) total += p.weight;
            int roll = Random.Range(0, total), idx = 0;
            for (; idx < Prizes.Length - 1; idx++) { roll -= Prizes[idx].weight; if (roll < 0) break; }
            var prize = Prizes[idx];
            if (prize.isChest) Profile.Data.chestInventory.Add(prize.chest);
            else Profile.Add(prize.currency, prize.amount);
            Profile.Data.wheelSpins = UsedToday + 1;
            Profile.Data.wheelDate = Profile.Today;
            Profile.Save();
            return idx;
        }

        // ------------------------------------------------------------------ UI

        public static void Open(MainMenu m)
        {
            var p = Popup.Open(m.canvas.transform, "LUCKY WHEEL", 940, 1300, new Color(0.12f, 0.1f, 0.3f));
            var b = p.body;
            const float size = 640f;
            int n = Prizes.Length;
            float seg = 360f / n;

            var glow = UI.Img(b, SpriteFactory.Glow, Palette.Gold.WithAlpha(0.45f), "glow");
            glow.rectTransform.Place(new Vector2(0.5f, 1), new Vector2(0, -440), new Vector2(size + 260, size + 260));
            var rim = UI.Img(b, SpriteFactory.Shaded(SpriteFactory.Shape.Circle), Palette.Gold, "rim");
            rim.rectTransform.Place(new Vector2(0.5f, 1), new Vector2(0, -440), new Vector2(size + 44, size + 44));

            var wheel = UI.Rect(b, "wheel");
            wheel.Place(new Vector2(0.5f, 1), new Vector2(0, -440), new Vector2(size, size));
            for (int i = 0; i < n; i++)
            {
                var s = UI.Img(wheel, SpriteFactory.Flat(SpriteFactory.Shape.Circle), i % 2 == 0 ? Prizes[i].color : Color.Lerp(Prizes[i].color, Color.black, 0.22f), "seg" + i);
                s.rectTransform.Stretch();
                s.type = Image.Type.Filled;
                s.fillMethod = Image.FillMethod.Radial360;
                s.fillOrigin = (int)Image.Origin360.Top;
                s.fillClockwise = true;
                s.fillAmount = 1f / n;
                s.rectTransform.localRotation = Quaternion.Euler(0, 0, -i * seg);

                float a = (i + 0.5f) * seg;
                var holder = UI.Rect(wheel, "label" + i);
                holder.Place(new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(0, 0));
                holder.localRotation = Quaternion.Euler(0, 0, -a);
                var t = UI.Text(holder, Prizes[i].isChest ? Prizes[i].label : Prizes[i].label.Replace(" ", "\n"), 34, Color.white, true);
                t.rectTransform.Place(new Vector2(0.5f, 0.5f), new Vector2(0, size * 0.33f), new Vector2(170, 110));
                t.outlineWidth = 0.2f;
                t.outlineColor = new Color32(30, 20, 10, 255);
            }
            for (int i = 0; i < n; i++)
            {
                var line = UI.Img(wheel, SpriteFactory.Flat(SpriteFactory.Shape.Box), new Color(1f, 0.92f, 0.65f, 0.9f), "line" + i);
                line.rectTransform.pivot = new Vector2(0.5f, 0f);
                line.rectTransform.Place(new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(6, size * 0.5f));
                line.rectTransform.localRotation = Quaternion.Euler(0, 0, -i * seg);
            }
            var hub = UI.Img(wheel, SpriteFactory.Shaded(SpriteFactory.Shape.Circle), Palette.Gold, "hub");
            hub.rectTransform.Place(new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(120, 120));
            var star = UI.Img(hub.transform, BlessingIcons.Ui(BlessingIcons.UiIcon.Star), Color.white, "star");
            star.rectTransform.Stretch(18, 18, 18, 18);
            star.preserveAspect = true;

            var pointer = UI.Img(b, SpriteFactory.Shaded(SpriteFactory.Shape.Triangle), Palette.ButtonRed, "pointer");
            pointer.rectTransform.Place(new Vector2(0.5f, 1), new Vector2(0, -440 + size * 0.5f + 6), new Vector2(70, 80));
            pointer.rectTransform.localRotation = Quaternion.Euler(0, 0, 180);

            var info = UI.Text(b, "", 32, Palette.TextLight, false);
            info.rectTransform.HBand(0, 290, 60, 40, 40, 0f);

            Button spinBtn = null;
            bool spinning = false;
            void Refresh()
            {
                if (spinBtn != null) Object.Destroy(spinBtn.gameObject);
                spinBtn = null;
                if (FreeAvailable)
                {
                    info.text = "One free spin every day";
                    spinBtn = UI.Button(b, "FREE SPIN", Palette.ButtonGreen, () => Go(false), 520, 140, 54);
                }
                else if (AdAvailable)
                {
                    info.text = "Watch an ad for one more spin today";
                    spinBtn = UI.Button(b, "AD: SPIN", Palette.ButtonOrange, () => Go(true), 520, 140, 54);
                }
                else
                {
                    info.text = "Come back tomorrow for more spins";
                    spinBtn = UI.Button(b, "TOMORROW", Palette.ButtonGray, () => { }, 520, 140, 54);
                }
                spinBtn.GetComponent<RectTransform>().Place(new Vector2(0.5f, 0), new Vector2(0, 140), new Vector2(520, 140));
                if (FreeAvailable || AdAvailable) UIAnimator.On(spinBtn).pulse = 0.04f;
            }

            void Go(bool ad)
            {
                if (spinning) return;
                if (ad)
                {
                    Ads.Rewarded(ok =>
                    {
                        if (!ok) { Toaster.Show("No ad right now. Try again later."); return; }
                        if (p != null && AdAvailable) StartSpin();
                    });
                }
                else if (FreeAvailable) StartSpin();
            }

            void StartSpin()
            {
                spinning = true;
                int idx = Spin();
                if (spinBtn != null) spinBtn.interactable = false;
                Sfx.Play("ui_click");
                p.StartCoroutine(Turn(wheel, (idx + 0.5f) * seg + Random.Range(-seg * 0.3f, seg * 0.3f), () =>
                {
                    spinning = false;
                    var prize = Prizes[idx];
                    Sfx.Play(prize.isChest || prize.weight <= 8 ? "ui_reward" : "ui_gold");
                    Fx.Shake(prize.weight <= 8 ? 0.08f : 0.04f);
                    Toaster.Show("+" + prize.label + (prize.isChest ? "  (CHESTS)" : ""));
                    Refresh();
                    m.Rebuild();
                }));
            }

            Refresh();
        }

        static IEnumerator Turn(RectTransform wheel, float targetAngle, System.Action done)
        {
            float start = wheel.localEulerAngles.z % 360f;
            float end = 360f * 6f + targetAngle;
            const float dur = 4.2f;
            float tick = 0f, last = start;
            for (float t = 0; t < dur; t += Time.unscaledDeltaTime)
            {
                if (wheel == null) yield break;
                float k = 1f - Mathf.Pow(1f - t / dur, 3f);
                float z = Mathf.Lerp(start, end, k);
                wheel.localRotation = Quaternion.Euler(0, 0, z);
                tick += z - last; last = z;
                if (tick >= 45f) { tick -= 45f; Sfx.Play("ui_tab"); }
                yield return null;
            }
            if (wheel != null) wheel.localRotation = Quaternion.Euler(0, 0, end);
            done?.Invoke();
        }
    }
}
