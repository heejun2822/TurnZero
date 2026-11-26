using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace TurnZero.Editor
{
    internal static class MechAnimationAuthoring
    {
        internal static void Configure(Animator animator, string key, bool body, bool fast = false)
        {
            animator.applyRootMotion = false;
            animator.updateMode = AnimatorUpdateMode.UnscaledTime;
            animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            AnimationClip[] clips = animator.runtimeAnimatorController == null
                ? new AnimationClip[0] : animator.runtimeAnimatorController.animationClips;
            AnimationClip Find(params string[] words)
            {
                foreach (string word in words)
                {
                    AnimationClip clip = clips.FirstOrDefault(candidate => candidate.name.ToLowerInvariant().Contains(word));
                    if (clip != null)
                    {
                        return clip;
                    }
                }

                return null;
            }

            string folder = GameDefinitions.AssetRoot + "Art/Animations/Mechs";
            Directory.CreateDirectory(folder);
            string path = folder + "/" + key + ".controller";
            AnimatorController controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(path);
            if (controller != null)
            {
                animator.runtimeAnimatorController = controller;
                return;
            }

            controller = AnimatorController.CreateAnimatorControllerAtPath(path);
            AnimatorStateMachine machine = controller.layers[0].stateMachine;
            AnimatorState Add(string name, AnimationClip source, bool loop)
            {
                AnimatorState state = machine.AddState(name);
                if (source != null)
                {
                    AnimationClip clip = Object.Instantiate(source);
                    clip.name = key + " " + name;
                    AnimationClipSettings settings = AnimationUtility.GetAnimationClipSettings(clip);
                    settings.loopTime = loop;
                    AnimationUtility.SetAnimationClipSettings(clip, settings);
                    AssetDatabase.AddObjectToAsset(clip, controller);
                    state.motion = clip;
                }

                return state;
            }

            AnimatorState idle = Add(GameDefinitions.ActorIdleState, body ? Find("idle_simple", "_idle") : null, true);
            machine.defaultState = idle;
            if (body)
            {
                Add(GameDefinitions.ActorMoveState, fast ? Find("_run", "_walk", "_roll") : Find("_walk", "_roll"), true);
                Add(GameDefinitions.ActorDeathState, Find("_death", "fall_back"), false);
                AnimatorState revive = Add(GameDefinitions.ActorReviveState, Find("_activate", "idle_simple", "_idle"), false);
                ReturnToIdle(revive, idle);
            }
            else
            {
                AnimationClip source = Find("shoot");
                if (source == null)
                {
                    source = new AnimationClip { name = key + " recoil" };
                    source.SetCurve("Visual", typeof(Transform), "localPosition.z", new AnimationCurve(
                        new Keyframe(0, 0), new Keyframe(0.05f, -0.22f), new Keyframe(0.35f, 0)));
                }

                AnimatorState attack = Add(GameDefinitions.ActorAttackState, source, false);
                if (!AssetDatabase.Contains(source))
                {
                    Object.DestroyImmediate(source);
                }

                Add(GameDefinitions.ActorDeathState, null, false);
                ReturnToIdle(attack, idle);
            }

            animator.runtimeAnimatorController = controller;
            EditorUtility.SetDirty(controller);
        }

        private static void ReturnToIdle(AnimatorState from, AnimatorState idle)
        {
            AnimatorStateTransition transition = from.AddTransition(idle);
            transition.hasExitTime = true;
            transition.exitTime = 1;
            transition.duration = 0.06f;
        }
    }
}
