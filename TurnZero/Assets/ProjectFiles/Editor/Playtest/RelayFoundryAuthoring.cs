using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Localization;
using UnityEditor.SceneManagement;
using UnityEditor.Tilemaps;
using UnityEngine;
using UnityEngine.Localization.Tables;
using UnityEngine.SceneManagement;
using UnityEngine.Tilemaps;
using Object = UnityEngine.Object;

namespace TurnZero.Editor
{
    // Creates the editable relay-foundry field and registers it with the existing local lobby.
    public static class RelayFoundryAuthoring
    {
        private const string Root = GameDefinitions.FoundryArtRoot;

        [MenuItem("TurnZero/Local Playtest/Create Relay Foundry field")]
        public static void Build()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                throw new InvalidOperationException("Stop Play mode before authoring the foundry.");
            }

            foreach (string folder in new[] { "Models", "Materials", "Meshes" })
            {
                Directory.CreateDirectory(Root + folder);
            }

            AssetDatabase.Refresh();
            BattleConfiguration configuration = AssetDatabase.LoadAssetAtPath<BattleConfiguration>(GameDefinitions.BattleConfigurationPath);
            RelayFoundryModels.Build(configuration);
            RelayFoundryBackdrop.Build();
            BuildTile("Ground tile", TerrainKind.Ground);
            BuildTile("Wall tile", TerrainKind.Wall);
            BuildTile("Cover tile", TerrainKind.LowObstacle);
            FieldDefinition field = AssetDatabase.LoadAssetAtPath<FieldDefinition>(GameDefinitions.FoundryFieldPath);
            if (field == null)
            {
                field = ScriptableObject.CreateInstance<FieldDefinition>();
                AssetDatabase.CreateAsset(field, GameDefinitions.FoundryFieldPath);
            }

            field.DisplayName = "Relay Foundry";
            field.LocalizationKey = "content.field.relayFoundry";
            field.TileSpacing = 3;
            field.Ground = new Color(0.36f, 0.42f, 0.47f);
            field.Alternate = new Color(0.39f, 0.46f, 0.51f);
            field.Appearance = new FieldAppearance
            {
                Deck = Deck(),
                DeckMaterial = DeckMaterial(),
                Wall = RelayFoundryModels.Load("Bulkhead"),
                LowObstacle = RelayFoundryModels.Load("Cover"),
                Backdrop = RelayFoundryModels.Load("Service yard"),
                BaseModel = RelayFoundryModels.Load("Command reactor"),
                Item = RelayFoundryModels.Load("Salvage crate"),
                Beacon = RelayFoundryModels.Load("Sensor relay"),
                PortalEntrance = RelayFoundryModels.Load("Portal inlet"),
                PortalExit = RelayFoundryModels.Load("Portal outlet"),
                PortalEntranceEffect = RelayFoundryModels.Load("Portal inlet FX"),
                PortalExitEffect = RelayFoundryModels.Load("Portal outlet FX"),
                UsePaintedModels = true
            };

            BuildMap(field);
            if (!configuration.Fields.Contains(field))
            {
                configuration.Fields = configuration.Fields.Append(field).ToArray();
                EditorUtility.SetDirty(configuration);
            }

            configuration.CreateRules(Array.IndexOf(configuration.Fields, field));
            EditorUtility.SetDirty(field);
            Localize();
            LocalSceneAuthoring.UpdateLobbyFields(configuration);
            AssetDatabase.SaveAssets();
            Selection.activeObject = field;
        }

        private static Mesh Deck()
        {
            GameObject source = AssetDatabase.LoadAssetAtPath<GameObject>(GameDefinitions.SyntyCityPrefabRoot + "Environments/SM_Env_Floor_01.prefab");
            return source.GetComponentInChildren<MeshFilter>().sharedMesh;
        }

        private static Material DeckMaterial()
        {
            string path = Root + "Materials/Foundry deck.mat";
            Material material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                Material source = RelayFoundryModels.Load("Bulkhead").GetComponentInChildren<Renderer>().sharedMaterial;
                material = new Material(source);
                material.name = "Foundry deck";
                material.shader = Shader.Find("TurnZero/Battlefield Floor");
                material.SetFloat("_TextureContrast", 0.35f);
                material.SetFloat("_Saturation", 0.4f);
                AssetDatabase.CreateAsset(material, path);
            }

            return material;
        }

        private static void BuildTile(string name, TerrainKind kind)
        {
            Scene scene = EditorSceneManager.NewPreviewScene();
            try
            {
                GameObject source = AssetDatabase.LoadAssetAtPath<GameObject>(GameDefinitions.AssetRoot + "Prefabs/World/Tile.prefab");
                GameObject cell = (GameObject)PrefabUtility.InstantiatePrefab(source, scene);
                PrefabUtility.UnpackPrefabInstance(cell, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
                LocalTileView view = cell.GetComponent<LocalTileView>();
                SerializedObject serialized = new SerializedObject(view);
                MeshFilter deck = (MeshFilter)serialized.FindProperty("deckPanel").objectReferenceValue;
                Renderer floor = (Renderer)serialized.FindProperty("deckRenderer").objectReferenceValue;
                Renderer surface = (Renderer)serialized.FindProperty("surface").objectReferenceValue;
                deck.sharedMesh = Deck();
                floor.sharedMaterial = DeckMaterial();
                floor.enabled = true;
                surface.enabled = false;
                Bounds bounds = deck.sharedMesh.bounds;
                Vector3 scale = new Vector3(2.98f / bounds.size.x, 0.55f, 2.98f / bounds.size.z);
                deck.transform.localScale = scale;
                deck.transform.localPosition = -Vector3.Scale(new Vector3(bounds.center.x, bounds.max.y, bounds.center.z), scale) + Vector3.up * 0.01f;
                GameObject previous = (GameObject)serialized.FindProperty("terrainObject").objectReferenceValue;
                if (previous != null)
                {
                    Object.DestroyImmediate(previous);
                }

                GameObject model = kind == TerrainKind.Wall ? RelayFoundryModels.Load("Bulkhead") :
                    kind == TerrainKind.LowObstacle ? RelayFoundryModels.Load("Cover") : null;
                GameObject instance = model != null ? (GameObject)PrefabUtility.InstantiatePrefab(model, scene) : null;
                if (instance != null)
                {
                    instance.transform.SetParent(cell.transform, false);
                }

                serialized.Update();
                serialized.FindProperty("terrainPrefab").objectReferenceValue = model;
                serialized.FindProperty("terrainObject").objectReferenceValue = instance;
                serialized.FindProperty("terrain").intValue = (int)kind;
                serialized.ApplyModifiedPropertiesWithoutUndo();
                FieldTerrainCell terrain = cell.AddComponent<FieldTerrainCell>();
                terrain.Kind = kind;
                PrefabUtility.SaveAsPrefabAsset(cell, Root + "Models/" + name + ".prefab");
            }
            finally
            {
                EditorSceneManager.ClosePreviewScene(scene);
            }
        }

        private static void BuildMap(FieldDefinition field)
        {
            RelayFoundryModels.Save("Foundry terrain", root =>
            {
                Grid grid = root.AddComponent<Grid>();
                grid.cellSize = new Vector3(3, 3, 1);
                grid.cellSwizzle = GridLayout.CellSwizzle.XZY;
                GameObject layer = new GameObject("Terrain", typeof(Tilemap));
                layer.transform.SetParent(root.transform, false);
                Tilemap terrain = layer.GetComponent<Tilemap>();
                terrain.orientation = Tilemap.Orientation.XZ;
                GameObjectBrush painter = ScriptableObject.CreateInstance<GameObjectBrush>();
                try
                {
                    int height = field.HomeHeight * 2 + field.NeutralHeight;
                    for (int y = 0; y < height; y++)
                    {
                        for (int x = 0; x < field.Width; x++)
                        {
                            TerrainKind kind = Terrain(x, y, field.Width, height);
                            painter.SetGameObject(Vector3Int.zero, RelayFoundryModels.Load(kind == TerrainKind.Wall ? "Wall tile" :
                                kind == TerrainKind.LowObstacle ? "Cover tile" : "Ground tile"));
                            painter.Paint(terrain, layer, new Vector3Int(x, y, 0));
                        }
                    }
                }
                finally
                {
                    Object.DestroyImmediate(painter);
                }
            });
            field.TerrainMap = RelayFoundryModels.Load("Foundry terrain").GetComponentInChildren<Tilemap>();
            RelayFoundryModels.Save("Foundry palette", root =>
            {
                Grid grid = root.AddComponent<Grid>();
                grid.cellSize = new Vector3(3, 3, 1);
                grid.cellSwizzle = GridLayout.CellSwizzle.XZY;
                GameObject layer = new GameObject("Foundry brush tiles", typeof(Tilemap));
                layer.transform.SetParent(root.transform, false);
                layer.GetComponent<Tilemap>().orientation = Tilemap.Orientation.XZ;
                string[] names = { "Ground tile", "Wall tile", "Cover tile" };
                for (int index = 0; index < names.Length; index++)
                {
                    GameObject cell = (GameObject)PrefabUtility.InstantiatePrefab(RelayFoundryModels.Load(names[index]), root.scene);
                    cell.transform.SetParent(layer.transform, false);
                    cell.transform.localPosition = new Vector3((index + 0.5f) * 3, 0, 1.5f);
                }
            }, GameDefinitions.FoundryPalettePath);
            if (AssetDatabase.LoadAssetAtPath<GridPalette>(GameDefinitions.FoundryPalettePath) == null)
            {
                GridPalette palette = ScriptableObject.CreateInstance<GridPalette>();
                palette.name = "Palette Settings";
                palette.cellSizing = GridPalette.CellSizing.Manual;
                AssetDatabase.AddObjectToAsset(palette, GameDefinitions.FoundryPalettePath);
            }
        }

        internal static TerrainKind Terrain(int x, int y, int width, int height)
        {
            if (y >= height / 2)
            {
                x = width - 1 - x;
                y = height - 1 - y;
            }

            bool bulkhead = (x == 5 || x == 14) && (y >= 3 && y <= 5 || y >= 9 && y <= 11) ||
                y == 7 && (x >= 1 && x <= 3 || x >= 16 && x <= 18) ||
                y == 13 && (x >= 6 && x <= 7 || x >= 12 && x <= 13);
            bool cover = (y == 4 || y == 10) && (x == 2 || x == 17) ||
                y == 7 && (x == 7 || x == 12) ||
                y == 12 && (x == 2 || x == 17) ||
                y == 14 && (x == 9 || x == 10);
            return bulkhead ? TerrainKind.Wall : cover ? TerrainKind.LowObstacle : TerrainKind.Ground;
        }

        private static void Localize()
        {
            StringTableCollection collection = LocalizationEditorSettings.GetStringTableCollection("Content");
            foreach (string language in new[] { "ko", "en" })
            {
                StringTable table = (StringTable)collection.GetTable(language);
                table.AddEntry("content.field.relayFoundry", language == "ko" ? "릴레이 공장" : "Relay Foundry");
                EditorUtility.SetDirty(table);
            }

            EditorUtility.SetDirty(collection.SharedData);
        }
    }
}
