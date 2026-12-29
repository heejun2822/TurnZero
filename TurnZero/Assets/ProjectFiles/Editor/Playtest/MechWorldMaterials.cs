using System;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace TurnZero.Editor
{
    public static class MechWorldMaterials
    {
        [Serializable]
        private sealed class Manifest
        {
            public Surface[] Materials;
        }

        [Serializable]
        private sealed class Surface
        {
            public string Name;
            public float[] Color;
            public float Metallic;
            public float Smoothness;
            public bool Emissive;
        }

        public static void Build()
        {
            string root = GameDefinitions.MechWorldArtRoot;
            Directory.CreateDirectory(root + "Materials");
            Manifest manifest = JsonUtility.FromJson<Manifest>(File.ReadAllText(root + "Manifest.json"));
            foreach (Surface surface in manifest.Materials)
            {
                string normalPath = root + "Textures/" + surface.Name + "Normal.png";
                TextureImporter normal = (TextureImporter)AssetImporter.GetAtPath(normalPath);
                normal.textureType = TextureImporterType.NormalMap;
                normal.sRGBTexture = false;
                normal.maxTextureSize = 512;
                normal.SaveAndReimport();
                string maskPath = root + "Textures/" + surface.Name + "Surface.png";
                TextureImporter mask = (TextureImporter)AssetImporter.GetAtPath(maskPath);
                mask.sRGBTexture = false;
                mask.alphaSource = TextureImporterAlphaSource.FromInput;
                mask.maxTextureSize = 512;
                mask.SaveAndReimport();
                string path = root + "Materials/" + surface.Name + ".mat";
                Material material = AssetDatabase.LoadAssetAtPath<Material>(path);
                if (material == null)
                {
                    material = new Material(Shader.Find("TurnZero/Readable Object"));
                    AssetDatabase.CreateAsset(material, path);
                }

                material.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(root + "Textures/" + surface.Name + "Albedo.png"));
                material.SetTexture("_BumpMap", AssetDatabase.LoadAssetAtPath<Texture2D>(normalPath));
                material.SetTexture("_MetallicGlossMap", AssetDatabase.LoadAssetAtPath<Texture2D>(maskPath));
                material.SetTexture("_OcclusionMap", AssetDatabase.LoadAssetAtPath<Texture2D>(maskPath));
                material.SetColor("_BaseColor", surface.Name == "Armor" ? new Color(0.60f, 0.70f, 0.73f) :
                    surface.Name == "DarkSteel" ? new Color(0.75f, 0.82f, 0.86f) : Color.white);
                material.SetFloat("_Metallic", surface.Metallic);
                material.SetFloat("_Smoothness", surface.Name == "Armor" ? 0.65f : 1);
                material.SetFloat("_BumpScale", 0.35f);
                material.SetFloat("_RimStrength", 0.035f);
                material.SetFloat("_Readability", 1);
                material.SetFloat("_SurfaceGain", surface.Name == "Asphalt" ? 2.2f : 1);
                material.SetFloat("_UrbanSurface", surface.Name == "Asphalt" ? 1 : 0);
                material.EnableKeyword("_NORMALMAP");
                material.EnableKeyword("_METALLICSPECGLOSSMAP");
                material.SetColor("_EmissionColor", surface.Emissive
                    ? new Color(surface.Color[0], surface.Color[1], surface.Color[2]) * 2.3f : Color.black);
                material.SetTexture("_EmissionMap", surface.Emissive ? Texture2D.whiteTexture : Texture2D.blackTexture);
                material.EnableKeyword("_EMISSION");
                material.enableInstancing = true;
                EditorUtility.SetDirty(material);
                AssetDatabase.SaveAssetIfDirty(material);
            }

            MechWorldKitbashAuthoring.BuildMaterials();
        }

        public static GameObject Instantiate(string name, Transform parent, bool alignFootprint = false)
        {
            GameObject source = AssetDatabase.LoadAssetAtPath<GameObject>(GameDefinitions.MechWorldArtRoot + "Models/" + name + ".fbx");
            if (source == null)
            {
                throw new InvalidOperationException("Missing original MechWorld model: " + name);
            }

            GameObject instance = (GameObject)PrefabUtility.InstantiatePrefab(source, parent);
            if (alignFootprint)
            {
                instance.transform.localRotation = Quaternion.Euler(0, 180, 0) * instance.transform.localRotation;
            }
            foreach (Renderer renderer in instance.GetComponentsInChildren<Renderer>(true))
            {
                Material[] materials = renderer.sharedMaterials;
                for (int index = 0; index < materials.Length; index++)
                {
                    materials[index] = AssetDatabase.LoadAssetAtPath<Material>(GameDefinitions.MechWorldArtRoot + "Materials/" + materials[index].name + ".mat");
                    if (materials[index] == null)
                    {
                        throw new InvalidOperationException("A MechWorld material could not be remapped for " + name);
                    }
                }

                renderer.sharedMaterials = materials;
                renderer.reflectionProbeUsage = UnityEngine.Rendering.ReflectionProbeUsage.BlendProbesAndSkybox;
            }

            return instance;
        }

        public static void TuneMechs(BattleConfiguration configuration)
        {
            foreach (CharacterDefinition character in configuration.Characters)
            {
                foreach (Renderer renderer in character.Model.GetComponentsInChildren<Renderer>(true))
                {
                    foreach (Material material in renderer.sharedMaterials)
                    {
                        if (!AssetDatabase.GetAssetPath(material).StartsWith(GameDefinitions.AssetRoot, StringComparison.Ordinal) ||
                            material.shader.name != "TurnZero/Readable Object")
                        {
                            continue;
                        }

                        material.SetFloat("_Smoothness", 0.72f);
                        material.SetFloat("_RimStrength", 0.08f);
                        EditorUtility.SetDirty(material);
                        AssetDatabase.SaveAssetIfDirty(material);
                    }
                }
            }
        }
    }
}
