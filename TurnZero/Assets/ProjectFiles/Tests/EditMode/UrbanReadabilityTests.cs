using System.Linq;
using NUnit.Framework;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Tilemaps;
using Object = UnityEngine.Object;

namespace TurnZero.Tests
{
    public sealed class UrbanReadabilityTests
    {
        [Test]
        public void UnknownTerrainDoesNotRenderItsSilhouetteOrShadowAndReturnsWhenObserved()
        {
            FieldDefinition field = Urban();
            GameObject tileObject = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(
                GameDefinitions.MechWorldArtRoot + "Prefabs/Tiles/UrbanWall.prefab"));
            try
            {
                LocalTileView tile = tileObject.GetComponent<LocalTileView>();
                tile.Render(field.Ground, Sight.Unknown, null, TerrainKind.Wall, field.Appearance.Deck,
                    field.Appearance.Wall, field.Appearance.DeckMaterial);
                SerializedObject serialized = new SerializedObject(tile);
                GameObject terrain = (GameObject)serialized.FindProperty("terrainObject").objectReferenceValue;
                Renderer[] hidden = terrain.GetComponentsInChildren<Renderer>(true);
                Assert.That(hidden, Is.Not.Empty);
                Assert.That(terrain.activeInHierarchy, Is.False,
                    "Hidden terrain must not disclose its shape through colliders or child lights either.");
                Assert.That(hidden.All(renderer => !renderer.enabled), Is.True,
                    "Unknown geometry must not enter either the color or shadow pass.");

                tile.Render(field.Ground, Sight.Explored, null, TerrainKind.Wall, field.Appearance.Deck,
                    field.Appearance.Wall, field.Appearance.DeckMaterial);
                Assert.That(terrain.activeInHierarchy, Is.True);
                Assert.That(hidden.All(renderer => renderer.enabled), Is.True);
                MaterialPropertyBlock block = new MaterialPropertyBlock();
                hidden[0].GetPropertyBlock(block);
                Assert.That(block.GetFloat("_Observation"), Is.EqualTo(0.5f));
            }
            finally
            {
                Object.DestroyImmediate(tileObject);
            }
        }

        [Test]
        public void UnexploredConnectedFootprintsUseTheCommonFloorInsteadOfTheirAuthoredShape()
        {
            FieldDefinition field = Urban();
            TerrainStampDefinition stamp = AssetDatabase.LoadAssetAtPath<TerrainStampDefinition>(
                GameDefinitions.MechWorldDataRoot + "Stamps/Urban-Ground-L3.asset");
            GameObject root = new GameObject("Unknown footprint check", typeof(Grid));
            GameObject layer = new GameObject("Terrain", typeof(Tilemap));
            layer.transform.SetParent(root.transform, false);
            GameObject cell = Object.Instantiate(stamp.CellPrefabs[0], layer.transform);
            try
            {
                LocalTileView tile = cell.GetComponent<LocalTileView>();
                tile.Render(field.Ground, Sight.Unknown, null, TerrainKind.Ground, field.Appearance.Deck,
                    null, field.Appearance.DeckMaterial);
                SerializedObject serialized = new SerializedObject(tile);
                MeshFilter deck = (MeshFilter)serialized.FindProperty("deckPanel").objectReferenceValue;
                Assert.That(deck.sharedMesh, Is.SameAs(field.Appearance.Deck));
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }

        [Test]
        public void WorldLabelsAndFieldBoundariesDoNotAddPickingOrLightingArtifacts()
        {
            GameObject session = AssetDatabase.LoadAssetAtPath<GameObject>(GameDefinitions.AssetRoot + "Prefabs/LocalBattleSession.prefab");
            foreach (LocalActorView actor in session.GetComponentsInChildren<LocalActorView>(true)
                .Where(actor => actor.EntityId >= GameDefinitions.FirstBaseId))
            {
                TMP_Text label = actor.GetComponentInChildren<TMP_Text>(true);
                Transform backing = label.transform.Find("Base label backing");
                Assert.That(backing, Is.Not.Null);
                Assert.That(backing.GetComponentsInChildren<Collider>(), Is.Empty);
                Assert.That(backing.GetComponent<Renderer>().shadowCastingMode, Is.EqualTo(ShadowCastingMode.Off));
            }

            Renderer[] boundaries = session.GetComponentsInChildren<Renderer>(true)
                .Where(renderer => renderer.name == "Field boundary").ToArray();
            Assert.That(boundaries.Length, Is.EqualTo(2));
            Assert.That(boundaries.All(renderer => renderer.sharedMaterial.shader.name == "TurnZero/Field Boundary"), Is.True);
        }

        private static FieldDefinition Urban()
        {
            return AssetDatabase.LoadAssetAtPath<FieldDefinition>(GameDefinitions.MechWorldDataRoot + "Fields/Urban.asset");
        }
    }
}
