using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace TurnZero
{
    [CreateAssetMenu(menuName = "TurnZero/Field")]
    public sealed class FieldDefinition : ScriptableObject
    {
        public string DisplayName = "Stone courtyard";
        public string LocalizationKey;
        public int Width = GameDefinitions.DefaultFieldWidth;
        public int HomeHeight = GameDefinitions.DefaultHomeHeight;
        public int NeutralHeight = GameDefinitions.DefaultNeutralHeight;
        public float TileSpacing = 3;
        public Color Ground = new Color(0.17f, 0.22f, 0.26f);
        public Color Alternate = new Color(0.20f, 0.26f, 0.29f);
        [Tooltip("Optional home tile colors, row-major. 0 = ground, 1 = alternate.")]
        public int[] HomeTiles = Array.Empty<int>();
        [Tooltip("3D tile prefabs painted with GameObject Brush. Empty cells inside the field are ground.")]
        public Tilemap TerrainMap;
        [SerializeField, HideInInspector]
        private string[] TerrainRows = Array.Empty<string>();
        public FieldAppearance Appearance = new FieldAppearance();

        public Color TileColor(int x, int y)
        {
            int index = y * Width + x;
            bool alternate = HomeTiles != null && index < HomeTiles.Length && HomeTiles[index] == 1;

            return alternate || (x + y) % 2 == 0 ? Alternate : Ground;
        }

        internal void ApplyTerrain(GameRules rules)
        {
            List<GridCell> obstacles = new List<GridCell>();
            List<GridCell> walls = new List<GridCell>();

            if (TerrainMap != null)
            {
                ReadTerrainMap(rules, obstacles, walls);
            }
            else
            {
                ReadLegacyTerrain(rules, obstacles, walls);
            }

            rules.LowObstacles = obstacles.ToArray();
            rules.Walls = walls.ToArray();
        }

        private void ReadTerrainMap(GameRules rules, List<GridCell> obstacles, List<GridCell> walls)
        {
            if (TerrainMap.GetUsedTilesCount() != 0)
            {
                throw new InvalidOperationException($"{DisplayName} must use 3D tile prefabs painted with GameObject Brush.");
            }

            FieldTerrainCell[] cells = TerrainMap.GetComponentsInChildren<FieldTerrainCell>(true);
            if (TerrainMap.transform.childCount != cells.Length)
            {
                throw new InvalidOperationException($"{DisplayName} needs one FieldTerrainCell on each painted prefab.");
            }

            HashSet<GridCell> occupied = new HashSet<GridCell>();
            foreach (FieldTerrainCell tile in cells)
            {
                Vector3 position = tile.transform.localPosition;
                GridCell cell = CellOf(tile);

                if (!rules.Contains(cell) || !occupied.Add(cell))
                {
                    throw new InvalidOperationException($"{DisplayName} has duplicate or out-of-bounds terrain at {position}.");
                }

                Vector3 center = new Vector3((cell.X + 0.5f) * TileSpacing, 0, (cell.Y + 0.5f) * TileSpacing);
                if (tile.transform.parent != TerrainMap.transform || (position - center).sqrMagnitude > 0.0001f)
                {
                    throw new InvalidOperationException($"{DisplayName} terrain at {position} must be centered on its Tilemap cell.");
                }

                switch (tile.Kind)
                {
                    case TerrainKind.Ground:
                        break;
                    case TerrainKind.LowObstacle:
                        obstacles.Add(cell);
                        break;
                    case TerrainKind.Wall:
                        walls.Add(cell);
                        break;
                    default:
                        throw new InvalidOperationException($"{DisplayName} has an unknown terrain type at {cell}.");
                }
            }

            obstacles.Sort(CompareCells);
            walls.Sort(CompareCells);
        }

        public GridCell CellOf(FieldTerrainCell tile)
        {
            Vector3 position = tile.transform.localPosition;
            return new GridCell(
                Mathf.RoundToInt(position.x / TileSpacing - 0.5f),
                Mathf.RoundToInt(position.z / TileSpacing - 0.5f));
        }

        private static int CompareCells(GridCell left, GridCell right)
        {
            int row = left.Y.CompareTo(right.Y);
            return row == 0 ? left.X.CompareTo(right.X) : row;
        }

        private void ReadLegacyTerrain(GameRules rules, List<GridCell> obstacles, List<GridCell> walls)
        {
            if (TerrainRows == null || TerrainRows.Length == 0)
            {
                return;
            }

            if (TerrainRows.Length != rules.Height)
            {
                throw new InvalidOperationException($"{DisplayName} needs {rules.Height} terrain rows.");
            }

            for (int y = 0; y < TerrainRows.Length; y++)
            {
                string row = TerrainRows[y];
                if (row == null || row.Length != rules.Width)
                {
                    throw new InvalidOperationException($"{DisplayName} terrain row {y + 1} needs {rules.Width} tiles.");
                }

                for (int x = 0; x < row.Length; x++)
                {
                    switch (row[x])
                    {
                        case '.':
                            break;
                        case 'o':
                            obstacles.Add(new GridCell(x, y));
                            break;
                        case '#':
                            walls.Add(new GridCell(x, y));
                            break;
                        default:
                            throw new InvalidOperationException($"{DisplayName} has an unknown terrain symbol at ({x}, {y}).");
                    }
                }
            }
        }
    }
}
