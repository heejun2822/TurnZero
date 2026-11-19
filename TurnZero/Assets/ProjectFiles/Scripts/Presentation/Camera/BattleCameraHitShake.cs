using Unity.Cinemachine;
using UnityEngine;

namespace TurnZero
{
    public sealed class BattleCameraHitShake : CinemachineExtension
    {
        private float startedAt;
        private float duration;
        private float strength;

        public Vector2 Offset { get; private set; }

        public void Play(float seconds, float amplitude)
        {
            startedAt = Time.unscaledTime;
            duration = seconds;
            strength = amplitude;
        }

        public void Clear()
        {
            duration = 0;
            Offset = Vector2.zero;
        }

        protected override void PostPipelineStageCallback(
            CinemachineVirtualCameraBase camera, CinemachineCore.Stage stage, ref CameraState state, float deltaTime)
        {
            if (stage != CinemachineCore.Stage.Noise)
            {
                return;
            }

            float elapsed = Time.unscaledTime - startedAt;
            if (elapsed >= duration || strength <= 0)
            {
                Clear();
                return;
            }

            float amplitude = strength * (1 - elapsed / duration);
            Offset = new Vector2(Mathf.Sin(elapsed * 80 + 1.2f), Mathf.Cos(elapsed * 103)) * amplitude;
            state.PositionCorrection += state.RawOrientation * new Vector3(Offset.x, Offset.y, 0);
        }
    }
}
