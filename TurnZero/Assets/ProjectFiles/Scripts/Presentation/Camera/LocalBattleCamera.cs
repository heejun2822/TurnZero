using System.Collections.Generic;
using Unity.Cinemachine;
using UnityEngine;

namespace TurnZero
{
    [DefaultExecutionOrder(-100)]
    public sealed class LocalBattleCamera : MonoBehaviour
    {
        [SerializeField]
        private Camera cameraView;
        [SerializeField]
        private CinemachineBrain brain;
        [SerializeField]
        private CinemachineCamera manualCamera;
        [SerializeField]
        private CinemachineCamera playbackCamera;

        private BattleSession session;
        private LocalBattleWorld world;
        private LocalBattleMatch match;
        private BattleCameraHitShake hitShake;
        private BattleCameraHitShake manualHitShake;
        private Vector3 manualFocus;
        private Bounds playbackBounds;
        private float manualZoom;
        private int player = -1;
        private bool playbackActive;
        private bool hasShot;
        private bool manualOverride;
        private bool movementShot;

        public Camera Camera => cameraView;
        public Vector3 FocusPoint => playbackActive ? playbackBounds.center : manualFocus;
        public float Zoom => manualZoom;
        public Vector2 ShakeOffset => playbackActive ? hitShake.Offset : manualHitShake.Offset;
        public bool ManualEnabled => CanAcceptInput && (!session.Running || manualOverride);
        public bool CanAcceptInput => session != null && !session.ShowHelp && (session.CanUseCamera || session.Running);
        public bool CanResumeAuto => session != null && session.Running && !session.IsFastForwarding && manualOverride;

        public void Bind(BattleSession value, LocalBattleWorld board)
        {
            Unsubscribe();

            session = value;
            world = board;
            hitShake = playbackCamera.GetComponent<BattleCameraHitShake>();
            manualHitShake = manualCamera.GetComponent<BattleCameraHitShake>();
            if (manualHitShake == null)
            {
                manualHitShake = manualCamera.gameObject.AddComponent<BattleCameraHitShake>();
            }
            match = null;

            if (isActiveAndEnabled)
            {
                Subscribe();
            }
        }

        private void Subscribe()
        {
            session.Events.PanRequested += Pan;
            session.Events.ZoomRequested += ChangeZoom;
            session.Events.FocusRequested += Focus;
            session.Events.Changed += Refresh;
            session.Events.MovementRequested += ShowMovement;
            session.Events.ActionFocusRequested += ShowAction;
            session.Events.HitRequested += Shake;
            Refresh();
        }

        private void Refresh()
        {
            if (!session.Running)
            {
                manualOverride = false;
                hasShot = false;
                ReturnToManual();
                manualHitShake.Clear();
            }
            else if (session.IsFastForwarding)
            {
                ReturnToManual();
                manualHitShake.Clear();
            }

            bool newMatch = match != session.Match;
            match = session.Match;

            if (newMatch)
            {
                manualZoom = session.Configuration.InitialZoom;
            }

            if (session.Player == player && !newMatch)
            {
                return;
            }

            player = session.Player;
            int row = player == 0 ? session.Rules.HomeHeight - 2 : session.Rules.Height - session.Rules.HomeHeight + 1;
            Vector3 home = world.Position(new GridCell(session.Rules.Width / 2, row));
            home.x = 0;

            Quaternion rotation = Quaternion.Euler(session.Configuration.CameraPitch, player * 180, 0);
            manualCamera.transform.rotation = rotation;
            playbackCamera.transform.rotation = rotation;
            manualFocus = home;
            manualCamera.PreviousStateIsValid = false;
            playbackCamera.PreviousStateIsValid = false;
            brain.ResetState();
        }

        private void LateUpdate()
        {
            if (session == null)
            {
                return;
            }

            cameraView.rect = new Rect(0, 0, 1, 1);
            float boardDistance = FullBoardDistance();
            PlaceAnchor(manualCamera, manualFocus, boardDistance * manualZoom);

            if (hasShot)
            {
                float maximumDistance = boardDistance * session.Configuration.MaximumZoom;
                if (movementShot)
                {
                    Rect viewport = MovementViewport();
                    float distance = Mathf.Min(maximumDistance,
                        Mathf.Clamp(MovementDistance(playbackBounds, viewport), boardDistance * 0.45f,
                            boardDistance * session.Configuration.MovementCameraMaximumDistanceRatio));
                    Transform shot = playbackCamera.transform;
                    Vector2 offset = (viewport.center - new Vector2(0.5f, 0.5f)) * (2 * VerticalSlope() * distance);
                    Vector3 focus = playbackBounds.center - shot.right * (offset.x * cameraView.aspect) - shot.up * offset.y;
                    PlaceAnchor(playbackCamera, focus, distance);
                }
                else
                {
                    float distance = Mathf.Min(maximumDistance,
                        Mathf.Max(boardDistance * 0.4f,
                            FitDistance(playbackBounds.extents.x + world.Spacing, playbackBounds.extents.z + world.Spacing, 0.72f, 0.70f)));
                    PlaceAnchor(playbackCamera, playbackBounds.center, distance);
                }
            }
        }

        private void PlaceAnchor(CinemachineCamera shot, Vector3 focus, float distance)
        {
            shot.Follow.position = focus - shot.transform.forward * distance;
            shot.Lens.FarClipPlane = distance + session.Rules.Height * world.Spacing * 3;
        }

        private float FullBoardDistance()
        {
            return FitDistance(session.Rules.Width * world.Spacing * 0.5f,
                session.Rules.Height * world.Spacing * 0.5f, 1, 1) * 1.07f;
        }

        private Rect MovementViewport()
        {
            Rect safe = Screen.safeArea;
            float width = Mathf.Max(1, Screen.width);
            float height = Mathf.Max(1, Screen.height);
            bool portrait = height > width;
            return new Rect((safe.x + safe.width * 0.03f) / width, (safe.y + safe.height * 0.22f) / height,
                safe.width * (portrait ? 0.45f : 0.68f) / width, safe.height * 0.60f / height);
        }

        private float MovementDistance(Bounds bounds, Rect viewport)
        {
            float padding = world.Spacing * 0.65f;
            float depthAlongView = (bounds.extents.z + padding) * Mathf.Cos(session.Configuration.CameraPitch * Mathf.Deg2Rad);
            Vector2 offset = viewport.center - new Vector2(0.5f, 0.5f);
            float vertical = VerticalSlope();
            return FitDistance(bounds.extents.x + padding + 2 * Mathf.Abs(offset.x) * vertical * cameraView.aspect * depthAlongView,
                bounds.extents.z + padding, viewport.width, viewport.height) + 2 * Mathf.Abs(offset.y) * depthAlongView / viewport.height;
        }

        private float FitDistance(float halfWidth, float halfDepth, float usableWidth, float usableHeight)
        {
            float pitch = session.Configuration.CameraPitch * Mathf.Deg2Rad;
            float vertical = VerticalSlope();
            float horizontal = vertical * cameraView.aspect;
            return Mathf.Max(halfWidth / (horizontal * usableWidth),
                halfDepth * Mathf.Sin(pitch) / (vertical * usableHeight)) + halfDepth * Mathf.Cos(pitch);
        }

        private float VerticalSlope()
        {
            return Mathf.Tan(manualCamera.Lens.FieldOfView * Mathf.Deg2Rad * 0.5f);
        }

        private void ShowMovement(IReadOnlyList<BattleCue> cues, BattleView initial)
        {
            Rect viewport = MovementViewport();
            float limit = FullBoardDistance() * Mathf.Min(session.Configuration.MaximumZoom,
                session.Configuration.MovementCameraMaximumDistanceRatio);
            Bounds bounds = MovementCameraFraming.Select(cues, initial, session.Rules.UnitVision, world.Position,
                candidate => MovementDistance(candidate, viewport) <= limit, GroundFocus());

            FramePlayback(bounds, true);
        }

        private void ShowAction(BattleCue cue)
        {
            FramePlayback(CueBounds(cue), false);
        }

        private Bounds CueBounds(BattleCue cue)
        {
            // Observed attack centres are public; movement endpoints and hidden actors stay redacted.
            Bounds bounds = new Bounds(world.Position(cue.Target), Vector3.zero);

            if (cue.SourceVisible)
            {
                bounds.Encapsulate(world.Position(cue.Source));
            }

            if (cue.Kind == CueKind.Attack || cue.Kind == CueKind.Skill)
            {
                foreach (GridCell cell in BattleVisibility.Area(session.Rules, cue.Target, cue.Area))
                {
                    bounds.Encapsulate(world.Position(cell));
                }
            }

            return bounds;
        }

        private void FramePlayback(Bounds bounds, bool movement)
        {
            if (!session.Running || session.IsFastForwarding)
            {
                return;
            }

            playbackBounds = bounds;
            movementShot = movement;
            hasShot = true;

            if (!manualOverride)
            {
                ActivatePlayback();
            }
        }

        private void ActivatePlayback()
        {
            if (!playbackActive)
            {
                playbackActive = true;
                playbackCamera.PreviousStateIsValid = false;
                playbackCamera.Priority = 20;
            }
        }

        private void ReturnToManual()
        {
            if (!playbackActive)
            {
                return;
            }

            playbackActive = false;
            playbackCamera.Priority = 0;
            hitShake.Clear();
        }

        private void Shake(BattleCue cue)
        {
            if (!session.Running || session.IsFastForwarding || (cue.Kind != CueKind.Attack && cue.Kind != CueKind.Skill))
            {
                return;
            }

            if (playbackActive)
            {
                hitShake.Play(session.Configuration.HitShakeSeconds, session.Configuration.HitShakeStrength);
            }
            else if (manualOverride)
            {
                Vector3 viewport = cameraView.WorldToViewportPoint(world.Position(cue.Target));
                if (viewport.z > 0 && viewport.x >= 0 && viewport.x <= 1 && viewport.y >= 0 && viewport.y <= 1)
                {
                    manualHitShake.Play(session.Configuration.HitShakeSeconds, session.Configuration.HitShakeStrength);
                }
            }
        }

        private void Pan(Vector2 pixels)
        {
            if (pixels.sqrMagnitude <= 0.001f || !BeginManual())
            {
                return;
            }

            float factor = world.Spacing * session.Rules.Height * manualZoom / Mathf.Max(100, Screen.height);
            Transform shot = manualCamera.transform;
            Vector3 forward = Vector3.ProjectOnPlane(shot.forward, Vector3.up).normalized;
            SetManualFocus(manualFocus - (shot.right * pixels.x + forward * pixels.y) * factor);
        }

        private void ChangeZoom(float amount)
        {
            if (Mathf.Abs(amount) > 0.001f && BeginManual())
            {
                manualZoom = Mathf.Clamp(
                    manualZoom * Mathf.Exp(-amount * session.Configuration.ZoomSensitivity),
                    session.Configuration.MinimumZoom,
                    session.Configuration.MaximumZoom);
            }
        }

        private void Focus(GridCell cell, bool immediate)
        {
            if (!CanAcceptInput || session.Running)
            {
                return;
            }

            SetManualFocus(world.Position(cell));

            if (immediate)
            {
                manualCamera.PreviousStateIsValid = false;
            }
        }

        private bool BeginManual()
        {
            if (!CanAcceptInput)
            {
                return false;
            }

            if (session.Running && !manualOverride)
            {
                manualOverride = true;
                if (playbackActive || brain.IsBlending)
                {
                    Vector3 focus = GroundFocus();
                    float distance = Vector3.Distance(focus, cameraView.transform.position);
                    SetManualFocus(focus);
                    manualZoom = Mathf.Clamp(distance / FullBoardDistance(),
                        session.Configuration.MinimumZoom, session.Configuration.MaximumZoom);
                    manualCamera.PreviousStateIsValid = false;
                    ReturnToManual();
                    brain.ResetState();
                }

                session.Events.Refresh();
            }

            return true;
        }

        public void ResumeAuto()
        {
            if (!CanResumeAuto || session.ShowHelp)
            {
                return;
            }

            manualOverride = false;
            manualHitShake.Clear();
            if (hasShot)
            {
                ActivatePlayback();
            }

            session.Events.Refresh();
        }

        private Vector3 GroundFocus()
        {
            Ray ray = new Ray(cameraView.transform.position, cameraView.transform.forward);
            Plane ground = new Plane(Vector3.up, Vector3.zero);
            return ground.Raycast(ray, out float distance) ? ray.GetPoint(distance) : manualFocus;
        }

        private void SetManualFocus(Vector3 point)
        {
            float x = session.Rules.Width * world.Spacing * 0.5f;
            float z = session.Rules.Height * world.Spacing * 0.5f;
            manualFocus = new Vector3(Mathf.Clamp(point.x, -x, x), 0, Mathf.Clamp(point.z, -z, z));
        }

        public bool OnBoard(Vector2 screen)
        {
            return cameraView.pixelRect.Contains(screen);
        }

        private void OnEnable()
        {
            if (session != null)
            {
                Subscribe();
            }
        }

        private void OnDisable()
        {
            Unsubscribe();
            manualHitShake?.Clear();

            if (hitShake != null)
            {
                ReturnToManual();
            }
        }

        private void Unsubscribe()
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
            session.Events.ActionFocusRequested -= ShowAction;
            session.Events.HitRequested -= Shake;
        }
    }
}
