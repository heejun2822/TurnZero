using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace TurnZero
{
    public sealed class LocalActionTextTooltip : MonoBehaviour, IPointerMoveHandler, IPointerExitHandler, IPointerClickHandler, IDeselectHandler
    {
        [SerializeField]
        private TMP_Text text;
        [SerializeField]
        private GameObject tooltip;
        [SerializeField]
        private TMP_Text tooltipText;
        [SerializeField]
        private ScrollRect scroll;
        private string activeLink;

        public void SetText(string value)
        {
            if (text.text == value)
            {
                return;
            }

            Hide();
            text.text = value;
            LayoutRebuilder.ForceRebuildLayoutImmediate(text.rectTransform);
            scroll.verticalNormalizedPosition = 1;
        }

        public void OnPointerMove(PointerEventData eventData)
        {
            if (eventData.pointerId < 0)
            {
                Show(LinkAt(eventData));
            }
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            if (eventData.pointerId < 0)
            {
                Hide();
            }
        }

        public void OnPointerClick(PointerEventData eventData)
        {
            if (eventData.pointerId >= 0)
            {
                string link = LinkAt(eventData);
                Show(link == activeLink ? null : link);
                if (tooltip.activeSelf)
                {
                    EventSystem.current.SetSelectedGameObject(gameObject);
                }
            }
        }

        public void OnDeselect(BaseEventData eventData)
        {
            Hide();
        }

        private string LinkAt(PointerEventData eventData)
        {
            int index = TMP_TextUtilities.FindIntersectingLink(text, eventData.position, eventData.enterEventCamera);
            return index < 0 ? null : text.textInfo.linkInfo[index].GetLinkID();
        }

        private void Show(string link)
        {
            activeLink = link;
            tooltipText.text = LocalActionDescription.Tooltip(link);
            tooltip.SetActive(!string.IsNullOrEmpty(tooltipText.text));
            if (tooltip.activeSelf)
            {
                tooltip.transform.SetAsLastSibling();
            }
        }

        private void Hide()
        {
            activeLink = null;
            tooltip?.SetActive(false);
        }

        private void OnDisable()
        {
            Hide();
        }
    }
}
