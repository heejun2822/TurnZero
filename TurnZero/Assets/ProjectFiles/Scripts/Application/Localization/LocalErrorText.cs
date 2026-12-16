using System.Collections.Generic;

namespace TurnZero
{
    public static class LocalErrorText
    {
        private static readonly Dictionary<string, string> Keys = new Dictionary<string, string>
        {
            { "A scene is already loading.", "message.error.loading" },
            { "Planning is closed.", "message.error.closed" },
            { "The submitted turn has ended.", "message.error.turn_ended" },
            { "Revive inside your base vision on your field.", "message.error.revive_tile" },
            { "Choose another living, movable ally.", "message.error.swap" },
            { "This planning phase is closed.", "message.error.planning_closed" },
            { "Select one of your characters.", "message.error.own_character" },
            { "Unknown action.", "message.error.unknown_action" },
            { "Revive next turn while an ally is still alive.", "message.error.revive_next" },
            { "This character is defeated. Select REVIVE.", "message.error.defeated" },
            { "Craft an equipment item first.", "message.error.craft_first" },
            { "Choose a tile on the battlefield.", "message.error.field_tile" },
            { "ROOT prevents movement this turn.", "message.error.root_move" },
            { "Draw a path within movement range.", "message.error.path_range" },
            { "The path must use adjacent tiles and avoid bases and obstacles.", "message.error.path_invalid" },
            { "Target is outside action range.", "message.error.attack_range" },
            { "Choose a valid structure tile within range.", "message.error.structure_tile" },
            { "Choose an explored structure tile.", "message.error.structure_explored" },
            { "Choose a separate exit within portal range.", "message.error.portal_exit" },
            { "Portal entrance and exit must be explored.", "message.error.portal_explored" },
            { "Place on an empty tile in your own field.", "message.error.own_tile" },
            { "Deploy inside your base vision.", "message.error.base_vision" },
            { "Deployment is finished.", "message.error.deployment_finished" },
            { "This team is not placing characters.", "message.error.not_placing" },
            { "The automatic deployment preset is invalid for this field or base vision.", "message.error.auto_deploy" },
            { "Craft for a living ally during planning.", "message.error.craft_living" },
            { "No crafting material or invalid equipment.", "message.error.craft_material" },
            { "Replacing equipment destroys the current item. Confirm replacement.", "message.error.replace_confirm" },
            { "Invalid local match setup.", "message.error.setup_invalid" },
            { "Choose a valid battlefield.", "message.error.field_invalid" },
            { "A scene transition is already in progress.", "message.error.loading" },
            { "Scene is not enabled in Build Settings.", "message.error.scene_missing" },
        };

        public static LocalMessage From(string error)
        {
            if (error == null)
            {
                return null;
            }

            if (Keys.TryGetValue(error, out string key))
            {
                return new LocalMessage(key);
            }

            if (error.StartsWith("Add ") && error.EndsWith(" to the build scene list."))
            {
                return new LocalMessage("message.error.build_scene", error.Substring(4, error.Length - 29));
            }

            if (error.StartsWith("Available on turn ") &&
                int.TryParse(error.Substring(18).TrimEnd('.'), out int turn))
            {
                return new LocalMessage("message.ready_turn", turn);
            }

            if (error.Length > 5 && error[0] == 'P' && char.IsDigit(error[1]) && error.Substring(2, 3) == " / ")
            {
                int player = error[1] - '0';
                switch (error.Substring(5))
                {
                    case "Choose a valid equipment deck.":
                        return new LocalMessage("message.error.deck_invalid", player);
                    case "Unknown equipment.":
                        return new LocalMessage("message.error.equipment_unknown", player);
                    case "Equipment types must be distinct.":
                        return new LocalMessage("message.error.equipment_distinct", player);
                    case "Choose at least one equipment type.":
                        return new LocalMessage("message.error.equipment_empty", player);
                }
            }

            return new LocalMessage("message.literal", error);
        }
    }
}
