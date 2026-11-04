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
    public static class LocalPlaytestAuthoring
    {
        [MenuItem("TurnZero/Local Playtest/Open game")]
        public static void Open()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            {
                return;
            }

            EditorSceneManager.OpenScene(GameDefinitions.LocalLobbyScenePath);
        }

        [MenuItem("TurnZero/Local Playtest/Build scene and missing defaults")]
        public static void BuildMenu()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode ||
                !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            {
                return;
            }

            if (System.IO.File.Exists(GameDefinitions.LocalBattleScenePath) &&
                !EditorUtility.DisplayDialog(
                    "Rebuild local playtest scenes?",
                    "This rebuilds the generated lobby, battle scenes and session prefabs. Edited content ScriptableObjects are preserved. Save custom scene edits first.",
                    "Rebuild",
                    "Cancel"))
            {
                return;
            }

            BuildBatch();
        }

        public static void BuildBatch()
        {
            new LocalPlaytestBuilder().Build();
            Debug.Log("TurnZero local playtest authored successfully.");
        }
    }
}
