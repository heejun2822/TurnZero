using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace TurnZero
{
    public sealed class LocalFieldMap : MonoBehaviour
    {
        [SerializeField]
        private FieldDefinition definition;
        [SerializeField]
        private Tilemap alliedField;
        [SerializeField]
        private Tilemap neutralField;
        [SerializeField]
        private Tilemap enemyField;

        private GameObject backdropPrefab;
        private GameObject backdrop;

        public Tilemap AlliedField => alliedField;
        public Tilemap NeutralField => neutralField;
        public Tilemap EnemyField => enemyField;
        public Tilemap[] Fields => new[] { alliedField, neutralField, enemyField };
        public LocalTileView[] Tiles => Fields.SelectMany(f => f.GetComponentsInChildren<LocalTileView>(true)).ToArray();
        public float Spacing => alliedField.layoutGrid.cellSize.x;

        public Vector3 Position(GridCell cell)
        {
            return alliedField.GetCellCenterWorld(new Vector3Int(cell.X, cell.Y, 0));
        }

        public GridCell WorldToCell(Vector3 point)
        {
            Vector3Int cell = alliedField.WorldToCell(point);

            return new GridCell(cell.x, cell.y);
        }

        public Tilemap FieldFor(GridCell cell)
        {
            return cell.Y < definition.HomeHeight
                ? alliedField
                : cell.Y < definition.HomeHeight + definition.NeutralHeight ? neutralField : enemyField;
        }

        public void SetBackdrop(GameObject prefab)
        {
            if (backdropPrefab == prefab)
            {
                return;
            }

            if (backdrop != null)
            {
                backdrop.SetActive(false);
                Destroy(backdrop);
            }

            backdropPrefab = prefab;
            backdrop = prefab != null ? Instantiate(prefab, transform, false) : null;
        }

        public LocalTileView[] ApplyTerrain(FieldDefinition field)
        {
            Dictionary<GridCell, LocalTileView> cells = new Dictionary<GridCell, LocalTileView>();
            foreach (LocalTileView tile in Tiles)
            {
                tile.UseFieldAppearance();
                cells.Add(tile.Cell, tile);
            }

            if (field.TerrainMap == null || field.Appearance != null && !field.Appearance.UsePaintedModels)
            {
                return cells.Values.ToArray();
            }

            GameObject retired = new GameObject("Previous field tiles");
            retired.transform.SetParent(transform, false);

            foreach (FieldTerrainCell source in field.TerrainMap.GetComponentsInChildren<FieldTerrainCell>(true))
            {
                if (source.GetComponent<LocalTileView>() == null)
                {
                    continue;
                }

                GridCell cell = field.CellOf(source);
                LocalTileView previous = cells[cell];
                previous.gameObject.SetActive(false);
                previous.transform.SetParent(retired.transform, true);
                GameObject painted = Instantiate(source.gameObject, FieldFor(cell).transform, false);
                painted.name = source.name;
                painted.transform.position = Position(cell);
                cells[cell] = painted.GetComponent<LocalTileView>();
            }

            if (Application.isPlaying)
            {
                Destroy(retired);
            }
            else
            {
                DestroyImmediate(retired);
            }

            return cells.Values.ToArray();
        }

        public string LayoutError()
        {
            if (definition == null || Fields.Any(f => f == null || f.layoutGrid == null))
            {
                return "Assign a field definition and three Tilemaps.";
            }

            if (Fields.Any(f => f.layoutGrid != alliedField.layoutGrid))
            {
                return "Field Tilemaps must share one Grid.";
            }

            Grid grid = alliedField.layoutGrid;

            if (grid.cellSwizzle != GridLayout.CellSwizzle.XZY ||
                (grid.cellSize - new Vector3(definition.TileSpacing, definition.TileSpacing, 1)).sqrMagnitude > 0.0001f)
            {
                return "Use an XZY Grid with the field definition's tile spacing.";
            }

            int height = definition.HomeHeight * 2 + definition.NeutralHeight;
            LocalTileView[] tiles = Tiles;

            if (tiles.Length != definition.Width * height || Fields.Sum(f => f.transform.childCount) != tiles.Length)
            {
                return "Fill every cell with one floor prefab using GameObject Brush.";
            }

            HashSet<GridCell> cells = new HashSet<GridCell>();

            foreach (LocalTileView tile in tiles)
            {
                GridCell cell = tile.Cell;

                if (cell.X < 0 || cell.X >= definition.Width || cell.Y < 0 || cell.Y >= height || !cells.Add(cell))
                {
                    return "The field contains duplicate or out-of-bounds tiles.";
                }

                if (tile.transform.parent != FieldFor(cell).transform ||
                    (tile.transform.position - Position(cell)).sqrMagnitude > 0.0001f)
                {
                    return $"Tile {cell} is off its field Grid. Paint at Z = 0.";
                }
            }

            if (Fields.Any(f => f.GetUsedTilesCount() != 0))
            {
                return "Use GameObject Brush for 3D floor prefabs.";
            }

            return null;
        }
    }
}
