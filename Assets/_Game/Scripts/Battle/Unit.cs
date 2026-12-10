using System.Collections.Generic;
using UnityEngine;

namespace OneGodArmy
{
    public class StatusEffect
    {
        public StatusType type;
        public float time;
        public float value;
        public float tick;
        public Unit source;
    }

    /// <summary>
    /// Any combatant on the battlefield: the god, heroes, summons, enemies and bosses.
    /// Behaviour is driven by BattleManager.Tick so pausing and speed changes stay deterministic.
    /// </summary>
    public class Unit : MonoBehaviour
    {
        public Team team;
        public string displayName;
        public bool isGod, isBoss, isSummon;
        public HeroDefinition hero;
        public EnemySpec enemy;
        public BossSpec boss;
        public CombatRole role = CombatRole.MeleeDPS;
        public Rarity rarity;
        public int stars = 1;
        public int heroLevel = 1;

        public float maxHp, hp, shield;
        public float damage, attackSpeed, range, moveSpeed, critChance, critDamage = 1.6f;
        public AttackStyle attackStyle;
        public ProjectileStyle projectile;
        public Element element;
        public TargetPriority targeting;
        public HeroAbility ability, secondary;
        public float abilityV1, abilityV2, secondaryV1, secondaryV2, abilityMult = 1f;
        public int abilityEvery;
        public float abilityChance = 1f;
        public float radius = 0.35f;
        public float aggroRange = 3.6f;

        public CharacterView view;
        public Unit target;
        public float attackCooldown;
        public int attackCount;
        public bool reviveAvailable, rebirthAvailable;
        public bool dead;
        public bool dragging;
        public Vector2 homePosition;
        public float tauntRadius;
        public float dashCooldown;
        public float bossMechanicTimer;
        public int bossPhase;
        public bool enraged;
        public bool entrancePlayed;
        public float spawnedTime;
        public float lastHitTime;

        public readonly List<StatusEffect> statuses = new List<StatusEffect>();
        public HealthBar bar;
        /// <summary>Damage waiting for the attack clip's impact frame (frame-animated units only).</summary>
        public System.Action pendingImpact;

        public Vector2 Pos => transform.position;
        /// <summary>Hades minion still hidden in its skeleton / fog spawn: not on the field yet (no targeting,
        /// no damage, no actions). Counted for army limits so summons cannot overshoot them.</summary>
        public bool spawning;
        /// <summary>Sim time until which a freshly revealed Hades minion stands still inside the thinning fog.</summary>
        public float revealHoldUntil;
        public bool Alive => !dead && hp > 0 && !spawning;
        public float HpFraction => maxHp > 0 ? hp / maxHp : 0;
        public bool Flying => view != null && view.Flying;

        public bool Has(StatusType t)
        {
            for (int i = 0; i < statuses.Count; i++) if (statuses[i].type == t) return true;
            return false;
        }

        public float StatusValue(StatusType t)
        {
            float v = 0;
            for (int i = 0; i < statuses.Count; i++) if (statuses[i].type == t) v = Mathf.Max(v, statuses[i].value);
            return v;
        }

        public bool Disabled => Has(StatusType.Stun) || Has(StatusType.Freeze);

        public void AddStatus(StatusType type, float duration, float value, Unit source = null)
        {
            if (isBoss && (type == StatusType.Stun || type == StatusType.Freeze)) duration *= 0.4f;
            for (int i = 0; i < statuses.Count; i++)
            {
                var s = statuses[i];
                if (s.type == type)
                {
                    s.time = Mathf.Max(s.time, duration);
                    s.value = Mathf.Max(s.value, value);
                    s.source = source ?? s.source;
                    return;
                }
            }
            statuses.Add(new StatusEffect { type = type, time = duration, value = value, source = source });
            HeroFx.Status(this, type, duration);
        }

        public void AttachBar(HealthBar b)
        {
            bar = b;
            bar.Bind(this);
        }

        public void RefreshBar()
        {
            if (bar != null) bar.Refresh();
            if (view != null) view.SetShield(maxHp > 0 ? shield / maxHp : 0);
        }

        public float MoveSpeedNow
        {
            get
            {
                float m = moveSpeed;
                if (Has(StatusType.Slow)) m *= 1f - Mathf.Clamp01(StatusValue(StatusType.Slow));
                return m;
            }
        }

        public float AttackSpeedNow
        {
            get
            {
                float a = attackSpeed;
                if (Has(StatusType.AttackSpeedBuff)) a *= 1f + StatusValue(StatusType.AttackSpeedBuff);
                if (Has(StatusType.Slow)) a *= 1f - Mathf.Clamp01(StatusValue(StatusType.Slow)) * 0.5f;
                if (enraged) a *= 1.5f;
                return a;
            }
        }

        public void DestroyUnit()
        {
            if (bar != null) Destroy(bar.gameObject);
            Destroy(gameObject);
        }
    }

    /// <summary>World-space health bar with shield overlay and star pips.</summary>
    public class HealthBar : MonoBehaviour
    {
        Unit unit;
        SpriteRenderer back, fill, lag, shieldFill;
        float lagValue = 1f;
        float width = 0.9f;
        float showTimer;

        public static HealthBar Create(Transform parent)
        {
            var go = new GameObject("HealthBar");
            go.transform.SetParent(parent, false);
            return go.AddComponent<HealthBar>();
        }

        public void Bind(Unit u)
        {
            unit = u;
            width = u.isGod ? 1.8f : u.isBoss ? 2.4f : Mathf.Clamp(0.7f + u.maxHp / 6000f, 0.7f, 1.3f);
            float h = u.isGod || u.isBoss ? 0.16f : 0.11f;
            var round = SpriteFactory.Flat(SpriteFactory.Shape.Box);
            back = Make("back", round, new Color(0.05f, 0.05f, 0.1f, 0.85f), width + 0.06f, h + 0.06f, 0);
            lag = Make("lag", round, new Color(1f, 0.95f, 0.8f, 0.9f), width, h, 1);
            fill = Make("fill", round, u.team == Team.Player ? (u.isGod ? new Color(0.35f, 0.95f, 0.45f) : new Color(0.3f, 0.75f, 1f)) : new Color(1f, 0.3f, 0.3f), width, h, 2);
            shieldFill = Make("shield", round, new Color(0.85f, 0.95f, 1f, 0.9f), width, h * 0.45f, 3);
            Refresh();
        }

        SpriteRenderer Make(string n, Sprite s, Color c, float w, float h, int order)
        {
            var go = new GameObject(n);
            go.transform.SetParent(transform, false);
            var r = go.AddComponent<SpriteRenderer>();
            r.sprite = s;
            r.color = c;
            r.sortingOrder = 15000 + order;
            r.sharedMaterial = Mats.Sprite;
            go.transform.localScale = new Vector3(w / 1.28f, h / 1.28f, 1);
            return r;
        }

        public void Refresh()
        {
            if (unit == null) return;
            showTimer = 2.5f;
            float f = Mathf.Clamp01(unit.HpFraction);
            SetBar(fill, f);
            float s = Mathf.Clamp01(unit.shield / Mathf.Max(1, unit.maxHp));
            shieldFill.gameObject.SetActive(s > 0.001f);
            SetBar(shieldFill, s);
        }

        void SetBar(SpriteRenderer r, float f)
        {
            var sc = r.transform.localScale;
            sc.x = width / 1.28f * Mathf.Max(0.0001f, f);
            r.transform.localScale = sc;
            r.transform.localPosition = new Vector3(-width * 0.5f * (1f - f), 0, 0);
        }

        void LateUpdate()
        {
            if (unit == null) return;
            var h = unit.view != null ? unit.view.Height : 1f;
            transform.position = unit.transform.position + new Vector3(0, h + 0.18f, 0);
            float f = Mathf.Clamp01(unit.HpFraction);
            lagValue = Mathf.MoveTowards(lagValue, f, Time.deltaTime * 0.8f);
            if (lagValue < f) lagValue = f;
            SetBar(lag, lagValue);
            bool show = unit.isGod || unit.isBoss || f < 0.999f || unit.shield > 0;
            if (back.gameObject.activeSelf != show)
            {
                back.gameObject.SetActive(show); fill.gameObject.SetActive(show); lag.gameObject.SetActive(show);
            }
        }
    }
}
