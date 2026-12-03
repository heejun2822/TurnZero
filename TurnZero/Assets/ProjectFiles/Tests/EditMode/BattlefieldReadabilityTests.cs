using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace TurnZero.Tests
{
    public sealed class BattlefieldReadabilityTests
    {
        [Test]
        public void FloorKeepsThreeDistinctSightLevelsWithoutChangingItsCollider()
        {
            GameObject tile = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(GameDefinitions.AssetRoot + "Prefabs/World/Tile.prefab"));
            BattleConfiguration configuration = AssetDatabase.LoadAssetAtPath<BattleConfiguration>(GameDefinitions.BattleConfigurationPath);
            FieldDefinition field = configuration.Fields[0];
            LocalTileView view = tile.GetComponent<LocalTileView>();
            Renderer deck = (Renderer)new SerializedObject(view).FindProperty("deckRenderer").objectReferenceValue;
            Bounds collider = tile.GetComponentInChildren<Collider>().bounds;
            MaterialPropertyBlock properties = new MaterialPropertyBlock();
            float[] brightness = new float[3];
            Sight[] sights = { Sight.Visible, Sight.Explored, Sight.Unknown };
            try
            {
                view.UseFieldAppearance();
                for (int i = 0; i < sights.Length; i++)
                {
                    view.Render(field.Ground, sights[i], null, TerrainKind.Ground, field.Appearance.Deck, null);
                    deck.GetPropertyBlock(properties);
                    brightness[i] = properties.GetColor("_BaseColor").grayscale;
                    Assert.That(tile.GetComponentInChildren<Collider>().bounds, Is.EqualTo(collider));
                }

                Assert.That(brightness[0], Is.GreaterThan(brightness[1] * 1.4f));
                Assert.That(brightness[1], Is.GreaterThan(brightness[2] * 3));
                Assert.That(deck.sharedMaterial.shader.name, Is.EqualTo("TurnZero/Battlefield Floor"));
            }
            finally
            {
                Object.DestroyImmediate(tile);
            }
        }

        [TestCase(GameDefinitions.ItemPrefabPath)]
        [TestCase(GameDefinitions.PortalEntrancePrefabPath)]
        [TestCase(GameDefinitions.PortalExitPrefabPath)]
        [TestCase(GameDefinitions.BeaconPrefabPath)]
        public void MarkerEffectsFollowObservationAndOperationalState(string path)
        {
            GameObject marker = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(path));
            GameObject cameraObject = new GameObject("Readability test camera", typeof(Camera));
            LocalWorldMarkerView view = marker.GetComponent<LocalWorldMarkerView>();
            SerializedObject serialized = new SerializedObject(view);
            Renderer body = (Renderer)serialized.FindProperty("shells").GetArrayElementAtIndex(0).objectReferenceValue;
            GameObject effect = marker.transform.Find("Ready effect").gameObject;
            GameObject shadow = marker.transform.Find("Ground shadow").gameObject;
            MaterialPropertyBlock properties = new MaterialPropertyBlock();
            try
            {
                view.Render("", Color.cyan, true, false, cameraObject.GetComponent<Camera>());
                body.GetPropertyBlock(properties);
                Assert.That(properties.GetFloat("_Readability"), Is.Zero);
                Assert.That(properties.GetColor("_EmissionColor"), Is.EqualTo(Color.black));
                Assert.That(effect.activeSelf, Is.False);
                Assert.That(shadow.activeSelf, Is.False);

                view.Render("", Color.cyan, false, true, cameraObject.GetComponent<Camera>());
                Assert.That(effect.activeSelf, Is.False);
                Assert.That(shadow.activeSelf, Is.True);
                view.Render("", Color.cyan, true, true, cameraObject.GetComponent<Camera>());
                body.GetPropertyBlock(properties);
                Assert.That(properties.GetFloat("_Readability"), Is.EqualTo(1));
                Assert.That(effect.activeSelf, Is.True);
                Assert.That(shadow.GetComponent<Collider>(), Is.Null);
            }
            finally
            {
                Object.DestroyImmediate(marker);
                Object.DestroyImmediate(cameraObject);
            }
        }

        [TestCase("TurnZero/Battlefield Floor")]
        [TestCase("TurnZero/Readable Object")]
        [TestCase("TurnZero/Ground Shadow")]
        public void ReadabilityShaderIsSupportedAndHasNoCompilerErrors(string name)
        {
            Shader shader = Shader.Find(name);
            Assert.That(shader, Is.Not.Null);
            Assert.That(shader.isSupported, Is.True);
            Assert.That(ShaderUtil.ShaderHasError(shader), Is.False);
        }
    }
}
