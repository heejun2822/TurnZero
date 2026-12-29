using UnityEngine;

namespace TurnZero
{
    // Owns the soft display mask; entity disclosure still uses BattleView.Sight.
    [ExecuteAlways]
    public sealed class LocalFieldFogView : MonoBehaviour
    {
        private const int SamplesPerCell = 8;
        private const int PaddingCells = 2;
        private const int BlurRadius = 2;
        private Texture2D mask;
        private byte[] cells;
        private Vector2[] values;
        private Vector2[] scratch;
        private Color32[] pixels;
        private int columns;
        private int rows;

        public Texture2D Mask => mask;
        public Vector4 OriginSize { get; private set; }
        public int Revision { get; private set; }

        public void Render(BattleView view, LocalFieldMap map, int width, int height)
        {
            Vector3 corner = map.Position(default) - new Vector3(1, 0, 1) * map.Spacing * (PaddingCells + 0.5f);
            Vector4 bounds = new Vector4(corner.x, corner.z,
                (width + PaddingCells * 2) * map.Spacing, (height + PaddingCells * 2) * map.Spacing);
            bool changed = cells == null || columns != width || rows != height || OriginSize != bounds;
            if (cells == null || columns != width || rows != height)
            {
                Release();
                columns = width;
                rows = height;
                cells = new byte[width * height];
                int textureWidth = (width + PaddingCells * 2) * SamplesPerCell;
                int textureHeight = (height + PaddingCells * 2) * SamplesPerCell;
                mask = new Texture2D(textureWidth, textureHeight, TextureFormat.RGBA32, false, true);
                mask.name = "Observed field display mask";
                mask.filterMode = FilterMode.Bilinear;
                mask.wrapMode = TextureWrapMode.Clamp;
                values = new Vector2[textureWidth * textureHeight];
                scratch = new Vector2[values.Length];
                pixels = new Color32[values.Length];
            }

            OriginSize = bounds;
            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    Sight sight = view.Sight(new GridCell(x, y));
                    byte state = sight == Sight.Visible ? (byte)2 : sight == Sight.Explored ? (byte)1 : (byte)0;
                    int index = y * width + x;
                    changed |= cells[index] != state;
                    cells[index] = state;
                }
            }

            if (!changed)
            {
                return;
            }

            System.Array.Clear(values, 0, values.Length);
            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    byte state = cells[y * width + x];
                    Vector2 value = new Vector2(state == 2 ? 1 : 0, state > 0 ? 1 : 0);
                    for (int sy = 0; sy < SamplesPerCell; sy++)
                    {
                        int index = ((y + PaddingCells) * SamplesPerCell + sy) * mask.width +
                            (x + PaddingCells) * SamplesPerCell;
                        for (int sx = 0; sx < SamplesPerCell; sx++)
                        {
                            values[index + sx] = value;
                        }
                    }
                }
            }

            for (int pass = 0; pass < 3; pass++)
            {
                Blur(values, scratch, mask.width, mask.height, true);
                Blur(scratch, values, mask.width, mask.height, false);
            }

            for (int index = 0; index < values.Length; index++)
            {
                byte visible = (byte)Mathf.RoundToInt(Mathf.Clamp01(values[index].x) * 255);
                byte explored = (byte)Mathf.RoundToInt(Mathf.Clamp01(Mathf.Max(values[index].x, values[index].y)) * 255);
                pixels[index] = new Color32(visible, explored, 0, 255);
            }

            mask.SetPixels32(pixels);
            mask.Apply(false, false);
            Revision++;
        }

        private static void Blur(Vector2[] source, Vector2[] destination, int width, int height, bool horizontal)
        {
            int lineCount = horizontal ? height : width;
            int length = horizontal ? width : height;
            int stride = horizontal ? 1 : width;
            for (int line = 0; line < lineCount; line++)
            {
                int start = horizontal ? line * width : line;
                Vector2 sum = Vector2.zero;
                for (int offset = -BlurRadius; offset <= BlurRadius; offset++)
                {
                    sum += source[start + Mathf.Clamp(offset, 0, length - 1) * stride];
                }

                for (int position = 0; position < length; position++)
                {
                    destination[start + position * stride] = sum / (BlurRadius * 2 + 1);
                    int leaving = Mathf.Clamp(position - BlurRadius, 0, length - 1);
                    int entering = Mathf.Clamp(position + BlurRadius + 1, 0, length - 1);
                    sum += source[start + entering * stride] - source[start + leaving * stride];
                }
            }
        }

        private void OnDestroy()
        {
            Release();
        }

        private void Release()
        {
            if (mask != null)
            {
                if (Application.isPlaying)
                {
                    Destroy(mask);
                }
                else
                {
                    DestroyImmediate(mask);
                }
            }

            mask = null;
            cells = null;
            values = null;
            scratch = null;
            pixels = null;
        }
    }
}
