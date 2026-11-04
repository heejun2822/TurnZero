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

        private BattleSession session;
        private UnityAction[] handlers;
        private int selectedId;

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

            craftInfo.text = $"CRAFT / {view.Materials} MATERIALS\nOne material, no AP. Replacement destroys the current equipment.";

            for (int i = 0; i < craftButtons.Length; i++)
            {
                craftLabels[i].text = i < rules.Equipment.Length
                    ? rules.Equipment[i].Name.ToUpperInvariant() + $"\n<size=75%>{rules.Equipment[i].Action.Description}</size>"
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
        }

        private void Close()
        {
            popup.SetActive(false);
        }
    }
}
