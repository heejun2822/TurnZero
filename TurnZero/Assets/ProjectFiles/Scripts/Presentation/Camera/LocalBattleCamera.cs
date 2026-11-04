using UnityEngine;

namespace TurnZero
{
    public sealed class LocalBattleCamera : MonoBehaviour
    {
        [SerializeField]
        private Camera cameraView;
        private BattleSession session;
        private LocalBattleWorld world;
        private LocalBattleMatch match;
        private Vector3 focus;
        private Vector3 target;
        private float zoom;
        private int player = -1;
        private bool resolution;
        private Vector3 manualTarget;
        private float manualZoom;
        private float shakeStartedAt = float.NegativeInfinity;

        public Camera Camera => cameraView;
        public Vector3 FocusPoint => target;
        public float Zoom => zoom;
        public Vector2 ShakeOffset { get; private set; }
        public bool ManualEnabled => session != null && session.CanUseCamera && !session.ShowHelp;

        public void Bind(BattleSession value, LocalBattleWorld board)
        {
            session = value;
            world = board;
            zoom = session.Configuration.InitialZoom;

            session.Events.PanRequested += Pan;
            session.Events.ZoomRequested += ChangeZoom;
            session.Events.FocusRequested += Focus;
            session.Events.Changed += Refresh;
            session.Events.MovementRequested += ShowMovement;
            session.Events.HitRequested += Shake;
            Refresh();
        }

        private void Refresh()
        {
            if (session.Running && !resolution)
            {
                resolution = true;
                manualTarget = target;
                manualZoom = zoom;
            }
            else if (!session.Running && resolution)
            {
                resolution = false;
                target = manualTarget;
                zoom = manualZoom;
            }

            bool newMatch = match != session.Match;
            match = session.Match;

            if (newMatch || !session.Running)
            {
                ClearShake();
            }

            if (newMatch)
            {
                zoom = session.Configuration.InitialZoom;
            }

            if (session.Player == player && !newMatch)
            {
                return;
            }

            player = session.Player;
            int row = player == 0 ? session.Rules.HomeHeight - 2 : session.Rules.Height - session.Rules.HomeHeight + 1;

            target = world.Position(new GridCell(session.Rules.Width / 2, row));
            target.x = 0;

            focus = target;
        }

        private void LateUpdate()
        {
            if (session == null)
            {
                return;
            }

            // Clear and draw the whole screen so dismissed overlay UI cannot remain outside the viewport.
            cameraView.rect = new Rect(0, 0, 1, 1);
            focus = Vector3.Lerp(focus, target, 1 - Mathf.Exp(-Time.unscaledDeltaTime * 12));
            float pitch = session.Configuration.CameraPitch;

            cameraView.transform.rotation = Quaternion.Euler(pitch, player * 180, 0);
            float boardHeight = session.Rules.Height * world.Spacing;
            float boardWidth = session.Rules.Width * world.Spacing;
            float aspect = (float)Screen.width / Mathf.Max(1, Screen.height);
            float vertical = Mathf.Tan(cameraView.fieldOfView * Mathf.Deg2Rad / 2);
            float fit = Mathf.Max(boardHeight * Mathf.Sin(pitch * Mathf.Deg2Rad) / (2 * vertical), boardWidth / (2 * vertical * aspect)) + boardHeight * Mathf.Cos(pitch * Mathf.Deg2Rad) / 2;
            float distance = fit * zoom * 1.07f;

            ShakeOffset = HitOffset();
            cameraView.transform.position = focus - cameraView.transform.forward * distance +
                cameraView.transform.right * ShakeOffset.x + cameraView.transform.up * ShakeOffset.y;
            cameraView.farClipPlane = distance + boardHeight * 3;
        }

        private void Shake(BattleCue cue)
        {
            if (!session.IsFastForwarding && (cue.Kind == CueKind.Attack || cue.Kind == CueKind.Skill))
            {
                shakeStartedAt = Time.unscaledTime;
            }
        }

        private Vector2 HitOffset()
        {
            float duration = session.Configuration.HitShakeSeconds;
            float elapsed = Time.unscaledTime - shakeStartedAt;

            if (duration <= 0 || elapsed >= duration)
            {
                return Vector2.zero;
            }

            float strength = session.Configuration.HitShakeStrength * (1 - elapsed / duration);
            return new Vector2(Mathf.Sin(elapsed * 80 + 1.2f), Mathf.Cos(elapsed * 103)) * strength;
        }

        private void OnDisable()
        {
            ClearShake();
        }

        private void ClearShake()
        {
            if (cameraView != null)
            {
                cameraView.transform.position -= cameraView.transform.right * ShakeOffset.x + cameraView.transform.up * ShakeOffset.y;
            }

            shakeStartedAt = float.NegativeInfinity;
            ShakeOffset = Vector2.zero;
        }

        private void ShowMovement()
        {
            target = Vector3.zero;
            zoom = Mathf.Clamp(1, session.Configuration.MinimumZoom, session.Configuration.MaximumZoom);
        }

        private void Pan(Vector2 pixels)
        {
            if (!ManualEnabled)
            {
                return;
            }

            float factor = world.Spacing * session.Rules.Height * zoom / Mathf.Max(100, Screen.height);
            Vector3 right = cameraView.transform.right;
            Vector3 forward = Vector3.ProjectOnPlane(cameraView.transform.forward, Vector3.up).normalized;

            target -= (right * pixels.x + forward * pixels.y) * factor;
            Clamp();
        }

        private void ChangeZoom(float amount)
        {
            if (!ManualEnabled)
            {
                return;
            }

            zoom = Mathf.Clamp(
                zoom * Mathf.Exp(-amount * session.Configuration.ZoomSensitivity),
                session.Configuration.MinimumZoom,
                session.Configuration.MaximumZoom);
            Clamp();
        }

        private void Focus(GridCell cell, bool immediate)
        {
            if (session.Running)
            {
                zoom = manualZoom;
            }

            target = world.Position(cell);
            Clamp();

            if (immediate)
            {
                focus = target;
            }
        }

        private void Clamp()
        {
            float x = session.Rules.Width * world.Spacing * 0.5f;
            float z = session.Rules.Height * world.Spacing * 0.5f;

            target.x = Mathf.Clamp(target.x, -x, x);
            target.z = Mathf.Clamp(target.z, -z, z);
            target.y = 0;
        }

        public bool OnBoard(Vector2 screen)
        {
            return cameraView.pixelRect.Contains(screen);
        }

        private void OnDestroy()
        {
            if (session == null)
            {
                return;
            }

            session.Events.PanRequested -= Pan;
            session.Events.ZoomRequested -= ChangeZoom;

            session.Events.FocusRequested -= Focus;
            session.Events.Changed -= Refresh;

            session.Events.MovementRequested -= ShowMovement;
            session.Events.HitRequested -= Shake;
        }
    }
}
