using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace TurnZero.Tests
{
    public sealed class LocalSceneFlowTests
    {
        private LocalTestLocale localeScope;
        private LocalLobbySession lobby;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            localeScope = new LocalTestLocale();
            yield return localeScope.Initialize("en");
            yield return SceneManager.LoadSceneAsync(GameDefinitions.LocalLobbyScenePath);
            yield return null;
            lobby = Object.FindAnyObjectByType<LocalLobbySession>();

            if (lobby.IsBotMatch)
            {
                lobby.ToggleMode();
            }

            lobby.Setup.MapIndex = 0;

            for (int player = 0; player < GameDefinitions.PlayerCount; player++)
            {
                lobby.Setup.EquipmentDecks[player] = new[] { 0, 1, 2, -1, -1 };
            }
        }

        [TearDown]
        public void RestoreLocale()
        {
            localeScope.Dispose();
        }

        [UnityTest]
        public IEnumerator LobbyHasOnlySetupAndTransfersAnIsolatedSelectionToBattle()
        {
            Assert.That(Object.FindAnyObjectByType<BattleSession>(), Is.Null);
            Assert.That(Object.FindAnyObjectByType<LocalFieldMap>(), Is.Null);
            Assert.That(Object.FindObjectsByType<EventSystem>(FindObjectsSortMode.None).Length, Is.EqualTo(1));
            GameObject.Find("Battlefield 2").GetComponent<Button>().onClick.Invoke();
            GameObject.Find("Battlefield 3").GetComponent<Button>().onClick.Invoke();
            GameObject.Find("P1 equipment slot 1").GetComponent<Button>().onClick.Invoke();
            LocalMatchSetup selection = lobby.Setup;
            Assert.That(selection.EquipmentDecks[0][0], Is.EqualTo(-1));
            GameObject.Find("Start deployment").GetComponent<Button>().onClick.Invoke();
            Assert.That(LocalSceneFlow.IsLoading, Is.True);
            selection.MapIndex = 0;
            selection.EquipmentDecks[0][0] = 0;
            yield return WaitForScene(GameDefinitions.LocalBattleScenePath);

            BattleSession battle = Object.FindAnyObjectByType<BattleSession>();
            Assert.That(lobby == null, Is.True);
            Assert.That(battle.Match.Phase, Is.EqualTo(BattlePhase.BasePlacement));
            Assert.That(battle.MapIndex, Is.EqualTo(2));
            Assert.That(battle.Field, Is.SameAs(battle.Configuration.Fields[2]));
            Assert.That(battle.Match.Rules.Walls, Is.EquivalentTo(battle.Configuration.CreateRules(2).Walls));
            CollectionAssert.AreEqual(new[] { 1, 2 }, battle.Match.DebugSnapshot().EquipmentDecks[0]);
            Assert.That(Object.FindAnyObjectByType<LocalBattleSetupView>(), Is.Null);
            Assert.That(Object.FindObjectsByType<EventSystem>(FindObjectsSortMode.None).Length, Is.EqualTo(1));
            LogAssert.NoUnexpectedReceived();
        }

        [UnityTest]
        public IEnumerator EmptyDeckBlocksSceneLoadAndShowsAUsefulMessage()
        {
            lobby.Setup.EquipmentDecks[0] = new[] { -1, -1, -1, -1, -1 };
            lobby.StartMatch();
            yield return null;
            Assert.That(SceneManager.GetActiveScene().path, Is.EqualTo(GameDefinitions.LocalLobbyScenePath));
            Assert.That(LocalSceneFlow.IsLoading, Is.False);
            Assert.That(lobby.Message, Does.Contain("at least one"));
        }

        [UnityTest]
        public IEnumerator BotSetupLocksOpponentAndQuickStartPlansWithoutManualOpponentInput()
        {
            GameObject.Find("Match mode").GetComponent<Button>().onClick.Invoke();
            Assert.That(lobby.IsBotMatch, Is.True);
            Button map = GameObject.Find("Battlefield 3").GetComponent<Button>();
            Assert.That(map.interactable, Is.True);
            map.onClick.Invoke();
            lobby.CycleDeck(1, 0);
            Assert.That(lobby.Setup.MapIndex, Is.EqualTo(2));
            Assert.That(lobby.Setup.EquipmentDecks[1][0], Is.Zero);
            Assert.That(GameObject.Find("P2 equipment slot 1").GetComponent<Button>().interactable, Is.False);
            GameObject.Find("Quick deploy").GetComponent<Button>().onClick.Invoke();
            yield return WaitForScene(GameDefinitions.LocalBattleScenePath);
            BattleSession battle = Object.FindAnyObjectByType<BattleSession>();
            float deadline = Time.realtimeSinceStartup + 5;

            while (battle.Match.Phase != BattlePhase.Planning && Time.realtimeSinceStartup < deadline)
            {
                yield return null;
            }

            Assert.That(battle.Match.Phase, Is.EqualTo(BattlePhase.Planning));
            Assert.That(battle.IsBotMatch, Is.True);
            Assert.That(battle.MapIndex, Is.EqualTo(2));
            Assert.That(battle.BotPlanningCount, Is.EqualTo(1));
            Assert.That(battle.BotPlan.Decisions.All(decision => decision.Accepted), Is.True);
            Assert.That(battle.Player, Is.Zero);
        }

        [UnityTest]
        public IEnumerator ReturnToLobbyKeepsSelectionAndNewMatchDiscardsOldBattleState()
        {
            lobby.ToggleMode();
            lobby.SetField(2);
            lobby.QuickStart();
            yield return WaitForScene(GameDefinitions.LocalBattleScenePath);
            BattleSession oldBattle = Object.FindAnyObjectByType<BattleSession>();
            BattleEvents oldEvents = oldBattle.Events;
            oldBattle.Events.Reveal();
            GameObject.Find("Controls").GetComponent<Button>().onClick.Invoke();
            GameObject.Find("Restart").GetComponent<Button>().onClick.Invoke();
            yield return WaitForScene(GameDefinitions.LocalLobbyScenePath);
            Assert.That(oldBattle == null, Is.True);
            lobby = Object.FindAnyObjectByType<LocalLobbySession>();
            Assert.That(lobby.IsBotMatch, Is.True);
            Assert.That(lobby.Setup.MapIndex, Is.EqualTo(2));
            Button mode = GameObject.Find("Match mode").GetComponent<Button>();
            Button start = GameObject.Find("Start deployment").GetComponent<Button>();
            Assert.That(mode.interactable, Is.True, "Lobby controls must unlock after the scene has finished loading.");
            Assert.That(start.interactable, Is.True);
            mode.OnPointerClick(new PointerEventData(EventSystem.current) { button = PointerEventData.InputButton.Left });
            Assert.That(lobby.IsBotMatch, Is.False);
            start.OnPointerClick(new PointerEventData(EventSystem.current) { button = PointerEventData.InputButton.Left });
            yield return WaitForScene(GameDefinitions.LocalBattleScenePath);
            BattleSession nextBattle = Object.FindAnyObjectByType<BattleSession>();
            oldEvents.Ready();
            oldEvents.Resolve();
            oldEvents.Restart();
            Assert.That(nextBattle.IsBotMatch, Is.False);
            Assert.That(nextBattle.Match.Phase, Is.EqualTo(BattlePhase.BasePlacement));
            Assert.That(nextBattle.Match.Turn, Is.Zero);
            Assert.That(nextBattle.RevealAll, Is.False);
            Assert.That(nextBattle.BotPlan, Is.Null);
            Assert.That(nextBattle.History, Is.Empty);
            Assert.That(nextBattle.View.Ready, Is.False);
            LogAssert.NoUnexpectedReceived();
        }

        [UnityTest]
        public IEnumerator DoubleStartDoesNotCreateMultipleSceneSessions()
        {
            lobby.StartMatch();
            lobby.StartMatch();
            Assert.That(lobby.Message, Does.Contain("already loading"));
            yield return WaitForScene(GameDefinitions.LocalBattleScenePath);
            Assert.That(Object.FindObjectsByType<BattleSession>(FindObjectsSortMode.None).Length, Is.EqualTo(1));
            Assert.That(Object.FindAnyObjectByType<LocalLobbySession>(), Is.Null);
        }

        private static IEnumerator WaitForScene(string path)
        {
            float deadline = Time.realtimeSinceStartup + 5;

            while ((SceneManager.GetActiveScene().path != path || LocalSceneFlow.IsLoading) && Time.realtimeSinceStartup < deadline)
            {
                yield return null;
            }

            yield return null;
            Assert.That(SceneManager.GetActiveScene().path, Is.EqualTo(path));
            Assert.That(LocalSceneFlow.IsLoading, Is.False);
            yield return LocalTestLocale.WaitForUi();
        }
    }
}
