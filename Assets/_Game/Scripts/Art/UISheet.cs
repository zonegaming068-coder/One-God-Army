using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace OneGodArmy
{
    /// <summary>UI (uGUI Image) sheet animation on unscaled time; destroys itself when done unless it loops or holds.</summary>
    public class UISheet : MonoBehaviour
    {
        SheetLibrary.Sheet sheet;
        Image img;
        float t, speed = 1f;
        bool loop, hold;
        Action onDone;

        public static UISheet Play(Transform parent, string key, Vector2 anchor, Vector2 pos, Vector2 size, Color tint,
            bool loop = false, bool holdLast = false, float speed = 1f, Action onDone = null)
        {
            var lib = SheetLibrary.UI;
            var s = lib != null ? lib.Get(key) : null;
            if (s == null || parent == null) { onDone?.Invoke(); return null; }
            var go = new GameObject("uiSheet_" + key, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var rt = (RectTransform)go.transform;
            rt.anchorMin = rt.anchorMax = anchor;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
            var img = go.AddComponent<Image>();
            img.raycastTarget = false;
            img.preserveAspect = true;
            img.sprite = s.frames[0];
            img.color = tint;
            var u = go.AddComponent<UISheet>();
            u.sheet = s; u.img = img; u.loop = loop; u.hold = holdLast; u.speed = speed; u.onDone = onDone;
            return u;
        }

        public Image Image => img;
        public float Length => sheet.Length / Mathf.Max(0.01f, speed);

        void Update()
        {
            t += Time.unscaledDeltaTime * speed;
            int n = sheet.frames.Length;
            int f = Mathf.FloorToInt(t * sheet.fps);
            if (f >= n && !loop)
            {
                if (hold) { img.sprite = sheet.frames[n - 1]; enabled = false; onDone?.Invoke(); return; }
                onDone?.Invoke();
                Destroy(gameObject);
                return;
            }
            img.sprite = sheet.frames[f % n];
        }
    }
}
