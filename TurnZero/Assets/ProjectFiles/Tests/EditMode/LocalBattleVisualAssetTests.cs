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
            Color[] colors = configuration.Characters.Select(character => character.Accent).ToArray();
            Assert.That(colors.Distinct().Count(), Is.EqualTo(5));

            foreach (CharacterDefinition character in configuration.Characters)
            {
                Assert.That(character.Model.GetComponent<LocalActorAnimation>(), Is.Not.Null);
                Assert.That(character.Model.transform.Find("Team marker"), Is.Not.Null);
                Assert.That(character.Model.GetComponentsInChildren<Renderer>(true).All(renderer =>
                    renderer.sharedMaterials.All(material => material != null && material.shader.name == "Universal Render Pipeline/Lit")), Is.True);
                Animator body = character.Model.GetComponentsInChildren<Animator>(true).Single(animator =>
                    animator.runtimeAnimatorController != null &&
                    AssetDatabase.GetAssetPath(animator.runtimeAnimatorController).EndsWith(" Body.controller"));
                Assert.That(body.applyRootMotion, Is.False);
                Assert.That(body.runtimeAnimatorController.animationClips.Any(clip => clip.name.EndsWith(" Move")), Is.True);
                Assert.That(body.runtimeAnimatorController.animationClips.Any(clip => clip.name.EndsWith(" Death")), Is.True);
            }

            string[] chassis = configuration.Characters.Select(character => character.Model.transform.Find("Assembly").GetChild(0).name).ToArray();
            Assert.That(chassis.Distinct().Count(), Is.EqualTo(5));
            Assert.That(configuration.Characters[2].Model.GetComponent<LocalMechTracks>(), Is.Not.Null);
            GameObject proposal = AssetDatabase.LoadAssetAtPath<GameObject>(GameDefinitions.AssetRoot + "Art/Models/Concepts/Kestrel.prefab");
            Assert.That(proposal, Is.Not.Null);
            Assert.That(configuration.Characters.Length, Is.EqualTo(5));
            Assert.That(configuration.Characters.All(character => character.Model != proposal), Is.True);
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
                Assert.That(bar.GetComponent<RectTransform>().sizeDelta, Is.EqualTo(new Vector2(216, 30)));
                Assert.That(bar.GetComponentInChildren<LocalHealthBarTicks>(true).raycastTarget, Is.False);
                Assert.That(bar.GetComponentInChildren<LocalHealthBarTicks>(true).GetComponent<CanvasRenderer>(), Is.Not.Null);
                Assert.That(bar.GetComponent<UnityEngine.UI.GraphicRaycaster>(), Is.Null);
                Assert.That(bar.GetComponentInChildren<UnityEngine.UI.Image>(true).raycastTarget, Is.False);
            }
        }
    }
}
