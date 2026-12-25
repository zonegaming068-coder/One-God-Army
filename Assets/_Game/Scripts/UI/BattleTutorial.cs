using System.Linq;
using TMPro;
using UnityEngine;

namespace OneGodArmy
{
    /// <summary>
    /// Hints for a brand-new player's first battle: a bouncing arrow and a line of text show where to tap
    /// (summon a hero, then use the god's power), then step aside. The merge hint is the HUD's own.
    /// </summary>
    public class BattleTutorial : MonoBehaviour
    {
        BattleManager bm;
        RectTransform canvasRt, pointer, ring;
        TextMeshProUGUI line;
        CanvasGroup group;
        int step;
        float timer;

        public static bool ShouldRun(BattleSetup s) =>
            !Profile.Data.tutorialDone && s.mode == GameMode.Campaign && s.world == 0 && s.stage == 0;

        public static void Attach(BattleHUD hud, BattleManager bm)
        {
            var t = hud.gameObject.AddComponent<BattleTutorial>();
            t.bm = bm;
            t.Build((RectTransform)hud.transform);
        }

        void Build(RectTransform root)
        {
            canvasRt = root;
            var o = UI.Rect(root, "tutorial");
            o.Stretch();
            group = o.Group();
            group.alpha = 0f;
            group.blocksRaycasts = false;

            ring = UI.Img(o, SpriteFactory.RingSprite, new Color(1f, 0.9f, 0.4f, 0.9f), "ring").rectTransform;
            ring.sizeDelta = new Vector2(240, 240);
            pointer = UI.Rect(o, "pointer");
            pointer.sizeDelta = new Vector2(110, 110);
            var glow = UI.Img(pointer, SpriteFactory.Glow, new Color(1f, 0.85f, 0.3f, 0.8f), "glow");
            glow.rectTransform.Stretch(-50, -50, -50, -50);
            var arrow = UI.Img(pointer, SpriteFactory.Shaded(SpriteFactory.Shape.Triangle), Palette.Gold, "arrow");
            arrow.rectTransform.Stretch();
            arrow.rectTransform.localRotation = Quaternion.Euler(0, 0, 180f);

            var back = UI.Img(o, SpriteFactory.UIRound(30, 0), new Color(0.03f, 0.04f, 0.12f, 0.85f), "lineBack");
            back.rectTransform.HBand(0.5f, 160, 130, 80, 80);
            line = UI.Text(back.transform, "", 46, Color.white, true);
            line.rectTransform.Stretch(20, 8, 20, 8);
            line.enableAutoSizing = true; line.fontSizeMin = 26; line.fontSizeMax = 46;
        }

        void Update()
        {
            if (bm == null) { Destroy(this); return; }
            bool fighting = bm.state == BattleManager.State.Fighting && !bm.paused;
            timer += Time.unscaledDeltaTime;
            switch (step)
            {
                case 0: // summon a hero
                    if (bm.players.Any(u => u != null && !u.isGod)) { Next(); break; }
                    var card = GetComponentsInChildren<CardView>().FirstOrDefault();
                    Show(fighting && card != null, card != null ? card.Rt : null, "Tap a hero card to SUMMON it!");
                    break;
                case 1: // a short breather, then the god's power
                    Show(false, null, "");
                    if (timer > 4f) Next();
                    break;
                case 2:
                    var btn = transform.Find("safe")?.GetComponentsInChildren<RectTransform>(true).FirstOrDefault(r => r.name.StartsWith("ability_"));
                    if (bm.activeCooldown > 0.5f && timer > 1f && seenReady) { Next(); break; }
                    if (bm.activeCooldown <= 0f) seenReady = true;
                    Show(fighting && seenReady && btn != null, btn, "Tap your god's POWER to strike!");
                    if (timer > 25f) Next();
                    break;
                case 3:
                    Show(fighting, null, "Keep summoning. Two of the same hero can MERGE!");
                    if (timer > 4.5f) Next();
                    break;
                default:
                    group.alpha = Mathf.MoveTowards(group.alpha, 0f, Time.unscaledDeltaTime * 3f);
                    if (group.alpha <= 0f) { Destroy(group.gameObject); Destroy(this); }
                    break;
            }
        }

        bool seenReady;

        void Next() { step++; timer = 0f; }

        void Show(bool on, RectTransform target, string text)
        {
            group.alpha = Mathf.MoveTowards(group.alpha, on ? 1f : 0f, Time.unscaledDeltaTime * 4f);
            if (!on) return;
            line.text = text;
            bool hasTarget = target != null;
            pointer.gameObject.SetActive(hasTarget);
            ring.gameObject.SetActive(hasTarget);
            if (!hasTarget) return;
            // target centre in this canvas's space
            Vector3 world = target.TransformPoint(target.rect.center);
            Vector2 local = canvasRt.InverseTransformPoint(world);
            float bob = Mathf.Abs(Mathf.Sin(Time.unscaledTime * 5f)) * 30f;
            pointer.localPosition = local + new Vector2(0, target.rect.height * 0.5f + 80f + bob);
            ring.localPosition = local;
            float k = 1f + Mathf.Repeat(Time.unscaledTime, 1f) * 0.35f;
            ring.localScale = Vector3.one * k;
            ring.GetComponent<UnityEngine.UI.Image>().color = new Color(1f, 0.9f, 0.4f, 0.9f * (1.35f - k) / 0.35f);
            ring.sizeDelta = Vector2.one * (Mathf.Max(target.rect.width, target.rect.height) + 40f);
        }
    }
}
