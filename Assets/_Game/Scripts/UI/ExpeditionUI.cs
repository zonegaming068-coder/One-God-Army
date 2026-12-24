using System.Linq;
using TMPro;
using UnityEngine;

namespace OneGodArmy
{
    /// <summary>Expeditions popup: three missions, each with its team, time left and loot.</summary>
    public static class ExpeditionUI
    {
        static readonly Color[] MissionColors = { new Color(0.25f, 0.55f, 0.35f), new Color(0.3f, 0.4f, 0.75f), new Color(0.75f, 0.35f, 0.2f) };

        public static void Open(MainMenu m)
        {
            var p = Popup.Open(m.canvas.transform, "EXPEDITIONS", 980, 1560, new Color(0.12f, 0.16f, 0.24f));
            p.onClose += m.Rebuild;
            var b = p.body;
            UI.Text(b, "Send your 3 strongest free heroes on a mission. They still fight for you while away.", 28, Palette.TextLight, false)
                .rectTransform.HBand(1, -125, 90, 50, 50, 1f);
            for (int i = 0; i < Expeditions.Missions.Length; i++) Row(m, p, b, i);
        }

        static void Row(MainMenu m, Popup p, RectTransform b, int i)
        {
            var mission = Expeditions.Missions[i];
            var run = Expeditions.Running(i);
            var panel = UI.Panel(b, Color.Lerp(Palette.PanelDark, MissionColors[i], 0.35f), "mission" + i);
            panel.rectTransform.Place(new Vector2(0.5f, 1), new Vector2(0, -425 - i * 390), new Vector2(900, 360));
            var t = panel.transform;
            UI.Text(t, $"{mission.name.ToUpper()}\n<size=60%><color=#A9B4D6>{mission.place}  •  {mission.hours:0} hour{(mission.hours == 1 ? "" : "s")}</color></size>", 44, Color.white, true, TextAlignmentOptions.Left)
                .rectTransform.HBand(1, -20, 110, 30, 30, 1f);

            var team = run != null ? run.heroes.Select(GameDatabase.Instance.Hero).Where(h => h != null).ToList() : Expeditions.BestFree();
            for (int k = 0; k < team.Count; k++)
            {
                var h = team[k];
                var frame = UI.Img(t, SpriteFactory.UIRound(18, 1), Palette.Of(h.rarity), "hero");
                frame.rectTransform.Place(new Vector2(0, 0), new Vector2(95 + k * 140, 125), new Vector2(124, 124));
                var pv = PortraitView.Create(frame.transform, h.visual, Palette.Of(h.rarity), false, 110);
                pv.GetComponent<RectTransform>().Place(new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(110, 110));
                pv.animate = run == null;
                if (run != null) pv.gameObject.AddComponent<CanvasGroup>().alpha = 0.75f;
            }

            var loot = Expeditions.Preview(i, run != null ? run.power : Expeditions.TeamPower(team));
            string reward = $"<color=#FFD54A>{UI.Format(loot.gold)} Gold</color>   <color=#86EFAC>{loot.essence} Essence</color>" + (loot.crystals > 0 ? $"   <color=#7FE7FF>{loot.crystals} Crystals</color>" : "")
                + $"\n<size=85%>{(mission.gearChance >= 1f ? "Equipment" : $"{mission.gearChance * 100:0}% chance of equipment")}</size>";
            UI.Text(t, reward, 30, Palette.TextLight, false, TextAlignmentOptions.Right).rectTransform.Place(new Vector2(1, 0), new Vector2(-250, 190), new Vector2(460, 90));

            var btnRt = new Vector2(-150, 75);
            if (run == null)
            {
                var send = UI.Button(t, "SEND", Palette.ButtonGreen, () =>
                {
                    if (Expeditions.Send(i)) { Fx.Shake(0.04f); p.onClose -= m.Rebuild; p.Close(); m.Rebuild(); Open(m); }
                }, 240, 110, 46);
                send.GetComponent<RectTransform>().Place(new Vector2(1, 0), btnRt, new Vector2(240, 110));
                if (team.Count == 0) send.SetInteractable(false, Palette.ButtonGreen);
                else UIAnimator.On(send.transform).pulse = 0.04f;
            }
            else if (Expeditions.Done(run))
            {
                var claim = UI.Button(t, "CLAIM", Palette.ButtonOrange, () =>
                {
                    var l = Expeditions.Claim(i);
                    Fx.Shake(0.06f);
                    Toaster.Show($"+{UI.Format(l.gold)} Gold, +{l.essence} Essence" + (l.crystals > 0 ? $", +{l.crystals} Crystals" : "") + (l.gear != null ? $", {Palette.Name(l.gear.rarity)} {Gear.Name(l.gear)}!" : ""));
                    p.onClose -= m.Rebuild; p.Close(); m.Rebuild(); Open(m);
                }, 240, 110, 46);
                claim.GetComponent<RectTransform>().Place(new Vector2(1, 0), btnRt, new Vector2(240, 110));
                UIAnimator.On(claim.transform).pulse = 0.07f;
            }
            else
            {
                var timer = UI.Text(t, "", 40, Palette.Gold, true);
                timer.rectTransform.Place(new Vector2(1, 0), btnRt, new Vector2(260, 100));
                var tick = timer.gameObject.AddComponent<ExpeditionTimer>();
                tick.run = run; tick.label = timer;
                tick.onDone = () => { if (p) { p.onClose -= m.Rebuild; p.Close(); m.Rebuild(); Open(m); } };
            }
        }
    }

    /// <summary>Counts an expedition down and refreshes the popup when it is back.</summary>
    public class ExpeditionTimer : MonoBehaviour
    {
        public ExpeditionData run;
        public TextMeshProUGUI label;
        public System.Action onDone;
        float next;

        void Update()
        {
            if (Time.unscaledTime < next) return;
            next = Time.unscaledTime + 0.5f;
            var left = Expeditions.Left(run);
            if (left <= System.TimeSpan.Zero) { enabled = false; onDone?.Invoke(); return; }
            label.text = "BACK IN\n" + Expeditions.Format(left);
        }
    }
}
