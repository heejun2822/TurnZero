using System.Linq;
using NUnit.Framework;
using TMPro;
using UnityEditor;
using UnityEditor.Localization;
using UnityEngine;
using UnityEngine.Localization.Settings;
using UnityEngine.Localization.Tables;

namespace TurnZero.Tests
{
    public sealed class LocalizationCatalogTests
    {
        [Test]
        public void HiddenSkillCueNeverResolvesTheUnobservedCharacterIdentity()
        {
            LocalMessage message = LocalContentText.Cue(new GameRules(), new BattleCue
            {
                Kind = CueKind.Skill,
                ActorId = 0,
                Label = "UNSEEN ATTACK"
            });
            Assert.That(message.Key, Is.EqualTo("ui.unseen_attack"));
        }

        [Test]
        public void KoreanAndEnglishTablesHaveMatchingKeysAndValidParameterizedEntries()
        {
            object[] arguments = Enumerable.Repeat<object>(1, 12).ToArray();
            foreach (string name in new[] { "UI", "Content", "Messages" })
            {
                StringTableCollection collection = LocalizationEditorSettings.GetStringTableCollection(name);
                StringTable korean = collection.GetTable("ko") as StringTable;
                StringTable english = collection.GetTable("en") as StringTable;
                CollectionAssert.AreEquivalent(korean.Values.Select(entry => entry.Key), english.Values.Select(entry => entry.Key));
                foreach (StringTable table in new[] { korean, english })
                {
                    Assert.That(LocalizationEditorSettings.GetPreloadTableFlag(table), Is.True);
                    foreach (StringTableEntry entry in table.Values)
                    {
                        Assert.That(entry.Value, Is.Not.Empty, entry.Key);
                        Assert.DoesNotThrow(() => entry.GetLocalizedString(arguments), table.name + "/" + entry.Key);
                    }
                }
            }

            Assert.That(LocalizationEditorSettings.ActiveLocalizationSettings.GetStartupLocaleSelectors()
                .OfType<SpecificLocaleSelector>().Single().LocaleId.Code, Is.EqualTo("ko"));
        }

        [TestCase("LocalLobby")]
        [TestCase("LocalBattleSession")]
        public void AuthoredUiUsesPretendardAndHasAValidLocaleController(string name)
        {
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(GameDefinitions.AssetRoot + "Prefabs/" + name + ".prefab");
            foreach (TMP_Text label in prefab.GetComponentsInChildren<TMP_Text>(true))
            {
                Assert.That(label.font, Is.Not.Null, label.name);
                Assert.That(label.font.name, Does.StartWith("Pretendard-"), label.name);
            }

            LocalLocalizationView view = prefab.GetComponent<LocalLocalizationView>();
            Assert.That(view, Is.Not.Null);
            SerializedObject serialized = new SerializedObject(view);
            Assert.That(serialized.FindProperty("canvas").objectReferenceValue, Is.Not.Null);
            Assert.That(serialized.FindProperty("languageButton").objectReferenceValue, Is.Not.Null);
            BattleConfiguration configuration = AssetDatabase.LoadAssetAtPath<BattleConfiguration>(GameDefinitions.BattleConfigurationPath);
            Assert.That(configuration.DamageNumberFont.name, Is.EqualTo("Pretendard-Bold SDF"));
        }
    }
}
