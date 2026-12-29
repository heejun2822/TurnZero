using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace TurnZero
{
    public sealed class LocalActorsView : MonoBehaviour
    {
        [SerializeField]
        private LocalFieldMap map;
        [SerializeField]
        private LocalActorView[] actors;
        [SerializeField]
        private LocalActorView[] ghosts;

        private BattleSession session;

        public void Bind(BattleSession value, Camera camera)
        {
            session = value;

            foreach (LocalActorView actor in actors)
            {
                actor.Bind(camera);
            }

            foreach (LocalActorView ghost in ghosts)
            {
                ghost.Bind(camera);
            }

            LocalActorStatusLayout layout = GetComponent<LocalActorStatusLayout>();
            if (layout == null)
            {
                layout = gameObject.AddComponent<LocalActorStatusLayout>();
            }

            layout.Bind(camera, GetComponentsInChildren<LocalActorHealthView>(true));
        }

        public void Render(BattleView view)
        {
            GameRules rules = session.Rules;
            GameObject baseModel = session.Field.Appearance?.BaseModel;
            if (baseModel == null)
            {
                baseModel = session.Configuration.BaseModel;
            }

            foreach (LocalActorView actor in actors.Concat(ghosts))
            {
                actor.EnsureModel(actor.EntityId >= GameDefinitions.FirstBaseId
                    ? baseModel
                    : session.Configuration.Characters[(actor.EntityId - 1) % GameDefinitions.CharactersPerTeam].Model);
            }

            foreach (LocalActorView actor in actors)
            {
                if (actor.EntityId >= GameDefinitions.FirstBaseId)
                {
                    int owner = actor.EntityId - GameDefinitions.FirstBaseId;
                    BattleBase home = owner == view.Player ? view.OwnBase : view.EnemyBase;

                    bool visible = home != null && home.Placed && home.Health > 0;

                    actor.Render(
                        visible,
                        home?.Cell ?? default,
                        visible ? map.Position(home.Cell) : Vector3.zero,
                        home == null ? "" : GameText.Get("ui.base", owner + 1, home.Health, rules.BaseHealth),
                        LocalBattleWorld.Team(owner == view.Player ? 0 : 1),
                        false,
                        owner != view.Player && !view.EnemyBaseVisible);
                    continue;
                }

                BattleUnit unit = view.FindUnit(actor.EntityId);
                bool defeated = unit != null && unit.Placed && !unit.Alive ||
                    unit == null && (view.FindKnownEnemy(actor.EntityId)?.Unit?.Health ?? 1) <= 0;

                if (unit != null && !unit.Alive)
                {
                    unit = null;
                }
                Vector3 offset = Vector3.zero;

                if (unit != null)
                {
                    int index = 0;
                    int stackCount = 0;

                    foreach (BattleUnit other in view.Units)
                    {
                        if (!other.Alive || other.Cell != unit.Cell)
                        {
                            continue;
                        }

                        stackCount++;

                        if (other.Id < unit.Id)
                        {
                            index++;
                        }

                    }

                    if (stackCount > 1)
                    {
                        int columns = Mathf.CeilToInt(Mathf.Sqrt(stackCount));
                        int rows = Mathf.CeilToInt((float)stackCount / columns);
                        float spacing = map.Spacing / columns;
                        offset = new Vector3(
                            (index % columns - (columns - 1) * 0.5f) * spacing,
                            0,
                            (index / columns - (rows - 1) * 0.5f) * spacing);
                    }
                }

                bool stealth = unit != null && BattleStatusEffects.Has(unit, StatusEffectKind.Stealth, view.Turn);
                string status = unit != null && unit.Rooted(view.Turn) ? GameText.Get("ui.status.root") : "";
                if (stealth)
                {
                    status += (status.Length > 0 ? "\n" : "") + GameText.Get("ui.status.stealth");
                }

                actor.Render(
                    unit != null,
                    unit?.Cell ?? default,
                    unit == null ? Vector3.zero : map.Position(unit.Cell) + offset,
                    status,
                    LocalBattleWorld.Team(unit != null && unit.Owner == view.Player ? 0 : 1),
                    unit?.Id == session.SelectedId,
                    false,
                    true,
                    1,
                    defeated,
                    !session.IsFastForwarding &&
                        ((actor.EntityId - 1) / GameDefinitions.CharactersPerTeam == view.Player || view.Visible.Contains(actor.Cell)),
                    session.IsActorActing(actor.EntityId),
                    stealth,
                    session.Running && !session.IsFastForwarding &&
                        session.TryGetMovement(actor.EntityId, out BattleMovementSegment segment) && segment.ContinuesPath);
                actor.RenderHealth(unit?.Health ?? 0, unit == null ? 0 : rules.Characters[unit.Slot].Health,
                    unit != null && unit.Owner == view.Player ? LocalUiPalette.Ally : LocalUiPalette.Enemy,
                    unit == null ? 0 : session.PhaseHealthLost(unit.Id));
            }

            foreach (LocalActorView ghost in ghosts)
            {
                UnitObservation seen = view.FindLastSeen(ghost.EntityId);

                ghost.Render(
                    seen != null,
                    seen?.Unit.Cell ?? default,
                    seen == null ? Vector3.zero : map.Position(seen.Unit.Cell),
                    "",
                    seen == null ? Color.gray : LocalBattleWorld.Team(1),
                    seen?.Unit.Id == session.SelectedId,
                    true,
                    false);
                if (seen != null)
                {
                    int stackIndex = view.LastSeen.Count(other => other.Unit.Cell == seen.Unit.Cell && other.Unit.Id < seen.Unit.Id);
                    ghost.RenderMemory(view.Turn - seen.Turn, stackIndex);
                }
            }

        }

        internal LocalActorView LastSeenHit(Ray ray, float maxDistance)
        {
            LocalActorView closest = null;
            foreach (LocalActorView ghost in ghosts)
            {
                if (!ghost.isActiveAndEnabled)
                {
                    continue;
                }

                float distance = ghost.ModelHitDistance(ray);
                if (distance < maxDistance)
                {
                    closest = ghost;
                    maxDistance = distance;
                }
            }

            return closest;
        }

        public bool Play(BattleCue cue)
        {
            if ((cue.Kind == CueKind.Attack || cue.Kind == CueKind.Skill) && cue.SourceVisible && !cue.Persistent)
            {
                LocalActorView attacker = FindActor(cue.ActorId);
                if (attacker != null && attacker.gameObject.activeSelf)
                {
                    attacker.PlayAttack(map.Position(cue.Target), session.Configuration.ActionSeconds);
                }
            }

            if (cue.Kind == CueKind.Swap)
            {
                foreach (KeyValuePair<int, GridCell> position in cue.Positions)
                {
                    LocalActorView swapped = FindActor(position.Key);

                    if (swapped != null && swapped.gameObject.activeSelf)
                    {
                        swapped.TeleportTo(map.Position(position.Value), session.Configuration.ActionSeconds);
                    }
                }

                return true;
            }

            if (cue.Kind == CueKind.Move || cue.Kind == CueKind.Portal)
            {
                LocalActorView actor = FindActor(cue.ActorId);
                if (cue.Kind == CueKind.Move && session.IsFastForwarding)
                {
                    return true;
                }

                BattleMovementSegment movement = session.TryGetMovement(cue.ActorId, out BattleMovementSegment current)
                    ? current : new BattleMovementSegment(Time.unscaledTime, session.Configuration.MoveSeconds, true, false, default);
                GridCell observedCell = cue.SourceVisible ? cue.Source : cue.Target;
                Vector3 nextDirection = map.Position(new GridCell(observedCell.X + movement.NextDirection.X,
                    observedCell.Y + movement.NextDirection.Y)) - map.Position(observedCell);

                if (actor != null && cue.Kind == CueKind.Move && cue.SourceVisible != cue.TargetVisible &&
                    cue.BoundaryDirection.Distance(default) == 1)
                {
                    GridCell seen = cue.SourceVisible ? cue.Source : cue.Target;
                    Vector3 observed = map.Position(seen);
                    Vector3 direction = map.Position(new GridCell(seen.X + cue.BoundaryDirection.X, seen.Y + cue.BoundaryDirection.Y)) - observed;
                    bool entering = cue.TargetVisible;
                    Vector3 boundary = observed + direction * (entering ? -0.5f : 0.5f);
                    if (entering)
                    {
                        actor.Render(true, seen, boundary, "", LocalBattleWorld.Team(cue.Owner == session.Player ? 0 : 1),
                            actor.EntityId == session.SelectedId, acting: session.IsActorActing(actor.EntityId));
                        actor.RenderHealth(0, 0, LocalBattleWorld.Team(cue.Owner == session.Player ? 0 : 1));
                        foreach (LocalActorView ghost in ghosts)
                        {
                            if (ghost.EntityId == actor.EntityId)
                            {
                                ghost.gameObject.SetActive(false);
                            }
                        }
                    }

                    if (actor.gameObject.activeSelf)
                    {
                        actor.MoveAcrossVisibilityBoundary(boundary, observed, entering, movement, nextDirection);
                    }

                    return true;
                }

                if (actor != null && actor.gameObject.activeSelf)
                {
                    if (cue.Kind == CueKind.Portal)
                    {
                        actor.TeleportTo(map.Position(cue.Target), session.Configuration.MoveSeconds);
                    }
                    else
                    {
                        actor.MoveTo(map.Position(cue.Target), movement, nextDirection);
                    }
                }

                return true;
            }

            return false;
        }

        public LocalActorView FindActor(int id)
        {
            foreach (LocalActorView actor in actors)
            {
                if (actor.EntityId == id)
                {
                    return actor;
                }
            }

            return null;
        }
    }
}
