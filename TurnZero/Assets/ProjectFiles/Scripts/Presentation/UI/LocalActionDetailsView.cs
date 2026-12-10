using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace TurnZero
{
    public sealed class LocalActionDetailsView : MonoBehaviour
    {
        [SerializeField]
        private TMP_Text title;
        [SerializeField]
        private TMP_Text[] values;
        [SerializeField]
        private Image icon;
        [SerializeField]
        private LocalHudIcons icons;
        [SerializeField]
        private LocalActionTextTooltip description;
        [SerializeField]
        private TMP_Text availability;
        private BattleSession session;

        public void Bind(BattleSession value)
        {
            session = value;
        }

        public void Render(BattleView view)
        {
            BattleUnit unit = session.Selected;
            for (int i = 0; i < values.Length; i++)
            {
                values[i].text = "-";
            }
            availability.text = "";

            if (unit == null || unit.Owner != view.Player)
            {
                title.text = "OBSERVATION";
                icon.sprite = icons.Get(HudIcon.Health);
                description.SetText("Opponent commands are private. Health and status update only when observed; unseen values are last known.");
                return;
            }

            BattleAction action = session.Action;
            icon.sprite = icons.ForAction(action);
            if (!unit.Alive && action != BattleAction.Wait)
            {
                title.text = "REVIVE";
                icon.sprite = icons.ForAction(BattleAction.Revive);
                values[0].text = BattleCommands.Cost(session.Rules, unit, BattleAction.Revive, view.Turn).ToString();
                values[1].text = GameDefinitions.RevivePhase.ToString();
                description.SetText(LocalActionDescription.Body(session.Rules, unit, BattleAction.Revive));
                availability.text = unit.DiedTurn >= view.Turn ? "Revival available next turn" : Availability(view, unit, BattleAction.Revive);
                return;
            }

            if (action == BattleAction.Equipment && unit.Equipment < 0)
            {
                title.text = "CRAFT EQUIPMENT";
                icon.sprite = icons.Get(HudIcon.Craft);
                values[0].text = "0";
                description.SetText(LocalActionDescription.Body(session.Rules, unit, action));
                availability.text = view.Materials < 1 ? "Requires a crafting material" : "";
                return;
            }

            ActionSpec spec = BattleCommands.Spec(session.Rules, unit, action);
            if (spec == null || action == BattleAction.Wait)
            {
                title.text = "WAIT";
                values[0].text = "0";
                description.SetText(LocalActionDescription.Body(session.Rules, unit, BattleAction.Wait));
                return;
            }

            title.text = spec.Name.ToUpperInvariant();
            values[0].text = spec.Cost.ToString();
            values[1].text = spec.Priority.ToString();
            values[2].text = spec.Cooldown.ToString();
            description.SetText(LocalActionDescription.Body(session.Rules, unit, action));
            availability.text = Availability(view, unit, action);
        }

        private string Availability(BattleView view, BattleUnit unit, BattleAction action)
        {
            if ((int)action < GameDefinitions.CooldownActionCount && unit.ReadyOn[(int)action] > view.Turn)
            {
                return $"On cooldown · Ready on turn {unit.ReadyOn[(int)action]}";
            }

            bool movement = action == BattleAction.Move ||
                action == BattleAction.Skill && session.Rules.Characters[unit.Slot].SkillEffect == SkillEffect.StealthMove ||
                action == BattleAction.Equipment && unit.Equipment >= 0 && session.Rules.Equipment[unit.Equipment].Effect == EquipmentEffect.Swap;
            if (unit.Rooted(view.Turn) && movement)
            {
                return "ROOT prevents this action";
            }

            return session.CanAffordAction(action) ? "" : "Not enough available AP";
        }
    }
}
