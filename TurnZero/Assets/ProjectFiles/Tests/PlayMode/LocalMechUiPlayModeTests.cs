using System.Collections;
using System.Linq;
using NUnit.Framework;
using TMPro;
using UnityEngine;
using UnityEngine.Localization.Settings;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace TurnZero.Tests
{
    public sealed class LocalMechUiPlayModeTests
    {
        private LocalTestLocale locale;
        private LocalLobbySession lobby;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            locale = new LocalTestLocale();
            yield return locale.Initialize("ko");
            yield return SceneManager.LoadSceneAsync(GameDefinitions.LocalLobbyScenePath);
            yield return Ready();
            lobby = Object.FindFirstObjectByType<LocalLobbySession>();
            if (lobby.IsBotMatch)
            {
                lobby.ToggleMode();
            }
            for (int owner = 0; owner < GameDefinitions.PlayerCount; owner++)
            {
                lobby.Setup.EquipmentDecks[owner] = new[] { 0, 1, 2, -1, -1 };
            }
            lobby.SetField(0);
        }

        [TearDown]
        public void RestoreLocale()
        {
            locale.Dispose();
        }

        [UnityTest]
        public IEnumerator LobbySelectionAndRosterStayLiveAcrossLanguageChanges()
        {
            Button field = Button("Battlefield 2");
            field.onClick.Invoke();
            Assert.That(lobby.Setup.MapIndex, Is.EqualTo(1));
            Assert.That(field.transform.Find("DiagonalCutLayers/Frame").GetComponent<Image>().color, Is.EqualTo(LocalUiPalette.Focus));
            Assert.That(Button("Battlefield 1").transform.Find("DiagonalCutLayers/Frame").GetComponent<Image>().color, Is.EqualTo(LocalUiPalette.Edge));
            TMP_Text[] labels = lobby.GetComponentsInChildren<TMP_Text>(true).Where(label => label.name == "Unit summary").ToArray();
            Assert.That(labels.Length, Is.EqualTo(GameDefinitions.CharactersPerTeam));
            string first = labels[0].text;
            StringAssert.Contains(LocalContentText.Character(lobby.Rules.Characters[0]), first);
            StringAssert.Contains(lobby.Rules.Characters[0].Health + " HP", first);
            Button("Language selection").onClick.Invoke();
            yield return Ready();
            Assert.That(LocalizationSettings.SelectedLocale.Identifier.Code, Is.EqualTo("en"));
            Assert.That(labels[0].text, Is.Not.EqualTo(first));
            StringAssert.Contains(LocalContentText.Character(lobby.Rules.Characters[0]), labels[0].text);
            Assert.That(lobby.Setup.MapIndex, Is.EqualTo(1));
            int previous = lobby.Setup.EquipmentDecks[0][0];
            Button("P1 equipment slot 1").onClick.Invoke();
            Assert.That(lobby.Setup.EquipmentDecks[0][0], Is.Not.EqualTo(previous));
        }

        [UnityTest]
        public IEnumerator QuickDeployKeepsTheBattleFieldClearAndTheMainPanelFixed()
        {
            Button("Quick deploy").onClick.Invoke();
            float deadline = Time.realtimeSinceStartup + 20;
            BattleSession session = null;
            while (Time.realtimeSinceStartup < deadline)
            {
                session = Object.FindFirstObjectByType<BattleSession>();
                if (session != null && session.View.Phase == BattlePhase.Planning)
                {
                    break;
                }
                yield return null;
            }
            Assert.That(session, Is.Not.Null);
            yield return Ready();
            LocalBattleHud hud = Object.FindFirstObjectByType<LocalBattleHud>();
            RectTransform main = hud.GetComponentsInChildren<RectTransform>(true).Single(rect => rect.name == "AP and inventory");
            Vector2 minimum = main.anchorMin;
            Vector2 maximum = main.anchorMax;
            session.Events.Select(3);
            session.Events.SetAction(BattleAction.Skill);
            yield return null;
            Assert.That(hud.GetComponentInChildren<LocalActionDetailsView>(true).gameObject.activeInHierarchy, Is.True);
            Assert.That(Button("Ready").targetGraphic.color, Is.EqualTo(LocalUiPalette.Command));
            Canvas.ForceUpdateCanvases();
            RectTransform settings = (RectTransform)Button("Controls").transform;
            Assert.That(settings.rect.width, Is.EqualTo(settings.rect.height).Within(0.01f));
            Assert.That(settings.rect.height, Is.EqualTo(((RectTransform)Button("Ready").transform).rect.height).Within(0.01f));
            LocalRosterCard[] cards = hud.GetComponentsInChildren<LocalRosterCard>(true);
            RectTransform ownCard = (RectTransform)cards.First(card => card.name.StartsWith("Own")).transform;
            RectTransform enemyCard = (RectTransform)cards.First(card => card.name.StartsWith("Enemy")).transform;
            Assert.That(ownCard.rect.width, Is.EqualTo(enemyCard.rect.width).Within(0.01f));
            Assert.That(ownCard.rect.height, Is.GreaterThan(enemyCard.rect.height));
            foreach (string name in new[] { "Portrait", "Health", "Health track" })
            {
                Assert.That(((RectTransform)ownCard.Find(name)).rect.size,
                    Is.EqualTo(((RectTransform)enemyCard.Find(name)).rect.size));
            }
            foreach (LocalRosterCard card in cards)
            {
                RectTransform portrait = (RectTransform)card.transform.Find("Portrait");
                Assert.That(portrait.rect.width, Is.EqualTo(portrait.rect.height).Within(0.01f));
                Assert.That(card.transform.Find("HP heart").GetComponent<Image>().color,
                    Is.EqualTo(card.transform.Find("Health track/Health fill").GetComponent<Image>().color));
            }

            foreach (string counter in new[] { "AP available", "AP reserved" })
            {
                RectTransform amount = (RectTransform)main.Find(counter);
                RectTransform label = (RectTransform)main.Find(counter + " label");
                Assert.That(label.anchorMin.x, Is.GreaterThan(amount.anchorMax.x));
                Assert.That(label.anchorMin.y, Is.EqualTo(amount.anchorMin.y));
                Assert.That(label.anchorMax.y, Is.EqualTo(amount.anchorMax.y));
            }

            Assert.That(Button("Action Skill").GetComponent<Image>().color, Is.EqualTo(LocalUiPalette.Focus));
            Assert.That(hud.GetComponentsInChildren<Transform>(true).Any(node => node.name == "State rail"), Is.False);
            Assert.That(hud.GetComponentsInChildren<TMP_Text>(true).Single(text => text.name == "AP available").color,
                Is.EqualTo(LocalUiPalette.Ally));
            Assert.That(hud.GetComponentsInChildren<TMP_Text>(true).Single(text => text.name == "AP reserved").color,
                Is.EqualTo(LocalUiPalette.Reserved));
            Assert.That(hud.GetComponentsInChildren<Image>(true).Single(image => image.name == "Selected portrait frame").color,
                Is.EqualTo(LocalUiPalette.Ally));
            session.Events.Tile(session.Selected.Cell);
            Assert.That(session.View.FindOrder(3).Action, Is.EqualTo(BattleAction.Skill));
            Assert.That(Button("Action Skill").GetComponent<Image>().color, Is.EqualTo(LocalUiPalette.Reserved));
            Assert.That(hud.GetComponentsInChildren<Transform>(true).Any(node => node.name == "State rail"), Is.False);
            session.Events.ClearSelection();
            yield return null;
            Assert.That(hud.GetComponentInChildren<LocalActionDetailsView>(true).gameObject.activeInHierarchy, Is.False);
            Assert.That(main.gameObject.activeInHierarchy, Is.True);
            Assert.That(main.anchorMin, Is.EqualTo(minimum));
            Assert.That(main.anchorMax, Is.EqualTo(maximum));
            Assert.That(main.GetComponentInChildren<LocalReadyButtonView>(true), Is.Not.Null);
            foreach (Image decoration in hud.GetComponentsInChildren<Image>(true).Where(image => image.name == "Frame" || image.name == "Decoration"))
            {
                Assert.That(decoration.raycastTarget, Is.False);
            }

            Image hatches = Button("Ready").transform.Find("ReadyButtonLayers/Decoration").GetComponent<Image>();
            Assert.That(hatches.color, Is.EqualTo(LocalUiPalette.Ally));
            Button("Ready").onClick.Invoke();
            Assert.That(session.View.Ready, Is.True);
            Assert.That(hatches.color, Is.EqualTo(LocalUiPalette.Reserved));
            Button("Ready").onClick.Invoke();
            Assert.That(session.View.Ready, Is.False);
            Assert.That(hatches.color, Is.EqualTo(LocalUiPalette.Ally));
        }

        private static Button Button(string name)
        {
            return Object.FindObjectsByType<Button>(FindObjectsInactive.Include, FindObjectsSortMode.None).Single(button => button.name == name);
        }

        private static IEnumerator Ready()
        {
            float deadline = Time.realtimeSinceStartup + 20;
            LocalLocalizationView view = Object.FindFirstObjectByType<LocalLocalizationView>();
            while (view != null && !view.IsReady && Time.realtimeSinceStartup < deadline)
            {
                yield return null;
            }
            Assert.That(view == null || view.IsReady, Is.True, "UI localization did not finish.");
        }
    }
}
