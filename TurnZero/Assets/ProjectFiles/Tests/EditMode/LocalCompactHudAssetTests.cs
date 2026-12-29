using System;
using System.Linq;
using System.IO;
using NUnit.Framework;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace TurnZero.Tests
{
    public sealed class LocalCompactHudAssetTests
    {
        [Test]
        public void HealthBarsHaveAuthoredImagesAndOnlyWorldAndDetailsEnableTicks()
        {
            GameObject root = PrefabUtility.LoadPrefabContents(GameDefinitions.AssetRoot + "Prefabs/LocalBattleSession.prefab");
            try
            {
                LocalHealthBarView[] bars = root.GetComponentsInChildren<LocalHealthBarView>(true);
                Assert.That(bars.Length, Is.GreaterThanOrEqualTo(23));
                foreach (LocalHealthBarView bar in bars)
                {
                    SerializedObject serialized = new SerializedObject(bar);
                    Image fill = (Image)serialized.FindProperty("fill").objectReferenceValue;
                    Image damage = (Image)serialized.FindProperty("damageFill").objectReferenceValue;
                    LocalHealthBarTicks ticks = (LocalHealthBarTicks)serialized.FindProperty("ticks").objectReferenceValue;
                    Assert.That(fill, Is.Not.Null);
                    Assert.That(damage, Is.Not.Null);
                    Assert.That(ticks, Is.Not.Null);
                    Assert.That(fill, Is.Not.SameAs(damage));
                    Assert.That(fill.transform.parent, Is.SameAs(bar.transform));
                    Assert.That(damage.transform.parent, Is.SameAs(bar.transform));
                    Assert.That(ticks.transform.parent, Is.SameAs(bar.transform));
                    Assert.That(fill.type, Is.EqualTo(Image.Type.Simple));
                    Assert.That(damage.type, Is.EqualTo(Image.Type.Simple));
                    Assert.That(fill.raycastTarget || damage.raycastTarget || ticks.raycastTarget, Is.False);
                    Assert.That(ticks.transform.GetSiblingIndex(), Is.GreaterThan(damage.transform.GetSiblingIndex()));
                    bool roster = bar.GetComponentInParent<LocalRosterCard>() != null || bar.GetComponentInParent<LocalBaseStatusView>() != null;
                    Assert.That(ticks.enabled, Is.EqualTo(!roster));
                }
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        [Test]
        public void ApGaugeCropKeepsEveryVisiblePixelFromTheCanonicalIcon()
        {
            LocalHudIcons icons = AssetDatabase.LoadAssetAtPath<LocalHudIcons>(GameDefinitions.AssetRoot + "Data/LocalHudIcons.asset");
            Sprite source = icons.Get(HudIcon.AP);
            Sprite cropped = AssetDatabase.LoadAssetAtPath<Sprite>(GameDefinitions.AssetRoot + "Art/UI/Icons/ApGauge.asset");
            Assert.That(cropped.texture, Is.SameAs(source.texture));
            Assert.That(source.rect.size, Is.EqualTo(new Vector2(256, 256)));
            Assert.That(cropped.rect.width, Is.LessThan(source.rect.width));
            Assert.That(cropped.rect.height, Is.LessThan(source.rect.height));
            Texture2D image = new Texture2D(2, 2);
            try
            {
                ImageConversion.LoadImage(image, File.ReadAllBytes(AssetDatabase.GetAssetPath(source)));
                Color32[] pixels = image.GetPixels32();
                for (int y = 0; y < image.height; y++)
                {
                    for (int x = 0; x < image.width; x++)
                    {
                        if (pixels[y * image.width + x].a > 0 && !cropped.rect.Contains(new Vector2(x + 0.5f, y + 0.5f)))
                        {
                            Assert.Fail("The gauge crop clips a visible AP pixel.");
                        }
                    }
                }
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(image);
            }
        }

        [Test]
        public void InlineAtlasContainsTheExactCanonicalHudIconPixels()
        {
            LocalHudIcons icons = AssetDatabase.LoadAssetAtPath<LocalHudIcons>(GameDefinitions.AssetRoot + "Data/LocalHudIcons.asset");
            TMP_SpriteAsset inline = AssetDatabase.LoadAssetAtPath<TMP_SpriteAsset>(GameDefinitions.AssetRoot + "Data/LocalInlineIcons.asset");
            Assert.That(inline.spriteCharacterTable.Count, Is.EqualTo(Enum.GetValues(typeof(HudIcon)).Length));
            Texture2D atlas = new Texture2D(2, 2);
            Texture2D source = new Texture2D(2, 2);
            try
            {
                ImageConversion.LoadImage(atlas, File.ReadAllBytes(AssetDatabase.GetAssetPath(inline.spriteSheet)));
                foreach (HudIcon icon in Enum.GetValues(typeof(HudIcon)))
                {
                    ImageConversion.LoadImage(source, File.ReadAllBytes(AssetDatabase.GetAssetPath(icons.Get(icon))));
                    TMP_SpriteCharacter character = inline.spriteCharacterTable[(int)icon];
                    Assert.That(character.name, Is.EqualTo(icon.ToString()));
                    UnityEngine.TextCore.GlyphRect rect = character.glyph.glyphRect;
                    CollectionAssert.AreEqual(source.GetPixels(), atlas.GetPixels(rect.x, rect.y, rect.width, rect.height), icon.ToString());
                }
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(source);
                UnityEngine.Object.DestroyImmediate(atlas);
            }
        }

        [Test]
        public void CanonicalIconsAreTransparentSquareSpritesAndHaveOneActionMapping()
        {
            LocalHudIcons icons = AssetDatabase.LoadAssetAtPath<LocalHudIcons>(GameDefinitions.AssetRoot + "Data/LocalHudIcons.asset");
            foreach (HudIcon icon in Enum.GetValues(typeof(HudIcon)))
            {
                Sprite sprite = icons.Get(icon);
                Assert.That(sprite, Is.Not.Null, icon.ToString());
                Assert.That(sprite.texture.width, Is.EqualTo(256));
                Assert.That(sprite.texture.height, Is.EqualTo(256));
                TextureImporter importer = (TextureImporter)AssetImporter.GetAtPath(AssetDatabase.GetAssetPath(sprite));
                Assert.That(importer.textureType, Is.EqualTo(TextureImporterType.Sprite));
                Assert.That(importer.alphaIsTransparency, Is.True);
                Assert.That(importer.mipmapEnabled, Is.False);
            }
            Assert.That(icons.ForAction(BattleAction.Move), Is.SameAs(icons.Get(HudIcon.Move)));
            Assert.That(icons.ForAction(BattleAction.Attack), Is.SameAs(icons.Get(HudIcon.Attack)));
            Assert.That(icons.ForAction(BattleAction.Skill), Is.SameAs(icons.Get(HudIcon.Skill)));
        }

        [Test]
        public void MainPanelAndCraftPopupDoNotDependOnTheConditionalCommandPanel()
        {
            GameObject root = PrefabUtility.LoadPrefabContents(GameDefinitions.AssetRoot + "Prefabs/LocalBattleSession.prefab");
            try
            {
                Transform main = root.GetComponentsInChildren<Transform>(true).Single(t => t.name == "AP and inventory");
                Transform commands = root.GetComponentsInChildren<Transform>(true).Single(t => t.name == "Command panel");
                Assert.That(commands.gameObject.activeSelf, Is.False);
                Assert.That(main.GetComponentInChildren<LocalReadyButtonView>(true), Is.Not.Null);
                Assert.That(main.IsChildOf(commands), Is.False);
                Assert.That(root.GetComponentInChildren<LocalEquipmentView>(true).transform.IsChildOf(commands), Is.False);
                LocalActionDetailsView details = root.GetComponentInChildren<LocalActionDetailsView>(true);
                Assert.That(details.GetComponentsInChildren<LocalStatTooltip>(true).Length, Is.EqualTo(3));
                Assert.That(details.GetComponentInChildren<LocalActionTextTooltip>(true), Is.Not.Null);
                Assert.That(details.transform.Find("Stat Damage"), Is.Null);
                Assert.That(details.transform.Find("Stat Range"), Is.Null);
                Assert.That(details.transform.Find("Stat Area"), Is.Null);
                Assert.That(root.GetComponentsInChildren<Image>(true).Count(image => image.name == "World order icon"), Is.EqualTo(5));
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        [Test]
        public void SelectionPortraitHasItsBorderAndRosterFramesSurroundWholeCards()
        {
            GameObject root = PrefabUtility.LoadPrefabContents(GameDefinitions.AssetRoot + "Prefabs/LocalBattleSession.prefab");
            try
            {
                foreach (Image border in root.GetComponentsInChildren<Image>(true)
                    .Where(image => image.name == "Team accent" || image.name == "Selected portrait frame"))
                {
                    if (border.name == "Team accent")
                    {
                        Assert.That(border.sprite.name, Is.EqualTo("BottomRightCutFrame"));
                        Assert.That(border.fillCenter, Is.False);
                        Assert.That(border.rectTransform.anchorMin, Is.EqualTo(Vector2.zero));
                        Assert.That(border.rectTransform.anchorMax, Is.EqualTo(Vector2.one));
                        Assert.That(border.rectTransform.offsetMin, Is.EqualTo(Vector2.zero));
                        Assert.That(border.rectTransform.offsetMax, Is.EqualTo(Vector2.zero));
                        continue;
                    }

                    string portraitName = border.name == "Team accent" ? "Portrait" : "Selected portrait";
                    RectTransform portrait = (RectTransform)border.transform.parent.Find(portraitName);
                    Assert.That(border.sprite.name, Is.EqualTo("BottomRightCutFrame"));
                    Assert.That(border.sprite.border, Is.EqualTo(new Vector4(16, 22, 22, 16)));
                    Assert.That(border.fillCenter, Is.False);
                    Assert.That(border.pixelsPerUnitMultiplier, Is.EqualTo(1));
                    Assert.That(border.rectTransform.anchorMin, Is.EqualTo(portrait.anchorMin));
                    Assert.That(border.rectTransform.anchorMax, Is.EqualTo(portrait.anchorMax));
                    Assert.That(border.rectTransform.offsetMin, Is.EqualTo(portrait.offsetMin - Vector2.one * 2));
                    Assert.That(border.rectTransform.offsetMax, Is.EqualTo(portrait.offsetMax + Vector2.one * 2));
                }
                Assert.That(root.GetComponentsInChildren<Transform>(true).Single(child => child.name == "Command accent").gameObject.activeSelf, Is.False);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        [Test]
        public void RosterPortraitsAndHealthMatchAcrossTeamsAndOwnOrdersHaveNoBackdrop()
        {
            GameObject root = PrefabUtility.LoadPrefabContents(GameDefinitions.AssetRoot + "Prefabs/LocalBattleSession.prefab");
            try
            {
                LocalRosterCard[] cards = root.GetComponentsInChildren<LocalRosterCard>(true);
                LocalRosterCard enemy = cards.First(card => card.name.StartsWith("Enemy", StringComparison.Ordinal));
                foreach (LocalRosterCard card in cards)
                {
                    foreach (string name in new[] { "Portrait", "Roster portrait surface", "Health", "HP heart", "Health track" })
                    {
                        RectTransform rect = (RectTransform)card.transform.Find(name);
                        RectTransform reference = (RectTransform)enemy.transform.Find(name);
                        Assert.That(rect.anchorMin, Is.EqualTo(reference.anchorMin), name);
                        Assert.That(rect.anchorMax, Is.EqualTo(reference.anchorMax), name);
                        Assert.That(rect.offsetMin, Is.EqualTo(reference.offsetMin), name);
                        Assert.That(rect.offsetMax, Is.EqualTo(reference.offsetMax), name);
                    }
                    Assert.That(card.transform.Find("Roster portrait frame"), Is.Null);
                    Assert.That(card.transform.Find("Portrait").GetComponent<Image>().preserveAspect, Is.True);
                    RectTransform badge = (RectTransform)card.transform.Find("Reserved action badge");
                    Assert.That(badge.rect.height, Is.GreaterThanOrEqualTo(24));
                    Assert.That(badge.offsetMin.x, Is.EqualTo(-badge.offsetMax.x));
                    Assert.That(badge.GetComponent<Image>().color.a, Is.Zero);
                    Assert.That(badge.Find("Tech frame"), Is.Null);
                    Assert.That(card.transform.Find("Observation age").GetComponent<Image>().sprite.name, Is.EqualTo("RoundBadge"));
                }
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }
    }
}
