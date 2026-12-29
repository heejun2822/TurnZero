using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.Tilemaps;
using Object = UnityEngine.Object;

namespace TurnZero.Tests
{
    public sealed class FieldFogTests
    {
        private GameObject root;
        private LocalFieldMap map;
        private LocalFieldFogView fog;

        [SetUp]
        public void SetUp()
        {
            root = new GameObject("Soft fog check", typeof(Grid), typeof(LocalFieldMap), typeof(LocalFieldFogView));
            root.GetComponent<Grid>().cellSize = new Vector3(3, 3, 1);
            root.GetComponent<Grid>().cellSwizzle = GridLayout.CellSwizzle.XZY;
            GameObject layer = new GameObject("Field", typeof(Tilemap));
            layer.transform.SetParent(root.transform, false);
            map = root.GetComponent<LocalFieldMap>();
            fog = root.GetComponent<LocalFieldFogView>();
            SerializedObject serialized = new SerializedObject(map);
            serialized.FindProperty("alliedField").objectReferenceValue = layer.GetComponent<Tilemap>();
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(root);
        }

        [Test]
        public void DisplayMaskHasContinuousEdgesAndNeverChangesAuthoritativeSight()
        {
            BattleView view = View();
            HashSet<GridCell> visible = new HashSet<GridCell>(view.Visible);
            HashSet<GridCell> explored = new HashSet<GridCell>(view.Explored);
            fog.Render(view, map, 6, 6);
            Color32[] pixels = fog.Mask.GetPixels32();
            Assert.That(pixels.Any(pixel => pixel.r > 0 && pixel.r < 255), Is.True);
            Assert.That(pixels.All(pixel => pixel.g >= pixel.r), Is.True);
            Assert.That(pixels[0].r, Is.Zero);
            Assert.That(pixels[0].g, Is.Zero);
            Assert.That(view.Visible.SetEquals(visible), Is.True);
            Assert.That(view.Explored.SetEquals(explored), Is.True);
            Assert.That(fog.Mask.filterMode, Is.EqualTo(FilterMode.Bilinear));
        }

        [Test]
        public void HiddenStateAndUnchangedVisionDoNotRegenerateTheMask()
        {
            BattleView view = View();
            fog.Render(view, map, 6, 6);
            Texture2D first = fog.Mask;
            int revision = fog.Revision;
            view.Units = new List<BattleUnit> { new BattleUnit { Id = 6, Owner = 1, Health = 1, Cell = new GridCell(5, 5) } };
            fog.Render(view, map, 6, 6);
            Assert.That(fog.Revision, Is.EqualTo(revision));
            Assert.That(fog.Mask, Is.SameAs(first));
            view.Visible.Add(new GridCell(3, 2));
            fog.Render(view, map, 6, 6);
            Assert.That(fog.Revision, Is.EqualTo(revision + 1));
        }

        [Test]
        public void IsolatedAndConcaveSightKeepEveryCellCenterOnItsAuthoritativeSide()
        {
            BattleView view = View();
            view.Visible.UnionWith(new[] { new GridCell(4, 4), new GridCell(4, 3), new GridCell(3, 4) });
            fog.Render(view, map, 6, 6);
            for (int y = 0; y < 6; y++)
            {
                for (int x = 0; x < 6; x++)
                {
                    GridCell cell = new GridCell(x, y);
                    Vector3 position = map.Position(cell);
                    Vector4 bounds = fog.OriginSize;
                    Color coverage = fog.Mask.GetPixelBilinear(
                        (position.x - bounds.x) / bounds.z, (position.z - bounds.y) / bounds.w);
                    bool visible = view.Sight(cell) == Sight.Visible;
                    bool known = view.Sight(cell) != Sight.Unknown;
                    Assert.That(coverage.r, visible ? Is.GreaterThan(0.75f) : Is.LessThan(0.25f), cell.ToString());
                    Assert.That(coverage.g, known ? Is.GreaterThan(0.75f) : Is.LessThan(0.25f), cell.ToString());
                }
            }
        }

        [Test]
        public void ResizingAndDestroyingTheViewReleaseItsOwnedTexture()
        {
            BattleView view = View();
            fog.Render(view, map, 6, 6);
            Texture2D first = fog.Mask;
            fog.Render(view, map, 7, 6);
            Texture2D second = fog.Mask;
            Assert.That(first == null, Is.True);
            Object.DestroyImmediate(fog);
            Assert.That(second == null, Is.True);
        }

        [Test]
        public void ContinuousUrbanFloorMeetsAcrossCellsWithoutChangingTheirCollider()
        {
            FieldDefinition field = AssetDatabase.LoadAssetAtPath<FieldDefinition>(GameDefinitions.MechWorldDataRoot + "Fields/Urban.asset");
            Assert.That(field.Appearance.ContinuousGround, Is.True);
            BattleView view = View();
            fog.Render(view, map, 6, 6);
            List<Renderer> decks = new List<Renderer>();
            for (int x = 0; x < 2; x++)
            {
                GameObject tile = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(
                    GameDefinitions.MechWorldArtRoot + "Prefabs/Tiles/UrbanGround.prefab"), map.AlliedField.transform);
                tile.transform.position = map.Position(new GridCell(x, 0));
                Collider collider = tile.GetComponentInChildren<Collider>();
                Bounds before = collider.bounds;
                LocalTileView rendered = tile.GetComponent<LocalTileView>();
                Sight sight = x == 0 ? Sight.Visible : Sight.Explored;
                rendered.Render(field.Ground, sight, null, TerrainKind.Ground, field.Appearance.Deck,
                    null, field.Appearance.DeckMaterial, fogMask: fog.Mask, fogBounds: fog.OriginSize, continuous: true);
                Renderer deck = (Renderer)new SerializedObject(rendered).FindProperty("deckRenderer").objectReferenceValue;
                decks.Add(deck);
                MaterialPropertyBlock properties = new MaterialPropertyBlock();
                deck.GetPropertyBlock(properties);
                Vector3 origin = map.Position(default) - new Vector3(1, 0, 1) * map.Spacing * 0.5f;
                Assert.That(properties.GetVector("_FieldGrid"), Is.EqualTo(new Vector4(origin.x, origin.z, map.Spacing, 1)));
                Assert.That(properties.GetFloat("_Observation"), Is.EqualTo(x == 0 ? 1 : 0.5f));
                Assert.That(collider.bounds, Is.EqualTo(before));
            }

            Assert.That(decks[0].bounds.max.x, Is.EqualTo(decks[1].bounds.min.x).Within(0.0001f));
        }

        private static BattleView View()
        {
            return new BattleView
            {
                Visible = new HashSet<GridCell> { new GridCell(2, 2) },
                Explored = new HashSet<GridCell> { new GridCell(1, 1), new GridCell(2, 2), new GridCell(3, 3) }
            };
        }
    }
}
