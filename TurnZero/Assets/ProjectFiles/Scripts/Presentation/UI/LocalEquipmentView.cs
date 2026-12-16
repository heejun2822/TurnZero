using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace TurnZero
{
    public sealed class LocalEquipmentView : MonoBehaviour
    {
        [SerializeField]
        private Button[] craftButtons;
        [SerializeField]
        private TMP_Text[] craftLabels;
        [SerializeField]
        private TMP_Text craftInfo;
        [SerializeField]
        private LocalEquipmentConfirmationView confirmation;
        [SerializeField]
        private GameObject popup;
        [SerializeField]
        private Button closeButton;
        [SerializeField]
        private RectTransform popupAnchor;

        private BattleSession session;
        private UnityAction[] handlers;
        private int selectedId;
        private readonly Vector3[] anchorCorners = new Vector3[4];

        public void Bind(BattleSession value)
        {
            Unbind();
            session = value;
            session.Events.CraftMenuRequested += Show;
            closeButton.onClick.AddListener(Close);
            handlers = new UnityAction[craftButtons.Length];

            for (int i = 0; i < craftButtons.Length; i++)
            {
                int index = i;

                handlers[i] = () => Craft(index);
                craftButtons[i].onClick.AddListener(handlers[i]);
            }
        }

        public void Render(BattleView view)
        {
            GameRules rules = session.Rules;
            BattleUnit unit = session.Selected;
            bool edit = unit != null && unit.Owner == view.Player && view.Phase == BattlePhase.Planning && !view.Ready && !session.Running;
            if (!edit || session.SelectedId != selectedId)
            {
                Close();
            }

            craftInfo.text = GameText.Get("ui.craft_info", view.Materials);

            for (int i = 0; i < craftButtons.Length; i++)
            {
                craftLabels[i].text = i < rules.Equipment.Length
                    ? LocalContentText.Equipment(rules.Equipment[i]) + "\n<size=75%>" +
                        GameText.Get("content.equipment_desc." + rules.Equipment[i].Id,
                            rules.Equipment[i].Effect == EquipmentEffect.Portal ? rules.Equipment[i].Duration : rules.Equipment[i].Health,
                            rules.Equipment[i].Action.Area) + "</size>"
                    : "--";
                craftButtons[i].interactable = edit &&
                    unit.Alive &&
                    view.Materials > 0 &&
                    i < rules.Equipment.Length &&
                    session.EquipmentDecks[view.Player].Contains(i);
            }
        }

        private void Craft(int index)
        {
            Close();
            if (session.Selected?.Equipment >= 0)
            {
                confirmation.Show(index);
            }
            else
            {
                session.Events.Craft(index, false);
            }
        }

        private void Unbind()
        {
            if (session != null)
            {
                session.Events.CraftMenuRequested -= Show;
                closeButton.onClick.RemoveListener(Close);
            }
            if (handlers == null)
            {
                return;
            }

            for (int i = 0; i < handlers.Length; i++)
            {
                if (craftButtons[i] != null)
                {
                    craftButtons[i].onClick.RemoveListener(handlers[i]);
                }
            }

            handlers = null;
        }

        private void OnDestroy()
        {
            Unbind();
        }

        private void Show()
        {
            BattleUnit unit = session.Selected;
            if (unit == null || unit.Owner != session.Player || !unit.Alive ||
                session.View.Ready || session.Running || session.View.Phase != BattlePhase.Planning)
            {
                return;
            }

            selectedId = session.SelectedId;
            popup.SetActive(true);
            PositionPopup();
        }

        private void LateUpdate()
        {
            if (popup.activeSelf)
            {
                PositionPopup();
            }
        }

        private void PositionPopup()
        {
            RectTransform panel = (RectTransform)popup.transform;
            RectTransform parent = (RectTransform)panel.parent;
            popupAnchor.GetWorldCorners(anchorCorners);
            Vector3 anchor = parent.InverseTransformPoint(anchorCorners[3]);
            float width = Mathf.Min(420, parent.rect.width - 16);
            float height = Mathf.Min(360, parent.rect.height - 16);
            panel.sizeDelta = new Vector2(width, height);
            panel.localPosition = new Vector3(
                Mathf.Clamp(anchor.x, parent.rect.xMin + width + 8, parent.rect.xMax - 8),
                Mathf.Clamp(anchor.y - 8, parent.rect.yMin + height + 8, parent.rect.yMax - 8),
                0);
        }

        private void Close()
        {
            popup.SetActive(false);
        }
    }
}
