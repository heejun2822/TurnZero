using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace TurnZero.Tests
{
    public sealed class BattleParticleEffectsTests
    {
        private BattleSession session;
        private BattleConfiguration configuration;
        private LocalBattleEffectsView effects;
        private LocalActorsView actors;
        private LocalFieldMap map;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            yield return SceneManager.LoadSceneAsync(GameDefinitions.LocalBattleScenePath);
            session = Object.FindAnyObjectByType<BattleSession>();
            configuration = Object.Instantiate(session.Configuration);
            configuration.TurnStartSeconds = 0;
            configuration.PlanningSeconds = 120;
            configuration.ActionSeconds = 0.16f;
            session.Initialize(configuration, new LocalMatchSetup
            {
                MapIndex = System.Array.FindIndex(configuration.Fields, field => field.DisplayName == "Courtyard")
            });
            session.Events.AutoDeploy();
            yield return null;
            session.Events.Pause();
            effects = session.GetComponentInChildren<LocalBattleEffectsView>();
            actors = session.GetComponentInChildren<LocalActorsView>();
            map = session.GetComponentInChildren<LocalFieldMap>();
            Assert.That(configuration.Effects, Is.Not.Null);
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            Object.Destroy(session.gameObject);
            Object.Destroy(configuration);
            yield return null;
        }

        [UnityTest]
        public IEnumerator HiddenSourceHasNoProjectileAndOnlyItsPublishedImpactCellIsRendered()
        {
            GridCell cell = session.View.FindUnit(1).Cell;
            BattleCue cue = new BattleCue
            {
                Kind = CueKind.Skill,
                ActorId = 0,
                Owner = 1,
                Target = cell,
                Source = cell,
                Area = 3,
                VisibleCells = new System.Collections.Generic.List<GridCell> { cell }
            };
            session.Events.Cue(cue);
            yield return new WaitForSecondsRealtime(0.12f);
            session.Events.Impact(cue, 0);
            LocalParticleEffect[] transient = effects.GetComponentsInChildren<LocalParticleEffect>()
                .Where(effect => effect.name.StartsWith(configuration.Effects.GenericImpact.name)).ToArray();
            Assert.That(transient.Length, Is.EqualTo(1));
            Assert.That(effects.GetComponentsInChildren<LocalParticleEffect>().Any(effect => effect.name.Contains("projectile")), Is.False);
            MaterialPropertyBlock properties = new MaterialPropertyBlock();
            transient[0].GetComponentInChildren<ParticleSystemRenderer>().GetPropertyBlock(properties);
            Assert.That(properties.GetFloat("_MaskEnabled"), Is.EqualTo(1));
            Texture2D mask = (Texture2D)properties.GetTexture("_VisibilityMask");
            Assert.That(mask.GetPixels32().Count(pixel => pixel.r > 0), Is.EqualTo(1));
        }

        [UnityTest]
        public IEnumerator ShotTravelsBeforeItsImpactAndMetalHitsOnlyFollowTheHitEvent()
        {
            GridCell cell = session.View.FindUnit(1).Cell;
            BattleCue cue = new BattleCue
            {
                Kind = CueKind.Attack,
                ActorId = 1,
                Owner = 0,
                SourceVisible = true,
                Source = cell,
                Target = new GridCell(cell.X, cell.Y + 1),
                VisibleCells = new System.Collections.Generic.List<GridCell> { new GridCell(cell.X, cell.Y + 1) }
            };
            session.Events.Cue(cue);
            Assert.That(Has("Cannon projectile"), Is.True);
            Assert.That(effects.GetComponentsInChildren<LineRenderer>().Any(line =>
                line.name == "Attack direction" || line.name == "Direction arrow"), Is.False);
            Assert.That(effects.GetComponentsInChildren<TMPro.TMP_Text>(), Is.Empty);
            TrailRenderer trail = effects.GetComponentsInChildren<TrailRenderer>().Single();
            MaterialPropertyBlock properties = new MaterialPropertyBlock();
            trail.GetPropertyBlock(properties);
            Assert.That(properties.GetFloat("_MaskEnabled"), Is.EqualTo(1));
            Assert.That(Has("Cannon impact"), Is.False);
            Assert.That(Has("Metal hit"), Is.False);
            yield return new WaitForSecondsRealtime(0.12f);
            Assert.That(Has("Cannon projectile"), Is.False);
            Assert.That(Has("Cannon impact"), Is.False);
            session.Events.Impact(cue, 0);
            Assert.That(Has("Cannon impact"), Is.True);
            cue.UnitDamage[1] = 1;
            session.Events.Hit(cue);
            Assert.That(Has("Metal hit"), Is.True);
        }

        [UnityTest]
        public IEnumerator RootPendingAndActiveAreDifferentAndCloakDoesNotAnimateTheLastSeenGhost()
        {
            BattleView view = session.View;
            BattleUnit unit = view.FindUnit(1);
            unit.Effects.Add(new StatusEffect { Kind = StatusEffectKind.Root, StartTurn = view.Turn + 1, ExpiresTurn = view.Turn + 1 });
            effects.Render(view);
            Assert.That(Has("Root pending"), Is.True);
            Assert.That(Has("Root active"), Is.False);
            view.Turn++;
            effects.Render(view);
            Assert.That(Has("Root active"), Is.True);
            unit.Effects.Clear();
            BattleStatusEffects.Apply(unit, GameDefinitions.Stealth, view.Turn, unit.Id);
            actors.Render(view);
            MaterialPropertyBlock properties = new MaterialPropertyBlock();
            Renderer body = actors.FindActor(1).GetComponentsInChildren<Renderer>()
                .First(renderer => renderer.sharedMaterial != null && renderer.sharedMaterial.HasProperty("_Cloak"));
            body.GetPropertyBlock(properties);
            Assert.That(properties.GetFloat("_Cloak"), Is.EqualTo(1));
            unit.Effects.Clear();
            actors.Render(view);
            body.GetPropertyBlock(properties);
            Assert.That(properties.GetFloat("_Cloak"), Is.EqualTo(0));
            effects.Render(view);
            yield return null;
            Assert.That(Has("Root pending"), Is.False);
            Assert.That(Has("Root active"), Is.False);
        }

        [UnityTest]
        public IEnumerator FireAndPortalLoopsFollowStateAndRepeatedRefreshDoesNotRepeatCompletion()
        {
            BattleView view = session.View;
            GridCell cell = view.FindUnit(1).Cell;
            view.Fires.Add(new FireZone { Id = 1234, Owner = view.Player, Cell = cell, Area = 0 });
            BattleStructure portal = new BattleStructure
            {
                Id = 2345, Owner = view.Player, Cell = cell, Health = 5,
                Kind = StructureKind.PortalEntrance, ReadyTurn = view.Turn + 2
            };
            view.Structures.Add(portal);
            effects.Render(view);
            Assert.That(Has("Burning tile"), Is.True);
            Assert.That(Has("Portal construction"), Is.True);
            portal.Completed = true;
            effects.Render(view);
            int completions = Count("Structure activation");
            effects.Render(view);
            Assert.That(Count("Structure activation"), Is.EqualTo(completions));
            Assert.That(Has("Portal entrance active"), Is.True);
            view.Fires.Clear();
            view.Structures.Clear();
            effects.Render(view);
            yield return null;
            Assert.That(Has("Burning tile"), Is.False);
            Assert.That(Has("Portal entrance active"), Is.False);
        }

        [UnityTest]
        public IEnumerator CyberpunkPortalEffectsFollowConstructionVisibilityAndMapRestore()
        {
            session.Initialize(configuration, new LocalMatchSetup
            {
                MapIndex = System.Array.FindIndex(configuration.Fields, field => field.DisplayName == "Cyberpunk Depot")
            });
            session.Events.AutoDeploy();
            yield return null;
            session.Events.Pause();
            FieldAppearance appearance = session.Field.Appearance;
            BattleView view = session.View;
            GridCell cell = view.FindUnit(1).Cell;
            BattleStructure entrance = new BattleStructure
            {
                Id = 8341, Owner = 0, Cell = cell, Health = 5,
                Kind = StructureKind.PortalEntrance, ReadyTurn = view.Turn + 2
            };
            BattleStructure exit = new BattleStructure
            {
                Id = 8342, Owner = 0, Cell = cell, Health = 5,
                Kind = StructureKind.PortalExit, Completed = true
            };
            view.Structures.Add(entrance);
            view.Structures.Add(exit);
            effects.Render(view);
            Assert.That(Has("Portal construction"), Is.True);
            Assert.That(effects.GetComponentsInChildren<LocalParticleEffect>().Any(effect =>
                effect.name.StartsWith(appearance.PortalExitEffect.name)), Is.True);
            entrance.Completed = true;
            effects.Render(view);
            effects.Render(view);
            LocalParticleEffect planar = effects.GetComponentsInChildren<LocalParticleEffect>().Single(effect =>
                effect.name.StartsWith(appearance.PortalEntranceEffect.name));
            Assert.That(Has("Portal construction"), Is.False);
            ParticleSystemRenderer renderer = planar.GetComponentInChildren<ParticleSystemRenderer>();
            MaterialPropertyBlock block = new MaterialPropertyBlock();
            renderer.GetPropertyBlock(block);
            Assert.That(block.GetFloat("_MaskEnabled"), Is.EqualTo(1));
            entrance.Owner = 1;
            exit.Owner = 1;
            view.Visible.Remove(cell);
            effects.Render(view);
            yield return null;
            Assert.That(effects.GetComponentsInChildren<LocalParticleEffect>().Any(effect =>
                effect.name.StartsWith(appearance.PortalEntranceEffect.name) ||
                effect.name.StartsWith(appearance.PortalExitEffect.name)), Is.False);

            session.Initialize(configuration, new LocalMatchSetup
            {
                MapIndex = System.Array.FindIndex(configuration.Fields, field => field.DisplayName == "Courtyard")
            });
            session.Events.AutoDeploy();
            yield return null;
            session.Events.Pause();
            view = session.View;
            view.Structures.Add(new BattleStructure
            {
                Id = 8343, Owner = 0, Cell = view.FindUnit(1).Cell, Health = 5,
                Kind = StructureKind.PortalEntrance, Completed = true
            });
            effects.Render(view);
            Assert.That(Has("Portal entrance active"), Is.True);
        }

        [UnityTest]
        public IEnumerator TeleportNeverInterpolatesThroughTheMapAndClearRemovesAllEffectInstances()
        {
            LocalActorView actor = actors.FindActor(1);
            Vector3 start = actor.transform.position;
            Vector3 target = start + Vector3.forward * 15;
            actor.TeleportTo(target, 0.2f);
            float until = Time.unscaledTime + 0.3f;
            while (Time.unscaledTime < until)
            {
                Assert.That(actor.transform.position == start || actor.transform.position == target, Is.True);
                yield return null;
            }

            Assert.That(actor.transform.position, Is.EqualTo(target));
            effects.Clear();
            yield return null;
            Assert.That(effects.GetComponentsInChildren<LocalParticleEffect>(true), Is.Empty);
        }

        private bool Has(string prefix)
        {
            return Count(prefix) > 0;
        }

        [UnityTest]
        public IEnumerator GeometricFootprintIgnoresFogAndWallsAndWaitsForActualImpact()
        {
            GridCell cell = session.View.FindUnit(1).Cell;
            GridCell adjacent = new GridCell(cell.X, cell.Y + 1);
            session.Rules.Walls = session.Rules.Walls.Concat(new[] { adjacent }).ToArray();
            session.View.Visible.Remove(adjacent);
            BattleCue cue = new BattleCue
            {
                Kind = CueKind.Attack,
                ActorId = 0,
                SourceVisible = false,
                Area = 1,
                Target = cell,
                VisibleCells = new System.Collections.Generic.List<GridCell> { cell, adjacent }
            };
            session.Events.PreviewAction(cue);
            LocalActionFeedback footprint = effects.GetComponentsInChildren<LocalActionFeedback>()
                .Single(feedback => feedback.name == "Attack footprint");
            Mesh mesh = footprint.GetComponent<MeshFilter>().sharedMesh;
            Assert.That(mesh.vertexCount, Is.EqualTo(4));
            Assert.That(mesh.vertices.All(point => map.WorldToCell(point) == cell), Is.True);
            Assert.That(footprint.GetComponent<Renderer>().sharedMaterial.GetFloat("_Pattern"),
                Is.EqualTo((float)FieldIndicatorKind.Target));
            Assert.That(effects.GetComponentsInChildren<ParticleSystem>().Any(system => system.name.Contains("projectile")), Is.False);
            session.Events.Cue(cue);
            Assert.That(footprint.GetComponent<MeshFilter>().sharedMesh.vertexCount, Is.EqualTo(4));
            yield return new WaitForSecondsRealtime(configuration.ActionSeconds + configuration.ResultHoldSeconds + 0.2f);
            Assert.That(footprint != null && footprint.isActiveAndEnabled, Is.True);
            session.Events.Impact(cue, 0);
            mesh = footprint.GetComponent<MeshFilter>().sharedMesh;
            Assert.That(mesh.vertexCount, Is.EqualTo(20));
            Assert.That(footprint.GetComponent<Renderer>().sharedMaterial.GetFloat("_Pattern"),
                Is.EqualTo((float)FieldIndicatorKind.Effect));
            Assert.That(mesh.uv2.Count(point => point.x == 1), Is.EqualTo(4));
            foreach (LineRenderer boundary in footprint.GetComponentsInChildren<LineRenderer>())
            {
                MaterialPropertyBlock pattern = new MaterialPropertyBlock();
                boundary.GetPropertyBlock(pattern);
                Assert.That(pattern.GetFloat("_Pattern"), Is.EqualTo((float)FieldIndicatorKind.Stroke));
                Assert.That(pattern.GetFloat("_CentreFromMesh"), Is.Zero);
                Assert.That(pattern.GetFloat("_MaskEnabled"), Is.EqualTo(1));
            }
            Assert.That(mesh.vertices.Any(point => map.WorldToCell(point) == adjacent), Is.True);
            Assert.That(mesh.vertices.All(point => cell.Distance(map.WorldToCell(point)) <= 1), Is.True);
            Assert.That(footprint.GetComponent<MeshRenderer>().sharedMaterial.GetFloat("_ZTest"),
                Is.EqualTo((float)UnityEngine.Rendering.CompareFunction.Always));
            Assert.That(footprint.GetComponentsInChildren<LineRenderer>().Any(line => line.name == "Attack direction"), Is.False);
            Assert.That(footprint.GetComponentInChildren<TMPro.TMP_Text>(), Is.Null);
            Assert.That(effects.GetComponentsInChildren<TMPro.TMP_Text>(), Is.Empty);
            effects.Clear();
            yield return null;
            Assert.That(effects.GetComponentsInChildren<LocalActionFeedback>(), Is.Empty);
        }

        [UnityTest]
        public IEnumerator HitResultsWaitForTheHitEventAndSurviveAUnitsDisappearanceOnLethalDamage()
        {
            BattleView view = session.View;
            BattleUnit unit = view.FindUnit(1);
            int health = unit.Health;
            BattleCue cue = new BattleCue
            {
                Kind = CueKind.Attack,
                ActorId = 1,
                SourceVisible = true,
                Source = unit.Cell,
                Target = unit.Cell,
                VisibleCells = new System.Collections.Generic.List<GridCell> { unit.Cell }
            };
            cue.UnitDamage[unit.Id] = health + 5;
            session.Events.Cue(cue);
            Assert.That(effects.GetComponentsInChildren<TMPro.TMP_Text>().Any(text => text.text.Contains("DEFEATED")), Is.False);
            yield return new WaitForSecondsRealtime(0.12f);
            unit.Health = 0;
            actors.Render(view);
            Assert.That(actors.FindActor(unit.Id).gameObject.activeSelf, Is.False);
            session.Events.Impact(cue, health);
            session.Events.Hit(cue);
            Assert.That(effects.GetComponentsInChildren<TMPro.TMP_Text>().Single().text, Is.EqualTo($"-{health}"));
            Assert.That(Has("Metal hit"), Is.True);
        }

        [UnityTest]
        public IEnumerator NewlyObservedHitShowsOnlyItsPublishedDamageNumber()
        {
            BattleView view = session.View;
            BattleUnit own = view.FindUnit(1);
            BattleCue cue = new BattleCue
            {
                Kind = CueKind.Attack,
                ActorId = 1,
                SourceVisible = true,
                Source = own.Cell,
                Target = own.Cell,
                VisibleCells = new System.Collections.Generic.List<GridCell> { own.Cell }
            };
            cue.UnitDamage[6] = 3;
            session.Events.Cue(cue);
            yield return new WaitForSecondsRealtime(0.12f);
            BattleUnit enemy = own.Copy();
            enemy.Id = 6;
            enemy.Owner = 1;
            enemy.Health = 2;
            view.Units.Add(enemy);
            actors.Render(view);
            session.Events.Impact(cue, 3);
            session.Events.Hit(cue);
            Assert.That(effects.GetComponentsInChildren<TMPro.TMP_Text>().Single().text, Is.EqualTo("-3"));
            Assert.That(effects.GetComponentsInChildren<TMPro.TMP_Text>().Single().font.name, Is.EqualTo("Pretendard-Bold SDF"));
        }

        [UnityTest]
        public IEnumerator StackedTargetsHaveSeparateReadableResultLabels()
        {
            BattleView view = session.View;
            BattleUnit first = view.FindUnit(1);
            BattleUnit second = view.FindUnit(2);
            second.Cell = first.Cell;
            actors.Render(view);
            BattleCue cue = new BattleCue
            {
                Kind = CueKind.Attack,
                Target = first.Cell,
                VisibleCells = new System.Collections.Generic.List<GridCell> { first.Cell }
            };
            cue.UnitDamage[first.Id] = 1;
            cue.UnitDamage[second.Id] = 1;
            session.Events.Cue(cue);
            session.Events.Impact(cue, 2);
            session.Events.Hit(cue);
            yield return null;
            yield return null;
            TMPro.TMP_Text[] results = effects.GetComponentsInChildren<LocalActionFeedback>()
                .Where(feedback => feedback.name == "Damage number")
                .Select(feedback => feedback.GetComponentInChildren<TMPro.TMP_Text>()).ToArray();
            Assert.That(results.Length, Is.EqualTo(2));
            Rect[] rectangles = results.Select(text =>
            {
                Vector3 a = Camera.main.WorldToScreenPoint(text.transform.TransformPoint(text.textBounds.min));
                Vector3 b = Camera.main.WorldToScreenPoint(text.transform.TransformPoint(text.textBounds.max));
                return Rect.MinMaxRect(a.x, a.y, b.x, b.y);
            }).ToArray();
            Assert.That(rectangles[0].Overlaps(rectangles[1]), Is.False, "Stacked targets need separate damage numbers.");
        }

        [UnityTest]
        public IEnumerator AttackFootprintClipsOnlyAtTheFieldBoundary()
        {
            BattleCue cue = new BattleCue
            {
                Kind = CueKind.Attack,
                Target = new GridCell(0, 0),
                Area = 1,
                VisibleCells = new System.Collections.Generic.List<GridCell> { new GridCell(0, 0) }
            };
            session.Events.Cue(cue);
            session.Events.Impact(cue, 0);
            LocalActionFeedback footprint = effects.GetComponentsInChildren<LocalActionFeedback>()
                .Single(feedback => feedback.name == "Attack footprint");
            Mesh mesh = footprint.GetComponent<MeshFilter>().sharedMesh;
            Assert.That(mesh.vertexCount, Is.EqualTo(12));
            Assert.That(mesh.vertices.All(point => session.Rules.Contains(map.WorldToCell(point))), Is.True);
            yield return null;
        }

        [UnityTest]
        public IEnumerator ConfirmedDeathBurstsOnceAndAHiddenEnemyDeathDoesNotPublishItsOldPosition()
        {
            BattleView view = session.View;
            BattleUnit own = view.FindUnit(1);
            BattleUnit enemy = own.Copy();
            enemy.Id = 6;
            enemy.Owner = 1;
            view.Units.Add(enemy);
            actors.Render(view);
            effects.Render(view);
            view.Units.Remove(enemy);
            view.Visible.Remove(enemy.Cell);
            enemy.Health = 0;
            view.KnownEnemies.Add(new UnitObservation { Unit = enemy });
            actors.Render(view);
            effects.Render(view);
            Assert.That(Has("Vanguard shutdown"), Is.False);
            Assert.That(actors.GetComponentsInChildren<LocalActorAnimation>().Any(animation => animation.IsDying), Is.False);

            own.Health = 0;
            own.DefeatPending = false;
            actors.Render(view);
            effects.Render(view);
            Assert.That(Count("Vanguard shutdown"), Is.EqualTo(1));
            effects.Render(view);
            Assert.That(Count("Vanguard shutdown"), Is.EqualTo(1));
            yield return null;
        }

        [UnityTest]
        public IEnumerator SwitchingTheViewingPlayerDoesNotReplayConstructionAndHiddenDevicesHaveNoLiveLoop()
        {
            BattleView view = session.View;
            GridCell cell = view.FindUnit(1).Cell;
            view.Structures.Add(new BattleStructure
            {
                Id = 3456,
                Owner = view.Player,
                Cell = cell,
                Health = 3,
                Kind = StructureKind.Beacon,
                Completed = true
            });
            effects.Render(view);
            Assert.That(Has("Sensor scan"), Is.True);
            effects.Clear();
            effects.Render(view);
            Assert.That(Has("Structure activation"), Is.False);
            view.Player = 1;
            view.Visible.Remove(cell);
            effects.Render(view);
            yield return null;
            Assert.That(Has("Sensor scan"), Is.False);
            Assert.That(Has("Structure activation"), Is.False);
        }

        private int Count(string prefix)
        {
            return effects.GetComponentsInChildren<LocalParticleEffect>().Count(effect => effect.name.StartsWith(prefix.Replace(' ', '-')));
        }
    }
}
