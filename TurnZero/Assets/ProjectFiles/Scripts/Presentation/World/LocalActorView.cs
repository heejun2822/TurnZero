using System.Collections;
using System.Linq;
using TMPro;
using UnityEngine;

namespace TurnZero
{
    public sealed class LocalActorView : MonoBehaviour
    {
        [SerializeField]
        private int entityId;
        [SerializeField]
        private TMP_Text label;
        [SerializeField]
        private Renderer selection;
        [SerializeField]
        private Renderer[] teamParts;
        [SerializeField]
        private Renderer[] modelParts;
        [SerializeField]
        private GameObject modelRoot;
        [SerializeField]
        private GameObject modelPrefab;
        [SerializeField]
        private bool ghostModel;
        [SerializeField]
        private LocalActorHealthView healthBar;
        [SerializeField]
        private Renderer contactShadow;
        private Camera viewCamera;
        private Coroutine movement;
        private MaterialPropertyBlock block;
        private Vector3 modelScale = Vector3.one;
        private LocalActorAnimation modelAnimation;
        private GameObject deathModel;
        private bool wasDefeated;
        private bool acting;
        private Vector3 selectionScale;
        private float hitUntil;
        private bool hitFlash;

        public int EntityId => entityId;
        public GridCell Cell { get; private set; }

        internal float ModelHitDistance(Ray ray)
        {
            float closest = float.PositiveInfinity;
            foreach (Renderer part in modelParts)
            {
                if (part.enabled && part.gameObject.activeInHierarchy &&
                    part.bounds.IntersectRay(ray, out float distance) && distance < closest)
                {
                    closest = distance;
                }
            }

            return closest;
        }

        public void Bind(Camera camera)
        {
            viewCamera = camera;
            healthBar.Bind(camera, entityId < GameDefinitions.FirstBaseId
                ? (entityId - 1) % GameDefinitions.CharactersPerTeam + 1 : 0,
                entityId < GameDefinitions.FirstBaseId ? label : null);
            if (selectionScale == Vector3.zero)
            {
                selectionScale = selection.transform.localScale;
            }

            CacheModel();
        }

        public void EnsureModel(GameObject prefab)
        {
            if (prefab == null || prefab == modelPrefab)
            {
                return;
            }

            if (modelRoot != null)
            {
                Destroy(modelRoot);
            }

            modelRoot = Instantiate(prefab, transform);
            modelRoot.name = "Model";
            modelPrefab = prefab;

            CacheModel();
        }

        private void CacheModel()
        {
            if (modelRoot == null)
            {
                return;
            }

            modelScale = modelRoot.transform.localScale;
            modelParts = modelRoot.GetComponentsInChildren<Renderer>(true);
            teamParts = modelParts.Where(r => r.name == "Team marker" || r.name.Contains("Scarf") || r.name.Contains("Banner")).ToArray();
            modelAnimation = modelRoot.GetComponent<LocalActorAnimation>();
            modelAnimation?.SetFrozen(ghostModel);

            if (teamParts.Length == 0 && modelParts.Length > 0)
            {
                teamParts = new[] { modelParts[0] };
            }

            if (ghostModel)
            {
                foreach (Collider collider in modelRoot.GetComponentsInChildren<Collider>())
                {
                    collider.enabled = false;
                }
            }
        }

        public void Render(
            bool visible,
            GridCell cell,
            Vector3 position,
            string text,
            Color team,
            bool selected,
            bool ghost = false,
            bool showLabel = true,
            float modelSize = 1,
            bool defeated = false,
            bool animateDeath = true,
            bool acting = false,
            bool stealth = false,
            bool continueMovement = false)
        {
            this.acting = visible && acting && !ghost;
            if (modelRoot != null)
            {
                modelRoot.SetActive(true);
            }

            if (movement != null)
            {
                StopCoroutine(movement);
                movement = null;
            }

            if (!continueMovement || !visible || defeated || ghost)
            {
                if (modelAnimation != null && modelAnimation.IsMoving)
                {
                    modelAnimation.Idle();
                }
            }

            bool wasVisible = gameObject.activeSelf;
            if (defeated && !wasDefeated && wasVisible && animateDeath && modelAnimation != null && Application.isPlaying)
            {
                ClearDeathModel();
                deathModel = Instantiate(modelRoot, modelRoot.transform.position, modelRoot.transform.rotation, transform.parent);
                deathModel.name = "Defeated model";
                foreach (Collider collider in deathModel.GetComponentsInChildren<Collider>(true))
                {
                    collider.enabled = false;
                }

                Transform marker = deathModel.transform.Find("Team marker");
                if (marker != null)
                {
                    marker.gameObject.SetActive(false);
                }

                deathModel.GetComponent<LocalActorAnimation>().DieAndRemove();
            }

            if (!defeated)
            {
                ClearDeathModel();
            }

            gameObject.SetActive(visible);

            if (!visible)
            {
                wasDefeated = defeated;
                return;
            }

            if (wasDefeated)
            {
                modelAnimation?.Revive();
            }
            else if (!wasVisible)
            {
                modelAnimation?.Idle();
            }

            wasDefeated = defeated;
            Cell = cell;
            transform.position = position;
            label.text = text;
            label.color = ghost ? new Color(0.55f, 0.62f, 0.67f) : Color.white;

            label.gameObject.SetActive(showLabel && !string.IsNullOrEmpty(text));
            if (contactShadow != null)
            {
                contactShadow.gameObject.SetActive(!ghost);
            }

            if (modelRoot != null)
            {
                modelRoot.transform.localScale = modelScale * modelSize;
            }

            if (block == null)
            {
                block = new MaterialPropertyBlock();
            }

            foreach (Renderer renderer in modelParts)
            {
                Color original = renderer.sharedMaterial.HasProperty("_BaseColor")
                    ? renderer.sharedMaterial.GetColor("_BaseColor")
                    : Color.white;

                block.SetColor("_BaseColor", ghost ? new Color(0.12f, 0.16f, 0.19f) : original);
                block.SetFloat("_Readability", ghost ? 0 : 1);
                block.SetFloat("_Observation", ghost ? 0.5f : 1);
                block.SetFloat("_MemorySilhouette", ghost && entityId < GameDefinitions.FirstBaseId ? 1 : 0);
                block.SetFloat("_Cloak", !ghost && stealth ? 1 : 0);
                renderer.SetPropertyBlock(block);
                renderer.shadowCastingMode = ghost || stealth
                    ? UnityEngine.Rendering.ShadowCastingMode.Off : UnityEngine.Rendering.ShadowCastingMode.On;
            }

            foreach (Renderer renderer in teamParts)
            {
                block.SetColor("_BaseColor", ghost ? new Color(0.2f, 0.25f, 0.29f) : team);
                renderer.SetPropertyBlock(block);
            }

            selection.gameObject.SetActive(selected || this.acting);
            selection.transform.localScale = selectionScale * (this.acting ? 1.12f : 1);
            LocalFieldIndicatorStyle.Apply(selection, block,
                this.acting ? LocalFieldIndicatorStyle.Reserved : ghost ? LocalUiPalette.Muted : team,
                FieldIndicatorKind.Selected);
            SetVisibility(1);
        }

        public void RenderHealth(int health, int maximum, Color color, int lostHealth = 0)
        {
            healthBar.Render(health, maximum, color, lostHealth);
        }

        public void RenderMemory(int turnsAgo, int stackIndex)
        {
            healthBar.RenderMemory(turnsAgo, stackIndex);
        }

        public void MoveTo(Vector3 target, float seconds)
        {
            MoveTo(target, new BattleMovementSegment(Time.unscaledTime, seconds, true, false, default), Vector3.zero);
        }

        public void MoveTo(Vector3 target, BattleMovementSegment segment, Vector3 nextDirection)
        {
            if (movement != null)
            {
                StopCoroutine(movement);
            }

            modelAnimation?.Move(target - transform.position, segment.Seconds);
            movement = StartCoroutine(Move(target, segment, nextDirection));
        }

        public void MoveAcrossVisibilityBoundary(Vector3 boundary, Vector3 observed, bool entering, float seconds)
        {
            MoveAcrossVisibilityBoundary(boundary, observed, entering,
                new BattleMovementSegment(Time.unscaledTime, seconds, true, false, default), Vector3.zero);
        }

        public void MoveAcrossVisibilityBoundary(
            Vector3 boundary, Vector3 observed, bool entering, BattleMovementSegment segment, Vector3 nextDirection)
        {
            if (movement != null)
            {
                StopCoroutine(movement);
            }

            movement = StartCoroutine(MoveBoundary(boundary, observed, entering, segment, nextDirection));
        }

        private IEnumerator MoveBoundary(Vector3 boundary, Vector3 observed, bool entering, BattleMovementSegment segment, Vector3 nextDirection)
        {
            Vector3 start = entering ? boundary : transform.position;
            Vector3 target = entering ? observed : boundary;
            transform.position = start;
            if (entering)
            {
                SetVisibility(0);
                float hiddenUntil = segment.StartedAt + segment.Seconds * 0.5f;
                while (Time.unscaledTime < hiddenUntil)
                {
                    yield return null;
                }
            }

            float duration = segment.Seconds * 0.5f;
            float started = entering ? segment.StartedAt + duration : segment.StartedAt;
            float endsAt = started + duration;
            modelAnimation?.Move(target - start, segment.Seconds);
            while (Time.unscaledTime < endsAt)
            {
                float progress = Mathf.Clamp01((Time.unscaledTime - started) / Mathf.Max(0.001f, duration));
                transform.position = Vector3.Lerp(start, target, progress);
                modelAnimation?.MovementFacing(target - start, nextDirection, endsAt - Time.unscaledTime);
                SetVisibility(Mathf.Clamp01((entering ? progress : 1 - progress) * 3));
                yield return null;
            }

            transform.position = target;
            SetVisibility(entering ? 1 : 0);
            if (!entering || !segment.ContinuesPath)
            {
                modelAnimation?.Idle();
            }
            movement = null;
            if (!entering)
            {
                gameObject.SetActive(false);
            }
        }

        private void SetVisibility(float opacity)
        {
            foreach (Renderer renderer in modelParts)
            {
                renderer.GetPropertyBlock(block);
                block.SetFloat("_Visibility", opacity);
                renderer.SetPropertyBlock(block);
            }

            label.alpha = opacity;
            healthBar.SetOpacity(opacity);
            selection.enabled = opacity > 0.5f;
            if (contactShadow != null)
            {
                contactShadow.enabled = opacity > 0.5f;
            }
        }

        public void PlayAttack(Vector3 target, float seconds)
        {
            modelAnimation?.Attack(target - transform.position, seconds);
        }

        public void FlashHit()
        {
            hitUntil = Time.unscaledTime + 0.35f;
            hitFlash = true;
        }

        public void TeleportTo(Vector3 target, float seconds)
        {
            if (movement != null)
            {
                StopCoroutine(movement);
            }

            modelAnimation?.Idle();
            movement = StartCoroutine(Teleport(target, seconds));
        }

        private IEnumerator Teleport(Vector3 target, float seconds)
        {
            modelRoot.SetActive(false);
            label.gameObject.SetActive(false);
            healthBar.gameObject.SetActive(false);
            float started = Time.unscaledTime;
            while (Time.unscaledTime - started < seconds)
            {
                float elapsed = Time.unscaledTime - started;
                if (elapsed >= seconds * 0.5f)
                {
                    transform.position = target;
                }

                yield return null;
            }

            transform.position = target;
            modelRoot.SetActive(true);
            label.gameObject.SetActive(!string.IsNullOrEmpty(label.text));
            healthBar.gameObject.SetActive(true);
            movement = null;
        }

        private IEnumerator Move(Vector3 target, BattleMovementSegment segment, Vector3 nextDirection)
        {
            Vector3 start = transform.position;

            while (Time.unscaledTime < segment.EndsAt)
            {
                float progress = Mathf.Clamp01((Time.unscaledTime - segment.StartedAt) / Mathf.Max(0.001f, segment.Seconds));
                transform.position = Vector3.Lerp(start, target, MovementProgress(progress, segment));
                modelAnimation?.MovementFacing(target - start, nextDirection, segment.EndsAt - Time.unscaledTime);
                yield return null;
            }

            transform.position = target;
            movement = null;
            if (!segment.ContinuesPath)
            {
                modelAnimation?.Idle();
            }
        }

        private static float MovementProgress(float progress, BattleMovementSegment segment)
        {
            float window = Mathf.Min(0.25f, 0.08f / Mathf.Max(0.001f, segment.Seconds));
            if (segment.StartsPath && progress < window)
            {
                float local = progress / window;
                return window * local * local * (2 - local);
            }

            if (!segment.ContinuesPath && progress > 1 - window)
            {
                float local = (1 - progress) / window;
                return 1 - window * local * local * (2 - local);
            }

            return progress;
        }

        private void ClearDeathModel()
        {
            if (deathModel != null)
            {
                Destroy(deathModel);
                deathModel = null;
            }
        }

        private void OnDestroy()
        {
            ClearDeathModel();
        }

        private void LateUpdate()
        {
            if (hitFlash)
            {
                float strength = Mathf.Clamp01((hitUntil - Time.unscaledTime) / 0.35f);
                foreach (Renderer renderer in modelParts)
                {
                    renderer.GetPropertyBlock(block);
                    block.SetFloat("_HitFlash", strength);
                    renderer.SetPropertyBlock(block);
                }

                hitFlash = strength > 0;
            }

            if (viewCamera != null)
            {
                label.transform.rotation = viewCamera.transform.rotation;
                if (entityId >= GameDefinitions.FirstBaseId)
                {
                    Vector3 anchor = viewCamera.WorldToScreenPoint(transform.position);
                    anchor.y -= 27;
                    anchor.z = Mathf.Max(viewCamera.nearClipPlane + 0.1f, anchor.z - 4);
                    label.transform.position = viewCamera.ScreenToWorldPoint(anchor);
                    float height = viewCamera.orthographic ? viewCamera.orthographicSize * 2 :
                        2 * Mathf.Max(0.1f, anchor.z) * Mathf.Tan(viewCamera.fieldOfView * Mathf.Deg2Rad * 0.5f);
                    float scale = Mathf.Clamp(height / Mathf.Max(1, viewCamera.pixelHeight) * 100 / 2.8f, 0.6f, 1.2f);
                    label.transform.localScale = Vector3.one * scale;
                }
            }

            if (acting)
            {
                float pulse = Mathf.Sin(Time.unscaledTime * 8);
                selection.transform.localScale = selectionScale * (1.12f + pulse * 0.035f);
                LocalFieldIndicatorStyle.Apply(selection, block,
                    Color.Lerp(LocalFieldIndicatorStyle.Reserved, Color.white, 0.12f + pulse * 0.08f),
                    FieldIndicatorKind.Selected);
            }
        }
    }
}
