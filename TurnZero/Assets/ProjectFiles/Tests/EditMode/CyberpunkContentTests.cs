using System;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace TurnZero.Tests
{
    public sealed class CyberpunkContentTests
    {
        [Test]
        public void ComparisonFieldKeepsTheOriginalLayoutAndOriginalPresentation()
        {
            BattleConfiguration configuration = AssetDatabase.LoadAssetAtPath<BattleConfiguration>(GameDefinitions.BattleConfigurationPath);
            FieldDefinition field = AssetDatabase.LoadAssetAtPath<FieldDefinition>(GameDefinitions.CyberpunkFieldPath);
            int index = Array.IndexOf(configuration.Fields, field);
            Assert.That(index, Is.Zero);
            FieldDefinition originalField = configuration.Fields.Single(preset => preset.DisplayName == "Courtyard");
            GameRules original = configuration.CreateRules(Array.IndexOf(configuration.Fields, originalField));
            GameRules comparison = configuration.CreateRules(index);
            CollectionAssert.AreEqual(original.Walls, comparison.Walls);
            CollectionAssert.AreEqual(original.LowObstacles, comparison.LowObstacles);
            Assert.That(field.TerrainMap, Is.Not.SameAs(originalField.TerrainMap));
            Assert.That(field.Appearance.UsePaintedModels, Is.True);
            Assert.That(configuration.Fields.Skip(1).Take(3).All(f => f.Appearance.UsePaintedModels &&
                f.Appearance.DeckMaterial == null && f.Appearance.BaseModel == null), Is.True);
        }

        [Test]
        public void EnvironmentModelsUseCyberpunkMeshesAndSupportedUrpMaterials()
        {
            string[] paths = AssetDatabase.FindAssets("t:Prefab", new[] { GameDefinitions.CyberpunkArtRoot + "Models" })
                .Select(AssetDatabase.GUIDToAssetPath).ToArray();
            Assert.That(paths.Length, Is.GreaterThanOrEqualTo(9));
            foreach (string path in paths)
            {
                Assert.That(AssetDatabase.GetDependencies(path).Any(p => p.StartsWith("Assets/External/Synty/")), Is.False, path);
                GameObject model = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                if (!path.EndsWith("Depot terrain.prefab", StringComparison.Ordinal))
                {
                    Assert.That(model.GetComponentsInChildren<Collider>(true), Is.Empty, path);
                }
                foreach (Material material in model.GetComponentsInChildren<Renderer>(true).SelectMany(r => r.sharedMaterials).Distinct())
                {
                    Assert.That(material.shader.isSupported, Is.True, material.name);
                    Assert.That(material.shader.name, Does.Not.Contain("HDRP").And.Not.Contain("Error"), material.name);
                    Assert.That(ShaderUtil.ShaderHasError(material.shader), Is.False, material.name);
                    if (material.HasProperty("_BaseMap") && material.GetTexture("_BaseMap") != null)
                    {
                        Assert.That(AssetDatabase.GetAssetPath(material.GetTexture("_BaseMap")),
                            Does.StartWith("Assets/External/HIVEMIND/"), material.name);
                    }
                }
            }
        }

        [Test]
        public void DevicesHaveDistinctSilhouettesAndPlanarPortalEffects()
        {
            FieldAppearance appearance = AssetDatabase.LoadAssetAtPath<FieldDefinition>(GameDefinitions.CyberpunkFieldPath).Appearance;
            Renderer[] core = appearance.BaseModel.GetComponentsInChildren<Renderer>(true);
            Assert.That(core.Max(renderer => renderer.bounds.max.y), Is.InRange(2.5f, 3.5f));
            Assert.That(core.Count(renderer => renderer.name == "Team marker"), Is.GreaterThanOrEqualTo(1));
            Assert.That(AssetDatabase.GetDependencies(AssetDatabase.GetAssetPath(appearance.BaseModel))
                .Any(path => path.Contains("/SM_Magnet_A.")), Is.False);
            foreach (GameObject portal in new[] { appearance.PortalEntrance, appearance.PortalExit })
            {
                Renderer[] renderers = portal.GetComponentsInChildren<Renderer>(true)
                    .Where(renderer => renderer.GetComponent<TMPro.TMP_Text>() == null).ToArray();
                Assert.That(renderers.Max(renderer => renderer.bounds.max.y), Is.LessThan(0.5f));
                Assert.That(renderers.All(renderer => renderer.bounds.min.x >= -1.5f && renderer.bounds.max.x <= 1.5f &&
                    renderer.bounds.min.z >= -1.5f && renderer.bounds.max.z <= 1.5f), Is.True);
                GameObject instance = Object.Instantiate(portal);
                GameObject camera = new GameObject("Device test camera", typeof(Camera));
                try
                {
                    LocalWorldMarkerView marker = instance.GetComponent<LocalWorldMarkerView>();
                    marker.Render("", Color.cyan, false, true, camera.GetComponent<Camera>());
                    Assert.That(instance.transform.Find("Ready effect").gameObject.activeSelf, Is.False);
                }
                finally
                {
                    Object.DestroyImmediate(instance);
                    Object.DestroyImmediate(camera);
                }
            }

            Assert.That(appearance.Item.transform.Find("Supply body"), Is.Not.Null);
            Assert.That(appearance.Item.transform.Find("Supply lid"), Is.Not.Null);
            Assert.That(appearance.Item.GetComponentsInChildren<Renderer>(true).Count(renderer =>
                renderer.name == "Signal supply latch"), Is.EqualTo(1));
            foreach (GameObject effect in new[] { appearance.PortalEntranceEffect, appearance.PortalExitEffect })
            {
                Assert.That(effect, Is.Not.Null);
                Assert.That(Mathf.Abs(Vector3.Dot(effect.transform.GetChild(0).forward, Vector3.up)), Is.GreaterThan(0.99f));
                Assert.That(effect.GetComponentsInChildren<ParticleSystem>(true), Is.Not.Empty);
                Assert.That(effect.GetComponentsInChildren<ParticleSystemRenderer>().Where(renderer =>
                    renderer.name.StartsWith("FX_Portal") && !renderer.name.Contains("Dots"))
                    .All(renderer => renderer.renderMode == ParticleSystemRenderMode.HorizontalBillboard), Is.True);
            }
        }

        [Test]
        public void PortalChevronsPointInwardsForEntranceAndOutwardsForExit()
        {
            FieldAppearance appearance = AssetDatabase.LoadAssetAtPath<FieldDefinition>(GameDefinitions.CyberpunkFieldPath).Appearance;
            AssertChevronDirection(appearance.PortalEntrance, true);
            AssertChevronDirection(appearance.PortalExit, false);
        }

        private static void AssertChevronDirection(GameObject portal, bool inward)
        {
            Transform[] arms = portal.GetComponentsInChildren<Renderer>(true)
                .Where(renderer => renderer.name.Contains("chevron")).Select(renderer => renderer.transform).ToArray();
            Assert.That(arms.Length, Is.EqualTo(8));
            for (int pair = 0; pair < arms.Length; pair += 2)
            {
                Vector3[] first =
                {
                    arms[pair].TransformPoint(Vector3.forward * 0.5f),
                    arms[pair].TransformPoint(Vector3.back * 0.5f)
                };
                Vector3[] second =
                {
                    arms[pair + 1].TransformPoint(Vector3.forward * 0.5f),
                    arms[pair + 1].TransformPoint(Vector3.back * 0.5f)
                };
                float closest = float.PositiveInfinity;
                int firstTip = 0;
                int secondTip = 0;
                for (int a = 0; a < 2; a++)
                {
                    for (int b = 0; b < 2; b++)
                    {
                        float distance = (first[a] - second[b]).sqrMagnitude;
                        if (distance < closest)
                        {
                            closest = distance;
                            firstTip = a;
                            secondTip = b;
                        }
                    }
                }

                Vector3 tip = (first[firstTip] + second[secondTip]) * 0.5f;
                Vector3 tail = (first[1 - firstTip] + second[1 - secondTip]) * 0.5f;
                float tipRadius = (tip - portal.transform.position).sqrMagnitude;
                float tailRadius = (tail - portal.transform.position).sqrMagnitude;
                Assert.That(tipRadius < tailRadius, Is.EqualTo(inward), portal.name + " side " + pair / 2);
            }
        }

        [Test]
        public void ConnectedWallsKeepTheTileFootprintAndOnlyExposeOutsideFacades()
        {
            BattleConfiguration configuration = AssetDatabase.LoadAssetAtPath<BattleConfiguration>(GameDefinitions.BattleConfigurationPath);
            FieldDefinition field = AssetDatabase.LoadAssetAtPath<FieldDefinition>(GameDefinitions.CyberpunkFieldPath);
            GameRules rules = configuration.CreateRules(Array.IndexOf(configuration.Fields, field));
            FieldTerrainCell[] cells = field.TerrainMap.GetComponentsInChildren<FieldTerrainCell>(true);
            Assert.That(cells.Length, Is.EqualTo(600));
            Assert.That(field.TerrainMap.GetComponentsInChildren<LocalTileView>(true).Length,
                Is.EqualTo(rules.Walls.Length + rules.LowObstacles.Length));
            foreach (FieldTerrainCell cell in cells.Where(cell => cell.Kind != TerrainKind.Ground))
            {
                LocalTileView tile = cell.GetComponent<LocalTileView>();
                Assert.That(tile, Is.Not.Null, cell.name);
                Assert.That(tile.GetComponentsInChildren<Collider>(true).Length, Is.EqualTo(1), cell.name);
                GameObject model = (GameObject)new SerializedObject(tile).FindProperty("terrainPrefab").objectReferenceValue;
                foreach (Renderer renderer in model.GetComponentsInChildren<Renderer>(true))
                {
                    Assert.That(renderer.bounds.min.x, Is.GreaterThanOrEqualTo(-1.505f), model.name);
                    Assert.That(renderer.bounds.max.x, Is.LessThanOrEqualTo(1.505f), model.name);
                    Assert.That(renderer.bounds.min.z, Is.GreaterThanOrEqualTo(-1.505f), model.name);
                    Assert.That(renderer.bounds.max.z, Is.LessThanOrEqualTo(1.505f), model.name);
                }

                if (cell.Kind != TerrainKind.Wall)
                {
                    continue;
                }

                GridCell origin = field.CellOf(cell);
                GridCell[] neighbors =
                {
                    new GridCell(origin.X, origin.Y + 1),
                    new GridCell(origin.X + 1, origin.Y),
                    new GridCell(origin.X, origin.Y - 1),
                    new GridCell(origin.X - 1, origin.Y)
                };
                for (int side = 0; side < neighbors.Length; side++)
                {
                    bool exterior = rules.TerrainAt(neighbors[side]) != TerrainKind.Wall;
                    Assert.That(model.transform.Find("Facade " + side) != null, Is.EqualTo(exterior), cell.name);
                }
            }
        }

        [Test]
        public void ObstacleObservationTintPreservesEachMaterialColor()
        {
            GameObject tile = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(GameDefinitions.AssetRoot + "Prefabs/World/Tile.prefab"));
            GameObject obstacle = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Material concrete = new Material(Shader.Find("TurnZero/Readable Object"));
            Material glass = new Material(concrete);
            concrete.color = new Color(0.7f, 0.6f, 0.5f);
            glass.color = new Color(0.1f, 0.2f, 0.3f);
            obstacle.GetComponent<Renderer>().sharedMaterials = new[] { concrete, glass };
            try
            {
                LocalTileView view = tile.GetComponent<LocalTileView>();
                view.UseFieldAppearance();
                view.Render(Color.gray, Sight.Visible, null, TerrainKind.Wall, null, obstacle);
                Renderer renderer = tile.transform.Find("Wall").GetComponent<Renderer>();
                MaterialPropertyBlock block = new MaterialPropertyBlock();
                renderer.GetPropertyBlock(block);
                Color wallColor = block.GetColor("_BaseColor");
                renderer.GetPropertyBlock(block, 1);
                Color glassColor = block.GetColor("_BaseColor");
                Assert.That(glassColor.r, Is.LessThan(wallColor.r * 0.5f));
                Assert.That(glassColor.b / wallColor.b, Is.EqualTo(glass.color.b / concrete.color.b).Within(0.001f));
                view.Render(Color.gray, Sight.Unknown, null, TerrainKind.Wall, null, obstacle);
                renderer.GetPropertyBlock(block, 1);
                Assert.That(block.GetColor("_BaseColor").r, Is.LessThan(glassColor.r));
                Assert.That(concrete.color.r, Is.EqualTo(0.7f).Within(0.001f));
                Assert.That(glass.color.r, Is.EqualTo(0.1f).Within(0.001f));
            }
            finally
            {
                Object.DestroyImmediate(tile);
                Object.DestroyImmediate(obstacle);
                Object.DestroyImmediate(concrete);
                Object.DestroyImmediate(glass);
            }
        }

        [Test]
        public void FloorMaterialCanReturnToTheOriginalWithoutChangingPicking()
        {
            GameObject tile = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(GameDefinitions.AssetRoot + "Prefabs/World/Tile.prefab"));
            try
            {
                LocalTileView view = tile.GetComponent<LocalTileView>();
                Renderer deck = (Renderer)new SerializedObject(view).FindProperty("deckRenderer").objectReferenceValue;
                Bounds bounds = tile.GetComponentInChildren<Collider>().bounds;
                Material original = deck.sharedMaterial;
                FieldDefinition field = AssetDatabase.LoadAssetAtPath<FieldDefinition>(GameDefinitions.CyberpunkFieldPath);
                view.UseFieldAppearance();
                view.Render(field.Ground, Sight.Visible, null, TerrainKind.Ground, field.Appearance.Deck, null, field.Appearance.DeckMaterial);
                Assert.That(deck.sharedMaterial, Is.SameAs(field.Appearance.DeckMaterial));
                view.Render(field.Ground, Sight.Unknown, null, TerrainKind.Ground, field.Appearance.Deck, null);
                Assert.That(deck.sharedMaterial, Is.SameAs(original));
                Assert.That(tile.GetComponentInChildren<Collider>().bounds, Is.EqualTo(bounds));
            }
            finally
            {
                Object.DestroyImmediate(tile);
            }
        }
    }
}
