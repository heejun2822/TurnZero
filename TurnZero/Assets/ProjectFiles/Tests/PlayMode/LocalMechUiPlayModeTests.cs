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
            Assert.That(field.transform.Find("Tech frame").GetComponent<Image>().color, Is.EqualTo(LocalUiPalette.Focus));
            Assert.That(Button("Battlefield 1").transform.Find("Tech frame").GetComponent<Image>().color, Is.EqualTo(LocalUiPalette.Edge));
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
            Assert.That(Button("Ready").targetGraphic.color, Is.EqualTo(LocalUiPalette.Primary));
            Assert.That(Button("Action Skill").GetComponent<Image>().color, Is.EqualTo(LocalUiPalette.Focus));
            Assert.That(hud.GetComponentsInChildren<TMP_Text>(true).Single(text => text.name == "AP available").color,
                Is.EqualTo(LocalUiPalette.Ally));
            Assert.That(hud.GetComponentsInChildren<TMP_Text>(true).Single(text => text.name == "AP reserved").color,
                Is.EqualTo(LocalUiPalette.Reserved));
            Assert.That(hud.GetComponentsInChildren<Image>(true).Single(image => image.name == "Selected portrait frame").color,
                Is.EqualTo(LocalUiPalette.Ally));
            session.Events.Tile(session.Selected.Cell);
            Assert.That(session.View.FindOrder(3).Action, Is.EqualTo(BattleAction.Skill));
            Assert.That(Button("Action Skill").GetComponent<Image>().color, Is.EqualTo(LocalUiPalette.Reserved));
            session.Events.ClearSelection();
            yield return null;
            Assert.That(hud.GetComponentInChildren<LocalActionDetailsView>(true).gameObject.activeInHierarchy, Is.False);
            Assert.That(main.gameObject.activeInHierarchy, Is.True);
            Assert.That(main.anchorMin, Is.EqualTo(minimum));
            Assert.That(main.anchorMax, Is.EqualTo(maximum));
            Assert.That(main.GetComponentInChildren<LocalReadyButtonView>(true), Is.Not.Null);
            foreach (Image decoration in hud.GetComponentsInChildren<Image>(true).Where(image => image.name == "Tech frame"))
            {
                Assert.That(decoration.raycastTarget, Is.False);
            }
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
