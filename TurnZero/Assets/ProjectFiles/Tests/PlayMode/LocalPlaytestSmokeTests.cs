using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace TurnZero.Tests
{
    public sealed class LocalPlaytestSmokeTests
    {
        private LocalTestLocale localeScope;
        private BattleSession session;
        private GameObject root;
        private BattleConfiguration configuration;
        private InputSettings.BackgroundBehavior background;
        private string cancelInputSnapshot;
#if UNITY_EDITOR
        private InputSettings.EditorInputBehaviorInPlayMode editorInput;
        private bool applicationFocused;

#endif
        private static Button Button(string name)
        {
            return GameObject.Find("Local Battle").GetComponentsInChildren<Button>(true).Single(button => button.name == name);
        }

        private static TMP_Text Text(string name)
        {
            return GameObject.Find(name).GetComponent<TMP_Text>();
        }

        private static void AssertGroupedApRow(GridLayoutGroup gauge)
        {
            RectTransform parent = (RectTransform)gauge.transform;
            Image[] slots = gauge.GetComponentsInChildren<Image>();
            Vector3[] corners = new Vector3[4];
            float previousRight = parent.rect.xMin;
            float normalGap = 0;
            float groupGap = 0;
            float center = slots[0].rectTransform.anchoredPosition.y;
            for (int i = 0; i < slots.Length; i++)
            {
                RectTransform slot = slots[i].rectTransform;
                slot.GetWorldCorners(corners);
                float left = parent.InverseTransformPoint(corners[0]).x;
                float right = parent.InverseTransformPoint(corners[2]).x;
                Assert.That(slot.anchoredPosition.y, Is.EqualTo(center).Within(0.01f));
                if (i == 0)
                {
                    Assert.That(left, Is.EqualTo(parent.rect.xMin).Within(0.01f));
                }
                else
                {
                    float gap = left - previousRight;
                    Assert.That(gap, Is.GreaterThan(0));
                    if (i == 1)
                    {
                        normalGap = gap;
                    }
                    if (i == 5)
                    {
                        groupGap = gap;
                        Assert.That(groupGap, Is.GreaterThan(normalGap * 2));
                    }
                    Assert.That(gap, Is.EqualTo(i % 5 == 0 ? groupGap : normalGap).Within(0.01f));
                }
                previousRight = right;
            }
            Assert.That(previousRight, Is.EqualTo(parent.rect.xMax).Within(0.01f));
        }

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            localeScope = new LocalTestLocale();
            yield return localeScope.Initialize("en");
            background = InputSystem.settings.backgroundBehavior;
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;

#if UNITY_EDITOR
            editorInput = InputSystem.settings.editorInputBehaviorInPlayMode;
            applicationFocused = Application.isFocused;
            InputSystem.settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            UnityEditor.PlayModeWindow.SetCustomRenderingResolution(1600, 900, "TurnZero QA");

#endif
            yield return SceneManager.LoadSceneAsync("LocalBattle", LoadSceneMode.Single);
            yield return null;

            root = GameObject.Find("Local Battle");
            session = root.GetComponent<BattleSession>();

            configuration = Object.Instantiate(session.Configuration);
            configuration.TurnStartSeconds = 0;
            configuration.PlanningSeconds = 30;
            configuration.MoveSeconds = 0.01f;
            configuration.ActionSeconds = 0.01f;
            configuration.PhaseIntroSeconds = 0;
            configuration.ActionLeadSeconds = 0;
            configuration.ResultHoldSeconds = 0;

            session.Initialize(configuration);
            yield return null;
            yield return null;
            Canvas.ForceUpdateCanvases();
#if UNITY_EDITOR
            SetGameViewFocus(true);
#endif
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            localeScope.Dispose();
            Object.Destroy(root);
            Object.Destroy(configuration);
            InputSystem.settings.backgroundBehavior = background;

#if UNITY_EDITOR
            InputSystem.settings.editorInputBehaviorInPlayMode = editorInput;
            SetGameViewFocus(applicationFocused);
            UnityEditor.PlayModeWindow.SetCustomRenderingResolution(1600, 900, "TurnZero QA");
#endif
            yield return null;
        }

#if UNITY_EDITOR
        private static void SetGameViewFocus(bool focused)
        {
            // Synthetic input tests must also work while the editor's OS window is in the background.
            typeof(UnityEditorInternal.InternalEditorUtility).GetMethod(
                "OnGameViewFocus",
                System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic)
                .Invoke(null, new object[] { focused });
        }
#endif

        private IEnumerator Planning()
        {
            float deadline = Time.realtimeSinceStartup + 5;

            while (session.Match.Phase != BattlePhase.Planning &&
                session.Match.Phase != BattlePhase.Finished &&
                Time.realtimeSinceStartup < deadline)
            {
                yield return null;
            }

            Assert.That(session.Match.Phase == BattlePhase.Planning || session.Match.Phase == BattlePhase.Finished, Is.True);
        }

        [UnityTest]
        public IEnumerator HealthBarsResizeForFullPartialEmptyAndUnknownHealth()
        {
            session.Events.AutoDeploy();
            yield return Planning();

            LocalRosterCard card = GameObject.Find("Own card 1").GetComponent<LocalRosterCard>();
            RectTransform track = card.transform.Find("Health track").GetComponent<RectTransform>();
            Image fill = track.GetComponentsInChildren<Image>(true).Single(i => i.name == "Health fill");

            BattleView view = session.View;
            BattleUnit unit = view.Units.Single(u => u.Id == 1);

            int maximum = session.Rules.Characters[0].Health;

            Assert.That(fill.type, Is.EqualTo(Image.Type.Simple));

            foreach (int health in new[] { maximum, maximum / 2, 1, 0 })
            {
                unit.Health = health;
                card.Render(view);
                Canvas.ForceUpdateCanvases();

                Assert.That(fill.rectTransform.rect.width / track.rect.width, Is.EqualTo((float)health / maximum).Within(0.001f));
                Assert.That(fill.enabled, Is.EqualTo(health > 0));
                Mesh mesh = track.GetComponentInChildren<LocalHealthBarTicks>(true).canvasRenderer.GetMesh();
                Assert.That(mesh == null ? 0 : mesh.vertexCount, Is.Zero);
            }

            LocalRosterCard enemy = GameObject.Find("Enemy card 1").GetComponent<LocalRosterCard>();

            enemy.Render(view);

            Image unknown = enemy.GetComponentsInChildren<Image>(true).Single(i => i.name == "Health fill");

            Assert.That(unknown.type, Is.EqualTo(Image.Type.Simple));
            Assert.That(unknown.enabled, Is.True);
            Assert.That(enemy.transform.Find("Health").GetComponent<TMP_Text>().text, Is.EqualTo("14/14"));

            LocalHealthBarTicks enemyOverlay = enemy.GetComponentInChildren<LocalHealthBarTicks>(true);
            Assert.That(enemyOverlay.enabled, Is.False);
            Mesh enemyMesh = enemyOverlay.canvasRenderer.GetMesh();
            Assert.That(enemyMesh == null ? 0 : enemyMesh.vertexCount, Is.Zero);
            foreach (LocalBaseStatusView home in root.GetComponentsInChildren<LocalBaseStatusView>(true))
            {
                LocalHealthBarTicks frame = home.GetComponentInChildren<LocalHealthBarTicks>(true);
                Assert.That(frame.enabled, Is.False);
                Mesh mesh = frame.canvasRenderer.GetMesh();
                Assert.That(mesh == null ? 0 : mesh.vertexCount, Is.Zero);
            }

            LocalHealthBarView bar = track.GetComponent<LocalHealthBarView>();
            Image damage = track.GetComponentsInChildren<Image>(true).Single(image => image.name == "Phase damage fill");
            Rect frameBounds = track.rect;
            bar.Render(maximum - 3, maximum, LocalUiPalette.Ally, 3);
            Canvas.ForceUpdateCanvases();
            Assert.That(damage.enabled, Is.True);
            Assert.That(damage.rectTransform.rect.width / track.rect.width, Is.EqualTo(3f / maximum).Within(0.001f));
            Assert.That(damage.rectTransform.anchorMin.x, Is.EqualTo((float)(maximum - 3) / maximum).Within(0.001f));
            Assert.That(damage.rectTransform.anchorMax.x, Is.EqualTo(1));
            Assert.That(damage.color, Is.EqualTo(LocalUiPalette.Reserved));
            Assert.That(track.rect, Is.EqualTo(frameBounds));
            Assert.That(track.GetComponentInChildren<LocalHealthBarTicks>(true).enabled, Is.False);
            bar.Render(maximum - 3, maximum, LocalUiPalette.Ally);
            Canvas.ForceUpdateCanvases();
            Assert.That(damage.enabled, Is.False);
            Assert.That(damage.rectTransform.rect.width, Is.Zero.Within(0.001f));
            Assert.That(fill.rectTransform.rect.width / track.rect.width,
                Is.EqualTo((float)(maximum - 3) / maximum).Within(0.001f));

            LogAssert.NoUnexpectedReceived();
        }

        [UnityTest]
        public IEnumerator BattleStartsAtDeploymentAndRendersFullScreenWithoutLobbyObjects()
        {
            Assert.That(root.GetComponentInChildren<LocalBattleSetupView>(true), Is.Null);
            Assert.That(Object.FindAnyObjectByType<LocalLobbySession>(), Is.Null);
            Assert.That(session.Match.Phase, Is.EqualTo(BattlePhase.BasePlacement));
            Camera camera = root.GetComponentInChildren<LocalBattleCamera>().Camera;
            session.Events.AutoDeploy();
            yield return Planning();
            Assert.That(camera.rect, Is.EqualTo(new Rect(0, 0, 1, 1)));
            Assert.That(camera.pixelRect, Is.EqualTo(new Rect(0, 0, Screen.width, Screen.height)));
            Assert.That(camera.clearFlags, Is.EqualTo(CameraClearFlags.SolidColor));
            Assert.That(root.GetComponentInChildren<LocalBattleHud>(true).GetComponent<Canvas>().renderMode, Is.EqualTo(RenderMode.ScreenSpaceOverlay));
            LogAssert.NoUnexpectedReceived();
        }

        [UnityTest]
        public IEnumerator ManualDeploymentCraftingOrdersAndBothReadyWorkThroughTheHud()
        {
            yield return Capture("setup-landscape.png");

            Assert.That(session.Match.Phase, Is.EqualTo(BattlePhase.BasePlacement));

            foreach (int player in new[] { 0, 1 })
            {
                session.Events.Tile(new GridCell(6, player == 0 ? 5 : session.Rules.Height - 6));

                for (int i = 0; i < 5; i++)
                {
                    session.Events.Tile(new GridCell(6, player == 0 ? 6 : session.Rules.Height - 7));
                }
            }

            yield return Planning();
            Assert.That(session.View.Units.Count(u => u.Owner == 0 && u.Alive), Is.EqualTo(5));

            session.Events.Select(2);
            Button("Action Skill").onClick.Invoke();
            session.Events.Tile(new GridCell(5, 6));

            Assert.That(session.View.ReservedAP, Is.EqualTo(3));
            Text("AP available").ForceMeshUpdate();
            Assert.That(Text("AP available").GetParsedText(), Is.EqualTo("7"));

            Button("Action Wait").onClick.Invoke();
            Text("AP available").ForceMeshUpdate();
            Assert.That(Text("AP available").GetParsedText(), Is.EqualTo("10"));

            Button("Action Equipment").onClick.Invoke();
            Assert.That(Button("Craft 2").gameObject.activeInHierarchy, Is.True);
            Button("Craft 2").onClick.Invoke();
            Assert.That(session.View.Materials, Is.EqualTo(1));

            Button("Action Equipment").onClick.Invoke();
            session.Events.Tile(new GridCell(5, 6));

            Assert.That(session.View.ReservedAP, Is.EqualTo(4));
            yield return Capture("planning-landscape.png");

            Button("Ready").onClick.Invoke();
            Assert.That(session.View.Ready, Is.True);

            Button("Switch perspective").onClick.Invoke();
            Assert.That(session.Player, Is.EqualTo(1));
            Button("Ready").onClick.Invoke();

            Assert.That(root.GetComponentInChildren<LocalBattleCamera>().ManualEnabled, Is.False);

            yield return Planning();
            Assert.That(session.Match.Turn, Is.EqualTo(2));

            Assert.That(session.Match.DebugSnapshot().Structures.Count, Is.EqualTo(1));
            CollectionAssert.AreEqual(new[] { 16, 20 }, session.Match.DebugSnapshot().AP);

            Button("Switch perspective").onClick.Invoke();
            Assert.That(session.Player, Is.Zero, "Replacing configuration must not duplicate event subscriptions.");

            session.Events.Select(1);
            session.Events.Craft(1, false);
            session.Events.SetAction(BattleAction.Equipment);

            StringAssert.Contains("any living ally", root.GetComponentInChildren<LocalActionTextTooltip>().GetComponent<TMP_Text>().text);

            yield return Capture("turn-two-landscape.png");
            LogAssert.NoUnexpectedReceived();
        }

        [UnityTest]
        public IEnumerator AllTurnsCanReachVictoryAndResultButtonReturnsToLobby()
        {
            session.Events.AutoDeploy();
            yield return Planning();
            yield return AdvanceDeadeye();

            for (int turn = 0; turn < 12 && session.Match.Phase != BattlePhase.Finished; turn++)
            {
                session.Events.Select(5);
                BattleUnit unit = session.Selected;

                session.Events.SetAction(unit.ReadyOn[(int)BattleAction.Skill] <= session.Match.Turn ? BattleAction.Skill : BattleAction.Attack);
                session.Events.Tile(session.Match.DebugSnapshot().Bases[1].Cell);
                Assert.That(session.View.Orders.Any(o => o.UnitId == 5), Is.True, session.Message);

                Button("Resolve").onClick.Invoke();
                yield return Planning();
            }

            Assert.That(session.Match.Phase, Is.EqualTo(BattlePhase.Finished));
            Assert.That(session.View.Winner, Is.EqualTo(BattleWinner.PlayerOne));

            Assert.That(Text("Result").text, Does.Contain("PLAYER 1 WINS"));
            yield return Capture("victory-landscape.png");

            BattleSession previous = session;
            Button("New local match").onClick.Invoke();
            float lobbyDeadline = Time.realtimeSinceStartup + 5;

            while ((SceneManager.GetActiveScene().path != GameDefinitions.LocalLobbyScenePath || LocalSceneFlow.IsLoading) &&
                Time.realtimeSinceStartup < lobbyDeadline)
            {
                yield return null;
            }

            yield return null;
            Assert.That(SceneManager.GetActiveScene().path, Is.EqualTo(GameDefinitions.LocalLobbyScenePath));
            Assert.That(previous == null, Is.True);
            yield return LocalTestLocale.WaitForUi();
            LocalLobbySession lobby = Object.FindAnyObjectByType<LocalLobbySession>();
            Assert.That(lobby, Is.Not.Null);
            Button mode = GameObject.Find("Match mode").GetComponent<Button>();
            Button field = GameObject.Find("Battlefield 2").GetComponent<Button>();
            Button deck = GameObject.Find("P1 equipment slot 1").GetComponent<Button>();
            Button start = GameObject.Find("Start deployment").GetComponent<Button>();
            Assert.That(mode.interactable, Is.True);
            Assert.That(field.interactable, Is.True);
            Assert.That(deck.interactable, Is.True);
            Assert.That(start.interactable, Is.True);
            Assert.That(GameObject.Find("Quick deploy").GetComponent<Button>().interactable, Is.True);
            bool wasBotMatch = lobby.IsBotMatch;
            mode.OnPointerClick(new PointerEventData(EventSystem.current) { button = PointerEventData.InputButton.Left });
            Assert.That(lobby.IsBotMatch, Is.Not.EqualTo(wasBotMatch));
            field.OnPointerClick(new PointerEventData(EventSystem.current) { button = PointerEventData.InputButton.Left });
            Assert.That(lobby.Setup.MapIndex, Is.EqualTo(1));
            int equipment = lobby.Setup.EquipmentDecks[0][0];
            deck.OnPointerClick(new PointerEventData(EventSystem.current) { button = PointerEventData.InputButton.Left });
            Assert.That(lobby.Setup.EquipmentDecks[0][0], Is.Not.EqualTo(equipment));
            start.OnPointerClick(new PointerEventData(EventSystem.current) { button = PointerEventData.InputButton.Left });
            float battleDeadline = Time.realtimeSinceStartup + 5;
            while ((SceneManager.GetActiveScene().path != GameDefinitions.LocalBattleScenePath || LocalSceneFlow.IsLoading) &&
                Time.realtimeSinceStartup < battleDeadline)
            {
                yield return null;
            }

            yield return null;
            BattleSession next = Object.FindAnyObjectByType<BattleSession>();
            Assert.That(SceneManager.GetActiveScene().path, Is.EqualTo(GameDefinitions.LocalBattleScenePath));
            Assert.That(next.Match.Phase, Is.EqualTo(BattlePhase.BasePlacement));
            Assert.That(next.MapIndex, Is.EqualTo(1));
            Assert.That(Object.FindObjectsByType<EventSystem>(FindObjectsSortMode.None).Length, Is.EqualTo(1));
            LogAssert.NoUnexpectedReceived();
        }

        [UnityTest]
        public IEnumerator KeyboardMousePathDragZoomPanAndUiBlockingUseRealInputEvents()
        {
            session.Events.AutoDeploy();
            yield return Planning();

            // Warm the selected panel before testing the real-time double-tap window.
            session.Events.Select(5);
            yield return null;
            yield return null;
            session.Events.ClearSelection();
            yield return null;

            Mouse mouse = InputSystem.AddDevice<Mouse>();
            Keyboard keyboard = InputSystem.AddDevice<Keyboard>();

            try
            {
                InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.Digit5));
                yield return null;

                double firstKeyFrameTime = Time.unscaledTimeAsDouble;

                InputSystem.QueueStateEvent(keyboard, new KeyboardState());
                yield return null;

                Assert.That(session.SelectedId, Is.EqualTo(5));

                InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.Digit5));
                yield return null;

                double secondKeyFrameTime = Time.unscaledTimeAsDouble;

                InputSystem.QueueStateEvent(keyboard, new KeyboardState());
                yield return null;

                LocalBattleCamera rig = root.GetComponentInChildren<LocalBattleCamera>();
                LocalBattleWorld world = root.GetComponentInChildren<LocalBattleWorld>();

                Assert.That(Vector3.Distance(rig.FocusPoint, world.Position(session.Selected.Cell)), Is.LessThan(0.01f),
                    $"Double-tap frame interval: {secondKeyFrameTime - firstKeyFrameTime:F3}s (limit 0.32s).");

                yield return null;
                yield return null;
                Physics.SyncTransforms();

                GridCell target = new GridCell(session.Selected.Cell.X + 1, session.Selected.Cell.Y);
                Vector2 screen = rig.Camera.WorldToScreenPoint(world.Position(target) + Vector3.up * 0.05f);

                InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.Q));
                yield return null;
                InputSystem.QueueStateEvent(keyboard, new KeyboardState());
                yield return null;

                InputSystem.QueueStateEvent(mouse, new MouseState
                {
                    position = screen
                }.WithButton(MouseButton.Left));
                yield return null;

                InputSystem.QueueStateEvent(mouse, new MouseState
                {
                    position = screen
                });
                yield return null;

                Assert.That(session.View.Orders.Single().Action, Is.EqualTo(BattleAction.Move));
                float zoom = rig.Zoom;

                InputSystem.QueueStateEvent(mouse, new MouseState
                {
                    position = screen,
                    scroll = new Vector2(0, 120)
                });
                yield return null;

                Assert.That(rig.Zoom, Is.LessThan(zoom));

                Vector2 ui = RectTransformUtility.WorldToScreenPoint(null, Button("Ready").transform.position);

                zoom = rig.Zoom;

                InputSystem.QueueStateEvent(mouse, new MouseState
                {
                    position = ui,
                    scroll = new Vector2(0, 120)
                });
                yield return null;

                Assert.That(rig.Zoom, Is.EqualTo(zoom));

                session.Events.SetAction(BattleAction.Wait);
                yield return null;

                Vector2 start = rig.Camera.WorldToScreenPoint(world.Position(session.Selected.Cell) + Vector3.up * 0.75f);
                Vector2 end = rig.Camera.WorldToScreenPoint(world.Position(target) + Vector3.up * 0.05f);

                InputSystem.QueueStateEvent(mouse, new MouseState
                {
                    position = start
                }.WithButton(MouseButton.Left));
                yield return null;

                InputSystem.QueueStateEvent(mouse, new MouseState
                {
                    position = end
                }.WithButton(MouseButton.Left));
                yield return null;

                InputSystem.QueueStateEvent(mouse, new MouseState
                {
                    position = end
                });
                yield return null;

                Assert.That(session.View.Orders.Single().Path.Last(), Is.EqualTo(target));

                Vector3 before = rig.FocusPoint;
                Vector2 empty = new Vector2(Screen.width * 0.42f, Screen.height * 0.38f);

                InputSystem.QueueStateEvent(mouse, new MouseState
                {
                    position = empty
                }.WithButton(MouseButton.Left));
                yield return null;

                InputSystem.QueueStateEvent(mouse, new MouseState
                {
                    position = empty + new Vector2(40, 20)
                }.WithButton(MouseButton.Left));
                yield return null;

                InputSystem.QueueStateEvent(mouse, new MouseState
                {
                    position = empty + new Vector2(40, 20)
                });
                yield return null;

                Assert.That(Vector3.Distance(before, rig.FocusPoint), Is.GreaterThan(0.05f));

                InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.Tab));
                yield return null;

                InputSystem.QueueStateEvent(keyboard, new KeyboardState());
                yield return null;

                Assert.That(session.Player, Is.EqualTo(1));
                Assert.That(rig.Camera.transform.eulerAngles.y, Is.EqualTo(180).Within(0.1f));

                LogAssert.NoUnexpectedReceived();
            }
            finally
            {
                InputSystem.RemoveDevice(mouse);
                InputSystem.RemoveDevice(keyboard);
            }
        }

        [UnityTest]
        public IEnumerator TopStatusAndApBudgetRemainClearAcrossSelectionAndScreenOrientation()
        {
            session.Events.AutoDeploy();
            yield return Planning();
            session.Events.Pause();
            session.Events.Select(1);
            session.Events.SetAction(BattleAction.Attack);
            session.Events.Tile(session.Selected.Cell);
            Canvas.ForceUpdateCanvases();

            RectTransform main = GameObject.Find("AP and inventory").GetComponent<RectTransform>();
            RectTransform header = GameObject.Find("Match header").GetComponent<RectTransform>();
            RectTransform phase = Text("Phase").rectTransform;
            RectTransform timer = Text("Timer").rectTransform;
            GridLayoutGroup gauge = GameObject.Find("25 AP slots").GetComponent<GridLayoutGroup>();
            Image[] slots = gauge.GetComponentsInChildren<Image>();
            Assert.That(phase.parent, Is.SameAs(header));
            Assert.That(Text("Turn number").text, Is.EqualTo("1"));
            Assert.That(Text("Turn number").transform.parent.name, Is.EqualTo("Turn counter frame"));
            Assert.That(Text("Phase").text, Is.EqualTo("PLANNING"));
            BattleView laterTurn = session.Match.View(session.Player, 0);
            laterTurn.Turn = 12;
            LocalMatchHeaderView headerView = header.GetComponent<LocalMatchHeaderView>();
            headerView.Render(laterTurn);
            Assert.That(Text("Turn number").text, Is.EqualTo("12"));
            Assert.That(Text("Phase").text, Is.EqualTo("PLANNING"));
            headerView.Render(session.View);
            RectTransform turnFrame = (RectTransform)Text("Turn number").transform.parent;
            Assert.That(turnFrame.anchorMax.x, Is.LessThan(phase.anchorMin.x));
            Assert.That(timer.parent, Is.SameAs(header));
            Assert.That(header.IsChildOf(main), Is.False);
            Assert.That(header.anchorMin.y, Is.GreaterThanOrEqualTo(0.9f));
            Assert.That(phase.anchorMax.x, Is.LessThan(timer.anchorMin.x));
            Assert.That(Text("AP available").text, Is.EqualTo("8"));
            Assert.That(Text("AP reserved").text, Is.EqualTo("2"));
            Assert.That(Text("AP maximum").text, Is.EqualTo("CAPACITY 25"));
            Assert.That(gauge.constraintCount, Is.EqualTo(25));
            Assert.That(gauge.enabled, Is.False);
            Assert.That(slots.Count(slot => slot.color == LocalUiPalette.Ally), Is.EqualTo(8));
            Assert.That(slots.Count(slot => slot.color == LocalUiPalette.Reserved), Is.EqualTo(2));
            Assert.That(slots.Count(slot => slot.color == LocalUiPalette.Empty), Is.EqualTo(15));
            Sprite apIcon = root.GetComponentsInChildren<Image>(true).Single(image => image.name == "Reserved AP icon").sprite;
            Assert.That(slots.All(slot => slot.sprite.texture == apIcon.texture && slot.preserveAspect && slot.type == Image.Type.Simple), Is.True);
            Assert.That(slots[0].sprite.rect.width, Is.LessThan(apIcon.rect.width));
            Assert.That(slots[0].sprite.rect.height, Is.LessThan(apIcon.rect.height));
            AssertGroupedApRow(gauge);
            Vector2 mainMin = main.anchorMin;
            Vector2 mainMax = main.anchorMax;
            Button("Clear selection").onClick.Invoke();
            Assert.That(main.anchorMin, Is.EqualTo(mainMin));
            Assert.That(main.anchorMax, Is.EqualTo(mainMax));
            Assert.That(Text("AP available").text, Is.EqualTo("8"));
            Assert.That(header.gameObject.activeInHierarchy, Is.True);

#if UNITY_EDITOR
            UnityEditor.PlayModeWindow.SetCustomRenderingResolution(900, 1600, "TurnZero QA");
#endif
            yield return null;
            yield return null;
            Canvas.ForceUpdateCanvases();
            RectTransform enemy = GameObject.Find("Enemy intel").GetComponent<RectTransform>();
            Assert.That(header.anchorMin.y, Is.GreaterThan(enemy.anchorMax.y));
            session.Events.Select(1);
            RectTransform commands = GameObject.Find("Command panel").GetComponent<RectTransform>();
            Assert.That(commands.anchorMax.y, Is.LessThan(enemy.anchorMin.y));
            AssertGroupedApRow(gauge);
            Assert.That(Text("AP reserved").text, Is.EqualTo("2"));
            Button("Action Wait").onClick.Invoke();
            Assert.That(Text("AP available").text, Is.EqualTo("10"));
            Assert.That(Text("AP reserved").text, Is.EqualTo("0"));
        }

        [UnityTest]
        public IEnumerator PortraitLayoutAndHelpKeepCommandsAccessible()
        {
            session.Events.AutoDeploy();
            yield return Planning();

#if UNITY_EDITOR
            UnityEditor.PlayModeWindow.SetCustomRenderingResolution(900, 1600, "TurnZero QA");

#endif
            yield return null;
            yield return null;
            yield return null;
            Canvas.ForceUpdateCanvases();

            session.Events.Select(3);
            session.Events.SetAction(BattleAction.Skill);
            yield return Capture("planning-portrait.png");

            Assert.That(Button("Ready").gameObject.activeInHierarchy, Is.True);
            Assert.That(Button("Action Skill").interactable, Is.True);

            Button("Controls").onClick.Invoke();
            Assert.That(session.ShowHelp, Is.True);
            yield return Capture("controls-portrait.png");

            Button("Close guide").onClick.Invoke();
            Assert.That(session.ShowHelp, Is.False);
            LogAssert.NoUnexpectedReceived();
        }

        [UnityTest]
        public IEnumerator TouchPanPinchAndDoubleTapCardsUseTheSameInputRoutes()
        {
            session.Events.AutoDeploy();
            yield return Planning();

            Touchscreen touch = InputSystem.AddDevice<Touchscreen>();

            try
            {
                LocalBattleCamera rig = root.GetComponentInChildren<LocalBattleCamera>();
                LocalBattleWorld world = root.GetComponentInChildren<LocalBattleWorld>();

                Vector2 center = rig.Camera.pixelRect.center;
                Vector3 focus = rig.FocusPoint;

                InputSystem.QueueStateEvent(touch, new TouchState
                {
                    touchId = 1,
                    phase = UnityEngine.InputSystem.TouchPhase.Began,
                    position = center,
                    pressure = 1
                });
                yield return null;

                InputSystem.QueueStateEvent(touch, new TouchState
                {
                    touchId = 1,
                    phase = UnityEngine.InputSystem.TouchPhase.Moved,
                    position = center + new Vector2(55, 0),
                    pressure = 1
                });
                yield return null;

                InputSystem.QueueStateEvent(touch, new TouchState
                {
                    touchId = 1,
                    phase = UnityEngine.InputSystem.TouchPhase.Ended,
                    position = center + new Vector2(55, 0)
                });
                yield return null;

                Assert.That(Vector3.Distance(focus, rig.FocusPoint), Is.GreaterThan(0.05f));
                float zoom = rig.Zoom;

                InputSystem.QueueStateEvent(touch, new TouchState
                {
                    touchId = 2,
                    phase = UnityEngine.InputSystem.TouchPhase.Began,
                    position = center - new Vector2(30, 0),
                    pressure = 1
                });

                InputSystem.QueueStateEvent(touch, new TouchState
                {
                    touchId = 3,
                    phase = UnityEngine.InputSystem.TouchPhase.Began,
                    position = center + new Vector2(30, 0),
                    pressure = 1
                });
                yield return null;

                InputSystem.QueueStateEvent(touch, new TouchState
                {
                    touchId = 2,
                    phase = UnityEngine.InputSystem.TouchPhase.Moved,
                    position = center - new Vector2(80, 0),
                    pressure = 1
                });

                InputSystem.QueueStateEvent(touch, new TouchState
                {
                    touchId = 3,
                    phase = UnityEngine.InputSystem.TouchPhase.Moved,
                    position = center + new Vector2(80, 0),
                    pressure = 1
                });
                yield return null;

                Assert.That(rig.Zoom, Is.LessThan(zoom));
                InputSystem.QueueStateEvent(touch, new TouchState
                {
                    touchId = 2,
                    phase = UnityEngine.InputSystem.TouchPhase.Ended,
                    position = center - new Vector2(80, 0)
                });

                InputSystem.QueueStateEvent(touch, new TouchState
                {
                    touchId = 3,
                    phase = UnityEngine.InputSystem.TouchPhase.Ended,
                    position = center + new Vector2(80, 0)
                });
                yield return null;

                Vector2 card = RectTransformUtility.WorldToScreenPoint(null, GameObject.Find("Own card 5").transform.position);

                for (int i = 0; i < 2; i++)
                {
                    InputSystem.QueueStateEvent(touch, new TouchState
                    {
                        touchId = 4 + i,
                        phase = UnityEngine.InputSystem.TouchPhase.Began,
                        position = card,
                        pressure = 1
                    });
                    yield return null;

                    InputSystem.QueueStateEvent(touch, new TouchState
                    {
                        touchId = 4 + i,
                        phase = UnityEngine.InputSystem.TouchPhase.Ended,
                        position = card
                    });
                    yield return null;
                }

                Assert.That(session.SelectedId, Is.EqualTo(5));
                Assert.That(Vector3.Distance(rig.FocusPoint, world.Position(session.Selected.Cell)), Is.LessThan(0.01f));

                LogAssert.NoUnexpectedReceived();
            }
            finally
            {
                InputSystem.RemoveDevice(touch);
            }
        }

        [UnityTest]
        public IEnumerator LastSeenSilhouetteSelectsTheObservedEnemyAndStillTargetsItsTile()
        {
            configuration.CharacterVision = 9;
            session.Initialize(configuration);
            session.Events.AutoDeploy();
            yield return Planning();

            const int enemyId = 6;
            BattleUnit enemy = session.View.FindUnit(enemyId);
            Assert.That(enemy, Is.Not.Null);
            GridCell observedCell = new GridCell(enemy.Cell.X, enemy.Cell.Y + 1);
            GridCell hiddenCell = new GridCell(enemy.Cell.X, enemy.Cell.Y + 2);
            session.Events.Switch();
            session.Events.Select(enemyId);
            session.Events.SetAction(BattleAction.Move);
            session.Events.Tile(hiddenCell);
            Assert.That(session.View.FindOrder(enemyId), Is.Not.Null, session.Message);
            session.Events.Switch();
            session.Events.Resolve();
            yield return Planning();

            Assert.That(session.View.FindUnit(enemyId), Is.Null);
            Assert.That(session.View.FindLastSeen(enemyId)?.Unit.Cell, Is.EqualTo(observedCell));
            Assert.That(session.MovementHistory().Any(trace => trace.ActorId == enemyId && trace.Target == observedCell), Is.True);
            session.Events.Focus(observedCell, true);
            yield return new WaitForSecondsRealtime(0.45f);

            LocalBattleCamera rig = root.GetComponentInChildren<LocalBattleCamera>();
            LocalBattleWorld world = root.GetComponentInChildren<LocalBattleWorld>();
            LocalActorView ghost = world.GetComponentsInChildren<LocalActorView>().Single(actor => actor.name == "Last seen 6");
            Renderer model = ghost.transform.Find("Model").GetComponentsInChildren<Renderer>()
                .OrderByDescending(part => part.bounds.size.sqrMagnitude).First();
            Vector2 point = rig.Camera.WorldToScreenPoint(model.bounds.center);
            Assert.That(world.TryCell(rig.Camera, point, out GridCell hitCell, out int hitId), Is.True);
            Assert.That(hitCell, Is.EqualTo(observedCell));
            Assert.That(hitId, Is.EqualTo(enemyId));
            Assert.That(world.GetComponentsInChildren<LineRenderer>(true)
                .Any(line => line.name == "Actual movement" && line.gameObject.activeInHierarchy), Is.False);

            Mouse mouse = InputSystem.AddDevice<Mouse>();
            Touchscreen touch = InputSystem.AddDevice<Touchscreen>();
            try
            {
                InputSystem.QueueStateEvent(mouse, new MouseState { position = point }.WithButton(MouseButton.Left));
                yield return null;
                InputSystem.QueueStateEvent(mouse, new MouseState { position = point });
                yield return null;

                Assert.That(session.SelectedId, Is.EqualTo(enemyId));
                Assert.That(session.Selected.Cell, Is.EqualTo(observedCell));
                Assert.That(Text("Selected status").text, Is.EqualTo("LAST OBSERVED / READ ONLY"));
                Assert.That(ghost.transform.Find("Selection").gameObject.activeSelf, Is.True);
                LineRenderer traceLine = world.GetComponentsInChildren<LineRenderer>()
                    .Single(line => line.name == "Actual movement" && !line.loop);
                Assert.That(traceLine.positionCount, Is.EqualTo(2));
                Assert.That(world.GetComponentInChildren<LocalFieldMap>().WorldToCell(traceLine.GetPosition(1)), Is.EqualTo(observedCell));

                session.Events.ClearSelection();
                Assert.That(traceLine.gameObject.activeInHierarchy, Is.False);
                InputSystem.QueueStateEvent(touch, new TouchState
                {
                    touchId = 1,
                    phase = UnityEngine.InputSystem.TouchPhase.Began,
                    position = point,
                    pressure = 1
                });
                yield return null;
                InputSystem.QueueStateEvent(touch, new TouchState
                {
                    touchId = 1,
                    phase = UnityEngine.InputSystem.TouchPhase.Ended,
                    position = point
                });
                yield return null;
                Assert.That(session.SelectedId, Is.EqualTo(enemyId));
                yield return null;

                session.Events.Select(5);
                session.Events.SetAction(BattleAction.Skill);
                Assert.That(session.Armed, Is.True);
                InputSystem.QueueStateEvent(mouse, new MouseState { position = point }.WithButton(MouseButton.Left));
                yield return null;
                InputSystem.QueueStateEvent(mouse, new MouseState { position = point });
                yield return null;
                Assert.That(session.SelectedId, Is.EqualTo(5));
                Assert.That(session.View.FindOrder(5)?.Target, Is.EqualTo(observedCell), session.Message);

                LocalActorView visible = world.GetComponentsInChildren<LocalActorView>().Single(actor => actor.name == "Entity 1");
                visible.transform.position = ghost.transform.position;
                Physics.SyncTransforms();
                Assert.That(world.TryCell(rig.Camera, point, out _, out int priorityId), Is.True);
                Assert.That(priorityId, Is.EqualTo(visible.EntityId));
            }
            finally
            {
                InputSystem.RemoveDevice(touch);
                InputSystem.RemoveDevice(mouse);
            }
        }

        [UnityTest]
        public IEnumerator ClickingAnAlreadyDeployedModelPlacesTheNextCharacterOnItsTile()
        {
            Mouse mouse = InputSystem.AddDevice<Mouse>();

            try
            {
                Camera camera = root.GetComponentInChildren<LocalBattleCamera>().Camera;
                LocalBattleWorld world = root.GetComponentInChildren<LocalBattleWorld>();
                session.Events.Focus(new GridCell(6, 6), true);
                yield return null;
                yield return null;

                foreach (GridCell target in new[]
                {
                    new GridCell(6,5),
                    new GridCell(6,6),
                    new GridCell(6,6)
                })
                {
                    Physics.SyncTransforms();
                    Vector2 point = camera.WorldToScreenPoint(world.Position(target) + Vector3.up * 0.7f);

                    InputSystem.QueueStateEvent(mouse, new MouseState
                    {
                        position = point
                    });
                    yield return null;

                    InputSystem.QueueStateEvent(mouse, new MouseState
                    {
                        position = point
                    }.WithButton(MouseButton.Left));
                    yield return null;

                    InputSystem.QueueStateEvent(mouse, new MouseState
                    {
                        position = point
                    });
                    yield return null;
                }

                Assert.That(session.View.PlacementSlot, Is.EqualTo(2));
                Assert.That(session.View.Units.Count(u => u.Owner == 0 && u.Alive && u.Cell == new GridCell(6, 6)), Is.EqualTo(2));

                session.Events.AutoDeploy();
                yield return Planning();
                MatchState deployed = session.Match.DebugSnapshot();
                Assert.That(deployed.Bases[0].Cell, Is.EqualTo(new GridCell(6, 5)));
                Assert.That(deployed.Units.Count(unit => unit.Owner == 0 && unit.Cell == new GridCell(6, 6)), Is.GreaterThanOrEqualTo(2));
                Assert.That(deployed.Units.Where(unit => unit.Owner == 0).All(unit =>
                    BattleVisibility.WithinBaseVision(session.Rules, deployed.Bases[0].Cell, unit.Cell) &&
                    session.Rules.TerrainAt(unit.Cell) == TerrainKind.Ground), Is.True);
                LogAssert.NoUnexpectedReceived();
            }
            finally
            {
                InputSystem.RemoveDevice(mouse);
            }
        }

        [UnityTest]
        public IEnumerator DragPathsStopAtMovementRangeAllowBacktrackingAndUseStealthSkillRange()
        {
            session.Events.AutoDeploy();
            yield return Planning();

            LocalBattleCamera rig = root.GetComponentInChildren<LocalBattleCamera>();
            LocalBattleWorld world = root.GetComponentInChildren<LocalBattleWorld>();

            Mouse mouse = InputSystem.AddDevice<Mouse>();

            try
            {
                session.Events.Select(5, true);
                session.Events.SetAction(BattleAction.Attack);
                session.Events.Tile(session.Selected.Cell);
                Assert.That(session.View.FindOrder(5)?.Action, Is.EqualTo(BattleAction.Attack));
                yield return null;
                yield return null;

                Physics.SyncTransforms();
                GridCell start = session.Selected.Cell;

                Vector2 point = rig.Camera.WorldToScreenPoint(world.Position(start) + Vector3.up * 0.75f);

                InputSystem.QueueStateEvent(mouse, new MouseState
                {
                    position = point
                }.WithButton(MouseButton.Left));
                yield return null;

                int maximum = session.Rules.Characters[4].Move.Range;

                for (int step = 1; step <= maximum + 1; step++)
                {
                    point = rig.Camera.WorldToScreenPoint(world.Position(new GridCell(start.X, start.Y + step)) + Vector3.up * 0.05f);

                    InputSystem.QueueStateEvent(mouse, new MouseState
                    {
                        position = point
                    }.WithButton(MouseButton.Left));
                    yield return null;

                    Assert.That(session.PathPreview.Count, Is.EqualTo(Mathf.Min(step, maximum)));
                    AssertDragTargetAt(new GridCell(start.X, start.Y + Mathf.Min(step, maximum)));
                }

                point = rig.Camera.WorldToScreenPoint(world.Position(new GridCell(start.X, start.Y + 1)) + Vector3.up * 0.05f);

                InputSystem.QueueStateEvent(mouse, new MouseState
                {
                    position = point
                }.WithButton(MouseButton.Left));
                yield return null;

                Assert.That(session.PathPreview.Count, Is.EqualTo(1));
                AssertDragTargetAt(new GridCell(start.X, start.Y + 1));
                GridCell end = new GridCell(start.X + 1, start.Y + 1);

                point = rig.Camera.WorldToScreenPoint(world.Position(end) + Vector3.up * 0.05f);

                InputSystem.QueueStateEvent(mouse, new MouseState
                {
                    position = point
                }.WithButton(MouseButton.Left));
                yield return null;

                Assert.That(session.PathPreview.Last(), Is.EqualTo(end));
                AssertDragTargetAt(end);

                GridCell pastThePathLimit = new GridCell(start.X + 1, start.Y);
                point = rig.Camera.WorldToScreenPoint(world.Position(pastThePathLimit) + Vector3.up * 0.05f);
                InputSystem.QueueStateEvent(mouse, new MouseState { position = point }.WithButton(MouseButton.Left));
                yield return null;
                Assert.That(session.HoverCell, Is.EqualTo(pastThePathLimit));
                Assert.That(session.PathPreview.Last(), Is.EqualTo(end));
                AssertDragTargetAt(end);

                InputSystem.QueueStateEvent(mouse, new MouseState
                {
                    position = point
                });
                yield return null;

                BattleOrder order = session.View.Orders.Single(o => o.UnitId == 5);

                Assert.That(order.Path.Count, Is.EqualTo(maximum));
                Assert.That(order.Target, Is.EqualTo(end));

                Assert.That(session.PathPreview, Is.Empty);
            }
            finally
            {
                InputSystem.RemoveDevice(mouse);
            }

            Touchscreen touch = InputSystem.AddDevice<Touchscreen>();

            try
            {
                session.Events.Select(2, true);
                session.Events.SetAction(BattleAction.Skill);
                yield return null;
                yield return null;

                session.Events.Zoom(-0.25f);
                yield return null;

                Physics.SyncTransforms();
                GridCell start = session.Selected.Cell;

                Vector2 point = rig.Camera.WorldToScreenPoint(world.Position(start) + Vector3.up * 0.75f);

                InputSystem.QueueStateEvent(touch, new TouchState
                {
                    touchId = 1,
                    phase = UnityEngine.InputSystem.TouchPhase.Began,
                    position = point,
                    pressure = 1
                });
                yield return null;

                int maximum = session.Rules.Characters[1].Skill.Range;

                Assert.That(maximum, Is.LessThan(session.Rules.Characters[1].Move.Range));

                for (int step = 1; step <= maximum + 1; step++)
                {
                    point = rig.Camera.WorldToScreenPoint(world.Position(new GridCell(start.X, start.Y + step)) + Vector3.up * 0.05f);

                    InputSystem.QueueStateEvent(touch, new TouchState
                    {
                        touchId = 1,
                        phase = UnityEngine.InputSystem.TouchPhase.Moved,
                        position = point,
                        pressure = 1
                    });
                    yield return null;

                    Assert.That(session.PathPreview.Count, Is.EqualTo(Mathf.Min(step, maximum)));
                    AssertDragTargetAt(new GridCell(start.X, start.Y + Mathf.Min(step, maximum)));
                }

                InputSystem.QueueStateEvent(touch, new TouchState
                {
                    touchId = 1,
                    phase = UnityEngine.InputSystem.TouchPhase.Ended,
                    position = point
                });
                yield return null;

                BattleOrder order = session.View.Orders.Single(o => o.UnitId == 2);

                Assert.That(order.Action, Is.EqualTo(BattleAction.Skill));
                Assert.That(order.Path.Count, Is.EqualTo(maximum));

                Assert.That(order.Target, Is.EqualTo(new GridCell(start.X, start.Y + maximum)));
                LogAssert.NoUnexpectedReceived();
            }
            finally
            {
                InputSystem.RemoveDevice(touch);
            }
        }

        private void AssertDragTargetAt(GridCell expected)
        {
            LocalFieldMap map = root.GetComponentInChildren<LocalFieldMap>();
            MaterialPropertyBlock properties = new MaterialPropertyBlock();
            int count = 0;
            foreach (LocalTileView tile in map.Tiles)
            {
                Renderer marker = tile.transform.Find("Range outline").GetComponent<Renderer>();
                marker.GetPropertyBlock(properties);
                if (marker.gameObject.activeSelf && properties.GetFloat("_Targeted") > 0.5f)
                {
                    Assert.That(tile.Cell, Is.EqualTo(expected));
                    count++;
                }
            }

            Assert.That(count, Is.EqualTo(1), "The drag endpoint must have exactly one visible target marker.");
        }

        [UnityTest]
        public IEnumerator CameraZoomSensitivityAndLimitsApplyAndResetForRematch()
        {
            session.Events.AutoDeploy();
            yield return Planning();
            yield return null;

            LocalBattleCamera rig = root.GetComponentInChildren<LocalBattleCamera>();
            LocalBattleWorld world = root.GetComponentInChildren<LocalBattleWorld>();

            Assert.That(rig.Zoom, Is.EqualTo(0.28f).Within(0.0001f));
            Assert.That(configuration.MaximumZoom, Is.EqualTo(configuration.MinimumZoom * 2).Within(0.0001f));

            foreach (GridCell cell in session.View.Units.Where(u => u.Owner == session.Player && u.Alive)
                .Select(u => u.Cell)
                .Append(session.View.OwnBase.Cell))
            {
                Vector3 point = rig.Camera.WorldToViewportPoint(world.Position(cell) + Vector3.up * 0.7f);

                Assert.That(point.z, Is.GreaterThan(0));
                Assert.That(point.x, Is.InRange(0f, 1f));
                Assert.That(point.y, Is.InRange(0f, 1f));
            }

            session.Events.Zoom(0.1f);
            Assert.That(rig.Zoom, Is.EqualTo(0.28f * Mathf.Exp(-0.24f)).Within(0.0001f));

            session.Events.Zoom(100);
            Assert.That(rig.Zoom, Is.EqualTo(configuration.MinimumZoom));

            session.Events.Zoom(-100);
            Assert.That(rig.Zoom, Is.EqualTo(configuration.MaximumZoom));

            session.Events.Restart();
            Assert.That(rig.Zoom, Is.EqualTo(configuration.InitialZoom));

            configuration.InitialZoom = 0.24f;
            session.Initialize(configuration);

            Assert.That(rig.Zoom, Is.EqualTo(0.24f));
            LogAssert.NoUnexpectedReceived();
        }

        [UnityTest]
        public IEnumerator TargetCancelAndSelectionClearKeepReservedCommandsAndMainPanel()
        {
            session.Events.AutoDeploy();
            yield return Planning();
            session.Events.Select(1);
            GridCell cell = session.Selected.Cell;
            session.Events.SetAction(BattleAction.Move);
            session.Events.Tile(new GridCell(cell.X + 1, cell.Y));
            string reservation = JsonUtility.ToJson(session.View.FindOrder(1));
            int reserved = session.View.ReservedAP;
            Assert.That(reserved, Is.EqualTo(2));
            Keyboard keyboard = InputSystem.AddDevice<Keyboard>();
            Mouse mouse = InputSystem.AddDevice<Mouse>();
            try
            {
                foreach (bool escape in new[] { true, false })
                {
                    session.Events.Select(1, true);
                    yield return null;
                    LocalBattleCamera rig = root.GetComponentInChildren<LocalBattleCamera>();
                    Vector2 point = rig.Camera.ViewportToScreenPoint(new Vector3(0.5f, 0.82f));
                    int ap = session.View.AP;
                    session.Events.SetAction(BattleAction.Attack);
                    session.Events.Hover(cell);
                    Assert.That(session.Armed, Is.True);

                    yield return PressCancel(mouse, keyboard, point, escape);
                    Assert.That(session.Armed, Is.False, cancelInputSnapshot);
                    Assert.That(session.SelectedId, Is.EqualTo(1));
                    Assert.That(session.PathPreview, Is.Empty);
                    Assert.That(JsonUtility.ToJson(session.View.FindOrder(1)), Is.EqualTo(reservation));
                    Assert.That(session.View.ReservedAP, Is.EqualTo(reserved));
                    Assert.That(session.View.AP, Is.EqualTo(ap));

                    if (session.Selected.Equipment < 0)
                    {
                        session.Events.Craft(0, false);
                    }

                    session.Events.SetAction(BattleAction.Equipment);
                    session.Events.Tile(cell);
                    Assert.That(session.PortalEntrance, Is.EqualTo(cell));
                    List<RaycastResult> uiHits = new List<RaycastResult>();
                    EventSystem.current.RaycastAll(new PointerEventData(EventSystem.current) { position = point }, uiHits);
                    Assert.That(uiHits.Any(hit => hit.gameObject.GetComponentInParent<Canvas>() != null), Is.False,
                        "Cancellation point must be outside UI: " + string.Join(", ", uiHits.Select(hit => hit.gameObject.name)));
                    yield return PressCancel(mouse, keyboard, point, escape);
                    Assert.That(session.Armed, Is.False, "Cancel portal: " + cancelInputSnapshot);
                    Assert.That(session.PortalEntrance, Is.Null);
                    Assert.That(session.SelectedId, Is.EqualTo(1));

                    yield return PressCancel(mouse, keyboard, point, escape);
                    Assert.That(session.SelectedId, Is.Zero);
                    Assert.That(JsonUtility.ToJson(session.View.FindOrder(1)), Is.EqualTo(reservation));
                    Assert.That(session.View.ReservedAP, Is.EqualTo(reserved));
                    Assert.That(session.View.AP, Is.EqualTo(ap));
                }
            }
            finally
            {
                InputSystem.RemoveDevice(keyboard);
                InputSystem.RemoveDevice(mouse);
            }

            RectTransform main = GameObject.Find("AP and inventory").GetComponent<RectTransform>();
            Vector2 minimum = main.anchorMin;
            Vector2 maximum = main.anchorMax;
            Image worldIcon = root.GetComponentInChildren<LocalOrderMarkersView>().transform.Find("World order 1/World order icon").GetComponent<Image>();
            Image cardIcon = GameObject.Find("Own card 1").transform.Find("Reserved action badge/Order icon").GetComponent<Image>();
            Assert.That(worldIcon.sprite, Is.SameAs(cardIcon.sprite));
            Assert.That(worldIcon.sprite.name, Is.EqualTo("move"));
            Button("Clear selection").onClick.Invoke();
            yield return null;
            Transform panel = root.GetComponentsInChildren<Transform>(true).Single(t => t.name == "Command panel");
            Assert.That(panel.gameObject.activeSelf, Is.False);
            Assert.That(session.SelectedId, Is.Zero);
            Assert.That(session.View.ReservedAP, Is.EqualTo(reserved));
            Assert.That(main.anchorMin, Is.EqualTo(minimum));
            Assert.That(main.anchorMax, Is.EqualTo(maximum));
            Assert.That(Button("Ready").gameObject.activeInHierarchy, Is.True);
            session.Events.Select(1);
            Button("Action Wait").onClick.Invoke();
            Assert.That(session.View.ReservedAP, Is.Zero);
            Assert.That(cardIcon.sprite.name, Is.EqualTo("wait"));
            Assert.That(GameObject.Find("Own card 1").transform.Find("Reserved action badge/Order").GetComponent<TMP_Text>().text, Is.Empty);
            GridLayoutGroup inventory = GameObject.Find("Inventory slots").GetComponent<GridLayoutGroup>();
            Assert.That(inventory.constraintCount, Is.EqualTo(4));
            Assert.That(inventory.transform.childCount, Is.EqualTo(8));
            Assert.That(inventory.cellSize.x, Is.EqualTo(inventory.cellSize.y).Within(0.01f));
            LogAssert.NoUnexpectedReceived();
        }

        private IEnumerator PressCancel(Mouse mouse, Keyboard keyboard, Vector2 point, bool escape, bool holdingLeft = false)
        {
#if UNITY_EDITOR
            SetGameViewFocus(true);
#endif
            bool previouslyPressed = mouse.rightButton.isPressed;
            MouseState released = new MouseState { position = point };
            if (holdingLeft)
            {
                released = released.WithButton(MouseButton.Left);
            }

            if (escape)
            {
                InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.Escape));
                InputSystem.QueueStateEvent(mouse, released);
            }
            else
            {
                MouseState pressed = released;
                InputSystem.QueueStateEvent(mouse, pressed.WithButton(MouseButton.Right));
            }

            yield return null;
            List<RaycastResult> hits = new List<RaycastResult>();
            EventSystem.current.RaycastAll(new PointerEventData(EventSystem.current) { position = mouse.position.ReadValue() }, hits);
            cancelInputSnapshot = "escape=" + escape + ", focus=" + Application.isFocused + ", before=" + previouslyPressed +
                ", pressed=" + mouse.rightButton.wasPressedThisFrame + ", current=" + Mouse.current?.deviceId +
                ", expected=" + mouse.deviceId + ", position=" + mouse.position.ReadValue() +
                ", UI=" + string.Join(", ", hits.Where(hit => hit.gameObject.GetComponentInParent<Canvas>() != null).Select(hit => hit.gameObject.name));
            InputSystem.QueueStateEvent(keyboard, new KeyboardState());
            InputSystem.QueueStateEvent(mouse, released);
            yield return null;
        }

        [UnityTest]
        public IEnumerator CancelInputsAbortManualPathsAndIgnoreTheFollowingRelease()
        {
            session.Events.AutoDeploy();
            yield return Planning();
            Mouse mouse = InputSystem.AddDevice<Mouse>();
            Keyboard keyboard = InputSystem.AddDevice<Keyboard>();
            try
            {
                foreach (bool escape in new[] { true, false })
                {
                    session.Events.Select(1, true);
                    GridCell source = session.Selected.Cell;
                    GridCell target = session.Match.Reachable(1).First(cell => cell != source);
                    session.Events.SetAction(BattleAction.Move);
                    session.Events.Tile(target);
                    string reservation = JsonUtility.ToJson(session.View.FindOrder(1));
                    int reserved = session.View.ReservedAP;
                    yield return null;
                    yield return null;
                    Physics.SyncTransforms();
                    LocalBattleCamera rig = root.GetComponentInChildren<LocalBattleCamera>();
                    LocalBattleWorld world = root.GetComponentInChildren<LocalBattleWorld>();
                    Vector2 start = rig.Camera.WorldToScreenPoint(world.Position(source) + Vector3.up * 0.75f);
                    Vector2 end = rig.Camera.WorldToScreenPoint(world.Position(target) + Vector3.up * 0.05f);
                    InputSystem.QueueStateEvent(mouse, new MouseState { position = start }.WithButton(MouseButton.Left));
                    yield return null;
                    InputSystem.QueueStateEvent(mouse, new MouseState { position = end }.WithButton(MouseButton.Left));
                    yield return null;
                    Assert.That(session.Armed, Is.False);
                    Assert.That(session.PathPreview, Is.Not.Empty);

                    yield return PressCancel(mouse, keyboard, end, escape, true);
                    Assert.That(session.SelectedId, Is.EqualTo(1));
                    Assert.That(session.PathPreview, Is.Empty);
                    InputSystem.QueueStateEvent(mouse, new MouseState { position = end });
                    yield return null;
                    Assert.That(session.Armed, Is.False);
                    Assert.That(session.SelectedId, Is.EqualTo(1));
                    Assert.That(JsonUtility.ToJson(session.View.FindOrder(1)), Is.EqualTo(reservation));
                    Assert.That(session.View.ReservedAP, Is.EqualTo(reserved));

                    yield return PressCancel(mouse, keyboard, end, escape);
                    Assert.That(session.SelectedId, Is.Zero);
                }

                LogAssert.NoUnexpectedReceived();
            }
            finally
            {
                InputSystem.RemoveDevice(mouse);
                InputSystem.RemoveDevice(keyboard);
            }
        }

        [UnityTest]
        public IEnumerator RightClickDoesNotDeployOrCancelThroughUi()
        {
            Mouse mouse = InputSystem.AddDevice<Mouse>();
            Keyboard keyboard = InputSystem.AddDevice<Keyboard>();
            try
            {
                GridCell home = new GridCell(session.Rules.Width / 2, session.Rules.HomeHeight / 2);
                session.Events.Focus(home);
                yield return null;
                LocalBattleCamera rig = root.GetComponentInChildren<LocalBattleCamera>();
                LocalBattleWorld world = root.GetComponentInChildren<LocalBattleWorld>();
                Vector2 point = rig.Camera.WorldToScreenPoint(world.Position(home));
                Assert.That(session.Match.Phase, Is.EqualTo(BattlePhase.BasePlacement));
                yield return PressCancel(mouse, keyboard, point, false);
                Assert.That(session.Match.Phase, Is.EqualTo(BattlePhase.BasePlacement));
                Assert.That(session.View.OwnBase.Placed, Is.False);

                session.Events.AutoDeploy();
                yield return Planning();
                session.Events.Select(1);
                session.Events.SetAction(BattleAction.Attack);
                Assert.That(session.Armed, Is.True);
                point = RectTransformUtility.WorldToScreenPoint(null, Button("Ready").transform.position);
                yield return PressCancel(mouse, keyboard, point, false);
                Assert.That(session.Armed, Is.True);
                Assert.That(session.SelectedId, Is.EqualTo(1));
                Assert.That(session.View.Orders, Is.Empty);
                LogAssert.NoUnexpectedReceived();
            }
            finally
            {
                InputSystem.RemoveDevice(mouse);
                InputSystem.RemoveDevice(keyboard);
            }
        }

        [UnityTest]
        public IEnumerator EnemyRosterUsesPublicMaximumAndDimsLastObservedHealth()
        {
            session.Events.AutoDeploy();
            yield return Planning();
            LocalRosterCard card = GameObject.Find("Enemy card 1").GetComponent<LocalRosterCard>();
            BattleView view = session.View;
            view.Units.RemoveAll(unit => unit.Id == 6);
            view.KnownEnemies.RemoveAll(observation => observation.Unit.Id == 6);
            view.Turn = 5;
            card.Render(view);
            Assert.That(card.transform.Find("Character name").GetComponent<TMP_Text>().text, Is.EqualTo("1"));
            Assert.That(card.transform.Find("Health").GetComponent<TMP_Text>().text, Is.EqualTo("14/14"));
            TMP_Text age = card.transform.Find("Observation age/Status").GetComponent<TMP_Text>();
            Assert.That(age.text, Is.EqualTo("-"));
            Image fill = card.transform.Find("Health track/Health fill").GetComponent<Image>();
            Assert.That(fill.rectTransform.anchorMax.x, Is.EqualTo(1));
            BattleUnit observed = new BattleUnit { Id = 6, Owner = 1, Slot = 0, Health = 5, Placed = true };
            view.KnownEnemies.Add(new UnitObservation { Unit = observed, Turn = 3 });
            card.Render(view);
            Assert.That(age.text, Is.EqualTo("2T"));
            Assert.That(card.transform.Find("Health").GetComponent<TMP_Text>().text, Is.EqualTo("5/14"));
            Color dimHealth = card.transform.Find("HP heart").GetComponent<Image>().color;
            Color dimBar = fill.color;
            view.Units.Add(observed.Copy());
            card.Render(view);
            Assert.That(age.transform.parent.gameObject.activeSelf, Is.False);
            Assert.That(card.transform.Find("HP heart").GetComponent<Image>().color.r, Is.GreaterThan(dimHealth.r));
            Assert.That(fill.color.r, Is.GreaterThan(dimBar.r));
            session.Events.Select(6);
            Assert.That(session.SelectedId, Is.EqualTo(6));
            Assert.That(Button("Action Attack").interactable, Is.False);
            Image frame = card.transform.Find("Team accent").GetComponent<Image>();
            Assert.That(frame.color.r, Is.GreaterThan(frame.color.g));
            LogAssert.NoUnexpectedReceived();
        }

        [UnityTest]
        public IEnumerator CraftEntryStatsAndHoverTouchTooltipsUseCompactUi()
        {
            session.Events.AutoDeploy();
            yield return Planning();
            session.Events.Select(1);
            Button("Action Move").onClick.Invoke();
            LocalActionDetailsView details = root.GetComponentInChildren<LocalActionDetailsView>(true);
            Assert.That(details.GetComponentsInChildren<LocalStatTooltip>(true).Length, Is.EqualTo(3));
            LocalActionTextTooltip inline = details.GetComponentInChildren<LocalActionTextTooltip>(true);
            TMP_Text body = inline.GetComponent<TMP_Text>();
            Assert.That(body.enableAutoSizing, Is.False);
            StringAssert.Contains("along a clear path", body.text);
            StringAssert.DoesNotContain("damage", body.text);
            LocalStatTooltip tooltip = details.GetComponentInChildren<LocalStatTooltip>(true);
            GameObject bubble = tooltip.transform.Find("Tooltip").gameObject;
            PointerEventData pointer = new PointerEventData(EventSystem.current) { pointerId = -1 };
            tooltip.OnPointerEnter(pointer);
            Assert.That(bubble.activeSelf, Is.True);
            tooltip.OnPointerExit(pointer);
            Assert.That(bubble.activeSelf, Is.False);
            pointer.pointerId = 1;
            tooltip.OnPointerClick(pointer);
            Assert.That(bubble.activeSelf, Is.True);
            tooltip.OnPointerClick(pointer);
            Assert.That(bubble.activeSelf, Is.False);
            yield return null;
            Canvas.ForceUpdateCanvases();
            body.ForceMeshUpdate();
            Assert.That(body.textInfo.characterInfo.Take(body.textInfo.characterCount).Count(character => character.elementType == TMP_TextElementType.Sprite), Is.GreaterThan(0));
            Assert.That(body.textInfo.linkCount, Is.GreaterThan(0));
            TMP_CharacterInfo first = body.textInfo.characterInfo[body.textInfo.linkInfo[0].linkTextfirstCharacterIndex];
            Vector3 center = body.transform.TransformPoint((first.bottomLeft + first.topRight) * 0.5f);
            pointer.position = RectTransformUtility.WorldToScreenPoint(null, center);
            pointer.pointerId = -1;
            GameObject inlineBubble = details.transform.Find("Keyword tooltip").gameObject;
            inline.OnPointerMove(pointer);
            Assert.That(inlineBubble.activeSelf, Is.True, "Hover the actual inline glyph rectangle.");
            StringAssert.Contains("Maximum path length", inlineBubble.GetComponentInChildren<TMP_Text>().text);
            inline.OnPointerExit(pointer);
            Assert.That(inlineBubble.activeSelf, Is.False);
            pointer.pointerId = 1;
            inline.OnPointerClick(pointer);
            Assert.That(inlineBubble.activeSelf, Is.True);
            inline.OnPointerClick(pointer);
            Assert.That(inlineBubble.activeSelf, Is.False);
            Button("Action Equipment").onClick.Invoke();
            Assert.That(inlineBubble.activeSelf, Is.False);
            Assert.That(Button("Craft 0").gameObject.activeInHierarchy, Is.True);
            yield return null;
            Canvas.ForceUpdateCanvases();
            RectTransform craftPopup = (RectTransform)root.GetComponentsInChildren<RectTransform>(true)
                .Single(rect => rect.name == "Craft equipment popup");
            Vector3[] popupCorners = new Vector3[4];
            Vector3[] buttonCorners = new Vector3[4];
            craftPopup.GetWorldCorners(popupCorners);
            ((RectTransform)Button("Action Equipment").transform).GetWorldCorners(buttonCorners);
            Assert.That(popupCorners[1].y, Is.LessThan(buttonCorners[0].y));
            Assert.That(popupCorners[0].x, Is.GreaterThanOrEqualTo(Screen.safeArea.xMin));
            Assert.That(popupCorners[2].x, Is.LessThanOrEqualTo(Screen.safeArea.xMax));
            Assert.That(popupCorners[0].y, Is.GreaterThanOrEqualTo(Screen.safeArea.yMin));
            Assert.That(craftPopup.rect.width, Is.LessThan(((RectTransform)craftPopup.parent).rect.width * 0.5f));
            Assert.That(session.Armed, Is.False);
            int ap = session.View.AP;
            Button("Craft 0").onClick.Invoke();
            Assert.That(session.Selected.Equipment, Is.Zero);
            Assert.That(session.View.Materials, Is.EqualTo(1));
            Assert.That(session.View.AP, Is.EqualTo(ap));
            Assert.That(Button("Craft 0").gameObject.activeInHierarchy, Is.False);
            Button("Action Equipment").onClick.Invoke();
            Assert.That(session.Armed, Is.True);
            session.Events.CancelTarget();
            Button("Inventory slot 1").onClick.Invoke();
            Button("Craft 1").onClick.Invoke();
            LocalEquipmentConfirmationView confirmation = root.GetComponentInChildren<LocalEquipmentConfirmationView>(true);
            Assert.That(confirmation.gameObject.activeSelf, Is.True);
            Button("Keep equipment").onClick.Invoke();
            Assert.That(session.Selected.Equipment, Is.Zero);
            Assert.That(session.View.Materials, Is.EqualTo(1));
            LogAssert.NoUnexpectedReceived();
        }

        [UnityTest]
        public IEnumerator NarrativeDescriptionsKeepAllEffectsReadableInsideTheFixedPanel()
        {
            configuration.InitialCraftMaterials = 10;
            configuration.TurnIncome = configuration.MaximumAP;
            session.Initialize(configuration);
            session.Events.AutoDeploy();
            yield return Planning();
            LocalActionDetailsView details = root.GetComponentInChildren<LocalActionDetailsView>(true);
            TMP_Text body = details.GetComponentInChildren<LocalActionTextTooltip>(true).GetComponent<TMP_Text>();
            ScrollRect scroll = details.GetComponentInChildren<ScrollRect>(true);
            RectTransform main = (RectTransform)root.GetComponentsInChildren<Transform>(true).Single(child => child.name == "AP and inventory");
            Vector2 mainMinimum = main.anchorMin;
            Vector2 mainMaximum = main.anchorMax;

            for (int slot = 0; slot < GameDefinitions.CharactersPerTeam; slot++)
            {
                session.Events.Select(slot + 1);
                foreach (BattleAction action in new[] { BattleAction.Move, BattleAction.Attack, BattleAction.Skill, BattleAction.Wait })
                {
                    session.Events.SetAction(action);
                    yield return null;
                    Canvas.ForceUpdateCanvases();
                    body.ForceMeshUpdate();
                    Assert.That(body.enableAutoSizing, Is.False);
                    Assert.That(body.fontSize, Is.GreaterThanOrEqualTo(16));
                    Assert.That(float.IsNaN(body.preferredHeight), Is.False);
                    Assert.That(body.rectTransform.rect.height, Is.GreaterThanOrEqualTo(body.preferredHeight - 0.1f));
                    Assert.That(scroll.content, Is.SameAs(body.rectTransform));
                    Assert.That(main.anchorMin, Is.EqualTo(mainMinimum));
                    Assert.That(main.anchorMax, Is.EqualTo(mainMaximum));
                }
            }

            session.Events.Select(1);
            for (int equipment = 0; equipment < configuration.Equipment.Length; equipment++)
            {
                session.Events.Craft(equipment, true);
                session.Events.SetAction(BattleAction.Equipment);
                yield return null;
                Canvas.ForceUpdateCanvases();
                body.ForceMeshUpdate();
                Assert.That(body.rectTransform.rect.height, Is.GreaterThanOrEqualTo(body.preferredHeight - 0.1f));
                scroll.verticalNormalizedPosition = 0;
                yield return null;
                if (body.preferredHeight > scroll.viewport.rect.height)
                {
                    Assert.That(scroll.verticalNormalizedPosition, Is.EqualTo(0).Within(0.01f));
                }
                session.Events.CancelTarget();
            }

            session.Events.SetAction(BattleAction.Equipment);
            Vector2 originalViewport = scroll.viewport.anchorMax;
            scroll.viewport.anchorMax = new Vector2(0.55f, originalViewport.y);
            yield return null;
            Canvas.ForceUpdateCanvases();
            Assert.That(body.preferredHeight, Is.GreaterThan(scroll.viewport.rect.height), "Narrow layout must exercise a genuinely long description.");
            scroll.verticalNormalizedPosition = 0;
            yield return null;
            Vector3[] contentCorners = new Vector3[4];
            Vector3[] viewportCorners = new Vector3[4];
            scroll.content.GetWorldCorners(contentCorners);
            scroll.viewport.GetWorldCorners(viewportCorners);
            Assert.That(contentCorners[0].y, Is.EqualTo(viewportCorners[0].y).Within(1), "The end of the description must be reachable.");
            scroll.viewport.anchorMax = originalViewport;

            session.Events.ClearSelection();
            Assert.That(details.gameObject.activeInHierarchy, Is.False);
            Assert.That(main.gameObject.activeInHierarchy, Is.True);
            LogAssert.NoUnexpectedReceived();
        }

        private IEnumerator Capture(string filename)
        {
            string folder = Environment.GetEnvironmentVariable("TURNZERO_LOCAL_PREVIEWS");

            if (string.IsNullOrEmpty(folder))
            {
                yield break;
            }

            Directory.CreateDirectory(folder);
            yield return null;
            yield return null;
            Canvas.ForceUpdateCanvases();

            Canvas canvas = root.GetComponentInChildren<LocalBattleHud>(true).GetComponent<Canvas>();
            Camera main = root.GetComponentInChildren<LocalBattleCamera>().Camera;

            int width = Screen.width;
            int height = Screen.height;

            Rect viewport = main.rect;
            float aspect = main.aspect;

            RenderTexture worldTexture = new RenderTexture(
                Mathf.Max(1, Mathf.RoundToInt(width * viewport.width)),
                Mathf.Max(1, Mathf.RoundToInt(height * viewport.height)),
                24);

            RenderTexture finalTexture = new RenderTexture(width, height, 24);
            Texture2D pixels = new Texture2D(width, height, TextureFormat.RGBA32, false);

            GameObject captureObject = new GameObject("QA UI camera", typeof(Camera));
            Camera captureCamera = captureObject.GetComponent<Camera>();

            RenderTexture previousTarget = main.targetTexture;
            RenderTexture previousActive = RenderTexture.active;

            GameObject rawObject = new GameObject("QA board image", typeof(RectTransform), typeof(RawImage));

            try
            {
                worldTexture.Create();
                finalTexture.Create();

                main.rect = new Rect(0, 0, 1, 1);
                main.targetTexture = worldTexture;
                main.aspect = aspect;

                RenderPipeline.SubmitRenderRequest(main, new UniversalRenderPipeline.SingleCameraRequest
                {
                    destination = worldTexture
                });

                main.targetTexture = previousTarget;
                main.rect = viewport;
                main.aspect = aspect;

                captureCamera.clearFlags = CameraClearFlags.SolidColor;
                captureCamera.backgroundColor = new Color(0.015f, 0.025f, 0.04f);
                captureCamera.orthographic = true;

                captureCamera.cullingMask = 1 << LayerMask.NameToLayer("UI");
                captureCamera.targetTexture = finalTexture;

                rawObject.layer = LayerMask.NameToLayer("UI");
                rawObject.transform.SetParent(canvas.transform, false);
                rawObject.transform.SetAsFirstSibling();

                RectTransform rect = rawObject.GetComponent<RectTransform>();

                rect.anchorMin = viewport.min;
                rect.anchorMax = viewport.max;
                rect.offsetMin = rect.offsetMax = Vector2.zero;

                rawObject.GetComponent<RawImage>().texture = worldTexture;
                rawObject.GetComponent<RawImage>().raycastTarget = false;

                canvas.renderMode = RenderMode.ScreenSpaceCamera;
                canvas.worldCamera = captureCamera;
                canvas.planeDistance = 1;

                Canvas.ForceUpdateCanvases();
                RenderPipeline.SubmitRenderRequest(captureCamera, new UniversalRenderPipeline.SingleCameraRequest
                {
                    destination = finalTexture
                });

                RenderTexture.active = finalTexture;
                pixels.ReadPixels(new Rect(0, 0, width, height), 0, 0);
                pixels.Apply();
                File.WriteAllBytes(Path.Combine(folder, filename), pixels.EncodeToPNG());
            }
            finally
            {
                main.targetTexture = previousTarget;
                main.rect = viewport;
                main.aspect = aspect;
                RenderTexture.active = previousActive;

                canvas.renderMode = RenderMode.ScreenSpaceOverlay;
                canvas.worldCamera = null;

                Object.Destroy(rawObject);
                Object.Destroy(captureObject);
                Object.Destroy(pixels);
                worldTexture.Release();
                finalTexture.Release();
                Object.Destroy(worldTexture);
                Object.Destroy(finalTexture);
            }

            yield return null;
        }

        [UnityTest]
        public IEnumerator ReadyCanBeUnlockedThroughTheHudWithoutRestartingPlanning()
        {
            session.Events.AutoDeploy();
            yield return Planning();

            session.Events.Select(1);
            session.Events.SetAction(BattleAction.Move);

            GridCell target = new GridCell(session.Selected.Cell.X, session.Selected.Cell.Y + 1);

            session.Events.Tile(target);

            int reserved = session.View.ReservedAP;
            double seconds = session.View.SecondsLeft;

            Button("Ready").onClick.Invoke();
            Assert.That(session.View.Ready, Is.True);

            Assert.That(Button("Ready").interactable, Is.True);

            Button("Ready").onClick.Invoke();
            Assert.That(session.View.Ready, Is.False);

            Assert.That(session.View.ReservedAP, Is.EqualTo(reserved));
            Assert.That(session.View.SecondsLeft, Is.LessThanOrEqualTo(seconds));
            LogAssert.NoUnexpectedReceived();
        }

        [UnityTest]
        public IEnumerator SimultaneousMovesStartOnTheSameFrameAndRestoreTheManualCamera()
        {
            session.Events.AutoDeploy();
            yield return Planning();

            configuration.MoveSeconds = 0.15f;
            configuration.ActionLeadSeconds = 0.4f;

            foreach (int id in new[] { 1, 2 })
            {
                session.Events.Select(id);
                session.Events.SetAction(BattleAction.Move);

                session.Events.Tile(new GridCell(session.Selected.Cell.X, session.Selected.Cell.Y + 2));
            }

            List<int> frames = new List<int>();
            List<Vector3> shotPositions = new List<Vector3>();
            LocalBattleCamera rig = root.GetComponentInChildren<LocalBattleCamera>();
            Action<BattleCue> observe = cue =>
            {
                if (cue.Kind == CueKind.Move)
                {
                    frames.Add(Time.frameCount);
                    shotPositions.Add(rig.Camera.transform.position);
                }
            };

            Vector3 focus = rig.FocusPoint;
            float zoom = rig.Zoom;
            LocalBattleWorld world = root.GetComponentInChildren<LocalBattleWorld>();
            int framedMoves = 0;
            int shots = 0;

            session.Events.MovementRequested += (cues, _) =>
            {
                Bounds bounds = new Bounds(world.Position(cues[0].Source), Vector3.zero);
                foreach (BattleCue cue in cues)
                {
                    bounds.Encapsulate(world.Position(cue.Source));
                    bounds.Encapsulate(world.Position(cue.Target));
                }

                Assert.That(rig.FocusPoint, Is.EqualTo(bounds.center));
                framedMoves = cues.Count;
                shots++;
            };
            session.Events.CueRequested += observe;

            Button("Resolve").onClick.Invoke();
            yield return Planning();

            session.Events.CueRequested -= observe;

            Assert.That(frames.Count, Is.EqualTo(4));
            Assert.That(framedMoves, Is.EqualTo(4));
            Assert.That(shots, Is.EqualTo(1));
            Assert.That(frames.Distinct().Count(), Is.EqualTo(2));
            Assert.That(frames[0], Is.EqualTo(frames[1]));
            Assert.That(frames[2], Is.EqualTo(frames[3]));
            Assert.That(Vector3.Distance(shotPositions[0], shotPositions[3]), Is.LessThan(0.02f));

            Assert.That(rig.FocusPoint, Is.EqualTo(focus));
            Assert.That(rig.Zoom, Is.EqualTo(zoom));

            session.Events.Select(1);
            LineRenderer[] lines = world.GetComponentsInChildren<LineRenderer>().Where(line => line.name == "Actual movement").ToArray();
            Assert.That(lines.Count(line => !line.loop && line.positionCount == 3), Is.EqualTo(1));
            Assert.That(lines.Count(line => line.loop), Is.EqualTo(1));
            session.Events.SetAction(BattleAction.Move);
            session.Events.Tile(new GridCell(session.Selected.Cell.X, session.Selected.Cell.Y - 1));
            Assert.That(session.View.Orders.Count, Is.EqualTo(1));
            Assert.That(lines.All(line => line.gameObject.activeInHierarchy), Is.True);
            session.Events.Ready();
            Assert.That(lines.All(line => line.gameObject.activeInHierarchy), Is.True);
            session.Events.Switch();
            Assert.That(session.MovementHistory(), Is.Empty);
            Assert.That(lines.All(line => !line.gameObject.activeInHierarchy), Is.True);
            session.Events.Switch();
            Assert.That(lines.All(line => line.gameObject.activeInHierarchy), Is.True);
            session.Events.Resolve();
            yield return null;
            Assert.That(session.MovementHistory(), Is.Empty);
            Assert.That(lines.All(line => !line.gameObject.activeInHierarchy), Is.True);
            session.Events.Resolve();
            yield return Planning();

            LogAssert.NoUnexpectedReceived();
        }

        [UnityTest]
        public IEnumerator PlaybackCameraAcceptsDragAndZoomAndKeepsTheLastManualPose()
        {
            session.Events.AutoDeploy();
            yield return Planning();
            configuration.MoveSeconds = 0.7f;
            configuration.ResultHoldSeconds = 0.2f;
            configuration.ActionLeadSeconds = 0.4f;
            LocalBattleCamera rig = root.GetComponentInChildren<LocalBattleCamera>();
            session.Events.Select(1);
            session.Events.SetAction(BattleAction.Move);
            session.Events.Tile(new GridCell(session.Selected.Cell.X, session.Selected.Cell.Y + 2));
            Assert.That(session.View.Orders.Count, Is.EqualTo(1));
            Mouse mouse = InputSystem.AddDevice<Mouse>();
            Keyboard keyboard = InputSystem.AddDevice<Keyboard>();
            try
            {
                bool fired = false;
                session.Events.CueRequested += cue => fired |= cue.Kind == CueKind.Move;
                session.Events.Resolve();
                float deadline = Time.realtimeSinceStartup + 3;
                while (!fired && Time.realtimeSinceStartup < deadline)
                {
                    yield return null;
                }

                Assert.That(fired, Is.True);
                Assert.That(rig.ManualEnabled, Is.False);
                Vector2 input = new Vector2(Screen.width * 0.5f, Screen.height * 0.51f);
                InputSystem.QueueStateEvent(mouse, new MouseState { position = input, scroll = new Vector2(0, 32) });
                yield return null;
                Assert.That(rig.ManualEnabled, Is.True);
                Assert.That(Button("Ready").interactable, Is.True);
                Assert.That(Button("Ready").GetComponentInChildren<TMP_Text>().text, Does.Contain("AUTO CAMERA"));

                Button("Ready").onClick.Invoke();
                Assert.That(rig.ManualEnabled, Is.False);
                InputSystem.QueueStateEvent(mouse, new MouseState { position = input }.WithButton(MouseButton.Left));
                yield return null;
                InputSystem.QueueStateEvent(mouse, new MouseState { position = input + Vector2.right * 50 }.WithButton(MouseButton.Left));
                yield return null;
                Assert.That(rig.ManualEnabled, Is.True);
                InputSystem.QueueStateEvent(mouse, new MouseState { position = input + Vector2.right * 50 });
                InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.C));
                yield return null;
                Assert.That(rig.ManualEnabled, Is.False);
                InputSystem.QueueStateEvent(keyboard, new KeyboardState());
                InputSystem.QueueStateEvent(mouse, new MouseState { position = input, scroll = new Vector2(0, -32) });
                yield return null;
                Assert.That(rig.ManualEnabled, Is.True);
                session.Events.Pan(new Vector2(70, -20));

                Vector3 focus = rig.FocusPoint;
                float zoom = rig.Zoom;
                yield return Planning();
                Assert.That(session.Match.Turn, Is.EqualTo(2));
                Assert.That(rig.FocusPoint, Is.EqualTo(focus));
                Assert.That(rig.Zoom, Is.EqualTo(zoom));
                Assert.That(rig.CanResumeAuto, Is.False);
            }
            finally
            {
                InputSystem.RemoveDevice(mouse);
                InputSystem.RemoveDevice(keyboard);
            }
        }

        [UnityTest]
        public IEnumerator KillRewardFlashesTheActualApIncreaseThroughTheReplay()
        {
            session.Events.AutoDeploy();
            yield return Planning();
            yield return AdvanceDeadeye();

            int rewards = 0;
            bool flash = false;

            Action<BattleCue> observe = cue =>
            {
                if (cue.Kind != CueKind.Reward || cue.Owner != 0)
                {
                    return;
                }

                rewards++;
                flash = Text("AP heading").text == $"+{cue.APDelta} AP";
            };

            session.Events.CueRequested += observe;

            for (int i = 0; i < 4 && rewards == 0; i++)
            {
                session.Events.Select(5);
                BattleAction action = session.Selected.ReadyOn[(int)BattleAction.Skill] <= session.Match.Turn
                    ? BattleAction.Skill
                    : BattleAction.Attack;

                session.Events.SetAction(action);
                session.Events.Tile(session.Match.DebugSnapshot().Units.Single(u => u.Id == 6).Cell);
                Assert.That(session.View.Orders.Any(o => o.UnitId == 5), Is.True, session.Message);

                Button("Resolve").onClick.Invoke();
                yield return Planning();
            }

            session.Events.CueRequested -= observe;

            Assert.That(rewards, Is.EqualTo(1));
            Assert.That(flash, Is.True);

            session.Events.Restart();
            yield return null;

            Assert.That(Text("AP heading").text, Is.Empty);
            LogAssert.NoUnexpectedReceived();
        }

        private IEnumerator AdvanceDeadeye()
        {
            session.Events.Select(5);
            GridCell start = session.Selected.Cell;
            GridCell target = new GridCell(start.X, start.Y + session.Rules.Characters[session.Selected.Slot].Move.Range);
            session.Events.SetAction(BattleAction.Move);
            session.Events.Tile(target);
            Assert.That(session.View.FindOrder(5)?.Target, Is.EqualTo(target), session.Message);
            session.Events.Resolve();
            yield return Planning();
            Assert.That(session.View.FindUnit(5)?.Cell, Is.EqualTo(target));
        }

        [UnityTest]
        public IEnumerator CompletelyHiddenMovementDoesNotStartACameraTransition()
        {
            session.Events.AutoDeploy();
            yield return Planning();

            MatchState before = session.Match.DebugSnapshot();
            MatchState after = before.Copy();

            BattleUnit actor = after.Units.Single(u => u.Id == 6);
            GridCell source = actor.Cell;

            actor.Cell = new GridCell(source.X, source.Y + 1);
            ResolutionStep step = new ResolutionStep
            {
                Before = before,
                After = after,
                SimultaneousMovement = true,
                Phase = 2
            };

            step.Cues.Add(new BattleCue
            {
                Kind = CueKind.Move,
                Owner = 1,
                ActorId = 6,
                Source = source,
                Target = actor.Cell
            });
            Assert.That(step.VisibleCues(session.Rules, 0, false), Is.Empty);

            BattleTimeline timeline = new BattleTimeline
            {
                Final = after
            };

            timeline.Steps.Add(step);

            int moves = 0;
            Action<IReadOnlyList<BattleCue>, BattleView> observe = (_, __) => moves++;

            session.Events.MovementRequested += observe;

            BattlePlayback playback = new BattlePlayback(configuration, session.Events);

            yield return playback.Play(timeline, session.Rules, 0, false, _ =>
            {
            });
            session.Events.MovementRequested -= observe;

            Assert.That(moves, Is.Zero);
            LogAssert.NoUnexpectedReceived();
        }

        [UnityTest]
        public IEnumerator ViewSnapshotsAreSharedUntilMatchOrPerspectiveChanges()
        {
            session.Events.AutoDeploy();
            yield return Planning();

            BattleView initial = session.View;
            double remaining = session.SecondsLeft;

            yield return null;
            yield return null;

            Assert.That(session.View, Is.SameAs(initial));
            Assert.That(session.SecondsLeft, Is.LessThan(remaining));

            session.Events.Select(2);
            session.Events.Hover(new GridCell(5, 5));

            Assert.That(session.View, Is.SameAs(initial));

            BattleUnit unit = initial.Units.First(u => u.Id == 1);
            GridCell target = session.Match.Reachable(unit.Id).First(cell => cell != unit.Cell);
            BattleOrder order = new BattleOrder
            {
                UnitId = unit.Id,
                Action = BattleAction.Move,
                Target = target,
                Path = session.Match.Path(unit.Id, target)
            };

            Assert.That(session.Match.Queue(0, initial.Turn, order, out string error), Is.True, error);
            BattleView queued = session.View;

            Assert.That(queued, Is.Not.SameAs(initial));
            Assert.That(queued.Orders.Single().UnitId, Is.EqualTo(unit.Id));
            Assert.That(session.Match.Craft(0, unit.Id, 0, false, out error), Is.True, error);

            BattleView crafted = session.View;

            Assert.That(crafted, Is.Not.SameAs(queued));
            Assert.That(crafted.Materials, Is.EqualTo(initial.Materials - 1));
            Assert.That(crafted.Units.First(candidate => candidate.Id == unit.Id).Equipment, Is.Zero);

            session.Events.Ready();

            Assert.That(session.View, Is.Not.SameAs(crafted));
            Assert.That(session.View.Ready, Is.True);

            session.Events.Switch();

            BattleView opponent = session.View;

            Assert.That(opponent.Player, Is.EqualTo(1));

            session.Events.Reveal();

            Assert.That(session.View, Is.Not.SameAs(opponent));

            session.Events.Restart();

            Assert.That(session.View.Phase, Is.EqualTo(BattlePhase.BasePlacement));
            Assert.That(session.View.Player, Is.Zero);
        }

        [UnityTest]
        public IEnumerator RebindingHudKeepsSingleReadyAndCraftHandlers()
        {
            LocalBattleHud hud = root.GetComponentInChildren<LocalBattleHud>();

            LocalBattleCamera camera = root.GetComponentInChildren<LocalBattleCamera>();
            hud.Bind(session, camera);
            hud.Bind(session, camera);
            session.Events.AutoDeploy();
            yield return Planning();

            Button("Ready").onClick.Invoke();

            Assert.That(session.View.Ready, Is.True);

            Button("Ready").onClick.Invoke();

            Assert.That(session.View.Ready, Is.False);

            LocalEquipmentConfirmationView confirmation = root.GetComponentInChildren<LocalEquipmentConfirmationView>(true);

            Button("Action Equipment").onClick.Invoke();
            Button("Craft 0").onClick.Invoke();

            Assert.That(session.View.Materials, Is.EqualTo(1));
            Assert.That(session.Selected.Equipment, Is.Zero);
            Assert.That(confirmation.gameObject.activeSelf, Is.False);

            Button("Inventory slot 1").onClick.Invoke();
            Button("Craft 1").onClick.Invoke();

            Assert.That(confirmation.gameObject.activeSelf, Is.True);

            Button("Keep equipment").onClick.Invoke();

            Assert.That(confirmation.gameObject.activeSelf, Is.False);
            Assert.That(session.View.Materials, Is.EqualTo(1));

            Button("Inventory slot 1").onClick.Invoke();
            Button("Craft 1").onClick.Invoke();
            Button("Confirm replacement").onClick.Invoke();

            Assert.That(session.View.Materials, Is.Zero);
            Assert.That(session.Selected.Equipment, Is.EqualTo(1));
            Assert.That(confirmation.gameObject.activeSelf, Is.False);
        }


        [UnityTest]
        public IEnumerator PreviewBufferCopiesCallerChangesAndSkipsRepeatedRefreshes()
        {
            session.Events.AutoDeploy();
            yield return Planning();
            session.Events.Select(1);

            int changes = 0;
            Action changed = () => changes++;
            List<GridCell> caller = new List<GridCell> { new GridCell(1, 1) };
            session.Events.Changed += changed;

            try
            {
                session.Events.PreviewPath(caller);
                List<GridCell> buffer = session.PathPreview;

                Assert.That(changes, Is.EqualTo(1));

                caller.Clear();

                Assert.That(session.PathPreview.Count, Is.EqualTo(1));

                caller.Add(new GridCell(1, 1));
                session.Events.PreviewPath(caller);

                Assert.That(changes, Is.EqualTo(1));

                caller[0] = new GridCell(1, 2);
                session.Events.PreviewPath(caller);

                Assert.That(changes, Is.EqualTo(2));
                Assert.That(session.PathPreview, Is.SameAs(buffer));
                Assert.That(session.PathPreview[0], Is.EqualTo(new GridCell(1, 2)));

                caller.Clear();
                session.Events.PreviewPath(caller);
                session.Events.PreviewPath(caller);

                Assert.That(changes, Is.EqualTo(3));
                Assert.That(session.PathPreview, Is.Empty);
            }
            finally
            {
                session.Events.Changed -= changed;
            }

            yield return null;
        }

        [UnityTest]
        public IEnumerator PinchUsesFirstTwoTouchesWithoutRedrawingAnEmptyPreview()
        {
            session.Events.AutoDeploy();
            yield return Planning();

            LocalBattleCamera rig = root.GetComponentInChildren<LocalBattleCamera>();
            Vector2 center = rig.Camera.pixelRect.center;
            Touchscreen touch = InputSystem.AddDevice<Touchscreen>();
            int changes = 0;
            Action changed = () => changes++;
            session.Events.Changed += changed;

            try
            {
                for (int id = 1; id <= 3; id++)
                {
                    Vector2 position = id == 1
                        ? center - new Vector2(30, 0)
                        : id == 2 ? center + new Vector2(30, 0) : center + new Vector2(0, 60);

                    InputSystem.QueueStateEvent(touch, new TouchState
                    {
                        touchId = id,
                        phase = UnityEngine.InputSystem.TouchPhase.Began,
                        position = position,
                        pressure = 1
                    });
                }

                yield return null;
                float initial = rig.Zoom;

                InputSystem.QueueStateEvent(touch, new TouchState
                {
                    touchId = 3,
                    phase = UnityEngine.InputSystem.TouchPhase.Moved,
                    position = center + new Vector2(0, 100),
                    pressure = 1
                });
                yield return null;

                Assert.That(rig.Zoom, Is.EqualTo(initial).Within(0.0001f));
                Assert.That(changes, Is.Zero);

                InputSystem.QueueStateEvent(touch, new TouchState
                {
                    touchId = 2,
                    phase = UnityEngine.InputSystem.TouchPhase.Moved,
                    position = center + new Vector2(80, 0),
                    pressure = 1
                });
                yield return null;

                Assert.That(Mathf.Abs(rig.Zoom - initial), Is.GreaterThan(0.001f));
                Assert.That(changes, Is.Zero);
                Assert.That(session.PathPreview, Is.Empty);
            }
            finally
            {
                session.Events.Changed -= changed;
                InputSystem.RemoveDevice(touch);
            }
        }

        [UnityTest]
        public IEnumerator BotModePreservesHumanDeploymentAfterLobbySetup()
        {
            session.Initialize(configuration, new LocalMatchSetup { Mode = LocalBattleMode.HumanVsBot });
            Assert.That(session.Mode, Is.EqualTo(LocalBattleMode.HumanVsBot));
            session.Events.Tile(new GridCell(3, 3));

            for (int i = 0; i < 5; i++)
            {
                session.Events.Tile(new GridCell(3, 4));
            }

            yield return Planning();
            Assert.That(session.Player, Is.Zero);
            Assert.That(session.Match.DebugSnapshot().Units.Where(unit => unit.Owner == 0).All(unit => unit.Cell == new GridCell(3, 4)), Is.True);
            Assert.That(session.Match.DebugSnapshot().Units.All(unit => unit.Placed), Is.True);
            Assert.That(session.BotPlanningCount, Is.EqualTo(1));
            Assert.That(session.BotPlan.Decisions.All(decision => decision.Accepted), Is.True);
            Assert.That(session.Match.View(1, 0).Ready, Is.True);
            Assert.That(session.IsBotMatch, Is.True);
        }

        [UnityTest]
        public IEnumerator BotPlanIgnoresHumanEditsDebugVisionAndRepeatedRefreshes()
        {
            session.Initialize(configuration, new LocalMatchSetup { Mode = LocalBattleMode.HumanVsBot });
            session.Events.AutoDeploy();
            yield return Planning();
            session.Events.Pause();
            BattleBotPlan plan = session.BotPlan;
            string before = JsonUtility.ToJson(plan);
            GridCell source = session.View.FindUnit(1).Cell;
            session.Events.Select(1);
            session.Events.SetAction(BattleAction.Move);
            session.Events.Tile(new GridCell(source.X, source.Y + 1));
            session.Events.Switch();
            session.Events.Reveal();
            session.Events.Refresh();
            yield return null;
            yield return null;
            Assert.That(session.Player, Is.Zero);
            Assert.That(session.BotPlanningCount, Is.EqualTo(1));
            Assert.That(JsonUtility.ToJson(session.BotPlan), Is.EqualTo(before));
            Assert.That(session.View.Orders.All(order => order.UnitId <= 5), Is.True);
            Assert.That(session.View.ReservedAP, Is.EqualTo(2));
            session.Events.Ready();
            Assert.That(session.Running, Is.True);
            session.Events.Resolve();
            yield return Planning();
        }

        [UnityTest]
        public IEnumerator ExportedBotObservationAndSeedReproduceEveryDecision()
        {
            session.Initialize(configuration, new LocalMatchSetup { Mode = LocalBattleMode.HumanVsBot });
            session.Events.AutoDeploy();
            yield return Planning();
            BattleBotPlan saved = JsonUtility.FromJson<BattleBotPlan>(JsonUtility.ToJson(session.BotPlan));
            BattleBotPlan replay = new BattleBotPlanner().Plan(saved.Observation, saved.Seed);
            Assert.That(saved.RulesSignature, Is.EqualTo(replay.RulesSignature));
            Assert.That(saved.Version, Is.EqualTo(replay.Version));
            Assert.That(saved.Decisions.Count, Is.EqualTo(replay.Decisions.Count));

            for (int i = 0; i < saved.Decisions.Count; i++)
            {
                Assert.That(JsonUtility.ToJson(saved.Decisions[i].Order), Is.EqualTo(JsonUtility.ToJson(replay.Decisions[i].Order)));
                Assert.That(JsonUtility.ToJson(saved.Decisions[i].Score), Is.EqualTo(JsonUtility.ToJson(replay.Decisions[i].Score)));
                Assert.That(saved.Decisions[i].Result, Is.Not.Empty);
            }
        }

        [UnityTest]
        public IEnumerator RestartClearsBotRuntimeStateAndReinitializationUsesNewMode()
        {
            session.Initialize(configuration, new LocalMatchSetup { Mode = LocalBattleMode.HumanVsBot });
            session.Events.AutoDeploy();
            yield return Planning();
            session.Events.Restart();
            Assert.That(session.IsBotMatch, Is.True);
            Assert.That(session.Match.Phase, Is.EqualTo(BattlePhase.BasePlacement));
            Assert.That(session.BotPlan, Is.Null);
            Assert.That(session.BotPlanningCount, Is.Zero);
            session.Initialize(configuration, new LocalMatchSetup { Mode = LocalBattleMode.TwoPlayers });
            session.Events.AutoDeploy();
            yield return Planning();
            session.Events.Switch();
            Assert.That(session.Player, Is.EqualTo(1));
            Assert.That(session.BotPlan, Is.Null);
        }

        [UnityTest]
        public IEnumerator SoloMatchEndsWithoutManuallyControllingTheOpponent()
        {
            session.Initialize(configuration, new LocalMatchSetup { Mode = LocalBattleMode.HumanVsBot });
            session.Events.AutoDeploy();
            yield return Planning();
            float timeout = Time.realtimeSinceStartup + 45;

            for (int turn = 0; turn < 120 && session.Match.Phase != BattlePhase.Finished; turn++)
            {
                Assert.That(Time.realtimeSinceStartup, Is.LessThan(timeout));
                Assert.That(session.BotPlan.Decisions.All(decision => decision.Accepted), Is.True);
                session.Events.Ready();

                while (session.Running && Time.realtimeSinceStartup < timeout)
                {
                    session.Events.Resolve();
                    yield return null;
                }

                yield return Planning();
            }

            Assert.That(session.Match.Phase, Is.EqualTo(BattlePhase.Finished));
            Assert.That(session.View.Winner, Is.EqualTo(BattleWinner.PlayerTwo));
            Assert.That(GameObject.Find("Match result"), Is.Not.Null);
            session.Events.Restart();
            Assert.That(session.Match.Phase, Is.EqualTo(BattlePhase.BasePlacement));
            Assert.That(session.BotPlan, Is.Null);
        }
    }
}
