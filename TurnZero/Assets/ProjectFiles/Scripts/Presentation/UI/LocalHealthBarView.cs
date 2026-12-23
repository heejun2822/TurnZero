using UnityEngine;
using UnityEngine.UI;

namespace TurnZero
{
    public sealed class LocalHealthBarView : MonoBehaviour
    {
        [SerializeField]
        private Image fill;
        [SerializeField]
        private Image damageFill;
        [SerializeField]
        private LocalHealthBarTicks ticks;

        public void Render(int health, int maximum, Color color, int lostHealth = 0)
        {
            float current = maximum > 0 ? Mathf.Clamp01((float)health / maximum) : 0;
            float previous = maximum > 0 ? Mathf.Min(1, current + (float)Mathf.Max(0, lostHealth) / maximum) : 0;
            SetRange(fill, 0, current);
            SetRange(damageFill, current, previous);
            fill.color = color;
            fill.enabled = current > 0;
            damageFill.color = LocalUiPalette.Reserved;
            damageFill.enabled = previous > current;
            ticks.Render(maximum);
        }

        private static void SetRange(Image image, float start, float end)
        {
            image.rectTransform.anchorMin = new Vector2(start, 0);
            image.rectTransform.anchorMax = new Vector2(end, 1);
        }
    }
}
