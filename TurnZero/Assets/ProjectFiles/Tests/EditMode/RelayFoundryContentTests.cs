using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.Tilemaps;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace TurnZero.Tests
{
    public sealed class RelayFoundryContentTests
    {
        [Test]
        public void FoundryIsAnAdditionalGameObjectBrushFieldWithConnectedSymmetricLanes()
        {
            BattleConfiguration configuration = AssetDatabase.LoadAssetAtPath<BattleConfiguration>(GameDefinitions.BattleConfigurationPath);
            FieldDefinition field = AssetDatabase.LoadAssetAtPath<FieldDefinition>(GameDefinitions.FoundryFieldPath);
            int index = Array.IndexOf(configuration.Fields, field);
            Assert.That(index, Is.GreaterThanOrEqualTo(4));
            Assert.That(configuration.Fields[0], Is.EqualTo(AssetDatabase.LoadAssetAtPath<FieldDefinition>(GameDefinitions.CyberpunkFieldPath)));
            Assert.That(configuration.Fields.Count(candidate => candidate == field), Is.EqualTo(1));
            GameRules rules = configuration.CreateRules(index);
            Assert.That(field.TerrainMap.GetUsedTilesCount(), Is.Zero);
            Grid grid = field.TerrainMap.transform.parent.GetComponent<Grid>();
            Assert.That(grid.cellSize, Is.EqualTo(new Vector3(3, 3, 1)));
            Assert.That(grid.cellSwizzle, Is.EqualTo(GridLayout.CellSwizzle.XZY));
            Assert.That(field.TerrainMap.GetComponentsInChildren<FieldTerrainCell>(true).Length, Is.EqualTo(rules.Width * rules.Height));
            HashSet<GridCell> walls = new HashSet<GridCell>(rules.Walls);
            HashSet<GridCell> cover = new HashSet<GridCell>(rules.LowObstacles);
            Assert.That(walls.Count, Is.GreaterThan(20));
            Assert.That(cover.Count, Is.GreaterThan(10));
            foreach (GridCell cell in walls.Concat(cover))
            {
                GridCell mirrored = new GridCell(rules.Width - 1 - cell.X, rules.Height - 1 - cell.Y);
                Assert.That(walls.Contains(cell) ? walls.Contains(mirrored) : cover.Contains(mirrored), Is.True);
            }

            HashSet<GridCell> visited = new HashSet<GridCell>();
            Queue<GridCell> queue = new Queue<GridCell>();
            queue.Enqueue(new GridCell(0, 0));
            while (queue.Count > 0)
            {
                GridCell cell = queue.Dequeue();
                if (!rules.Contains(cell) || walls.Contains(cell) || cover.Contains(cell) || !visited.Add(cell))
                {
                    continue;
                }

                queue.Enqueue(new GridCell(cell.X - 1, cell.Y));
                queue.Enqueue(new GridCell(cell.X + 1, cell.Y));
                queue.Enqueue(new GridCell(cell.X, cell.Y - 1));
                queue.Enqueue(new GridCell(cell.X, cell.Y + 1));
            }

            Assert.That(visited.Count, Is.EqualTo(rules.Width * rules.Height - walls.Count - cover.Count));
            LocalBattleMatch match = new LocalBattleMatch(rules);
            match.AutoDeploy(0);
            MatchState state = match.DebugSnapshot();
            Assert.That(state.Units.Count, Is.EqualTo(10));
            Assert.That(state.Units.All(unit => visited.Contains(unit.Cell)), Is.True);
            Assert.That(state.Bases.All(home => visited.Contains(home.Cell)), Is.True);
            GameObject palette = AssetDatabase.LoadAssetAtPath<GameObject>(GameDefinitions.FoundryPalettePath);
            Assert.That(palette.GetComponentInChildren<Tilemap>().GetUsedTilesCount(), Is.Zero);
            Assert.That(palette.GetComponentsInChildren<FieldTerrainCell>(true).Select(cell => cell.Kind),
                Is.EquivalentTo(new[] { TerrainKind.Ground, TerrainKind.Wall, TerrainKind.LowObstacle }));
        }

        [Test]
        public void FoundryBrushReplacementAndEraseUpdateRulesAtTheSameCell()
        {
            FieldDefinition source = AssetDatabase.LoadAssetAtPath<FieldDefinition>(GameDefinitions.FoundryFieldPath);
            GameObject root = PrefabUtility.LoadPrefabContents(AssetDatabase.GetAssetPath(source.TerrainMap));
            GameObjectBrush brush = ScriptableObject.CreateInstance<GameObjectBrush>();
            FieldDefinition field = UnityEngine.Object.Instantiate(source);
            BattleConfiguration configuration = UnityEngine.Object.Instantiate(
                AssetDatabase.LoadAssetAtPath<BattleConfiguration>(GameDefinitions.BattleConfigurationPath));
            try
            {
                field.TerrainMap = root.GetComponentInChildren<Tilemap>();
                int index = Array.IndexOf(configuration.Fields, source);
                configuration.Fields = (FieldDefinition[])configuration.Fields.Clone();
                configuration.Fields[index] = field;
                GameObject wall = AssetDatabase.LoadAssetAtPath<GameObject>(GameDefinitions.FoundryArtRoot + "Models/Wall tile.prefab");
                brush.SetGameObject(Vector3Int.zero, wall);
                brush.Erase(field.TerrainMap, field.TerrainMap.gameObject, Vector3Int.zero);
                brush.Paint(field.TerrainMap, field.TerrainMap.gameObject, Vector3Int.zero);
                Assert.That(configuration.CreateRules(index).TerrainAt(new GridCell(0, 0)), Is.EqualTo(TerrainKind.Wall));
                FieldTerrainCell painted = field.TerrainMap.GetComponentsInChildren<FieldTerrainCell>()
                    .Single(cell => field.CellOf(cell) == new GridCell(0, 0));
                Assert.That(painted.transform.localPosition, Is.EqualTo(new Vector3(1.5f, 0, 1.5f)));
                Assert.That(PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(painted.gameObject),
                    Is.EqualTo(GameDefinitions.FoundryArtRoot + "Models/Wall tile.prefab"));
                brush.Erase(field.TerrainMap, field.TerrainMap.gameObject, Vector3Int.zero);
                Assert.That(configuration.CreateRules(index).TerrainAt(new GridCell(0, 0)), Is.EqualTo(TerrainKind.Ground));
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(configuration);
                UnityEngine.Object.DestroyImmediate(field);
                UnityEngine.Object.DestroyImmediate(brush);
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        [Test]
        public void FoundryModelsHaveBoundedSilhouettesSupportedMaterialsAndNoCyberpunkDependencies()
        {
            FieldAppearance appearance = AssetDatabase.LoadAssetAtPath<FieldDefinition>(GameDefinitions.FoundryFieldPath).Appearance;
            foreach (GameObject model in new[] { appearance.Wall, appearance.LowObstacle, appearance.BaseModel,
                appearance.Item, appearance.Beacon, appearance.PortalEntrance, appearance.PortalExit })
            {
                Assert.That(model, Is.Not.Null);
                Assert.That(model.GetComponentsInChildren<Collider>(true), Is.Empty);
                LocalWorldMarkerView marker = model.GetComponent<LocalWorldMarkerView>();
                if (marker != null)
                {
                    Assert.That(new SerializedObject(marker).FindProperty("signals").arraySize, Is.EqualTo(1));
                    Assert.That(model.transform.Find("Ready effect").GetComponentsInChildren<Renderer>()
                        .All(renderer => renderer.shadowCastingMode == UnityEngine.Rendering.ShadowCastingMode.Off), Is.True);
                }
                Assert.That(AssetDatabase.GetDependencies(AssetDatabase.GetAssetPath(model))
                    .Any(path => path.Contains("/HIVEMIND/")), Is.False);
                foreach (Renderer renderer in model.GetComponentsInChildren<Renderer>(true))
                {
                    if (renderer.GetComponent<TMPro.TMP_Text>() != null)
                    {
                        continue;
                    }

                    Assert.That(renderer.bounds.min.x, Is.GreaterThanOrEqualTo(-1.5f));
                    Assert.That(renderer.bounds.max.x, Is.LessThanOrEqualTo(1.5f));
                    Assert.That(renderer.bounds.min.z, Is.GreaterThanOrEqualTo(-1.5f));
                    Assert.That(renderer.bounds.max.z, Is.LessThanOrEqualTo(1.5f));
                    Assert.That(renderer.sharedMaterial.shader.isSupported, Is.True);
                    Assert.That(ShaderUtil.ShaderHasError(renderer.sharedMaterial.shader), Is.False);
                }
            }

            Renderer[] background = appearance.Backdrop.GetComponentsInChildren<Renderer>();
            Assert.That(background.Length, Is.LessThanOrEqualTo(4), "Public static dressing should share atlas batches.");
            Assert.That(appearance.Backdrop.GetComponentsInChildren<Collider>(true), Is.Empty);
            foreach (MeshFilter filter in appearance.Backdrop.GetComponentsInChildren<MeshFilter>())
            {
                Assert.That(filter.sharedMesh.vertexCount, Is.GreaterThan(0));
                Assert.That(filter.sharedMesh.HasVertexAttribute(UnityEngine.Rendering.VertexAttribute.Normal), Is.True);
                Assert.That(filter.sharedMesh.HasVertexAttribute(UnityEngine.Rendering.VertexAttribute.TexCoord0), Is.True);
                foreach (Vector3 vertex in filter.sharedMesh.vertices)
                {
                    Assert.That(float.IsNaN(vertex.x) || float.IsInfinity(vertex.x) ||
                        float.IsNaN(vertex.y) || float.IsInfinity(vertex.y) ||
                        float.IsNaN(vertex.z) || float.IsInfinity(vertex.z), Is.False);
                }
            }
        }
    }
}
