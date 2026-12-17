using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace TurnZero.Editor
{
    // Authors the foundry's recognizable gameplay models and their shared Synty surfaces.
    internal static class RelayFoundryModels
    {
        private const string Root = GameDefinitions.FoundryArtRoot;

        internal static void Build(BattleConfiguration configuration)
        {
            Save("Bulkhead", root =>
            {
                Part(root.transform, "Buildings/SM_Bld_Power_02", new Vector3(0, 1.05f, 0), new Vector3(2.85f, 2.1f, 2.85f));
                Combine(root, "Bulkhead");
            });
            Save("Cover", root =>
            {
                Part(root.transform, "Props/SM_Prop_Barrier_03", new Vector3(0, 0.34f, 0), new Vector3(2.65f, 0.68f, 1.2f));
                Combine(root, "Cover");
            });
            Save("Command reactor", root =>
            {
                Part(root.transform, "Environments/SM_Env_Ground_Tile_Floating_Platform_01", new Vector3(0, 0.12f, 0), new Vector3(2.8f, 0.24f, 2.8f));
                Part(root.transform, "Buildings/SM_Bld_Power_01", new Vector3(0, 1.06f, 0), new Vector3(2.2f, 1.65f, 2.2f));
                Part(root.transform, "Buildings/SM_Bld_Power_04", new Vector3(0, 2.14f, 0), new Vector3(0.85f, 1.1f, 0.85f));
                Part(root.transform, "Props/SM_Prop_ControlPanel_02", new Vector3(0.82f, 0.57f, -0.94f), new Vector3(0.45f, 0.65f, 0.38f));
                Combine(root, "Command reactor");
                Signal(root.transform, "Team marker", PrimitiveType.Cube, new Vector3(0, 2.23f, 0), new Vector3(0.92f, 0.34f, 0.92f));
                foreach (int side in new[] { -1, 1 })
                {
                    Signal(root.transform, "Team marker", PrimitiveType.Cube, new Vector3(0, 0.37f, side * 1.22f), new Vector3(1.35f, 0.1f, 0.04f));
                }
            });
            Marker("Salvage crate", null);
            Marker("Sensor relay", StructureKind.Beacon);
            Marker("Portal inlet", StructureKind.PortalEntrance);
            Marker("Portal outlet", StructureKind.PortalExit);
            foreach (bool entrance in new[] { true, false })
            {
                Save(entrance ? "Portal inlet FX" : "Portal outlet FX", root =>
                {
                    GameObject source = entrance ? configuration.Effects.PortalEntrance : configuration.Effects.PortalExit;
                    GameObject effect = (GameObject)PrefabUtility.InstantiatePrefab(source, root.scene);
                    effect.transform.SetParent(root.transform, false);
                    effect.transform.localRotation = Quaternion.Euler(90, 0, 0);
                    effect.transform.localPosition = Vector3.up * 0.3f;
                    effect.transform.localScale = Vector3.one * 0.7f;
                    foreach (ParticleSystemRenderer renderer in effect.GetComponentsInChildren<ParticleSystemRenderer>(true))
                    {
                        if (renderer.renderMode == ParticleSystemRenderMode.None)
                        {
                            renderer.gameObject.SetActive(false);
                        }
                        else if (renderer.name.StartsWith("FX_Portal") && !renderer.name.Contains("Dots"))
                        {
                            renderer.renderMode = ParticleSystemRenderMode.HorizontalBillboard;
                            ParticleSystem.MainModule main = renderer.GetComponent<ParticleSystem>().main;
                            main.startRotation3D = false;
                        }
                    }
                });
            }
        }

        private static void Marker(string name, StructureKind? kind)
        {
            Save(name, root =>
            {
                float height;
                if (!kind.HasValue)
                {
                    Part(root.transform, "Props/SM_Prop_Box_RobotParts_01", new Vector3(0, 0.46f, 0), new Vector3(1.55f, 0.9f, 1.15f));
                    height = 1.2f;
                }
                else if (kind == StructureKind.Beacon)
                {
                    Part(root.transform, "Props/SM_Prop_Pillar_03", new Vector3(0, 0.16f, 0), new Vector3(0.95f, 0.32f, 0.95f));
                    Part(root.transform, "Props/SM_Prop_Antenna", new Vector3(0, 1.04f, 0), new Vector3(0.55f, 1.6f, 0.55f));
                    height = 2.3f;
                }
                else
                {
                    Part(root.transform, "Props/SM_Prop_Pillar_03", new Vector3(0, 0.13f, 0), new Vector3(2.55f, 0.26f, 2.55f));
                    height = 0.9f;
                }

                Combine(root, name);
                Renderer[] shells = root.GetComponentsInChildren<Renderer>(true);
                GameObject ready = new GameObject("Ready effect");
                ready.transform.SetParent(root.transform, false);
                if (!kind.HasValue)
                {
                    Signal(ready.transform, "Signal latch", PrimitiveType.Cube, new Vector3(0, 0.44f, -0.59f), new Vector3(0.28f, 0.28f, 0.05f));
                    Signal(ready.transform, "Signal locator", PrimitiveType.Cylinder, new Vector3(0, 1.04f, 0), new Vector3(0.045f, 0.15f, 0.045f));
                }
                else if (kind == StructureKind.Beacon)
                {
                    Signal(ready.transform, "Signal lens", PrimitiveType.Sphere, new Vector3(0, 1.85f, 0), new Vector3(0.4f, 0.24f, 0.4f));
                    Signal(ready.transform, "Signal sensor ring", PrimitiveType.Cylinder, new Vector3(0, 1.62f, 0), new Vector3(0.78f, 0.035f, 0.78f));
                }
                else
                {
                    bool entrance = kind == StructureKind.PortalEntrance;
                    Signal(ready.transform, "Signal aperture", PrimitiveType.Cylinder, new Vector3(0, 0.27f, 0), new Vector3(1.38f, 0.015f, 1.38f));
                    for (int side = 0; side < 4; side++)
                    {
                        Quaternion rotation = Quaternion.Euler(0, side * 90, 0);
                        foreach (int arm in new[] { -1, 1 })
                        {
                            Vector3 offset = new Vector3(arm * 0.085f, 0.3f, 0.95f + (entrance ? 0.085f : -0.085f));
                            Signal(ready.transform, entrance ? "Signal IN chevron" : "Signal OUT chevron", PrimitiveType.Cube,
                                rotation * offset, new Vector3(0.065f, 0.04f, 0.27f), side * 90 + (entrance ? arm : -arm) * 45);
                        }
                    }
                }

                Combine(ready, name + " active signal");
                foreach (Renderer signal in ready.GetComponentsInChildren<Renderer>())
                {
                    signal.name = "Signal cluster";
                    signal.shadowCastingMode = ShadowCastingMode.Off;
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

        internal static GameObject Load(string name)
        {
            return AssetDatabase.LoadAssetAtPath<GameObject>(Root + "Models/" + name + ".prefab");
        }

        internal static void Save(string name, Action<GameObject> build, string path = null)
        {
            Scene scene = EditorSceneManager.NewPreviewScene();
            GameObject root = new GameObject(name);
            SceneManager.MoveGameObjectToScene(root, scene);
            try
            {
                build(root);
                PrefabUtility.SaveAsPrefabAsset(root, path ?? Root + "Models/" + name + ".prefab");
            }
            finally
            {
                EditorSceneManager.ClosePreviewScene(scene);
            }
        }

        internal static GameObject Part(Transform parent, string name, Vector3 center, Vector3 size, float yaw = 0)
        {
            GameObject source = AssetDatabase.LoadAssetAtPath<GameObject>(GameDefinitions.SyntyCityPrefabRoot + name + ".prefab");
            if (source == null)
            {
                throw new InvalidOperationException("Missing foundry source: " + name);
            }

            GameObject model = (GameObject)PrefabUtility.InstantiatePrefab(source, parent.gameObject.scene);
            model.transform.SetParent(parent, false);
            model.transform.localPosition = Vector3.zero;
            model.transform.localRotation = Quaternion.identity;
            model.transform.localScale = Vector3.one;
            Renderer[] renderers = model.GetComponentsInChildren<Renderer>(true);
            Bounds bounds = renderers[0].bounds;
            foreach (Renderer renderer in renderers)
            {
                bounds.Encapsulate(renderer.bounds);
                renderer.sharedMaterials = renderer.sharedMaterials.Select(Surface).ToArray();
            }

            Vector3 scale = new Vector3(size.x / Mathf.Max(0.001f, bounds.size.x),
                size.y / Mathf.Max(0.001f, bounds.size.y), size.z / Mathf.Max(0.001f, bounds.size.z));
            Vector3 offset = Vector3.Scale(bounds.center - parent.position, scale);
            model.transform.localScale = scale;
            model.transform.localPosition = -offset;
            GameObject holder = new GameObject(Path.GetFileName(name));
            holder.transform.SetParent(parent, false);
            model.transform.SetParent(holder.transform, false);
            holder.transform.localPosition = center;
            holder.transform.localRotation = Quaternion.Euler(0, yaw, 0);
            foreach (Collider collider in model.GetComponentsInChildren<Collider>(true))
            {
                Object.DestroyImmediate(collider);
            }

            return holder;
        }

        private static Material Surface(Material source)
        {
            string path = Root + "Materials/" + source.name + ".mat";
            Material material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = new Material(Shader.Find("TurnZero/Readable Object"));
                material.name = source.name + " Foundry";
                Texture texture = source.HasProperty("_Albedo_Map") ? source.GetTexture("_Albedo_Map") : source.mainTexture;
                material.SetTexture("_BaseMap", texture);
                material.SetFloat("_Metallic", 0.18f);
                material.SetFloat("_Smoothness", 0.32f);
                material.SetFloat("_RimStrength", 0.12f);
                material.enableInstancing = true;
                AssetDatabase.CreateAsset(material, path);
            }

            if (source.name.Contains("Glass"))
            {
                material.SetColor("_BaseColor", new Color(0.06f, 0.13f, 0.18f));
                material.SetFloat("_Metallic", 0);
                material.SetFloat("_Smoothness", 0.2f);
                EditorUtility.SetDirty(material);
            }

            return material;
        }

        internal static void Signal(Transform parent, string name, PrimitiveType type, Vector3 center, Vector3 size, float yaw = 0)
        {
            GameObject signal = GameObject.CreatePrimitive(type);
            signal.name = name;
            Object.DestroyImmediate(signal.GetComponent<Collider>());
            signal.transform.SetParent(parent, false);
            signal.transform.localPosition = center;
            signal.transform.localScale = size;
            signal.transform.localRotation = Quaternion.Euler(0, yaw, 0);
            string path = Root + "Materials/Status signal.mat";
            Material material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = new Material(Shader.Find("TurnZero/Readable Object"));
                material.SetFloat("_Metallic", 0.1f);
                material.SetFloat("_Smoothness", 0.5f);
                material.SetFloat("_RimStrength", 0.25f);
                AssetDatabase.CreateAsset(material, path);
            }

            signal.GetComponent<Renderer>().sharedMaterial = material;
            signal.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
        }

        internal static void Combine(GameObject root, string name)
        {
            MeshFilter[] sources = root.GetComponentsInChildren<MeshFilter>(true);
            Dictionary<Material, List<CombineInstance>> groups = new Dictionary<Material, List<CombineInstance>>();
            foreach (MeshFilter source in sources)
            {
                Material[] materials = source.GetComponent<Renderer>().sharedMaterials;
                for (int submesh = 0; submesh < source.sharedMesh.subMeshCount; submesh++)
                {
                    Material material = materials[Mathf.Min(submesh, materials.Length - 1)];
                    if (!groups.TryGetValue(material, out List<CombineInstance> instances))
                    {
                        instances = new List<CombineInstance>();
                        groups.Add(material, instances);
                    }

                    instances.Add(new CombineInstance { mesh = source.sharedMesh, subMeshIndex = submesh,
                        transform = root.transform.worldToLocalMatrix * source.transform.localToWorldMatrix });
                }
            }

            Transform[] parts = root.transform.Cast<Transform>().ToArray();
            int index = 0;
            foreach (KeyValuePair<Material, List<CombineInstance>> group in groups)
            {
                Mesh generated = new Mesh { name = name + " " + index,
                    indexFormat = group.Value.Sum(instance => instance.mesh.vertexCount) > 65535 ? IndexFormat.UInt32 : IndexFormat.UInt16 };
                generated.CombineMeshes(group.Value.ToArray(), true, true);
                string path = Root + "Meshes/" + name + "-" + index + ".asset";
                Mesh mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);
                if (mesh == null)
                {
                    AssetDatabase.CreateAsset(generated, path);
                    mesh = generated;
                }
                else
                {
                    EditorUtility.CopySerialized(generated, mesh);
                    Object.DestroyImmediate(generated);
                    EditorUtility.SetDirty(mesh);
                }

                GameObject body = new GameObject("Body " + index, typeof(MeshFilter), typeof(MeshRenderer));
                body.transform.SetParent(root.transform, false);
                body.GetComponent<MeshFilter>().sharedMesh = mesh;
                body.GetComponent<Renderer>().sharedMaterial = group.Key;
                index++;
            }

            foreach (Transform part in parts)
            {
                Object.DestroyImmediate(part.gameObject);
            }
        }
    }
}
