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
            new Prize { label = "300 Gold", currency = Currency.Gold, amount = 300, weight = 22, color = new Color(0.98f, 0.66f, 0.1f) },
            new Prize { label = "10 Crystals", currency = Currency.Crystals, amount = 10, weight = 18, color = new Color(0.12f, 0.5f, 1f) },
            new Prize { label = "60 Essence", currency = Currency.Essence, amount = 60, weight = 14, color = new Color(0.62f, 0.25f, 0.92f) },
            new Prize { label = "800 Gold", currency = Currency.Gold, amount = 800, weight = 14, color = new Color(0.98f, 0.66f, 0.1f) },
            new Prize { label = "Basic Chest", isChest = true, chest = ChestId.Basic, weight = 10, color = new Color(0.2f, 0.72f, 0.35f) },
            new Prize { label = "25 Crystals", currency = Currency.Crystals, amount = 25, weight = 10, color = new Color(0.12f, 0.5f, 1f) },
            new Prize { label = "2000 Gold", currency = Currency.Gold, amount = 2000, weight = 8, color = new Color(0.98f, 0.66f, 0.1f) },
            new Prize { label = "Royal Chest", isChest = true, chest = ChestId.Royal, weight = 4, color = new Color(0.92f, 0.18f, 0.28f) },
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

            const float cy = -470f;
            // backdrop: slow golden rays and a warm glow behind the wheel
            var rays = UI.Img(b, OrnateArt.Rays, new Color(1f, 0.82f, 0.4f, 0.32f), "rays");
            rays.raycastTarget = false;
            rays.rectTransform.Place(new Vector2(0.5f, 1), new Vector2(0, cy), new Vector2(size + 420, size + 420));
            UIAnimator.On(rays).spin = 6f;
            var glow = UI.Img(b, SpriteFactory.Glow, new Color(1f, 0.7f, 0.25f, 0.5f), "glow");
            glow.raycastTarget = false;
            glow.rectTransform.Place(new Vector2(0.5f, 1), new Vector2(0, cy), new Vector2(size + 200, size + 200));

            var shadow = UI.Img(b, SpriteFactory.Glow, new Color(0, 0, 0, 0.55f), "shadow");
            shadow.raycastTarget = false;
            shadow.rectTransform.Place(new Vector2(0.5f, 1), new Vector2(10, cy - 18), new Vector2(size + 60, size + 60));

            var wheel = UI.Rect(b, "wheel");
            wheel.Place(new Vector2(0.5f, 1), new Vector2(0, cy), new Vector2(size, size));
            var colors = new Color[n];
            for (int i = 0; i < n; i++) colors[i] = Prizes[i].color;
            var face = UI.Img(wheel, OrnateArt.WheelFace(colors), Color.white, "face");
            face.raycastTarget = false;
            face.rectTransform.Stretch();
            for (int i = 0; i < n; i++)
            {
                // prize picture and amount, reading outwards from the hub
                float a = (i + 0.5f) * seg;
                var holder = UI.Rect(wheel, "prize" + i);
                holder.Place(new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
                holder.localRotation = Quaternion.Euler(0, 0, -a);
                var pr = Prizes[i];
                RectTransform pic = pr.isChest ? ChestArt.Create(holder, GameDatabase.Instance.Chest(pr.chest), 92) : UI.Icon(holder, pr.currency, 78);
                pic.Place(new Vector2(0.5f, 0.5f), new Vector2(0, size * 0.355f), pic.sizeDelta);
                var t = UI.Text(holder, pr.isChest ? pr.label.Split(' ')[0].ToUpperInvariant() : UI.Format(pr.amount), pr.isChest ? 26 : 38, Color.white, true);
                t.rectTransform.Place(new Vector2(0.5f, 0.5f), new Vector2(0, size * 0.235f), new Vector2(170, 50));
                t.outlineWidth = 0.25f;
                t.outlineColor = new Color32(25, 12, 4, 255);
                t.raycastTarget = false;
            }
            // rim lights
            var bulbs = new Image[n * 2];
            for (int i = 0; i < bulbs.Length; i++)
            {
                float a = (i + 0.5f) * 360f / bulbs.Length * Mathf.Deg2Rad;
                var bl = UI.Img(wheel, OrnateArt.Bulb, Color.white, "bulb" + i);
                bl.raycastTarget = false;
                bl.rectTransform.Place(new Vector2(0.5f, 0.5f), new Vector2(Mathf.Sin(a), Mathf.Cos(a)) * size * 0.4675f, new Vector2(48, 48));
                bulbs[i] = bl;
            }
            var lights = wheel.gameObject.AddComponent<WheelLights>();
            lights.bulbs = bulbs;
            var hub = UI.Img(wheel, OrnateArt.Hub, Color.white, "hub");
            hub.raycastTarget = false;
            hub.rectTransform.Place(new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(150, 150));

            var pointer = UI.Img(b, OrnateArt.Pointer, Color.white, "pointer");
            pointer.raycastTarget = false;
            pointer.rectTransform.pivot = new Vector2(0.5f, 0.75f);
            pointer.rectTransform.Place(new Vector2(0.5f, 1), new Vector2(0, cy + size * 0.5f + 30f), new Vector2(110, 110));
            lights.pointer = pointer.rectTransform;
            lights.wheel = wheel;
            lights.segment = seg;

            var info = UI.Text(b, "", 32, Palette.TextLight, false);
            info.rectTransform.HBand(0, 260, 60, 40, 40, 0f);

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
                lights.spinning = true;
                int idx = Spin();
                if (spinBtn != null) spinBtn.interactable = false;
                Sfx.Play("ui_click");
                p.StartCoroutine(Turn(wheel, (idx + 0.5f) * seg + Random.Range(-seg * 0.3f, seg * 0.3f), () =>
                {
                    spinning = false;
                    lights.spinning = false;
                    lights.Celebrate();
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

    /// <summary>Wheel rim lights (chase while spinning, slow twinkle when idle, flash on a win) and the pointer
    /// flicking back as each divider passes it.</summary>
    public class WheelLights : MonoBehaviour
    {
        public Image[] bulbs;
        public RectTransform pointer, wheel;
        public float segment = 45f;
        public bool spinning;
        float t, flash, kick, lastZ;

        public void Celebrate() => flash = 1.6f;

        void Update()
        {
            float dt = Time.unscaledDeltaTime;
            t += dt;
            flash = Mathf.Max(0f, flash - dt);
            for (int i = 0; i < bulbs.Length; i++)
            {
                float on;
                if (flash > 0f) on = Mathf.Repeat(t * 6f, 1f) < 0.5f ? 1f : 0.25f;
                else if (spinning) on = Mathf.Repeat(t * 10f - i * 0.5f, 3f) < 1f ? 1f : 0.3f;
                else on = (i % 2 == (int)(t * 1.2f) % 2) ? 1f : 0.45f;
                bulbs[i].color = new Color(1f, 0.85f + 0.15f * on, 0.45f + 0.55f * on, 0.55f + 0.45f * on);
            }
            if (pointer == null || wheel == null) return;
            float z = wheel.localEulerAngles.z;
            if (Mathf.FloorToInt(z / segment) != Mathf.FloorToInt(lastZ / segment) && spinning) kick = 1f;
            lastZ = z;
            kick = Mathf.Max(0f, kick - dt * 6f);
            pointer.localRotation = Quaternion.Euler(0, 0, -kick * 18f);
        }
    }
}
