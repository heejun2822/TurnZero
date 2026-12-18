using System.Collections;
using UnityEngine;

namespace TurnZero
{
    public sealed class LocalActorAnimation : MonoBehaviour
    {
        [SerializeField]
        private float deathSeconds = 0.65f;
        [SerializeField]
        private float movementBlendSeconds = 0.08f;
        [SerializeField]
        private float turnSeconds = 0.2f;
        private Animator[] animators;
        private Quaternion facing;
        private bool frozen;
        private float turnVelocity;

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
            bool moving = IsMoving;
            IsMoving = false;
            IsDying = false;
            Play(GameDefinitions.ActorIdleState, 0, moving ? movementBlendSeconds : 0);
        }

        public void Move(Vector3 direction, float seconds)
        {
            Face(direction);
            if (IsMoving)
            {
                return;
            }

            IsMoving = true;
            Play(GameDefinitions.ActorMoveState, seconds, movementBlendSeconds);
        }

        public void MovementFacing(Vector3 direction, Vector3 nextDirection, float remaining)
        {
            Face(direction);
            float lead = turnSeconds * 0.5f;
            if (nextDirection.sqrMagnitude > 0.001f && remaining < lead && lead > 0)
            {
                float blend = Mathf.SmoothStep(0, 0.5f, 1 - remaining / lead);
                facing = Quaternion.Slerp(facing, Quaternion.LookRotation(nextDirection), blend);
            }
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

        private void Play(string state, float seconds, float blendSeconds = 0)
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

                if (blendSeconds > 0)
                {
                    animator.CrossFadeInFixedTime(hash, blendSeconds, 0, 0);
                }
                else
                {
                    animator.Play(hash, 0, 0);
                }

                animator.Update(0);
                float length = blendSeconds > 0 ? animator.GetNextAnimatorStateInfo(0).length
                    : animator.GetCurrentAnimatorStateInfo(0).length;
                animator.speed = seconds > 0 && length > 0 ? length / Mathf.Max(0.05f, seconds) : 1;
                if (blendSeconds > 0)
                {
                    // Keep blend duration in real seconds even when the walking clip runs faster.
                    animator.CrossFadeInFixedTime(hash, blendSeconds * animator.speed, 0, 0);
                    animator.Update(0);
                }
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
                if (animator.enabled && animator.runtimeAnimatorController != null &&
                    animator.speed != 1 && !animator.IsInTransition(0) &&
                    animator.GetCurrentAnimatorStateInfo(0).IsName(GameDefinitions.ActorIdleState))
                {
                    animator.speed = 1;
                }
            }

            if (!frozen && !IsDying)
            {
                float yaw = Mathf.SmoothDampAngle(transform.eulerAngles.y, facing.eulerAngles.y, ref turnVelocity,
                    Mathf.Max(0.01f, turnSeconds * 0.5f), Mathf.Infinity, Time.unscaledDeltaTime);
                transform.rotation = Quaternion.Euler(facing.eulerAngles.x, yaw, facing.eulerAngles.z);
            }
        }
    }
}
