using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace OneGodArmy
{
    /// <summary>
    /// UI animations from the Hero &amp; Effects pack (Resources/Sheets/UISheets), played on a persistent overlay
    /// canvas above menus and the battle HUD. Purely visual: reward, upgrade and navigation logic stays where it was;
    /// with no library every call is a no-op.
    /// </summary>
    public class UIFx : MonoBehaviour
    {
        static UIFx inst;
        RectTransform root;
        public static bool Enabled = true;

        static UIFx Instance
        {
            get
            {
                if (inst == null)
                {
                    var c = UI.CreateCanvas("[UIFx]", 950);
                    DontDestroyOnLoad(c.gameObject);
                    var gr = c.GetComponent<GraphicRaycaster>();
                    if (gr) Destroy(gr); // never blocks input
                    inst = c.gameObject.AddComponent<UIFx>();
                    inst.root = (RectTransform)c.transform;
                }
                return inst;
            }
        }

        public static RectTransform Root => Instance.root;

        public static string ChestKey(Rarity r) => r switch
        {
            Rarity.SuperRare => "chest_open_super_rare", Rarity.Epic => "chest_open_epic", Rarity.Mythic => "chest_open_mythic",
            Rarity.Legendary => "chest_open_legendary", _ => "chest_open_rare",
        };

        /// <summary>Centre-screen celebration (level up, hero / god upgrade).</summary>
        public static void Celebrate(string key, float size = 900f)
        {
            if (!Enabled) return;
            UISheet.Play(Root, key, new Vector2(0.5f, 0.55f), Vector2.zero, new Vector2(size, size), Color.white);
        }

        /// <summary>Short screen transition (menu &lt;-&gt; battle): dark veil + expanding sheet, input never blocked.</summary>
        public static void Transition()
        {
            if (!Enabled || SheetLibrary.UI == null) return;
            Instance.StartCoroutine(Instance.TransitionRoutine());
        }

        IEnumerator TransitionRoutine()
        {
            var veil = UI.Img(root, SpriteFactory.Solid, new Color(0.02f, 0.02f, 0.07f, 1f), "transitionVeil");
            veil.raycastTarget = false;
            veil.rectTransform.Stretch(-60, -60, -60, -60);
            var sheet = UISheet.Play(root, "screen_transition", new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1500, 1500), Color.white, false, false, 1.4f);
            float t = 0f, dur = 0.45f;
            while (t < dur)
            {
                t += Time.unscaledDeltaTime;
                veil.color = new Color(0.02f, 0.02f, 0.07f, 0.85f * (1f - t / dur));
                yield return null;
            }
            Destroy(veil.gameObject);
        }

        /// <summary>Flying coins / crystals from a screen point (or the screen centre) into a currency counter.</summary>
        public static void FlyTo(RectTransform target, Currency c, int count, Vector2? fromScreen = null)
        {
            if (!Enabled || target == null || SheetLibrary.UI == null) return;
            string key = c == Currency.Crystals ? "flying_crystal" : c == Currency.Gold ? "flying_coin" : null;
            if (key == null) return;
            Instance.StartCoroutine(Instance.FlyRoutine(target, key, Mathf.Clamp(count, 3, 10), fromScreen));
        }

        IEnumerator FlyRoutine(RectTransform target, string key, int n, Vector2? fromScreen)
        {
            var canvas = root.GetComponent<Canvas>();
            Vector2 ToLocal(Vector2 screen) { RectTransformUtility.ScreenPointToLocalPointInRectangle(root, screen, null, out var l); return l; }
            Vector2 from = ToLocal(fromScreen ?? new Vector2(Screen.width * 0.5f, Screen.height * 0.5f));
            for (int i = 0; i < n; i++)
            {
                if (target == null) yield break;
                Vector2 to = ToLocal(RectTransformUtility.WorldToScreenPoint(null, target.position));
                var s = UISheet.Play(root, key, new Vector2(0.5f, 0.5f), from, new Vector2(110, 110), Color.white, true, false, 1.5f);
                if (s != null) StartCoroutine(Fly((RectTransform)s.transform, from + Random.insideUnitCircle * 140f, to, 0.55f + i * 0.03f));
                yield return new WaitForSecondsRealtime(0.05f);
            }
        }

        IEnumerator Fly(RectTransform rt, Vector2 a, Vector2 b, float dur)
        {
            float t = 0f;
            var mid = (a + b) * 0.5f + new Vector2(Random.Range(-220f, 220f), 160f);
            while (t < dur && rt != null)
            {
                t += Time.unscaledDeltaTime;
                float k = Mathf.Clamp01(t / dur);
                float e = k * k * (3f - 2f * k);
                rt.anchoredPosition = Vector2.Lerp(Vector2.Lerp(a, mid, e), Vector2.Lerp(mid, b, e), e);
                rt.localScale = Vector3.one * Mathf.Lerp(1.1f, 0.6f, k);
                yield return null;
            }
            if (rt != null) Destroy(rt.gameObject);
        }

        /// <summary>Sheet layered behind a UI element (banner bands, card reveals), parented to it so it follows its tweens.</summary>
        public static UISheet Behind(RectTransform element, string key, Vector2 size, bool loop = false, bool holdLast = false, float speed = 1f, bool preserveAspect = true)
        {
            if (!Enabled || element == null) return null;
            var s = UISheet.Play(element, key, new Vector2(0.5f, 0.5f), Vector2.zero, size, Color.white, loop, holdLast, speed);
            if (s != null) { s.transform.SetAsFirstSibling(); s.Image.preserveAspect = preserveAspect; }
            return s;
        }
    }
}
