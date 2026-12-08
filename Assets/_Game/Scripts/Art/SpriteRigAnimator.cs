using System;
using UnityEngine;

namespace OneGodArmy
{
    /// <summary>
    /// Drives a frame-by-frame character through its Animator controller (Idle / Attack / Hit / Death).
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
        static readonly int AttackTrig = Animator.StringToHash("Attack");
        static readonly int HitTrig = Animator.StringToHash("Hit");
        static readonly int DeathTrig = Animator.StringToHash("Death");
        static readonly int ResetTrig = Animator.StringToHash("Reset");
        static readonly int AttackSpeedId = Animator.StringToHash("AttackSpeed");

        public Animator animator;
        public SpriteRenderer sr;
        public SpriteAnimSet set;

        /// <summary>Raised once per attack, on the clip's impact frame.</summary>
        public event Action Impact;
        /// <summary>Raised on the frames where the bolt changes hands (masked with a spark).</summary>
        public event Action<int> BoltSwap;
        public event Action DeathFinished;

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
            if (InState(AttackHash)) animator.Play(AttackHash, 0, 0f); // chained attack: restart the swing now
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
                return h == IdleHash ? "Idle" : h == AttackHash ? "Attack" : h == HitHash ? "Hit" : h == DeathHash ? "Death" : "?";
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
                case "DeathEnd":
                    DeathFinished?.Invoke();
                    break;
            }
        }
    }
}
