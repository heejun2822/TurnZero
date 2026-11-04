using System;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace TurnZero.Tests
{
    public sealed class LocalCompactHudAssetTests
    {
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
                Assert.That(root.GetComponentInChildren<LocalActionDetailsView>(true).GetComponentsInChildren<LocalStatTooltip>(true).Length, Is.EqualTo(6));
                Assert.That(root.GetComponentsInChildren<Image>(true).Count(image => image.name == "World order icon"), Is.EqualTo(5));
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        [Test]
        public void EveryOwnOrderBadgeHasCenteredAnchorsAndConsistentMargins()
        {
            GameObject root = PrefabUtility.LoadPrefabContents(GameDefinitions.AssetRoot + "Prefabs/LocalBattleSession.prefab");
            try
            {
                foreach (LocalRosterCard card in root.GetComponentsInChildren<LocalRosterCard>(true).Where(card => card.name.StartsWith("Own", StringComparison.Ordinal)))
                {
                    RectTransform badge = (RectTransform)card.transform.Find("Reserved action badge");
                    Assert.That(badge.anchorMin.x + badge.anchorMax.x, Is.EqualTo(1).Within(0.001f));
                    Assert.That(badge.anchorMin.x, Is.GreaterThan(0));
                    Assert.That(badge.anchorMax.x, Is.LessThan(1));
                    Assert.That(badge.anchorMin.y, Is.GreaterThan(0));
                    Assert.That(badge.anchorMax.y - badge.anchorMin.y, Is.EqualTo(0.24f).Within(0.001f));
                }
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }
    }
}
