using TMPro;
using UnityEngine;

namespace OneGodArmy
{
    /// <summary>Battle HUD: the "x23 COMBO" counter on the right, its punch on every kill and the milestone pop.</summary>
    public class ComboCounter : MonoBehaviour
    {
        BattleManager bm;
        RectTransform root;
        TextMeshProUGUI count, label;
        CanvasGroup group;
        float punch, visible;

        public static ComboCounter Create(RectTransform parent, BattleManager bm)
        {
            var rt = UI.Rect(parent, "combo");
            rt.Place(new Vector2(1f, 0.74f), new Vector2(-190, 0), new Vector2(360, 170));
            var c = rt.gameObject.AddComponent<ComboCounter>();
            c.bm = bm; c.root = rt;
            c.group = rt.Group();
            c.group.blocksRaycasts = false; c.group.alpha = 0;
            c.count = UI.Text(rt, "", 92, Color.white, true, TextAlignmentOptions.Right);
            c.count.rectTransform.Stretch(0, 0, 20, 50);
            c.count.textWrappingMode = TextWrappingModes.NoWrap;
            c.label = UI.Text(rt, "COMBO", 40, Palette.Gold, true, TextAlignmentOptions.Right);
            c.label.rectTransform.HBand(0, 30, 50, 0, 20, 0f);
            bm.ComboChanged += c.OnCombo;
            bm.ComboMilestone += c.OnMilestone;
            return c;
        }

        void OnDestroy()
        {
            if (bm == null) return;
            bm.ComboChanged -= OnCombo;
            bm.ComboMilestone -= OnMilestone;
        }

        static Color Tier(int n) =>
            n >= 100 ? new Color(1f, 0.35f, 0.95f) :
            n >= 50 ? new Color(1f, 0.3f, 0.25f) :
            n >= 25 ? new Color(1f, 0.6f, 0.15f) :
            n >= 10 ? new Color(1f, 0.88f, 0.3f) : Color.white;

        void OnCombo(int n)
        {
            if (n < 3) return;
            count.text = "x" + n;
            var col = Tier(n);
            count.Gradient(Color.Lerp(col, Color.white, 0.55f), col);
            punch = Mathf.Min(0.45f, 0.2f + n * 0.002f);
            visible = 1f;
        }

        void OnMilestone(int n, int gold)
        {
            var b = UI.Rect(root.parent, "comboPop");
            b.HBand(0.55f, 0, 160);
            var t = UI.Text(b, $"x{n} COMBO!", 110, Color.white, true);
            t.rectTransform.Stretch(30, 0, 30, 50);
            var col = Tier(n);
            t.Gradient(Color.Lerp(col, Color.white, 0.5f), col);
            t.enableAutoSizing = true; t.fontSizeMin = 50; t.fontSizeMax = 110;
            var g = UI.Text(b, $"+{gold} Gold  +Mana", 44, Palette.Gold, true);
            g.rectTransform.HBand(0, 20, 54, 0, 0, 0f);
            var grp = b.Group(); grp.blocksRaycasts = false;
            UI.TweenScale(b, new Vector3(0.3f, 0.3f, 1), Vector3.one, 0.4f, Ease.OutBack);
            UI.TweenAlpha(grp, 1, 0, 0.4f, 0.9f, () => { if (b) Destroy(b.gameObject); });
            Fx.Shake(n >= 50 ? 0.12f : 0.07f);
        }

        void Update()
        {
            if (bm == null) return;
            if (bm.combo < 3) visible = Mathf.MoveTowards(visible, 0f, Time.unscaledDeltaTime * 3f);
            group.alpha = visible;
            punch = Mathf.MoveTowards(punch, 0f, Time.unscaledDeltaTime * 2.2f);
            // the label shrinks as the window runs out, so the player sees the chain about to break
            float left = Mathf.Clamp01(bm.comboTimer / BattleManager.ComboWindow);
            root.localScale = Vector3.one * (1f + punch);
            label.text = bm.combo >= 3 ? "COMBO" : "";
            label.alpha = 0.45f + 0.55f * left;
        }
    }
}
