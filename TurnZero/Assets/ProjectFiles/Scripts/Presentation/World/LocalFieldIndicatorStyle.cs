using UnityEngine;
using UnityEngine.Rendering;

namespace TurnZero
{
    // Applies the field's shared semantic colours and procedural pattern parameters.
    public static class LocalFieldIndicatorStyle
    {
        public static Color Range => LocalUiPalette.Target;
        public static Color Placement => LocalUiPalette.Ally;
        public static Color Effect => LocalUiPalette.Reserved;
        public static Color Impact => new Color(0.96f, 0.54f, 0.27f);
        public static Color Selected => new Color(0.76f, 1, 0.97f);
        public static Color Focus => new Color(0.88f, 1, 0.97f);
        public static Color Reserved => LocalUiPalette.Reserved;

        public static Color MovementHistory(bool ally)
        {
            return ally ? new Color(0.43f, 0.56f, 0.7f, 0.5f) : new Color(0.7f, 0.46f, 0.49f, 0.5f);
        }

        public static void Apply(
            Renderer renderer, MaterialPropertyBlock properties, Color color, FieldIndicatorKind kind,
            bool selected = false, bool reserved = false, bool targeted = false)
        {
            renderer.GetPropertyBlock(properties);
            properties.SetColor("_BaseColor", color);
            properties.SetColor("_ReservedColor", Reserved);
            properties.SetColor("_FocusColor", Focus);
            properties.SetFloat("_Pattern", (float)kind);
            properties.SetFloat("_Selected", selected ? 1 : 0);
            properties.SetFloat("_Reserved", reserved ? 1 : 0);
            properties.SetFloat("_Targeted", targeted ? 1 : 0);
            renderer.SetPropertyBlock(properties);
        }

        public static void Track(LineRenderer line, float length, float spacing)
        {
            line.textureMode = LineTextureMode.Stretch;
            line.textureScale = new Vector2(Mathf.Max(0.1f, length / spacing), 1);
            line.alignment = LineAlignment.TransformZ;
            line.transform.rotation = Quaternion.Euler(90, 0, 0);
            line.numCornerVertices = 3;
            line.numCapVertices = 0;
            line.shadowCastingMode = ShadowCastingMode.Off;
            line.receiveShadows = false;
        }
    }
}
