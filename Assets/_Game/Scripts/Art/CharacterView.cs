using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace OneGodArmy
{
    public static class Mats
    {
        static Material sprite, additive, character;
        /// <summary>Sprite material with volume shading and an outline, for the flat hero and enemy art (not the painted gods).</summary>
        public static Material Character { get { if (character == null) { character = Make("OneGodArmy/Sprite", "Sprites/Default"); character.name = "OGA_Character"; character.SetFloat("_Shade", 1f); } return character; } }
        public static Material Sprite { get { if (sprite == null) sprite = Make("OneGodArmy/Sprite", "Sprites/Default"); return sprite; } }
        public static Material Additive { get { if (additive == null) additive = Make("OneGodArmy/Additive", "Sprites/Default"); return additive; } }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { sprite = null; additive = null; character = null; }

        static Material Make(string shader, string fallback)
        {
            var sh = Shader.Find(shader) ?? Shader.Find(fallback) ?? Shader.Find("Universal Render Pipeline/2D/Sprite-Unlit-Default");
            return new Material(sh) { name = shader };
        }
    }

    /// <summary>Procedurally animated world-space character built from a CharacterRig description.</summary>
    public class CharacterView : MonoBehaviour
    {
        static readonly int FlashId = Shader.PropertyToID("_Flash");
        static readonly int FlashColorId = Shader.PropertyToID("_FlashColor");

        public SortingGroup sorting;
        Transform rig, weapon, head, body, legL, legR, wingL, wingR, aura;
        Transform shadow;
        readonly List<SpriteRenderer> renderers = new List<SpriteRenderer>();
        MaterialPropertyBlock mpb;
        VisualSpec spec;
        float size = 1f;
        float facing = 1f;
        float t;
        float attackT = -1f, attackDur = 0.28f;
        bool rangedAttack;
        float hitT = -1f;
        float flash;
        Color flashColor = Color.white;
        float deathT = -1f;
        Vector2 deathScale = Vector2.one;
        Vector3 shadowBase = Vector3.one;
        readonly List<float> deathAlpha = new List<float>();
        bool deathPuff;
        public Color soulColor = new Color(0.8f, 0.9f, 1f, 0.6f);
        public bool Dying => deathT >= 0f;
        Action onDeathDone;
        Vector3 baseScale = Vector3.one;
        public float Height => anim != null ? animSet.characterHeight * SpriteScale * size : (spec != null && spec.flying ? 1.7f : 1.15f) * size;
        public bool Flying => spec != null && spec.flying;

        // ---- frame-by-frame art (Animator driven), e.g. Zeus
        SpriteRigAnimator anim;
        SpriteAnimSet animSet;
        SpriteRenderer[] idleGlows;
        float idleGlowWeight = 1f;
        bool spriteDeathDone;
        float spriteDeathHold;
        /// <summary>Animator-driven sprite character, or null for the procedural rig.</summary>
        public SpriteRigAnimator SpriteAnim => anim;
        float SpriteScale => animSet != null ? animSet.worldScale / Mathf.Max(0.01f, animSet.referenceSize) : 1f;
        SpriteRenderer starBadge;
        ParticleSystem starFx;
        SpriteRenderer shieldBubble;

        public static CharacterView Create(Transform parent, VisualSpec spec, Color rarityGlow, bool isGod, bool enemy, float sizeMul = 1f)
        {
            var go = new GameObject("View");
            go.transform.SetParent(parent, false);
            var v = go.AddComponent<CharacterView>();
            v.Build(spec, rarityGlow, isGod, enemy, sizeMul);
            return v;
        }

        void Build(VisualSpec s, Color rarityGlow, bool isGod, bool enemy, float sizeMul)
        {
            spec = s;
            size = s.size * sizeMul;
            mpb = new MaterialPropertyBlock();
            sorting = gameObject.AddComponent<SortingGroup>();

            shadow = NewSprite("shadow", transform, SpriteFactory.Shadow, Color.white, -50).transform;
            shadow.localScale = new Vector3(0.9f * size, 0.32f * size, 1) * (s.flying ? 0.7f : 1f);

            rig = new GameObject("rig").transform;
            rig.SetParent(transform, false);
            rig.localScale = Vector3.one * size;

            Transform MakeBone(CharacterRig.Bone b)
            {
                var tr = new GameObject(b.ToString()).transform;
                tr.SetParent(rig, false);
                tr.localPosition = CharacterRig.BonePivot(s, b);
                return tr;
            }

            body = MakeBone(CharacterRig.Bone.Body);
            head = MakeBone(CharacterRig.Bone.Head);
            weapon = MakeBone(CharacterRig.Bone.Weapon);
            legL = MakeBone(CharacterRig.Bone.LegL);
            legR = MakeBone(CharacterRig.Bone.LegR);
            wingL = MakeBone(CharacterRig.Bone.WingL);
            wingR = MakeBone(CharacterRig.Bone.WingR);
            aura = MakeBone(CharacterRig.Bone.Aura);

            animSet = SpriteAnimSet.Load(s.animSet);
            if (animSet != null && animSet.controller != null && animSet.idle?.frames?.Length > 0)
            {
                BuildSpriteArt();
            }
            else if (s.overrideSprite != null)
            {
                var r = NewSprite("art", body, s.overrideSprite, Color.white, 0);
                r.transform.localPosition = new Vector3(0, 0.1f, 0);
            }
            else
            {
                foreach (var p in CharacterRig.Describe(s, rarityGlow, isGod, enemy))
                {
                    var parent = p.bone switch
                    {
                        CharacterRig.Bone.Body => body,
                        CharacterRig.Bone.Head => head,
                        CharacterRig.Bone.Weapon => weapon,
                        CharacterRig.Bone.LegL => legL,
                        CharacterRig.Bone.LegR => legR,
                        CharacterRig.Bone.WingL => wingL,
                        CharacterRig.Bone.WingR => wingR,
                        CharacterRig.Bone.Aura => aura,
                        _ => rig,
                    };
                    var r = NewSprite(p.name, parent, p.sprite, p.color, p.order, p.additive);
                    r.transform.localPosition = p.pos;
                    r.transform.localRotation = Quaternion.Euler(0, 0, p.rot);
                    r.transform.localScale = new Vector3(p.scale.x, p.scale.y, 1);
                }
            }
            baseScale = Vector3.one;
            t = UnityEngine.Random.value * 10f;
        }

        void BuildSpriteArt()
        {
            float k = SpriteScale;
            anim = SpriteRigAnimator.Create(rig, animSet, animSet.godIdleEffects || animSet.flatArt ? Mats.Sprite : Mats.Character);
            anim.transform.localScale = Vector3.one * k;
            anim.sr.sortingOrder = 0;
            renderers.Add(anim.sr);
            // Bones follow the art so muzzle / head / centre lookups stay correct.
            head.localPosition = animSet.Local(animSet.eyesPoint) * k;
            weapon.localPosition = animSet.Local(animSet.muzzle) * k;
            body.localPosition = new Vector3(0, animSet.characterHeight * 0.5f * k, 0);
            float sw = animSet.shadowWidth;
            shadow.localScale = new Vector3(sw, sw * 0.288f, 1) * size * (spec.flying ? 0.7f : 1f);
            anim.DeathFinished += () => spriteDeathDone = true;
            if (!animSet.godIdleEffects) { idleGlows = new SpriteRenderer[0]; return; }
            // Subtle original lightning glow that flickers on the fist and bolt in Idle.
            idleGlows = new SpriteRenderer[3];
            var pts = new[] { animSet.fistPoint, animSet.boltPoint, animSet.eyesPoint };
            var scales = new[] { 0.75f, 0.9f, 0.45f };
            for (int i = 0; i < 3; i++)
            {
                var g = NewSprite("idleGlow" + i, anim.transform, SpriteFactory.Glow, new Color(0.45f, 0.8f, 1f, 0f), 2, true);
                g.transform.localPosition = animSet.Local(pts[i]);
                g.transform.localScale = Vector3.one * scales[i];
                idleGlows[i] = g;
            }
            anim.BoltSwap += i =>
            {
                // The source attack moves the bolt between hands; the bolt re-forms in the new hand with a crackle.
                var pts = animSet.swapPoints;
                var cell = pts != null && i < pts.Length ? pts[i] : new Vector2(0.5f, 0.7f);
                var p = anim.sr.transform.TransformPoint(animSet.Local(cell));
                float k = size / 1.6f;
                Fx.Flash(p, new Color(0.55f, 0.85f, 1f), 0.8f * k, 0.14f);
                Fx.Burst(p, new Color(0.75f, 0.92f, 1f), 5, 1.8f * k, 0.08f * k, 0.2f, 0f);
            };
        }

        void TickSpriteArt(float dt, bool moving)
        {
            anim.SetMoving(moving);
            anim.Tick(dt);
            var sc = rig.localScale;
            float sx = Mathf.Abs(sc.x) * facing;
            // Approved idle: feet planted, body rises and settles on a slow 4 s breath (rendered every frame).
            bool idle = !anim.IsDead && anim.CurrentStateName == "Idle";
            float breath = idle && animSet.godIdleEffects ? Mathf.Sin(t * Mathf.PI * 2f / Mathf.Max(0.5f, animSet.breathPeriod)) * animSet.breathAmount : 0f;
            rig.localScale = new Vector3(sx, Mathf.Abs(sc.x) * (1f + breath), 1f);
            rig.localPosition = Vector3.zero;
            rig.localRotation = Quaternion.identity;
            idleGlowWeight = Mathf.MoveTowards(idleGlowWeight, idle ? 1f : 0f, dt * 8f);
            for (int i = 0; i < idleGlows.Length; i++)
            {
                float n = Mathf.PerlinNoise(t * (i == 2 ? 1.3f : 7f), i * 3.7f);
                float a = (i == 2 ? 0.18f + 0.12f * n : 0.12f + 0.38f * n * n) * idleGlowWeight;
                if (deathT >= 0f) a = 0f;
                var c = idleGlows[i].color; c.a = a; idleGlows[i].color = c;
            }
        }

        SpriteRenderer NewSprite(string n, Transform parent, Sprite sp, Color c, int order, bool additive = false)
        {
            var go = new GameObject(n);
            go.transform.SetParent(parent, false);
            var r = go.AddComponent<SpriteRenderer>();
            r.sprite = sp;
            r.color = c;
            r.sortingOrder = order;
            r.sharedMaterial = additive ? Mats.Additive : Mats.Sprite;
            if (!additive && n != "shadow") renderers.Add(r);
            return r;
        }

        public void SetFacing(float dirX)
        {
            if (Mathf.Abs(dirX) < 0.05f) return;
            facing = Mathf.Sign(dirX);
        }

        public void SetSortingByY(float y, int bias = 0)
        {
            sorting.sortingOrder = Mathf.RoundToInt(-y * 100f) + bias + (Flying ? 3000 : 0);
        }

        public void PlayAttack(bool ranged, float speedMul = 1f)
        {
            if (anim != null) { anim.PlayAttack(speedMul); return; }
            rangedAttack = ranged;
            attackDur = Mathf.Clamp(0.32f / Mathf.Max(0.5f, speedMul), 0.12f, 0.4f);
            attackT = 0f;
        }

        /// <summary>Boss special animation (sprite bosses only). Returns false if this view has none.</summary>
        public bool PlaySpecial(float impactAt = 0f) => anim != null && anim.PlaySpecial(impactAt);
        public bool HasSpecial => anim != null && animSet.HasSpecial;
        public bool PlayMechanic(string mechanic, float impactAt = 0f) => anim != null && anim.PlayMechanic(mechanic, impactAt);
        public bool PlaySpawn() => anim != null && anim.PlaySpawn();
        public bool PlayEntrance() => anim != null && anim.PlayEntrance();
        public bool PlayEnrage() => anim != null && anim.PlayEnrage();
        public bool PlayAbility(float attacksPerSecond) => anim != null && anim.PlayAbility(attacksPerSecond);
        public bool HasAbilityClip => anim != null && SpriteAnimSet.Has(animSet.ability);
        /// <summary>Summon / boss-arrival one-shot in progress: hold position, no swings.</summary>
        public bool InIntro => anim != null && !anim.IsDead && anim.InIntro;

        public void PlayHit(Color? color = null, bool heavy = true)
        {
            if (anim != null && heavy) anim.TryPlayHit();
            hitT = anim != null ? -1f : 0f;
            flash = 1f;
            flashColor = color ?? Color.white;
        }

        public void PlayDeath(Action done)
        {
            deathT = 0f;
            onDeathDone = done;
            flash = 1f;
            flashColor = Color.white;
            deathScale = new Vector2(rig.localScale.x, rig.localScale.y);
            deathAlpha.Clear();
            deathPuff = false;
            spriteDeathDone = false;
            spriteDeathHold = 0f;
            if (anim != null) anim.PlayDeath();
            if (shadow) shadowBase = shadow.localScale;
            if (starBadge) starBadge.gameObject.SetActive(false);
            if (shieldBubble) shieldBubble.gameObject.SetActive(false);
        }

        public void SetStars(int stars, Color glow)
        {
            if (anim != null && animSet.godIdleEffects) return; // gods with imported art do not merge
            if (stars <= 1)
            {
                if (starBadge) starBadge.gameObject.SetActive(false);
                return;
            }
            if (starBadge == null)
            {
                starBadge = NewSprite("stars", transform, SpriteFactory.Shaded(SpriteFactory.Shape.Star), Color.white, 40);
                renderers.Remove(starBadge);
            }
            starBadge.gameObject.SetActive(true);
            starBadge.color = stars == 2 ? new Color(0.75f, 0.9f, 1f) : new Color(1f, 0.82f, 0.2f);
            starBadge.transform.localPosition = new Vector3(0, Height + 0.1f, 0);
            starBadge.transform.localScale = Vector3.one * (stars == 2 ? 0.22f : 0.3f);
            rig.localScale = Vector3.one * size * (1f + (stars - 1) * 0.15f);
            if (stars >= 3 && starFx == null)
            {
                starFx = Fx.CreateAura(transform, new Color(1f, 0.8f, 0.25f), size);
                var a = NewSprite("goldAura", aura, SpriteFactory.Glow, new Color(1f, 0.8f, 0.2f, 0.6f), -19, true);
                a.transform.localScale = Vector3.one * 1.9f;
            }
        }

        public void SetShield(float fraction)
        {
            if (fraction <= 0.001f)
            {
                if (shieldBubble) shieldBubble.gameObject.SetActive(false);
                return;
            }
            if (shieldBubble == null)
            {
                shieldBubble = NewSprite("shield", transform, SpriteFactory.RingSprite, new Color(0.6f, 0.9f, 1f, 0.8f), 30, true);
            }
            shieldBubble.gameObject.SetActive(true);
            shieldBubble.transform.localPosition = new Vector3(0, Height * 0.5f, 0);
            shieldBubble.transform.localScale = Vector3.one * (0.9f + Height * 0.5f);
            shieldBubble.color = new Color(0.45f, 0.8f, 1f, 0.12f + 0.25f * Mathf.Clamp01(fraction));
        }

        public void SetTint(Color c)
        {
            foreach (var r in renderers) if (r) r.color = r.color; // reserved for status tints (handled via flash colour)
        }

        public void Tick(float dt, bool moving, float statusTint = 0f, Color? tintColor = null)
        {
            t += dt;
            if (anim != null)
            {
                TickSpriteArt(dt, moving);
                TickFlash(dt, statusTint, tintColor);
                if (deathT >= 0f) TickSpriteDeath(dt);
                return;
            }
            float bobFreq = moving ? 11f : 2.6f;

            // facing
            var sc = rig.localScale;
            sc.x = Mathf.Abs(sc.x) * facing;
            rig.localScale = sc;

            Vector3 rigPos = Vector3.zero;
            float rigRot = 0f;
            float squashY = 1f;

            if (spec.flying)
            {
                rigPos.y += Mathf.Sin(t * 3.2f) * 0.07f;
                float flap = Mathf.Sin(t * 14f);
                wingL.localRotation = Quaternion.Euler(0, 0, flap * 25f);
                wingR.localRotation = Quaternion.Euler(0, 0, -flap * 30f);
            }

            if (moving)
            {
                rigPos.y += Mathf.Abs(Mathf.Sin(t * bobFreq)) * 0.06f;
                rigRot = Mathf.Sin(t * bobFreq) * 4f;
                float swing = Mathf.Sin(t * bobFreq) * 0.06f;
                legL.localPosition = (Vector3)CharacterRig.BonePivot(spec, CharacterRig.Bone.LegL) + new Vector3(swing, Mathf.Max(0, swing) * 0.6f, 0);
                legR.localPosition = (Vector3)CharacterRig.BonePivot(spec, CharacterRig.Bone.LegR) + new Vector3(-swing, Mathf.Max(0, -swing) * 0.6f, 0);
            }
            else
            {
                squashY = 1f + Mathf.Sin(t * bobFreq) * 0.025f;
            }

            // weapon idle sway
            float weaponRot = Mathf.Sin(t * 2f) * 5f - 10f;
            Vector3 weaponOffset = Vector3.zero;

            if (attackT >= 0f)
            {
                attackT += dt;
                float k = Mathf.Clamp01(attackT / attackDur);
                if (rangedAttack)
                {
                    // raise and recoil
                    float up = Mathf.Sin(k * Mathf.PI);
                    weaponRot += -40f * up;
                    rigPos.x -= up * 0.06f;
                    squashY *= 1f + up * 0.06f;
                }
                else
                {
                    // wind-up then fast swing
                    float swing = k < 0.35f ? -Mathf.SmoothStep(0, 1, k / 0.35f) * 50f : Mathf.Lerp(-50f, 110f, Mathf.SmoothStep(0, 1, (k - 0.35f) / 0.65f));
                    if (k > 0.85f) swing = Mathf.Lerp(110f, 0f, (k - 0.85f) / 0.15f);
                    weaponRot += -swing;
                    float lunge = Mathf.Sin(k * Mathf.PI);
                    rigPos.x += lunge * 0.16f;
                    rigRot -= lunge * 8f;
                }
                if (attackT >= attackDur) attackT = -1f;
            }
            weapon.localRotation = Quaternion.Euler(0, 0, weaponRot);
            weapon.localPosition = (Vector3)CharacterRig.BonePivot(spec, CharacterRig.Bone.Weapon) + weaponOffset;

            if (hitT >= 0f)
            {
                hitT += dt;
                float k = Mathf.Clamp01(hitT / 0.18f);
                float punch = Mathf.Sin(k * Mathf.PI);
                rigPos.x -= punch * 0.08f;
                squashY *= 1f - punch * 0.1f;
                if (hitT > 0.18f) hitT = -1f;
            }

            // head bob (offset from body for squash and stretch feel)
            head.localPosition = (Vector3)CharacterRig.BonePivot(spec, CharacterRig.Bone.Head) + new Vector3(0, (squashY - 1f) * 0.6f, 0);
            aura.localScale = Vector3.one * (1f + Mathf.Sin(t * 3f) * 0.06f);

            rigPos.x *= facing;
            rig.localPosition = rigPos;
            rig.localRotation = Quaternion.Euler(0, 0, rigRot * facing);
            var s = rig.localScale;
            rig.localScale = new Vector3(s.x, Mathf.Abs(s.x) * squashY, 1);

            TickFlash(dt, statusTint, tintColor);
            TickDeath(dt);
        }

        void TickFlash(float dt, float statusTint, Color? tintColor)
        {
            // flash / status tint
            float targetFlash = statusTint;
            Color fc = tintColor ?? flashColor;
            if (flash > 0f)
            {
                flash = Mathf.Max(0f, flash - dt * 9f);
                targetFlash = Mathf.Max(targetFlash, flash * 0.85f);
                fc = flashColor;
            }
            ApplyFlash(targetFlash, fc);
        }

        void TickSpriteDeath(float dt)
        {
            // The death clip plays once and holds its last frame; then the body fades so the
            // existing corpse-removal callback runs as before.
            deathT += dt;
            float clipLen = animSet.death.Length;
            if (!spriteDeathDone && deathT > clipLen + 0.15f) spriteDeathDone = true; // safety if the event is missed
            if (!spriteDeathDone) return;
            if (animSet.holdDeathFrame) return; // approved god death: the last frame stays until a real revive / battle end
            spriteDeathHold += dt;
            const float hold = 0.6f, fade = 0.4f;
            float k = Mathf.Clamp01((spriteDeathHold - hold) / fade);
            for (int i = 0; i < renderers.Count; i++)
            {
                var r = renderers[i];
                if (!r) continue;
                if (deathAlpha.Count <= i) deathAlpha.Add(r.color.a);
                var c = r.color; c.a = deathAlpha[i] * (1f - k); r.color = c;
            }
            if (shadow) shadow.localScale = shadowBase * (1f - k);
            if (!deathPuff && spriteDeathHold >= hold)
            {
                deathPuff = true;
                var p = transform.position + Vector3.up * 0.3f * size;
                Fx.Smoke(p, new Color(0.85f, 0.85f, 0.9f, 0.6f), 5, 0.5f * size);
                Fx.Sprite(SpriteFactory.Glow, p + Vector3.up * 0.2f, soulColor, 0.8f, 0.6f * size, 0.2f * size, new Vector2(0, 1.6f), true);
            }
            if (k >= 1f)
            {
                var cb = onDeathDone;
                onDeathDone = null;
                deathT = -1f;
                cb?.Invoke();
            }
        }

        /// <summary>Total time from PlayDeath to the despawn callback.</summary>
        public float DeathDuration => anim != null ? animSet.death.Length + 1.0f : 0.85f;

        /// <summary>Respawn hook for animated characters (leaves the held death frame).</summary>
        public void ResetAfterDeath()
        {
            deathT = -1f;
            onDeathDone = null;
            if (anim != null) anim.ResetToIdle();
            for (int i = 0; i < renderers.Count && i < deathAlpha.Count; i++)
            {
                var r = renderers[i];
                if (!r) continue;
                var c = r.color; c.a = deathAlpha[i]; r.color = c;
            }
            if (shadow) shadow.localScale = shadowBase;
        }

        void TickDeath(float dt)
        {
            if (deathT >= 0f)
            {
                // Death: white flash, hop backwards, topple over, sink into the ground and fade out.
                deathT += dt;
                const float dur = 0.85f;
                float k = Mathf.Clamp01(deathT / dur);
                float tp = 1f - Mathf.Clamp01(deathT / 0.35f);
                float topple = 1f - tp * tp * tp;
                float sink = Mathf.Clamp01((deathT - 0.35f) / (dur - 0.35f));
                float hop = Mathf.Sin(Mathf.Clamp01(deathT / 0.3f) * Mathf.PI) * 0.25f * size;
                rig.localPosition = new Vector3(-0.25f * size * topple * facing, hop - sink * 0.25f * size, 0);
                rig.localRotation = Quaternion.Euler(0, 0, 85f * topple * facing);
                rig.localScale = new Vector3(deathScale.x, deathScale.y * (1f - sink * 0.5f), 1);
                float alpha = 1f - sink;
                for (int i = 0; i < renderers.Count; i++)
                {
                    var r = renderers[i];
                    if (!r) continue;
                    if (deathAlpha.Count <= i) deathAlpha.Add(r.color.a);
                    var c = r.color; c.a = deathAlpha[i] * alpha; r.color = c;
                }
                if (shadow) shadow.localScale = shadowBase * (1f - k);
                if (!deathPuff && deathT >= 0.55f)
                {
                    deathPuff = true;
                    var p = CenterWorld;
                    Fx.Smoke(p, new Color(0.85f, 0.85f, 0.9f, 0.7f), 5, 0.5f * size);
                    Fx.Sprite(SpriteFactory.Glow, p + Vector3.up * 0.2f, soulColor, 0.7f, 0.6f * size, 0.2f * size, new Vector2(0, 1.6f), true);
                }
                if (deathT >= dur)
                {
                    var cb = onDeathDone;
                    onDeathDone = null;
                    deathT = -1f;
                    cb?.Invoke();
                }
            }
        }

        float lastFlash = -1f;
        void ApplyFlash(float amount, Color c)
        {
            if (Mathf.Abs(amount - lastFlash) < 0.01f && amount < 0.01f) return;
            lastFlash = amount;
            mpb.SetFloat(FlashId, amount);
            mpb.SetColor(FlashColorId, c);
            foreach (var r in renderers) if (r) r.SetPropertyBlock(mpb);
        }

        public Vector3 HeadWorld => head.position;
        public Vector3 CenterWorld => transform.position + Vector3.up * Height * 0.5f;
        public Vector3 MuzzleWorld => anim != null ? weapon.position : weapon.position + Vector3.up * 0.3f * size;
    }
}
