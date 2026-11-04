using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace TurnZero.Tests
{
    public sealed class LocalMatchSetupTests
    {
        [Test]
        public void CopyDetachesFieldAndEveryDeckArray()
        {
            LocalMatchSetup original = new LocalMatchSetup { Mode = LocalBattleMode.HumanVsBot, QuickDeploy = true };
            LocalMatchSetup copy = original.Copy();
            copy.Fields[0] = 2;
            copy.EquipmentDecks[0][0] = -1;
            copy.EquipmentDecks[1][0] = -1;
            Assert.That(original.Fields[0], Is.Zero);
            Assert.That(original.EquipmentDecks[0][0], Is.Zero);
            Assert.That(original.EquipmentDecks[1][0], Is.Zero);
            Assert.That(copy.Mode, Is.EqualTo(LocalBattleMode.HumanVsBot));
            Assert.That(copy.QuickDeploy, Is.True);
        }

        [Test]
        public void ValidationRejectsUnknownFieldsEquipmentDuplicateAndEmptyDecks()
        {
            BattleConfiguration configuration = AssetDatabase.LoadAssetAtPath<BattleConfiguration>(GameDefinitions.BattleConfigurationPath);
            GameRules rules = configuration.CreateRules();
            LocalMatchSetup setup = new LocalMatchSetup();
            Assert.That(setup.Validate(rules, configuration.Fields.Length, out string error), Is.True, error);
            setup.Fields[0] = configuration.Fields.Length;
            Assert.That(setup.Validate(rules, configuration.Fields.Length, out error), Is.False);
            setup.Fields[0] = 0;
            setup.EquipmentDecks[0][0] = 1;
            Assert.That(setup.Validate(rules, configuration.Fields.Length, out error), Is.False);
            setup.EquipmentDecks[0][0] = rules.Equipment.Length;
            Assert.That(setup.Validate(rules, configuration.Fields.Length, out error), Is.False);
            setup.EquipmentDecks[0] = new[] { -1, -1, -1, -1, -1 };
            Assert.That(setup.Validate(rules, configuration.Fields.Length, out error), Is.False);
            setup.EquipmentDecks[0][0] = -2;
            Assert.That(setup.Validate(rules, configuration.Fields.Length, out error), Is.False);
        }

        [Test]
        public void LobbyPrefabHasSetupWithoutBattleObjectsAndAllReferencesAssigned()
        {
            GameObject root = PrefabUtility.LoadPrefabContents(GameDefinitions.AssetRoot + "Prefabs/LocalLobby.prefab");

            try
            {
                Assert.That(root.GetComponent<LocalLobbySession>(), Is.Not.Null);
                Assert.That(root.GetComponentInChildren<LocalBattleSetupView>(), Is.Not.Null);
                Assert.That(root.GetComponentInChildren<BattleSession>(true), Is.Null);
                Assert.That(root.GetComponentInChildren<LocalBattleWorld>(true), Is.Null);

                foreach (MonoBehaviour component in root.GetComponentsInChildren<MonoBehaviour>(true))
                {
                    if (component.GetType().Namespace != "TurnZero")
                    {
                        continue;
                    }

                    SerializedProperty property = new SerializedObject(component).GetIterator();

                    while (property.NextVisible(true))
                    {
                        if (property.propertyType == SerializedPropertyType.ObjectReference)
                        {
                            Assert.That(property.objectReferenceValue, Is.Not.Null, component.name + " / " + property.propertyPath);
                        }
                    }
                }
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }
    }
}
