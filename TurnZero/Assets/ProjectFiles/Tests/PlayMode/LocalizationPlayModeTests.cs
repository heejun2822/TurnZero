using System.Collections;
using System.Linq;
using NUnit.Framework;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Localization.Settings;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace TurnZero.Tests
{
    public sealed class LocalizationPlayModeTests
    {
        private LocalTestLocale localeScope;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            localeScope = new LocalTestLocale();
            PlayerPrefs.DeleteKey(GameDefinitions.LanguagePreference);
            yield return SceneManager.LoadSceneAsync(GameDefinitions.LocalLobbyScenePath);
            yield return LocalTestLocale.WaitForUi();
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            localeScope.Dispose();
            yield return null;
        }

        [UnityTest]
        public IEnumerator FreshLobbyDefaultsToKoreanAndAssignsFontsByRole()
        {
            Assert.That(LocalizationSettings.SelectedLocale.Identifier.Code, Is.EqualTo("ko"));
            Assert.That(GameText.LocaleCode, Is.EqualTo("ko"));
            Assert.That(LocalErrorText.From("Choose another living, movable ally.").ToString(), Is.EqualTo(GameText.Get("message.error.swap")));
            Assert.That(GameObject.Find("Start deployment").GetComponentInChildren<TMP_Text>().text, Is.EqualTo("경기 시작"));
            Assert.That(GameObject.Find("Setup title").GetComponent<TMP_Text>().font.name, Is.EqualTo("Pretendard-Bold SDF"));
            Assert.That(GameObject.Find("Setup copy").GetComponent<TMP_Text>().font.name, Is.EqualTo("Pretendard-Regular SDF"));
            Assert.That(GameObject.Find("Start deployment").GetComponentInChildren<TMP_Text>().font.name, Is.EqualTo("Pretendard-Medium SDF"));
            Assert.That(GameObject.Find("Setup title").GetComponent<TMP_Text>().text, Does.Contain("로비"));
            LocalLobbySession lobby = Object.FindAnyObjectByType<LocalLobbySession>();
            Assert.That(GameObject.Find("Match mode").GetComponentInChildren<TMP_Text>().text,
                Is.EqualTo(GameText.Get(lobby.IsBotMatch ? "ui.mode.bot" : "ui.mode.local")));
            Assert.That(GameObject.Find("Battlefield 1").GetComponentInChildren<TMP_Text>().text, Does.Contain("사이버펑크"));
            Assert.That(GameObject.Find("P1 equipment slot 1").GetComponentInChildren<TMP_Text>().text, Does.Contain("포탈"));
            TMP_Text roster = lobby.GetComponentsInChildren<TMP_Text>().First(label => label.name == "Unit summary");
            Assert.That(roster.text, Does.Contain("뱅가드"));
            Assert.That(roster.font.name, Is.EqualTo("Pretendard-Regular SDF"));
            yield return null;
            LogAssert.NoUnexpectedReceived();
        }

        [UnityTest]
        public IEnumerator LanguageSwitchPersistsAcrossScenesAndRefreshesContentAndExistingMessages()
        {
            Click(GameObject.Find("Language selection").GetComponent<Button>());
            yield return LocalTestLocale.WaitForUi();
            Assert.That(GameText.LocaleCode, Is.EqualTo("en"));
            Assert.That(GameObject.Find("Start deployment").GetComponentInChildren<TMP_Text>().text, Is.EqualTo("START MATCH"));
            Assert.That(GameObject.Find("Battlefield 1").GetComponentInChildren<TMP_Text>().text, Does.Contain("Cyberpunk Depot"));
            Click(GameObject.Find("Quick deploy").GetComponent<Button>());
            float deadline = Time.realtimeSinceStartup + 10;
            while ((SceneManager.GetActiveScene().path != GameDefinitions.LocalBattleScenePath || LocalSceneFlow.IsLoading) && Time.realtimeSinceStartup < deadline)
            {
                yield return null;
            }

            yield return LocalTestLocale.WaitForUi();
            BattleSession session = Object.FindAnyObjectByType<BattleSession>();
            Assert.That(session, Is.Not.Null);
            Assert.That(GameText.LocaleCode, Is.EqualTo("en"));
            deadline = Time.realtimeSinceStartup + 10;
            while (session.Match.Phase != BattlePhase.Planning && Time.realtimeSinceStartup < deadline)
            {
                yield return null;
            }

            session.Events.Select(1);
            session.Events.SetAction(BattleAction.Skill);
            Assert.That(GameObject.Find("Action title").GetComponent<TMP_Text>().text, Is.EqualTo("BREACH"));
            foreach (int id in new[] { 3, 4 })
            {
                BattleUnit actor = session.View.FindUnit(id);
                Assert.That(session.Match.Queue(0, session.View.Turn, new BattleOrder
                {
                    UnitId = id,
                    Action = BattleAction.Skill,
                    Target = actor.Cell
                }, out string error), Is.True, error);
            }

            session.Events.SetAction(BattleAction.Skill);
            Assert.That(session.Message, Does.Contain("Not enough available AP"));
            session.Events.Help();
            Click(session.GetComponentsInChildren<Button>(true).Single(button => button.name == "Language selection"));
            yield return LocalTestLocale.WaitForUi();
            Assert.That(GameText.LocaleCode, Is.EqualTo("ko"));
            Assert.That(session.Message, Does.Contain("AP가 부족"));
            Assert.That(GameObject.Find("Pause timer").GetComponentInChildren<TMP_Text>().text, Is.EqualTo("P / 일시정지"));
            Assert.That(GameObject.Find("Resolve").GetComponentInChildren<TMP_Text>().text, Is.EqualTo("SPACE / 시뮬레이션"));
            Assert.That(GameObject.Find("Debug vision").GetComponentInChildren<TMP_Text>().text, Is.EqualTo("시야 / 플레이어"));
            Assert.That(GameObject.Find("Action title").GetComponent<TMP_Text>().text, Is.EqualTo("대기"));
            Assert.That(LocalContentText.Action(session.Rules, session.Selected, BattleAction.Skill), Is.EqualTo("돌파"));
            Assert.That(LocalActionDescription.Body(session.Rules, session.Selected, BattleAction.Skill), Does.Contain("피해"));
            LocalMessage history = new LocalMessage("message.log", 5, new LocalMessage("message.hit", "P1 #1", new LocalMessage("content.skill.CHR-01"), 6));
            Assert.That(history.ToString(), Does.Contain("돌파").And.Contain("피해 6"));
            session.Events.Lobby();
            deadline = Time.realtimeSinceStartup + 10;
            while ((SceneManager.GetActiveScene().path != GameDefinitions.LocalLobbyScenePath || LocalSceneFlow.IsLoading) && Time.realtimeSinceStartup < deadline)
            {
                yield return null;
            }

            yield return LocalTestLocale.WaitForUi();
            Assert.That(GameText.LocaleCode, Is.EqualTo("ko"));
            Assert.That(GameObject.Find("Start deployment").GetComponent<Button>().interactable, Is.True);
            LogAssert.NoUnexpectedReceived();
        }

        private static void Click(Button button)
        {
            button.OnPointerClick(new PointerEventData(EventSystem.current) { button = PointerEventData.InputButton.Left });
        }
    }
}
