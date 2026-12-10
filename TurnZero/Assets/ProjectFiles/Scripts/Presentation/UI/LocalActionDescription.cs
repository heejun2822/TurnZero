namespace TurnZero
{
    // Builds player-facing effect text from the same definitions used by combat.
    public static class LocalActionDescription
    {
        public static string Body(GameRules rules, BattleUnit unit, BattleAction action)
        {
            if (action == BattleAction.Revive)
            {
                return $"Return with {Value(HudIcon.Health, rules.Characters[unit.Slot].Health + " HP", "health", "75D9B0")} on a home tile within " +
                    $"{Value(HudIcon.Range, Quantity(rules.BaseVision, "tile"), "revive", "8CDCEB")} of your base.\n" +
                    "Requires a living ally and an intact base. Uses this turn's action.";
            }

            if (action == BattleAction.Wait)
            {
                return "Take no action this turn.\nReplaces the previous command and releases its reserved AP.";
            }

            if (action == BattleAction.Equipment && unit.Equipment < 0)
            {
                return $"Spend {Value(HudIcon.Material, "1 material", "craft", "F0C779")} to equip an item from your deck.\n" +
                    "No AP or turn action. Use the material slot to replace equipment.";
            }

            ActionSpec spec = BattleCommands.Spec(rules, unit, action);
            CharacterSpec character = rules.Characters[unit.Slot];
            string range = Value(HudIcon.Range, Quantity(spec.Range, "tile"), "range", "8CDCEB");
            string area = Value(HudIcon.Area, spec.Area == 0 ? "one tile" : "radius " + spec.Area, "area", "8CDCEB");
            string damage = Value(HudIcon.Damage, spec.Damage + " damage", "damage", "F39C96");

            if (action == BattleAction.Move || action == BattleAction.Skill && character.SkillEffect == SkillEffect.StealthMove)
            {
                string movement = $"Move up to {Value(HudIcon.Move, Quantity(spec.Range, "tile"), "movement", "8CDCEB")} along a clear path.";
                if (action == BattleAction.Skill)
                {
                    return movement + $"\nGain {Keyword("STEALTH", "stealth", "C4B3F0")} before moving for " +
                        $"{Keyword(Quantity(GameDefinitions.Stealth.Duration, "turn"), "stealth", "C4B3F0")}, including this turn.";
                }

                return movement + "\nWalls and low obstacles block movement.";
            }

            if (action == BattleAction.Equipment)
            {
                EquipmentSpec equipment = rules.Equipment[unit.Equipment];
                string health = Value(HudIcon.Health, equipment.Health + " HP", "structure", "75D9B0");
                switch (equipment.Effect)
                {
                    case EquipmentEffect.Portal:
                        return $"Place an entrance within {range}, then an exit within " +
                            $"{Value(HudIcon.Range, Quantity(equipment.ExitRange, "tile"), "exit", "8CDCEB")} of it.\n" +
                            $"Build for {Keyword(Quantity(equipment.Duration, "turn"), "portal", "F0C779")}, including this turn; opens after " +
                            $"{Value(HudIcon.Phase, spec.Priority.ToString(), "phase", "F0C779")}. Each end has {health}.\nExplored tiles required.";
                    case EquipmentEffect.Swap:
                        return $"Choose {Keyword("any living ally", "global", "8CDCEB")}, anywhere.\nSwap your positions. " +
                            $"{Keyword("ROOT", "root", "C4B3F0")} prevents use.";
                    case EquipmentEffect.Beacon:
                        return $"Place a {health} beacon within {range}.\nReveals {area} and detects " +
                            $"{Keyword("STEALTH", "stealth", "C4B3F0")} after " +
                            $"{Value(HudIcon.Phase, spec.Priority.ToString(), "phase", "F0C779")} ends.\nExplored tiles required; lasts until destroyed.";
                }
            }

            string target = $"Target a tile within {range}.\n";
            if (action == BattleAction.Skill && character.SkillEffect == SkillEffect.BurningGround)
            {
                return target + $"Ignite {area} for {Keyword(Quantity(character.SkillDuration, "turn"), "burn", "F0C779")}, including this turn.\n" +
                    $"Deal {damage} now and each {Value(HudIcon.Phase, spec.Priority.ToString(), "burn", "F0C779")}; no entry damage.";
            }

            string hit = $"Deal {damage} to enemies " + (spec.Area == 0 ? $"on {area}." : $"in {area}.");
            if (action == BattleAction.Skill && character.SkillEffect == SkillEffect.RootDamage)
            {
                string timing = GameDefinitions.Root.Delay == 1 ? "next turn" : "after " + Quantity(GameDefinitions.Root.Delay, "turn");
                hit += $"\nDamaged characters gain {Keyword("ROOT", "root", "C4B3F0")} {timing} for " +
                    $"{Keyword(Quantity(GameDefinitions.Root.Duration, "turn"), "root", "C4B3F0")}.";
            }

            return target + hit;
        }

        public static string Tooltip(string keyword)
        {
            switch (keyword)
            {
                case "ap":
                    return "AP is shared by your team. Reserving an action holds AP; it is spent only when the action starts.";
                case "phase":
                    return "Action phase: lower numbers resolve first. New structures become active after their phase ends.";
                case "cooldown":
                    return "Turns from execution until reuse. Cooldown 1: use on turn T, ready on T+1. Reservation does not start cooldown.";
                case "range":
                    return "Target distance in orthogonal tiles. Attacks target a fixed tile, even if unseen; they do not track enemies. Structures require explored tiles.";
                case "area":
                    return "Radius from the target in orthogonal tiles. Radius 0 affects one tile. Walls block damage beyond them; low obstacles do not.";
                case "damage":
                    return "Each enemy character, base or structure in the affected tiles takes this damage. Allies are not damaged.";
                case "movement":
                    return "Maximum path length in orthogonal tiles. Walls and low obstacles block the path; units may share tiles. ROOT prevents movement.";
                case "root":
                    return "ROOT prevents movement, stealth movement and position swaps. Binding Shot applies it next turn to damaged enemy characters.";
                case "stealth":
                    return "STEALTH begins before moving. Enemy beacons can detect it; attacking does not remove it early.";
                case "burn":
                    return "Creation deals damage immediately. Later ticks use the original skill phase. Entering the field does not deal extra damage.";
                case "portal":
                    return "Creation counts as the first build turn. Opens at the end of its action phase on the final build turn. Builder death does not stop construction.";
                case "exit":
                    return "Exit distance is measured from the entrance. Both endpoints must be on explored or currently visible tiles.";
                case "structure":
                    return "Structure HP. A beacon lasts until destroyed. Destroying either portal end removes the pair.";
                case "global":
                    return "No distance limit. Choose another living ally. If the target dies before execution, no AP or cooldown is spent.";
                case "revive":
                    return "Choose a valid home tile inside base vision. Revival is available from the turn after death and restores full HP.";
                case "health":
                    return "Maximum character HP. Revival restores this amount.";
                case "craft":
                    return "Crafting consumes one material, no AP and no turn action. Replacing equipment requires confirmation and resets its cooldown.";
                default:
                    return "";
            }
        }

        private static string Value(HudIcon icon, string text, string keyword, string color)
        {
            return $"<link=\"{keyword}\"><nobr><color=#{color}><sprite index={(int)icon} tint=1> {text}</color></nobr></link>";
        }

        private static string Quantity(int value, string unit)
        {
            return value + " " + unit + (value == 1 ? "" : "s");
        }

        private static string Keyword(string text, string keyword, string color)
        {
            return $"<link=\"{keyword}\"><nobr><color=#{color}>{text}</color></nobr></link>";
        }
    }
}
