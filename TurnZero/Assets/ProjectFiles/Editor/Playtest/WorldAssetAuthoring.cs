using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace TurnZero.Editor
{
    internal static class WorldAssetAuthoring
    {
        internal static GameObject Part(Transform parent, string path, Vector3 center, Vector3 size, Vector3 rotation = default)
        {
            GameObject source = AssetDatabase.LoadAssetAtPath<GameObject>(path + ".prefab");
            if (source == null)
            {
                throw new InvalidOperationException("Missing world prop: " + path);
            }

            GameObject holder = new GameObject(Path.GetFileName(path));
            holder.transform.SetParent(parent, false);
            GameObject model = (GameObject)PrefabUtility.InstantiatePrefab(source, parent.gameObject.scene);
            model.transform.SetParent(holder.transform, false);
            model.transform.localPosition = Vector3.zero;
            model.transform.localRotation = Quaternion.identity;
            model.transform.localScale = Vector3.one;
            Renderer[] renderers = model.GetComponentsInChildren<Renderer>(true);
            Bounds bounds = renderers[0].bounds;
            foreach (Renderer renderer in renderers)
            {
                bounds.Encapsulate(renderer.bounds);
                renderer.sharedMaterials = renderer.sharedMaterials.Select(Material).ToArray();
            }

            Vector3 scale = new Vector3(size.x / Mathf.Max(0.001f, bounds.size.x), size.y / Mathf.Max(0.001f, bounds.size.y), size.z / Mathf.Max(0.001f, bounds.size.z));
            model.transform.localScale = scale;
            model.transform.localPosition = -Vector3.Scale(bounds.center - holder.transform.position, scale);
            holder.transform.localPosition = center;
            holder.transform.localEulerAngles = rotation;
            foreach (Collider collider in model.GetComponentsInChildren<Collider>(true))
            {
                UnityEngine.Object.DestroyImmediate(collider);
            }

            foreach (Animator animator in model.GetComponentsInChildren<Animator>(true))
            {
                animator.enabled = false;
            }

            foreach (MonoBehaviour behavior in model.GetComponentsInChildren<MonoBehaviour>(true))
            {
                behavior.enabled = false;
            }

            return holder;
        }

        private static Material Material(Material source)
        {
            string original = AssetDatabase.GetAssetPath(source);
            if (original.Contains("Mech_Constructor"))
            {
                return MechMaterialAuthoring.Create("World device " + (original.Contains("Spiders") ? "Spider" : "Light"), original.Contains("Spiders"), "White", Color.white);
            }

            string path = GameDefinitions.AssetRoot + "Art/Materials/WorldProps/" + source.name + ".mat";
            Material material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                AssetDatabase.CreateAsset(material, path);
            }

            Texture texture = source.HasProperty("_Albedo_Map") ? source.GetTexture("_Albedo_Map") : source.mainTexture;
            material.SetTexture("_BaseMap", texture);
            material.SetColor("_BaseColor", Color.white);
            material.SetFloat("_Metallic", 0.15f);
            material.SetFloat("_Smoothness", 0.3f);
            material.enableInstancing = true;
            if (source.HasProperty("_Normal_Map"))
            {
                material.SetTexture("_BumpMap", source.GetTexture("_Normal_Map"));
                material.EnableKeyword("_NORMALMAP");
            }

            if (source.HasProperty("_Emission_Map"))
            {
                material.SetTexture("_EmissionMap", source.GetTexture("_Emission_Map"));
                material.SetColor("_EmissionColor", Color.white * 0.4f);
                material.EnableKeyword("_EMISSION");
            }

            EditorUtility.SetDirty(material);
            return material;
        }

        internal static GameObject Signal(Transform parent, string name, PrimitiveType type, Vector3 position, Vector3 size, Color color, Vector3 rotation = default)
        {
            GameObject part = GameObject.CreatePrimitive(type);
            part.name = name;
            part.transform.SetParent(parent, false);
            part.transform.localPosition = position;
            part.transform.localScale = size;
            part.transform.localEulerAngles = rotation;
            UnityEngine.Object.DestroyImmediate(part.GetComponent<Collider>());
            string path = GameDefinitions.AssetRoot + "Art/Materials/WorldProps/Signal " + ColorUtility.ToHtmlStringRGBA(color) + ".mat";
            Material material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = new Material(Shader.Find("Universal Render Pipeline/Unlit"));
                material.SetColor("_BaseColor", color);
                material.SetFloat("_Cull", 0);
                if (color.a < 1)
                {
                    material.SetFloat("_Surface", 1);
                    material.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
                    material.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
                    material.SetFloat("_ZWrite", 0);
                    material.renderQueue = (int)RenderQueue.Transparent;
                    material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                }

                AssetDatabase.CreateAsset(material, path);
            }

            part.GetComponent<Renderer>().sharedMaterial = material;
            part.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
            return part;
        }
    }
}
