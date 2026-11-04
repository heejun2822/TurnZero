using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace TurnZero.Tests
{
    public sealed class LocalBattleVisualAssetTests
    {
        [Test]
        public void FiveModelsHaveDistinctBodyColorsAndRoleSilhouettes()
        {
            BattleConfiguration configuration = AssetDatabase.LoadAssetAtPath<BattleConfiguration>(GameDefinitions.BattleConfigurationPath);
            Color[] colors = configuration.Characters.Select(character =>
                character.Model.transform.Find("Tunic").GetComponent<MeshRenderer>().sharedMaterial.GetColor("_BaseColor")).ToArray();
            Assert.That(colors.Distinct().Count(), Is.EqualTo(5));

            foreach (CharacterDefinition character in configuration.Characters)
            {
                Assert.That(character.Model.GetComponentsInChildren<MeshRenderer>(true).Any(renderer => renderer.name.StartsWith("Role ")), Is.True);
            }

            Assert.That(configuration.Characters[0].Model.transform.Find("Role shoulders"), Is.Not.Null);
            Assert.That(configuration.Characters[1].Model.transform.Find("Role left dagger"), Is.Not.Null);
            Assert.That(configuration.Characters[2].Model.transform.Find("Role flame"), Is.Not.Null);
            Assert.That(configuration.Characters[3].Model.transform.Find("Role orbit"), Is.Not.Null);
            Assert.That(configuration.Characters[4].Model.transform.Find("Role rifle"), Is.Not.Null);
        }

        [Test]
        public void PaletteAndFloorMatchThreeUnitGridAndHeadBarsHaveNoInputRaycaster()
        {
            GameObject palette = AssetDatabase.LoadAssetAtPath<GameObject>(GameDefinitions.FieldPalettePath);
            Assert.That(palette.GetComponent<Grid>().cellSize, Is.EqualTo(new Vector3(3, 3, 1)));
            GameObject tile = AssetDatabase.LoadAssetAtPath<GameObject>(GameDefinitions.AssetRoot + "Prefabs/World/Tile.prefab");
            Assert.That(tile.transform.Find("Surface").localScale, Is.EqualTo(new Vector3(2.8f, 0.16f, 2.8f)));
            GameObject root = AssetDatabase.LoadAssetAtPath<GameObject>(GameDefinitions.AssetRoot + "Prefabs/LocalBattleSession.prefab");
            Assert.That(root.GetComponentsInChildren<LocalActorHealthView>(true).Length, Is.EqualTo(22));

            foreach (LocalActorHealthView bar in root.GetComponentsInChildren<LocalActorHealthView>(true))
            {
                Assert.That(bar.GetComponent<UnityEngine.UI.GraphicRaycaster>(), Is.Null);
                Assert.That(bar.GetComponentInChildren<UnityEngine.UI.Image>(true).raycastTarget, Is.False);
            }
        }
    }
}
