using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace TurnZero.Editor
{
    public static class MechWorldProfileAuthoring
    {
        public static FieldEnvironmentProfile Build(string theme)
        {
            string root = GameDefinitions.MechWorldDataRoot + "Environments/";
            Directory.CreateDirectory(root);
            string path = root + theme + ".asset";
            FieldEnvironmentProfile profile = AssetDatabase.LoadAssetAtPath<FieldEnvironmentProfile>(path);
            if (profile == null)
            {
                profile = ScriptableObject.CreateInstance<FieldEnvironmentProfile>();
                AssetDatabase.CreateAsset(profile, path);
            }

            bool station = theme == "Station";
            bool desert = theme == "Desert";
            bool jungle = theme == "Jungle";
            bool urban = theme == "Urban";
            profile.KeyColor = desert ? new Color(1, 0.82f, 0.62f) : jungle ? new Color(0.95f, 1, 0.80f) : new Color(1, 0.88f, 0.75f);
            profile.KeyIntensity = station ? 5.0f : desert ? 5.5f : 4.5f;
            profile.KeyDirection = new Vector3(station ? 52 : 38, -38, 0);
            profile.FillColor = station ? new Color(0.38f, 0.66f, 1) : jungle ? new Color(0.44f, 0.63f, 0.59f) : new Color(0.53f, 0.69f, 1);
            profile.FillIntensity = 0.18f;
            profile.AmbientSky = station ? new Color(0.09f, 0.13f, 0.18f) : desert ? new Color(0.27f, 0.28f, 0.30f) : new Color(0.20f, 0.24f, 0.28f);
            profile.AmbientEquator = jungle ? new Color(0.09f, 0.12f, 0.08f) : new Color(0.09f, 0.11f, 0.13f);
            profile.AmbientGround = new Color(0.055f, 0.065f, 0.075f);
            profile.FogColor = desert ? new Color(0.37f, 0.29f, 0.21f) : jungle ? new Color(0.12f, 0.20f, 0.16f) : new Color(0.09f, 0.14f, 0.22f);
            profile.FogDensity = station ? 0.0013f : jungle ? 0.0035f : 0.002f;
            profile.Reflection = AssetDatabase.LoadAssetAtPath<Cubemap>(GameDefinitions.AssetRoot + "Settings/BattleStudioReflection.asset");
            profile.ReflectionIntensity = station ? 1.25f : 1.05f;
            if (urban)
            {
                profile.KeyColor = new Color(1, 0.93f, 0.84f);
                profile.KeyIntensity = 3.4f;
                profile.KeyDirection = new Vector3(53, -38, 0);
                profile.FillColor = new Color(0.70f, 0.82f, 1);
                profile.FillIntensity = 0.65f;
                profile.AmbientSky = new Color(0.36f, 0.39f, 0.43f);
                profile.AmbientEquator = new Color(0.23f, 0.26f, 0.30f);
                profile.AmbientGround = new Color(0.12f, 0.14f, 0.18f);
                profile.ReflectionIntensity = 1.2f;
            }

            profile.Skybox = Skybox(theme, profile.FogColor);
            profile.Grade = Grade(theme);
            EditorUtility.SetDirty(profile);
            AssetDatabase.SaveAssetIfDirty(profile);
            return profile;
        }

        private static Material Skybox(string theme, Color ground)
        {
            string path = GameDefinitions.MechWorldArtRoot + "Materials/" + theme + "Sky.mat";
            Material material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = new Material(Shader.Find("Skybox/Procedural"));
                AssetDatabase.CreateAsset(material, path);
            }

            material.SetColor("_SkyTint", theme == "Station" ? new Color(0.12f, 0.17f, 0.26f) : new Color(0.42f, 0.49f, 0.55f));
            material.SetColor("_GroundColor", ground);
            material.SetFloat("_Exposure", theme == "Station" ? 0.35f : 0.85f);
            material.SetFloat("_AtmosphereThickness", theme == "Desert" ? 1.1f : 0.6f);
            EditorUtility.SetDirty(material);
            AssetDatabase.SaveAssetIfDirty(material);
            return material;
        }

        private static VolumeProfile Grade(string theme)
        {
            string path = GameDefinitions.MechWorldDataRoot + "Environments/" + theme + "Grade.asset";
            VolumeProfile profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(path);
            if (profile == null)
            {
                profile = ScriptableObject.CreateInstance<VolumeProfile>();
                AssetDatabase.CreateAsset(profile, path);
            }

            Tonemapping tone = Effect<Tonemapping>(profile);
            tone.mode.Override(TonemappingMode.ACES);
            ColorAdjustments color = Effect<ColorAdjustments>(profile);
            color.postExposure.Override(theme == "Station" ? 0.3f : theme == "Urban" ? 0.1f : 0.15f);
            color.contrast.Override(theme == "Urban" ? 3 : 8);
            color.saturation.Override(-7);
            Bloom bloom = Effect<Bloom>(profile);
            bloom.threshold.Override(theme == "Urban" ? 1.5f : 1.3f);
            bloom.intensity.Override(theme == "Urban" ? 0.08f : 0.12f);
            bloom.scatter.Override(0.45f);
            Vignette vignette = Effect<Vignette>(profile);
            vignette.intensity.Override(theme == "Urban" ? 0.03f : 0.12f);
            vignette.smoothness.Override(0.65f);
            EditorUtility.SetDirty(profile);
            AssetDatabase.SaveAssetIfDirty(profile);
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
    }
}
