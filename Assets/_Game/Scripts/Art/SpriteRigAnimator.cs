using System;
using UnityEngine;

namespace OneGodArmy
{
    /// <summary>
    /// Drives a frame-by-frame character through its Animator controller (Idle / Walk / Attack / Hit /
    /// Special / Death; Walk and Special only when the set has them, e.g. enemies and bosses).
    /// The Animator is ticked manually with the battle's delta time so pause, 2x speed and the
    /// blessing freeze all apply. Animation events from the clips arrive in <see cref="OnAnimEvent"/>.
    /// State rules: Death beats everything and holds its last frame until <see cref="ResetToIdle"/>;
    /// Attack beats Hit; Attack and Hit return to Idle on their own.
    /// </summary>
    [RequireComponent(typeof(Animator), typeof(SpriteRenderer))]
    public class SpriteRigAnimator : MonoBehaviour
    {
        public static readonly int IdleHash = Animator.StringToHash("Idle");
        public static readonly int AttackHash = Animator.StringToHash("Attack");
        public static readonly int HitHash = Animator.StringToHash("Hit");
        public static readonly int DeathHash = Animator.StringToHash("Death");
        public static readonly int WalkHash = Animator.StringToHash("Walk");
        public static readonly int SpecialHash = Animator.StringToHash("Special");
        static readonly int SpecialTrig = Animator.StringToHash("Special");
        static readonly int MovingId = Animator.StringToHash("Moving");
        static readonly int SpecialSpeedId = Animator.StringToHash("SpecialSpeed");
        static readonly int AttackTrig = Animator.StringToHash("Attack");
        static readonly int HitTrig = Animator.StringToHash("Hit");
        static readonly int DeathTrig = Animator.StringToHash("Death");
        static readonly int ResetTrig = Animator.StringToHash("Reset");
        static readonly int AttackSpeedId = Animator.StringToHash("AttackSpeed");
        static readonly int OneShotSpeedId = Animator.StringToHash("OneShotSpeed");
        public static readonly int SpawnHash = Animator.StringToHash("Spawn");
        public static readonly int AbilityHash = Animator.StringToHash("Ability");
        public static readonly int EntranceHash = Animator.StringToHash("Entrance");
        public static readonly int EnrageHash = Animator.StringToHash("Enrage");
        static int MechHash(string m) => Animator.StringToHash("Mech_" + m);
        int currentMech;

        public Animator animator;
        public SpriteRenderer sr;
        public SpriteAnimSet set;

        /// <summary>Raised once per attack, on the clip's impact frame.</summary>
        public event Action Impact;
        /// <summary>Raised on the frames where the bolt changes hands (masked with a spark).</summary>
        public event Action<int> BoltSwap;
        public event Action DeathFinished;
        /// <summary>Boss special's impact frame (visual sync only; mechanics keep their own damage timing).</summary>
        public event Action SpecialImpact;

        public bool IsDead { get; private set; }
        public bool PastImpact { get; private set; } = true;
        float hitCooldown;

        public static SpriteRigAnimator Create(Transform parent, SpriteAnimSet set, Material mat)
        {
            var go = new GameObject("spriteArt");
            go.transform.SetParent(parent, false);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = set.idle.frames[0];
            sr.sharedMaterial = mat;
            var an = go.AddComponent<Animator>();
            an.runtimeAnimatorController = set.controller;
            an.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            an.updateMode = AnimatorUpdateMode.Normal;
            an.enabled = false; // ticked manually
            var r = go.AddComponent<SpriteRigAnimator>();
            r.animator = an;
            r.sr = sr;
            r.set = set;
            an.Rebind();
            an.Update(0f);
            return r;
        }

        public void Tick(float dt)
        {
            if (hitCooldown > 0f) hitCooldown -= dt;
            if (animator.runtimeAnimatorController != null) animator.Update(dt);
        }

        /// <summary>Walk / Idle locomotion (only for sets with a walk clip).</summary>
        public void SetMoving(bool moving)
        {
            if (set.HasWalk) animator.SetBool(MovingId, moving && !IsDead);
        }

        /// <summary>True while a boss special is playing (normal attacks then resolve without their own swing).</summary>
        public bool InSpecial => (set.HasSpecial && InState(SpecialHash)) || (currentMech != 0 && InState(currentMech)) || InState(EnrageHash);

        /// <summary>Spawn / boss entrance one-shot is playing: the unit holds still and does not swing.</summary>
        public bool InIntro => InState(SpawnHash) || InState(EntranceHash);

        void OneShot(int hash, float speed)
        {
            animator.SetFloat(OneShotSpeedId, speed);
            animator.ResetTrigger(AttackTrig);
            animator.ResetTrigger(HitTrig);
            animator.Play(hash, 0, 0f);
            animator.Update(0f);
        }

        /// <summary>Hero summon entrance (one-shot, then Idle/Walk).</summary>
        public bool PlaySpawn()
        {
            if (IsDead || !SpriteAnimSet.Has(set.spawn)) return false;
            OneShot(SpawnHash, 1f);
            return true;
        }

        /// <summary>Boss arrival (one-shot).</summary>
        public bool PlayEntrance()
        {
            if (IsDead || !SpriteAnimSet.Has(set.entrance)) return false;
            OneShot(EntranceHash, 1f);
            return true;
        }

        /// <summary>Boss Enrage transformation (one-shot).</summary>
        public bool PlayEnrage()
        {
            if (IsDead || !SpriteAnimSet.Has(set.enrage)) return false;
            PastImpact = true;
            OneShot(EnrageHash, 1f);
            return true;
        }

        /// <summary>Ability swing for heroes: like an attack (fitted to the attack interval, raises Impact once).</summary>
        public bool PlayAbility(float attacksPerSecond)
        {
            if (IsDead || !SpriteAnimSet.Has(set.ability)) return false;
            float interval = 1f / Mathf.Max(0.1f, attacksPerSecond);
            float speed = Mathf.Clamp(set.ability.Length / (interval * 0.96f), 1f, 3f);
            animator.SetFloat(AttackSpeedId, speed);
            animator.ResetTrigger(HitTrig);
            animator.ResetTrigger(AttackTrig);
            animator.Play(AbilityHash, 0, 0f);
            PastImpact = false;
            animator.Update(0f);
            return true;
        }

        /// <summary>Plays the boss clip made for this mechanic (if the set has one), fitted so its impact frame lands at
        /// impactAt seconds when impactAt &gt; 0. Falls back to the generic special clip. Returns false if neither exists.</summary>
        public bool PlayMechanic(string mechanic, float impactAt = 0f)
        {
            if (IsDead) return false;
            var mc = set.Mechanic(mechanic);
            if (mc == null) { currentMech = 0; return PlaySpecial(impactAt); }
            float speed = 1f;
            if (impactAt > 0f)
            {
                int f = Mathf.Min(mc.impactFrame, mc.clip.durations.Length - 1);
                float natural = mc.clip.TimeOfFrame(f) + mc.clip.durations[f] * 0.35f;
                speed = Mathf.Clamp(natural / impactAt, 0.4f, 3f);
            }
            currentMech = MechHash(mechanic);
            PastImpact = true; // a pending normal swing is resolved by the caller
            OneShot(currentMech, speed);
            return true;
        }

        /// <summary>Plays the boss special. impactAt &gt; 0 stretches the clip so its impact frame lands at that
        /// many seconds (the mechanic's own damage timing); 0 plays at the authored rate.</summary>
        public bool PlaySpecial(float impactAt = 0f)
        {
            if (IsDead || !set.HasSpecial) return false;
            float speed = 1f;
            if (impactAt > 0f)
            {
                float natural = set.special.TimeOfFrame(set.specialImpactFrame) + set.special.durations[Mathf.Min(set.specialImpactFrame, set.special.durations.Length - 1)] * 0.35f;
                speed = Mathf.Clamp(natural / impactAt, 0.4f, 3f);
            }
            animator.SetFloat(SpecialSpeedId, speed);
            animator.ResetTrigger(AttackTrig);
            animator.ResetTrigger(HitTrig);
            if (InState(SpecialHash)) animator.Play(SpecialHash, 0, 0f);
            else animator.SetTrigger(SpecialTrig);
            PastImpact = true; // a pending normal swing is resolved by the caller
            animator.Update(0f);
            return true;
        }

        bool InState(int hash) => animator.GetCurrentAnimatorStateInfo(0).shortNameHash == hash || (animator.IsInTransition(0) && animator.GetNextAnimatorStateInfo(0).shortNameHash == hash);

        /// <summary>Starts an attack whose clip is time-fitted to the attack interval.</summary>
        public void PlayAttack(float attacksPerSecond)
        {
            if (IsDead) return;
            float interval = 1f / Mathf.Max(0.1f, attacksPerSecond);
            float speed = Mathf.Clamp(set.attack.Length / (interval * 0.96f), 1f, 3f);
            animator.SetFloat(AttackSpeedId, speed);
            animator.ResetTrigger(HitTrig);
            animator.ResetTrigger(AttackTrig);
            // chained attack (or an attack right after an ability swing, whose damage the caller already resolved):
            // start the new swing now instead of queueing it behind the old clip
            if (InState(AttackHash) || InState(AbilityHash)) animator.Play(AttackHash, 0, 0f);
            else animator.SetTrigger(AttackTrig);
            PastImpact = false;
            animator.Update(0f); // take the transition now so the first frame shows this tick
        }

        /// <summary>Plays the hit reaction if it does not cut an attack before its impact. Returns true if it played.</summary>
        public bool TryPlayHit()
        {
            if (IsDead || hitCooldown > 0f) return false;
            if (InState(AttackHash) && !PastImpact) return false;
            if (InState(HitHash)) return false;
            if (InSpecial || InIntro || InState(AbilityHash)) return false;
            hitCooldown = 2.2f;
            animator.ResetTrigger(AttackTrig);
            animator.SetTrigger(HitTrig);
            animator.Update(0f);
            return true;
        }

        public void PlayDeath()
        {
            if (IsDead) return;
            IsDead = true;
            animator.ResetTrigger(AttackTrig);
            animator.ResetTrigger(HitTrig);
            if (set.HasSpecial) animator.ResetTrigger(SpecialTrig);
            if (set.HasWalk) animator.SetBool(MovingId, false);
            animator.SetTrigger(DeathTrig);
            animator.Update(0f);
        }

        /// <summary>Respawn / revive: leaves the held death frame and returns to Idle.</summary>
        public void ResetToIdle()
        {
            IsDead = false;
            PastImpact = true;
            animator.ResetTrigger(DeathTrig);
            animator.ResetTrigger(AttackTrig);
            animator.ResetTrigger(HitTrig);
            if (InState(DeathHash)) animator.SetTrigger(ResetTrig); // Death -> Idle transition
            else animator.Play(IdleHash, 0, 0f);
            animator.Update(0f);
        }

        public string CurrentStateName
        {
            get
            {
                int h = animator.GetCurrentAnimatorStateInfo(0).shortNameHash;
                return h == IdleHash ? "Idle" : h == AttackHash ? "Attack" : h == HitHash ? "Hit" : h == DeathHash ? "Death" : h == WalkHash ? "Walk" : h == SpecialHash ? "Special"
                    : h == SpawnHash ? "Spawn" : h == AbilityHash ? "Ability" : h == EntranceHash ? "Entrance" : h == EnrageHash ? "Enrage" : h == currentMech ? "Mech" : "?";
            }
        }

        // Called by AnimationEvents on the clips (see ZeusAssetBuilder).
        public void OnAnimEvent(string id)
        {
            switch (id)
            {
                case "Impact":
                    if (PastImpact) return; // never fire twice for one attack
                    PastImpact = true;
                    Impact?.Invoke();
                    break;
                case "Swap0":
                    BoltSwap?.Invoke(0);
                    break;
                case "Swap1":
                    BoltSwap?.Invoke(1);
                    break;
                case "SpecialImpact":
                    SpecialImpact?.Invoke();
                    break;
                case "DeathEnd":
                    DeathFinished?.Invoke();
                    break;
            }
        }
    }
}
