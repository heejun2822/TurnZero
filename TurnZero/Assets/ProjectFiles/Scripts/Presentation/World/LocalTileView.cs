using UnityEngine;
using UnityEngine.Tilemaps;

namespace TurnZero
{
    public sealed class LocalTileView : MonoBehaviour
    {
        [SerializeField]
        private Renderer surface;
        [SerializeField]
        private Renderer outline;
        private MaterialPropertyBlock block;

        public GridCell Cell
        {
            get
            {
                Tilemap tilemap = GetComponentInParent<Tilemap>();
                Vector3Int cell = tilemap.WorldToCell(transform.position);

                return new GridCell(cell.x, cell.y);
            }
        }

        public void Render(Color ground, Sight sight, Color? highlight)
        {
            if (block == null)
            {
                block = new MaterialPropertyBlock();
            }

            Color color = sight == Sight.Unknown
                ? new Color(0.005f, 0.008f, 0.013f)
                : sight == Sight.Explored
                ? Color.Lerp(new Color(0.15f, 0.17f, 0.20f), ground, 0.08f)
                : Color.Lerp(ground, new Color(0.72f, 0.82f, 0.88f), 0.55f);

            color.a = 1;
            block.SetColor("_BaseColor", color);
            surface.SetPropertyBlock(block);

            outline.gameObject.SetActive(highlight.HasValue);

            if (highlight.HasValue)
            {
                block.SetColor("_BaseColor", highlight.Value);
                outline.SetPropertyBlock(block);
            }
        }
    }
}
