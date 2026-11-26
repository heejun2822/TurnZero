using System.IO;
using UnityEditor;
using UnityEngine;

namespace TurnZero.Editor
{
    internal static class MechMaterialAuthoring
    {
        internal static Material Create(string name, bool spider, string textureColor, Color tint, bool tracks = false)
        {
            string source = "Assets/External/Mech_Constructor_" + (spider ? "Spiders" : "LtMed") + "/Materials/";
            string original = spider ? "A_Spiders_Mat.mat" : "A_MC_LtMed_Mat.mat";
            if (tracks)
            {
                original = "A_Spiders_Tracks_Mat.mat";
            }

            string folder = GameDefinitions.AssetRoot + "Art/Materials/Mechs";
            Directory.CreateDirectory(folder);
            string path = folder + "/" + name + ".mat";
            Material template = AssetDatabase.LoadAssetAtPath<Material>(source + original);
            Material material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = new Material(template);
                AssetDatabase.CreateAsset(material, path);
            }
            else
            {
                material.CopyPropertiesFromMaterial(template);
            }

            material.name = name;
            material.shader = Shader.Find("Universal Render Pipeline/Lit");
            material.enableInstancing = true;
            material.SetColor("_BaseColor", tint);
            if (!tracks)
            {
                string texture = spider ? "MC_Spiders_Diffuse_" : "MC_LtMed_Diffuse_";
                material.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(source + texture + textureColor + ".png"));
            }

            material.SetFloat("_Smoothness", 0.35f);
            material.SetColor("_EmissionColor", new Color(0.3f, 0.75f, 1) * 0.8f);
            material.EnableKeyword("_EMISSION");
            EditorUtility.SetDirty(material);
            return material;
        }
    }
}
