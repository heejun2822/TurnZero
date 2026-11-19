using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using TMPro;
using TurnZero.Editor;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.Tilemaps;
using UnityEngine;
using UnityEngine.Tilemaps;
using UnityEngine.UI;

namespace TurnZero.Tests
{
    public sealed class LocalContentTests
    {
        [Test]
        public void AuthoredContentMatchesDevelopmentPlanAndCopiesRulesWithoutMutatingAssets()
        {
            BattleConfiguration config = AssetDatabase.LoadAssetAtPath<BattleConfiguration>(GameDefinitions.BattleConfigurationPath);

            Assert.That(config, Is.Not.Null);

            GameRules rules = config.CreateRules();

            Assert.That(rules.Width, Is.EqualTo(20));
            Assert.That(rules.HomeHeight, Is.EqualTo(12));
            Assert.That(rules.NeutralHeight, Is.EqualTo(6));
            Assert.That(rules.Height, Is.EqualTo(30));

            CollectionAssert.AreEqual(new[] { 14, 7, 10, 9, 6 }, rules.Characters.Select(c => c.Health));
            CollectionAssert.AreEqual(new[] { 3, 6, 4, 4, 2 }, rules.Characters.Select(c => c.Move.Range));
            CollectionAssert.AreEqual(new[] { 3, 4, 5, 5, 8 }, rules.Characters.Select(c => c.Attack.Range));
            CollectionAssert.AreEqual(new[] { 4, 3, 5, 5, 4 }, rules.Characters.Select(c => c.Skill.Cost));

            Assert.That(rules.BaseHealth, Is.EqualTo(30));
            Assert.That(rules.BaseVision, Is.EqualTo(3));

            Assert.That(config.Fields.Length, Is.EqualTo(3));
            Assert.That(config.Equipment.Length, Is.EqualTo(3));

            Assert.That(config.Fields.All(f => Mathf.Approximately(f.TileSpacing, 3)), Is.True);

            rules.Characters[0].Health = 999;
            Assert.That(config.Characters[0].Values.Health, Is.EqualTo(14));

            Assert.That(config.Characters.All(c => c.Model != null && c.Portrait != null), Is.True);
            Assert.That(config.LocalProfileNotes, Does.Contain("provisional"));
        }

        [Test]
        public void SampleBattlefieldsAreDistinctSymmetricConnectedAndAllowQuickDeployment()
        {
            BattleConfiguration config = AssetDatabase.LoadAssetAtPath<BattleConfiguration>(GameDefinitions.BattleConfigurationPath);
            HashSet<string> layouts = new HashSet<string>();

            for (int index = 0; index < config.Fields.Length; index++)
            {
                FieldDefinition field = config.Fields[index];
                GameRules rules = config.CreateRules(index);
                string layout = string.Join(";", rules.Walls) + "|" + string.Join(";", rules.LowObstacles);
                Assert.That(layouts.Add(layout), Is.True, field.DisplayName);
                Assert.That(AssetDatabase.GetAssetPath(field.Appearance.Deck), Does.StartWith("Assets/External/Synty/"));
                Assert.That(AssetDatabase.GetAssetPath(field.Appearance.NeutralDeck), Does.StartWith("Assets/External/Synty/"));
                Assert.That(field.Appearance.Deck, Is.Not.EqualTo(field.Appearance.NeutralDeck));
                Assert.That(field.Appearance.Wall.GetComponent<BoxCollider>().size.y, Is.GreaterThan(1.5f));
                Assert.That(field.Appearance.LowObstacle.GetComponent<BoxCollider>().size.y, Is.LessThan(0.65f));
                Assert.That(field.Appearance.Backdrop.GetComponentsInChildren<Collider>(true), Is.Empty);

                LocalBattleMatch match = new LocalBattleMatch(rules);
                match.AutoDeploy(0);
                MatchState state = match.DebugSnapshot();
                GridCell start = state.Bases[0].Cell;
                HashSet<GridCell> reachable = new HashSet<GridCell> { start };
                Queue<GridCell> open = new Queue<GridCell>();
                open.Enqueue(start);

                while (open.Count > 0)
                {
                    GridCell cell = open.Dequeue();

                    foreach (GridCell next in BattleVisibility.Area(rules, cell, 1))
                    {
                        if (rules.TerrainAt(next) == TerrainKind.Ground && reachable.Add(next))
                        {
                            open.Enqueue(next);
                        }
                    }
                }

                int ground = 0;

                for (int y = 0; y < rules.Height; y++)
                {
                    for (int x = 0; x < rules.Width; x++)
                    {
                        TerrainKind terrain = rules.TerrainAt(new GridCell(x, y));
                        Assert.That(terrain, Is.EqualTo(rules.TerrainAt(new GridCell(x, rules.Height - 1 - y))), field.DisplayName);

                        if (terrain == TerrainKind.Ground)
                        {
                            ground++;
                        }
                    }
                }

                Assert.That(reachable.Count, Is.EqualTo(ground), field.DisplayName);
                Assert.That(reachable.Contains(state.Bases[1].Cell), Is.True, field.DisplayName);
                Assert.That(rules.Walls.Any(cell => rules.Home(0, cell)), Is.True, field.DisplayName);
                Assert.That(rules.Walls.Any(cell => cell.Y >= rules.HomeHeight && cell.Y < rules.HomeHeight + rules.NeutralHeight), Is.True, field.DisplayName);
                Assert.That(rules.LowObstacles, Is.Not.Empty, field.DisplayName);
            }
        }

        [Test]
        public void LocalSceneUsesComposedServicesFiveCardsPerTeamAndTwentyFivePips()
        {
            SceneSetup[] previous = EditorSceneManager.GetSceneManagerSetup();

            try
            {
                UnityEngine.SceneManagement.Scene scene = EditorSceneManager.OpenScene("Assets/ProjectFiles/Scenes/LocalBattle.unity");
                GameObject root = scene.GetRootGameObjects().Single(g => g.name == "Local Battle");

                Assert.That(root.GetComponent<BattleBootstrap>(), Is.Not.Null);
                Assert.That(root.GetComponent<BattleSession>(), Is.Not.Null);
                Assert.That(root.GetComponentsInChildren<LocalTileView>(true).Length, Is.EqualTo(600));

                LocalFieldMap map = root.GetComponentInChildren<LocalFieldMap>();

                Assert.That(map.LayoutError(), Is.Null);

                CollectionAssert.AreEqual(new[] { 240, 120, 240 }, map.Fields.Select(f => f.transform.childCount));
                Assert.That(map.GetComponentInChildren<Grid>().cellSize, Is.EqualTo(new Vector3(3, 3, 1)));
                Assert.That(root.GetComponentsInChildren<Tilemap>(true).Length, Is.EqualTo(3));

                foreach (LocalTileView tile in map.Tiles)
                {
                    Assert.That(tile.transform.Find("Surface").localScale, Is.EqualTo(new Vector3(2.8f, 0.16f, 2.8f)));
                }

                Assert.That(root.GetComponentInChildren<LocalBattleHud>(true).GetComponent<Canvas>().renderMode, Is.EqualTo(RenderMode.ScreenSpaceOverlay));
                Assert.That(root.GetComponentsInChildren<LocalRosterCard>(true).Length, Is.EqualTo(10));
                Assert.That(root.GetComponentsInChildren<Image>(true).Count(i => i.name.StartsWith("AP slot ")), Is.EqualTo(25));
                Assert.That(root.GetComponentsInChildren<LocalActorView>(true).Length, Is.EqualTo(22));

                foreach (Transform child in root.GetComponentsInChildren<Transform>(true))
                {
                    Assert.That(GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(child.gameObject), Is.Zero, child.name);
                }

                foreach (MonoBehaviour component in root.GetComponentsInChildren<MonoBehaviour>(true).Where(c => c.GetType().Namespace == "TurnZero"))
                {
                    SerializedObject serialized = new SerializedObject(component);
                    SerializedProperty iterator = serialized.GetIterator();

                    while (iterator.NextVisible(true))
                    {
                        if (iterator.propertyType == SerializedPropertyType.ObjectReference)
                        {
                            Assert.That(iterator.objectReferenceValue, Is.Not.Null, component.name + " / " + iterator.propertyPath);
                        }
                    }
                }

                Assert.That(root.GetComponentsInChildren<Text>(true), Is.Empty);
                Assert.That(root.GetComponentsInChildren<TMP_Text>(true).All(t => t.font != null), Is.True);
                Assert.That(EditorBuildSettings.scenes.First(s => s.enabled).path, Is.EqualTo(GameDefinitions.LocalLobbyScenePath));
            }
            finally
            {
                if (previous.Any(s => s.isLoaded && s.isActive))
                {
                    EditorSceneManager.RestoreSceneManagerSetup(previous);
                }
                else
                {
                    EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
                }
            }
        }

        [Test]
        public void NativeGameObjectBrushEditsRetainCellCoordinatesAndPrefabReferences()
        {
            const string path = "Assets/ProjectFiles/Tests/EditMode/LocalFieldRoundTrip.prefab";
            GameObject root = PrefabUtility.LoadPrefabContents("Assets/ProjectFiles/Prefabs/LocalBattleSession.prefab");
            GameObjectBrush brush = ScriptableObject.CreateInstance<GameObjectBrush>();

            try
            {
                LocalFieldMap map = root.GetComponentInChildren<LocalFieldMap>();
                Tilemap layer = map.AlliedField;

                Vector3Int cell = new Vector3Int(0, 1, 0);
                GridCell gridCell = new GridCell(0, 1);

                GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/ProjectFiles/Prefabs/World/Tile.prefab");

                brush.SetGameObject(Vector3Int.zero, prefab);

                brush.Erase(layer, layer.gameObject, cell);
                Assert.That(map.LayoutError(), Is.Not.Null);

                brush.Paint(layer, layer.gameObject, cell);
                brush.Paint(layer, layer.gameObject, cell);

                Assert.That(map.LayoutError(), Is.Null);
                Assert.That(layer.transform.childCount, Is.EqualTo(240));

                LocalTileView painted = layer.GetComponentsInChildren<LocalTileView>().Single(t => t.Cell == gridCell);

                Assert.That(Vector3.Distance(painted.transform.position, map.Position(gridCell)), Is.LessThan(0.001f));
                Assert.That(painted.transform.Find("Surface").GetComponent<BoxCollider>().bounds.size.x, Is.EqualTo(2.8f).Within(0.001f));
                PrefabUtility.SaveAsPrefabAsset(root, path);
                GameObject reloaded = PrefabUtility.LoadPrefabContents(path);

                try
                {
                    LocalFieldMap copy = reloaded.GetComponentInChildren<LocalFieldMap>();

                    Assert.That(copy.LayoutError(), Is.Null);

                    LocalTileView tile = copy.Tiles.Single(t => t.Cell == gridCell);

                    Assert.That(PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(tile.gameObject), Is.EqualTo("Assets/ProjectFiles/Prefabs/World/Tile.prefab"));
                }
                finally
                {
                    PrefabUtility.UnloadPrefabContents(reloaded);
                }

                Assert.That(AssetDatabase.LoadAssetAtPath<GameObjectBrush>(GameDefinitions.FieldBrushPath), Is.Not.Null);
                Assert.That(AssetDatabase.LoadAssetAtPath<GameObject>(GameDefinitions.FieldPalettePath)
                    .GetComponentInChildren<LocalTileView>(), Is.Not.Null);
            }
            finally
            {
                Object.DestroyImmediate(brush);
                PrefabUtility.UnloadPrefabContents(root);
                AssetDatabase.DeleteAsset(path);
            }
        }

        [Test]
        public void TilePaletteOpensWithTheNativeBrushAndSelectedField()
        {
            GridBrushBase previousBrush = GridPaintingState.gridBrush;
            GameObject previousPalette = GridPaintingState.palette;

            GameObject previousTarget = GridPaintingState.scenePaintTarget;
            GameObject previousSelection = Selection.activeGameObject;

            GameObject root = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/ProjectFiles/Prefabs/LocalBattleSession.prefab"));

            try
            {
                Tilemap layer = root.GetComponentInChildren<LocalFieldMap>().NeutralField;

                LocalFieldMapAuthoring.OpenPalette(layer);
                Assert.That(GridPaintingState.gridBrush.GetType(), Is.EqualTo(typeof(GameObjectBrush)));
                Assert.That(GridPaintingState.scenePaintTarget, Is.EqualTo(layer.gameObject));
                Assert.That(GridPaintingState.palette, Is.EqualTo(AssetDatabase.LoadAssetAtPath<GameObject>(GameDefinitions.FieldPalettePath)));
                Assert.That(AssetDatabase.LoadAssetAtPath<GridPalette>(GameDefinitions.FieldPalettePath).cellSizing, Is.EqualTo(GridPalette.CellSizing.Manual));
            }
            finally
            {
                foreach (EditorWindow window in Resources.FindObjectsOfTypeAll<EditorWindow>().Where(w => w.GetType().Name == "GridPaintPaletteWindow"))
                {
                    window.Close();
                }

                GridPaintingState.gridBrush = previousBrush;

                if (previousPalette != null)
                {
                    GridPaintingState.palette = previousPalette;
                }

                GridPaintingState.scenePaintTarget = previousTarget;
                Selection.activeGameObject = previousSelection;

                Object.DestroyImmediate(root);
            }
        }
    }
}
