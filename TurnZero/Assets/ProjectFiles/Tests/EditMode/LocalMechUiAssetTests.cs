using System.Linq;
using System.IO;
using NUnit.Framework;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace TurnZero.Tests
{
    public sealed class LocalMechUiAssetTests
    {
        [TestCase("Frames/FourCornerCutLayers", "FourCornerCut", null)]
        [TestCase("Frames/BottomRightCutLayers", "BottomRightCut", null)]
        [TestCase("Frames/DiagonalCutLayers", "DiagonalCut", null)]
        [TestCase("Panels/TurnTimerLayers", "FourCornerCut", "CornerBrackets")]
        [TestCase("Panels/CharacterDetailLayers", "FourCornerCut", "TopRightCrest")]
        [TestCase("Buttons/ReadyButtonLayers", "DiagonalCut", "DiagonalHatches")]
        public void LayerPrefabsKeepMatchingSlicedGeometry(string path, string shape, string decoration)
        {
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(GameDefinitions.AssetRoot + "Prefabs/UI/" + path + ".prefab");
            Assert.That(prefab, Is.Not.Null);
            Transform root = prefab.transform;
            Assert.That(root.childCount, Is.EqualTo(decoration == null ? 2 : 3));
            Image background = root.Find("Surface").GetComponent<Image>();
            Image frame = root.Find("Frame").GetComponent<Image>();
            Assert.That(background.transform.GetSiblingIndex(), Is.Zero);
            Assert.That(background.sprite.name, Is.EqualTo(shape + "Surface"));
            Assert.That(frame.sprite.name, Is.EqualTo(shape + "Frame"));
            Assert.That(background.sprite.border, Is.EqualTo(frame.sprite.border));
            Assert.That(background.sprite.rect.size, Is.EqualTo(frame.sprite.rect.size));
            Assert.That(background.rectTransform.offsetMin, Is.EqualTo(frame.rectTransform.offsetMin));
            Assert.That(background.rectTransform.offsetMax, Is.EqualTo(frame.rectTransform.offsetMax));
            Assert.That(background.color.a, Is.GreaterThan(0));
            if (decoration != null)
            {
                Assert.That(root.Find("Decoration").GetComponent<Image>().sprite.name, Is.EqualTo(decoration));
            }

            foreach (Image layer in prefab.GetComponentsInChildren<Image>(true))
            {
                Assert.That(layer.sprite.pixelsPerUnit, Is.EqualTo(200));
                Assert.That(layer.type, Is.EqualTo(Image.Type.Sliced));
                Assert.That(layer.fillCenter, Is.EqualTo(layer == background));
                Assert.That(layer.raycastTarget, Is.False);
                TextureImporter importer = (TextureImporter)AssetImporter.GetAtPath(AssetDatabase.GetAssetPath(layer.sprite));
                Assert.That(importer.mipmapEnabled, Is.False);
                Assert.That(importer.alphaIsTransparency, Is.True);
            }
        }

        [Test]
        public void ReferenceArtKeepsTransparentPortraitsRequestedCutsAndAllTimerHatches()
        {
            Texture2D pixels = new Texture2D(2, 2);
            try
            {
                string root = GameDefinitions.AssetRoot + "Art/UI/Frames/";
                ImageConversion.LoadImage(pixels, File.ReadAllBytes(root + "BottomRightCutSurface.png"));
                Assert.That(pixels.GetPixel(5, 42).a, Is.GreaterThan(0.9f), "The upper-left corner is rounded, not cut.");
                Assert.That(pixels.GetPixel(45, 2).a, Is.Zero, "Only the lower-right corner is cut.");
                ImageConversion.LoadImage(pixels, File.ReadAllBytes(root + "DiagonalCutSurface.png"));
                int far = pixels.width - 4;
                Assert.That(pixels.GetPixel(3, far).a, Is.Zero);
                Assert.That(pixels.GetPixel(far, 3).a, Is.Zero);
                Assert.That(pixels.GetPixel(3, 3).a, Is.GreaterThan(0.9f));
                Assert.That(pixels.GetPixel(far, far).a, Is.GreaterThan(0.9f));
                Assert.That(pixels.GetPixel(20, 20).a, Is.EqualTo(1));
                ImageConversion.LoadImage(pixels, File.ReadAllBytes(root + "DiagonalCutFrame.png"));
                Assert.That(pixels.GetPixel(20, 20).a, Is.Zero);

                ImageConversion.LoadImage(pixels, File.ReadAllBytes(root + "FourCornerCutSurface.png"));
                foreach (int x in new[] { 2, 61 })
                {
                    foreach (int y in new[] { 2, 61 })
                    {
                        Assert.That(pixels.GetPixel(x, y).a, Is.Zero, "All four timer corners are cut.");
                    }
                }

                ImageConversion.LoadImage(pixels, File.ReadAllBytes(GameDefinitions.AssetRoot + "Art/UI/Decorations/CornerBrackets.png"));
                foreach (int y in new[] { 2, pixels.height - 3 })
                {
                    foreach (int start in new[] { 0, pixels.width / 2 })
                    {
                        int stripes = 0;
                        bool inside = false;
                        for (int x = start; x < start + pixels.width / 2; x++)
                        {
                            Color pixel = pixels.GetPixel(x, y);
                            bool stripe = pixel.a > 0.5f && pixel.r < 0.9f;
                            if (stripe && !inside)
                            {
                                stripes++;
                            }

                            inside = stripe;
                        }

                        Assert.That(stripes, Is.EqualTo(7), $"Timer hatching at {start}, {y}");
                    }
                }

                for (int i = 1; i <= GameDefinitions.CharactersPerTeam; i++)
                {
                    ImageConversion.LoadImage(pixels, File.ReadAllBytes(GameDefinitions.AssetRoot + "Art/UI/Portraits/CHR-0" + i + ".png"));
                    Assert.That(pixels.GetPixel(0, 0).a, Is.Zero, "The team-colour backing must show through.");
                    Assert.That(pixels.GetPixels32().Any(pixel => pixel.a > 0), Is.True, "The mech remains visible.");
                }
            }
            finally
            {
                Object.DestroyImmediate(pixels);
            }
        }

        [Test]
        public void LobbyHasPortraitRosterTerrainPreviewsAndClearPrimaryAction()
        {
            GameObject root = PrefabUtility.LoadPrefabContents(GameDefinitions.AssetRoot + "Prefabs/LocalLobby.prefab");
            try
            {
                LocalBattleSetupView view = root.GetComponentInChildren<LocalBattleSetupView>(true);
                SerializedObject serialized = new SerializedObject(view);
                Assert.That(serialized.FindProperty("characterLabels").arraySize, Is.EqualTo(GameDefinitions.CharactersPerTeam));
                BattleConfiguration configuration = AssetDatabase.LoadAssetAtPath<BattleConfiguration>(GameDefinitions.BattleConfigurationPath);
                Assert.That(serialized.FindProperty("fieldFrames").arraySize, Is.EqualTo(configuration.Fields.Length));
                Image[] previews = root.GetComponentsInChildren<Image>(true).Where(image => image.name == "Field preview").ToArray();
                Assert.That(previews.Length, Is.EqualTo(configuration.Fields.Length));
                foreach (Image preview in previews)
                {
                    Assert.That(preview.sprite, Is.Not.Null);
                    Assert.That(preview.preserveAspect, Is.True,
                        "Terrain previews preserve their source aspect, including the existing 512x320 renders.");
                    Assert.That(preview.raycastTarget, Is.False);
                }

                Button start = root.GetComponentsInChildren<Button>(true).Single(button => button.name == "Start deployment");
                Assert.That(Vector4.Distance(start.targetGraphic.color, LocalUiPalette.Command), Is.LessThan(0.001f));
                Assert.That(start.GetComponentInChildren<TMP_Text>().color.grayscale,
                    Is.GreaterThan(start.targetGraphic.color.grayscale * 3), "Dark command buttons need a bright label.");
                Assert.That(start.transform.Find("DiagonalCutLayers/Surface").GetComponent<Image>(), Is.EqualTo(start.targetGraphic));
                Assert.That(root.GetComponentsInChildren<Transform>(true).Any(child => child.name == "Command LED"), Is.False);
                Assert.That(root.GetComponentsInChildren<Transform>(true).Count(child => child.name == "BottomRightCutLayers"),
                    Is.EqualTo(GameDefinitions.CharactersPerTeam));
                foreach (Image decoration in root.GetComponentsInChildren<Image>(true).Where(image => image.name == "Frame"))
                {
                    Assert.That(decoration.raycastTarget, Is.False);
                }
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        [Test]
        public void LanguageControlKeepsItsHitAreaWhenLocalizationIsReapplied()
        {
            GameObject root = PrefabUtility.LoadPrefabContents(GameDefinitions.AssetRoot + "Prefabs/LocalLobby.prefab");
            try
            {
                TurnZero.Editor.LocalLocalizationAuthoring.Apply(root);
                Button language = root.GetComponentsInChildren<Button>(true).Single(button => button.name == "Language selection");
                Vector2 size = ((RectTransform)language.transform).sizeDelta;
                Assert.That(size.x, Is.GreaterThanOrEqualTo(184));
                Assert.That(size.y, Is.GreaterThanOrEqualTo(34));
                foreach (TMP_Text summary in root.GetComponentsInChildren<TMP_Text>(true).Where(label => label.name == "Unit summary"))
                {
                    Assert.That(summary.font.name, Is.EqualTo("Pretendard-Regular SDF"));
                }
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        [Test]
        public void ReapplyingSkinKeepsReferenceOrnamentsAndNeverRestoresOldAccents()
        {
            GameObject root = PrefabUtility.LoadPrefabContents(GameDefinitions.AssetRoot + "Prefabs/LocalBattleSession.prefab");
            try
            {
                LocalBattleHud hud = root.GetComponentInChildren<LocalBattleHud>(true);
                TurnZero.Editor.LocalMechUiAuthoring.ApplyBattle(hud);
                int count = root.GetComponentsInChildren<Transform>(true).Length;
                TurnZero.Editor.LocalMechUiAuthoring.ApplyBattle(hud);
                Assert.That(root.GetComponentsInChildren<Transform>(true).Length, Is.EqualTo(count));
                Assert.That(root.GetComponentsInChildren<Transform>(true).Any(child =>
                    child.name == "Tech accent" || child.name == "State rail" || child.name == "Exterior trim" ||
                    child.name == "Upper hatch" || child.name == "Lower hatch" || child.name == "Corner hatches" ||
                    child.name == "Command LED"), Is.False);
                foreach (Transform old in root.GetComponentsInChildren<Transform>(true)
                    .Where(child => child.name == "Command accent" || child.name == "Modal accent"))
                {
                    Assert.That(old.gameObject.activeSelf, Is.False);
                }
                Image decoration = root.GetComponentsInChildren<Image>(true).Single(image => image.sprite != null && image.sprite.name == "DiagonalHatches");
                Assert.That(decoration.sprite.name, Is.EqualTo("DiagonalHatches"));
                Assert.That(decoration.raycastTarget, Is.False);
                Assert.That(decoration.fillCenter, Is.False);
                Assert.That(decoration.type, Is.EqualTo(Image.Type.Sliced));
                RectTransform header = root.GetComponentsInChildren<RectTransform>(true).Single(rect => rect.name == "Match header");
                Assert.That(header.Find("TurnTimerLayers/Surface").GetComponent<Image>().sprite.name, Is.EqualTo("FourCornerCutSurface"));
                AssertPanelLayers(hud, "Match header", "TurnTimerLayers", "CornerBrackets");
                AssertPanelLayers(hud, "Command panel", "CharacterDetailLayers", "TopRightCrest");
                Button close = root.GetComponentsInChildren<Button>(true).Single(button => button.name == "Clear selection");
                Assert.That(close.GetComponent<Image>().color.a, Is.Zero);
                Assert.That(close.transform.Find("Tech frame"), Is.Null);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        private static void AssertPanelLayers(LocalBattleHud hud, string panelName, string layersName, string decoration)
        {
            Transform panel = hud.GetComponentsInChildren<Transform>(true).Single(child => child.name == panelName);
            RectTransform layers = (RectTransform)panel.Find(layersName);
            Assert.That(layers, Is.Not.Null);
            Assert.That(panel.Find("Tech frame"), Is.Null);
            Assert.That(PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(layers.gameObject),
                Is.EqualTo(GameDefinitions.AssetRoot + "Prefabs/UI/Panels/" + layersName + ".prefab"));

            Image frame = layers.Find("Frame").GetComponent<Image>();
            Image trim = layers.Find("Decoration").GetComponent<Image>();
            Assert.That(frame.sprite.name, Is.EqualTo("FourCornerCutFrame"));
            Assert.That(trim.sprite.name, Is.EqualTo(decoration));
            Assert.That(layers.offsetMin + frame.rectTransform.offsetMin, Is.EqualTo(Vector2.zero));
            Assert.That(layers.offsetMax + frame.rectTransform.offsetMax, Is.EqualTo(Vector2.zero));
            foreach (Image layer in new[] { frame, trim })
            {
                Assert.That(layer.type, Is.EqualTo(Image.Type.Sliced));
                Assert.That(layer.fillCenter, Is.False);
                Assert.That(layer.raycastTarget, Is.False);
            }
        }

        [Test]
        public void BattleSkinKeepsResourceControlsOutsideConditionalDetails()
        {
            GameObject root = PrefabUtility.LoadPrefabContents(GameDefinitions.AssetRoot + "Prefabs/LocalBattleSession.prefab");
            try
            {
                Transform main = root.GetComponentsInChildren<Transform>(true).Single(child => child.name == "AP and inventory");
                Transform command = root.GetComponentsInChildren<Transform>(true).Single(child => child.name == "Command panel");
                LocalBattleHud hud = root.GetComponentInChildren<LocalBattleHud>(true);
                AssertPanelLayers(hud, "Match header", "TurnTimerLayers", "CornerBrackets");
                AssertPanelLayers(hud, "Command panel", "CharacterDetailLayers", "TopRightCrest");
                Assert.That(main.Find("FourCornerCutLayers/Frame").GetComponent<Image>().sprite.name, Is.EqualTo("FourCornerCutFrame"));
                Assert.That(main.IsChildOf(command), Is.False);
                Assert.That(main.Find("FourCornerCutLayers/Surface").GetComponent<Image>().color.a, Is.EqualTo(1));
                Assert.That(command.Find("CharacterDetailLayers/Surface").GetComponent<Image>().color.a, Is.EqualTo(1));
                foreach (Image accent in root.GetComponentsInChildren<Image>(true).Where(image =>
                    image.name == "Command accent" || image.name == "Modal accent" || image.name == "Tech accent"))
                {
                    Color.RGBToHSV(accent.color, out float hue, out float saturation, out float value);
                    Assert.That(saturation, Is.LessThan(0.2f), accent.name);
                }
                Transform[] slots = main.GetComponentsInChildren<Transform>(true)
                    .Where(child => child.name.StartsWith("Inventory slot ")).ToArray();
                Assert.That(slots.Length, Is.EqualTo(8));
                Transform ready = main.GetComponentsInChildren<Button>(true).Single(button => button.name == "Ready").transform;
                Transform controls = hud.GetComponentsInChildren<Button>(true).Single(button => button.name == "Controls").transform;
                foreach (Transform control in slots.Concat(new[] { ready, controls }))
                {
                    Transform layers = control.Find(control == ready ? "ReadyButtonLayers" : "DiagonalCutLayers");
                    Assert.That(PrefabUtility.IsPartOfPrefabInstance(layers), Is.True);
                    Image background = layers.Find("Surface").GetComponent<Image>();
                    Image edge = layers.Find("Frame").GetComponent<Image>();
                    Assert.That(control.GetComponent<Image>().color.a, Is.Zero, "No duplicate surface on the input rectangle.");
                    if (control.TryGetComponent(out Button button))
                    {
                        Assert.That(button.targetGraphic, Is.EqualTo(background));
                    }

                    Assert.That(background.sprite.name, Is.EqualTo("DiagonalCutSurface"), control.name);
                    Assert.That(background.fillCenter, Is.True);
                    Assert.That(edge.sprite.name, Is.EqualTo("DiagonalCutFrame"), control.name);
                    Assert.That(edge.gameObject.activeSelf, Is.True);
                    Assert.That(edge.fillCenter, Is.False);
                    Assert.That(edge.raycastTarget, Is.False);
                    foreach (Image layer in new[] { background, edge })
                    {
                        Assert.That(layer.type, Is.EqualTo(Image.Type.Sliced));
                        Assert.That(layer.sprite.pixelsPerUnit, Is.EqualTo(200));
                        Assert.That(layer.pixelsPerUnitMultiplier, Is.EqualTo(1));
                        Assert.That(layer.sprite.border, Is.EqualTo(Vector4.one * 18));
                    }
                    Assert.That(layers.Find("Decoration") != null, Is.EqualTo(control == ready));
                }

                LocalActionButtonsView actions = root.GetComponentInChildren<LocalActionButtonsView>(true);
                foreach (Button button in actions.GetComponentsInChildren<Button>(true))
                {
                    Assert.That(button.GetComponent<Image>().sprite.name, Is.EqualTo("BottomRightCutFrame"));
                    Assert.That(button.transform.Find("Button surface/Tech frame"), Is.Null, "Action buttons have one state border.");
                }
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }
    }
}
