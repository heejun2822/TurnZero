using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace TurnZero.Editor
{
    public static class LocalBattleReadabilityAuthoring
    {
        private const string Materials = GameDefinitions.AssetRoot + "Art/Materials/Readability/";

        [MenuItem("TurnZero/Local Playtest/Apply battlefield readability")]
        public static void Apply()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                throw new InvalidOperationException("Exit Play mode before updating battlefield presentation.");
            }

            Directory.CreateDirectory(Materials);
            AssetDatabase.Refresh();
            ConfigureDecks();
            CyberpunkCityAuthoring.RefreshMaterials();
            BattleConfiguration configuration = AssetDatabase.LoadAssetAtPath<BattleConfiguration>(GameDefinitions.BattleConfigurationPath);
            foreach (CharacterDefinition character in configuration.Characters)
            {
                ConfigureModel(AssetDatabase.GetAssetPath(character.Model), false);
            }

            ConfigureModel(AssetDatabase.GetAssetPath(configuration.BaseModel), true);
            foreach (string path in new[] { GameDefinitions.ItemPrefabPath, GameDefinitions.PortalEntrancePrefabPath,
                GameDefinitions.PortalExitPrefabPath, GameDefinitions.BeaconPrefabPath })
            {
                ConfigureMarker(path);
            }

            ConfigureSession();
            LocalBattleRenderingAuthoring.Apply();
            AssetDatabase.SaveAssets();
        }

        private static void ConfigureDecks()
        {
            foreach (string guid in AssetDatabase.FindAssets("t:Material", new[] { GameDefinitions.AssetRoot + "Art/Materials/Battlefield" }))
            {
                Material material = AssetDatabase.LoadAssetAtPath<Material>(AssetDatabase.GUIDToAssetPath(guid));
                if (material.name.IndexOf("deck", StringComparison.OrdinalIgnoreCase) >= 0 && !material.name.Contains("seams"))
                {
                    material.shader = Shader.Find("TurnZero/Battlefield Floor");
                    material.SetFloat("_TextureContrast", 0.4f);
                    material.SetFloat("_Saturation", 0.4f);
                    material.enableInstancing = true;
                    EditorUtility.SetDirty(material);
                }
                else if (material.name == "Shadowed deck seams")
                {
                    material.SetColor("_BaseColor", new Color(0.065f, 0.08f, 0.105f));
                    EditorUtility.SetDirty(material);
                }
            }
        }

        private static void ConfigureModel(string path, bool home)
        {
            GameObject root = PrefabUtility.LoadPrefabContents(path);
            try
            {
                ConfigureSurfaces(root.GetComponentsInChildren<Renderer>(true));
                if (home && root.transform.Find("Core signal") == null)
                {
                    WorldAssetAuthoring.Signal(root.transform, "Core signal", PrimitiveType.Sphere,
                        new Vector3(0, 1.62f, 0), Vector3.one * 0.23f, new Color(0.35f, 0.9f, 1));
                }

                PrefabUtility.SaveAsPrefabAsset(root, path);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        private static void ConfigureSurfaces(Renderer[] renderers)
        {
            foreach (Renderer renderer in renderers)
            {
                Material[] materials = renderer.sharedMaterials;
                for (int i = 0; i < materials.Length; i++)
                {
                    Material source = materials[i];
                    if (source.shader.name == "Universal Render Pipeline/Unlit" || source.shader.name == "TurnZero/Field Indicator")
                    {
                        continue;
                    }

                    if (source.shader.name == "TurnZero/Readable Object")
                    {
                        source.SetFloat("_RimStrength", 0.24f);
                        EditorUtility.SetDirty(source);
                        continue;
                    }

                    string path = Materials + source.name + ".mat";
                    Material material = AssetDatabase.LoadAssetAtPath<Material>(path);
                    if (material == null)
                    {
                        material = new Material(source);
                        AssetDatabase.CreateAsset(material, path);
                    }

                    material.CopyPropertiesFromMaterial(source);
                    material.shader = Shader.Find("TurnZero/Readable Object");
                    material.SetColor("_RimColor", new Color(0.55f, 0.72f, 0.82f));
                    material.SetFloat("_RimStrength", 0.24f);
                    material.SetFloat("_Readability", 1);
                    material.enableInstancing = true;
                    EditorUtility.SetDirty(material);
                    materials[i] = material;
                }

                renderer.sharedMaterials = materials;
            }
        }

        private static void ConfigureMarker(string path)
        {
            GameObject root = PrefabUtility.LoadPrefabContents(path);
            try
            {
                LocalWorldMarkerView view = root.GetComponent<LocalWorldMarkerView>();
                SerializedObject serialized = new SerializedObject(view);
                SerializedProperty shells = serialized.FindProperty("shells");
                Renderer[] bodies = new Renderer[shells.arraySize];
                for (int i = 0; i < bodies.Length; i++)
                {
                    bodies[i] = (Renderer)shells.GetArrayElementAtIndex(i).objectReferenceValue;
                }

                ConfigureSurfaces(bodies);
                Renderer shadow = GroundShadow(root.transform, bodies);
                Transform effect = root.transform.Find("Ready effect");
                if (path == GameDefinitions.ItemPrefabPath && effect.Find("Signal locator") == null)
                {
                    WorldAssetAuthoring.Signal(effect, "Signal locator", PrimitiveType.Cylinder,
                        new Vector3(0, 0.97f, 0), new Vector3(0.045f, 0.32f, 0.045f), Color.white);
                    WorldAssetAuthoring.Signal(effect, "Signal locator tip", PrimitiveType.Sphere,
                        new Vector3(0, 1.37f, 0), Vector3.one * 0.13f, Color.white);
                    root.transform.Find("Label").localPosition = Vector3.up * 1.8f;
                }
                else if (path == GameDefinitions.BeaconPrefabPath && effect.Find("Signal status crown") == null)
                {
                    WorldAssetAuthoring.Signal(effect, "Signal status crown", PrimitiveType.Cylinder,
                        new Vector3(0, 1.7f, 0), new Vector3(0.3f, 0.018f, 0.3f), Color.white);
                }
                else if (path != GameDefinitions.ItemPrefabPath && path != GameDefinitions.BeaconPrefabPath &&
                    effect.Find("Signal status crown -1") == null)
                {
                    foreach (int side in new[] { -1, 1 })
                    {
                        WorldAssetAuthoring.Signal(effect, "Signal status crown " + side, PrimitiveType.Sphere,
                            new Vector3(side * 0.82f, 0.83f, 0), Vector3.one * 0.18f, Color.white);
                    }
                }

                LocalPlaytestBuilder.Wire(view, ("contactShadow", shadow),
                    ("signals", root.GetComponentsInChildren<Renderer>(true).Where(renderer => renderer.name.StartsWith("Signal")).ToArray()));
                PrefabUtility.SaveAsPrefabAsset(root, path);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        private static Renderer GroundShadow(Transform parent, Renderer[] bodies)
        {
            Transform existing = parent.Find("Ground shadow");
            if (existing != null)
            {
                return existing.GetComponent<Renderer>();
            }

            Bounds bounds = bodies[0].bounds;
            foreach (Renderer body in bodies)
            {
                bounds.Encapsulate(body.bounds);
            }

            Material material = AssetDatabase.LoadAssetAtPath<Material>(Materials + "Ground shadow.mat");
            if (material == null)
            {
                material = new Material(Shader.Find("TurnZero/Ground Shadow"));
                material.enableInstancing = true;
                AssetDatabase.CreateAsset(material, Materials + "Ground shadow.mat");
            }

            GameObject shadow = GameObject.CreatePrimitive(PrimitiveType.Quad);
            shadow.name = "Ground shadow";
            Object.DestroyImmediate(shadow.GetComponent<Collider>());
            shadow.transform.SetParent(parent, false);
            Vector3 center = parent.InverseTransformPoint(bounds.center);
            shadow.transform.localPosition = new Vector3(center.x, 0.035f, center.z);
            shadow.transform.localRotation = Quaternion.Euler(90, 0, 0);
            shadow.transform.localScale = new Vector3(Mathf.Clamp(bounds.size.x * 1.25f, 1.3f, 2.8f),
                Mathf.Clamp(bounds.size.z * 1.25f, 1.3f, 2.8f), 1);
            Renderer renderer = shadow.GetComponent<Renderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            return renderer;
        }

        private static void ConfigureSession()
        {
            string path = GameDefinitions.AssetRoot + "Prefabs/LocalBattleSession.prefab";
            GameObject root = PrefabUtility.LoadPrefabContents(path);
            try
            {
                foreach (LocalActorView actor in root.GetComponentsInChildren<LocalActorView>(true))
                {
                    Transform model = actor.transform.Find("Model");
                    Renderer shadow = GroundShadow(actor.transform, model.GetComponentsInChildren<Renderer>(true));
                    LocalPlaytestBuilder.Wire(actor, ("contactShadow", shadow));
                    shadow.gameObject.SetActive(!new SerializedObject(actor).FindProperty("ghostModel").boolValue);
                }

                if (root.transform.Find("Object Fill Light") == null)
                {
                    GameObject fill = new GameObject("Object Fill Light", typeof(Light));
                    fill.transform.SetParent(root.transform, false);
                    fill.transform.localRotation = Quaternion.Euler(32, 145, 0);
                    Light light = fill.GetComponent<Light>();
                    light.type = LightType.Directional;
                    light.color = new Color(1, 0.94f, 0.84f);
                    light.intensity = 0.55f;
                    light.shadows = LightShadows.None;
                }

                PrefabUtility.SaveAsPrefabAsset(root, path);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }
    }
}
