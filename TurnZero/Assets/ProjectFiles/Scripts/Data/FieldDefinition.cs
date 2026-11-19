using System;
using System.Collections.Generic;
using UnityEngine;

namespace TurnZero
{
    [CreateAssetMenu(menuName = "TurnZero/Field")]
    public sealed class FieldDefinition : ScriptableObject
    {
        public string DisplayName = "Stone courtyard";
        public int Width = GameDefinitions.DefaultFieldWidth;
        public int HomeHeight = GameDefinitions.DefaultHomeHeight;
        public int NeutralHeight = GameDefinitions.DefaultNeutralHeight;
        public float TileSpacing = 3;
        public Color Ground = new Color(0.17f, 0.22f, 0.26f);
        public Color Alternate = new Color(0.20f, 0.26f, 0.29f);
        [Tooltip("Optional home tile colors, row-major. 0 = ground, 1 = alternate.")]
        public int[] HomeTiles = Array.Empty<int>();
        [Tooltip("Full battlefield from the bottom row up. . = ground, o = low obstacle, # = wall.")]
        public string[] TerrainRows = Array.Empty<string>();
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

            ReadLegacyTerrain(rules, obstacles, walls);

            rules.LowObstacles = obstacles.ToArray();
            rules.Walls = walls.ToArray();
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
