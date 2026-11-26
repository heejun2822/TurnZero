using System.Collections;
using UnityEngine;

namespace TurnZero
{
    public sealed class LocalActorAnimation : MonoBehaviour
    {
        [SerializeField]
        private float deathSeconds = 0.65f;
        private Animator[] animators;
        private Quaternion facing;
        private bool frozen;

        public bool IsMoving { get; private set; }
        public bool IsDying { get; private set; }
        public bool IsFrozen => frozen;

        private void Awake()
        {
            Initialize();
        }

        private void Initialize()
        {
            if (animators != null)
            {
                return;
            }

            animators = GetComponentsInChildren<Animator>(true);
            facing = transform.rotation;

            foreach (Animator animator in animators)
            {
                animator.applyRootMotion = false;
                animator.updateMode = AnimatorUpdateMode.UnscaledTime;
                animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            }
        }

        public void SetFrozen(bool value)
        {
            Initialize();
            frozen = value;

            foreach (Animator animator in animators)
            {
                animator.enabled = !value && animator.runtimeAnimatorController != null;
            }
        }

        public void Idle()
        {
            IsMoving = false;
            IsDying = false;
            Play(GameDefinitions.ActorIdleState, 0);
        }

        public void Move(Vector3 direction, float seconds)
        {
            Face(direction);
            IsMoving = true;
            Play(GameDefinitions.ActorMoveState, seconds);
        }

        public void Attack(Vector3 direction, float seconds)
        {
            Face(direction);
            Play(GameDefinitions.ActorAttackState, seconds);
        }

        public void Revive()
        {
            Idle();
            Play(GameDefinitions.ActorReviveState, 0.6f);
        }

        public void DieAndRemove()
        {
            IsDying = true;
            IsMoving = false;
            Play(GameDefinitions.ActorDeathState, deathSeconds);
            StartCoroutine(RemoveAfterDeath());
        }

        private void Face(Vector3 direction)
        {
            direction.y = 0;
            if (direction.sqrMagnitude > 0.001f)
            {
                facing = Quaternion.LookRotation(direction);
            }
        }

        private void Play(string state, float seconds)
        {
            Initialize();
            if (frozen || !Application.isPlaying)
            {
                return;
            }

            int hash = Animator.StringToHash(state);
            foreach (Animator animator in animators)
            {
                if (animator.runtimeAnimatorController == null || !animator.HasState(0, hash))
                {
                    continue;
                }

                animator.Play(hash, 0, 0);
                animator.Update(0);
                float length = animator.GetCurrentAnimatorStateInfo(0).length;
                animator.speed = seconds > 0 && length > 0 ? length / Mathf.Max(0.05f, seconds) : 1;
            }
        }

        private IEnumerator RemoveAfterDeath()
        {
            float elapsed = 0;
            while (elapsed < deathSeconds + 0.1f)
            {
                elapsed += Time.unscaledDeltaTime;
                yield return null;
            }

            Destroy(gameObject);
        }

        private void LateUpdate()
        {
            foreach (Animator animator in animators)
            {
                if (animator.enabled && animator.runtimeAnimatorController != null && animator.speed != 1 &&
                    animator.GetCurrentAnimatorStateInfo(0).IsName(GameDefinitions.ActorIdleState))
                {
                    animator.speed = 1;
                }
            }

            if (!frozen && !IsDying)
            {
                transform.rotation = Quaternion.RotateTowards(transform.rotation, facing, 540 * Time.unscaledDeltaTime);
            }
        }
    }
}
