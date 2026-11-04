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
