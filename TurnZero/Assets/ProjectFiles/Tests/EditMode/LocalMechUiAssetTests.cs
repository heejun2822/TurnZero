using System.Linq;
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
        public void SkinSpritesHaveFixedCornersAndNoMipmaps()
        {
            foreach (string name in new[] { "Surface", "Frame" })
            {
                string path = GameDefinitions.AssetRoot + "Art/UI/MechSkin/" + name + ".png";
                Sprite sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
                Assert.That(sprite, Is.Not.Null);
                Assert.That(sprite.texture.width, Is.EqualTo(64));
                Assert.That(sprite.texture.height, Is.EqualTo(64));
                Assert.That(sprite.border, Is.EqualTo(new Vector4(12, 12, 12, 12)));
                TextureImporter importer = (TextureImporter)AssetImporter.GetAtPath(path);
                Assert.That(importer.mipmapEnabled, Is.False);
                Assert.That(importer.alphaIsTransparency, Is.True);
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
                    Assert.That(preview.preserveAspect, Is.True);
                    Assert.That(preview.raycastTarget, Is.False);
                }

                Button start = root.GetComponentsInChildren<Button>(true).Single(button => button.name == "Start deployment");
                Assert.That(Vector4.Distance(start.targetGraphic.color, LocalUiPalette.Primary), Is.LessThan(0.001f));
                Assert.That(start.GetComponentInChildren<TMP_Text>().color.grayscale,
                    Is.LessThan(start.targetGraphic.color.grayscale * 0.4f), "Bright primary buttons need a dark label.");
                foreach (Image decoration in root.GetComponentsInChildren<Image>(true).Where(image => image.name == "Tech frame"))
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
        public void PanelTrimsStayInsideTheirFrameAndLegacyFullWidthLinesAreHidden()
        {
            GameObject root = PrefabUtility.LoadPrefabContents(GameDefinitions.AssetRoot + "Prefabs/LocalBattleSession.prefab");
            try
            {
                foreach (Transform old in root.GetComponentsInChildren<Transform>(true)
                    .Where(child => child.name == "Command accent" || child.name == "Modal accent"))
                {
                    Assert.That(old.gameObject.activeSelf, Is.False);
                }
                foreach (string name in new[] { "AP and inventory", "Command panel", "Controls guide body" })
                {
                    RectTransform panel = root.GetComponentsInChildren<RectTransform>(true).Single(rect => rect.name == name);
                    RectTransform trim = (RectTransform)panel.Find("Tech accent");
                    Assert.That(trim.gameObject.activeSelf, Is.True);
                    Assert.That(trim.anchorMin, Is.EqualTo(new Vector2(0.035f, 1)));
                    Assert.That(trim.anchorMax, Is.EqualTo(new Vector2(0.19f, 1)));
                    Assert.That(trim.pivot.y, Is.EqualTo(1));
                    Assert.That(trim.anchoredPosition.y, Is.EqualTo(-3));
                    Assert.That(trim.GetComponent<Image>().raycastTarget, Is.False);
                }
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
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
                Assert.That(main.IsChildOf(command), Is.False);
                Assert.That(main.GetComponent<Image>().color.a, Is.EqualTo(1));
                Assert.That(command.GetComponent<Image>().color.a, Is.EqualTo(1));
                foreach (Image accent in root.GetComponentsInChildren<Image>(true).Where(image =>
                    image.name == "Command accent" || image.name == "Modal accent" || image.name == "Tech accent"))
                {
                    Color.RGBToHSV(accent.color, out float hue, out float saturation, out float value);
                    Assert.That(saturation, Is.LessThan(0.2f), accent.name);
                }
                Assert.That(main.GetComponentsInChildren<Transform>(true).Count(child => child.name.StartsWith("Inventory slot ")), Is.EqualTo(8));
                LocalActionButtonsView actions = root.GetComponentInChildren<LocalActionButtonsView>(true);
                foreach (Button button in actions.GetComponentsInChildren<Button>(true))
                {
                    Assert.That(button.GetComponent<Image>().sprite.name, Is.EqualTo("Frame"));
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
