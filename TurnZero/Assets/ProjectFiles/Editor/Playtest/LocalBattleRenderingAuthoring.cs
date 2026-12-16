using System;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

namespace TurnZero.Editor
{
    // Authors the shared battle lighting, reflection environment and render quality.
    public static class LocalBattleRenderingAuthoring
    {
        private const string ProfilePath = GameDefinitions.AssetRoot + "Settings/BattleVolumeProfile.asset";
        private const string ReflectionPath = GameDefinitions.AssetRoot + "Settings/BattleStudioReflection.asset";

        [MenuItem("TurnZero/Local Playtest/Apply battle rendering")]
        public static void Apply()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || SceneManager.GetActiveScene().isDirty)
            {
                throw new InvalidOperationException("Stop Play mode and save the active scene before applying battle rendering.");
            }

            ConfigurePipeline("PC_RPAsset", 140, 4096);
            ConfigurePipeline("Mobile_RPAsset", 110, 2048);
            VolumeProfile profile = CreateProfile();
            Cubemap reflection = CreateReflection();
            string path = GameDefinitions.AssetRoot + "Prefabs/LocalBattleSession.prefab";
            GameObject root = PrefabUtility.LoadPrefabContents(path);
            try
            {
                Camera camera = root.GetComponentInChildren<LocalBattleCamera>(true).GetComponent<Camera>();
                camera.allowMSAA = false;
                camera.allowHDR = true;
                UniversalAdditionalCameraData data = camera.GetUniversalAdditionalCameraData();
                data.renderPostProcessing = true;
                data.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
                data.antialiasingQuality = AntialiasingQuality.High;
                data.stopNaN = false;

                Transform existing = root.transform.Find("Battle grade");
                GameObject grade = existing != null ? existing.gameObject : new GameObject("Battle grade", typeof(Volume));
                grade.transform.SetParent(root.transform, false);
                Volume volume = grade.GetComponent<Volume>();
                volume.isGlobal = true;
                volume.priority = 10;
                volume.sharedProfile = profile;

                Light key = root.transform.Find("Soft Key Light").GetComponent<Light>();
                key.transform.localRotation = Quaternion.Euler(42, -38, 0);
                key.color = new Color(1, 0.94f, 0.84f);
                key.intensity = 1.8f;
                key.shadows = LightShadows.Soft;
                key.shadowStrength = 0.85f;
                key.shadowBias = 0.02f;
                key.shadowNormalBias = 0.2f;

                Transform fillTransform = root.transform.Find("Object Fill Light");
                if (fillTransform == null)
                {
                    GameObject fillObject = new GameObject("Object Fill Light", typeof(Light));
                    fillObject.transform.SetParent(root.transform, false);
                    fillTransform = fillObject.transform;
                }

                fillTransform.localRotation = Quaternion.Euler(32, 145, 0);
                Light fill = fillTransform.GetComponent<Light>();
                fill.type = LightType.Directional;
                fill.color = new Color(0.57f, 0.76f, 1);
                fill.intensity = 0.35f;
                fill.shadows = LightShadows.None;
                PrefabUtility.SaveAsPrefabAsset(root, path);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }

            string previousScene = SceneManager.GetActiveScene().path;
            Scene scene = EditorSceneManager.OpenScene(GameDefinitions.LocalBattleScenePath);
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.43f, 0.5f, 0.63f);
            RenderSettings.ambientEquatorColor = new Color(0.24f, 0.29f, 0.38f);
            RenderSettings.ambientGroundColor = new Color(0.1f, 0.12f, 0.16f);
            RenderSettings.defaultReflectionMode = DefaultReflectionMode.Custom;
            RenderSettings.customReflectionTexture = reflection;
            RenderSettings.reflectionIntensity = 0.75f;
            EditorSceneManager.SaveScene(scene);
            if (previousScene != scene.path && !string.IsNullOrEmpty(previousScene))
            {
                EditorSceneManager.OpenScene(previousScene);
            }

            AssetDatabase.SaveAssets();
        }

        private static void ConfigurePipeline(string name, float shadowDistance, int resolution)
        {
            UniversalRenderPipelineAsset pipeline = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(
                GameDefinitions.AssetRoot + "Settings/" + name + ".asset");
            SerializedObject serialized = new SerializedObject(pipeline);
            serialized.FindProperty("m_MSAA").intValue = 1;
            serialized.FindProperty("m_RenderScale").floatValue = 1;
            serialized.FindProperty("m_ShadowDistance").floatValue = shadowDistance;
            serialized.FindProperty("m_MainLightShadowmapResolution").intValue = resolution;
            serialized.FindProperty("m_ShadowDepthBias").floatValue = 0.02f;
            serialized.FindProperty("m_ShadowNormalBias").floatValue = 0.2f;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        private static VolumeProfile CreateProfile()
        {
            VolumeProfile profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(ProfilePath);
            if (profile == null)
            {
                profile = ScriptableObject.CreateInstance<VolumeProfile>();
                AssetDatabase.CreateAsset(profile, ProfilePath);
            }

            Tonemapping tone = Effect<Tonemapping>(profile);
            tone.mode.Override(TonemappingMode.ACES);
            ColorAdjustments color = Effect<ColorAdjustments>(profile);
            color.postExposure.Override(0.5f);
            color.contrast.Override(4);
            color.saturation.Override(-4);
            Bloom bloom = Effect<Bloom>(profile);
            bloom.threshold.Override(1.2f);
            bloom.intensity.Override(0.15f);
            bloom.scatter.Override(0.45f);
            EditorUtility.SetDirty(profile);
            return profile;
        }

        private static T Effect<T>(VolumeProfile profile) where T : VolumeComponent
        {
            if (!profile.TryGet(out T effect))
            {
                effect = profile.Add<T>(true);
                AssetDatabase.AddObjectToAsset(effect, profile);
            }

            EditorUtility.SetDirty(effect);
            return effect;
        }

        private static Cubemap CreateReflection()
        {
            Cubemap reflection = AssetDatabase.LoadAssetAtPath<Cubemap>(ReflectionPath);
            if (reflection != null)
            {
                return reflection;
            }

            // A static studio environment adds metal highlights without reflecting hidden units or terrain.
            const int size = 64;
            reflection = new Cubemap(size, TextureFormat.RGBAHalf, true);
            reflection.name = "Battle studio reflection";
            Vector3 key = new Vector3(-0.4f, 0.8f, -0.3f).normalized;
            for (int face = 0; face < 6; face++)
            {
                Color[] pixels = new Color[size * size];
                for (int y = 0; y < size; y++)
                {
                    for (int x = 0; x < size; x++)
                    {
                        float u = (x + 0.5f) / size * 2 - 1;
                        float v = (y + 0.5f) / size * 2 - 1;
                        Vector3 direction = face switch
                        {
                            0 => new Vector3(1, -v, -u),
                            1 => new Vector3(-1, -v, u),
                            2 => new Vector3(u, 1, v),
                            3 => new Vector3(u, -1, -v),
                            4 => new Vector3(u, -v, 1),
                            _ => new Vector3(-u, -v, -1)
                        };
                        direction.Normalize();
                        Color environment = Color.Lerp(new Color(0.07f, 0.09f, 0.13f),
                            new Color(0.5f, 0.64f, 0.82f), Mathf.SmoothStep(0, 1, direction.y * 0.5f + 0.5f));
                        float highlight = Mathf.Pow(Mathf.Max(0, Vector3.Dot(direction, key)), 24);
                        pixels[y * size + x] = environment + new Color(1.8f, 1.6f, 1.3f) * highlight;
                    }
                }

                reflection.SetPixels(pixels, (CubemapFace)face);
            }

            reflection.Apply(true, false);
            AssetDatabase.CreateAsset(reflection, ReflectionPath);
            return reflection;
        }
    }
}
