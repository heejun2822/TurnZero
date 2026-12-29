using UnityEngine;
using UnityEngine.Tilemaps;

namespace TurnZero
{
    public sealed class LocalTileView : MonoBehaviour
    {
        private static readonly int BaseColor = Shader.PropertyToID("_BaseColor");
        private static readonly int Readability = Shader.PropertyToID("_Readability");

        [SerializeField]
        private Renderer surface;
        [SerializeField]
        private Renderer outline;
        [SerializeField]
        private MeshFilter deckPanel;
        [SerializeField]
        private Renderer deckRenderer;
        [SerializeField]
        private GameObject terrainPrefab;
        [SerializeField]
        private GameObject terrainObject;
        [SerializeField]
        private TerrainKind terrain;

        private MaterialPropertyBlock block;
        private Mesh currentDeck;
        private Renderer[] terrainRenderers;
        private GridCell gridCell;
        private bool hasGridCell;
        private Color groundColor;
        private Sight tileSight;
        private Color? tileHighlight;
        private FieldIndicatorKind tileIndicator;
        private bool tileSelected;
        private bool tileReserved;
        private bool tileTargeted;
        private FieldTerrainCell authoredCell;
        private FieldStampCell authoredStamp;
        private Mesh authoredDeck;
        private Material authoredDeckMaterial;
        private GameObject authoredTerrainPrefab;
        private bool useAuthoredAppearance = true;

        public GridCell Cell
        {
            get
            {
                if (!hasGridCell)
                {
                    Tilemap tilemap = GetComponentInParent<Tilemap>();
                    Vector3Int cell = tilemap.WorldToCell(transform.position);
                    gridCell = new GridCell(cell.x, cell.y);
                    hasGridCell = Application.isPlaying;
                }

                return gridCell;
            }
        }

        public void Render(
            Color ground,
            Sight sight,
            Color? highlight,
            TerrainKind terrainKind,
            Mesh deck,
            GameObject terrainModel,
            Material deckMaterial = null,
            FieldIndicatorKind indicator = FieldIndicatorKind.Range,
            bool selected = false,
            bool reserved = false,
            bool targeted = false)
        {
            if (block == null)
            {
                block = new MaterialPropertyBlock();
                authoredCell = GetComponent<FieldTerrainCell>();
                authoredStamp = GetComponent<FieldStampCell>();
                authoredDeck = deckPanel != null ? deckPanel.sharedMesh : null;
                authoredDeckMaterial = deckRenderer != null ? deckRenderer.sharedMaterial : null;
                authoredTerrainPrefab = terrainPrefab;
                terrainRenderers = terrainObject != null ? terrainObject.GetComponentsInChildren<Renderer>() : null;
            }

            if (deckRenderer != null)
            {
                deckRenderer.sharedMaterial = deckMaterial != null ? deckMaterial : authoredDeckMaterial;
            }

            if (useAuthoredAppearance && authoredCell != null && authoredCell.Kind == terrainKind)
            {
                deck = authoredDeck;
                terrainModel = authoredTerrainPrefab;
            }

            if (currentDeck == deck && terrain == terrainKind &&
                terrainPrefab == terrainModel && groundColor == ground && tileSight == sight && tileHighlight == highlight &&
                tileIndicator == indicator && tileSelected == selected && tileReserved == reserved && tileTargeted == targeted)
            {
                return;
            }

            groundColor = ground;
            tileSight = sight;
            tileHighlight = highlight;
            tileIndicator = indicator;
            tileSelected = selected;
            tileReserved = reserved;
            tileTargeted = targeted;
            SetDeck(deck);

            if (currentDeck != null)
            {
                Color tint = sight switch
                {
                    Sight.Visible => Color.Lerp(new Color(0.58f, 0.65f, 0.73f), ground, 0.48f),
                    Sight.Explored => new Color(0.18f, 0.21f, 0.26f),
                    _ => new Color(0.05f, 0.065f, 0.09f)
                };
                Paint(deckRenderer, tint);
            }
            else
            {
                Color color = sight == Sight.Unknown
                    ? new Color(0.005f, 0.008f, 0.013f)
                    : sight == Sight.Explored
                    ? new Color(0.09f, 0.11f, 0.15f)
                    : Color.Lerp(ground, new Color(0.78f, 0.87f, 0.93f), 0.65f);
                Paint(surface, color);
            }

            if (terrain != terrainKind || terrainKind != TerrainKind.Ground && terrainPrefab != terrainModel)
            {
                UpdateTerrain(terrainKind, terrainModel);
            }

            if (terrainRenderers != null)
            {
                Color tint = sight switch
                {
                    Sight.Visible => new Color(0.94f, 0.98f, 1.04f),
                    Sight.Explored => new Color(0.39f, 0.44f, 0.53f),
                    _ => new Color(0.17f, 0.21f, 0.29f)
                };

                if (terrainPrefab == null)
                {
                    Color stone = terrain == TerrainKind.Wall ? new Color(0.42f, 0.45f, 0.48f) : new Color(0.50f, 0.38f, 0.25f);
                    tint *= stone;
                }

                foreach (Renderer renderer in terrainRenderers)
                {
                    Material[] materials = renderer.sharedMaterials;
                    Paint(renderer, materials[0].color * tint);
                    for (int index = 1; index < materials.Length; index++)
                    {
                        Paint(renderer, materials[index].color * tint, index);
                    }
                }
            }

            outline.gameObject.SetActive(highlight.HasValue);

            if (highlight.HasValue)
            {
                LocalFieldIndicatorStyle.Apply(outline, block, highlight.Value, indicator, selected, reserved, targeted);
            }
        }

        public void UseFieldAppearance()
        {
            useAuthoredAppearance = false;
            currentDeck = null;
        }

        private void SetDeck(Mesh deck)
        {
            if (deckPanel == null || deckRenderer == null)
            {
                return;
            }

            bool styled = deck != null;
            if (currentDeck == deck && deckRenderer.enabled == styled)
            {
                return;
            }

            currentDeck = deck;
            deckPanel.sharedMesh = deck;
            deckRenderer.enabled = styled;
            surface.enabled = !styled;

            if (!styled)
            {
                return;
            }

            Bounds bounds = deck.bounds;
            float width = surface.transform.localScale.x + 0.18f;
            float depth = surface.transform.localScale.z + 0.18f;
            if (useAuthoredAppearance && authoredStamp != null && authoredStamp.Definition != null &&
                authoredStamp.Definition.Kind == TerrainKind.Ground && authoredStamp.Definition.Cells.Length > 1)
            {
                float spacing = GetComponentInParent<Tilemap>().layoutGrid.cellSize.x;
                width = spacing;
                depth = spacing;
            }

            Vector3 scale = new Vector3(width / bounds.size.x, 0.55f, depth / bounds.size.z);
            Vector3 topCenter = new Vector3(bounds.center.x, bounds.max.y, bounds.center.z);
            deckPanel.transform.localScale = scale;
            deckPanel.transform.localPosition = -Vector3.Scale(topCenter, scale) + Vector3.up * 0.01f;
        }

        private void UpdateTerrain(TerrainKind kind, GameObject prefab)
        {
            if (terrainObject != null)
            {
                terrainObject.SetActive(false);
                Destroy(terrainObject);
                terrainObject = null;
            }

            terrain = kind;
            terrainPrefab = prefab;
            terrainRenderers = null;
            if (kind == TerrainKind.Ground)
            {
                return;
            }

            bool wall = kind == TerrainKind.Wall;
            if (prefab != null)
            {
                terrainObject = Instantiate(prefab, transform, false);
            }
            else
            {
                terrainObject = GameObject.CreatePrimitive(PrimitiveType.Cube);
                terrainObject.transform.SetParent(transform, false);
                float height = wall ? 1.7f : 0.42f;
                float width = surface.transform.localScale.x * (wall ? 0.88f : 0.64f);
                terrainObject.transform.localPosition = new Vector3(0, height * 0.5f, 0);
                terrainObject.transform.localScale = new Vector3(width, height, width);
                terrainObject.GetComponent<Renderer>().sharedMaterial = surface.sharedMaterial;
            }

            terrainObject.name = wall ? "Wall" : "Low obstacle";
            terrainRenderers = terrainObject.GetComponentsInChildren<Renderer>();
        }

        private void Paint(Renderer target, Color color, int materialIndex = -1)
        {
            color.a = 1;
            block.SetColor(BaseColor, color);
            block.SetFloat(Readability, tileSight == Sight.Visible ? 1 : tileSight == Sight.Explored ? 0.25f : 0);
            if (materialIndex < 0)
            {
                target.SetPropertyBlock(block);
            }
            else
            {
                target.SetPropertyBlock(block, materialIndex);
            }
        }
    }
}
