using System;
using System.IO;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace TurnZero.Editor
{
    public static class LocalWorldPropAuthoring
    {
        private const string City = GameDefinitions.SyntyCityPrefabRoot;
        private const string Mech = GameDefinitions.MechSpiderPrefabRoot;

        [MenuItem("TurnZero/Local Playtest/Update world props and field dressing")]
        public static void UpdateWorld()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                throw new InvalidOperationException("Exit Play mode before updating world assets.");
            }

            Apply(AssetDatabase.LoadAssetAtPath<BattleConfiguration>(GameDefinitions.BattleConfigurationPath));
        }

        internal static void Apply(BattleConfiguration configuration)
        {
            Directory.CreateDirectory(GameDefinitions.AssetRoot + "Art/Materials/WorldProps");
            AssetDatabase.Refresh();
            BuildBase(configuration);
            BuildMarker(GameDefinitions.ItemPrefabPath, null);
            BuildMarker(GameDefinitions.PortalEntrancePrefabPath, StructureKind.PortalEntrance);
            BuildMarker(GameDefinitions.PortalExitPrefabPath, StructureKind.PortalExit);
            BuildMarker(GameDefinitions.BeaconPrefabPath, StructureKind.Beacon);
            BuildProjectile();
            LocalFieldDressingAuthoring.Apply(configuration);
            UpdateSession(configuration);
            LocalBattleReadabilityAuthoring.Apply();
            AssetDatabase.SaveAssets();
        }

        private static void BuildBase(BattleConfiguration configuration)
        {
            Scene scene = EditorSceneManager.NewPreviewScene();
            GameObject root = Root("Base", scene);
            try
            {
                foreach (BoxCollider original in configuration.BaseModel.GetComponentsInChildren<BoxCollider>(true))
                {
                    GameObject hit = new GameObject("Hit " + original.name.Replace("Hit ", ""));
                    hit.transform.SetParent(root.transform, false);
                    hit.transform.localPosition = original.transform.position;
                    hit.transform.localRotation = original.transform.rotation;
                    hit.transform.localScale = original.transform.lossyScale;
                    BoxCollider collider = hit.AddComponent<BoxCollider>();
                    collider.center = original.center;
                    collider.size = original.size;
                    collider.enabled = original.enabled;
                }

                WorldAssetAuthoring.Part(root.transform, City + "Buildings/SM_Bld_Power_03", new Vector3(0, 0.6f, 0), new Vector3(2.15f, 1.2f, 2.15f));
                WorldAssetAuthoring.Part(root.transform, Mech + "Backpack_Med_Frame", new Vector3(0, 1.3f, 0), new Vector3(0.95f, 0.35f, 0.7f));
                WorldAssetAuthoring.Part(root.transform, City + "Props/SM_Prop_ControlPanel_02", new Vector3(0.7f, 0.32f, -0.92f), new Vector3(0.3f, 0.6f, 0.3f));
                WorldAssetAuthoring.Part(root.transform, Mech + "Antenna_Short", new Vector3(-0.55f, 1.5f, 0), new Vector3(0.2f, 0.4f, 0.2f));
                WorldAssetAuthoring.Signal(root.transform, "Team marker", PrimitiveType.Cube, new Vector3(0, 1.3f, -0.38f), new Vector3(0.85f, 0.12f, 0.06f), Color.cyan);
                configuration.BaseModel = PrefabUtility.SaveAsPrefabAsset(root, AssetDatabase.GetAssetPath(configuration.BaseModel));
                EditorUtility.SetDirty(configuration);
                CaptureBaseIcon(configuration.BaseModel);
            }
            finally
            {
                EditorSceneManager.ClosePreviewScene(scene);
            }
        }

        private static GameObject Root(string name, Scene scene)
        {
            GameObject root = new GameObject(name);
            SceneManager.MoveGameObjectToScene(root, scene);
            return root;
        }

        private static void BuildMarker(string path, StructureKind? kind)
        {
            Scene scene = EditorSceneManager.NewPreviewScene();
            GameObject root = Root(Path.GetFileNameWithoutExtension(path), scene);
            try
            {
                GameObject effect = new GameObject("Ready effect");
                effect.transform.SetParent(root.transform, false);
                float height;
                if (!kind.HasValue)
                {
                    WorldAssetAuthoring.Part(root.transform, City + "Props/SM_Prop_Crate_Military_01", new Vector3(0, 0.25f, 0), new Vector3(1.2f, 0.5f, 0.85f));
                    WorldAssetAuthoring.Signal(effect.transform, "Signal cargo", PrimitiveType.Cube, new Vector3(0, 0.51f, 0), new Vector3(0.5f, 0.025f, 0.12f), Color.white);
                    height = 0.85f;
                }
                else if (kind == StructureKind.Beacon)
                {
                    WorldAssetAuthoring.Part(root.transform, Mech + "Backpack_Lt_Motor", new Vector3(0, 0.28f, 0), new Vector3(0.85f, 0.56f, 0.85f));
                    WorldAssetAuthoring.Part(root.transform, City + "Props/SM_Prop_Antenna", new Vector3(0, 1.05f, 0), new Vector3(0.38f, 1.25f, 0.38f));
                    WorldAssetAuthoring.Signal(effect.transform, "Signal sensor", PrimitiveType.Sphere, new Vector3(0, 1.7f, 0), Vector3.one * 0.14f, Color.white);
                    height = 2;
                }
                else
                {
                    WorldAssetAuthoring.Part(root.transform, Mech + "Top_Weapon_Platform", new Vector3(0, 0.12f, 0), new Vector3(1.9f, 0.24f, 1.6f));
                    foreach (int side in new[] { -1, 1 })
                    {
                        WorldAssetAuthoring.Part(root.transform, City + "Props/SM_Prop_Pillar_03", new Vector3(side * 0.82f, 1, 0), new Vector3(0.3f, 1.65f, 0.3f));
                        WorldAssetAuthoring.Signal(root.transform, "Signal pylon", PrimitiveType.Cube, new Vector3(side * 0.65f, 1, -0.17f), new Vector3(0.06f, 1.45f, 0.06f), Color.white);
                    }

                    WorldAssetAuthoring.Part(root.transform, City + "Props/SM_Prop_Pillar_03", new Vector3(0, 1.82f, 0), new Vector3(0.25f, 1.65f, 0.3f), new Vector3(0, 0, 90));
                    WorldAssetAuthoring.Part(root.transform, City + "Props/SM_Prop_ControlPanel_02", new Vector3(0.92f, 0.3f, -0.45f), new Vector3(0.28f, 0.55f, 0.3f));
                    effect.transform.localPosition = new Vector3(0, 1.02f, 0);
                    WorldAssetAuthoring.Signal(effect.transform, "Signal field", PrimitiveType.Quad, Vector3.zero, new Vector3(1.3f, 1.42f, 1), new Color(1, 1, 1, 0.18f));
                    WorldAssetAuthoring.Signal(effect.transform, "Signal direction", PrimitiveType.Cube, new Vector3(0, 0, -0.03f), new Vector3(0.06f, 0.65f, 0.03f), Color.white);
                    WorldAssetAuthoring.Signal(effect.transform, "Signal arrow", PrimitiveType.Cube, new Vector3(-0.12f, 0.23f, -0.03f), new Vector3(0.06f, 0.35f, 0.03f), Color.white, new Vector3(0, 0, -45));
                    WorldAssetAuthoring.Signal(effect.transform, "Signal arrow", PrimitiveType.Cube, new Vector3(0.12f, 0.23f, -0.03f), new Vector3(0.06f, 0.35f, 0.03f), Color.white, new Vector3(0, 0, 45));
                    effect.transform.localRotation = Quaternion.Euler(0, 0, kind == StructureKind.PortalEntrance ? 180 : 0);
                    height = 2.2f;
                }

                GameObject caption = new GameObject("Label", typeof(TextMeshPro));
                caption.transform.SetParent(root.transform, false);
                caption.transform.localPosition = Vector3.up * height;
                TMP_Text label = caption.GetComponent<TMP_Text>();
                label.font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/External/TextMesh Pro/Resources/Fonts & Materials/LiberationSans SDF.asset");
                label.fontSize = 1.8f;
                label.alignment = TextAlignmentOptions.Center;
                label.rectTransform.sizeDelta = new Vector2(2.6f, 0.75f);
                label.raycastTarget = false;
                Renderer[] all = root.GetComponentsInChildren<Renderer>(true);
                LocalWorldMarkerView view = root.AddComponent<LocalWorldMarkerView>();
                LocalPlaytestBuilder.Wire(view, ("label", label), ("readyEffect", effect),
                    ("shells", all.Where(r => r.name != "Label" && !r.name.StartsWith("Signal")).ToArray()),
                    ("signals", all.Where(r => r.name.StartsWith("Signal")).ToArray()));
                PrefabUtility.SaveAsPrefabAsset(root, path);
            }
            finally
            {
                EditorSceneManager.ClosePreviewScene(scene);
            }
        }

        private static void BuildProjectile()
        {
            Scene scene = EditorSceneManager.NewPreviewScene();
            GameObject root = Root("Projectile", scene);
            try
            {
                WorldAssetAuthoring.Part(root.transform, Mech + "Projectile_Bullet", Vector3.zero, new Vector3(0.12f, 0.12f, 0.32f));
                PrefabUtility.SaveAsPrefabAsset(root, GameDefinitions.ProjectilePrefabPath);
            }
            finally
            {
                EditorSceneManager.ClosePreviewScene(scene);
            }
        }

        private static void UpdateSession(BattleConfiguration configuration)
        {
            string path = GameDefinitions.AssetRoot + "Prefabs/LocalBattleSession.prefab";
            GameObject root = PrefabUtility.LoadPrefabContents(path);
            try
            {
                LocalPlaytestBuilder.Wire(root.GetComponentInChildren<LocalWorldMarkersView>(true),
                    ("itemPrefab", AssetDatabase.LoadAssetAtPath<GameObject>(GameDefinitions.ItemPrefabPath)),
                    ("structurePrefab", AssetDatabase.LoadAssetAtPath<GameObject>(GameDefinitions.PortalEntrancePrefabPath)),
                    ("portalExitPrefab", AssetDatabase.LoadAssetAtPath<GameObject>(GameDefinitions.PortalExitPrefabPath)),
                    ("beaconPrefab", AssetDatabase.LoadAssetAtPath<GameObject>(GameDefinitions.BeaconPrefabPath)));
                foreach (LocalActorView actor in root.GetComponentsInChildren<LocalActorView>(true))
                {
                    if (actor.EntityId < GameDefinitions.FirstBaseId)
                    {
                        continue;
                    }

                    UnityEngine.Object.DestroyImmediate(actor.transform.Find("Model").gameObject);
                    GameObject model = (GameObject)PrefabUtility.InstantiatePrefab(configuration.BaseModel, actor.transform);
                    model.name = "Model";
                    LocalPlaytestBuilder.Wire(actor, ("modelRoot", model), ("modelPrefab", configuration.BaseModel),
                        ("modelParts", model.GetComponentsInChildren<Renderer>(true)),
                        ("teamParts", model.GetComponentsInChildren<Renderer>(true).Where(r => r.name == "Team marker").ToArray()));
                }

                PrefabUtility.SaveAsPrefabAsset(root, path);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        private static void CaptureBaseIcon(GameObject model)
        {
            PreviewRenderUtility preview = new PreviewRenderUtility();
            Material white = new Material(Shader.Find("Universal Render Pipeline/Unlit"));
            white.SetColor("_BaseColor", Color.white);
            try
            {
                GameObject instance = UnityEngine.Object.Instantiate(model);
                preview.AddSingleGO(instance);
                foreach (Renderer renderer in instance.GetComponentsInChildren<Renderer>())
                {
                    renderer.sharedMaterials = Enumerable.Repeat(white, renderer.sharedMaterials.Length).ToArray();
                }

                Vector3 target = Vector3.up * 0.85f;
                preview.camera.transform.position = target + new Vector3(2, 1.3f, 4);
                preview.camera.transform.LookAt(target);
                preview.camera.orthographic = true;
                preview.camera.orthographicSize = 1.55f;
                preview.camera.clearFlags = CameraClearFlags.SolidColor;
                preview.camera.backgroundColor = Color.black;
                preview.BeginStaticPreview(new Rect(0, 0, 256, 256));
                preview.Render(true, false);
                Texture2D rendered = preview.EndStaticPreview();
                Color32[] pixels = rendered.GetPixels32();
                for (int i = 0; i < pixels.Length; i++)
                {
                    pixels[i] = new Color32(255, 255, 255, pixels[i].r);
                }

                Texture2D icon = new Texture2D(256, 256, TextureFormat.RGBA32, false);
                icon.SetPixels32(pixels);
                icon.Apply();
                string path = GameDefinitions.AssetRoot + "Art/UI/Icons/base.png";
                File.WriteAllBytes(path, icon.EncodeToPNG());
                UnityEngine.Object.DestroyImmediate(rendered);
                UnityEngine.Object.DestroyImmediate(icon);
                AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(white);
                preview.Cleanup();
            }
        }
    }
}
