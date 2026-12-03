using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace TurnZero
{
    public sealed class LocalActionDetailsView : MonoBehaviour
    {
        [SerializeField]
        private TMP_Text actionInfo;
        [SerializeField]
        private TMP_Text title;
        [SerializeField]
        private TMP_Text[] values;
        [SerializeField]
        private Image icon;
        [SerializeField]
        private LocalHudIcons icons;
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

            if (unit == null || unit.Owner != view.Player)
            {
                title.text = "OBSERVATION";
                icon.sprite = icons.Get(HudIcon.Health);
                actionInfo.text = "Opponent commands are private. Health and status update only when observed; unseen values are last known.";
                return;
            }

            BattleAction action = session.Action;
            icon.sprite = icons.ForAction(action);
            if (!unit.Alive && action != BattleAction.Wait)
            {
                title.text = "REVIVE";
                icon.sprite = icons.ForAction(BattleAction.Revive);
                values[0].text = BattleCommands.Cost(session.Rules, unit, BattleAction.Revive, view.Turn).ToString();
                values[1].text = "0";
                actionInfo.text = "Return at full HP on your field inside base vision. Another ally must be alive. This is the character's action for the turn.";
                return;
            }

            if (action == BattleAction.Equipment && unit.Equipment < 0)
            {
                title.text = "CRAFT EQUIPMENT";
                icon.sprite = icons.Get(HudIcon.Craft);
                values[0].text = "0";
                actionInfo.text = "Choose equipment from your deck. Costs one crafting material, no AP and no turn action. Click the material inventory slot to craft or replace equipment.";
                return;
            }

            ActionSpec spec = BattleCommands.Spec(session.Rules, unit, action);
            if (spec == null || action == BattleAction.Wait)
            {
                title.text = "WAIT";
                values[0].text = "0";
                actionInfo.text = "Reserve no action for this character. Replaces the previous command and releases its reserved AP.";
                return;
            }

            bool movement = action == BattleAction.Move ||
                action == BattleAction.Skill && session.Rules.Characters[unit.Slot].SkillEffect == SkillEffect.StealthMove;
            bool global = action == BattleAction.Equipment && unit.Equipment >= 0 &&
                session.Rules.Equipment[unit.Equipment].Effect == EquipmentEffect.Swap;
            title.text = spec.Name.ToUpperInvariant();
            values[0].text = spec.Cost.ToString();
            values[1].text = spec.Priority.ToString();
            values[2].text = spec.Cooldown.ToString();
            values[3].text = spec.Damage > 0 ? spec.Damage.ToString() : "-";
            values[4].text = global ? "∞" : spec.Range.ToString();
            values[5].text = !movement && spec.Damage > 0 ? spec.Area.ToString() : "-";
            actionInfo.text = spec.Description;
            if ((int)action < GameDefinitions.CooldownActionCount && unit.ReadyOn[(int)action] > view.Turn)
            {
                actionInfo.text += $"\nAvailable on turn {unit.ReadyOn[(int)action]}.";
            }
        }
    }
}
