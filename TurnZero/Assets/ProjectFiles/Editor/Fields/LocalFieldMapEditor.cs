using System.Collections.Generic;
using System.Linq;
using System;
using TMPro;
using UnityEditor.SceneManagement;
using UnityEditor.Tilemaps;
using UnityEditor;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using UnityEngine.Tilemaps;
using UnityEngine.UI;
using UnityEngine;

namespace TurnZero.Editor
{
    [CustomEditor(typeof(LocalFieldMap))]
    public sealed class LocalFieldMapEditor : UnityEditor.Editor
    {
        public override void OnInspectorGUI()
        {
            DrawDefaultInspector();
            LocalFieldMap map = (LocalFieldMap)target;

            EditorGUILayout.HelpBox(
                "Paint 3D floor, obstacle and wall prefabs with GameObject Brush. Erase a cell before replacing its prefab.",
                MessageType.Info);
            using (new EditorGUI.DisabledScope(EditorApplication.isPlayingOrWillChangePlaymode))
            {
                FieldDefinition field = (FieldDefinition)serializedObject.FindProperty("definition").objectReferenceValue;
                if (field != null && field.TerrainMap != null && GUILayout.Button("Edit Terrain Tilemap"))
                {
                    LocalFieldMapAuthoring.OpenTerrainPalette(field);
                }

            }

            string error = map.LayoutError();

            if (error != null)
            {
                EditorGUILayout.HelpBox(error, MessageType.Warning);
            }
        }
    }
}
