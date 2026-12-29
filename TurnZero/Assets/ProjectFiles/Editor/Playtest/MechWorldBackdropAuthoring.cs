using System.IO;
using System;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace TurnZero.Editor
{
    public static class MechWorldBackdropAuthoring
    {
        public static GameObject Build(string theme, FieldEnvironmentProfile profile)
        {
            string rootPath = GameDefinitions.MechWorldArtRoot + "Prefabs/Backdrops/";
            Directory.CreateDirectory(rootPath);
            Scene scene = EditorSceneManager.NewPreviewScene();
            try
            {
                GameObject root = new GameObject(theme + "Backdrop");
                SceneManager.MoveGameObjectToScene(root, scene);
                GameObject ground = GameObject.CreatePrimitive(PrimitiveType.Cube);
                Object.DestroyImmediate(ground.GetComponent<Collider>());
                ground.name = "Continuous surrounding terrain";
                ground.transform.SetParent(root.transform, false);
                ground.transform.localPosition = new Vector3(0, -0.38f, 0);
                ground.transform.localScale = new Vector3(122, 0.5f, 146);
                string material = theme == "Desert" ? "Sand" : theme == "Jungle" ? "Mud" : "DarkSteel";
                Material surface = AssetDatabase.LoadAssetAtPath<Material>(GameDefinitions.MechWorldArtRoot + "Materials/" + material + ".mat");
                string groundPath = GameDefinitions.MechWorldArtRoot + "Materials/" + theme + "BackdropGround.mat";
                Material groundMaterial = AssetDatabase.LoadAssetAtPath<Material>(groundPath);
                if (groundMaterial == null)
                {
                    groundMaterial = new Material(surface);
                    AssetDatabase.CreateAsset(groundMaterial, groundPath);
                }

                groundMaterial.CopyPropertiesFromMaterial(surface);
                groundMaterial.SetTextureScale("_BaseMap", new Vector2(40, 48));
                groundMaterial.SetFloat("_BumpScale", 0.35f);
                EditorUtility.SetDirty(groundMaterial);
                AssetDatabase.SaveAssetIfDirty(groundMaterial);
                ground.GetComponent<Renderer>().sharedMaterial = groundMaterial;
                System.Random random = new System.Random(73191 + Array.IndexOf(MechWorldFieldAuthoring.Themes, theme));
                foreach (int side in new[] { -1, 1 })
                {
                    for (int index = -3; index <= 3; index++)
                    {
                        Vector3 position = new Vector3(side * (theme == "Jungle" ? 39 : 43) + (float)random.NextDouble() * 3,
                            -0.12f, index * 14 + (float)random.NextDouble() * 5 - 2.5f);
                        string name = theme == "Urban" ? "HabitatBlock" : theme == "Station" ? "StationDock" :
                            theme == "Desert" ? "DesertMesa" : "JungleEscarpment";
                        Part(root.transform, name, position, (side > 0 ? -90 : 90) + (float)random.NextDouble() * 26 - 13,
                            0.78f + (float)random.NextDouble() * 0.55f);
                        if (theme == "Jungle")
                        {
                            Part(root.transform, "CanopyPalm", new Vector3(side * (35 + (float)random.NextDouble() * 5), 0,
                                index * 12 + 3 + (float)random.NextDouble() * 5), (float)random.NextDouble() * 360,
                                0.85f + (float)random.NextDouble() * 0.9f);
                        }
                        else
                        {
                            Part(root.transform, "CargoContainer", new Vector3(side * (35 + (float)random.NextDouble() * 3), 0,
                                index * 12 + (float)random.NextDouble() * 4), side * 90 + (float)random.NextDouble() * 32 - 16,
                                0.8f + (float)random.NextDouble() * 0.25f);
                        }
                    }

                    foreach (int end in new[] { -1, 1 })
                    {
                        string name = theme == "Jungle" ? "JungleEscarpment" : theme == "Desert" ? "DesertMesa" : "ServiceGantry";
                        Part(root.transform, name, new Vector3(side * 18, 0, end * 53), end > 0 ? 180 : 0, 1.3f);
                        if (theme == "Jungle")
                        {
                            Part(root.transform, "CanopyPalm", new Vector3(side * 26, 0, end * 50), side * 33, 1.5f);
                        }
                    }
                }

                if (theme == "Urban" || theme == "Station")
                {
                    foreach (int side in new[] { -1, 1 })
                    {
                        if (theme == "Urban")
                        {
                            CityPart(root.transform, "SM_MERGED_BP_Building9", new Vector3(side * 53, 9, -23), new Vector3(14, 18, 18), side * 83);
                            CityPart(root.transform, "SM_MERGED_BP_Building9", new Vector3(side * 50, 11, 28), new Vector3(12, 22, 17), side * 96);
                            CityPart(root.transform, "SM_House_Shop_A_Front", new Vector3(side * 19, 3.3f, 57), new Vector3(13, 6.6f, 7), side * 12 + 180);
                        }
                        else
                        {
                            for (int row = -1; row <= 1; row++)
                            {
                                CityPart(root.transform, "SM_Vent_Round_F", new Vector3(side * 48, 2.7f, row * 24 + 4), new Vector3(5, 5.4f, 8), side * 90);
                                CityPart(root.transform, "SM_Pipe_Wall_Side_A", new Vector3(side * 45, 2.4f, row * 24 - 4), new Vector3(3, 4.8f, 10), side * 90);
                            }
                        }
                    }
                }

                FieldEnvironmentLighting lighting = root.AddComponent<FieldEnvironmentLighting>();
                lighting.Profile = profile;
                lighting.Key = Light(root.transform, "Environment key", true);
                lighting.Fill = Light(root.transform, "Environment fill", false);
                lighting.Key.transform.localRotation = Quaternion.Euler(profile.KeyDirection);
                lighting.Key.color = profile.KeyColor;
                lighting.Key.intensity = profile.KeyIntensity;
                lighting.Fill.transform.localRotation = Quaternion.Euler(profile.FillDirection);
                lighting.Fill.color = profile.FillColor;
                lighting.Fill.intensity = profile.FillIntensity;
                GameObject grade = new GameObject("Environment grade", typeof(Volume));
                grade.transform.SetParent(root.transform, false);
                Volume volume = grade.GetComponent<Volume>();
                volume.isGlobal = true;
                volume.priority = 35;
                volume.sharedProfile = profile.Grade;
                return PrefabUtility.SaveAsPrefabAsset(root, rootPath + theme + ".prefab");
            }
            finally
            {
                EditorSceneManager.ClosePreviewScene(scene);
            }
        }

        private static void CityPart(Transform parent, string name, Vector3 center, Vector3 size, float yaw)
        {
            string path = "Assets/External/HIVEMIND/CyberpunkCity/HDRP(Default)/Art/Prefabs/" + name + ".prefab";
            GameObject source = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (source == null)
            {
                throw new InvalidOperationException("Missing owned city module: " + path);
            }

            GameObject holder = new GameObject("Owned city " + name);
            holder.transform.SetParent(parent, false);
            GameObject model = (GameObject)PrefabUtility.InstantiatePrefab(source, holder.transform);
            model.transform.localPosition = Vector3.zero;
            model.transform.localRotation = Quaternion.identity;
            model.transform.localScale = Vector3.one;
            Renderer[] renderers = model.GetComponentsInChildren<Renderer>(true);
            Bounds bounds = renderers[0].bounds;
            foreach (Renderer renderer in renderers)
            {
                bounds.Encapsulate(renderer.bounds);
                Material[] materials = renderer.sharedMaterials;
                for (int index = 0; index < materials.Length; index++)
                {
                    string guid = AssetDatabase.AssetPathToGUID(AssetDatabase.GetAssetPath(materials[index]));
                    Material converted = AssetDatabase.LoadAssetAtPath<Material>(GameDefinitions.AssetRoot + "Art/CyberpunkCity/Materials/" + guid + ".mat");
                    materials[index] = converted != null ? converted : AssetDatabase.LoadAssetAtPath<Material>(GameDefinitions.MechWorldArtRoot + "Materials/DarkSteel.mat");
                }

                renderer.sharedMaterials = materials;
            }

            Vector3 scale = new Vector3(size.x / bounds.size.x, size.y / bounds.size.y, size.z / bounds.size.z);
            model.transform.localPosition = -Vector3.Scale(bounds.center - holder.transform.position, scale);
            model.transform.localScale = scale;
            holder.transform.localPosition = center;
            holder.transform.localRotation = Quaternion.Euler(0, yaw, 0);
            foreach (Collider collider in model.GetComponentsInChildren<Collider>(true))
            {
                Object.DestroyImmediate(collider);
            }

            foreach (MonoBehaviour behavior in model.GetComponentsInChildren<MonoBehaviour>(true))
            {
                behavior.enabled = false;
            }

            foreach (Light light in model.GetComponentsInChildren<Light>(true))
            {
                light.enabled = false;
            }

            foreach (ReflectionProbe probe in model.GetComponentsInChildren<ReflectionProbe>(true))
            {
                Object.DestroyImmediate(probe);
            }
        }

        private static void Part(Transform parent, string name, Vector3 position, float yaw, float scale)
        {
            GameObject part = MechWorldMaterials.Instantiate(name, parent);
            part.transform.localPosition = position;
            part.transform.localRotation = Quaternion.Euler(0, yaw, 0) * part.transform.localRotation;
            part.transform.localScale = Vector3.one * scale;
        }

        private static Light Light(Transform parent, string name, bool shadows)
        {
            GameObject lightObject = new GameObject(name, typeof(Light));
            lightObject.transform.SetParent(parent, false);
            Light light = lightObject.GetComponent<Light>();
            light.type = LightType.Directional;
            light.shadows = shadows ? LightShadows.Soft : LightShadows.None;
            light.shadowStrength = 0.9f;
            light.shadowBias = 0.02f;
            light.shadowNormalBias = 0.15f;
            return light;
        }
    }
}
