using System.Collections.Generic;
using UnityEngine;

namespace OneGodArmy
{
    /// <summary>Pooled projectile. Homes on its target, or flies straight when piercing.</summary>
    public class Projectile : MonoBehaviour
    {
        public Unit owner, target;
        public float damage;
        public bool isAbility;
        public int pierceLeft;
        public float speed = 9f;
        public System.Action<Projectile, Unit> onHit;
        public bool active;
        Vector3 dir;
        Vector3 lastTargetPos;
        float life;
        readonly HashSet<Unit> hit = new HashSet<Unit>();
        SpriteRenderer body, glow;
        float trailT;
        Color trailColor;
        ProjectileStyle style;
        bool pierceMode;

        public static Projectile Create(Transform parent)
        {
            var go = new GameObject("Projectile");
            go.transform.SetParent(parent, false);
            var p = go.AddComponent<Projectile>();
            p.glow = NewR(go.transform, "glow", true, 0);
            p.body = NewR(go.transform, "body", false, 1);
            return p;
        }

        static SpriteRenderer NewR(Transform parent, string n, bool add, int order)
        {
            var go = new GameObject(n);
            go.transform.SetParent(parent, false);
            var r = go.AddComponent<SpriteRenderer>();
            r.sharedMaterial = add ? Mats.Additive : Mats.Sprite;
            r.sortingOrder = 18000 + order;
            return r;
        }

        public void Launch(Unit owner, Unit target, Vector3 from, float damage, ProjectileStyle style, Color tint, int pierce, System.Action<Projectile, Unit> onHit)
        {
            this.owner = owner;
            this.target = target;
            this.damage = damage;
            this.onHit = onHit;
            this.style = style;
            pierceLeft = pierce;
            pierceMode = pierce > 0;
            hit.Clear();
            active = true;
            life = 3f;
            transform.position = from;
            lastTargetPos = target != null ? target.view.CenterWorld : from + Vector3.up;
            dir = (lastTargetPos - from).normalized;
            speed = style switch { ProjectileStyle.Arrow => 13f, ProjectileStyle.Spear => 12f, ProjectileStyle.Bolt => 16f, ProjectileStyle.Feather => 12f, ProjectileStyle.Bone => 11f, _ => 9f };
            trailColor = tint;
            SetupVisual(style, tint);
            gameObject.SetActive(true);
        }

        void SetupVisual(ProjectileStyle s, Color tint)
        {
            glow.sprite = SpriteFactory.Glow;
            glow.color = tint.WithAlpha(0.7f);
            body.color = Color.white;
            body.transform.localRotation = Quaternion.identity;
            switch (s)
            {
                case ProjectileStyle.Arrow:
                case ProjectileStyle.Spear:
                case ProjectileStyle.Feather:
                case ProjectileStyle.Bone:
                    body.sprite = SpriteFactory.Shaded(SpriteFactory.Shape.Diamond, 0.05f);
                    body.color = s == ProjectileStyle.Bone ? new Color(0.93f, 0.9f, 0.82f) : s == ProjectileStyle.Feather ? Color.white : new Color(0.95f, 0.92f, 0.85f);
                    body.transform.localScale = new Vector3(0.12f, s == ProjectileStyle.Spear ? 0.55f : 0.42f, 1);
                    glow.transform.localScale = Vector3.one * 0.5f;
                    break;
                case ProjectileStyle.Bolt:
                    body.sprite = SpriteFactory.Spark;
                    body.color = Color.white;
                    body.transform.localScale = Vector3.one * 0.5f;
                    glow.transform.localScale = Vector3.one * 1.1f;
                    break;
                case ProjectileStyle.Water:
                    body.sprite = SpriteFactory.Shaded(SpriteFactory.Shape.Teardrop, 0.05f);
                    body.color = tint.Lerp(Color.white, 0.4f);
                    body.transform.localScale = new Vector3(0.25f, 0.3f, 1);
                    glow.transform.localScale = Vector3.one * 0.8f;
                    break;
                case ProjectileStyle.Fireball:
                    body.sprite = SpriteFactory.Circle;
                    body.color = new Color(1f, 0.9f, 0.5f);
                    body.transform.localScale = Vector3.one * 0.18f;
                    glow.color = new Color(1f, 0.45f, 0.1f, 0.9f);
                    glow.transform.localScale = Vector3.one * 1.1f;
                    break;
                default: // Orb
                    body.sprite = SpriteFactory.Circle;
                    body.color = tint.Lerp(Color.white, 0.5f);
                    body.transform.localScale = Vector3.one * 0.16f;
                    glow.transform.localScale = Vector3.one * 0.9f;
                    break;
            }
        }

        public void Tick(float dt, List<Unit> enemiesOfOwner)
        {
            if (!active) return;
            life -= dt;
            if (life <= 0) { Deactivate(); return; }

            bool piercing = pierceMode;
            if (!piercing && target != null && target.Alive) lastTargetPos = target.view.CenterWorld;
            var pos = transform.position;
            if (!piercing)
            {
                var to = lastTargetPos - pos;
                if (to.magnitude <= speed * dt + 0.1f)
                {
                    transform.position = lastTargetPos;
                    if (target != null && target.Alive) onHit?.Invoke(this, target);
                    else onHit?.Invoke(this, null);
                    Deactivate();
                    return;
                }
                dir = to.normalized;
            }
            pos += dir * speed * dt;
            transform.position = pos;
            float ang = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg - 90f;
            body.transform.rotation = Quaternion.Euler(0, 0, style == ProjectileStyle.Bolt ? Time.time * 720f : ang);

            if (piercing)
            {
                for (int i = 0; i < enemiesOfOwner.Count; i++)
                {
                    var e = enemiesOfOwner[i];
                    if (!e.Alive || hit.Contains(e)) continue;
                    if (((Vector2)e.view.CenterWorld - (Vector2)pos).sqrMagnitude < (e.radius + 0.25f) * (e.radius + 0.25f) * 2f)
                    {
                        hit.Add(e);
                        onHit?.Invoke(this, e);
                        pierceLeft--;
                        if (pierceLeft < 0) { Deactivate(); return; }
                    }
                }
            }

            trailT -= dt;
            if (trailT <= 0f && Fx.HighQuality)
            {
                trailT = 0.035f;
                Fx.Sprite(SpriteFactory.SoftDot, pos, trailColor.WithAlpha(0.6f), 0.25f, 0.22f, 0.02f, default, true);
            }
        }

        public void Deactivate()
        {
            active = false;
            gameObject.SetActive(false);
        }
    }
}
