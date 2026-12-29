using System;
using System.Collections.Generic;
using UnityEngine;

namespace TurnZero
{
    [CreateAssetMenu(menuName = "TurnZero/Terrain stamp")]
    public sealed class TerrainStampDefinition : ScriptableObject
    {
        public string DisplayName;
        public string AssetId;
        public GameObject CompleteModel;
        public TerrainKind Kind;
        public Vector2Int[] Cells = { Vector2Int.zero };
        public GameObject[] CellPrefabs = Array.Empty<GameObject>();

        public void Validate()
        {
            if (Cells == null || Cells.Length == 0 || CellPrefabs == null || Cells.Length != CellPrefabs.Length)
            {
                throw new InvalidOperationException("A terrain stamp needs one prefab for each occupied cell.");
            }

            HashSet<Vector2Int> occupied = new HashSet<Vector2Int>();
            for (int index = 0; index < Cells.Length; index++)
            {
                FieldTerrainCell cell = CellPrefabs[index] != null ? CellPrefabs[index].GetComponent<FieldTerrainCell>() : null;
                if (!occupied.Add(Cells[index]) || cell == null || cell.Kind != Kind)
                {
                    throw new InvalidOperationException("Terrain stamp cells must be unique and match their terrain kind.");
                }
            }

            if (!occupied.Contains(Vector2Int.zero))
            {
                throw new InvalidOperationException("A terrain stamp must include its anchor cell (0, 0).");
            }
        }
    }
}
