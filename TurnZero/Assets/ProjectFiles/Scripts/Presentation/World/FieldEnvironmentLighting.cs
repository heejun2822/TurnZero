using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace TurnZero
{
    public sealed class FieldEnvironmentLighting : MonoBehaviour
    {
        public FieldEnvironmentProfile Profile;
        public Light Key;
        public Light Fill;
        private static FieldEnvironmentLighting owner;
        private readonly Dictionary<Light, bool> previousLights = new Dictionary<Light, bool>();
        private bool applied;
        private AmbientMode previousAmbientMode;
        private Color previousSky;
        private Color previousEquator;
        private Color previousGround;
        private Material previousSkybox;
        private DefaultReflectionMode previousReflectionMode;
        private Texture previousReflection;
        private float previousReflectionIntensity;
        private bool previousFog;
        private Color previousFogColor;
        private FogMode previousFogMode;
        private float previousFogDensity;
        private Light previousSun;

        private void OnEnable()
        {
            Apply();
        }

        private void OnDisable()
        {
            Restore();
        }

        public void Apply()
        {
            if (applied || Profile == null)
            {
                return;
            }

            if (owner != null && owner != this)
            {
                owner.Restore();
            }

            previousAmbientMode = RenderSettings.ambientMode;
            previousSky = RenderSettings.ambientSkyColor;
            previousEquator = RenderSettings.ambientEquatorColor;
            previousGround = RenderSettings.ambientGroundColor;
            previousSkybox = RenderSettings.skybox;
            previousReflectionMode = RenderSettings.defaultReflectionMode;
            previousReflection = RenderSettings.customReflectionTexture;
            previousReflectionIntensity = RenderSettings.reflectionIntensity;
            previousFog = RenderSettings.fog;
            previousFogColor = RenderSettings.fogColor;
            previousFogMode = RenderSettings.fogMode;
            previousFogDensity = RenderSettings.fogDensity;
            previousSun = RenderSettings.sun;
            foreach (Light light in transform.root.GetComponentsInChildren<Light>(true))
            {
                if (light.type == LightType.Directional && !light.transform.IsChildOf(transform))
                {
                    previousLights.Add(light, light.enabled);
                    light.enabled = false;
                }
            }

            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = Profile.AmbientSky;
            RenderSettings.ambientEquatorColor = Profile.AmbientEquator;
            RenderSettings.ambientGroundColor = Profile.AmbientGround;
            RenderSettings.skybox = Profile.Skybox;
            RenderSettings.defaultReflectionMode = DefaultReflectionMode.Custom;
            RenderSettings.customReflectionTexture = Profile.Reflection;
            RenderSettings.reflectionIntensity = Profile.ReflectionIntensity;
            RenderSettings.fog = Profile.FogDensity > 0;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = Profile.FogColor;
            RenderSettings.fogDensity = Profile.FogDensity;
            Configure(Key, Profile.KeyColor, Profile.KeyDirection, Profile.KeyIntensity);
            Configure(Fill, Profile.FillColor, Profile.FillDirection, Profile.FillIntensity);
            RenderSettings.sun = Key;
            applied = true;
            owner = this;
        }

        public void Restore()
        {
            if (!applied)
            {
                return;
            }

            foreach (KeyValuePair<Light, bool> pair in previousLights)
            {
                if (pair.Key != null)
                {
                    pair.Key.enabled = pair.Value;
                }
            }

            previousLights.Clear();
            RenderSettings.ambientMode = previousAmbientMode;
            RenderSettings.ambientSkyColor = previousSky;
            RenderSettings.ambientEquatorColor = previousEquator;
            RenderSettings.ambientGroundColor = previousGround;
            RenderSettings.skybox = previousSkybox;
            RenderSettings.defaultReflectionMode = previousReflectionMode;
            RenderSettings.customReflectionTexture = previousReflection;
            RenderSettings.reflectionIntensity = previousReflectionIntensity;
            RenderSettings.fog = previousFog;
            RenderSettings.fogColor = previousFogColor;
            RenderSettings.fogMode = previousFogMode;
            RenderSettings.fogDensity = previousFogDensity;
            RenderSettings.sun = previousSun;
            applied = false;
            if (owner == this)
            {
                owner = null;
            }
        }

        private static void Configure(Light light, Color color, Vector3 direction, float intensity)
        {
            if (light == null)
            {
                return;
            }

            light.color = color;
            light.intensity = intensity;
            light.transform.localRotation = Quaternion.Euler(direction);
        }
    }
}
