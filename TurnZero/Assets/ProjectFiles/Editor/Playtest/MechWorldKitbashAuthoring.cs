using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace TurnZero.Editor
{
    public static class MechWorldKitbashAuthoring
    {
        [Serializable]
        private sealed class Catalog
        {
            public List<Part> Parts = new List<Part>();
        }

        [Serializable]
        private sealed class Part
        {
            public string Name;
            public string Source;
            public string Material;
            public List<Piece> Meshes = new List<Piece>();
        }

        [Serializable]
        private sealed class Piece
        {
            public float[] Positions;
            public float[] Normals;
            public float[] UV;
            public int[] Triangles;
        }

        [MenuItem("TurnZero/Mech World/Export owned kitbash parts for Blender")]
        public static void Export()
        {
            string light = "Assets/External/Mech_Constructor_LtMed/Prefabs/";
            string spider = "Assets/External/Mech_Constructor_Spiders/Prefabs/";
            string city = "Assets/External/Synty/PolygonSciFiCity/Prefabs/";
            Dictionary<string, string> sources = new Dictionary<string, string>
            {
                { "Motor", spider + "Backpack_Lt_Motor.prefab" },
                { "Frame", spider + "Backpack_Med_Frame.prefab" },
                { "Antenna", spider + "Antenna_Long.prefab" },
                { "Fuel", light + "Backpack_ballons.prefab" },
                { "Cargo", light + "Backpack_container.prefab" },
                { "Jetpack", light + "Backpack_jetpack_2x.prefab" },
                { "Cockpit", light + "Cockpit_tractor.prefab" },
                { "Shield", light + "Shoulders_med_shield_upgrade.prefab" },
                { "Pipes", city + "Props/SM_Prop_Pipes_03.prefab" },
                { "Vent", city + "Props/SM_Prop_Vent_04.prefab" },
                { "Power", city + "Buildings/SM_Bld_Power_03.prefab" },
                { "Rubble", city + "Props/SM_Prop_Sidewalk_Rubble_01.prefab" },
                { "IndustrialUnit", "Assets/External/HIVEMIND/CyberpunkCity/HDRP(Default)/Art/Prefabs/SM_MERGED_Vent_Square_01.prefab" }
            };

            Catalog catalog = new Catalog();
            Scene scene = EditorSceneManager.NewPreviewScene();
            try
            {
                foreach (KeyValuePair<string, string> source in sources)
                {
                    GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(source.Value);
                    if (prefab == null)
                    {
                        throw new InvalidOperationException("Missing owned part: " + source.Value);
                    }

                    GameObject instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab, scene);
                    Part part = new Part
                    {
                        Name = source.Key,
                        Source = source.Value,
                        Material = source.Value.StartsWith(light, StringComparison.Ordinal) ? "SalvagedLight" :
                            source.Value.StartsWith(spider, StringComparison.Ordinal) ? "SalvagedSpider" : "Armor"
                    };
                    HashSet<Renderer> lowerDetail = new HashSet<Renderer>();
                    foreach (LODGroup group in instance.GetComponentsInChildren<LODGroup>(true))
                    {
                        LOD[] levels = group.GetLODs();
                        for (int level = 1; level < levels.Length; level++)
                        {
                            foreach (Renderer renderer in levels[level].renderers)
                            {
                                lowerDetail.Add(renderer);
                            }
                        }
                    }

                    foreach (Renderer renderer in instance.GetComponentsInChildren<Renderer>(false))
                    {
                        if (lowerDetail.Contains(renderer) || renderer.name.IndexOf("shadow", StringComparison.OrdinalIgnoreCase) >= 0)
                        {
                            continue;
                        }

                        Mesh mesh;
                        bool baked = renderer is SkinnedMeshRenderer;
                        if (renderer is SkinnedMeshRenderer skin)
                        {
                            mesh = new Mesh();
                            skin.BakeMesh(mesh);
                        }
                        else
                        {
                            MeshFilter filter = renderer.GetComponent<MeshFilter>();
                            mesh = filter != null ? filter.sharedMesh : null;
                        }

                        if (mesh == null)
                        {
                            continue;
                        }

                        Matrix4x4 matrix = instance.transform.worldToLocalMatrix * renderer.localToWorldMatrix;
                        Matrix4x4 normalMatrix = matrix.inverse.transpose;
                        Vector3[] vertices = mesh.vertices;
                        Vector3[] normals = mesh.normals;
                        Vector2[] uv = mesh.uv;
                        Piece piece = new Piece
                        {
                            Positions = new float[vertices.Length * 3],
                            Normals = new float[vertices.Length * 3],
                            UV = new float[vertices.Length * 2],
                            Triangles = mesh.triangles
                        };
                        for (int index = 0; index < vertices.Length; index++)
                        {
                            Vector3 point = matrix.MultiplyPoint3x4(vertices[index]);
                            Vector3 normal = normalMatrix.MultiplyVector(normals[index]).normalized;
                            piece.Positions[index * 3] = point.x;
                            piece.Positions[index * 3 + 1] = -point.z;
                            piece.Positions[index * 3 + 2] = point.y;
                            piece.Normals[index * 3] = normal.x;
                            piece.Normals[index * 3 + 1] = -normal.z;
                            piece.Normals[index * 3 + 2] = normal.y;
                            if (index < uv.Length)
                            {
                                piece.UV[index * 2] = uv[index].x;
                                piece.UV[index * 2 + 1] = uv[index].y;
                            }
                        }

                        part.Meshes.Add(piece);
                        if (baked)
                        {
                            Object.DestroyImmediate(mesh);
                        }
                    }

                    if (part.Meshes.Count == 0)
                    {
                        throw new InvalidOperationException("No geometry in " + part.Source);
                    }

                    catalog.Parts.Add(part);
                    Object.DestroyImmediate(instance);
                }
            }
            finally
            {
                EditorSceneManager.ClosePreviewScene(scene);
            }

            string path = Path.GetFullPath("../Tools/Art/Sources/MechWorld/OwnedParts.json");
            File.WriteAllText(path, JsonUtility.ToJson(catalog));
            Debug.Log("Exported " + catalog.Parts.Count + " owned parts; " + catalog.Parts.Sum(part => part.Meshes.Sum(mesh => mesh.Triangles.Length / 3)) + " source triangles.");
        }

        public static void BuildMaterials()
        {
            foreach (bool spider in new[] { false, true })
            {
                string name = spider ? "SalvagedSpider" : "SalvagedLight";
                string root = "Assets/External/Mech_Constructor_" + (spider ? "Spiders" : "LtMed") + "/Materials/";
                Material source = AssetDatabase.LoadAssetAtPath<Material>(root + (spider ? "A_Spiders_Mat.mat" : "A_MC_LtMed_Mat.mat"));
                string path = GameDefinitions.MechWorldArtRoot + "Materials/" + name + ".mat";
                Material material = AssetDatabase.LoadAssetAtPath<Material>(path);
                if (material == null)
                {
                    material = new Material(source);
                    AssetDatabase.CreateAsset(material, path);
                }

                material.CopyPropertiesFromMaterial(source);
                material.shader = Shader.Find("TurnZero/Readable Object");
                material.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(root +
                    (spider ? "MC_Spiders_Diffuse_White.png" : "MC_LtMed_Diffuse_White.png")));
                material.SetColor("_BaseColor", new Color(0.68f, 0.73f, 0.74f));
                material.SetFloat("_Smoothness", 0.83f);
                material.SetFloat("_BumpScale", 0.8f);
                material.SetFloat("_RimStrength", 0.025f);
                material.SetFloat("_Readability", 1);
                material.SetColor("_EmissionColor", new Color(0.12f, 0.28f, 0.32f));
                material.EnableKeyword("_NORMALMAP");
                material.EnableKeyword("_METALLICSPECGLOSSMAP");
                material.EnableKeyword("_EMISSION");
                material.enableInstancing = true;
                EditorUtility.SetDirty(material);
                AssetDatabase.SaveAssetIfDirty(material);
            }

            ReuseSurfaceNormal("M_Steel_03", new[] { "Armor", "Steel", "DarkSteel" }, 0.7f);
            ReuseSurfaceNormal("M_Concrete_02", new[] { "Concrete", "Rock", "MossRock" }, 0.45f);
        }

        private static void ReuseSurfaceNormal(string sourceName, string[] targets, float strength)
        {
            string original = "Assets/External/HIVEMIND/CyberpunkCity/HDRP(Default)/Art/Materials/Instances/" + sourceName + ".mat";
            string guid = AssetDatabase.AssetPathToGUID(original);
            Material source = AssetDatabase.LoadAssetAtPath<Material>(GameDefinitions.AssetRoot + "Art/CyberpunkCity/Materials/" + guid + ".mat");
            if (source == null || source.GetTexture("_BumpMap") == null)
            {
                throw new InvalidOperationException("Missing owned surface normal: " + sourceName);
            }

            foreach (string name in targets)
            {
                Material target = AssetDatabase.LoadAssetAtPath<Material>(GameDefinitions.MechWorldArtRoot + "Materials/" + name + ".mat");
                target.SetTexture("_BumpMap", source.GetTexture("_BumpMap"));
                target.SetFloat("_BumpScale", strength);
                EditorUtility.SetDirty(target);
                AssetDatabase.SaveAssetIfDirty(target);
            }
        }
    }
}
