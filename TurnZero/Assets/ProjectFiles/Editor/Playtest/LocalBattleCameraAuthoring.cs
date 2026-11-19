using Unity.Cinemachine;
using Unity.Cinemachine.TargetTracking;
using UnityEngine;

namespace TurnZero.Editor
{
    internal static class LocalBattleCameraAuthoring
    {
        internal static void Configure(LocalBattleCamera rig)
        {
            Camera output = rig.GetComponent<Camera>();
            Transform root = rig.transform.parent;
            CinemachineBrain brain = output.gameObject.AddComponent<CinemachineBrain>();
            brain.UpdateMethod = CinemachineBrain.UpdateMethods.LateUpdate;
            brain.IgnoreTimeScale = true;
            brain.DefaultBlend = new CinemachineBlendDefinition(CinemachineBlendDefinition.Styles.EaseInOut, 0.35f);

            CinemachineCamera manual = CreateShot(root, output, "Manual Camera", 10, 0.32f);
            CinemachineCamera playback = CreateShot(root, output, "Playback Camera", 0, 0.38f);
            playback.gameObject.AddComponent<BattleCameraHitShake>();

            LocalPlaytestBuilder.Wire(rig,
                ("cameraView", output), ("brain", brain), ("manualCamera", manual), ("playbackCamera", playback));
        }

        private static CinemachineCamera CreateShot(Transform root, Camera output, string name, int priority, float damping)
        {
            GameObject target = new GameObject(name + " Anchor");
            target.transform.SetParent(root, false);
            target.transform.position = output.transform.position;

            GameObject shot = new GameObject(name, typeof(CinemachineCamera), typeof(CinemachineFollow));
            shot.transform.SetParent(root, false);
            shot.transform.SetPositionAndRotation(output.transform.position, output.transform.rotation);

            CinemachineCamera camera = shot.GetComponent<CinemachineCamera>();
            camera.Lens = LensSettings.FromCamera(output);
            camera.Priority = priority;
            camera.Follow = target.transform;
            camera.LookAt = null;

            CinemachineFollow follow = shot.GetComponent<CinemachineFollow>();
            follow.TrackerSettings.BindingMode = BindingMode.WorldSpace;
            follow.TrackerSettings.PositionDamping = Vector3.one * damping;
            follow.FollowOffset = Vector3.zero;

            return camera;
        }
    }
}
