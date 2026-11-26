using UnityEngine;
using UnityEngine.UI;

namespace TurnZero
{
    public sealed class LocalActorHealthView : MonoBehaviour
    {
        [SerializeField]
        private Image fill;
        [SerializeField]
        private LocalHealthBarTicks ticks;

        private Camera viewCamera;

        public void Bind(Camera camera)
        {
            viewCamera = camera;
        }

        public void Render(int health, int maximum, Color color)
        {
            gameObject.SetActive(maximum > 0);
            fill.rectTransform.anchorMax = new Vector2(maximum > 0 ? Mathf.Clamp01((float)health / maximum) : 0, 1);
            fill.color = color;
            fill.enabled = health > 0;
            ticks.Render(maximum);
        }

        private void LateUpdate()
        {
            if (viewCamera != null)
            {
                transform.rotation = viewCamera.transform.rotation;
            }
        }
    }
}
