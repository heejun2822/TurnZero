using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Localization;
using UnityEditor.Localization.Plugins.CSV;
using UnityEditor.Tilemaps;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.Tilemaps;
using UnityEngine.Localization.Tables;
using Object = UnityEngine.Object;

namespace TurnZero.Editor
{
    public static class MechWorldFieldAuthoring
    {
        public static readonly string[] Themes = { "Urban", "Station", "Desert", "Jungle" };

        [MenuItem("TurnZero/Mech World/Rebuild Urban industrial models")]
        public static void RebuildUrbanModels()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                throw new InvalidOperationException("Stop Play mode before rebuilding Urban models.");
            }

            MechWorldPropAuthoring.Build();
            Material armor = AssetDatabase.LoadAssetAtPath<Material>(GameDefinitions.MechWorldArtRoot + "Materials/Armor.mat");
            armor.SetFloat("_Smoothness", 0.65f);
            EditorUtility.SetDirty(armor);
            AssetDatabase.SaveAssetIfDirty(armor);
            foreach (TerrainKind kind in new[] { TerrainKind.Ground, TerrainKind.LowObstacle, TerrainKind.Wall })
            {
                MechWorldTileAuthoring.Build("Urban", kind, false);
                MechWorldTileAuthoring.Build("Urban", kind, true);
                foreach (string shape in new[] { "Single", "Domino", "L3", "Plus5" })
                {
                    BuildStamp("Urban", kind, shape);
                }
            }

            // Keep the player's painted cells and gameplay layout intact.
            FieldDefinition field = AssetDatabase.LoadAssetAtPath<FieldDefinition>(GameDefinitions.MechWorldDataRoot + "Fields/Urban.asset");
            field.Appearance.ContinuousGround = true;
            field.Appearance.Deck = ContinuousUrbanDeck();
            field.Appearance.NeutralDeck = field.Appearance.Deck;
            EditorUtility.SetDirty(field);
            AssetDatabase.SaveAssetIfDirty(field);
        }

        private static Mesh ContinuousUrbanDeck()
        {
            string path = GameDefinitions.MechWorldArtRoot + "Meshes/UrbanContinuousDeck.asset";
            Mesh mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (mesh == null)
            {
                mesh = new Mesh();
                AssetDatabase.CreateAsset(mesh, path);
            }

            mesh.Clear();
            mesh.name = "Continuous Urban ground";
            mesh.vertices = new[] { new Vector3(-0.5f, 0, -0.5f), new Vector3(0.5f, 0, -0.5f),
                new Vector3(0.5f, 0, 0.5f), new Vector3(-0.5f, 0, 0.5f) };
            mesh.normals = new[] { Vector3.up, Vector3.up, Vector3.up, Vector3.up };
            mesh.tangents = Enumerable.Repeat(new Vector4(1, 0, 0, -1), 4).ToArray();
            mesh.uv = new[] { Vector2.zero, Vector2.right, Vector2.one, Vector2.up };
            mesh.triangles = new[] { 0, 2, 1, 0, 3, 2 };
            mesh.RecalculateBounds();
            EditorUtility.SetDirty(mesh);
            AssetDatabase.SaveAssetIfDirty(mesh);
            return mesh;
        }

        [MenuItem("TurnZero/Mech World/Build all environments and props")]
        public static void Build()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                throw new InvalidOperationException("Stop Play mode before building environment assets.");
            }

            foreach (string folder in new[] { "Materials", "Meshes", "Prefabs/Tiles", "Prefabs/Props", "Prefabs/Backdrops", "Prefabs/Palettes" })
            {
                Directory.CreateDirectory(GameDefinitions.MechWorldArtRoot + folder);
            }

            foreach (string folder in new[] { "Fields", "Stamps", "Brushes", "Environments" })
            {
                Directory.CreateDirectory(GameDefinitions.MechWorldDataRoot + folder);
            }

            AssetDatabase.Refresh();
            MechWorldMaterials.Build();
            BattleConfiguration configuration = AssetDatabase.LoadAssetAtPath<BattleConfiguration>(GameDefinitions.BattleConfigurationPath);
            MechWorldMaterials.TuneMechs(configuration);
            MechWorldPropAuthoring.Build();
            foreach (string theme in Themes)
            {
                BuildTheme(theme, configuration);
            }

            ConfigureCamera();
            EditorUtility.SetDirty(configuration);
            AssetDatabase.SaveAssetIfDirty(configuration);
            LocalSceneAuthoring.UpdateLobbyFields(configuration);
        }

        private static void BuildTheme(string theme, BattleConfiguration configuration)
        {
            foreach (TerrainKind kind in new[] { TerrainKind.Ground, TerrainKind.LowObstacle, TerrainKind.Wall })
            {
                MechWorldTileAuthoring.Build(theme, kind, false);
                MechWorldTileAuthoring.Build(theme, kind, true);
                foreach (string shape in new[] { "Single", "Domino", "L3", "Plus5" })
                {
                    BuildStamp(theme, kind, shape);
                }
            }

            FieldEnvironmentProfile profile = MechWorldProfileAuthoring.Build(theme);
            GameObject backdrop = MechWorldBackdropAuthoring.Build(theme, profile);
            string path = GameDefinitions.MechWorldDataRoot + "Fields/" + theme + ".asset";
            FieldDefinition field = AssetDatabase.LoadAssetAtPath<FieldDefinition>(path);
            if (field == null)
            {
                field = ScriptableObject.CreateInstance<FieldDefinition>();
                AssetDatabase.CreateAsset(field, path);
            }

            field.DisplayName = theme == "Urban" ? "Ironworks District" : theme == "Station" ? "Orbital Foundry" :
                theme == "Desert" ? "Rustwind Basin" : "Verdant Relay";
            field.LocalizationKey = "content.field.mech" + theme;
            Localize(field, theme);
            field.TileSpacing = 3;
            field.Ground = Color.white;
            field.Alternate = new Color(0.93f, 0.95f, 0.97f);
            field.Appearance = new FieldAppearance
            {
                Deck = theme == "Urban" ? ContinuousUrbanDeck() :
                    AssetDatabase.LoadAssetAtPath<Mesh>(GameDefinitions.MechWorldArtRoot + "Meshes/" + theme + "Floor.asset"),
                ContinuousGround = theme == "Urban",
                DeckMaterial = TileMaterial(theme),
                Wall = AssetDatabase.LoadAssetAtPath<GameObject>(GameDefinitions.MechWorldArtRoot + "Prefabs/Tiles/" + theme + "WallModel.prefab"),
                LowObstacle = AssetDatabase.LoadAssetAtPath<GameObject>(GameDefinitions.MechWorldArtRoot + "Prefabs/Tiles/" + theme + "CoverModel.prefab"),
                Backdrop = backdrop,
                UsePaintedModels = true,
                BaseModel = MechWorldPropAuthoring.Load("CommandFoundry"),
                Item = MechWorldPropAuthoring.Load("SalvageCrate"),
                Beacon = MechWorldPropAuthoring.Load("SensorMast"),
                PortalEntrance = MechWorldPropAuthoring.Load("PortalEntrance"),
                PortalExit = MechWorldPropAuthoring.Load("PortalExit"),
                PortalEntranceEffect = configuration.Effects.PortalEntrance,
                PortalExitEffect = configuration.Effects.PortalExit
            };
            TerrainStampBrush brush = Brush(theme, field);
            field.TerrainMap = BuildTerrain(theme, field, brush);
            BuildPalette(theme, brush);
            if (!configuration.Fields.Contains(field))
            {
                configuration.Fields = configuration.Fields.Append(field).ToArray();
            }

            configuration.CreateRules(Array.IndexOf(configuration.Fields, field));
            EditorUtility.SetDirty(field);
            AssetDatabase.SaveAssetIfDirty(field);
        }

        private static Material TileMaterial(string theme)
        {
            string name = theme == "Station" ? "Armor" : theme == "Urban" ? "Asphalt" : theme == "Desert" ? "Sand" : "Mud";
            return AssetDatabase.LoadAssetAtPath<Material>(GameDefinitions.MechWorldArtRoot + "Materials/" + name + ".mat");
        }

        private static void Localize(FieldDefinition field, string theme)
        {
            StringTableCollection collection = LocalizationEditorSettings.GetStringTableCollection("Content");
            foreach (string language in new[] { "ko", "en" })
            {
                StringTable table = (StringTable)collection.GetTable(language);
                string korean = theme == "Urban" ? "철공 지구" : theme == "Station" ? "궤도 주조소" :
                    theme == "Desert" ? "녹바람 분지" : "초록 중계지";
                table.AddEntry(field.LocalizationKey, language == "ko" ? korean : field.DisplayName);
                EditorUtility.SetDirty(table);
                AssetDatabase.SaveAssetIfDirty(table);
            }

            EditorUtility.SetDirty(collection.SharedData);
            AssetDatabase.SaveAssetIfDirty(collection.SharedData);
            using (StreamWriter writer = new StreamWriter(GameDefinitions.AssetRoot + "Localization/CSV/Content.csv", false, new System.Text.UTF8Encoding(true)))
            {
                Csv.Export(writer, collection, null);
            }
        }

        private static TerrainStampBrush Brush(string theme, FieldDefinition field)
        {
            string path = GameDefinitions.MechWorldDataRoot + "Brushes/" + theme + ".asset";
            TerrainStampBrush brush = AssetDatabase.LoadAssetAtPath<TerrainStampBrush>(path);
            if (brush == null)
            {
                brush = ScriptableObject.CreateInstance<TerrainStampBrush>();
                AssetDatabase.CreateAsset(brush, path);
            }

            brush.Stamp = Stamp(theme, TerrainKind.Wall, "L3");
            brush.GroundPrefab = Cell(theme, TerrainKind.Ground, false);
            brush.FieldSize = new Vector2Int(field.Width, field.HomeHeight * 2 + field.NeutralHeight);
            brush.QuarterTurns = 0;
            EditorUtility.SetDirty(brush);
            AssetDatabase.SaveAssetIfDirty(brush);
            return brush;
        }

        private static void BuildStamp(string theme, TerrainKind kind, string shape)
        {
            string path = GameDefinitions.MechWorldDataRoot + "Stamps/" + theme + "-" + kind + "-" + shape + ".asset";
            TerrainStampDefinition stamp = AssetDatabase.LoadAssetAtPath<TerrainStampDefinition>(path);
            if (stamp == null)
            {
                stamp = ScriptableObject.CreateInstance<TerrainStampDefinition>();
                AssetDatabase.CreateAsset(stamp, path);
            }

            stamp.DisplayName = theme + " " + kind + " " + shape;
            stamp.AssetId = (theme + "." + kind + "." + shape).ToLowerInvariant();
            stamp.Kind = kind;
            stamp.Cells = shape == "Single" ? new[] { Vector2Int.zero } : shape == "Domino"
                ? new[] { Vector2Int.zero, Vector2Int.right } : shape == "L3"
                ? new[] { Vector2Int.zero, Vector2Int.right, Vector2Int.up }
                : new[] { Vector2Int.zero, Vector2Int.right, Vector2Int.left, Vector2Int.up, Vector2Int.down };
            string model = theme + (kind == TerrainKind.LowObstacle ? "Cover" : kind.ToString()) + shape;
            stamp.CellPrefabs = shape == "Single"
                ? new[] { Cell(theme, kind, false) }
                : Enumerable.Range(0, stamp.Cells.Length).Select(index =>
                    MechWorldTileAuthoring.Build(theme, kind, false, model + "Cell" + index)).ToArray();
            stamp.CompleteModel = shape == "Single" ? null : CompleteModel(model);
            stamp.Validate();
            EditorUtility.SetDirty(stamp);
            AssetDatabase.SaveAssetIfDirty(stamp);
        }

        private static GameObject CompleteModel(string model)
        {
            Scene scene = EditorSceneManager.NewPreviewScene();
            try
            {
                GameObject root = new GameObject(model);
                SceneManager.MoveGameObjectToScene(root, scene);
                MechWorldMaterials.Instantiate(model, root.transform, true);
                return PrefabUtility.SaveAsPrefabAsset(root, GameDefinitions.MechWorldArtRoot + "Prefabs/Tiles/" + model + "Complete.prefab");
            }
            finally
            {
                EditorSceneManager.ClosePreviewScene(scene);
            }
        }

        public static TerrainStampDefinition Stamp(string theme, TerrainKind kind, string shape)
        {
            return AssetDatabase.LoadAssetAtPath<TerrainStampDefinition>(
                GameDefinitions.MechWorldDataRoot + "Stamps/" + theme + "-" + kind + "-" + shape + ".asset");
        }

        public static GameObject Cell(string theme, TerrainKind kind, bool alternate)
        {
            return AssetDatabase.LoadAssetAtPath<GameObject>(GameDefinitions.MechWorldArtRoot + "Prefabs/Tiles/" + theme + kind + (alternate ? "B" : "") + ".prefab");
        }

        private static Tilemap BuildTerrain(string theme, FieldDefinition field, TerrainStampBrush preset)
        {
            string path = GameDefinitions.MechWorldArtRoot + "Prefabs/" + theme + "Terrain.prefab";
            Scene scene = EditorSceneManager.NewPreviewScene();
            TerrainStampBrush brush = Object.Instantiate(preset);
            try
            {
                GameObject root = new GameObject(theme + " terrain", typeof(Grid));
                SceneManager.MoveGameObjectToScene(root, scene);
                Grid grid = root.GetComponent<Grid>();
                grid.cellSize = new Vector3(3, 3, 1);
                grid.cellSwizzle = GridLayout.CellSwizzle.XZY;
                GameObject layer = new GameObject("Terrain", typeof(Tilemap));
                layer.transform.SetParent(root.transform, false);
                Tilemap terrain = layer.GetComponent<Tilemap>();
                terrain.orientation = Tilemap.Orientation.XZ;
                for (int y = 0; y < brush.FieldSize.y; y++)
                {
                    for (int x = 0; x < brush.FieldSize.x; x++)
                    {
                        GameObject cell = (GameObject)PrefabUtility.InstantiatePrefab(Cell(theme, TerrainKind.Ground, (x + y * 3) % 7 == 0), layer.transform);
                        cell.transform.position = terrain.GetCellCenterWorld(new Vector3Int(x, y, 0));
                        int rotation = unchecked((x * 73856093 ^ y * 19349663 ^ Array.IndexOf(Themes, theme) * 83492791) & 3);
                        cell.transform.localRotation = Quaternion.Euler(0, rotation * 90, 0);
                    }
                }

                int variant = Array.IndexOf(Themes, theme);
                for (int half = 0; half < 2; half++)
                {
                    foreach (Vector2Int origin in new[] { new Vector2Int(4, 5), new Vector2Int(13, 9), new Vector2Int(7, 12) })
                    {
                        Vector3Int anchor = new Vector3Int(origin.x, origin.y, 0);
                        if (variant == 3)
                        {
                            anchor.x += 1;
                        }

                        if (half == 1)
                        {
                            anchor = new Vector3Int(brush.FieldSize.x - 1 - anchor.x, brush.FieldSize.y - 1 - anchor.y, 0);
                        }

                        int cluster = origin.x % 3;
                        brush.QuarterTurns = (variant + cluster + half * 2) % 4;
                        brush.Stamp = Stamp(theme, TerrainKind.Wall, cluster == 0 ? "Domino" : variant % 2 == 0 ? "L3" : "Plus5");
                        brush.Paint(grid, layer, anchor);
                    }

                    foreach (Vector2Int origin in new[] { new Vector2Int(2, 8), new Vector2Int(10, 4), new Vector2Int(15, 13) })
                    {
                        Vector3Int anchor = new Vector3Int(origin.x, origin.y, 0);
                        if (half == 1)
                        {
                            anchor = new Vector3Int(brush.FieldSize.x - 1 - anchor.x, brush.FieldSize.y - 1 - anchor.y, 0);
                        }

                        brush.QuarterTurns = half * 2;
                        brush.Stamp = Stamp(theme, TerrainKind.LowObstacle, "Domino");
                        brush.Paint(grid, layer, anchor);
                    }
                }

                GameObject saved = PrefabUtility.SaveAsPrefabAsset(root, path);
                return saved.GetComponentInChildren<Tilemap>();
            }
            finally
            {
                Object.DestroyImmediate(brush);
                EditorSceneManager.ClosePreviewScene(scene);
            }
        }

        private static void BuildPalette(string theme, TerrainStampBrush preset)
        {
            Scene scene = EditorSceneManager.NewPreviewScene();
            TerrainStampBrush brush = Object.Instantiate(preset);
            try
            {
                GameObject root = new GameObject(theme + "Palette", typeof(Grid));
                SceneManager.MoveGameObjectToScene(root, scene);
                Grid grid = root.GetComponent<Grid>();
                grid.cellSize = new Vector3(3, 3, 1);
                grid.cellSwizzle = GridLayout.CellSwizzle.XZY;
                GameObject layer = new GameObject("Terrain stamps", typeof(Tilemap));
                layer.transform.SetParent(root.transform, false);
                layer.GetComponent<Tilemap>().orientation = Tilemap.Orientation.XZ;
                TerrainKind[] kinds = { TerrainKind.Ground, TerrainKind.LowObstacle, TerrainKind.Wall };
                string[] shapes = { "Single", "Domino", "L3", "Plus5" };
                for (int row = 0; row < kinds.Length; row++)
                {
                    for (int column = 0; column < shapes.Length; column++)
                    {
                        brush.Stamp = Stamp(theme, kinds[row], shapes[column]);
                        brush.QuarterTurns = 0;
                        brush.Paint(grid, layer, new Vector3Int(2 + column * 4, 2 + row * 5, 0));
                    }
                }

                string path = GameDefinitions.MechWorldArtRoot + "Prefabs/Palettes/" + theme + ".prefab";
                PrefabUtility.SaveAsPrefabAsset(root, path);
                if (AssetDatabase.LoadAssetAtPath<GridPalette>(path) == null)
                {
                    GridPalette palette = ScriptableObject.CreateInstance<GridPalette>();
                    palette.name = "Palette Settings";
                    palette.cellSizing = GridPalette.CellSizing.Manual;
                    AssetDatabase.AddObjectToAsset(palette, path);
                    AssetDatabase.SaveAssetIfDirty(palette);
                }
            }
            finally
            {
                Object.DestroyImmediate(brush);
                EditorSceneManager.ClosePreviewScene(scene);
            }
        }

        private static void ConfigureCamera()
        {
            string path = GameDefinitions.AssetRoot + "Prefabs/LocalBattleSession.prefab";
            GameObject root = PrefabUtility.LoadPrefabContents(path);
            try
            {
                Camera camera = root.GetComponentInChildren<LocalBattleCamera>(true).GetComponent<Camera>();
                camera.allowHDR = true;
                UniversalAdditionalCameraData data = camera.GetUniversalAdditionalCameraData();
                data.renderPostProcessing = true;
                data.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
                data.antialiasingQuality = AntialiasingQuality.High;
                PrefabUtility.SaveAsPrefabAsset(root, path);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }
    }
}
