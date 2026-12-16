using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace TurnZero.Tests
{
    public sealed class MechPresentationTests
    {
        private LocalTestLocale localeScope;
        private BattleSession session;
        private BattleConfiguration configuration;
        private LocalActorsView actors;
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
            configuration.PlanningSeconds = 120;
            session.Initialize(configuration);
            session.Events.AutoDeploy();
            yield return null;
            Assert.That(session.Match.Phase, Is.EqualTo(BattlePhase.Planning));
            session.Events.Pause();
            actors = session.GetComponentInChildren<LocalActorsView>();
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
        public IEnumerator UnscaledWalkingAnimatesWithoutMovingTheRulesOrTheModelRoot()
        {
            LocalActorView actor = actors.FindActor(1);
            LocalActorAnimation animation = actor.GetComponentInChildren<LocalActorAnimation>();
            Animator body = animation.GetComponentsInChildren<Animator>().Single(animator => animator.HasState(0, Animator.StringToHash(GameDefinitions.ActorMoveState)));
            GridCell cell = session.Match.DebugSnapshot().Units.Find(unit => unit.Id == 1).Cell;
            Vector3 local = animation.transform.localPosition;
            Vector3 start = actor.transform.position;
            Time.timeScale = 0;
            actor.MoveTo(start + Vector3.right * 3, 0.3f);
            Assert.That(animation.IsMoving, Is.True);
            Assert.That(actor.transform.position, Is.EqualTo(start), "Movement must not consume time from before it started.");
            yield return new WaitForSecondsRealtime(0.12f);
            Assert.That(body.GetCurrentAnimatorStateInfo(0).IsName(GameDefinitions.ActorMoveState), Is.True);
            Assert.That(body.GetCurrentAnimatorStateInfo(0).normalizedTime, Is.GreaterThan(0));
            Assert.That(Vector3.Distance(start, actor.transform.position), Is.InRange(0.1f, 2.9f));
            Assert.That(animation.transform.localPosition, Is.EqualTo(local));
            Assert.That(session.Match.DebugSnapshot().Units.Find(unit => unit.Id == 1).Cell, Is.EqualTo(cell));
            yield return new WaitForSecondsRealtime(0.3f);
            Assert.That(animation.IsMoving, Is.False);
            Assert.That(actor.transform.position, Is.EqualTo(start + Vector3.right * 3));
        }

        [UnityTest]
        public IEnumerator OnlyAnObservedNewShotStartsTheWeaponAnimation()
        {
            LocalActorAnimation animation = actors.FindActor(1).GetComponentInChildren<LocalActorAnimation>();
            Animator weapon = animation.GetComponentsInChildren<Animator>().First(animator => animator.HasState(0, Animator.StringToHash(GameDefinitions.ActorAttackState)));
            GridCell source = session.Selected.Cell;
            BattleCue cue = new BattleCue { ActorId = 1, Owner = 0, Kind = CueKind.Attack, Source = source, Target = new GridCell(source.X, source.Y + 1) };
            session.Events.Cue(cue);
            Assert.That(weapon.GetCurrentAnimatorStateInfo(0).IsName(GameDefinitions.ActorAttackState), Is.False);
            cue.SourceVisible = true;
            session.Events.Cue(cue);
            Assert.That(weapon.GetCurrentAnimatorStateInfo(0).IsName(GameDefinitions.ActorAttackState), Is.True);
            animation.Idle();
            cue.Persistent = true;
            session.Events.Cue(cue);
            Assert.That(weapon.GetCurrentAnimatorStateInfo(0).IsName(GameDefinitions.ActorAttackState), Is.False);
            yield return null;
        }

        [UnityTest]
        public IEnumerator ReviveClearsWeaponPlaybackAndReturnsToNormalIdleSpeed()
        {
            LocalActorAnimation animation = actors.FindActor(1).GetComponentInChildren<LocalActorAnimation>();
            Animator body = animation.GetComponentsInChildren<Animator>().Single(animator => animator.HasState(0, Animator.StringToHash(GameDefinitions.ActorMoveState)));
            Animator weapon = animation.GetComponentsInChildren<Animator>().First(animator => animator.HasState(0, Animator.StringToHash(GameDefinitions.ActorAttackState)));
            Time.timeScale = 0;
            animation.Attack(Vector3.forward, 1);
            animation.Revive();
            Assert.That(weapon.GetCurrentAnimatorStateInfo(0).IsName(GameDefinitions.ActorIdleState), Is.True);
            yield return new WaitForSecondsRealtime(0.9f);
            Assert.That(body.GetCurrentAnimatorStateInfo(0).IsName(GameDefinitions.ActorIdleState), Is.True);
            Assert.That(body.speed, Is.EqualTo(1));
        }

        [UnityTest]
        public IEnumerator ReadabilityEffectsTurnOffForLastSeenModelsAndRestoreWhenObserved()
        {
            LocalActorView actor = actors.FindActor(1);
            Transform shadow = actor.transform.Find("Ground shadow");
            Renderer body = actor.transform.Find("Model").GetComponentsInChildren<Renderer>(true)
                .First(renderer => renderer.sharedMaterial.HasProperty("_Readability"));
            MaterialPropertyBlock properties = new MaterialPropertyBlock();
            Vector3 position = actor.transform.position;
            GridCell cell = actor.Cell;
            actor.Render(true, cell, position, "LAST SEEN", Color.gray, false, true);
            body.GetPropertyBlock(properties);
            Assert.That(properties.GetFloat("_Readability"), Is.Zero);
            Assert.That(shadow.gameObject.activeSelf, Is.False);
            Assert.That(body.shadowCastingMode, Is.EqualTo(UnityEngine.Rendering.ShadowCastingMode.Off));

            actor.Render(true, cell, position, "1", LocalBattleWorld.Team(0), false);
            body.GetPropertyBlock(properties);
            Assert.That(properties.GetFloat("_Readability"), Is.EqualTo(1));
            Assert.That(shadow.gameObject.activeInHierarchy, Is.True);
            Assert.That(body.shadowCastingMode, Is.EqualTo(UnityEngine.Rendering.ShadowCastingMode.On));
            actor.Render(false, cell, position, "", Color.gray, false);
            Assert.That(shadow.gameObject.activeInHierarchy, Is.False);
            actors.Render(session.View);
            yield return null;
            LogAssert.NoUnexpectedReceived();
        }

        [UnityTest]
        public IEnumerator AConfirmedDeathLeavesOnlyATemporaryNonInteractiveFall()
        {
            LocalActorView actor = actors.FindActor(1);
            BattleView view = session.View;
            view.FindUnit(1).Health = 0;
            view.FindUnit(1).DefeatPending = false;
            Time.timeScale = 0;
            actors.Render(view);
            Assert.That(actor.gameObject.activeSelf, Is.False);
            LocalActorAnimation corpse = actors.GetComponentsInChildren<LocalActorAnimation>().Single(animation => animation.IsDying);
            Assert.That(corpse.GetComponentsInChildren<Collider>(true).All(collider => !collider.enabled), Is.True);
            Animator body = corpse.GetComponentsInChildren<Animator>().First(animator => animator.runtimeAnimatorController.animationClips.Any(clip => clip.name.EndsWith(" Death")));
            yield return new WaitForSecondsRealtime(0.2f);
            Assert.That(body.GetCurrentAnimatorStateInfo(0).IsName(GameDefinitions.ActorDeathState), Is.True);
            Assert.That(body.GetCurrentAnimatorStateInfo(0).normalizedTime, Is.GreaterThan(0));
            yield return new WaitForSecondsRealtime(0.7f);
            Assert.That(corpse == null, Is.True);
        }
    }
}
