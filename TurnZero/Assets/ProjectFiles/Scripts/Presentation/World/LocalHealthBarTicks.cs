using UnityEngine;
using UnityEngine.UI;

namespace TurnZero
{
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class LocalHealthBarTicks : MaskableGraphic
    {
        private int maximum;

        public void Render(int maximumHealth)
        {
            if (maximum == maximumHealth)
            {
                return;
            }

            maximum = maximumHealth;
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            Rect bounds = GetPixelAdjustedRect();
            if (maximum <= 0)
            {
                return;
            }

            float cellWidth = bounds.width / maximum;
            float gap = Mathf.Min(4, cellWidth * 0.4f);
            Color separator = color;
            separator.a = 1;

            for (int health = 0; health <= maximum; health++)
            {
                float center = bounds.xMin + cellWidth * health;
                Quad(mesh, Mathf.Max(bounds.xMin, center - gap * 0.5f),
                    Mathf.Min(bounds.xMax, center + gap * 0.5f), bounds, separator);
            }
        }

        private static void Quad(VertexHelper mesh, float left, float right, Rect bounds, Color tint)
        {
            int start = mesh.currentVertCount;
            mesh.AddVert(new Vector3(left, bounds.yMin), tint, Vector2.zero);
            mesh.AddVert(new Vector3(left, bounds.yMax), tint, Vector2.zero);
            mesh.AddVert(new Vector3(right, bounds.yMax), tint, Vector2.zero);
            mesh.AddVert(new Vector3(right, bounds.yMin), tint, Vector2.zero);
            mesh.AddTriangle(start, start + 1, start + 2);
            mesh.AddTriangle(start, start + 2, start + 3);
        }
    }
}
