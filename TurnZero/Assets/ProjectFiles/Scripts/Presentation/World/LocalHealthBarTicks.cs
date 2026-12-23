using UnityEngine;
using UnityEngine.UI;

namespace TurnZero
{
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class LocalHealthBarTicks : MaskableGraphic
    {
        private int maximum;
        private int current;
        private int lost;
        private bool segmented = true;

        public void Render(int health, int maximumHealth, int lostHealth = 0, bool segmented = true)
        {
            if (maximum == maximumHealth && current == health && lost == lostHealth && this.segmented == segmented)
            {
                return;
            }

            maximum = maximumHealth;
            current = health;
            lost = lostHealth;
            this.segmented = segmented;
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
            if (!segmented)
            {
                if (lost > 0)
                {
                    Quad(mesh, bounds.xMin + cellWidth * Mathf.Clamp(current, 0, maximum),
                        bounds.xMin + cellWidth * Mathf.Clamp(current + lost, 0, maximum), bounds, LocalUiPalette.Reserved);
                }
                return;
            }

            float gap = Mathf.Min(4, cellWidth * 0.4f);
            Color separator = color;
            separator.a = 1;
            for (int health = Mathf.Max(0, current); health < Mathf.Min(maximum, current + lost); health++)
            {
                Quad(mesh, bounds.xMin + health * cellWidth + gap * 0.5f,
                    bounds.xMin + (health + 1) * cellWidth - gap * 0.5f, bounds, LocalUiPalette.Reserved);
            }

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
