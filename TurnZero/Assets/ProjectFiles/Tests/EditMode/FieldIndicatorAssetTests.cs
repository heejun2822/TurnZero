using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace TurnZero.Tests
{
    public sealed class FieldIndicatorAssetTests
    {
        [Test]
        public void TilesAndActorsShareTheIndicatorAssetsWithoutAddingInputColliders()
        {
            Material material = AssetDatabase.LoadAssetAtPath<Material>(GameDefinitions.FieldIndicatorMaterialPath);
            Mesh quad = AssetDatabase.LoadAssetAtPath<Mesh>(GameDefinitions.FieldIndicatorQuadPath);
            BattleConfiguration configuration = AssetDatabase.LoadAssetAtPath<BattleConfiguration>(GameDefinitions.BattleConfigurationPath);
            Assert.That(material, Is.Not.Null);
            Assert.That(configuration.FieldIndicators, Is.SameAs(material));
            Assert.That(material.shader.name, Is.EqualTo("TurnZero/Field Indicator"));
            Assert.That(material.GetFloat("_CentreFromMesh"), Is.Zero);
            Assert.That(Vector4.Distance(material.GetColor("_ReservedColor"), LocalFieldIndicatorStyle.Reserved), Is.LessThan(0.001f));
            Assert.That(ShaderUtil.GetShaderMessages(material.shader).Where(message =>
                message.severity == UnityEditor.Rendering.ShaderCompilerMessageSeverity.Error), Is.Empty);
            Assert.That(quad.vertexCount, Is.EqualTo(4));

            GameObject session = AssetDatabase.LoadAssetAtPath<GameObject>(GameDefinitions.AssetRoot + "Prefabs/LocalBattleSession.prefab");
            foreach (LocalActorView actor in session.GetComponentsInChildren<LocalActorView>(true))
            {
                AssertMarker(actor.transform.Find("Selection"), material, quad);
            }

            foreach (LocalTileView tile in session.GetComponentsInChildren<LocalTileView>(true))
            {
                AssertMarker(tile.transform.Find("Range outline"), material, quad);
            }

            foreach (FieldDefinition field in configuration.Fields)
            {
                foreach (LocalTileView tile in field.TerrainMap.GetComponentsInChildren<LocalTileView>(true))
                {
                    AssertMarker(tile.transform.Find("Range outline"), material, quad);
                }
            }
        }

        private static void AssertMarker(Transform marker, Material material, Mesh quad)
        {
            Assert.That(marker.GetComponent<Renderer>().sharedMaterial, Is.SameAs(material), marker.name);
            Assert.That(marker.GetComponent<MeshFilter>().sharedMesh, Is.SameAs(quad), marker.name);
            Assert.That(marker.GetComponent<Collider>(), Is.Null);
        }
    }
}
