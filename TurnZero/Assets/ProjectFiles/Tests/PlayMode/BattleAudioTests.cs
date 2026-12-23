using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace TurnZero.Tests
{
    public sealed class BattleAudioTests
    {
        private BattleSession session;
        private BattleConfiguration configuration;
        private LocalSoundPlayer player;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            yield return SceneManager.LoadSceneAsync(GameDefinitions.LocalBattleScenePath);
            session = Object.FindAnyObjectByType<BattleSession>();
            configuration = Object.Instantiate(session.Configuration);
            configuration.TurnStartSeconds = 0;
            configuration.PlanningSeconds = 120;
            session.Initialize(configuration, new LocalMatchSetup { QuickDeploy = true });
            player = session.GetComponentInChildren<LocalSoundPlayer>();
            yield return null;
            session.Events.Pause();
            player.StopAll();
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            Object.Destroy(session.gameObject);
            Object.Destroy(configuration);
            yield return null;
        }

        [UnityTest]
        public IEnumerator TenSimultaneousMovesUseOneShortVoiceAndNextStepCanPlay()
        {
            for (int id = 1; id <= 10; id++)
            {
                session.Events.Cue(new BattleCue { Kind = CueKind.Move, ActorId = id, SourceVisible = true });
            }

            Assert.That(Playing().Length, Is.EqualTo(1));
            Assert.That(Playing()[0].clip.length, Is.LessThanOrEqualTo(0.321f));
            yield return new WaitForSecondsRealtime(0.36f);
            session.Events.Cue(new BattleCue { Kind = CueKind.Move, ActorId = 2, SourceVisible = true });
            Assert.That(Playing().Length, Is.EqualTo(1));
            Assert.That(Playing()[0].clip.name, Does.StartWith("ShadeMove"));
        }

        [UnityTest]
        public IEnumerator VisibleShotsHaveDistinctClipsAndHiddenSourcesOnlyMakePublishedImpacts()
        {
            for (int id = 1; id <= 5; id++)
            {
                player.StopAll();
                session.Events.Cue(new BattleCue { Kind = CueKind.Attack, ActorId = id, SourceVisible = true });
                Assert.That(Playing().Single().clip, Is.SameAs(player.Library.Find((BattleSoundId)((int)BattleSoundId.VanguardAttack + id - 1)).Clips[0]));
            }

            player.StopAll();
            BattleCue hidden = new BattleCue { Kind = CueKind.Skill, ActorId = 0, VisibleCells = new List<GridCell> { new GridCell(3, 4) } };
            session.Events.Cue(hidden);
            Assert.That(Playing(), Is.Empty);
            session.Events.Impact(hidden, 2);
            Assert.That(Playing().Single().clip.name, Does.StartWith("Impact"));
            player.StopAll();
            hidden.VisibleCells.Clear();
            session.Events.Impact(hidden, 2);
            Assert.That(Playing(), Is.Empty);
            yield return null;
        }

        [UnityTest]
        public IEnumerator PoolCapsPreventBurstsAndUiRemainsAvailable()
        {
            for (int repeat = 0; repeat < 10; repeat++)
            {
                for (int id = (int)BattleSoundId.VanguardAttack; id <= (int)BattleSoundId.DeadeyeAttack; id++)
                {
                    player.Play((BattleSoundId)id);
                }
            }

            Assert.That(Playing().Length, Is.EqualTo(3));
            Assert.That(player.Play(BattleSoundId.Error), Is.True);
            Assert.That(player.GetComponentsInChildren<AudioSource>().Length, Is.EqualTo(10));
            Assert.That(Playing().All(source => !source.loop && source.spatialBlend == 0 && source.volume <= 0.35f), Is.True);
            yield return null;
        }

        [UnityTest]
        public IEnumerator SelectionAndOrderFeedbackSuppressDuplicateClickAndRestartStopsTails()
        {
            player.RequestClick();
            session.Events.Select(2);
            yield return null;
            Assert.That(Playing().Any(source => source.clip.name.StartsWith("Select")), Is.True);
            Assert.That(Playing().Any(source => source.clip.name.StartsWith("Click")), Is.False);
            player.StopAll();
            session.Events.SetAction(BattleAction.Wait);
            Assert.That(Playing().Single().clip.name, Does.StartWith("Cancel"));
            session.Restart();
            Assert.That(Playing().Any(source => source.clip.name.StartsWith("Cancel")), Is.False);
            yield return null;
        }

        [UnityTest]
        public IEnumerator FastForwardAndUnbindingDoNotLeaveWorldVoicesOrSubscriptions()
        {
            player.Play(BattleSoundId.VanguardAttack);
            session.Events.Resolve();
            session.Events.Resolve();
            Assert.That(session.IsFastForwarding, Is.True);
            Assert.That(Playing(), Is.Empty);
            session.Events.Cue(new BattleCue { Kind = CueKind.Attack, ActorId = 1, SourceVisible = true });
            Assert.That(Playing(), Is.Empty);
            float until = Time.realtimeSinceStartup + 3;
            while (session.Running && Time.realtimeSinceStartup < until)
            {
                yield return null;
            }

            Assert.That(session.Running, Is.False);
            player.StopAll();
            session.Events.Select(2);
            Assert.That(Playing().Single().clip.name, Does.StartWith("Select"), "Planning audio resumes after fast-forward.");
            session.Restart();
            player.StopAll();
            session.Events.Switch();
            Assert.That(Playing(), Is.Empty, "Changing viewers must not replay old turn/selection/state sounds.");
            session.GetComponentInChildren<BattleAudio>().enabled = false;
            session.Events.Cue(new BattleCue { Kind = CueKind.Attack, ActorId = 1, SourceVisible = true });
            Assert.That(Playing(), Is.Empty);
        }

        [UnityTest]
        public IEnumerator TimerSoundsWarnOnceAndTickWithoutRepeatingPausedReadyOrSkippedSeconds()
        {
            SetSecondsLeft(11);
            session.Events.Pause();
            yield return null;
            Assert.That(PlayCount(BattleSoundId.Warning), Is.Zero);

            SetSecondsLeft(10);
            yield return null;
            Assert.That(PlayCount(BattleSoundId.Warning), Is.EqualTo(1));
            Assert.That(Playing().Single().clip, Is.SameAs(player.Library.Find(BattleSoundId.Warning).Clips[0]));
            player.StopAll();
            session.Events.Refresh();
            yield return null;
            yield return null;
            Assert.That(PlayCount(BattleSoundId.Warning), Is.EqualTo(1));
            session.Events.Switch();
            yield return null;
            Assert.That(PlayCount(BattleSoundId.Warning), Is.EqualTo(1), "Changing viewers must not repeat the warning.");

            SetSecondsLeft(5);
            yield return null;
            Assert.That(PlayCount(BattleSoundId.Countdown), Is.EqualTo(1));
            player.StopAll();
            session.Events.Refresh();
            yield return null;
            session.Events.Switch();
            yield return null;
            Assert.That(PlayCount(BattleSoundId.Countdown), Is.EqualTo(1));

            SetSecondsLeft(3);
            yield return null;
            Assert.That(PlayCount(BattleSoundId.Countdown), Is.EqualTo(2), "Skipped seconds must not produce a burst.");
            player.StopAll();
            session.Events.Pause();
            SetSecondsLeft(2);
            yield return null;
            Assert.That(PlayCount(BattleSoundId.Countdown), Is.EqualTo(2));
            session.Events.Pause();
            yield return null;
            Assert.That(PlayCount(BattleSoundId.Countdown), Is.EqualTo(3));

            player.StopAll();
            session.Events.Ready();
            player.StopAll();
            SetSecondsLeft(1);
            yield return null;
            Assert.That(session.View.Ready, Is.True);
            Assert.That(PlayCount(BattleSoundId.Countdown), Is.EqualTo(3));
            session.Events.Ready();
            yield return null;
            Assert.That(PlayCount(BattleSoundId.Countdown), Is.EqualTo(4));
        }

        [UnityTest]
        public IEnumerator TimerWarningRearmsOnRestartAndOnTheNextTurn()
        {
            SetSecondsLeft(10);
            session.Events.Pause();
            yield return null;
            Assert.That(PlayCount(BattleSoundId.Warning), Is.EqualTo(1));
            session.Restart();
            session.enabled = true;
            float until = Time.realtimeSinceStartup + 3;
            while (session.View.Phase != BattlePhase.Planning && Time.realtimeSinceStartup < until)
            {
                yield return null;
            }

            Assert.That(session.View.Phase, Is.EqualTo(BattlePhase.Planning));
            SetSecondsLeft(10);
            player.StopAll();
            yield return null;
            Assert.That(PlayCount(BattleSoundId.Warning), Is.EqualTo(2));
            session.enabled = true;
            session.Events.Resolve();
            session.Events.Resolve();
            until = Time.realtimeSinceStartup + 5;
            while ((session.Running || session.View.Phase != BattlePhase.Planning) && Time.realtimeSinceStartup < until)
            {
                yield return null;
            }

            Assert.That(session.View.Turn, Is.EqualTo(2));
            Assert.That(session.View.Phase, Is.EqualTo(BattlePhase.Planning));
            SetSecondsLeft(10);
            player.StopAll();
            yield return null;
            Assert.That(PlayCount(BattleSoundId.Warning), Is.EqualTo(3));
        }

        private void SetSecondsLeft(double seconds)
        {
            session.enabled = false;
            FieldInfo clock = typeof(BattleSession).GetField("clock", BindingFlags.Instance | BindingFlags.NonPublic);
            clock.SetValue(session, session.Match.Deadline - seconds);
        }

        private int PlayCount(BattleSoundId id)
        {
            FieldInfo field = typeof(LocalSoundPlayer).GetField("variants", BindingFlags.Instance | BindingFlags.NonPublic);
            Dictionary<BattleSoundId, int> counts = (Dictionary<BattleSoundId, int>)field.GetValue(player);
            return counts.TryGetValue(id, out int count) ? count : 0;
        }

        private AudioSource[] Playing()
        {
            return player.GetComponentsInChildren<AudioSource>().Where(source => source.clip != null).ToArray();
        }

        [UnityTest]
        public IEnumerator StealthMovementAddsOneActivationAndUiButtonsRespectDisabledState()
        {
            for (int step = 0; step < 3; step++)
            {
                session.Events.Cue(new BattleCue { Kind = CueKind.Move, ActorId = 2, SourceVisible = true, Label = "STEALTH MOVE" });
            }

            Assert.That(Playing().Count(source => source.clip.name.StartsWith("ShadeSkill")), Is.EqualTo(1));
            Assert.That(Playing().Count(source => source.clip.name.StartsWith("ShadeMove")), Is.EqualTo(1));
            player.StopAll();
            UnityEngine.UI.Button button = session.GetComponentsInChildren<LocalUiSoundButton>(true)
                .Select(sound => sound.GetComponent<UnityEngine.UI.Button>())
                .First(candidate => candidate.gameObject.activeInHierarchy && candidate.interactable);
            bool previous = button.interactable;
            button.interactable = false;
            button.OnPointerClick(new UnityEngine.EventSystems.PointerEventData(UnityEngine.EventSystems.EventSystem.current)
            {
                button = UnityEngine.EventSystems.PointerEventData.InputButton.Left
            });
            yield return null;
            Assert.That(Playing(), Is.Empty);
            button.interactable = previous;
        }
    }
}
