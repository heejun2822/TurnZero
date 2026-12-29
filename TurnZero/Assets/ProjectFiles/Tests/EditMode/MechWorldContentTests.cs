using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using TurnZero.Editor;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Tilemaps;
using Object = UnityEngine.Object;

namespace TurnZero.Tests
{
    public sealed class MechWorldContentTests
    {
        [Test]
        public void FourFieldsKeepCellRulesConnectedSymmetricAndSupportDeployment()
        {
            BattleConfiguration configuration = AssetDatabase.LoadAssetAtPath<BattleConfiguration>(GameDefinitions.BattleConfigurationPath);
            HashSet<string> layouts = new HashSet<string>();
            foreach (string theme in MechWorldFieldAuthoring.Themes)
            {
                FieldDefinition field = Field(theme);
                int index = Array.IndexOf(configuration.Fields, field);
                Assert.That(index, Is.GreaterThanOrEqualTo(0));
                GameRules rules = configuration.CreateRules(index);
                Assert.That(field.TerrainMap.GetComponentsInChildren<LocalTileView>(true).Length, Is.EqualTo(600));
                Assert.That(field.TerrainMap.GetUsedTilesCount(), Is.Zero);
                Assert.That(layouts.Add(string.Join(";", rules.Walls) + "|" + string.Join(";", rules.LowObstacles)), Is.True, theme);
                HashSet<GridCell> walkable = new HashSet<GridCell>();
                for (int y = 0; y < rules.Height; y++)
                {
                    for (int x = 0; x < rules.Width; x++)
                    {
                        GridCell cell = new GridCell(x, y);
                        Assert.That(rules.TerrainAt(cell), Is.EqualTo(rules.TerrainAt(new GridCell(rules.Width - x - 1, rules.Height - y - 1))), theme);
                        if (rules.TerrainAt(cell) == TerrainKind.Ground)
                        {
                            walkable.Add(cell);
                        }
                    }
                }

                HashSet<GridCell> reached = new HashSet<GridCell>();
                Queue<GridCell> queue = new Queue<GridCell>();
                queue.Enqueue(walkable.First());
                while (queue.Count > 0)
                {
                    GridCell cell = queue.Dequeue();
                    if (!walkable.Contains(cell) || !reached.Add(cell))
                    {
                        continue;
                    }

                    foreach (GridCell next in new[] { new GridCell(cell.X + 1, cell.Y), new GridCell(cell.X - 1, cell.Y),
                        new GridCell(cell.X, cell.Y + 1), new GridCell(cell.X, cell.Y - 1) })
                    {
                        queue.Enqueue(next);
                    }
                }

                Assert.That(reached.Count, Is.EqualTo(walkable.Count), theme);
                LocalBattleMatch match = new LocalBattleMatch(rules);
                match.AutoDeploy(0);
                match.AutoDeploy(1);
                Assert.That(match.DebugSnapshot().Units.Count, Is.EqualTo(10));
            }
        }

        [Test]
        public void EnvironmentModelsKeepValidMaterialsAndNoDemoDependencies()
        {
            foreach (string theme in MechWorldFieldAuthoring.Themes)
            {
                FieldDefinition field = Field(theme);
                foreach (GameObject model in new[] { field.Appearance.Wall, field.Appearance.LowObstacle,
                    field.Appearance.Item, field.Appearance.Beacon, field.Appearance.PortalEntrance, field.Appearance.PortalExit })
                {
                    Assert.That(model.GetComponentsInChildren<Collider>(true), Is.Empty);
                    Assert.That(AssetDatabase.GetDependencies(AssetDatabase.GetAssetPath(model))
                        .Any(path => path.EndsWith(".unity", StringComparison.OrdinalIgnoreCase) || path.EndsWith("/LightingData.asset", StringComparison.OrdinalIgnoreCase)), Is.False);
                    foreach (Renderer renderer in model.GetComponentsInChildren<Renderer>(true))
                    {
                        foreach (Material material in renderer.sharedMaterials)
                        {
                            Assert.That(material, Is.Not.Null);
                            Assert.That(material.shader.isSupported, Is.True);
                            Assert.That(ShaderUtil.ShaderHasError(material.shader), Is.False, material.name);
                        }
                    }
                }

                Assert.That(field.Appearance.Backdrop.GetComponentsInChildren<Collider>(true), Is.Empty);
                Assert.That(field.Appearance.Backdrop.GetComponent<FieldEnvironmentLighting>().Profile.Grade, Is.Not.Null);
            }
        }

        [Test]
        public void ConnectedStampsHaveStableIdsAndCellFragmentsThatReconstructTheirSource()
        {
            HashSet<string> identifiers = new HashSet<string>();
            foreach (string theme in MechWorldFieldAuthoring.Themes)
            {
                foreach (TerrainKind kind in new[] { TerrainKind.Ground, TerrainKind.LowObstacle, TerrainKind.Wall })
                {
                    foreach (string shape in new[] { "Single", "Domino", "L3", "Plus5" })
                    {
                        TerrainStampDefinition stamp = MechWorldFieldAuthoring.Stamp(theme, kind, shape);
                        stamp.Validate();
                        Assert.That(identifiers.Add(stamp.AssetId), Is.True);
                        Assert.That(stamp.AssetId, Is.Not.Empty);
                        if (shape == "Single")
                        {
                            continue;
                        }

                        Assert.That(stamp.CompleteModel, Is.Not.Null);
                        Assert.That(stamp.CellPrefabs.Distinct().Count(), Is.EqualTo(stamp.Cells.Length));
                        Bounds combined = new Bounds();
                        bool initialized = false;
                        for (int index = 0; index < stamp.Cells.Length; index++)
                        {
                            LocalTileView tile = stamp.CellPrefabs[index].GetComponent<LocalTileView>();
                            SerializedObject serialized = new SerializedObject(tile);
                            Component geometry = kind == TerrainKind.Ground
                                ? serialized.FindProperty("deckPanel").objectReferenceValue as Component
                                : (serialized.FindProperty("terrainObject").objectReferenceValue as GameObject).transform;
                            Renderer[] renderers = geometry.GetComponentsInChildren<Renderer>(true);
                            foreach (Renderer renderer in renderers)
                            {
                                Bounds bounds = renderer.bounds;
                                Assert.That(bounds.min.x, Is.GreaterThanOrEqualTo(-1.58f), stamp.AssetId);
                                Assert.That(bounds.max.x, Is.LessThanOrEqualTo(1.58f), stamp.AssetId);
                                Assert.That(bounds.min.z, Is.GreaterThanOrEqualTo(-1.58f), stamp.AssetId);
                                Assert.That(bounds.max.z, Is.LessThanOrEqualTo(1.58f), stamp.AssetId);
                                bounds.center += new Vector3(stamp.Cells[index].x * 3, 0, stamp.Cells[index].y * 3);
                                if (!initialized)
                                {
                                    combined = bounds;
                                    initialized = true;
                                }
                                else
                                {
                                    combined.Encapsulate(bounds);
                                }
                            }
                        }

                        Bounds original = stamp.CompleteModel.GetComponentsInChildren<Renderer>(true)[0].bounds;
                        foreach (Renderer renderer in stamp.CompleteModel.GetComponentsInChildren<Renderer>(true))
                        {
                            original.Encapsulate(renderer.bounds);
                        }

                        Assert.That(combined.min.x, Is.EqualTo(original.min.x).Within(0.12f), stamp.AssetId);
                        Assert.That(combined.max.x, Is.EqualTo(original.max.x).Within(0.12f), stamp.AssetId);
                        Assert.That(combined.min.z, Is.EqualTo(original.min.z).Within(0.12f), stamp.AssetId);
                        Assert.That(combined.max.z, Is.EqualTo(original.max.z).Within(0.12f), stamp.AssetId);
                    }
                }
            }
        }

        [Test]
        public void StampPaintEraseUndoAndBoundaryRejectionAreAtomic()
        {
            FieldDefinition field = Field("Station");
            GameObject root = PrefabUtility.LoadPrefabContents(AssetDatabase.GetAssetPath(field.TerrainMap));
            TerrainStampBrush brush = Object.Instantiate(AssetDatabase.LoadAssetAtPath<TerrainStampBrush>(GameDefinitions.MechWorldDataRoot + "Brushes/Station.asset"));
            try
            {
                Tilemap terrain = root.GetComponentInChildren<Tilemap>();
                brush.Stamp = MechWorldFieldAuthoring.Stamp("Station", TerrainKind.Wall, "L3");
                brush.QuarterTurns = 1;
                Vector3Int anchor = new Vector3Int(11, 7, 0);
                string before = Fingerprint(terrain);
                brush.Paint(root.GetComponent<Grid>(), terrain.gameObject, anchor);
                string group = terrain.GetComponentsInChildren<FieldStampCell>(true)
                    .Single(cell => terrain.WorldToCell(cell.transform.position) == anchor).GroupId;
                Assert.That(terrain.GetComponentsInChildren<FieldStampCell>(true).Count(cell => cell.GroupId == group), Is.EqualTo(3));
                Assert.That(terrain.GetComponentsInChildren<FieldStampCell>(true).Where(cell => cell.GroupId == group)
                    .All(cell => cell.Anchor == new Vector2Int(anchor.x, anchor.y)), Is.True);
                Assert.That(terrain.GetComponentsInChildren<FieldTerrainCell>(true).Length, Is.EqualTo(600));
                Undo.PerformUndo();
                Assert.That(Fingerprint(terrain), Is.EqualTo(before));
                brush.Paint(root.GetComponent<Grid>(), terrain.gameObject, anchor);
                brush.Erase(root.GetComponent<Grid>(), terrain.gameObject, anchor);
                foreach (Vector3Int position in brush.Footprint(anchor))
                {
                    FieldTerrainCell cell = terrain.GetComponentsInChildren<FieldTerrainCell>(true)
                        .Single(item => terrain.WorldToCell(item.transform.position) == position);
                    Assert.That(cell.Kind, Is.EqualTo(TerrainKind.Ground));
                }

                brush.Stamp = MechWorldFieldAuthoring.Stamp("Station", TerrainKind.Wall, "Plus5");
                before = Fingerprint(terrain);
                Assert.That(brush.CanPlace(Vector3Int.zero), Is.False);
                brush.Paint(root.GetComponent<Grid>(), terrain.gameObject, Vector3Int.zero);
                Assert.That(Fingerprint(terrain), Is.EqualTo(before));
                Vector3Int[] initial = brush.Footprint(anchor);
                for (int turn = 0; turn < 4; turn++)
                {
                    brush.Rotate(GridBrushBase.RotationDirection.Clockwise, GridLayout.CellLayout.Rectangle);
                }

                CollectionAssert.AreEqual(initial, brush.Footprint(anchor));
            }
            finally
            {
                Object.DestroyImmediate(brush);
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        [Test]
        public void ConnectedGroundHasNoInternalDeckGapAfterRendering()
        {
            UnityEngine.SceneManagement.Scene scene = EditorSceneManager.NewPreviewScene();
            TerrainStampBrush brush = Object.Instantiate(AssetDatabase.LoadAssetAtPath<TerrainStampBrush>(GameDefinitions.MechWorldDataRoot + "Brushes/Station.asset"));
            try
            {
                GameObject root = new GameObject("Connected ground test", typeof(Grid));
                UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(root, scene);
                Grid grid = root.GetComponent<Grid>();
                grid.cellSize = new Vector3(3, 3, 1);
                grid.cellSwizzle = GridLayout.CellSwizzle.XZY;
                GameObject layer = new GameObject("Terrain", typeof(Tilemap));
                layer.transform.SetParent(root.transform, false);
                brush.Stamp = MechWorldFieldAuthoring.Stamp("Station", TerrainKind.Ground, "Domino");
                brush.QuarterTurns = 0;
                brush.Paint(grid, layer, new Vector3Int(4, 4, 0));
                FieldDefinition field = Field("Station");
                LocalTileView[] tiles = layer.GetComponentsInChildren<LocalTileView>().OrderBy(tile => tile.transform.position.x).ToArray();
                foreach (LocalTileView tile in tiles)
                {
                    tile.Render(field.Ground, Sight.Visible, null, TerrainKind.Ground, field.Appearance.Deck, null, field.Appearance.DeckMaterial);
                }

                SerializedObject first = new SerializedObject(tiles[0]);
                SerializedObject second = new SerializedObject(tiles[1]);
                Renderer left = (Renderer)first.FindProperty("deckRenderer").objectReferenceValue;
                Renderer right = (Renderer)second.FindProperty("deckRenderer").objectReferenceValue;
                Assert.That(left.bounds.max.x, Is.EqualTo(right.bounds.min.x).Within(0.0001f));
            }
            finally
            {
                Object.DestroyImmediate(brush);
                EditorSceneManager.ClosePreviewScene(scene);
            }
        }

        [Test]
        public void EnvironmentLightingRestoresSceneStateWhenReleased()
        {
            Color sky = RenderSettings.ambientSkyColor;
            Texture reflection = RenderSettings.customReflectionTexture;
            bool fog = RenderSettings.fog;
            GameObject root = new GameObject("Environment lifecycle test");
            FieldEnvironmentLighting lighting = root.AddComponent<FieldEnvironmentLighting>();
            try
            {
                lighting.Profile = Field("Desert").Appearance.Backdrop.GetComponent<FieldEnvironmentLighting>().Profile;
                lighting.Apply();
                Assert.That(RenderSettings.customReflectionTexture, Is.EqualTo(lighting.Profile.Reflection));
                lighting.Restore();
                Assert.That(RenderSettings.ambientSkyColor, Is.EqualTo(sky));
                Assert.That(RenderSettings.customReflectionTexture, Is.EqualTo(reflection));
                Assert.That(RenderSettings.fog, Is.EqualTo(fog));
            }
            finally
            {
                lighting.Restore();
                Object.DestroyImmediate(root);
            }
        }

        private static FieldDefinition Field(string theme)
        {
            FieldDefinition field = AssetDatabase.LoadAssetAtPath<FieldDefinition>(GameDefinitions.MechWorldDataRoot + "Fields/" + theme + ".asset");
            Assert.That(field, Is.Not.Null, theme);
            return field;
        }

        private static string Fingerprint(Tilemap terrain)
        {
            return string.Join(";", terrain.GetComponentsInChildren<FieldTerrainCell>(true)
                .OrderBy(cell => cell.transform.localPosition.z).ThenBy(cell => cell.transform.localPosition.x)
                .Select(cell => cell.transform.localPosition + ":" + cell.Kind + ":" + cell.GetComponent<FieldStampCell>()?.GroupId));
        }
    }
}
