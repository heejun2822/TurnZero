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
        private Renderer obstacle;
        private TerrainKind terrain;

        public GridCell Cell
        {
            get
            {
                Tilemap tilemap = GetComponentInParent<Tilemap>();
                Vector3Int cell = tilemap.WorldToCell(transform.position);

                return new GridCell(cell.x, cell.y);
            }
        }

        public void Render(Color ground, Sight sight, Color? highlight, TerrainKind terrainKind = TerrainKind.Ground)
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

            if (terrain != terrainKind)
            {
                UpdateTerrain(terrainKind);
            }

            if (terrain != TerrainKind.Ground)
            {
                Color stone = terrain == TerrainKind.Wall ? new Color(0.46f, 0.49f, 0.52f) : new Color(0.58f, 0.45f, 0.28f);
                block.SetColor("_BaseColor", sight == Sight.Visible ? stone : stone * 0.58f);
                obstacle.SetPropertyBlock(block);
            }

            outline.gameObject.SetActive(highlight.HasValue);

            if (highlight.HasValue)
            {
                block.SetColor("_BaseColor", highlight.Value);
                outline.SetPropertyBlock(block);
            }
        }
        private void UpdateTerrain(TerrainKind kind)
        {
            terrain = kind;
            if (kind == TerrainKind.Ground)
            {
                obstacle.gameObject.SetActive(false);
                return;
            }

            if (obstacle == null)
            {
                GameObject model = GameObject.CreatePrimitive(PrimitiveType.Cube);
                model.transform.SetParent(transform, false);
                obstacle = model.GetComponent<Renderer>();
                obstacle.sharedMaterial = surface.sharedMaterial;
            }

            bool wall = kind == TerrainKind.Wall;
            obstacle.gameObject.name = wall ? "Wall" : "Low obstacle";
            float height = wall ? 1.7f : 0.42f;
            float width = surface.transform.localScale.x * (wall ? 0.88f : 0.64f);
            obstacle.transform.localPosition = new Vector3(0, height * 0.5f, 0);
            obstacle.transform.localScale = new Vector3(width, height, width);
            obstacle.gameObject.SetActive(true);
        }

    }
}
