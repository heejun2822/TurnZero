using UnityEngine;
using UnityEngine.UI;
using TMPro;

namespace TurnZero
{
    public sealed class LocalActorHealthView : MonoBehaviour
    {
        [SerializeField]
        private LocalHealthBarView healthBar;
        [SerializeField]
        private Image slotFrame;
        [SerializeField]
        private TMP_Text slotLabel;
        [SerializeField]
        private GameObject memoryState;
        [SerializeField]
        private TMP_Text memoryAge;

        private Camera viewCamera;
        private CanvasGroup opacity;
        private Vector3 anchorPosition;
        private bool hasAnchor;
        private int memoryStackIndex;
        private readonly Vector3[] corners = new Vector3[4];
        private TMP_Text statusLabel;
        private Vector3 statusAnchor;

        internal bool IsDisplayed => isActiveAndEnabled && (opacity == null || opacity.alpha > 0.01f);

        public void Bind(Camera camera, int number, TMP_Text status = null)
        {
            viewCamera = camera;
            statusLabel = status;
            if (!hasAnchor)
            {
                anchorPosition = transform.localPosition;
                statusAnchor = statusLabel != null ? statusLabel.transform.localPosition : Vector3.zero;
                hasAnchor = true;
            }

            opacity = GetComponent<CanvasGroup>();
            if (opacity == null)
            {
                opacity = gameObject.AddComponent<CanvasGroup>();
            }
            slotFrame.gameObject.SetActive(number > 0);
            slotLabel.text = number > 0 ? number.ToString() : "";
        }

        public void Render(int health, int maximum, Color color, int lostHealth = 0)
        {
            gameObject.SetActive(maximum > 0);
            memoryState.SetActive(false);
            memoryStackIndex = 0;
            SetOpacity(1);
            healthBar.Render(health, maximum, color, lostHealth);
            slotFrame.color = Color.Lerp(color, new Color(0.2f, 0.24f, 0.28f), 0.25f);
            AlignStatusLabel();
        }

        public void RenderMemory(int turnsAgo, int stackIndex)
        {
            gameObject.SetActive(true);
            SetOpacity(1);
            healthBar.Render(0, 0, LocalUiPalette.Muted);
            slotFrame.color = LocalUiPalette.Primary;
            memoryState.SetActive(true);
            memoryAge.text = GameText.Get("ui.last_seen", Mathf.Max(0, turnsAgo));
            memoryStackIndex = stackIndex;
        }

        private void LateUpdate()
        {
            if (viewCamera != null)
            {
                transform.rotation = viewCamera.transform.rotation;
                float depth = Vector3.Dot(transform.position - viewCamera.transform.position, viewCamera.transform.forward);
                float height = viewCamera.orthographic ? viewCamera.orthographicSize * 2 :
                    2 * Mathf.Max(0.1f, depth) * Mathf.Tan(viewCamera.fieldOfView * Mathf.Deg2Rad * 0.5f);
                float scale = height / Mathf.Max(1, viewCamera.pixelHeight) * 104 / 264;
                transform.localScale = Vector3.one * scale;
                transform.localPosition = anchorPosition + transform.parent.InverseTransformVector(
                    viewCamera.transform.up * (memoryStackIndex * 46 * scale));
                AlignStatusLabel();
            }
        }

        private void AlignStatusLabel()
        {
            if (viewCamera == null || statusLabel == null || !statusLabel.gameObject.activeInHierarchy)
            {
                return;
            }

            statusLabel.transform.localPosition = statusAnchor;
            statusLabel.transform.rotation = viewCamera.transform.rotation;
            statusLabel.ForceMeshUpdate();
            float bottom = viewCamera.WorldToScreenPoint(statusLabel.transform.TransformPoint(statusLabel.textBounds.min)).y;
            float offset = Mathf.Max(0, ScreenBounds(viewCamera).yMax + 4 - bottom);
            ShiftLabel(viewCamera, offset);
        }

        internal Rect LayoutBounds(Camera camera)
        {
            Rect bounds = ScreenBounds(camera);
            if (statusLabel != null && statusLabel.gameObject.activeInHierarchy)
            {
                Vector3 minimum = camera.WorldToScreenPoint(statusLabel.transform.TransformPoint(statusLabel.textBounds.min));
                Vector3 maximum = camera.WorldToScreenPoint(statusLabel.transform.TransformPoint(statusLabel.textBounds.max));
                bounds = Rect.MinMaxRect(Mathf.Min(bounds.xMin, minimum.x), Mathf.Min(bounds.yMin, minimum.y),
                    Mathf.Max(bounds.xMax, maximum.x), Mathf.Max(bounds.yMax, maximum.y));
            }

            return bounds;
        }

        internal Rect ScreenBounds(Camera camera)
        {
            Vector2 minimum = new Vector2(float.PositiveInfinity, float.PositiveInfinity);
            Vector2 maximum = new Vector2(float.NegativeInfinity, float.NegativeInfinity);
            Include((RectTransform)transform, camera, ref minimum, ref maximum);
            if (slotFrame.gameObject.activeInHierarchy)
            {
                Include(slotFrame.rectTransform, camera, ref minimum, ref maximum);
            }

            if (memoryState.activeInHierarchy)
            {
                Include((RectTransform)memoryState.transform, camera, ref minimum, ref maximum);
            }

            return Rect.MinMaxRect(minimum.x, minimum.y, maximum.x, maximum.y);
        }

        internal void ShiftScreen(Camera camera, float verticalPixels)
        {
            Vector3 screen = camera.WorldToScreenPoint(transform.position);
            screen.y += verticalPixels;
            transform.position = camera.ScreenToWorldPoint(screen);
            ShiftLabel(camera, verticalPixels);
        }

        private void ShiftLabel(Camera camera, float verticalPixels)
        {
            if (statusLabel != null && statusLabel.gameObject.activeInHierarchy)
            {
                Vector3 screen = camera.WorldToScreenPoint(statusLabel.transform.position);
                screen.y += verticalPixels;
                statusLabel.transform.position = camera.ScreenToWorldPoint(screen);
            }
        }

        private void Include(RectTransform rect, Camera camera, ref Vector2 minimum, ref Vector2 maximum)
        {
            rect.GetWorldCorners(corners);
            foreach (Vector3 corner in corners)
            {
                Vector3 point = camera.WorldToScreenPoint(corner);
                minimum = Vector2.Min(minimum, point);
                maximum = Vector2.Max(maximum, point);
            }
        }

        public void SetOpacity(float value)
        {
            if (opacity != null)
            {
                opacity.alpha = value;
            }
        }
    }
}
