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
        }

        public void Render(BattleView view)
        {
            GameRules rules = session.Rules;

            if (view.Phase == BattlePhase.Setup)
            {
                foreach (LocalActorView actor in actors.Concat(ghosts))
                {
                    actor.EnsureModel(actor.EntityId >= GameDefinitions.FirstBaseId
                        ? session.Configuration.BaseModel
                        : session.Configuration.Characters[(actor.EntityId - 1) % GameDefinitions.CharactersPerTeam].Model);
                }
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
                        home == null ? "" : $"P{owner + 1} BASE\n{home.Health} / {rules.BaseHealth}",
                        LocalBattleWorld.Team(owner),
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

                int stackCount = 1;
                bool showLabel = true;

                if (unit != null)
                {
                    int index = 0;
                    bool selectedInStack = false;

                    stackCount = 0;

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

                        selectedInStack |= other.Id == session.SelectedId;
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
                        showLabel = unit.Id == session.SelectedId || !selectedInStack && index == 0;
                    }
                }

                bool stealth = unit != null && BattleStatusEffects.Has(unit, StatusEffectKind.Stealth, view.Turn);
                string text = unit == null
                    ? ""
                    : $"{unit.Slot + 1}  {unit.Health}/{rules.Characters[unit.Slot].Health}" + (unit.Rooted(view.Turn)
                    ? " ROOT"
                    : BattleStatusEffects.Has(unit, StatusEffectKind.Stealth, view.Turn) ? " HIDDEN" : "");

                if (stackCount > 1)
                {
                    text += $"\nSTACK {stackCount}";
                }

                actor.Render(
                    unit != null,
                    unit?.Cell ?? default,
                    unit == null ? Vector3.zero : map.Position(unit.Cell) + offset,
                    text,
                    LocalBattleWorld.Team(unit?.Owner ?? 0),
                    unit?.Id == session.SelectedId,
                    false,
                    showLabel,
                    1,
                    defeated,
                    !session.IsFastForwarding,
                    session.IsActorActing(actor.EntityId),
                    stealth);
                actor.RenderHealth(unit?.Health ?? 0, unit == null ? 0 : rules.Characters[unit.Slot].Health,
                    unit != null && unit.Owner == view.Player ? new Color(0.1f, 0.83f, 0.83f) : new Color(0.95f, 0.32f, 0.33f));
            }

            foreach (LocalActorView ghost in ghosts)
            {
                UnitObservation seen = view.FindLastSeen(ghost.EntityId);

                ghost.Render(
                    seen != null,
                    seen?.Unit.Cell ?? default,
                    seen == null ? Vector3.zero : map.Position(seen.Unit.Cell),
                    seen == null
                    ? ""
                    : $"{rules.Characters[seen.Unit.Slot].Name}\n{view.Turn - seen.Turn} T AGO / {seen.Unit.Health} HP",
                    seen == null ? Color.gray : LocalBattleWorld.Team(seen.Unit.Owner),
                    seen?.Unit.Id == session.SelectedId,
                    true);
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

                if (actor != null && actor.gameObject.activeSelf)
                {
                    if (cue.Kind == CueKind.Portal)
                    {
                        actor.TeleportTo(map.Position(cue.Target), session.Configuration.MoveSeconds);
                    }
                    else
                    {
                        actor.MoveTo(map.Position(cue.Target), session.Configuration.MoveSeconds);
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
