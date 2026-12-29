using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace TurnZero.Editor
{
    [CreateAssetMenu(menuName = "TurnZero/Terrain stamp brush")]
    [CustomGridBrush(false, true, false, "TurnZero Terrain Stamp")]
    public sealed class TerrainStampBrush : GridBrushBase
    {
        public TerrainStampDefinition Stamp;
        public GameObject GroundPrefab;
        public Vector2Int FieldSize = new Vector2Int(
            GameDefinitions.DefaultFieldWidth,
            GameDefinitions.DefaultHomeHeight * 2 + GameDefinitions.DefaultNeutralHeight);
        [Range(0, 3)]
        public int QuarterTurns;

        public Vector3Int[] Footprint(Vector3Int anchor)
        {
            Stamp.Validate();
            Vector3Int[] result = new Vector3Int[Stamp.Cells.Length];
            for (int index = 0; index < result.Length; index++)
            {
                Vector2Int offset = Stamp.Cells[index];
                for (int turn = 0; turn < (QuarterTurns % 4 + 4) % 4; turn++)
                {
                    offset = new Vector2Int(offset.y, -offset.x);
                }

                result[index] = anchor + new Vector3Int(offset.x, offset.y, 0);
            }

            return result;
        }

        public bool CanPlace(Vector3Int anchor)
        {
            foreach (Vector3Int cell in Footprint(anchor))
            {
                if (cell.x < 0 || cell.y < 0 || cell.x >= FieldSize.x || cell.y >= FieldSize.y || cell.z != 0)
                {
                    return false;
                }
            }

            return true;
        }

        public override void Paint(GridLayout gridLayout, GameObject brushTarget, Vector3Int position)
        {
            Tilemap terrain = brushTarget != null ? brushTarget.GetComponent<Tilemap>() : null;
            if (terrain == null || Stamp == null || GroundPrefab == null || !CanPlace(position))
            {
                return;
            }

            Undo.IncrementCurrentGroup();
            int undoGroup = Undo.GetCurrentGroup();
            Undo.SetCurrentGroupName("Paint terrain stamp");
            Vector3Int[] footprint = Footprint(position);
            HashSet<Vector3Int> replaced = new HashSet<Vector3Int>(footprint);
            Clear(terrain, replaced, replaced);
            string groupId = Guid.NewGuid().ToString("N");
            for (int index = 0; index < footprint.Length; index++)
            {
                GameObject cell = Place(terrain, footprint[index], Stamp.CellPrefabs[index], QuarterTurns);
                FieldStampCell owner = Undo.AddComponent<FieldStampCell>(cell);
                owner.GroupId = groupId;
                owner.Definition = Stamp;
                owner.QuarterTurns = QuarterTurns;
                owner.Anchor = new Vector2Int(position.x, position.y);
            }

            Undo.CollapseUndoOperations(undoGroup);
        }

        public override void Erase(GridLayout gridLayout, GameObject brushTarget, Vector3Int position)
        {
            Tilemap terrain = brushTarget != null ? brushTarget.GetComponent<Tilemap>() : null;
            if (terrain == null || GroundPrefab == null)
            {
                return;
            }

            Undo.IncrementCurrentGroup();
            int undoGroup = Undo.GetCurrentGroup();
            Undo.SetCurrentGroupName("Erase terrain stamp");
            Clear(terrain, new HashSet<Vector3Int> { position }, new HashSet<Vector3Int>());
            Undo.CollapseUndoOperations(undoGroup);
        }

        public override void Rotate(RotationDirection direction, GridLayout.CellLayout layout)
        {
            QuarterTurns = (QuarterTurns + (direction == RotationDirection.Clockwise ? 1 : 3)) % 4;
        }

        public override void Pick(GridLayout gridLayout, GameObject brushTarget, BoundsInt position, Vector3Int pivot)
        {
            Tilemap terrain = brushTarget != null ? brushTarget.GetComponent<Tilemap>() : null;
            if (terrain == null)
            {
                return;
            }

            foreach (FieldStampCell owner in terrain.GetComponentsInChildren<FieldStampCell>(true))
            {
                if (terrain.WorldToCell(owner.transform.position) == position.min + pivot)
                {
                    Stamp = owner.Definition;
                    QuarterTurns = owner.QuarterTurns;
                    return;
                }
            }
        }

        private void Clear(Tilemap terrain, HashSet<Vector3Int> requested, HashSet<Vector3Int> replaced)
        {
            FieldTerrainCell[] existing = terrain.GetComponentsInChildren<FieldTerrainCell>(true);
            HashSet<string> groups = new HashSet<string>();
            foreach (FieldTerrainCell cell in existing)
            {
                FieldStampCell owner = cell.GetComponent<FieldStampCell>();
                if (requested.Contains(terrain.WorldToCell(cell.transform.position)) && owner != null && !string.IsNullOrEmpty(owner.GroupId))
                {
                    groups.Add(owner.GroupId);
                }
            }

            HashSet<Vector3Int> cleared = new HashSet<Vector3Int>();
            foreach (FieldTerrainCell cell in existing)
            {
                Vector3Int position = terrain.WorldToCell(cell.transform.position);
                FieldStampCell owner = cell.GetComponent<FieldStampCell>();
                if (requested.Contains(position) || owner != null && groups.Contains(owner.GroupId))
                {
                    cleared.Add(position);
                    Undo.DestroyObjectImmediate(cell.gameObject);
                }
            }

            foreach (Vector3Int position in cleared)
            {
                if (!replaced.Contains(position))
                {
                    Place(terrain, position, GroundPrefab, 0);
                }
            }
        }

        private static GameObject Place(Tilemap terrain, Vector3Int position, GameObject prefab, int turns)
        {
            GameObject instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab, terrain.transform);
            instance.transform.position = terrain.GetCellCenterWorld(position);
            instance.transform.localRotation = Quaternion.Euler(0, turns * 90, 0);
            Undo.RegisterCreatedObjectUndo(instance, "Paint terrain stamp");
            return instance;
        }
    }
}
