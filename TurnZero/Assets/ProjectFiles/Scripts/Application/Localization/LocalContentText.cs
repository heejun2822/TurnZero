namespace TurnZero
{
    public static class LocalContentText
    {
        public static string Field(FieldDefinition field)
        {
            return string.IsNullOrEmpty(field.LocalizationKey) ? field.DisplayName : GameText.Get(field.LocalizationKey);
        }

        public static string Character(CharacterSpec character)
        {
            return GameText.Get("content.character." + character.Id);
        }

        public static string Equipment(EquipmentSpec equipment)
        {
            return GameText.Get("content.equipment." + equipment.Id);
        }

        public static LocalMessage ActionMessage(GameRules rules, BattleUnit unit, BattleAction action)
        {
            string key = action == BattleAction.Skill
                ? "content.skill." + rules.Characters[unit.Slot].Id
                : action == BattleAction.Equipment && unit.Equipment >= 0
                ? "content.equipment_action." + rules.Equipment[unit.Equipment].Id
                : "ui.action." + action.ToString().ToLowerInvariant();
            return new LocalMessage(key);
        }

        public static string Action(GameRules rules, BattleUnit unit, BattleAction action)
        {
            return ActionMessage(rules, unit, action).ToString();
        }

        public static LocalMessage Cue(GameRules rules, BattleCue cue)
        {
            if (cue.Persistent)
            {
                return new LocalMessage("content.burning_ground");
            }

            if (cue.Kind == CueKind.Reward)
            {
                return new LocalMessage("message.reward", cue.APDelta);
            }

            if (cue.ActorId <= 0 && (cue.Kind == CueKind.Attack || cue.Kind == CueKind.Skill))
            {
                return new LocalMessage("ui.unseen_attack");
            }

            BattleAction action = cue.Kind == CueKind.Revive ? BattleAction.Revive
                : cue.Kind == CueKind.Attack ? BattleAction.Attack
                : cue.Kind == CueKind.Skill ? BattleAction.Skill
                : cue.Kind == CueKind.Move ? BattleAction.Move : BattleAction.Equipment;
            if (action == BattleAction.Skill)
            {
                int slot = (cue.ActorId - 1) % GameDefinitions.CharactersPerTeam;
                return new LocalMessage("content.skill." + rules.Characters[slot].Id);
            }

            return new LocalMessage("ui.action." + action.ToString().ToLowerInvariant());
        }
    }
}
