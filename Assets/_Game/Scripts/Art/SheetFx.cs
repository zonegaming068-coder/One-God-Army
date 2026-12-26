using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace OneGodArmy
{
    /// <summary>Pooled world-space sheet player (one SpriteRenderer per active effect, recycled).</summary>
    public class SheetFx : MonoBehaviour
    {
        class Entry
        {
            public SpriteRenderer r;
            public SheetLibrary.Sheet sheet;
            public float t, speed, loopFor, baseAlpha;
            public Transform follow;
            public Vector3 offset;
            public bool active, followed;
            public float started;
        }

        const int MaxActive = 96; // hard cap for mobile / WebGL: the oldest effect is recycled
        static SheetFx inst;
        readonly List<Entry> pool = new List<Entry>();
        readonly Dictionary<(object, string), float> throttle = new Dictionary<(object, string), float>();
        public static bool Enabled = true;

        static SheetFx Instance
        {
            get
            {
                if (inst == null) inst = new GameObject("[SheetFx]").AddComponent<SheetFx>();
                return inst;
            }
        }

        /// <summary>True if this key may play now for this owner (at most once per interval).</summary>
        public static bool Throttle(object owner, string key, float interval)
        {
            var d = Instance.throttle;
            var k = (owner, key);
            float now = Time.time;
            if (d.TryGetValue(k, out var last) && now - last < interval) return false;
            if (d.Count > 512) d.Clear();
            d[k] = now;
            return true;
        }

        /// <summary>Plays a VFX sheet. size = world size of the full source frame. follow keeps it on a moving unit.
        /// loopFor &gt; 0 keeps looping that many seconds (statuses, shields).</summary>
        public static bool Play(string key, Vector3 pos, float size, Color color, bool additive = true, int order = 19000,
            Transform follow = null, float loopFor = 0f, float speed = 1f, float rotation = 0f)
        {
            if (!Enabled) return false;
            var lib = SheetLibrary.Fx;
            var s = lib != null ? lib.Get(key) : null;
            if (s == null) return false;
            var e = Instance.Get();
            e.sheet = s;
            e.t = 0f;
            e.speed = speed;
            e.loopFor = loopFor;
            e.follow = follow;
            e.followed = follow != null;
            e.offset = follow ? pos - follow.position : Vector3.zero;
            e.baseAlpha = color.a;
            e.started = Time.time;
            e.r.sprite = s.frames[0];
            if (s.fullColor) { color = new Color(1f, 1f, 1f, Mathf.Max(0.9f, color.a)); additive = false; }
            e.baseAlpha = color.a;
            e.r.sharedMaterial = additive ? Mats.Additive : Mats.Sprite;
            e.r.sortingOrder = order;
            e.r.color = color;
            e.r.transform.position = pos;
            e.r.transform.rotation = Quaternion.Euler(0, 0, rotation);
            e.r.transform.localScale = Vector3.one * (size / Mathf.Max(0.01f, s.frameWorld));
            e.r.gameObject.SetActive(true);
            e.active = true;
            return true;
        }

        public static void ClearAll()
        {
            if (inst == null) return;
            foreach (var e in inst.pool) { e.active = false; e.follow = null; if (e.r) e.r.gameObject.SetActive(false); }
            inst.throttle.Clear();
        }

        public static int ActiveCount { get { if (inst == null) return 0; int n = 0; foreach (var e in inst.pool) if (e.active) n++; return n; } }

        Entry Get()
        {
            Entry oldest = null;
            int active = 0;
            foreach (var e in pool)
            {
                if (!e.active) return e;
                active++;
                if (oldest == null || e.started < oldest.started) oldest = e;
            }
            if (active >= MaxActive && oldest != null) return oldest;
            var go = new GameObject("sheetFx");
            go.transform.SetParent(transform, false);
            var n = new Entry { r = go.AddComponent<SpriteRenderer>() };
            pool.Add(n);
            return n;
        }

        void Update()
        {
            float dt = Time.deltaTime;
            for (int i = 0; i < pool.Count; i++)
            {
                var e = pool[i];
                if (!e.active) continue;
                e.t += dt * e.speed;
                var s = e.sheet;
                int n = s.frames.Length;
                int f = Mathf.FloorToInt(e.t * s.fps);
                bool looping = s.loop || e.loopFor > 0f;
                if (e.follow != null && !e.follow.gameObject.activeInHierarchy) e.follow = null;
                if (f >= n && !looping || (e.loopFor > 0f && e.t / e.speed > e.loopFor) || (e.followed && e.follow == null))
                {
                    e.active = false;
                    e.follow = null;
                    e.r.gameObject.SetActive(false);
                    continue;
                }
                e.r.sprite = s.frames[looping ? f % n : Mathf.Min(f, n - 1)];
                if (e.follow) e.r.transform.position = e.follow.position + e.offset;
                if (e.loopFor > 0f)
                {
                    // fade the last quarter second of a timed loop instead of popping out
                    float left = e.loopFor - e.t / e.speed;
                    var c = e.r.color; c.a = e.baseAlpha * Mathf.Clamp01(left / 0.25f); e.r.color = c;
                }
            }
        }
    }

}
