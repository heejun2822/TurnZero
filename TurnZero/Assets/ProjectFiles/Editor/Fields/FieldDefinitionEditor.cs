using UnityEditor;
using UnityEngine;

namespace TurnZero.Editor
{
    [CustomEditor(typeof(FieldDefinition))]
    public sealed class FieldDefinitionEditor : UnityEditor.Editor
    {
        public override void OnInspectorGUI()
        {
            DrawDefaultInspector();
            FieldDefinition field = (FieldDefinition)target;

            using (new EditorGUI.DisabledScope(field.TerrainMap == null || EditorApplication.isPlayingOrWillChangePlaymode))
            {
                if (GUILayout.Button("Edit Terrain Tilemap"))
                {
                    LocalFieldMapAuthoring.OpenTerrainPalette(field);
                }
            }
        }
    }
}
