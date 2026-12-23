using System.Collections;
using NUnit.Framework;
using UnityEngine.Localization;
using UnityEngine.Localization.Settings;
using UnityEngine.TestTools;

namespace TurnZero.Tests
{
    public sealed class LocalActionDescriptionTests
    {
        private Locale previousLocale;

        [UnitySetUp]
        public IEnumerator InitializeEnglish()
        {
            yield return LocalizationSettings.InitializationOperation;
            previousLocale = LocalizationSettings.SelectedLocale;
            if (previousLocale == null)
            {
                previousLocale = UnityEditor.Localization.LocalizationEditorSettings.GetLocale("ko");
            }
            LocalizationSettings.SelectedLocale = LocalizationSettings.AvailableLocales.GetLocale("en");
            yield return GameText.Load(LocalizationSettings.SelectedLocale);
        }

        [UnityTearDown]
        public IEnumerator RestoreLocale()
        {
            LocalizationSettings.SelectedLocale = previousLocale;
            yield return GameText.Load(previousLocale);
        }

        [Test]
        public void AttackUsesLiveValuesAndDistinguishesSingleTileFromRadius()
        {
            GameRules rules = LocalBattleTests.Rules();
            BattleUnit unit = new BattleUnit { Slot = 4 };
            rules.Characters[4].Attack.Range = 17;
            rules.Characters[4].Attack.Damage = 11;
            rules.Characters[4].Attack.Area = 0;

            string text = LocalActionDescription.Body(rules, unit, BattleAction.Attack);
            StringAssert.Contains("17 tiles", text);
            StringAssert.Contains("11 damage", text);
            StringAssert.Contains("one tile", text);
            StringAssert.DoesNotContain("radius 0", text);
            StringAssert.Contains("<color=#66E0E8>", text);
            StringAssert.Contains("<color=#E8B863>", text);
            StringAssert.Contains("<color=#ED6161>", text);

            rules.Characters[4].Attack.Area = 2;
            StringAssert.Contains("radius 2", LocalActionDescription.Body(rules, unit, BattleAction.Attack));
        }

        [Test]
        public void MovementAndStatusSkillsExplainTheirTimingWithoutDamagePlaceholders()
        {
            GameRules rules = LocalBattleTests.Rules();
            BattleUnit unit = new BattleUnit { Slot = 1 };
            string move = LocalActionDescription.Body(rules, unit, BattleAction.Move);
            StringAssert.Contains("6 tiles", move);
            StringAssert.DoesNotContain("damage", move);
            string stealth = LocalActionDescription.Body(rules, unit, BattleAction.Skill);
            StringAssert.Contains("before moving", stealth);
            StringAssert.Contains(GameDefinitions.Stealth.Duration + " turns", stealth);
            StringAssert.Contains("including this turn", stealth);
            StringAssert.Contains("<color=#AD8FE6>", stealth);
            StringAssert.Contains("<color=#8FB6FF>", stealth);

            unit.Slot = 3;
            string root = LocalActionDescription.Body(rules, unit, BattleAction.Skill);
            StringAssert.Contains("Damaged characters", root);
            StringAssert.Contains("next turn", root);
            StringAssert.Contains(GameDefinitions.Root.Duration + " turn", root);
        }

        [Test]
        public void BurningFieldUsesConfiguredDurationAndPhaseAndHasNoEntryDamage()
        {
            GameRules rules = LocalBattleTests.Rules();
            rules.Characters[2].SkillDuration = 5;
            rules.Characters[2].Skill.Priority = 4;
            string text = LocalActionDescription.Body(rules, new BattleUnit { Slot = 2 }, BattleAction.Skill);
            StringAssert.Contains("5 turns", text);
            StringAssert.Contains("including this turn", text);
            StringAssert.Contains("now and each", text);
            StringAssert.Contains("tint=1> 4", text);
            StringAssert.Contains("no entry damage", text);
        }

        [Test]
        public void EquipmentUsesEntranceExitBuildHealthVisionAndGlobalSemantics()
        {
            GameRules rules = LocalBattleTests.Rules();
            BattleUnit unit = new BattleUnit { Equipment = 0 };
            rules.Equipment[0].ExitRange = 13;
            rules.Equipment[0].Duration = 4;
            rules.Equipment[0].Health = 7;
            string portal = LocalActionDescription.Body(rules, unit, BattleAction.Equipment);
            StringAssert.Contains("13 tiles", portal);
            StringAssert.Contains("4 turns", portal);
            StringAssert.Contains("7 HP", portal);
            StringAssert.Contains("including this turn", portal);
            StringAssert.Contains("Explored tiles required", portal);
            StringAssert.Contains("1 tile</color>", portal);

            unit.Equipment = 1;
            string swap = LocalActionDescription.Body(rules, unit, BattleAction.Equipment);
            StringAssert.Contains("any living ally", swap);
            StringAssert.Contains("anywhere", swap);
            StringAssert.DoesNotContain("100", swap);

            unit.Equipment = 2;
            rules.Equipment[2].Action.Area = 6;
            string beacon = LocalActionDescription.Body(rules, unit, BattleAction.Equipment);
            StringAssert.Contains("radius 6", beacon);
            StringAssert.Contains("detects", beacon);
            StringAssert.Contains("ends", beacon);
            StringAssert.Contains("until destroyed", beacon);
        }

        [Test]
        public void ReviveCraftAndWaitDescribeTheirDifferentCostsAndConditions()
        {
            GameRules rules = LocalBattleTests.Rules();
            rules.Characters[0].Health = 19;
            rules.BaseVision = 6;
            BattleUnit unit = new BattleUnit();
            string revive = LocalActionDescription.Body(rules, unit, BattleAction.Revive);
            StringAssert.Contains("19 HP", revive);
            StringAssert.Contains("6 tiles", revive);
            StringAssert.Contains("living ally", revive);
            StringAssert.Contains("Uses this turn's action", revive);
            StringAssert.Contains("No AP or turn action", LocalActionDescription.Body(rules, unit, BattleAction.Equipment));
            StringAssert.Contains("releases its reserved AP", LocalActionDescription.Body(rules, unit, BattleAction.Wait));
            StringAssert.Contains("T+1", LocalActionDescription.Tooltip("cooldown"));
            StringAssert.Contains("do not track", LocalActionDescription.Tooltip("range"));
        }
    }
}
