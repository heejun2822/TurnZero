using UnityEditor;
using UnityEngine;

namespace TurnZero.Editor
{
    internal static class LocalCharacterModelAuthoring
    {
        internal static void Apply(BattleConfiguration configuration)
        {
            Color[] colors =
            {
                new Color(0.15f, 0.35f, 0.9f),
                new Color(0.52f, 0.13f, 0.78f),
                new Color(1, 0.3f, 0.035f),
                new Color(0.18f, 0.75f, 0.25f),
                new Color(0.95f, 0.7f, 0.12f)
            };

            for (int slot = 0; slot < configuration.Characters.Length; slot++)
            {
                string path = AssetDatabase.GetAssetPath(configuration.Characters[slot].Model);
                GameObject model = PrefabUtility.LoadPrefabContents(path);

                try
                {
                    Material body = BodyMaterial(slot, colors[slot]);

                    foreach (MeshRenderer renderer in model.GetComponentsInChildren<MeshRenderer>(true))
                    {
                        if (renderer.name == "Tunic" || renderer.name == "Hood" || renderer.name == "Helmet")
                        {
                            renderer.sharedMaterial = body;
                        }

                        if (slot != 0 && (renderer.name == "Bow" || renderer.name == "Quiver"))
                        {
                            renderer.gameObject.SetActive(false);
                        }
                    }

                    Transform tunic = model.transform.Find("Tunic");

                    switch (slot)
                    {
                        case 0:
                            tunic.localScale = new Vector3(0.54f, 0.5f, 0.36f);
                            model.transform.Find("Shield").localScale = new Vector3(0.42f, 0.6f, 0.15f);
                            model.transform.Find("Helmet").localScale = new Vector3(0.58f, 0.45f, 0.53f);
                            Part(model.transform, "Role shoulders", PrimitiveType.Cube, new Vector3(0, 0.95f, 0), new Vector3(0.8f, 0.18f, 0.36f), body);
                            break;
                        case 1:
                            tunic.localScale = new Vector3(0.3f, 0.43f, 0.25f);
                            Part(model.transform, "Role cloak", PrimitiveType.Cube, new Vector3(0, 0.65f, -0.2f), new Vector3(0.36f, 0.64f, 0.06f), body);
                            Part(model.transform, "Role left dagger", PrimitiveType.Cube, new Vector3(-0.3f, 0.7f, 0.15f), new Vector3(0.055f, 0.4f, 0.08f), body);
                            Part(model.transform, "Role right dagger", PrimitiveType.Cube, new Vector3(0.3f, 0.7f, 0.15f), new Vector3(0.055f, 0.4f, 0.08f), body);
                            break;
                        case 2:
                            tunic.localScale = new Vector3(0.44f, 0.65f, 0.36f);
                            Part(model.transform, "Role hat", PrimitiveType.Cylinder, new Vector3(0, 1.45f, 0), new Vector3(0.38f, 0.2f, 0.38f), body);
                            Part(model.transform, "Role staff", PrimitiveType.Cylinder, new Vector3(0.34f, 0.88f, 0.12f), new Vector3(0.07f, 0.58f, 0.07f), body);
                            Part(model.transform, "Role flame", PrimitiveType.Sphere, new Vector3(0.34f, 1.6f, 0.12f), new Vector3(0.24f, 0.4f, 0.24f), body);
                            break;
                        case 3:
                            tunic.localScale = new Vector3(0.44f, 0.5f, 0.42f);
                            Part(model.transform, "Role orbit", PrimitiveType.Cylinder, new Vector3(0, 1.35f, 0), new Vector3(0.7f, 0.025f, 0.7f), body);
                            Part(model.transform, "Role left orb", PrimitiveType.Sphere, new Vector3(-0.45f, 1.1f, 0), Vector3.one * 0.26f, body);
                            Part(model.transform, "Role right orb", PrimitiveType.Sphere, new Vector3(0.45f, 1.1f, 0), Vector3.one * 0.26f, body);
                            break;
                        case 4:
                            model.transform.Find("Hood").localScale = new Vector3(0.4f, 0.27f, 0.38f);
                            Part(model.transform, "Role hat brim", PrimitiveType.Cylinder, new Vector3(0, 1.25f, 0), new Vector3(0.7f, 0.025f, 0.55f), body);
                            Part(model.transform, "Role rifle", PrimitiveType.Cube, new Vector3(0.26f, 0.8f, 0.3f), new Vector3(0.1f, 0.12f, 1), body);
                            break;
                    }

                    PrefabUtility.SaveAsPrefabAsset(model, path);
                }
                finally
                {
                    PrefabUtility.UnloadPrefabContents(model);
                }
            }
        }

        private static Material BodyMaterial(int slot, Color color)
        {
            string path = GameDefinitions.AssetRoot + $"Art/Materials/Character-{slot + 1}-Body.mat";
            Material material = AssetDatabase.LoadAssetAtPath<Material>(path);

            if (material == null)
            {
                material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                AssetDatabase.CreateAsset(material, path);
            }

            material.SetColor("_BaseColor", color);
            EditorUtility.SetDirty(material);
            return material;
        }

        private static void Part(Transform parent, string name, PrimitiveType type, Vector3 position, Vector3 scale, Material material)
        {
            Transform existing = parent.Find(name);
            GameObject part = existing == null ? GameObject.CreatePrimitive(type) : existing.gameObject;
            part.name = name;
            part.transform.SetParent(parent, false);
            part.transform.localPosition = position;
            part.transform.localScale = scale;
            part.GetComponent<MeshRenderer>().sharedMaterial = material;
            Collider collider = part.GetComponent<Collider>();

            if (collider != null)
            {
                Object.DestroyImmediate(collider);
            }
        }
    }
}
