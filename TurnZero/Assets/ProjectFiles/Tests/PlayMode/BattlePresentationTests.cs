using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.Tilemaps;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace TurnZero.Tests
{
    public sealed class BattlePresentationTests
    {
        private LocalTestLocale localeScope;
        private float timeScale;
        private BattleSession session;
        private BattleConfiguration configuration;
        private CharacterDefinition fragile;
        private FieldDefinition terrainFixture;
        private GameObject terrainGrid;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            localeScope = new LocalTestLocale();
            timeScale = Time.timeScale;
            yield return localeScope.Initialize("en");
            yield return SceneManager.LoadSceneAsync(GameDefinitions.LocalBattleScenePath);
            session = Object.FindAnyObjectByType<BattleSession>();
            configuration = Object.Instantiate(session.Configuration);
            configuration.TurnStartSeconds = 0;
            configuration.PlanningSeconds = 60;
            configuration.PhaseIntroSeconds = 0;
            configuration.ActionLeadSeconds = 0;
            configuration.ResultHoldSeconds = 0;
            configuration.ActionSeconds = 0.01f;
            configuration.MoveSeconds = 0.03f;
            session.Initialize(configuration, new LocalMatchSetup
            {
                MapIndex = Array.FindIndex(configuration.Fields, field => field.DisplayName == "Courtyard")
            });
            session.Events.AutoDeploy();
            yield return Planning();
            session.Events.Pause();
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            localeScope.Dispose();
            Time.timeScale = timeScale;
            Object.Destroy(session.gameObject);
            Object.Destroy(configuration);
            Object.Destroy(fragile);
            Object.Destroy(terrainFixture);
            Object.Destroy(terrainGrid);
            yield return null;
        }

        [UnityTest]
        public IEnumerator StatusBarsMatchAtEveryZoomAndAvoidCollisionsInCrowdedCells()
        {
            LocalActorsView actors = session.GetComponentInChildren<LocalActorsView>();
            BattleView view = session.View;
            GridCell cell = new GridCell(4, 5);
            view.Turn = 8;
            view.Units.RemoveAll(unit => unit.Owner != view.Player);
            foreach (BattleUnit unit in view.Units)
            {
                unit.Cell = cell;
            }

            view.LastSeen = Enumerable.Range(6, 5).Select(id => new UnitObservation
            {
                Unit = new BattleUnit { Id = id, Owner = 1, Slot = id - 6, Placed = true, Health = 1, Cell = cell },
                Turn = view.Turn - (id - 5)
            }).ToList();
            actors.Render(view);
            Camera camera = Camera.main;
            float previousSize = camera.orthographicSize;
            Vector3 previousPosition = camera.transform.position;
            Quaternion previousRotation = camera.transform.rotation;
            Vector3 target = session.GetComponentInChildren<LocalFieldMap>().Position(cell);
            camera.transform.position = target + new Vector3(0, 26, -27);
            camera.transform.LookAt(target);
            try
            {
                foreach (float zoom in new[] { 12.5f, 24, 30 })
                {
                    camera.orthographicSize = zoom;
                    LocalActorHealthView[] bars = actors.GetComponentsInChildren<LocalActorHealthView>();
                    Assert.That(bars.Length, Is.EqualTo(10));
                    foreach (LocalActorHealthView bar in bars)
                    {
                        bar.SendMessage("LateUpdate");
                    }

                    actors.GetComponent<LocalActorStatusLayout>().SendMessage("LateUpdate");
                    Rect[] bounds = bars.Select(bar =>
                    {
                        Vector3[] corners = new Vector3[4];
                        Vector2 minimum = new Vector2(float.PositiveInfinity, float.PositiveInfinity);
                        Vector2 maximum = new Vector2(float.NegativeInfinity, float.NegativeInfinity);
                        foreach (RectTransform rect in new[] { (RectTransform)bar.transform,
                            (RectTransform)bar.transform.Find("Slot frame"), (RectTransform)bar.transform.Find("Memory state") })
                        {
                            if (!rect.gameObject.activeInHierarchy)
                            {
                                continue;
                            }

                            rect.GetWorldCorners(corners);
                            foreach (Vector3 corner in corners)
                            {
                                Vector3 point = camera.WorldToScreenPoint(corner);
                                minimum = Vector2.Min(minimum, point);
                                maximum = Vector2.Max(maximum, point);
                            }
                        }

                        return Rect.MinMaxRect(minimum.x, minimum.y, maximum.x, maximum.y);
                    }).ToArray();
                    foreach (Rect rect in bounds)
                    {
                        Assert.That(rect.width, Is.EqualTo(104).Within(0.5f));
                        Assert.That(rect.height, Is.EqualTo(104f * 44 / 264).Within(0.5f));
                    }

                    for (int first = 0; first < bounds.Length; first++)
                    {
                        for (int second = first + 1; second < bounds.Length; second++)
                        {
                            Assert.That(bounds[first].Overlaps(bounds[second]), Is.False,
                                "Labels overlap at zoom " + zoom);
                        }
                    }
                }
            }
            finally
            {
                camera.orthographicSize = previousSize;
                camera.transform.SetPositionAndRotation(previousPosition, previousRotation);
            }

            yield return null;
        }

        [UnityTest]
        public IEnumerator RememberedEnemyStatusShowsOnlyItsSnapshotAgeAndNeverLiveHealth()
        {
            LocalActorsView actors = session.GetComponentInChildren<LocalActorsView>();
            BattleView view = session.View;
            view.Turn = 8;
            view.Units.RemoveAll(unit => unit.Id == 6);
            BattleUnit observed = new BattleUnit
            {
                Id = 6,
                Owner = 1,
                Slot = 0,
                Placed = true,
                Health = 4,
                Cell = new GridCell(4, 5)
            };
            view.LastSeen = new List<UnitObservation> { new UnitObservation { Unit = observed, Turn = 5 } };
            actors.Render(view);
            LocalActorView ghost = actors.GetComponentsInChildren<LocalActorView>().Single(actor => actor.name == "Last seen 6");
            Transform bar = ghost.transform.Find("World HP");
            TMPro.TMP_Text age = bar.Find("Memory state/Memory face/Memory age").GetComponent<TMPro.TMP_Text>();
            Assert.That(age.text, Is.EqualTo("3T AGO"));
            Assert.That(bar.Find("Slot frame/Slot face/Slot number").GetComponent<TMPro.TMP_Text>().text, Is.EqualTo("1"));
            Assert.That(ghost.transform.Find("Unit label").gameObject.activeSelf, Is.False);
            Assert.That(bar.Find("Memory state").gameObject.activeSelf, Is.True);
            Assert.That(bar.Find("HP fill").GetComponent<Image>().enabled, Is.False);
            Assert.That(bar.Find("Phase damage fill").GetComponent<Image>().enabled, Is.False);
            Assert.That(bar.GetComponentsInChildren<Graphic>(true).All(graphic => !graphic.raycastTarget), Is.True);
            MaterialPropertyBlock properties = new MaterialPropertyBlock();
            Renderer body = ghost.transform.Find("Model").GetComponentsInChildren<Renderer>().First();
            body.GetPropertyBlock(properties);
            Assert.That(properties.GetFloat("_MemorySilhouette"), Is.EqualTo(1));
            Assert.That(properties.GetFloat("_Cloak"), Is.Zero);
            Assert.That(body.shadowCastingMode, Is.EqualTo(UnityEngine.Rendering.ShadowCastingMode.Off));
            observed.Health = 1;
            actors.Render(view);
            Assert.That(age.text, Is.EqualTo("3T AGO"));
            Assert.That(bar.Find("HP fill").GetComponent<Image>().enabled, Is.False);
            view.Turn++;
            actors.Render(view);
            Assert.That(age.text, Is.EqualTo("4T AGO"));
            LocalActorView home = actors.FindActor(GameDefinitions.FirstBaseId);
            home.Render(true, home.Cell, home.transform.position, "BASE", LocalUiPalette.Muted, false, true);
            Renderer baseBody = home.transform.Find("Model").GetComponentsInChildren<Renderer>().First();
            baseBody.GetPropertyBlock(properties);
            Assert.That(properties.GetFloat("_MemorySilhouette"), Is.Zero);
            yield return null;
        }

        [UnityTest]
        public IEnumerator RememberedEnemyBarsStackUsingOnlyKnownCellsAndClearWhenReobserved()
        {
            LocalActorsView actors = session.GetComponentInChildren<LocalActorsView>();
            BattleView view = session.View;
            view.Units.RemoveAll(unit => unit.Id == 6 || unit.Id == 7);
            BattleUnit first = new BattleUnit { Id = 6, Owner = 1, Slot = 0, Placed = true, Health = 4, Cell = new GridCell(4, 5) };
            BattleUnit second = new BattleUnit { Id = 7, Owner = 1, Slot = 1, Placed = true, Health = 3, Cell = first.Cell };
            view.LastSeen = new List<UnitObservation>
            {
                new UnitObservation { Unit = first, Turn = view.Turn },
                new UnitObservation { Unit = second, Turn = view.Turn }
            };
            actors.Render(view);
            LocalActorView[] ghosts = actors.GetComponentsInChildren<LocalActorView>()
                .Where(actor => actor.name == "Last seen 6" || actor.name == "Last seen 7").OrderBy(actor => actor.EntityId).ToArray();
            foreach (LocalActorView ghost in ghosts)
            {
                ghost.GetComponentInChildren<LocalActorHealthView>().SendMessage("LateUpdate");
            }

            Vector3 firstScreen = Camera.main.WorldToScreenPoint(ghosts[0].transform.Find("World HP").position);
            Vector3 secondScreen = Camera.main.WorldToScreenPoint(ghosts[1].transform.Find("World HP").position);
            Assert.That(secondScreen.y - firstScreen.y, Is.GreaterThan(7));
            view.LastSeen.RemoveAt(0);
            view.Units.Add(first.Copy());
            actors.Render(view);
            Assert.That(ghosts[0].gameObject.activeSelf, Is.False);
            LocalActorView live = actors.FindActor(6);
            Assert.That(live.gameObject.activeSelf, Is.True);
            Assert.That(live.transform.Find("World HP/Memory state").gameObject.activeSelf, Is.False);
            Assert.That(live.transform.Find("World HP/HP fill").GetComponent<Image>().enabled, Is.True);
            view.LastSeen.Clear();
            actors.Render(view);
            Assert.That(ghosts[1].gameObject.activeSelf, Is.False);
            yield return null;
        }

        [UnityTest]
        public IEnumerator BaseLabelStaysBelowTheModelOnScreenAndAboveTheFloorInWorldSpace()
        {
            LocalActorView home = session.GetComponentInChildren<LocalActorsView>().FindActor(GameDefinitions.FirstBaseId);
            TMPro.TMP_Text label = home.GetComponentsInChildren<TMPro.TMP_Text>(true)
                .Single(text => text.name == "Unit label");
            yield return null;
            Camera camera = Camera.main;
            float feet = camera.WorldToScreenPoint(home.transform.position).y;
            float caption = camera.WorldToScreenPoint(label.transform.position).y;
            Assert.That(feet - caption, Is.EqualTo(27).Within(0.5f));
            Assert.That(label.transform.position.y, Is.GreaterThan(home.transform.position.y),
                "Moving the label down on screen must not bury it under the opaque field floor.");
            Assert.That(label.transform.Find("Base label backing").GetComponent<Collider>(), Is.Null);
        }

        [UnityTest]
        public IEnumerator InitialPlacementDoesNotDrawTheHoverTargetReticle()
        {
            session.Events.Restart();
            LocalFieldMap map = session.GetComponentInChildren<LocalFieldMap>();
            GridCell home = new GridCell(session.Rules.Width / 2, session.Rules.HomeHeight / 2);
            session.Events.Hover(home);
            Renderer marker = map.Tiles.Single(tile => tile.Cell == home).transform.Find("Range outline").GetComponent<Renderer>();
            MaterialPropertyBlock properties = new MaterialPropertyBlock();
            marker.GetPropertyBlock(properties);
            Assert.That(session.View.Phase, Is.EqualTo(BattlePhase.BasePlacement));
            Assert.That(marker.gameObject.activeSelf, Is.True);
            Assert.That(properties.GetFloat("_Pattern"), Is.EqualTo((float)FieldIndicatorKind.Placement));
            Assert.That(properties.GetFloat("_Targeted"), Is.Zero);

            session.Events.Tile(home);
            GridCell unitCell = new GridCell(home.X, home.Y + 1);
            session.Events.Hover(unitCell);
            marker = map.Tiles.Single(tile => tile.Cell == unitCell).transform.Find("Range outline").GetComponent<Renderer>();
            marker.GetPropertyBlock(properties);
            Assert.That(session.View.Phase, Is.EqualTo(BattlePhase.UnitPlacement));
            Assert.That(properties.GetFloat("_Pattern"), Is.EqualTo((float)FieldIndicatorKind.Placement));
            Assert.That(properties.GetFloat("_Targeted"), Is.Zero);
            yield return null;
        }

        [UnityTest]
        public IEnumerator PreviousRoutesJoinCornersAndOnlyShowTheSelectedActorAfterPlayback()
        {
            LocalFieldMap map = session.GetComponentInChildren<LocalFieldMap>();
            LocalBattleWorld world = session.GetComponentInChildren<LocalBattleWorld>();
            GridCell firstStart = session.View.FindUnit(1).Cell;
            GridCell firstTarget = default;
            GridCell secondStart = session.View.FindUnit(2).Cell;
            foreach (int id in new[] { 1, 2 })
            {
                session.Events.Select(id);
                GridCell source = session.Selected.Cell;
                GridCell target = session.Match.Reachable(id, false).First(cell =>
                    cell.X != source.X && cell.Y != source.Y && session.Match.Path(id, cell).Count == 2);
                if (id == 1)
                {
                    firstTarget = target;
                }

                session.Events.SetAction(BattleAction.Move);
                session.Events.Tile(target);
                Assert.That(session.View.FindOrder(id), Is.Not.Null, session.Message);
            }

            LineRenderer planned = session.GetComponentInChildren<LocalPathView>(true).GetComponent<LineRenderer>();
            bool historyDuringPlayback = false;
            bool planDuringPlayback = false;
            Action observe = () =>
            {
                if (session.Running)
                {
                    historyDuringPlayback |= world.GetComponentsInChildren<LineRenderer>(true)
                        .Any(line => line.name == "Actual movement" && line.gameObject.activeInHierarchy);
                    planDuringPlayback |= planned.gameObject.activeInHierarchy;
                }
            };
            session.Events.Changed += observe;
            try
            {
                session.Events.Resolve();
                yield return Planning();
            }
            finally
            {
                session.Events.Changed -= observe;
            }

            Assert.That(historyDuringPlayback, Is.False);
            Assert.That(planDuringPlayback, Is.False);
            session.Events.Select(1);
            LineRenderer[] actual = world.GetComponentsInChildren<LineRenderer>(true)
                .Where(line => line.name == "Actual movement" && line.gameObject.activeInHierarchy).ToArray();
            Assert.That(actual.Length, Is.EqualTo(2));
            LineRenderer route = actual.Single(line => !line.loop);
            Assert.That(route.positionCount, Is.EqualTo(3));
            Assert.That(route.numCornerVertices, Is.EqualTo(planned.numCornerVertices));
            Assert.That(route.textureScale.x, Is.EqualTo(2).Within(0.001f));
            Assert.That(route.GetPosition(0), Is.EqualTo(map.Position(firstStart) + Vector3.up * 0.12f));
            Assert.That(route.GetPosition(2), Is.EqualTo(map.Position(firstTarget) + Vector3.up * 0.12f));

            session.Events.Select(2);
            Assert.That(route.GetPosition(0), Is.EqualTo(map.Position(secondStart) + Vector3.up * 0.12f));
            session.Events.ClearSelection();
            Assert.That(actual.All(line => !line.gameObject.activeInHierarchy), Is.True);
            session.Events.Select(1);
            GridCell next = session.Match.Reachable(1, false).First(cell => cell != session.Selected.Cell);
            session.Events.SetAction(BattleAction.Move);
            session.Events.Hover(next);
            MaterialPropertyBlock historyStyle = new MaterialPropertyBlock();
            MaterialPropertyBlock plannedStyle = new MaterialPropertyBlock();
            route.GetPropertyBlock(historyStyle);
            planned.GetPropertyBlock(plannedStyle);
            Assert.That(route.gameObject.activeInHierarchy && planned.gameObject.activeInHierarchy, Is.True);
            Assert.That(historyStyle.GetColor("_BaseColor").a, Is.LessThan(plannedStyle.GetColor("_BaseColor").a));
            Assert.That(Vector4.Distance(historyStyle.GetColor("_BaseColor"), plannedStyle.GetColor("_BaseColor")), Is.GreaterThan(0.2f));
            session.Events.Tile(next);
            planned.GetPropertyBlock(plannedStyle);
            Assert.That(route.gameObject.activeInHierarchy && planned.gameObject.activeInHierarchy, Is.True);
            Assert.That(Vector4.Distance(historyStyle.GetColor("_BaseColor"), plannedStyle.GetColor("_BaseColor")), Is.GreaterThan(0.2f));
        }

        [UnityTest]
        public IEnumerator RangeAndEffectPatternsKeepOverlappingSelectionAndReservationMarkers()
        {
            LocalFieldMap map = session.GetComponentInChildren<LocalFieldMap>();
            session.Events.Select(3);
            GridCell cell = session.Selected.Cell;
            session.Events.SetAction(BattleAction.Attack);
            session.Events.Tile(cell);
            session.Events.SetAction(BattleAction.Skill);
            session.Events.Hover(cell);

            Renderer centre = map.Tiles.Single(tile => tile.Cell == cell).transform.Find("Range outline").GetComponent<Renderer>();
            MaterialPropertyBlock properties = new MaterialPropertyBlock();
            centre.GetPropertyBlock(properties);
            Assert.That(centre.gameObject.activeSelf, Is.True);
            Assert.That(properties.GetFloat("_Pattern"), Is.EqualTo((float)FieldIndicatorKind.Effect));
            Assert.That(properties.GetFloat("_Selected"), Is.EqualTo(1));
            Assert.That(properties.GetFloat("_Reserved"), Is.EqualTo(1));
            Assert.That(properties.GetFloat("_Targeted"), Is.EqualTo(1));

            int outsideArea = session.Rules.Characters[session.Selected.Slot].Skill.Area + 1;
            LocalTileView distant = map.Tiles.First(tile => tile.Cell.Distance(cell) == outsideArea);
            Renderer range = distant.transform.Find("Range outline").GetComponent<Renderer>();
            range.GetPropertyBlock(properties);
            Assert.That(range.gameObject.activeSelf, Is.True);
            Assert.That(properties.GetFloat("_Pattern"), Is.EqualTo((float)FieldIndicatorKind.Range));
            Assert.That(properties.GetFloat("_Selected"), Is.Zero);
            Assert.That(properties.GetFloat("_Reserved"), Is.Zero);
            Assert.That(range.sharedMaterial, Is.SameAs(centre.sharedMaterial));
            Assert.That(range.sharedMaterial.shader.name, Is.EqualTo("TurnZero/Field Indicator"));
            session.Events.Switch();
            session.Events.Select(6);
            LocalActorView own = session.GetComponentInChildren<LocalActorsView>().FindActor(6);
            own.transform.Find("Selection").GetComponent<Renderer>().GetPropertyBlock(properties);
            Assert.That(own.gameObject.activeSelf, Is.True);
            Assert.That(Vector4.Distance(properties.GetColor("_BaseColor"), LocalUiPalette.Ally), Is.LessThan(0.001f));
            yield return null;
        }

        [UnityTest]
        public IEnumerator MovementTracksDistinguishDraftAndReservedRoutesAndDoNotConnectAttacks()
        {
            session.Events.Select(2);
            GridCell target = session.Match.Reachable(2, false).First(cell => session.Match.Path(2, cell).Count == 2);
            session.Events.SetAction(BattleAction.Move);
            session.Events.Hover(target);
            LocalPathView path = session.GetComponentInChildren<LocalPathView>(true);
            LineRenderer line = path.GetComponent<LineRenderer>();
            MaterialPropertyBlock properties = new MaterialPropertyBlock();
            line.GetPropertyBlock(properties);
            Assert.That(line.gameObject.activeSelf, Is.True);
            Assert.That(line.widthMultiplier, Is.GreaterThanOrEqualTo(0.8f));
            Assert.That(line.startWidth, Is.GreaterThanOrEqualTo(0.8f));
            Assert.That(line.endWidth, Is.GreaterThanOrEqualTo(0.8f));
            Assert.That(line.textureScale.x, Is.EqualTo(2).Within(0.001f));
            Assert.That(properties.GetFloat("_Pattern"), Is.EqualTo((float)FieldIndicatorKind.Track));
            Assert.That(Vector4.Distance(properties.GetColor("_BaseColor"), LocalFieldIndicatorStyle.Range), Is.LessThan(0.001f));

            session.Events.Tile(target);
            line.GetPropertyBlock(properties);
            Assert.That(line.gameObject.activeSelf, Is.True);
            Assert.That(Vector4.Distance(properties.GetColor("_BaseColor"), LocalFieldIndicatorStyle.Reserved), Is.LessThan(0.001f));
            session.Events.SetAction(BattleAction.Attack);
            session.Events.Tile(session.Selected.Cell);
            Assert.That(session.View.FindOrder(2).Action, Is.EqualTo(BattleAction.Attack));
            Assert.That(line.gameObject.activeSelf, Is.False);
            yield return null;
        }

        [UnityTest]
        public IEnumerator InsufficientApStopsAllTargetingRoutesAndRefundsTheSelectedReservation()
        {
            configuration.TurnIncome = 2;
            session.Initialize(configuration);
            session.Events.AutoDeploy();
            yield return Planning();
            session.Events.Select(1);
            GridCell source = session.Selected.Cell;
            GridCell target = new GridCell(source.X, source.Y + 1);
            session.Events.SetAction(BattleAction.Move);
            session.Events.Tile(target);
            Assert.That(session.View.ReservedAP, Is.EqualTo(2));
            session.Events.SetAction(BattleAction.Attack);
            Assert.That(session.Armed, Is.True, "The selected unit's existing reservation can fund its replacement.");
            session.Events.PreviewPath(new List<GridCell> { target });
            session.Events.Hover(target);
            session.Events.SetAction(BattleAction.Skill);
            Assert.That(session.Armed, Is.False);
            Assert.That(session.PathPreview, Is.Empty);
            Assert.That(session.HoverCell, Is.Null);
            Assert.That(session.View.FindOrder(1).Action, Is.EqualTo(BattleAction.Move));

            session.Events.Select(2);
            LocalActionButtonsView buttons = session.GetComponentInChildren<LocalActionButtonsView>(true);
            Button attack = buttons.GetComponentsInChildren<Button>(true).Single(button => button.name == "Action Attack");
            Assert.That(attack.interactable, Is.False);
            session.Events.SetAction(BattleAction.Attack);
            Assert.That(session.Armed, Is.False);
            Assert.That(session.Message, Does.Contain("AP"));
            source = session.Selected.Cell;
            target = new GridCell(source.X, source.Y + 1);
            session.Events.SetAction(BattleAction.Move);
            Assert.That(session.Armed, Is.False);
            session.Events.PreviewPath(new List<GridCell> { target });
            Assert.That(session.PathPreview, Is.Empty);
            session.Events.Path(new List<GridCell> { target });
            Assert.That(session.Armed, Is.False);
            Assert.That(session.View.FindOrder(2), Is.Null);

            session.Events.Craft(0, false);
            Assert.That(session.Selected.Equipment, Is.EqualTo(0), session.Message);
            session.Events.SetAction(BattleAction.Equipment);
            Assert.That(session.Armed, Is.False);
            Assert.That(session.PortalEntrance, Is.Null);
            Assert.That(session.View.ReservedAP, Is.EqualTo(2));
            session.Events.Select(1);
            session.Events.SetAction(BattleAction.Wait);
            session.Events.Select(2);
            Assert.That(attack.interactable, Is.True);
            session.Events.SetAction(BattleAction.Attack);
            Assert.That(session.Armed, Is.True);
            LogAssert.NoUnexpectedReceived();
        }

        [UnityTest]
        public IEnumerator InsufficientApDisablesReviveAndDoesNotEnterTargetSelection()
        {
            BattleUnit unit = session.View.FindUnit(1);
            unit.Health = 0;
            unit.DiedTurn = session.View.Turn - 1;
            session.Events.Select(1);
            Button revive = session.GetComponentInChildren<LocalActionButtonsView>(true).GetComponentInChildren<Button>();
            Assert.That(session.CanAffordAction(BattleAction.Revive), Is.False);
            Assert.That(revive.interactable, Is.False);
            Button wait = session.GetComponentInChildren<LocalActionButtonsView>(true).GetComponentsInChildren<Button>()
                .Single(button => button.name == "Action Wait");
            Assert.That(wait.interactable, Is.True);
            session.Events.SetAction(BattleAction.Revive);
            Assert.That(session.Armed, Is.False);
            Assert.That(session.Message, Does.Contain("AP"));
            Assert.That(session.View.FindOrder(1), Is.Null);
            yield return null;
            LogAssert.NoUnexpectedReceived();
        }

        [UnityTest]
        public IEnumerator SimultaneousActorsUsePulsingGoldHighlightsAndRestoreSelectionAfterPlayback()
        {
            configuration.MoveSeconds = 0.08f;
            configuration.ActionLeadSeconds = 0.03f;
            LocalActorsView actors = session.GetComponentInChildren<LocalActorsView>();
            LocalActorView first = actors.FindActor(1);
            LocalActorView second = actors.FindActor(2);
            Vector3 normalScale = first.transform.Find("Selection").localScale;
            foreach (int id in new[] { 1, 2 })
            {
                session.Events.Select(id);
                session.Events.SetAction(BattleAction.Move);
                GridCell cell = session.Selected.Cell;
                session.Events.Tile(new GridCell(cell.X, cell.Y + 1));
            }

            int moves = 0;
            MaterialPropertyBlock color = new MaterialPropertyBlock();
            session.Events.CueRequested += cue =>
            {
                if (cue.Kind != CueKind.Move)
                {
                    return;
                }

                Assert.That(session.IsActorActing(1), Is.True);
                Assert.That(session.IsActorActing(2), Is.True);
                Assert.That(session.IsActorActing(3), Is.False);
                foreach (LocalActorView actor in new[] { first, second })
                {
                    Renderer ring = actor.transform.Find("Selection").GetComponent<Renderer>();
                    Assert.That(ring.gameObject.activeSelf, Is.True);
                    Assert.That(ring.transform.localScale.x, Is.GreaterThan(normalScale.x));
                    Assert.That(ring.transform.localScale.x, Is.LessThan(normalScale.x * 1.2f));
                    ring.GetPropertyBlock(color);
                    Assert.That(color.GetFloat("_Pattern"), Is.EqualTo((float)FieldIndicatorKind.Selected));
                    Assert.That(color.GetColor("_BaseColor").r, Is.GreaterThan(0.9f));
                    Color highlight = color.GetColor("_BaseColor");
                    Assert.That(highlight.r, Is.GreaterThan(highlight.g));
                    Assert.That(highlight.g, Is.GreaterThan(highlight.b));
                }

                moves++;
            };

            session.Events.Resolve();
            yield return Planning();
            Assert.That(moves, Is.EqualTo(2));
            Assert.That(session.IsActorActing(1), Is.False);
            Assert.That(session.IsActorActing(2), Is.False);
            Assert.That(first.transform.Find("Selection").gameObject.activeSelf, Is.False);
            Assert.That(second.transform.Find("Selection").localScale, Is.EqualTo(normalScale));
            session.Events.Restart();
            Assert.That(session.IsActorActing(2), Is.False);
            LogAssert.NoUnexpectedReceived();
        }

        [UnityTest]
        public IEnumerator WorldDevicesSeparateKindsAndOnlyLightWhenOperationalAndObserved()
        {
            BattleView view = session.View;
            view.Items.Add(new GroundItem { Id = 700, Cell = new GridCell(5, 5) });
            view.Structures.Add(new BattleStructure { Id = 701, Owner = 0, Kind = StructureKind.PortalEntrance, Health = 5, ReadyTurn = view.Turn + 2, Cell = new GridCell(6, 5) });
            view.Structures.Add(new BattleStructure { Id = 702, Owner = 1, Kind = StructureKind.PortalExit, Health = 5, Completed = true, Cell = new GridCell(7, 5) });
            view.Structures.Add(new BattleStructure { Id = 703, Owner = 0, Kind = StructureKind.Beacon, Health = 3, Cell = new GridCell(8, 5) });
            view.Visible.Remove(new GridCell(7, 5));
            LocalWorldMarkersView markers = session.GetComponentInChildren<LocalWorldMarkersView>();
            markers.Render(view);
            LocalWorldMarkerView[] devices = markers.GetComponentsInChildren<LocalWorldMarkerView>(true);
            Transform entrance = devices.Single(marker => marker.name == "structure/701").transform;
            Transform exit = devices.Single(marker => marker.name == "structure/702").transform;
            Transform beacon = devices.Single(marker => marker.name == "structure/703").transform;
            Assert.That(entrance.GetComponent<LocalWorldMarkerView>(), Is.Not.Null);
            Assert.That(exit.GetComponent<LocalWorldMarkerView>(), Is.Not.Null);
            Assert.That(beacon.GetComponent<LocalWorldMarkerView>(), Is.Not.Null);
            Assert.That(entrance.Find("Ready effect").gameObject.activeSelf, Is.False);
            Assert.That(exit.Find("Ready effect").gameObject.activeSelf, Is.False);
            Assert.That(beacon.Find("Ready effect").gameObject.activeSelf, Is.True);
            Assert.That(entrance.Find("Ready effect").localRotation, Is.Not.EqualTo(exit.Find("Ready effect").localRotation));
            Assert.That(beacon.GetComponentsInChildren<Collider>(true), Is.Empty);
            view.Structures.Find(structure => structure.Id == 701).Completed = true;
            view.Visible.Add(new GridCell(7, 5));
            markers.Render(view);
            Assert.That(entrance.Find("Ready effect").gameObject.activeSelf, Is.True);
            Assert.That(exit.Find("Ready effect").gameObject.activeSelf, Is.True);
            view.Items.Clear();
            markers.Render(view);
            Assert.That(devices.Single(marker => marker.name == "item/700").gameObject.activeSelf, Is.False);
            yield return null;
        }

        [UnityTest]
        public IEnumerator AttackHighlightsAndReservationsFollowNeutralTerrain()
        {
            terrainFixture = Object.Instantiate(configuration.Fields.Single(field => field.DisplayName == "Courtyard"));
            terrainGrid = new GameObject("Terrain fixture grid", typeof(Grid));
            terrainGrid.GetComponent<Grid>().cellSize = new Vector3(3, 3, 1);
            terrainGrid.GetComponent<Grid>().cellSwizzle = GridLayout.CellSwizzle.XZY;
            Tilemap tiles = new GameObject("Terrain fixture", typeof(Tilemap)).GetComponent<Tilemap>();
            tiles.transform.SetParent(terrainGrid.transform, false);
            SetFixtureTerrain(tiles, new Vector3Int(13, 12, 0), TerrainKind.Wall);
            SetFixtureTerrain(tiles, new Vector3Int(6, 13, 0), TerrainKind.Wall);
            SetFixtureTerrain(tiles, new Vector3Int(12, 13, 0), TerrainKind.LowObstacle);
            FieldDefinition alternateField = configuration.Fields.Single(field => field.DisplayName == "Slate keep");
            FieldTerrainCell alternateWall = alternateField.TerrainMap.GetComponentsInChildren<FieldTerrainCell>()
                .First(tile => tile.Kind == TerrainKind.Wall);
            GameObject paintedWall = Object.Instantiate(alternateWall.gameObject, tiles.transform, false);
            paintedWall.transform.position = tiles.GetCellCenterWorld(Vector3Int.zero);
            terrainFixture.TerrainMap = tiles;
            configuration.Fields = new[] { terrainFixture };
            session.Initialize(configuration);
            session.Events.AutoDeploy();
            yield return Planning();
            session.Events.Pause();

            LocalFieldMap map = session.GetComponentInChildren<LocalFieldMap>();
            LocalTileView displayedWall = map.Tiles.Single(tile => tile.Cell == new GridCell(0, 0));
            Assert.That(displayedWall.GetComponent<FieldTerrainCell>().Kind, Is.EqualTo(TerrainKind.Wall));
            Assert.That(displayedWall.transform.Find("Deck panel").GetComponent<MeshFilter>().sharedMesh,
                Is.SameAs(alternateField.Appearance.Deck));
            CollectionAssert.AreEquivalent(
                paintedWall.transform.Find("Wall").GetComponentsInChildren<MeshFilter>().Select(filter => filter.sharedMesh),
                displayedWall.transform.Find("Wall").GetComponentsInChildren<MeshFilter>().Select(filter => filter.sharedMesh));
            GridCell beyondWall = new GridCell(5, 14);
            GridCell wall = new GridCell(6, 13);
            LocalTileView wallTile = map.Tiles.Single(tile => tile.Cell == wall);
            LocalTileView lowTile = map.Tiles.Single(tile => tile.Cell == new GridCell(12, 13));
            CollectionAssert.AreEquivalent(
                terrainFixture.Appearance.Wall.GetComponentsInChildren<MeshFilter>().Select(filter => filter.sharedMesh),
                wallTile.transform.Find("Wall").GetComponentsInChildren<MeshFilter>().Select(filter => filter.sharedMesh));
            CollectionAssert.AreEquivalent(
                terrainFixture.Appearance.LowObstacle.GetComponentsInChildren<MeshFilter>().Select(filter => filter.sharedMesh),
                lowTile.transform.Find("Low obstacle").GetComponentsInChildren<MeshFilter>().Select(filter => filter.sharedMesh));
            Assert.That(wallTile.transform.Find("Deck panel").GetComponent<MeshFilter>().sharedMesh, Is.SameAs(terrainFixture.Appearance.NeutralDeck));
            Assert.That(wallTile.transform.Find("Surface").GetComponent<Collider>().enabled, Is.True);

            session.Events.Select(5);
            session.Events.SetAction(BattleAction.Attack);
            session.Events.Hover(beyondWall);
            Assert.That(map.Tiles.Single(tile => tile.Cell == beyondWall).transform.Find("Range outline").gameObject.activeSelf, Is.True);
            session.Events.Tile(beyondWall);
            Assert.That(session.Armed, Is.False);
            Assert.That(session.View.FindOrder(5)?.Target, Is.EqualTo(beyondWall));

            GridCell center = new GridCell(12, 12);
            GridCell behindLow = new GridCell(12, 14);
            GridCell behindWall = new GridCell(14, 12);
            session.Events.Select(3);
            session.Events.SetAction(BattleAction.Skill);
            session.Events.Hover(center);
            MaterialPropertyBlock colors = new MaterialPropertyBlock();
            Renderer lowPreview = map.Tiles.Single(tile => tile.Cell == behindLow).transform.Find("Range outline").GetComponent<Renderer>();
            lowPreview.GetPropertyBlock(colors);
            Assert.That(Vector4.Distance(colors.GetColor("_BaseColor"), LocalFieldIndicatorStyle.Effect), Is.LessThan(0.001f));
            Assert.That(colors.GetFloat("_Pattern"), Is.EqualTo((float)FieldIndicatorKind.Effect));
            Renderer wallPreview = map.Tiles.Single(tile => tile.Cell == behindWall).transform.Find("Range outline").GetComponent<Renderer>();
            Assert.That(wallPreview.gameObject.activeSelf, Is.True);
            wallPreview.GetPropertyBlock(colors);
            Assert.That(Vector4.Distance(colors.GetColor("_BaseColor"), LocalFieldIndicatorStyle.Range), Is.LessThan(0.001f));
            Assert.That(colors.GetFloat("_Pattern"), Is.EqualTo((float)FieldIndicatorKind.Range));
            session.Events.Tile(center);
            Assert.That(session.View.FindOrder(3)?.Target, Is.EqualTo(center), session.Message);
            AssertTerrainSightContrast(wallTile, terrainFixture);
            List<BattleCue> played = new List<BattleCue>();
            session.Events.CueRequested += played.Add;
            try
            {
                session.Events.Resolve();
                yield return Planning();
            }
            finally
            {
                session.Events.CueRequested -= played.Add;
            }

            Assert.That(played.Any(cue => cue.ActorId == 5 && cue.Target == beyondWall && cue.VisibleCells.Contains(beyondWall)), Is.True);
            Assert.That(session.View.Explored, Has.Member(beyondWall));
        }

        private static void SetFixtureTerrain(Tilemap map, Vector3Int cell, TerrainKind kind)
        {
            GameObject tile = new GameObject(kind.ToString(), typeof(FieldTerrainCell));
            tile.transform.SetParent(map.transform, false);
            tile.transform.position = map.GetCellCenterWorld(cell);
            tile.GetComponent<FieldTerrainCell>().Kind = kind;
        }

        private static void AssertTerrainSightContrast(LocalTileView tile, FieldDefinition field)
        {
            Renderer deck = tile.transform.Find("Deck panel").GetComponent<Renderer>();
            Renderer wall = tile.transform.Find("Wall").GetComponentInChildren<Renderer>();
            MaterialPropertyBlock block = new MaterialPropertyBlock();
            float[] deckBrightness = new float[3];
            float[] wallBrightness = new float[3];
            Sight[] sights = { Sight.Unknown, Sight.Explored, Sight.Visible };

            for (int i = 0; i < sights.Length; i++)
            {
                tile.Render(field.Ground, sights[i], null, TerrainKind.Wall, field.Appearance.NeutralDeck, field.Appearance.Wall);
                deck.GetPropertyBlock(block);
                deckBrightness[i] = block.GetColor("_BaseColor").grayscale;
                wall.GetPropertyBlock(block);
                wallBrightness[i] = block.GetColor("_BaseColor").grayscale;
            }

            Assert.That(deckBrightness[2], Is.GreaterThan(deckBrightness[1] * 2.5f));
            Assert.That(deckBrightness[1], Is.GreaterThan(deckBrightness[0] * 2.5f));
            Assert.That(wallBrightness[2], Is.GreaterThan(wallBrightness[1] * 2f));
            Assert.That(wallBrightness[1], Is.GreaterThan(wallBrightness[0] * 1.6f));
        }

        [UnityTest]
        public IEnumerator ValidTargetsFinishTargetingWhileRejectedAndIntermediatePortalTargetsStayArmed()
        {
            session.Events.Select(1);
            GridCell source = session.Selected.Cell;
            session.Events.SetAction(BattleAction.Move);
            session.Events.Tile(session.View.OwnBase.Cell);
            Assert.That(session.Armed, Is.True);
            session.Events.PreviewPath(new List<GridCell> { new GridCell(source.X, source.Y + 1) });
            session.Events.Tile(new GridCell(source.X, source.Y + 1));
            Assert.That(session.Armed, Is.False);
            Assert.That(session.PathPreview, Is.Empty);
            Assert.That(session.HoverCell, Is.Null);
            int reserved = session.View.ReservedAP;
            GridCell second = session.View.FindUnit(2).Cell;
            session.Events.Tile(second);
            Assert.That(session.SelectedId, Is.EqualTo(2));
            Assert.That(session.View.ReservedAP, Is.EqualTo(reserved));
            session.Events.SetAction(BattleAction.Attack);
            session.Events.Tile(second);
            Assert.That(session.Armed, Is.False);
            session.Events.Select(3);
            session.Events.SetAction(BattleAction.Skill);
            session.Events.Tile(session.Selected.Cell);
            Assert.That(session.Armed, Is.False, session.Message);

            for (int id = 1; id <= 3; id++)
            {
                session.Events.Select(id);
                session.Events.SetAction(BattleAction.Wait);
            }

            session.Events.Select(4);
            session.Events.Craft(0, false);
            GridCell entrance = session.Selected.Cell;
            session.Events.SetAction(BattleAction.Equipment);
            session.Events.Tile(entrance);
            Assert.That(session.Armed, Is.True);
            Assert.That(session.PortalEntrance, Is.EqualTo(entrance));
            session.Events.Tile(new GridCell(0, session.Rules.Height - 1));
            Assert.That(session.Armed, Is.True);
            Assert.That(session.PortalEntrance, Is.EqualTo(entrance));
            session.Events.Tile(new GridCell(entrance.X, entrance.Y + 1));
            Assert.That(session.Armed, Is.False, session.Message);
            Assert.That(session.PortalEntrance, Is.Null);
            session.Events.Select(1);
            session.Events.Path(new List<GridCell> { new GridCell(source.X, source.Y + 1) });
            Assert.That(session.Armed, Is.False, session.Message);
            Assert.That(session.View.FindOrder(1).Action, Is.EqualTo(BattleAction.Move));
            session.Events.Select(2);
            source = session.Selected.Cell;
            session.Events.SetAction(BattleAction.Skill);
            session.Events.Path(new List<GridCell> { new GridCell(source.X, source.Y + 1) });
            Assert.That(session.View.FindOrder(2).Action, Is.EqualTo(BattleAction.Skill));
            Assert.That(session.Armed, Is.False);
            session.Events.Path(new List<GridCell> { new GridCell(source.X + 1, source.Y) });
            Assert.That(session.View.FindOrder(2).Action, Is.EqualTo(BattleAction.Move));
            Assert.That(session.Armed, Is.False);
            yield return null;
        }

        [UnityTest]
        public IEnumerator MovementCommitsEachStepWithoutAGapAndKeepsSameStepCuesTogether()
        {
            List<float> first = new List<float>();
            List<int> frames = new List<int>();
            GridCell previous = default;
            LocalActorsView actors = session.GetComponentInChildren<LocalActorsView>();
            session.Events.CueRequested += cue =>
            {
                if (cue.Kind != CueKind.Move)
                {
                    return;
                }

                if (cue.ActorId == 1)
                {
                    if (first.Count > 0)
                    {
                        Assert.That(actors.FindActor(1).Cell, Is.EqualTo(previous));
                    }

                    previous = cue.Target;
                    first.Add(Time.unscaledTime);
                }

                frames.Add(Time.frameCount);
            };

            foreach (int id in new[] { 1, 2 })
            {
                session.Events.Select(id);
                GridCell source = session.Selected.Cell;
                session.Events.Path(new List<GridCell>
                {
                    new GridCell(source.X, source.Y + 1),
                    new GridCell(source.X, source.Y + 2)
                });
            }

            session.Events.Resolve();
            yield return Planning();
            Assert.That(first.Count, Is.EqualTo(2));
            Assert.That(first[1] - first[0], Is.InRange(configuration.MoveSeconds, configuration.MoveSeconds + 0.09f));
            Assert.That(frames[0], Is.EqualTo(frames[1]));
            Assert.That(frames[2], Is.EqualTo(frames[3]));

            for (int phase = 0; phase <= 4; phase++)
            {
                Assert.That(BattlePlayback.PhaseTitle(phase), Is.EqualTo($"PHASE {phase}"));
            }
        }

        [UnityTest]
        public IEnumerator WalkingCycleAndBodyTurnContinueAcrossALogicalCorner()
        {
            configuration.MoveSeconds = 0.8f;
            configuration.ResultHoldSeconds = 0.25f;
            session.Events.Select(1);
            GridCell source = session.Selected.Cell;
            GridCell[] directions = { new GridCell(1, 0), new GridCell(0, 1), new GridCell(-1, 0), new GridCell(0, -1) };
            List<GridCell> path = null;
            foreach (GridCell first in directions)
            {
                foreach (GridCell second in directions)
                {
                    if (first.X * second.X + first.Y * second.Y != 0)
                    {
                        continue;
                    }

                    GridCell corner = new GridCell(source.X + first.X, source.Y + first.Y);
                    GridCell target = new GridCell(corner.X + second.X, corner.Y + second.Y);
                    List<GridCell> candidate = new List<GridCell> { corner, target };
                    if (candidate.Any(cell => session.View.Units.Any(unit => unit.Cell == cell)))
                    {
                        continue;
                    }

                    BattleOrder order = new BattleOrder { UnitId = 1, Action = BattleAction.Move, Target = target, Path = candidate };
                    if (BattleCommands.Validate(session.Match.DebugSnapshot(), session.Rules, 0, order) == null)
                    {
                        path = candidate;
                        break;
                    }
                }

                if (path != null)
                {
                    break;
                }
            }

            Assert.That(path, Is.Not.Null);
            LocalActorView actor = session.GetComponentInChildren<LocalActorsView>().FindActor(1);
            LocalActorAnimation animation = actor.GetComponentInChildren<LocalActorAnimation>();
            Animator body = animation.GetComponentsInChildren<Animator>().Single(item => item.HasState(0, Animator.StringToHash(GameDefinitions.ActorMoveState)));
            LocalFieldMap map = session.GetComponentInChildren<LocalFieldMap>();
            Vector3 initialDirection = map.Position(path[0]) - map.Position(source);
            Vector3 finalDirection = map.Position(path[1]) - map.Position(path[0]);
            Quaternion initialFacing = Quaternion.LookRotation(initialDirection);
            animation.transform.rotation = initialFacing;
            int steps = 0;
            float began = 0;
            bool anticipated = false;
            bool committedWhileWalking = false;
            session.Events.CueRequested += cue =>
            {
                if (cue.Kind != CueKind.Move || cue.ActorId != 1)
                {
                    return;
                }

                steps++;
                if (steps == 1)
                {
                    began = Time.unscaledTime;
                }
                else
                {
                    Assert.That(animation.IsMoving, Is.True);
                    Assert.That(body.GetCurrentAnimatorStateInfo(0).IsName(GameDefinitions.ActorMoveState), Is.True);
                    Assert.That(body.GetCurrentAnimatorStateInfo(0).normalizedTime, Is.GreaterThan(0.5f));
                    Assert.That(session.View.FindUnit(1).Cell, Is.EqualTo(path[0]));
                    committedWhileWalking = true;
                }
            };
            session.Events.Path(path);
            Assert.That(session.View.FindOrder(1).Action, Is.EqualTo(BattleAction.Move));
            Time.timeScale = 0;
            session.Events.Resolve();
            float deadline = Time.unscaledTime + 10;
            while (session.Running && Time.unscaledTime < deadline)
            {
                if (steps == 1 && Time.unscaledTime - began < configuration.MoveSeconds)
                {
                    Assert.That(animation.IsMoving, Is.True);
                    anticipated |= Quaternion.Angle(initialFacing, animation.transform.rotation) > 0.5f;
                    Vector3 lateral = Vector3.Cross(initialDirection.normalized, Vector3.up);
                    Assert.That(Mathf.Abs(Vector3.Dot(actor.transform.position - map.Position(source), lateral)), Is.LessThan(0.01f));
                }

                yield return null;
            }

            Assert.That(steps, Is.EqualTo(2));
            Assert.That(committedWhileWalking && anticipated, Is.True);
            Assert.That(session.View.FindUnit(1).Cell, Is.EqualTo(path[1]));
            Assert.That(animation.IsMoving, Is.False);
            Assert.That(Quaternion.Angle(animation.transform.rotation, Quaternion.LookRotation(finalDirection)), Is.LessThan(5));
            session.Events.Restart();
            Assert.That(animation.IsMoving, Is.False);
        }

        [UnityTest]
        public IEnumerator EnemiesWalkAndFadeOnlyInsideTheObservedHalfOfABoundaryStep()
        {
            configuration.MoveSeconds = 0.8f;
            LocalActorsView actors = session.GetComponentInChildren<LocalActorsView>();
            LocalFieldMap map = session.GetComponentInChildren<LocalFieldMap>();
            LocalActorView actor = actors.FindActor(6);
            GridCell seen = new GridCell(0, session.Rules.Height - 2);
            GridCell hidden = new GridCell(1, seen.Y);
            Vector3 observed = map.Position(seen);
            Vector3 boundary = (observed + map.Position(hidden)) * 0.5f;

            foreach (bool entering in new[] { false, true })
            {
                MatchState before = session.Match.DebugSnapshot();
                before.Revealed[0].Clear();
                before.Revealed[0].Add(seen);
                before.Units.Find(unit => unit.Id == 6).Cell = entering ? hidden : seen;
                MatchState after = before.Copy();
                after.Units.Find(unit => unit.Id == 6).Cell = entering ? seen : hidden;
                ResolutionStep step = new ResolutionStep { Before = before, After = after, SimultaneousMovement = true };
                step.Cues.Add(new BattleCue
                {
                    Kind = CueKind.Move,
                    ActorId = 6,
                    Owner = 1,
                    Source = entering ? hidden : seen,
                    Target = entering ? seen : hidden
                });
                BattleCue published = step.VisibleCues(session.Rules, 0, false).Single();
                actors.Render(BattleVisibility.View(before, session.Rules, 0, 0));
                session.Events.Cue(published);
                bool animated = false;
                bool fading = false;
                bool translated = false;
                Vector3 initial = actor.transform.position;
                Renderer model = actor.transform.Find("Model").GetComponentInChildren<Renderer>();
                LocalActorAnimation animation = actor.transform.Find("Model").GetComponent<LocalActorAnimation>();
                MaterialPropertyBlock properties = new MaterialPropertyBlock();
                float until = Time.unscaledTime + configuration.MoveSeconds + 0.1f;
                while (Time.unscaledTime < until)
                {
                    if (actor.gameObject.activeSelf)
                    {
                        Assert.That(actor.transform.position.x, Is.InRange(Mathf.Min(observed.x, boundary.x) - 0.01f,
                            Mathf.Max(observed.x, boundary.x) + 0.01f));
                        animated |= animation.IsMoving;
                        translated |= Vector3.Distance(initial, actor.transform.position) > 0.05f;
                        model.GetPropertyBlock(properties);
                        float opacity = properties.GetFloat("_Visibility");
                        fading |= opacity > 0.01f && opacity < 0.99f;
                    }

                    yield return null;
                }

                Assert.That(animated && translated && fading, Is.True, entering ? "Entering" : "Leaving");
                Assert.That(actor.gameObject.activeSelf, Is.EqualTo(entering));
                Assert.That(published.Source, Is.EqualTo(seen));
                Assert.That(published.Target, Is.EqualTo(seen));
                actors.Render(BattleVisibility.View(after, session.Rules, 0, 0));
                if (entering)
                {
                    Assert.That(actor.transform.position, Is.EqualTo(observed));
                    Assert.That(actor.GetComponentInChildren<LocalActorHealthView>().gameObject.activeSelf, Is.True);
                    model.GetPropertyBlock(properties);
                    Assert.That(properties.GetFloat("_Visibility"), Is.EqualTo(1));
                }
            }
        }

        [UnityTest]
        public IEnumerator ReservedTargetsIdentifyTheirActorAndActionAndStackAtSharedTiles()
        {
            GridCell target = session.View.FindUnit(1).Cell;
            foreach (int id in new[] { 1, 2 })
            {
                session.Events.Select(id);
                session.Events.SetAction(BattleAction.Attack);
                session.Events.Tile(target);
                Assert.That(session.View.FindOrder(id), Is.Not.Null, session.Message);
            }
            session.Events.Select(1);
            yield return null;
            Canvas.ForceUpdateCanvases();
            LocalOrderMarkersView orders = session.GetComponentInChildren<LocalOrderMarkersView>();
            RectTransform first = (RectTransform)orders.transform.Find("Reserved targets/Order target 1");
            RectTransform second = (RectTransform)orders.transform.Find("Reserved targets/Order target 3");
            Assert.That(first.gameObject.activeSelf, Is.True);
            Assert.That(second.gameObject.activeSelf, Is.True);
            Assert.That(first.GetComponentInChildren<TMPro.TMP_Text>().text, Is.EqualTo("#1"));
            Assert.That(second.GetComponentInChildren<TMPro.TMP_Text>().text, Is.EqualTo("#2"));
            Assert.That(second.anchoredPosition.y - first.anchoredPosition.y, Is.GreaterThan(25));
            Assert.That(first.GetComponent<Image>().color, Is.EqualTo(LocalUiPalette.Reserved));
            Image expected = session.GetComponentInChildren<LocalActionButtonsView>()
                .GetComponentsInChildren<Image>(true).Single(image => image.name == "Action icon" && image.transform.parent.name == "Action Attack");
            Assert.That(first.transform.Find("Target action").GetComponent<Image>().sprite, Is.SameAs(expected.sprite));
            session.Events.SetAction(BattleAction.Wait);
            yield return null;
            Assert.That(first.gameObject.activeSelf, Is.False);
            Assert.That(second.gameObject.activeSelf, Is.True);
            session.Events.Switch();
            yield return null;
            Assert.That(orders.transform.Find("Reserved targets").GetComponentsInChildren<Image>().Length, Is.Zero);
            LogAssert.NoUnexpectedReceived();
        }

        [UnityTest]
        public IEnumerator WorldHealthFramesStayFixedWhileImagesShowExactHealthAndPhaseDamage()
        {
            LocalActorHealthView bar = session.GetComponentInChildren<LocalActorsView>().FindActor(1)
                .GetComponentInChildren<LocalActorHealthView>(true);
            RectTransform badge = bar.transform.Find("Slot frame").GetComponent<RectTransform>();
            Assert.That(badge.GetComponentInChildren<TMPro.TMP_Text>().text, Is.EqualTo("1"));
            Assert.That(bar.transform.parent.Find("Unit label").gameObject.activeSelf, Is.False);
            Vector3[] corners = new Vector3[4];
            badge.GetWorldCorners(corners);
            float right = corners.Max(point => bar.transform.InverseTransformPoint(point).x);
            Assert.That(right, Is.LessThan(((RectTransform)bar.transform).rect.xMin));
            LocalHealthBarTicks ticks = bar.GetComponentInChildren<LocalHealthBarTicks>(true);
            foreach (int maximum in new[] { 14, 1, 6 })
            {
                bar.Render(maximum / 2, maximum, Color.cyan);
                Canvas.ForceUpdateCanvases();
                Mesh mesh = ticks.canvasRenderer.GetMesh();
                Assert.That(mesh == null ? 0 : mesh.vertexCount, Is.EqualTo((maximum + 1) * 4));
                if (maximum > 5)
                {
                    Vector3[] vertices = mesh.vertices;
                    float minorWidth = vertices[6].x - vertices[4].x;
                    float majorWidth = vertices[22].x - vertices[20].x;
                    Assert.That(majorWidth, Is.EqualTo(minorWidth).Within(0.001f));
                    Assert.That(minorWidth, Is.EqualTo(4).Within(0.001f));
                    float spacing = vertices[8].x - vertices[4].x;
                    Assert.That(spacing, Is.EqualTo(ticks.rectTransform.rect.width / maximum).Within(0.001f));
                }
            }

            bar.Render(14, 14, Color.cyan);
            Canvas.ForceUpdateCanvases();
            Image fill = bar.transform.Find("HP fill").GetComponent<Image>();
            Image damage = bar.transform.Find("Phase damage fill").GetComponent<Image>();
            Rect frameBounds = ticks.rectTransform.rect;
            int frameUpdates = 0;
            UnityEngine.Events.UnityAction frameChanged = () => frameUpdates++;
            ticks.RegisterDirtyVerticesCallback(frameChanged);
            try
            {
                bar.Render(5, 14, Color.cyan, 9);
                Canvas.ForceUpdateCanvases();
                Assert.That(fill.rectTransform.anchorMax.x, Is.EqualTo(5f / 14).Within(0.001f));
                Assert.That(damage.rectTransform.anchorMin.x, Is.EqualTo(5f / 14).Within(0.001f));
                Assert.That(damage.rectTransform.anchorMax.x, Is.EqualTo(1));
                Assert.That(damage.rectTransform.rect.width / frameBounds.width, Is.EqualTo(9f / 14).Within(0.001f));
                Assert.That(damage.color, Is.EqualTo(LocalUiPalette.Reserved));
                Assert.That(damage.enabled, Is.True);
                Assert.That(ticks.rectTransform.rect, Is.EqualTo(frameBounds));
                Assert.That(ticks.canvasRenderer.GetMesh().vertexCount, Is.EqualTo(15 * 4));
                Assert.That(frameUpdates, Is.Zero, "HP/damage changes must not rebuild the fixed frame.");

                bar.Render(0, 14, Color.cyan, 14);
                Canvas.ForceUpdateCanvases();
                Assert.That(fill.enabled, Is.False);
                Assert.That(damage.enabled, Is.True);
                Assert.That(damage.rectTransform.rect.width, Is.EqualTo(frameBounds.width).Within(0.001f));

                bar.Render(5, 14, Color.cyan);
                Canvas.ForceUpdateCanvases();
                Assert.That(damage.enabled, Is.False);
                Assert.That(damage.rectTransform.rect.width, Is.Zero.Within(0.001f));
                Assert.That(fill.rectTransform.anchorMax.x, Is.EqualTo(5f / 14).Within(0.001f));
                Assert.That(frameUpdates, Is.Zero);

                bar.Render(5, 16, Color.cyan);
                Canvas.ForceUpdateCanvases();
                Assert.That(frameUpdates, Is.GreaterThan(0));
                Assert.That(ticks.canvasRenderer.GetMesh().vertexCount, Is.EqualTo(17 * 4));
            }
            finally
            {
                ticks.UnregisterDirtyVerticesCallback(frameChanged);
            }

            bar.Render(0, 0, Color.cyan);
            Assert.That(bar.gameObject.activeSelf, Is.False);
            Assert.That(ticks.raycastTarget, Is.False);
            yield return null;
            LogAssert.NoUnexpectedReceived();
        }

        [UnityTest]
        public IEnumerator WorldStatusesStayAboveHealthAndFollowActiveVisibleUnits()
        {
            LocalActorsView actors = session.GetComponentInChildren<LocalActorsView>();
            LocalActorView actor = actors.FindActor(1);
            TMPro.TMP_Text status = actor.transform.Find("Unit label").GetComponent<TMPro.TMP_Text>();
            BattleView view = session.View;
            BattleUnit unit = view.FindUnit(1);
            unit.Effects.Add(new StatusEffect
            {
                Kind = StatusEffectKind.Root,
                StartTurn = view.Turn + 1,
                ExpiresTurn = view.Turn + 2
            });
            unit.Effects.Add(new StatusEffect
            {
                Kind = StatusEffectKind.Stealth,
                StartTurn = view.Turn,
                ExpiresTurn = view.Turn + 1
            });
            actors.Render(view);
            Assert.That(status.gameObject.activeInHierarchy, Is.True);
            Assert.That(status.text, Is.EqualTo("STEALTH"));
            yield return null;
            Vector3[] barCorners = new Vector3[4];
            actor.transform.Find("World HP").GetComponent<RectTransform>().GetWorldCorners(barCorners);
            float barTop = barCorners.Max(point => Camera.main.WorldToScreenPoint(point).y);
            float statusBottom = Camera.main.WorldToScreenPoint(status.transform.TransformPoint(status.textBounds.min)).y;
            Assert.That(statusBottom, Is.GreaterThan(barTop));

            view.Turn++;
            actors.Render(view);
            Assert.That(status.text, Is.EqualTo("ROOT\nSTEALTH"));
            status.ForceMeshUpdate();
            statusBottom = Camera.main.WorldToScreenPoint(status.transform.TransformPoint(status.textBounds.min)).y;
            Assert.That(statusBottom, Is.GreaterThan(barTop));
            actor.TeleportTo(actor.transform.position, 0.01f);
            yield return new WaitForSecondsRealtime(0.04f);
            Assert.That(status.gameObject.activeInHierarchy, Is.True);
            view.Turn++;
            actors.Render(view);
            Assert.That(status.text, Is.EqualTo("ROOT"));
            view.Turn++;
            actors.Render(view);
            Assert.That(status.gameObject.activeSelf, Is.False);

            unit.Effects[0].ExpiresTurn = view.Turn;
            actors.Render(view);
            Assert.That(status.gameObject.activeSelf, Is.True);
            view.Units.Remove(unit);
            actors.Render(view);
            Assert.That(status.gameObject.activeInHierarchy, Is.False);
            LogAssert.NoUnexpectedReceived();
        }

        [UnityTest]
        public IEnumerator CyberpunkFieldChangesWorldModelsAndRestoresTheOriginalField()
        {
            int index = Array.FindIndex(configuration.Fields, field => field.DisplayName == "Cyberpunk Depot");
            Assert.That(index, Is.Zero);
            FieldAppearance appearance = configuration.Fields[index].Appearance;
            LocalActorsView actors = session.GetComponentInChildren<LocalActorsView>();
            float originalLabelHeight = actors.FindActor(GameDefinitions.FirstBaseId).transform.Find("Unit label").localPosition.y;
            session.Initialize(configuration, new LocalMatchSetup { MapIndex = index });
            session.Events.AutoDeploy();
            yield return Planning();
            session.Events.Pause();
            Mesh core = appearance.BaseModel.GetComponentInChildren<MeshFilter>().sharedMesh;
            Assert.That(actors.FindActor(GameDefinitions.FirstBaseId).transform.Find("Model")
                .GetComponentsInChildren<MeshFilter>().Any(filter => filter.sharedMesh == core), Is.True);
            Transform home = actors.FindActor(GameDefinitions.FirstBaseId).transform;
            yield return null;
            float labelMargin = Camera.main.WorldToScreenPoint(home.position).y -
                Camera.main.WorldToScreenPoint(home.Find("Unit label").position).y;
            Assert.That(labelMargin, Is.EqualTo(27).Within(0.5f));
            Assert.That(home.Find("Unit label").position.y, Is.GreaterThan(home.position.y));
            LocalFieldMap map = session.GetComponentInChildren<LocalFieldMap>();
            Assert.That(map.Tiles[0].transform.Find("Deck panel").GetComponent<Renderer>().sharedMaterial,
                Is.SameAs(appearance.DeckMaterial));
            BattleView view = session.View;
            GridCell cell = view.FindUnit(1).Cell;
            view.Items.Add(new GroundItem { Id = 9910, Cell = cell });
            view.Structures.Add(new BattleStructure
            {
                Id = 9911, Owner = 0, Cell = cell, Kind = StructureKind.Beacon,
                Health = 3, Completed = true
            });
            LocalWorldMarkersView markers = session.GetComponentInChildren<LocalWorldMarkersView>();
            markers.Render(view);
            Assert.That(markers.GetComponentsInChildren<LocalWorldMarkerView>().Single(marker => marker.name == "item/9910")
                .GetComponentsInChildren<MeshFilter>()
                .Any(filter => filter.sharedMesh == appearance.Item.GetComponentInChildren<MeshFilter>().sharedMesh), Is.True);
            Assert.That(markers.GetComponentsInChildren<LocalWorldMarkerView>().Single(marker => marker.name == "structure/9911")
                .GetComponentsInChildren<MeshFilter>()
                .Any(filter => filter.sharedMesh == appearance.Beacon.GetComponentInChildren<MeshFilter>().sharedMesh), Is.True);

            int originalIndex = Array.FindIndex(configuration.Fields, field => field.DisplayName == "Courtyard");
            terrainFixture = Object.Instantiate(configuration.Fields[originalIndex]);
            configuration.Fields[originalIndex] = terrainFixture;
            GameObject missing = new GameObject("Missing optional model fixture");
            terrainFixture.Appearance.BaseModel = missing;
            terrainFixture.Appearance.Item = missing;
            terrainFixture.Appearance.PortalEntrance = missing;
            terrainFixture.Appearance.PortalExit = missing;
            terrainFixture.Appearance.Beacon = missing;
            Object.Destroy(missing);
            yield return null;
            session.Initialize(configuration, new LocalMatchSetup { MapIndex = originalIndex });
            session.Events.AutoDeploy();
            yield return Planning();
            session.Events.Pause();
            Assert.That(actors.FindActor(GameDefinitions.FirstBaseId).transform.Find("Model")
                .GetComponentsInChildren<MeshFilter>().Any(filter => filter.sharedMesh == core), Is.False);
            yield return null;
            Assert.That(map.Tiles[0].transform.Find("Deck panel").GetComponent<Renderer>().sharedMaterial.shader.name,
                Is.EqualTo("TurnZero/Battlefield Floor"));
            Assert.That(home.Find("Unit label").localPosition.y, Is.EqualTo(originalLabelHeight).Within(0.001f));
            view = session.View;
            view.Structures.Add(new BattleStructure
            {
                Id = 9912, Owner = 0, Cell = view.FindUnit(1).Cell,
                Kind = StructureKind.PortalEntrance, Health = 5, Completed = true
            });
            markers.Render(view);
            Assert.That(markers.GetComponentsInChildren<LocalWorldMarkerView>().Any(marker => marker.name == "structure/9912"), Is.True);
            LogAssert.NoUnexpectedReceived();
        }

        [UnityTest]
        public IEnumerator WorldHealthTracksHealthPerspectiveVisibilityAndFullSizeStacks()
        {
            session.Events.Reveal();
            LocalActorsView actors = session.GetComponentInChildren<LocalActorsView>();
            LocalActorView first = actors.FindActor(1);
            LocalActorView opponent = actors.FindActor(6);
            Image ownFill = first.transform.Find("World HP/HP fill").GetComponent<Image>();
            Image enemyFill = opponent.transform.Find("World HP/HP fill").GetComponent<Image>();
            Assert.That(ownFill.color.g, Is.GreaterThan(ownFill.color.r));
            Assert.That(enemyFill.color.r, Is.GreaterThan(enemyFill.color.g));
            Vector3 scale = first.transform.Find("Model").localScale;
            BattleView view = session.View;
            view.FindUnit(1).Health = 7;
            GridCell shared = view.FindUnit(1).Cell;
            view.FindUnit(2).Cell = shared;
            view.FindUnit(3).Cell = shared;
            actors.Render(view);
            Assert.That(ownFill.rectTransform.anchorMax.x, Is.EqualTo(0.5f));
            view.FindUnit(1).Health = 0;
            view.FindUnit(1).DefeatPending = true;
            actors.Render(view);
            Assert.That(ownFill.enabled, Is.False);
            Assert.That(first.transform.Find("Model").localScale, Is.EqualTo(scale));
            Assert.That(Vector3.Distance(first.transform.position, actors.FindActor(2).transform.position), Is.GreaterThan(1));
            Assert.That(Vector3.Distance(first.transform.position, actors.FindActor(3).transform.position), Is.GreaterThan(1));
            session.Events.Switch();
            Assert.That(ownFill.color.r, Is.GreaterThan(ownFill.color.g));
            Assert.That(enemyFill.color.g, Is.GreaterThan(enemyFill.color.r));
            session.Events.Switch();
            session.Events.Reveal();
            Assert.That(opponent.gameObject.activeSelf, Is.False);
            Assert.That(opponent.GetComponentInChildren<LocalActorHealthView>(true).gameObject.activeInHierarchy, Is.False);
            LocalFieldMap map = session.GetComponentInChildren<LocalFieldMap>();
            Assert.That(map.Spacing, Is.EqualTo(3));
            Assert.That(map.WorldToCell(map.Position(shared)), Is.EqualTo(shared));
            yield return null;
            yield return null;
            RectTransform marker = session.GetComponentInChildren<LocalOrderMarkersView>().transform.Find("World order 1").GetComponent<RectTransform>();
            Vector3[] corners = new Vector3[4];
            marker.GetWorldCorners(corners);
            Vector2 markerTop = RectTransformUtility.WorldToScreenPoint(null, corners[1]);
            Vector3 feetPosition = Camera.main.WorldToScreenPoint(first.transform.position);
            Assert.That(markerTop.y, Is.LessThan(feetPosition.y - 2));
        }

        [UnityTest]
        public IEnumerator DeathShowsReviveAndWaitAllowsCancellationAndRetainsHiddenEnemyDeathUntilObserved()
        {
            fragile = Object.Instantiate(configuration.Characters[0]);
            fragile.Values = fragile.Values.Copy();
            fragile.Values.Health = 1;
            configuration.Characters[0] = fragile;
            session.Initialize(configuration);
            LocalRosterCard own = session.GetComponentsInChildren<LocalRosterCard>(true).Single(card => card.name == "Own card 1");
            Assert.That(own.transform.Find("Portrait/Death mark").gameObject.activeSelf, Is.False);
            session.Events.AutoDeploy();
            yield return Planning();
            GridCell ownTarget = session.View.FindUnit(1).Cell;
            session.Events.Select(5);
            session.Events.SetAction(BattleAction.Skill);
            session.Events.Tile(session.Match.DebugSnapshot().Units.Find(unit => unit.Id == 6).Cell);
            Assert.That(session.View.FindOrder(5), Is.Not.Null, session.Message);
            session.Events.Switch();
            session.Events.Select(10);
            session.Events.SetAction(BattleAction.Skill);
            session.Events.Tile(ownTarget);
            Assert.That(session.View.FindOrder(10), Is.Not.Null, session.Message);
            session.Events.Switch();
            session.Events.Resolve();
            yield return Planning();
            LocalRosterCard enemy = session.GetComponentsInChildren<LocalRosterCard>(true).Single(card => card.name == "Enemy card 1");

            foreach (LocalRosterCard card in new[] { own, enemy })
            {
                Assert.That(card.transform.Find("Portrait/Death mark").gameObject.activeSelf, Is.True);
                Assert.That(card.transform.Find("Portrait").GetComponent<Image>().color.r, Is.LessThan(0.6f));
                Assert.That(card.transform.Find("HP heart").GetComponent<Image>().color.r, Is.LessThan(0.6f));
            }

            LocalActionButtonsView actions = session.GetComponentInChildren<LocalActionButtonsView>(true);
            session.Events.Select(6);
            Assert.That(actions.GetComponentsInChildren<Button>().Length, Is.EqualTo(2));
            Assert.That(actions.GetComponentsInChildren<Button>().All(button => !button.interactable), Is.True);
            session.Events.Select(1);
            Button revive = actions.GetComponentsInChildren<Button>().Single(button => button.name == "Action Move");
            Button wait = actions.GetComponentsInChildren<Button>().Single(button => button.name == "Action Wait");
            Assert.That(revive.interactable, Is.True);
            Assert.That(wait.interactable, Is.True);
            Assert.That(session.GetComponentsInChildren<TMPro.TMP_Text>(true).Single(text => text.name == "Selected status").text,
                Does.Contain("SELECT REVIVE"));
            RectTransform reviveRect = (RectTransform)revive.transform;
            RectTransform waitRect = (RectTransform)wait.transform;
            Assert.That(reviveRect.anchorMax.x - reviveRect.anchorMin.x, Is.InRange(0.75f, 0.8f));
            Assert.That(reviveRect.anchorMax.x, Is.LessThan(waitRect.anchorMin.x));
            Assert.That(waitRect.anchorMin.x, Is.EqualTo(0.805f).Within(0.001f));
            Assert.That(waitRect.anchorMax.x, Is.EqualTo(0.995f).Within(0.001f));
            RectTransform inner = (RectTransform)revive.transform.Find("Button surface");
            RectTransform hotkey = (RectTransform)revive.transform.Find("Hotkey");
            Assert.That(inner.offsetMin, Is.EqualTo(new Vector2(2, 2)));
            Assert.That(inner.offsetMax, Is.EqualTo(new Vector2(-2, -2)));
            Assert.That(hotkey.anchorMin, Is.EqualTo(new Vector2(0, 1)));
            Assert.That(hotkey.anchorMax, Is.EqualTo(new Vector2(0, 1)));
            Assert.That(hotkey.anchoredPosition, Is.EqualTo(new Vector2(7, -5)));
            int reservedBefore = session.View.ReservedAP;
            revive.onClick.Invoke();
            GridCell home = session.View.OwnBase.Cell;
            LocalTileView reviveTile = session.GetComponentInChildren<LocalFieldMap>().Tiles
                .Single(tile => tile.Cell == new GridCell(home.X - 1, home.Y));
            MaterialPropertyBlock revivePattern = new MaterialPropertyBlock();
            reviveTile.transform.Find("Range outline").GetComponent<Renderer>().GetPropertyBlock(revivePattern);
            Assert.That(revivePattern.GetFloat("_Pattern"), Is.EqualTo((float)FieldIndicatorKind.Placement));
            session.Events.Tile(new GridCell(home.X - 1, home.Y));
            Assert.That(session.Armed, Is.False, session.Message);
            Assert.That(session.View.FindOrder(1).Action, Is.EqualTo(BattleAction.Revive));
            Assert.That(session.View.ReservedAP, Is.GreaterThan(reservedBefore));
            wait.onClick.Invoke();
            Assert.That(session.View.FindOrder(1), Is.Null);
            Assert.That(session.Action, Is.EqualTo(BattleAction.Wait));
            Assert.That(session.View.ReservedAP, Is.EqualTo(reservedBefore));
            Assert.That(session.Armed, Is.False);
            Assert.That(actions.transform.parent.GetComponentsInChildren<TMPro.TMP_Text>(true)
                .Single(text => text.name == "Action title").text, Is.EqualTo("WAIT"));
            session.Events.Select(2);
            session.Events.Select(1);
            Assert.That(session.View.FindOrder(1), Is.Null);
            Assert.That(session.Armed, Is.False);
            revive.onClick.Invoke();
            Assert.That(session.Armed, Is.True);
            session.Events.Hover(new GridCell(home.X - 1, home.Y));
            wait.onClick.Invoke();
            Assert.That(session.Armed, Is.False);
            Assert.That(session.HoverCell, Is.Null);
            Assert.That(session.PathPreview, Is.Empty);
            Assert.That(session.View.ReservedAP, Is.EqualTo(reservedBefore));
            Assert.That(session.View.FindOrder(1), Is.Null);
            revive.onClick.Invoke();
            session.Events.Tile(new GridCell(home.X - 1, home.Y));
            Assert.That(session.View.FindOrder(1).Action, Is.EqualTo(BattleAction.Revive));
            session.Events.Ready();
            Assert.That(wait.interactable, Is.False);
            wait.onClick.Invoke();
            Assert.That(session.View.FindOrder(1).Action, Is.EqualTo(BattleAction.Revive));
            session.Events.Ready();
            session.Events.Switch();
            session.Events.Select(6);
            session.Events.SetAction(BattleAction.Revive);
            home = session.View.OwnBase.Cell;
            session.Events.Tile(new GridCell(home.X + 1, home.Y));
            session.Events.Switch();
            session.Events.Resolve();
            yield return Planning();
            Assert.That(session.View.FindUnit(1).Alive, Is.True);
            Assert.That(own.transform.Find("Portrait/Death mark").gameObject.activeSelf, Is.False);
            Assert.That(enemy.transform.Find("Portrait/Death mark").gameObject.activeSelf, Is.True);
            session.Events.Select(1);
            Assert.That(actions.GetComponentsInChildren<Button>().Length, Is.EqualTo(5));
            Assert.That(reviveRect.anchorMax.x, Is.LessThan(0.21f));
            MatchState observed = session.Match.DebugSnapshot();
            observed.Units.Find(unit => unit.Id == 2).Cell = observed.Units.Find(unit => unit.Id == 6).Cell;
            BattleVisibility.Observe(observed, session.Rules);
            enemy.Render(BattleVisibility.View(observed, session.Rules, 0, 0));
            Assert.That(enemy.transform.Find("Portrait/Death mark").gameObject.activeSelf, Is.False);
            LogAssert.NoUnexpectedReceived();
        }

        private IEnumerator Planning()
        {
            float deadline = Time.unscaledTime + 10;

            while ((session.Running || session.Match.Phase != BattlePhase.Planning) && Time.unscaledTime < deadline)
            {
                yield return null;
            }

            Assert.That(session.Match.Phase, Is.EqualTo(BattlePhase.Planning));
        }
    }
}
