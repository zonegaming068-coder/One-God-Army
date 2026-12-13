using System;
using System.Collections.Generic;
using UnityEngine;

namespace OneGodArmy
{
    /// <summary>
    /// Pooled world-space frame player for authored clips that keep their own pivots (Hades pack VFX).
    /// Unlike SheetFx it supports holding the last frame, chaining clips, explicit frame selection and a
    /// per-frame update hook (used to stretch / rotate the Soul Drain between moving endpoints).
    /// Advances with the battle clock (scaled delta, capped like the simulation) so it stays in sync with
    /// damage scheduled by the BattleManager.
    /// </summary>
    public class FrameFx : MonoBehaviour
    {
        public sealed class Fx
        {
            public SpriteRenderer r;
            public SpriteAnimSet.Clip clip;
            public float t, speed = 1f;
            public bool hold, active;
            public int gen;
            public float started;
            /// <summary>&gt;= 0: show this frame instead of the time-based one.</summary>
            public int frame = -1;
            /// <summary>Runs every frame after the sprite is chosen; may change anything (or call Stop).</summary>
            public Action<Fx> update;
            public Vector3 Position { get => r.transform.position; set => r.transform.position = value; }
            public float Length => clip != null ? clip.Length : 0f;
            public void Stop() { active = false; update = null; if (r) r.gameObject.SetActive(false); }
            public void Switch(SpriteAnimSet.Clip c, bool holdLast) { clip = c; t = 0f; hold = holdLast; frame = -1; }
        }

        const int MaxActive = 64;
        static FrameFx inst;
        readonly List<Fx> pool = new List<Fx>();
        public static bool Enabled = true;

        static FrameFx Instance
        {
            get
            {
                if (inst == null) inst = new GameObject("[FrameFx]").AddComponent<FrameFx>();
                return inst;
            }
        }

        public static Fx Play(SpriteAnimSet.Clip clip, Vector3 pos, Vector2 scale, int order, bool additive = false, float rotation = 0f, bool holdLast = false, Color? color = null)
        {
            if (!Enabled || !SpriteAnimSet.Has(clip)) return null;
            var e = Instance.Get();
            e.gen++;
            e.clip = clip;
            e.t = 0f;
            e.speed = 1f;
            e.hold = holdLast;
            e.frame = -1;
            e.update = null;
            e.started = Time.time;
            e.r.sprite = clip.frames[0];
            e.r.sharedMaterial = additive ? Mats.Additive : Mats.Sprite;
            e.r.sortingOrder = order;
            e.r.color = color ?? Color.white;
            e.r.flipX = false;
            var tr = e.r.transform;
            tr.position = pos;
            tr.rotation = Quaternion.Euler(0, 0, rotation);
            tr.localScale = new Vector3(scale.x, scale.y, 1f);
            e.r.gameObject.SetActive(true);
            e.active = true;
            return e;
        }

        public static int FrameAt(SpriteAnimSet.Clip c, float t)
        {
            var d = c.durations;
            int n = c.frames.Length;
            if (d == null || d.Length == 0) return 0;
            float acc = 0f;
            for (int i = 0; i < n; i++)
            {
                acc += d[Mathf.Min(i, d.Length - 1)];
                if (t < acc) return i;
            }
            return n; // past the end
        }

        public static void ClearAll()
        {
            if (inst == null) return;
            foreach (var e in inst.pool) e.Stop();
        }

        /// <summary>Active effects (tests / diagnostics).</summary>
        public static IEnumerable<Fx> Active { get { if (inst == null) yield break; foreach (var e in inst.pool) if (e.active) yield return e; } }

        public static int ActiveCount { get { if (inst == null) return 0; int n = 0; foreach (var e in inst.pool) if (e.active) n++; return n; } }

        Fx Get()
        {
            Fx oldest = null;
            int active = 0;
            foreach (var e in pool)
            {
                if (!e.active) return e;
                active++;
                if (oldest == null || e.started < oldest.started) oldest = e;
            }
            if (active >= MaxActive && oldest != null) { oldest.Stop(); return oldest; }
            var go = new GameObject("frameFx");
            go.transform.SetParent(transform, false);
            var n = new Fx { r = go.AddComponent<SpriteRenderer>() };
            pool.Add(n);
            return n;
        }

        void Update()
        {
            float dt = Mathf.Min(Time.deltaTime, BattleManager.MaxFrameStep);
            for (int i = 0; i < pool.Count; i++)
            {
                var e = pool[i];
                if (!e.active) continue;
                e.t += dt * e.speed;
                var c = e.clip;
                int n = c.frames.Length;
                int f = e.frame >= 0 ? Mathf.Min(e.frame, n - 1) : FrameAt(c, e.t);
                if (f >= n)
                {
                    if (!e.hold && e.update == null) { e.Stop(); continue; }
                    f = n - 1;
                }
                e.r.sprite = c.frames[f];
                e.update?.Invoke(e);
                // a clip that ran out and was not chained / held by its hook ends here
                if (e.active && !e.hold && e.frame < 0 && FrameAt(e.clip, e.t) >= e.clip.frames.Length) e.Stop();
            }
        }
    }
}
