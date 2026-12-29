using System.Collections.Generic;
using System.Linq;
using System;
using UnityEditor.Tilemaps;
using UnityEditor;
using UnityEngine.Tilemaps;
using UnityEngine;

namespace TurnZero.Editor
{
    internal static class LocalFieldMapBuilder
    {
        internal static void UpdateGeometry(LocalFieldMap map)
        {
            FieldDefinition field = (FieldDefinition)new SerializedObject(map).FindProperty("definition").objectReferenceValue;
            LocalTileView[] tiles = map.Tiles;
            GridCell[] cells = Array.ConvertAll(tiles, tile => tile.Cell);
            Grid grid = map.AlliedField.layoutGrid;
            int height = field.HomeHeight * 2 + field.NeutralHeight;
            float spacing = field.TileSpacing;
            for (int i = 0; i < cells.Length; i++)
            {
                GridCell cell = cells[i];
                if (cell.X < 0 || cell.X >= field.Width || cell.Y < 0 || cell.Y >= height)
                {
                    throw new InvalidOperationException($"Remove floor {cell} before shrinking the field.");
                }
            }

            map.name = $"Field / {field.Width} x {height}";
            grid.cellSize = new Vector3(spacing, spacing, 1);
            grid.transform.localPosition = new Vector3(-field.Width * spacing / 2, 0, -height * spacing / 2);

            for (int i = 0; i < tiles.Length; i++)
            {
                Transform tile = tiles[i].transform;
                Transform layer = map.FieldFor(cells[i]).transform;
                if (tile.parent != layer)
                {
                    tile.SetParent(layer, true);
                }

                PositionFloor(tile, map.Position(cells[i]), spacing);
            }

            HashSet<GridCell> existing = new HashSet<GridCell>(cells);
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(GameDefinitions.AssetRoot + "Prefabs/World/Tile.prefab");

            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < field.Width; x++)
                {
                    GridCell cell = new GridCell(x, y);
                    if (existing.Contains(cell))
                    {
                        continue;
                    }

                    GameObject floor = (GameObject)PrefabUtility.InstantiatePrefab(prefab, map.FieldFor(cell).transform);
                    PositionFloor(floor.transform, map.Position(cell), spacing);
                }
            }

            Transform[] boundaries = map.transform.GetComponentsInChildren<Transform>()
                .Where(part => part.name == "Field boundary").OrderBy(part => part.localPosition.z).ToArray();

            for (int i = 0; i < boundaries.Length; i++)
            {
                int row = field.HomeHeight + i * field.NeutralHeight;
                boundaries[i].localPosition = new Vector3(0, 0.01f, (row - height * 0.5f) * spacing);
                boundaries[i].localScale = new Vector3(field.Width * spacing, 0.025f, 0.045f);
                LocalBattleReadabilityAuthoring.ConfigureBoundary(boundaries[i].gameObject);
            }
        }

        private static void PositionFloor(Transform tile, Vector3 position, float spacing)
        {
            tile.position = position;
            tile.Find("Surface").localScale = new Vector3(spacing - 0.2f, 0.16f, spacing - 0.2f);
            tile.Find("Range outline").localScale = new Vector3(spacing - 0.06f, 0.08f, spacing - 0.06f);
        }

        public static LocalFieldMap Build(GameObject board, GameObject tilePrefab, FieldDefinition field, GameRules rules)
        {
            Grid grid = new GameObject("Field Grid", typeof(Grid)).GetComponent<Grid>();

            grid.transform.SetParent(board.transform, false);
            float spacing = field.TileSpacing;

            grid.transform.localPosition = new Vector3(-rules.Width * spacing / 2, 0, -rules.Height * spacing / 2);

            grid.cellSize = new Vector3(spacing, spacing, 1);
            grid.cellSwizzle = GridLayout.CellSwizzle.XZY;

            Tilemap allied = FieldLayer(grid, "Allied Field");
            Tilemap neutral = FieldLayer(grid, "Neutral Field");
            Tilemap enemy = FieldLayer(grid, "Enemy Field");
            LocalFieldMap map = board.GetComponent<LocalFieldMap>();

            LocalPlaytestBuilder.Wire(
                map,
                ("definition", field),
                ("alliedField", allied),
                ("neutralField", neutral),
                ("enemyField", enemy));
            GameObjectBrush brush = AssetDatabase.LoadAssetAtPath<GameObjectBrush>(GameDefinitions.FieldBrushPath);

            if (brush == null)
            {
                brush = ScriptableObject.CreateInstance<GameObjectBrush>();
                AssetDatabase.CreateAsset(brush, GameDefinitions.FieldBrushPath);
            }

            // Keep the shared brush empty; a temporary brush paints the authored scene and palette.
            GameObjectBrush painter = ScriptableObject.CreateInstance<GameObjectBrush>();

            try
            {
                painter.SetGameObject(Vector3Int.zero, tilePrefab);

                for (int y = 0; y < rules.Height; y++)
                {
                    for (int x = 0; x < rules.Width; x++)
                    {
                        Tilemap layer = map.FieldFor(new GridCell(x, y));

                        painter.Paint(layer, layer.gameObject, new Vector3Int(x, y, 0));
                    }
                }

                if (AssetDatabase.LoadAssetAtPath<GameObject>(GameDefinitions.FieldPalettePath) == null)
                {
                    GameObject palette = new GameObject("Local field tiles", typeof(Grid));

                    try
                    {
                        Grid paletteGrid = palette.GetComponent<Grid>();

                        paletteGrid.cellSize = grid.cellSize;
                        paletteGrid.cellSwizzle = grid.cellSwizzle;

                        Tilemap layer = FieldLayer(paletteGrid, "Floor prefabs");

                        painter.Paint(layer, layer.gameObject, Vector3Int.zero);
                        PrefabUtility.SaveAsPrefabAsset(palette, GameDefinitions.FieldPalettePath);
                    }
                    finally
                    {
                        UnityEngine.Object.DestroyImmediate(palette);
                    }
                }

                if (AssetDatabase.LoadAssetAtPath<GridPalette>(GameDefinitions.FieldPalettePath) == null)
                {
                    GridPalette settings = ScriptableObject.CreateInstance<GridPalette>();

                    settings.name = "Palette Settings";
                    settings.cellSizing = GridPalette.CellSizing.Manual;

                    AssetDatabase.AddObjectToAsset(settings, GameDefinitions.FieldPalettePath);
                }
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(painter);
            }

            string error = map.LayoutError();

            if (error != null)
            {
                throw new System.InvalidOperationException(error);
            }

            return map;
        }

        private static Tilemap FieldLayer(Grid grid, string name)
        {
            Tilemap layer = new GameObject(name, typeof(Tilemap), typeof(TilemapRenderer)).GetComponent<Tilemap>();

            layer.transform.SetParent(grid.transform, false);
            layer.orientation = Tilemap.Orientation.XZ;

            layer.tileAnchor = new Vector3(0.5f, 0.5f, 0);
            layer.GetComponent<TilemapRenderer>().enabled = false;

            return layer;
        }
    }
}
