using System;
using System.IO;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace TurnZero.Editor
{
    public static class MechWorldPropAuthoring
    {
        public static void Build()
        {
            Directory.CreateDirectory(GameDefinitions.MechWorldArtRoot + "Prefabs/Props");
            Save("CommandFoundry", root =>
            {
                GameObject geometry = MechWorldMaterials.Instantiate("CommandFoundry", root.transform);
                geometry.transform.localRotation = Quaternion.Euler(0, 180, 0) * geometry.transform.localRotation;
                BoxCollider collider = root.AddComponent<BoxCollider>();
                collider.center = new Vector3(0, 1.6f, 0);
                collider.size = new Vector3(2.85f, 3.2f, 2.85f);

                Signal(root.transform, "Team marker", PrimitiveType.Cube, new Vector3(0, 3.05f, -0.75f), new Vector3(1.2f, 0.10f, 0.06f));
            });
            Marker("SalvageCrate", "SalvageCrate", 1.3f, false);
            Marker("ReactorModule", "ReactorModule", 1.5f, false);
            Marker("SensorMast", "SensorMast", 3.0f, false);
            Marker("PortalEntrance", "TransferPad", 0.85f, true);
            Marker("PortalExit", "TransferPad", 0.85f, true);
        }

        private static void Marker(string name, string model, float height, bool portal)
        {
            Save(name, root =>
            {
                GameObject geometry = MechWorldMaterials.Instantiate(model, root.transform);
                geometry.transform.localRotation = Quaternion.Euler(0, 180, 0) * geometry.transform.localRotation;
                Renderer[] shells = geometry.GetComponentsInChildren<Renderer>(true);
                GameObject ready = new GameObject("Ready effect");
                ready.transform.SetParent(root.transform, false);
                if (portal)
                {
                    Signal(ready.transform, "Signal aperture", PrimitiveType.Cylinder, new Vector3(0, 0.33f, 0), new Vector3(1.55f, 0.018f, 1.55f));
                    for (int index = 0; index < 4; index++)
                    {
                        Quaternion rotation = Quaternion.Euler(0, index * 90, 0);
                        foreach (int side in new[] { -1, 1 })
                        {
                            GameObject chevron = Signal(ready.transform, "Signal chevron", PrimitiveType.Cube,
                                rotation * new Vector3(side * 0.09f, 0.43f, 0.90f), new Vector3(0.065f, 0.025f, 0.28f));
                            chevron.transform.localRotation = rotation * Quaternion.Euler(0, side * (name == "PortalEntrance" ? 45 : -45), 0);
                        }
                    }
                }
                else
                {
                    Signal(ready.transform, "Signal status", PrimitiveType.Cube, new Vector3(0, height - 0.2f, 0), new Vector3(0.30f, 0.06f, 0.16f));
                }

                GameObject caption = new GameObject("Label", typeof(TextMeshPro));
                caption.transform.SetParent(root.transform, false);
                caption.transform.localPosition = Vector3.up * height;
                TMP_Text label = caption.GetComponent<TMP_Text>();
                label.font = TMP_Settings.defaultFontAsset;
                label.fontSize = 1.8f;
                label.alignment = TextAlignmentOptions.Center;
                label.rectTransform.sizeDelta = new Vector2(2.6f, 0.75f);
                label.raycastTarget = false;
                LocalWorldMarkerView view = root.AddComponent<LocalWorldMarkerView>();
                LocalPlaytestBuilder.Wire(view, ("label", label), ("shells", shells),
                    ("signals", ready.GetComponentsInChildren<Renderer>(true)), ("readyEffect", ready));
            });
        }

        private static GameObject Signal(Transform parent, string name, PrimitiveType shape, Vector3 position, Vector3 scale)
        {
            string path = GameDefinitions.MechWorldArtRoot + "Materials/Signal.mat";
            Material material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = new Material(Shader.Find("TurnZero/Readable Object"));
                material.SetColor("_BaseColor", Color.white);
                material.SetTexture("_EmissionMap", Texture2D.whiteTexture);
                material.SetColor("_EmissionColor", Color.white * 0.7f);
                material.SetFloat("_RimStrength", 0);
                material.EnableKeyword("_EMISSION");
                AssetDatabase.CreateAsset(material, path);
            }

            GameObject signal = GameObject.CreatePrimitive(shape);
            signal.name = name;
            Object.DestroyImmediate(signal.GetComponent<Collider>());
            signal.transform.SetParent(parent, false);
            signal.transform.localPosition = position;
            signal.transform.localScale = scale;
            Renderer renderer = signal.GetComponent<Renderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return signal;
        }

        public static GameObject Load(string name)
        {
            return AssetDatabase.LoadAssetAtPath<GameObject>(GameDefinitions.MechWorldArtRoot + "Prefabs/Props/" + name + ".prefab");
        }

        private static void Save(string name, Action<GameObject> build)
        {
            Scene scene = EditorSceneManager.NewPreviewScene();
            try
            {
                GameObject root = new GameObject(name);
                SceneManager.MoveGameObjectToScene(root, scene);
                build(root);
                PrefabUtility.SaveAsPrefabAsset(root, GameDefinitions.MechWorldArtRoot + "Prefabs/Props/" + name + ".prefab");
            }
            finally
            {
                EditorSceneManager.ClosePreviewScene(scene);
            }
        }
    }
}
