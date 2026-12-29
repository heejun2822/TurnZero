using System.IO;
using UnityEditor.SceneManagement;
using UnityEditor.Tilemaps;
using UnityEditor;
using UnityEngine.Tilemaps;
using UnityEngine;

namespace TurnZero.Editor
{
    public static class LocalFieldMapAuthoring
    {
        public static void OpenPalette(Tilemap target)
        {
            GameObjectBrush brush = AssetDatabase.LoadAssetAtPath<GameObjectBrush>(GameDefinitions.FieldBrushPath);
            OpenPalette(target, brush);
        }

        public static void OpenTerrainPalette(FieldDefinition field)
        {
            string path = AssetDatabase.GetAssetPath(field.TerrainMap);
            PrefabStage stage = PrefabStageUtility.OpenPrefab(path);
            if (stage == null)
            {
                return;
            }

            Tilemap terrain = stage.prefabContentsRoot.GetComponentInChildren<Tilemap>();
            GridBrushBase brush = AssetDatabase.LoadAssetAtPath<GameObjectBrush>(GameDefinitions.FieldBrushPath);
            string palette = AssetDatabase.GetAssetPath(field) == GameDefinitions.FoundryFieldPath
                ? GameDefinitions.FoundryPalettePath : GameDefinitions.FieldPalettePath;
            if (AssetDatabase.GetAssetPath(field).StartsWith(GameDefinitions.MechWorldDataRoot))
            {
                string theme = Path.GetFileNameWithoutExtension(AssetDatabase.GetAssetPath(field));
                TerrainStampBrush stampBrush = AssetDatabase.LoadAssetAtPath<TerrainStampBrush>(GameDefinitions.MechWorldDataRoot + "Brushes/" + theme + ".asset");
                stampBrush.FieldSize = new Vector2Int(field.Width, field.HomeHeight * 2 + field.NeutralHeight);
                brush = stampBrush;
                palette = GameDefinitions.MechWorldArtRoot + "Prefabs/Palettes/" + theme + ".prefab";
            }

            OpenPalette(terrain, brush, palette);

            SceneView scene = SceneView.lastActiveSceneView;
            if (scene != null)
            {
                int height = field.HomeHeight * 2 + field.NeutralHeight;
                Vector3 first = terrain.GetCellCenterWorld(Vector3Int.zero);
                Vector3 last = terrain.GetCellCenterWorld(new Vector3Int(field.Width - 1, height - 1, 0));
                scene.in2DMode = false;
                scene.LookAt((first + last) * 0.5f, Quaternion.Euler(60, 0, 0), height * field.TileSpacing * 0.6f, true);
            }
        }

        private static void OpenPalette(Tilemap target, GridBrushBase brush, string palette = GameDefinitions.FieldPalettePath)
        {
            EditorApplication.ExecuteMenuItem("Window/2D/Tile Palette");
            GridPaintingState.gridBrush = brush;
            GridPaintingState.palette = AssetDatabase.LoadAssetAtPath<GameObject>(palette);
            Selection.activeGameObject = target.gameObject;
            GridPaintingState.scenePaintTarget = target.gameObject;
        }
    }
}
