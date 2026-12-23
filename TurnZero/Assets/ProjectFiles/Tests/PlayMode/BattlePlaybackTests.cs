using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using TMPro;
using Unity.Cinemachine;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace TurnZero.Tests
{
    public sealed class BattlePlaybackTests
    {
        private LocalTestLocale localeScope;
        private BattleSession session;
        private BattleConfiguration configuration;
        private float timeScale;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            localeScope = new LocalTestLocale();
            yield return localeScope.Initialize("en");
            timeScale = Time.timeScale;
            yield return SceneManager.LoadSceneAsync(GameDefinitions.LocalBattleScenePath);
            session = Object.FindAnyObjectByType<BattleSession>();
            configuration = Object.Instantiate(session.Configuration);
            configuration.TurnStartSeconds = 0;
            configuration.PlanningSeconds = 60;
            configuration.PhaseIntroSeconds = 0;
            configuration.ActionLeadSeconds = 0;
            configuration.ResultHoldSeconds = 0;
            configuration.ActionSeconds = 0.08f;
            configuration.MoveSeconds = 0.05f;
            session.Initialize(configuration);
            session.Events.AutoDeploy();
            yield return WaitFor(() => session.Match.Phase == BattlePhase.Planning);
            session.Events.Pause();
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            localeScope.Dispose();
            Time.timeScale = timeScale;
            Object.Destroy(session.gameObject);
            Object.Destroy(configuration);
            yield return null;
        }

        [UnityTest]
        public IEnumerator PhaseHealthLossAccumulatesClampsToActualHealthAndClearsWithoutPublishingHiddenDamage()
        {
            BattleTimeline timeline = AttackTimeline(3, 2, 99);
            ResolutionStep step = timeline.Steps[0];
            GridCell hidden = new GridCell(session.Rules.Width - 1, session.Rules.Height - 1);
            step.Before.Units.Find(unit => unit.Id == 7).Cell = hidden;
            step.After.Units.Find(unit => unit.Id == 7).Cell = hidden;
            step.Cues[0].UnitDamage[7] = 5;
            step.After.Units.Find(unit => unit.Id == 7).Health -= 5;
            BattleEvents events = new BattleEvents();
            BattlePlayback replay = new BattlePlayback(configuration, events);
            List<int> losses = new List<int>();
            bool clearedWhileStillShowingPhase = false;
            events.ImpactRequested += (cue, damage) =>
            {
                losses.Add(replay.PhaseHealthLost(6));
                Assert.That(replay.PhaseHealthLost(7), Is.Zero);
            };
            events.Changed += () =>
            {
                if (losses.Count == 3 && replay.Display != null && replay.PhaseHealthLost(6) == 0)
                {
                    clearedWhileStillShowingPhase = true;
                }
            };
            yield return replay.Play(timeline, session.Rules, 0, false, _ => { });
            CollectionAssert.AreEqual(new[] { 3, 5, session.Rules.Characters[0].Health }, losses);
            Assert.That(clearedWhileStillShowingPhase, Is.True);
            Assert.That(replay.PhaseHealthLost(6), Is.Zero);
            replay.Reset();
            Assert.That(replay.PhaseHealthLost(6), Is.Zero);
        }

        [UnityTest]
        public IEnumerator ActingActorsExcludePersistentAndHiddenSourcesAndClearOnFastForwardAndCompletion()
        {
            BattleTimeline timeline = AttackTimeline(0, 0, 0);
            ResolutionStep step = timeline.Steps[0];
            GridCell hidden = new GridCell(session.Rules.Width - 1, session.Rules.Height - 1);
            step.Before.Units.Find(unit => unit.Id == 6).Cell = hidden;
            step.After.Units.Find(unit => unit.Id == 6).Cell = hidden;
            step.Cues[0].Persistent = true;
            step.Cues[2].ActorId = 6;
            step.Cues[2].Owner = 1;
            step.Cues[2].Source = hidden;
            step.Cues[2].Target = step.Before.Units.Find(unit => unit.Id == 1).Cell;
            BattleEvents events = new BattleEvents();
            BattlePlayback replay = new BattlePlayback(configuration, events);
            List<bool> highlights = new List<bool>();
            Action<BattleCue> observe = cue => highlights.Add(replay.IsActorActive(cue.ActorId));
            events.CueRequested += observe;
            yield return replay.Play(timeline, session.Rules, 0, false, _ => { });
            CollectionAssert.AreEqual(new[] { false, true, false }, highlights);
            Assert.That(replay.IsActorActive(1), Is.False);
            Assert.That(replay.IsActorActive(6), Is.False);
            events.CueRequested -= observe;
            events.CueRequested += cue =>
            {
                replay.FastForward = true;
                Assert.That(replay.IsActorActive(cue.ActorId), Is.False);
            };
            yield return replay.Play(AttackTimeline(0), session.Rules, 0, false, _ => { });
            replay.Reset();
            Assert.That(replay.IsActorActive(1), Is.False);
        }

        [UnityTest]
        public IEnumerator OnlyVisiblePhasesAreIntroducedOnceBeforeTheirActions()
        {
            configuration.PhaseIntroSeconds = 0.08f;
            BattleEvents events = new BattleEvents();
            BattlePlayback replay = new BattlePlayback(configuration, events);
            BattleTimeline timeline = AttackTimeline(3, 2);
            MatchState initial = timeline.Steps[0].Before;
            timeline.Steps.InsertRange(0, Enumerable.Range(0, 4).Select(phase => new ResolutionStep
            {
                Before = initial.Copy(),
                After = initial.Copy(),
                Phase = phase
            }));
            MatchState final = timeline.Final;

            for (int phase = 4; phase <= GameDefinitions.TurnWrapPhase; phase++)
            {
                timeline.Steps.Add(new ResolutionStep { Before = final.Copy(), After = final.Copy(), Phase = phase });
            }

            List<int> phases = new List<int>();
            List<string> messages = new List<string>();
            float phaseStart = 0;
            events.Changed += () =>
            {
                if (replay.PhaseStarting && (phases.Count == 0 || phases[phases.Count - 1] != replay.Phase))
                {
                    phases.Add(replay.Phase);
                    phaseStart = Time.unscaledTime;
                }
            };
            events.CueRequested += cue =>
            {
                Assert.That(replay.PhaseStarting, Is.False);
                Assert.That(Time.unscaledTime - phaseStart, Is.GreaterThanOrEqualTo(0.06f));
            };

            yield return replay.Play(timeline, session.Rules, 0, false, message => messages.Add(message.ToString()));
            CollectionAssert.AreEqual(new[] { 3 }, phases);
            Assert.That(messages.Where(message => message.StartsWith("PHASE")),
                Is.EquivalentTo(new[] { "PHASE 3", "PHASE 3 / COMPLETE" }));
            Assert.That(replay.Phase, Is.EqualTo(-1));
            Assert.That(replay.PhaseStarting, Is.False);
            Assert.That(replay.Display, Is.Null);
        }

        [UnityTest]
        public IEnumerator EmptyAndHiddenPhasesSkipWaitsButKeepStateAndRevealAllPlayback()
        {
            configuration.PhaseIntroSeconds = 30;
            configuration.ResultHoldSeconds = 30;
            MatchState before = session.Match.DebugSnapshot();
            GridCell source = new GridCell(0, session.Rules.Height - 2);
            GridCell target = new GridCell(1, session.Rules.Height - 2);
            before.Units.Find(unit => unit.Id == 6).Cell = source;
            before.Revealed[0].Clear();
            MatchState after = before.Copy();
            after.Units.Find(unit => unit.Id == 6).Cell = target;
            after.AP[1]--;
            BattleTimeline timeline = new BattleTimeline { Final = after.Copy() };

            for (int phase = 0; phase <= GameDefinitions.TurnWrapPhase; phase++)
            {
                timeline.Steps.Add(phase == 2
                    ? MovingStep(before, after, CueKind.Move, source, target)
                    : new ResolutionStep
                    {
                        Before = (phase < 2 ? before : after).Copy(),
                        After = (phase < 2 ? before : after).Copy(),
                        Phase = phase
                    });
            }

            Assert.That(timeline.Steps.SelectMany(step => step.VisibleCues(session.Rules, 0, false)), Is.Empty);
            BattleEvents events = new BattleEvents();
            BattlePlayback replay = new BattlePlayback(configuration, events);
            List<string> messages = new List<string>();
            HashSet<int> phases = new HashSet<int>();
            GridCell observedPosition = source;
            int observedAP = before.AP[1];
            int cues = 0;
            events.Changed += () =>
            {
                if (replay.PhaseStarting)
                {
                    phases.Add(replay.Phase);
                }

                if (replay.Display != null)
                {
                    observedPosition = replay.Display.Units.Find(unit => unit.Id == 6).Cell;
                    observedAP = replay.Display.AP[1];
                }
            };
            events.CueRequested += cue => cues++;

            Assert.That(replay.Play(timeline, session.Rules, 0, false, message => messages.Add(message.ToString())).MoveNext(), Is.False);
            Assert.That(phases, Is.Empty);
            Assert.That(messages, Is.Empty);
            Assert.That(cues, Is.Zero);
            Assert.That(observedPosition, Is.EqualTo(target));
            Assert.That(observedAP, Is.EqualTo(after.AP[1]));
            Assert.That(replay.MovementHistory(0), Is.Empty);
            Assert.That(replay.MovementHistory(1).Single().Target, Is.EqualTo(target));
            Assert.That(replay.Display, Is.Null);

            replay.FastForward = true;
            yield return replay.Play(timeline, session.Rules, 0, true, message => messages.Add(message.ToString()));
            CollectionAssert.AreEquivalent(new[] { 2 }, phases);
            Assert.That(cues, Is.EqualTo(1));
        }

        [UnityTest]
        public IEnumerator TurnWrapRewardStillShowsItsPhaseAndAppliesAP()
        {
            MatchState before = session.Match.DebugSnapshot();
            MatchState after = before.Copy();
            after.AP[0] += 2;
            ResolutionStep step = new ResolutionStep { Before = before, After = after, Phase = GameDefinitions.TurnWrapPhase };
            step.Cues.Add(new BattleCue { Kind = CueKind.Reward, Owner = 0, APDelta = 2, Label = "KILL REWARD +2 AP" });
            BattleTimeline timeline = new BattleTimeline { Final = after.Copy() };
            timeline.Steps.Add(step);
            BattleEvents events = new BattleEvents();
            BattlePlayback replay = new BattlePlayback(configuration, events) { FastForward = true };
            List<string> messages = new List<string>();
            int observedAP = before.AP[0];
            events.CueRequested += cue => observedAP = replay.Display.AP[0];

            yield return replay.Play(timeline, session.Rules, 0, false, message => messages.Add(message.ToString()));
            Assert.That(messages, Does.Contain("TURN WRAP"));
            Assert.That(messages, Does.Contain("TURN WRAP / COMPLETE"));
            Assert.That(observedAP, Is.EqualTo(after.AP[0]));
        }

        [UnityTest]
        public IEnumerator HitsUpdateHealthAtImpactAndHoldEachResultBeforeTheNextAttack()
        {
            configuration.ActionLeadSeconds = 0.06f;
            configuration.ActionSeconds = 0.16f;
            configuration.ResultHoldSeconds = 0.1f;
            BattleEvents events = new BattleEvents();
            BattlePlayback replay = new BattlePlayback(configuration, events);
            BattleTimeline timeline = AttackTimeline(3, 2);
            int initialHealth = timeline.Steps[0].Before.Units.Find(unit => unit.Id == 6).Health;
            List<float> starts = new List<float>();
            List<float> previews = new List<float>();
            List<float> impacts = new List<float>();
            List<int> health = new List<int>();
            List<int> impactDamage = new List<int>();
            events.ImpactRequested += (cue, damage) => impactDamage.Add(damage);
            events.ActionPreviewRequested += cue => previews.Add(Time.unscaledTime);
            events.CueRequested += cue =>
            {
                starts.Add(Time.unscaledTime);
                Assert.That(replay.Display.Units.Find(unit => unit.Id == 6).Health,
                    Is.EqualTo(initialHealth - (starts.Count == 1 ? 0 : 3)));
            };
            events.HitRequested += cue =>
            {
                Assert.That(impactDamage.Count, Is.EqualTo(starts.Count));
                impacts.Add(Time.unscaledTime);
                health.Add(replay.Display.Units.Find(unit => unit.Id == 6).Health);
            };

            Time.timeScale = 0;
            yield return replay.Play(timeline, session.Rules, 0, false, message => { });
            Assert.That(starts.Count, Is.EqualTo(2));
            Assert.That(previews.Count, Is.EqualTo(2));
            Assert.That(starts[0] - previews[0], Is.GreaterThanOrEqualTo(configuration.ActionLeadSeconds - 0.005f));
            Assert.That(starts[1] - previews[1], Is.GreaterThanOrEqualTo(configuration.ActionLeadSeconds - 0.005f));
            Assert.That(impacts.Count, Is.EqualTo(2));
            CollectionAssert.AreEqual(new[] { 3, 2 }, impactDamage);
            Assert.That(impacts[0] - starts[0], Is.GreaterThanOrEqualTo(0.06f));
            Assert.That(starts[1] - impacts[0], Is.GreaterThanOrEqualTo(0.2f));
            CollectionAssert.AreEqual(new[] { initialHealth - 3, initialHealth - 5 }, health);
            Assert.That(timeline.Steps[0].Before.Units.Find(unit => unit.Id == 6).Health, Is.EqualTo(initialHealth));
        }

        [UnityTest]
        public IEnumerator MissesHiddenTargetsAndAlreadyDepletedTargetsDoNotEmitHits()
        {
            BattleTimeline timeline = AttackTimeline(3, 3, 0);
            timeline.Steps[0].Before.Units.Find(unit => unit.Id == 6).Health = 1;
            timeline.Steps[0].After.Units.Find(unit => unit.Id == 6).Health = 0;
            timeline.Steps[0].After.Units.Find(unit => unit.Id == 6).DefeatPending = true;
            BattleEvents events = new BattleEvents();
            BattlePlayback replay = new BattlePlayback(configuration, events);
            List<string> messages = new List<string>();
            int hits = 0;
            List<int> impactDamage = new List<int>();
            events.ImpactRequested += (cue, damage) => impactDamage.Add(damage);
            events.HitRequested += cue => hits++;
            yield return replay.Play(timeline, session.Rules, 0, false, message => messages.Add(message.ToString()));
            Assert.That(hits, Is.EqualTo(1));
            CollectionAssert.AreEqual(new[] { 1, 0, 0 }, impactDamage);
            Assert.That(messages.Any(message => message.Contains("1 DAMAGE")), Is.True);
            Assert.That(messages.Count(message => message.Contains("NO VISIBLE HIT")), Is.EqualTo(2));

            timeline = AttackTimeline(3);
            BattleUnit hidden = timeline.Steps[0].After.Units.Find(unit => unit.Id == 6);
            BattleStatusEffects.Apply(hidden, GameDefinitions.Stealth, timeline.Final.Turn, hidden.Id);
            Assert.That(timeline.Steps[0].VisibleCues(session.Rules, 0, false).Single().UnitDamage, Is.Empty);
            hits = 0;
            yield return replay.Play(timeline, session.Rules, 0, false, message => messages.Add(message.ToString()));
            Assert.That(hits, Is.Zero);
        }

        [UnityTest]
        public IEnumerator FastForwardSkipsNewWaitsAndKeepsTheSameOrderedDamage()
        {
            configuration.PhaseIntroSeconds = 30;
            configuration.ActionLeadSeconds = 30;
            configuration.ActionSeconds = 30;
            configuration.ResultHoldSeconds = 30;
            BattleEvents events = new BattleEvents();
            BattlePlayback replay = new BattlePlayback(configuration, events);
            BattleTimeline timeline = AttackTimeline(3, 2);
            int expected = timeline.Final.Units.Find(unit => unit.Id == 6).Health;
            int actual = -1;
            int hits = 0;
            int shots = 0;
            events.ActionFocusRequested += _ => shots++;
            events.HitRequested += cue =>
            {
                hits++;
                actual = replay.Display.Units.Find(unit => unit.Id == 6).Health;
            };
            events.Changed += () => replay.FastForward = true;
            float started = Time.unscaledTime;
            yield return replay.Play(timeline, session.Rules, 0, false, message => { });
            Assert.That(Time.unscaledTime - started, Is.LessThan(3));
            Assert.That(hits, Is.EqualTo(2));
            Assert.That(shots, Is.Zero);
            Assert.That(actual, Is.EqualTo(expected));
        }

        [UnityTest]
        public IEnumerator SessionShowsPhaseBannerAndHeaderThenClearsThemAfterResolution()
        {
            configuration.PhaseIntroSeconds = 0.08f;
            session.Events.Select(1);
            session.Events.SetAction(BattleAction.Attack);
            session.Events.Tile(session.View.FindUnit(1).Cell);
            Assert.That(session.View.Orders.Count, Is.EqualTo(1), session.Message);
            LocalTurnBannerView banner = session.GetComponentInChildren<LocalTurnBannerView>(true);
            TMP_Text header = session.GetComponentsInChildren<TMP_Text>(true).Single(text => text.name == "Phase");
            List<int> phases = new List<int>();
            Action observe = () =>
            {
                if (session.ShowingPhaseIntro && (phases.Count == 0 || phases[phases.Count - 1] != session.PlaybackPhase))
                {
                    phases.Add(session.PlaybackPhase);
                    Assert.That(banner.gameObject.activeSelf, Is.True);
                    Assert.That(banner.GetComponentInChildren<TMP_Text>().text,
                        Does.Contain(BattlePlayback.PhaseTitle(session.PlaybackPhase)));
                    Assert.That(header.text, Does.Contain(BattlePlayback.PhaseTitle(session.PlaybackPhase)));
                }
            };

            session.Events.Changed += observe;
            session.Events.Resolve();
            yield return WaitFor(() => !session.Running);
            session.Events.Changed -= observe;
            yield return WaitFor(() => session.Match.Phase == BattlePhase.Planning);
            CollectionAssert.AreEqual(new[] { session.Rules.Characters[0].Attack.Priority }, phases);
            Assert.That(session.PlaybackPhase, Is.EqualTo(-1));
            Assert.That(session.ShowingPhaseIntro, Is.False);
            Assert.That(banner.gameObject.activeSelf, Is.False);
        }

        [UnityTest]
        public IEnumerator FastForwardKeepsOnlyEachPlayersObservedMovementEndpoints()
        {
            MatchState before = session.Match.DebugSnapshot();
            int row = session.Rules.Height - 2;
            GridCell source = new GridCell(0, row);
            GridCell hidden = new GridCell(1, row);
            GridCell target = new GridCell(2, row);
            before.Units.Find(unit => unit.Id == 6).Cell = source;
            before.Revealed[0].Clear();
            before.Revealed[0].Add(source);

            MatchState middle = before.Copy();
            middle.Units.Find(unit => unit.Id == 6).Cell = hidden;
            middle.Revealed[0].Clear();

            MatchState after = middle.Copy();
            after.Units.Find(unit => unit.Id == 6).Cell = target;
            after.Revealed[0].Add(target);

            BattleTimeline timeline = new BattleTimeline { Final = after };
            timeline.Steps.Add(MovingStep(before, middle, CueKind.Move, source, hidden));
            timeline.Steps.Add(MovingStep(middle, after, CueKind.Portal, hidden, target));
            BattlePlayback replay = new BattlePlayback(configuration, new BattleEvents()) { FastForward = true };

            yield return replay.Play(timeline, session.Rules, 0, true, _ => { });

            IReadOnlyList<BattleMovementTrace> observed = replay.MovementHistory(0);
            Assert.That(observed.Count, Is.EqualTo(2));
            Assert.That(observed[0].Source, Is.EqualTo(source));
            Assert.That(observed[0].Target, Is.Null);
            Assert.That(observed[1].Source, Is.Null);
            Assert.That(observed[1].Target, Is.EqualTo(target));
            Assert.That(observed[1].IsPortal, Is.True);
            Assert.That(replay.MovementHistory(1).All(trace => trace.Source.HasValue && trace.Target.HasValue), Is.True);

            yield return replay.Play(new BattleTimeline(), session.Rules, 0, false, _ => { });
            Assert.That(replay.MovementHistory(0), Is.Empty);
            Assert.That(replay.MovementHistory(1), Is.Empty);
        }

        [UnityTest]
        public IEnumerator MovementOverviewPrefersAnObservedContactOverMoreAllies()
        {
            configuration.PhaseIntroSeconds = 0.4f;
            LocalBattleCamera camera = session.GetComponentInChildren<LocalBattleCamera>();
            LocalBattleWorld world = session.GetComponentInChildren<LocalBattleWorld>();
            GridCell remote = new GridCell(session.Rules.Width - 1, session.Rules.Height - 1);
            BattleCue[] moves =
            {
                new BattleCue { ActorId = 1, Source = new GridCell(0, 0), SourceVisible = true },
                new BattleCue { ActorId = 2, Source = new GridCell(1, 0), SourceVisible = true },
                new BattleCue { ActorId = 3, Source = remote, SourceVisible = true }
            };
            BattleView initial = new BattleView
            {
                Player = 0,
                Items = new List<GroundItem>(),
                Visible = new HashSet<GridCell>(),
                Units = new List<BattleUnit>
                {
                    new BattleUnit { Owner = 1, Placed = true, Health = 5, Cell = remote }
                }
            };

            session.Events.Resolve();
            session.Events.Movement(moves, initial);
            Assert.That(camera.FocusPoint, Is.EqualTo(world.Position(remote)));

            initial.Units.Clear();
            session.Events.Movement(moves, initial);
            Vector3 nearby = (world.Position(moves[0].Source) + world.Position(moves[1].Source)) * 0.5f;
            Assert.That(camera.FocusPoint, Is.EqualTo(nearby));
            session.Events.Resolve();
            yield return WaitFor(() => !session.Running);
        }

        [UnityTest]
        public IEnumerator PlaybackBlendsIntoThePublicShotAndBackToTheManualPose()
        {
            configuration.ActionLeadSeconds = 0.4f;
            configuration.ResultHoldSeconds = 0.4f;
            LocalBattleCamera camera = session.GetComponentInChildren<LocalBattleCamera>();
            CinemachineBrain brain = camera.GetComponent<CinemachineBrain>();
            LocalBattleWorld world = session.GetComponentInChildren<LocalBattleWorld>();
            session.Events.Focus(new GridCell(0, 0), true);
            session.Events.Zoom(0.05f);
            yield return new WaitForSecondsRealtime(0.45f);

            Vector3 manualPosition = camera.Camera.transform.position;
            Vector3 manualFocus = camera.FocusPoint;
            float manualZoom = camera.Zoom;
            Vector3 shotPosition = manualPosition;
            BattleCue attack = null;
            session.Events.ActionFocusRequested += cue => attack = cue;
            session.Events.CueRequested += cue =>
            {
                if (cue.Kind == CueKind.Skill)
                {
                    shotPosition = camera.Camera.transform.position;
                }
            };

            session.Events.Select(5);
            session.Events.SetAction(BattleAction.Skill);
            session.Events.Tile(session.Match.DebugSnapshot().Units.Find(unit => unit.Id == 6).Cell);
            Assert.That(session.View.Orders.Count, Is.EqualTo(1), session.Message);
            Time.timeScale = 0;
            session.Events.Resolve();
            yield return WaitFor(() => attack != null && brain.IsBlending);

            CinemachineCamera playback = (CinemachineCamera)brain.ActiveVirtualCamera;
            Assert.That(playback.Name, Is.EqualTo("Playback Camera"));
            Vector3 finalPosition = playback.Follow.position;
            yield return new WaitForSecondsRealtime(0.1f);
            Vector3 blendedPosition = camera.Camera.transform.position;
            Assert.That(Vector3.Distance(blendedPosition, manualPosition), Is.GreaterThan(0.05f));
            Assert.That(Vector3.Distance(blendedPosition, finalPosition), Is.GreaterThan(0.05f));

            yield return WaitFor(() => shotPosition != manualPosition);
            Assert.That(Vector3.Distance(shotPosition, finalPosition), Is.LessThan(0.1f));
            foreach (GridCell cell in attack.VisibleCells)
            {
                Vector3 screen = camera.Camera.WorldToViewportPoint(world.Position(cell));
                Assert.That(screen.x, Is.InRange(0.1f, 0.9f));
                Assert.That(screen.y, Is.InRange(0.1f, 0.9f));
            }

            yield return WaitFor(() => !session.Running && brain.IsBlending);
            yield return WaitFor(() => !brain.IsBlending);
            Assert.That(brain.ActiveVirtualCamera.Name, Is.EqualTo("Manual Camera"));
            Assert.That(camera.FocusPoint, Is.EqualTo(manualFocus));
            Assert.That(camera.Zoom, Is.EqualTo(manualZoom));
            Assert.That(Vector3.Distance(camera.Camera.transform.position, manualPosition), Is.LessThan(0.01f));
        }

        [UnityTest]
        public IEnumerator VisibleHitShakesTheCameraAndRestartClearsPlaybackAndShake()
        {
            configuration.ActionSeconds = 0.24f;
            configuration.ResultHoldSeconds = 0.5f;
            configuration.HitShakeSeconds = 0.2f;
            configuration.HitShakeStrength = 0.3f;
            LocalBattleCamera camera = session.GetComponentInChildren<LocalBattleCamera>();
            Vector3 focus = camera.FocusPoint;
            float zoom = camera.Zoom;
            bool hit = false;
            session.Events.HitRequested += cue => hit = true;
            session.Events.Select(5);
            session.Events.SetAction(BattleAction.Skill);
            session.Events.Tile(session.Match.DebugSnapshot().Units.Find(unit => unit.Id == 6).Cell);
            Assert.That(session.View.Orders.Count, Is.EqualTo(1), session.Message);
            session.Events.Resolve();
            yield return WaitFor(() => hit);
            yield return null;
            Assert.That(camera.ShakeOffset.sqrMagnitude, Is.GreaterThan(0));
            camera.enabled = false;
            Assert.That(camera.ShakeOffset, Is.EqualTo(Vector2.zero));
            camera.enabled = true;
            yield return new WaitForSecondsRealtime(0.4f);
            Assert.That(camera.GetComponent<CinemachineBrain>().ActiveVirtualCamera.Name, Is.EqualTo("Manual Camera"));
            Assert.That(camera.ShakeOffset, Is.EqualTo(Vector2.zero));

            session.Events.FocusAction(new BattleCue
            {
                Kind = CueKind.Attack,
                Target = new GridCell(0, 0),
                VisibleCells = new List<GridCell>()
            });
            configuration.HitShakeSeconds = 0;
            session.Events.Hit(new BattleCue { Kind = CueKind.Attack });
            yield return null;
            Assert.That(camera.ShakeOffset, Is.EqualTo(Vector2.zero));
            configuration.HitShakeSeconds = 0.2f;
            configuration.HitShakeStrength = 0;
            session.Events.Hit(new BattleCue { Kind = CueKind.Attack });
            yield return null;
            Assert.That(camera.ShakeOffset, Is.EqualTo(Vector2.zero));
            configuration.HitShakeStrength = 0.3f;
            session.Events.Hit(new BattleCue { Kind = CueKind.Attack });
            yield return WaitFor(() => camera.ShakeOffset.sqrMagnitude > 0);
            session.Events.Restart();
            yield return null;
            Assert.That(camera.ShakeOffset, Is.EqualTo(Vector2.zero));
            Assert.That(camera.Zoom, Is.EqualTo(zoom));
            Assert.That(camera.FocusPoint, Is.EqualTo(focus));
            Assert.That(session.PlaybackPhase, Is.EqualTo(-1));
            Assert.That(session.Running, Is.False);
            Assert.That(session.ShowingPhaseIntro, Is.False);
            Assert.That(session.History, Is.Empty);
            LogAssert.NoUnexpectedReceived();
        }

        [UnityTest]
        public IEnumerator MovementSegmentsShareAClockAndNeverAnticipateAHiddenEnemyTurn()
        {
            MatchState before = session.Match.DebugSnapshot();
            GridCell source = new GridCell(0, session.Rules.Height - 2);
            GridCell corner = new GridCell(1, source.Y);
            GridCell target = new GridCell(1, source.Y - 1);
            before.Units.Find(unit => unit.Id == 6).Cell = source;
            before.Revealed[0].Clear();
            before.Revealed[0].UnionWith(new[] { source, corner });
            MatchState middle = before.Copy();
            middle.Units.Find(unit => unit.Id == 6).Cell = corner;
            MatchState after = middle.Copy();
            after.Units.Find(unit => unit.Id == 6).Cell = target;
            after.Revealed[0].Add(target);
            BattleTimeline timeline = new BattleTimeline { Final = after };
            timeline.Steps.Add(MovingStep(before, middle, CueKind.Move, source, corner));
            timeline.Steps.Add(MovingStep(middle, after, CueKind.Move, corner, target));

            foreach (int viewer in new[] { 0, 1 })
            {
                BattleEvents events = new BattleEvents();
                BattlePlayback replay = new BattlePlayback(configuration, events) { FastForward = true };
                List<BattleMovementSegment> segments = new List<BattleMovementSegment>();
                events.CueRequested += cue =>
                {
                    Assert.That(replay.TryGetMovement(cue.ActorId, out BattleMovementSegment segment), Is.True);
                    segments.Add(segment);
                };
                yield return replay.Play(timeline, session.Rules, viewer, false, _ => { });
                Assert.That(segments.Count, Is.EqualTo(2));
                Assert.That(segments[0].StartsPath && segments[0].ContinuesPath, Is.True);
                Assert.That(segments[1].StartsPath || segments[1].ContinuesPath, Is.False);
                Assert.That(segments[1].StartedAt, Is.EqualTo(segments[0].EndsAt));
                Assert.That(segments[0].NextDirection, Is.EqualTo(viewer == 0 ? default : new GridCell(0, -1)));
                Assert.That(replay.TryGetMovement(6, out _), Is.False);
                Assert.That(before.Units.Find(unit => unit.Id == 6).Cell, Is.EqualTo(source));
            }
        }

        private static ResolutionStep MovingStep(MatchState before, MatchState after, CueKind kind, GridCell source, GridCell target)
        {
            ResolutionStep step = new ResolutionStep { Before = before, After = after, Phase = 2, SimultaneousMovement = true };
            step.Cues.Add(new BattleCue { Kind = kind, ActorId = 6, Owner = 1, Source = source, Target = target, Label = "MOVE" });
            return step;
        }

        private BattleTimeline AttackTimeline(params int[] damages)
        {
            MatchState before = session.Match.DebugSnapshot();
            BattleUnit source = before.Units.Find(unit => unit.Id == 1);
            BattleUnit target = before.Units.Find(unit => unit.Id == 6);
            target.Cell = new GridCell(source.Cell.X, source.Cell.Y + 1);
            ResolutionStep step = new ResolutionStep { Before = before, After = before.Copy(), Phase = 3 };

            foreach (int damage in damages)
            {
                BattleCue cue = new BattleCue
                {
                    Kind = CueKind.Attack,
                    ActorId = 1,
                    Owner = 0,
                    Source = source.Cell,
                    Target = target.Cell,
                    Damage = damage,
                    Label = "TEST ATTACK"
                };
                cue.UnitDamage[6] = damage;
                step.Cues.Add(cue);
                step.ApplyCue(step.After, cue, session.Rules);
            }

            BattleTimeline timeline = new BattleTimeline { Final = step.After.Copy() };
            timeline.Steps.Add(step);
            return timeline;
        }

        private static IEnumerator WaitFor(Func<bool> condition)
        {
            float deadline = Time.unscaledTime + 8;

            while (!condition() && Time.unscaledTime < deadline)
            {
                yield return null;
            }

            Assert.That(condition(), Is.True, "Playback did not reach the expected state.");
        }
    }
}
