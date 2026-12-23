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
            healthBar.Render(health, maximum, color, lostHealth);
            slotFrame.color = Color.Lerp(color, new Color(0.2f, 0.24f, 0.28f), 0.25f);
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
