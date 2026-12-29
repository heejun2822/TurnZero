using UnityEngine;
using UnityEngine.Rendering;

namespace TurnZero
{
    [CreateAssetMenu(menuName = "TurnZero/Field environment")]
    public sealed class FieldEnvironmentProfile : ScriptableObject
    {
        public Color AmbientSky = new Color(0.30f, 0.38f, 0.48f);
        public Color AmbientEquator = new Color(0.16f, 0.20f, 0.25f);
        public Color AmbientGround = new Color(0.055f, 0.065f, 0.08f);
        public Color KeyColor = new Color(1, 0.88f, 0.72f);
        public Vector3 KeyDirection = new Vector3(42, -35, 0);
        public float KeyIntensity = 2.1f;
        public Color FillColor = new Color(0.45f, 0.65f, 1);
        public Vector3 FillDirection = new Vector3(30, 145, 0);
        public float FillIntensity = 0.45f;
        public Color FogColor = new Color(0.12f, 0.17f, 0.22f);
        public float FogDensity = 0.0015f;
        public Material Skybox;
        public Cubemap Reflection;
        public float ReflectionIntensity = 1.0f;
        public VolumeProfile Grade;
    }
}
