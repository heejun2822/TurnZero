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

            for (int health = 1; health < maximum; health++)
            {
                float width = health % 5 == 0 ? 6 : 4;
                float center = bounds.xMin + bounds.width * health / maximum;
                int start = mesh.currentVertCount;
                mesh.AddVert(new Vector3(center - width * 0.5f, bounds.yMin), color, Vector2.zero);
                mesh.AddVert(new Vector3(center - width * 0.5f, bounds.yMax), color, Vector2.zero);
                mesh.AddVert(new Vector3(center + width * 0.5f, bounds.yMax), color, Vector2.zero);
                mesh.AddVert(new Vector3(center + width * 0.5f, bounds.yMin), color, Vector2.zero);
                mesh.AddTriangle(start, start + 1, start + 2);
                mesh.AddTriangle(start, start + 2, start + 3);
            }
        }
    }
}
