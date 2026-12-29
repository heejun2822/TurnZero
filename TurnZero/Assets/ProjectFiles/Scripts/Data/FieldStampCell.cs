using UnityEngine;

namespace TurnZero
{
    public sealed class FieldStampCell : MonoBehaviour
    {
        public string GroupId;
        public TerrainStampDefinition Definition;
        public int QuarterTurns;
        public Vector2Int Anchor;
    }
}
