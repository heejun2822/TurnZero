using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace TurnZero.Editor
{
    internal static class BattleParticleMaterialAuthoring
    {
        internal static Material Observed(Material source)
        {
            if (source == null)
            {
                return null;
            }

            string folder = GameDefinitions.AssetRoot + "Art/Materials/Effects/";
            Directory.CreateDirectory(folder);
            string sourcePath = AssetDatabase.GetAssetPath(source);
            string guid = AssetDatabase.AssetPathToGUID(sourcePath);
            string suffix = string.IsNullOrEmpty(guid) ? "builtin" : guid.Substring(0, 8);
            string path = folder + source.name + "-" + suffix + ".mat";
            Material material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = new Material(Shader.Find("TurnZero/Observed Particle"));
                AssetDatabase.CreateAsset(material, path);
            }

            Texture texture = null;
            for (int i = 0; i < ShaderUtil.GetPropertyCount(source.shader); i++)
            {
                if (ShaderUtil.GetPropertyType(source.shader, i) == ShaderUtil.ShaderPropertyType.TexEnv)
                {
                    string property = ShaderUtil.GetPropertyName(source.shader, i);
                    Texture candidate = source.GetTexture(property);
                    if (candidate != null && !property.Contains("Normal") && !property.Contains("Bump"))
                    {
                        texture = candidate;
                        material.SetTextureScale("_BaseMap", source.GetTextureScale(property));
                        material.SetTextureOffset("_BaseMap", source.GetTextureOffset(property));
                        break;
                    }
                }
            }

            material.SetTexture("_BaseMap", texture);
            // Profile particle colors provide the palette; a second material tint would mix roles.
            material.SetColor("_BaseColor", Color.white);
            bool additive = source.name.Contains("Additive") || source.name.Contains("Emissive") ||
                source.shader.name.Contains("Additive");
            material.SetFloat("_DstBlend", (float)(additive ? BlendMode.One : BlendMode.OneMinusSrcAlpha));
            EditorUtility.SetDirty(material);
            return material;
        }
    }
}
