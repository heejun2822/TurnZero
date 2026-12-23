using UnityEngine;
using UnityEngine.UI;
using TMPro;

namespace TurnZero
{
    public sealed class LocalActorHealthView : MonoBehaviour
    {
        [SerializeField]
        private Image fill;
        [SerializeField]
        private LocalHealthBarTicks ticks;
        [SerializeField]
        private Image slotFrame;
        [SerializeField]
        private TMP_Text slotLabel;

        private Camera viewCamera;
        private CanvasGroup opacity;

        public void Bind(Camera camera, int number)
        {
            viewCamera = camera;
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
            SetOpacity(1);
            fill.rectTransform.anchorMax = new Vector2(maximum > 0 ? Mathf.Clamp01((float)health / maximum) : 0, 1);
            fill.color = color;
            fill.enabled = health > 0;
            slotFrame.color = Color.Lerp(color, new Color(0.2f, 0.24f, 0.28f), 0.25f);
            ticks.Render(health, maximum, lostHealth);
        }

        private void LateUpdate()
        {
            if (viewCamera != null)
            {
                transform.rotation = viewCamera.transform.rotation;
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
