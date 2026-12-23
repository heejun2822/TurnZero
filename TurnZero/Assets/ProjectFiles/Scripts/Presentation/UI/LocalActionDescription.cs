using UnityEngine;

namespace TurnZero
{
    // Builds localized effect text from the same definitions used by combat.
    public static class LocalActionDescription
    {
        private static string RangeColor => ColorUtility.ToHtmlStringRGB(LocalFieldIndicatorStyle.Range);
        private static string AreaColor => ColorUtility.ToHtmlStringRGB(LocalFieldIndicatorStyle.Effect);
        private static string DamageColor => ColorUtility.ToHtmlStringRGB(LocalUiPalette.Enemy);
        private static string TimeColor => ColorUtility.ToHtmlStringRGB(LocalUiPalette.Timing);
        private static string StatusColor => ColorUtility.ToHtmlStringRGB(LocalUiPalette.Status);

        public static string Body(GameRules rules, BattleUnit unit, BattleAction action)
        {
            if (action == BattleAction.Revive)
            {
                return GameText.Get("ui.description.revive",
                    Value(HudIcon.Health, GameText.Get("ui.units.hp", rules.Characters[unit.Slot].Health), "health", "75D9B0"),
                    Value(HudIcon.Range, Quantity(rules.BaseVision, "tiles"), "revive", RangeColor));
            }

            if (action == BattleAction.Wait)
            {
                return GameText.Get("ui.description.wait");
            }

            if (action == BattleAction.Equipment && unit.Equipment < 0)
            {
                return GameText.Get("ui.description.craft",
                    Value(HudIcon.Material, GameText.Get("ui.units.material", 1), "craft", "F0C779"));
            }

            ActionSpec spec = BattleCommands.Spec(rules, unit, action);
            CharacterSpec character = rules.Characters[unit.Slot];
            string range = Value(HudIcon.Range, Quantity(spec.Range, "tiles"), "range", RangeColor);
            string area = Value(HudIcon.Area, spec.Area == 0 ? GameText.Get("ui.units.one_tile") : GameText.Get("ui.units.radius", spec.Area), "area", AreaColor);
            string damage = Value(HudIcon.Damage, GameText.Get("ui.units.damage", spec.Damage), "damage", DamageColor);

            if (action == BattleAction.Move || action == BattleAction.Skill && character.SkillEffect == SkillEffect.StealthMove)
            {
                string movement = GameText.Get("ui.description.move",
                    Value(HudIcon.Move, Quantity(spec.Range, "tiles"), "movement", RangeColor));
                if (action == BattleAction.Skill)
                {
                    return movement + GameText.Get("ui.description.stealth",
                        Keyword(GameText.Get("ui.status.stealth"), "stealth", StatusColor),
                        Keyword(Quantity(GameDefinitions.Stealth.Duration, "turns"), "stealth", TimeColor));
                }

                return movement + GameText.Get("ui.description.move_blocked");
            }

            if (action == BattleAction.Equipment)
            {
                EquipmentSpec equipment = rules.Equipment[unit.Equipment];
                string health = Value(HudIcon.Health, GameText.Get("ui.units.hp", equipment.Health), "structure", "75D9B0");
                switch (equipment.Effect)
                {
                    case EquipmentEffect.Portal:
                        return GameText.Get("ui.description.portal", range,
                            Value(HudIcon.Range, Quantity(equipment.ExitRange, "tiles"), "exit", RangeColor),
                            Keyword(Quantity(equipment.Duration, "turns"), "portal", TimeColor),
                            Value(HudIcon.Phase, spec.Priority.ToString(), "phase", TimeColor), health);
                    case EquipmentEffect.Swap:
                        return GameText.Get("ui.description.swap",
                            Keyword(GameText.Get("ui.units.ally"), "global", RangeColor),
                            Keyword(GameText.Get("ui.status.root"), "root", StatusColor));
                    case EquipmentEffect.Beacon:
                        return GameText.Get("ui.description.beacon", health, range, area,
                            Keyword(GameText.Get("ui.status.stealth"), "stealth", StatusColor),
                            Value(HudIcon.Phase, spec.Priority.ToString(), "phase", TimeColor));
                }
            }

            string target = GameText.Get("ui.description.target", range);
            if (action == BattleAction.Skill && character.SkillEffect == SkillEffect.BurningGround)
            {
                return target + GameText.Get("ui.description.burn", area,
                    Keyword(Quantity(character.SkillDuration, "turns"), "burn", TimeColor), damage,
                    Value(HudIcon.Phase, spec.Priority.ToString(), "burn", TimeColor));
            }

            string hit = GameText.Get(spec.Area == 0 ? "ui.description.hit_one" : "ui.description.hit", damage, area);
            if (action == BattleAction.Skill && character.SkillEffect == SkillEffect.RootDamage)
            {
                string timing = GameDefinitions.Root.Delay == 1 ? GameText.Get("ui.units.next_turn")
                    : GameText.Get("ui.units.after_turns", GameDefinitions.Root.Delay);
                hit += GameText.Get("ui.description.root",
                    Keyword(GameText.Get("ui.status.root"), "root", StatusColor), Keyword(timing, "root", TimeColor),
                    Keyword(Quantity(GameDefinitions.Root.Duration, "turns"), "root", TimeColor));
            }

            return target + hit;
        }

        public static string Tooltip(string keyword)
        {
            return string.IsNullOrEmpty(keyword) ? "" : GameText.Get("ui.tooltip." + keyword);
        }

        private static string Value(HudIcon icon, string text, string keyword, string color)
        {
            return $"<link=\"{keyword}\"><nobr><color=#{color}><sprite index={(int)icon} tint=1> {text}</color></nobr></link>";
        }

        private static string Quantity(int value, string unit)
        {
            return GameText.Get("ui.units." + unit, value);
        }

        private static string Keyword(string text, string keyword, string color)
        {
            return $"<link=\"{keyword}\"><nobr><color=#{color}>{text}</color></nobr></link>";
        }
    }
}
