using UnityEngine;
using UnityEngine.EventSystems;

namespace TurnZero
{
    public sealed class LocalStatTooltip : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerClickHandler
    {
        [SerializeField]
        private GameObject tooltip;

        public void OnPointerEnter(PointerEventData eventData)
        {
            if (eventData.pointerId < 0)
            {
                tooltip.SetActive(true);
                transform.SetAsLastSibling();
            }
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            if (eventData.pointerId < 0)
            {
                tooltip.SetActive(false);
            }
        }

        public void OnPointerClick(PointerEventData eventData)
        {
            if (eventData.pointerId >= 0)
            {
                tooltip.SetActive(!tooltip.activeSelf);
                transform.SetAsLastSibling();
            }
        }

        private void OnDisable()
        {
            if (tooltip != null)
            {
                tooltip.SetActive(false);
            }
        }
    }
}
