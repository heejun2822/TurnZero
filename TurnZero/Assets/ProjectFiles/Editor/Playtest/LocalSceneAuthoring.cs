using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace TurnZero.Editor
{
    public static class LocalSceneAuthoring
    {
        internal static void UpdateLobbyFields(BattleConfiguration configuration)
        {
            string path = GameDefinitions.AssetRoot + "Prefabs/LocalLobby.prefab";
            GameObject root = PrefabUtility.LoadPrefabContents(path);
            try
            {
                LocalBattleSetupView view = root.GetComponentInChildren<LocalBattleSetupView>(true);
                SerializedProperty buttons = new SerializedObject(view).FindProperty("fieldButtons");
                List<Button> fields = Enumerable.Range(0, buttons.arraySize)
                    .Select(index => (Button)buttons.GetArrayElementAtIndex(index).objectReferenceValue).ToList();
                while (fields.Count < configuration.Fields.Length)
                {
                    GameObject copy = Object.Instantiate(fields[0].gameObject, fields[0].transform.parent, false);
                    copy.name = "Battlefield " + (fields.Count + 1);
                    fields.Add(copy.GetComponent<Button>());
                }

                for (int index = 0; index < configuration.Fields.Length; index++)
                {
                    fields[index].GetComponentInChildren<TMP_Text>().text = configuration.Fields[index].DisplayName;
                }

                LocalPlaytestBuilder.Wire(view, ("fieldButtons", fields.ToArray()),
                    ("fieldLabels", fields.Select(button => button.GetComponentInChildren<TMP_Text>()).ToArray()));
                LocalMechUiAuthoring.ApplyLobby(root);
                LocalBattleAudioAuthoring.Configure(root);
                PrefabUtility.SaveAsPrefabAsset(root, path);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        internal static void BuildLobby(BattleConfiguration configuration)
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            GameObject root = new GameObject("Local Lobby", typeof(LocalLobbySession));
            TMP_FontAsset font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(
                "Assets/External/TextMesh Pro/Resources/Fonts & Materials/LiberationSans SDF.asset");
            LocalBattleSetupView view = new LocalHudBuilder(root, configuration, configuration.CreateRules(), font).BuildLobby();
            LocalPlaytestBuilder.Wire(root.GetComponent<LocalLobbySession>(), ("configuration", configuration), ("view", view));

            GameObject cameraObject = new GameObject("Lobby Camera", typeof(Camera));
            cameraObject.transform.SetParent(root.transform, false);
            Camera camera = cameraObject.GetComponent<Camera>();
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0.008f, 0.016f, 0.027f);
            camera.cullingMask = 0;

            GameObject input = new GameObject("Lobby Input", typeof(EventSystem), typeof(InputSystemUIInputModule));
            input.transform.SetParent(root.transform, false);
            InputSystemUIInputModule module = input.GetComponent<InputSystemUIInputModule>();
            module.AssignDefaultActions();
            module.submit = null;
            module.cancel = null;
            module.move = null;

            LocalLocalizationAuthoring.Apply(root);
            LocalMechUiAuthoring.ApplyLobby(root);
            LocalBattleAudioAuthoring.Configure(root);
            PrefabUtility.SaveAsPrefabAssetAndConnect(
                root,
                GameDefinitions.AssetRoot + "Prefabs/LocalLobby.prefab",
                InteractionMode.AutomatedAction);
            EditorSceneManager.SaveScene(scene, GameDefinitions.LocalLobbyScenePath);

            List<EditorBuildSettingsScene> scenes = EditorBuildSettings.scenes
                .Where(entry => entry.path != GameDefinitions.LocalLobbyScenePath && entry.path != GameDefinitions.LocalBattleScenePath)
                .ToList();
            scenes.Insert(0, new EditorBuildSettingsScene(GameDefinitions.LocalBattleScenePath, true));
            scenes.Insert(0, new EditorBuildSettingsScene(GameDefinitions.LocalLobbyScenePath, true));
            EditorBuildSettings.scenes = scenes.ToArray();
            AssetDatabase.SaveAssets();
        }
    }
}
