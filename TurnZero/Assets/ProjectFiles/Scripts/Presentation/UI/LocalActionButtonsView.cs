using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace TurnZero
{
    public sealed class LocalActionButtonsView : MonoBehaviour
    {
        [SerializeField]
        private Button[] actionButtons;
        [SerializeField]
        private TMP_Text[] actionLabels;
        [SerializeField]
        private Image[] actionIcons;
        [SerializeField]
        private Image[] borders;
        [SerializeField]
        private TMP_Text[] costs;
        [SerializeField]
        private LocalHudIcons icons;
        [SerializeField]
        private Image craftMaterial;

        private BattleSession session;
        private UnityAction[] handlers;
        private bool layoutStored;
        private Vector2 moveAnchorMin;
        private Vector2 moveAnchorMax;

        public void Bind(BattleSession value)
        {
            Unbind();
            session = value;

            if (!layoutStored)
            {
                RectTransform move = (RectTransform)actionButtons[0].transform;
                moveAnchorMin = move.anchorMin;
                moveAnchorMax = move.anchorMax;
                layoutStored = true;
            }

            handlers = new UnityAction[actionButtons.Length];

            for (int i = 0; i < actionButtons.Length; i++)
            {
                int index = i;

                handlers[i] = () => session.Events.SetAction((BattleAction)index);
                actionButtons[i].onClick.AddListener(handlers[i]);
            }
        }

        public void Render(BattleView view)
        {
            GameRules rules = session.Rules;
            BattleUnit unit = session.Selected;

            bool own = unit != null && unit.Owner == view.Player;
            bool dead = unit != null && unit.Placed && !unit.Alive;
            RectTransform move = (RectTransform)actionButtons[0].transform;
            RectTransform wait = (RectTransform)actionButtons[(int)BattleAction.Wait].transform;
            move.anchorMin = dead ? new Vector2(0.005f, 0.02f) : moveAnchorMin;
            move.anchorMax = dead ? new Vector2(wait.anchorMin.x - 0.01f, 0.98f) : moveAnchorMax;
            bool edit = own && view.Phase == BattlePhase.Planning && !view.Ready && !session.Running;
            BattleAction reserved = unit == null ? BattleAction.Wait : view.FindOrder(unit.Id)?.Action ?? BattleAction.Wait;

            for (int i = 0; i < actionButtons.Length; i++)
            {
                actionButtons[i].gameObject.SetActive(!dead || i == 0 || i == (int)BattleAction.Wait);
                ActionSpec spec = unit == null || i == 4 ? null : BattleCommands.Spec(rules, unit, (BattleAction)i);
                bool revive = dead && i == 0;
                bool craft = own && unit.Alive && i == 3 && unit.Equipment < 0;
                bool affordable = own && session.CanAffordAction(revive ? BattleAction.Revive : (BattleAction)i);
                bool rooted = unit != null && !dead &&
                    unit.Rooted(view.Turn) &&
                    (i == 0 ||
                    i == 2 &&
                    rules.Characters[unit.Slot].SkillEffect == SkillEffect.StealthMove ||
                    i == 3 &&
                    unit.Equipment >= 0 &&
                    rules.Equipment[unit.Equipment].Effect == EquipmentEffect.Swap);

                actionLabels[i].text = GameText.Get(revive ? "ui.action.revive" : craft ? "ui.action.craft" : "ui.action." + ((BattleAction)i).ToString().ToLowerInvariant());
                costs[i].text = revive
                    ? $"{BattleCommands.Cost(rules, unit, BattleAction.Revive, view.Turn)} AP"
                    : craft ? "1" : i == 4 ? "0 AP" : spec == null ? "-" : $"{spec.Cost} AP";
                if (i == 3)
                {
                    craftMaterial.enabled = craft;
                    costs[i].rectTransform.anchorMin = new Vector2(craft ? 0.43f : 0.03f, 0.035f);
                    costs[i].rectTransform.anchorMax = new Vector2(craft ? 0.85f : 0.97f, 0.25f);
                }
                actionIcons[i].sprite = craft ? icons.Get(HudIcon.Craft) : icons.ForAction(revive ? BattleAction.Revive : (BattleAction)i);
                bool highlighted = own && (int)reserved == (revive ? (int)BattleAction.Revive : i) && !craft;
                bool targeting = edit && session.Armed &&
                    session.Action == (revive ? BattleAction.Revive : (BattleAction)i) && !craft;
                Color targetingColor = LocalUiPalette.Focus;
                borders[i].color = targeting ? targetingColor :
                    highlighted ? LocalUiPalette.Reserved : LocalUiPalette.Frame;
                actionLabels[i].color = targeting ? targetingColor : LocalUiPalette.Text;
                actionIcons[i].color = targeting ? targetingColor :
                    highlighted ? LocalUiPalette.Reserved : LocalUiPalette.Text;
                bool canRevive = revive && own && unit.DiedTurn < view.Turn && view.OwnBase.Health > 0;
                actionButtons[i].interactable = edit && affordable && !rooted &&
                    (i == (int)BattleAction.Wait || canRevive || unit.Alive && (craft || spec != null && unit.ReadyOn[i] <= view.Turn));
                costs[i].color = edit && !affordable && !craft ? new Color(0.95f, 0.32f, 0.33f) : Color.white;

                if (rooted)
                {
                    costs[i].text = GameText.Get("ui.status.root");
                }

                if (unit != null && i < 4 && unit.ReadyOn[i] > view.Turn && !revive)
                {
                    costs[i].text = GameText.Get("ui.turns_short", unit.ReadyOn[i] - view.Turn);
                }


            }

        }

        private void Unbind()
        {
            if (handlers == null)
            {
                return;
            }

            for (int i = 0; i < handlers.Length; i++)
            {
                if (actionButtons[i] != null)
                {
                    actionButtons[i].onClick.RemoveListener(handlers[i]);
                }
            }

            handlers = null;
        }

        private void OnDestroy()
        {
            Unbind();
        }
    }
}
