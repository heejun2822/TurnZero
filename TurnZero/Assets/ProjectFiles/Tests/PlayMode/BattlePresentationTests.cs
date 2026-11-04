using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace TurnZero.Tests
{
    public sealed class BattlePresentationTests
    {
        private BattleSession session;
        private BattleConfiguration configuration;
        private CharacterDefinition fragile;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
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
            configuration.MoveStepGapSeconds = 0;
            session.Initialize(configuration);
            session.Events.AutoDeploy();
            yield return Planning();
            session.Events.Pause();
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            Object.Destroy(session.gameObject);
            Object.Destroy(configuration);
            Object.Destroy(fragile);
            yield return null;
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
        public IEnumerator MovementCommitsEachStepBeforeItsGapAndKeepsSameStepCuesTogether()
        {
            configuration.MoveStepGapSeconds = 0.16f;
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
            Assert.That(first[1] - first[0], Is.GreaterThanOrEqualTo(0.17f));
            Assert.That(frames[0], Is.EqualTo(frames[1]));
            Assert.That(frames[2], Is.EqualTo(frames[3]));

            for (int phase = 0; phase <= 4; phase++)
            {
                Assert.That(BattlePlayback.PhaseTitle(phase), Is.EqualTo($"PHASE {phase}"));
            }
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
