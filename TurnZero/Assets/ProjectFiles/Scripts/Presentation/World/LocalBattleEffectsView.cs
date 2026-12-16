using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace TurnZero
{
    public sealed class LocalBattleEffectsView : MonoBehaviour
    {
        [SerializeField]
        private LocalFieldMap map;

        private BattleSession session;
        private LocalActorsView actors;
        private BattleEffectLibrary library;
        private LocalBattleStateEffects stateEffects;
        private LocalBattleMatch renderedMatch;
        private int player = -1;
        private BattleCue currentAttack;
        private LocalActionFeedback currentFeedback;
        private readonly Dictionary<int, BattleUnit> attackUnits = new Dictionary<int, BattleUnit>();
        private readonly Dictionary<int, Vector3> attackPositions = new Dictionary<int, Vector3>();
        private readonly Dictionary<int, BattleStructure> attackStructures = new Dictionary<int, BattleStructure>();
        private readonly BattleBase[] attackBases = new BattleBase[GameDefinitions.PlayerCount];

        public void Bind(BattleSession value, LocalActorsView actorViews)
        {
            if (session != null)
            {
                session.Events.HitRequested -= Hit;
                session.Events.ImpactRequested -= Impact;
                session.Events.ActionPreviewRequested -= Preview;
            }

            Clear();
            session = value;
            actors = actorViews;
            library = value.Configuration.Effects;
            stateEffects = new LocalBattleStateEffects(this, map, actors, session);
            session.Events.HitRequested += Hit;
            session.Events.ImpactRequested += Impact;
            session.Events.ActionPreviewRequested += Preview;
        }

        public void Render(BattleView view)
        {
            if (renderedMatch != session.Match || player != view.Player)
            {
                Clear();
                renderedMatch = session.Match;
                player = view.Player;
            }

            if (library != null)
            {
                stateEffects.Render(view);
            }
        }

        public void Play(BattleCue cue)
        {
            if (library == null || session.IsFastForwarding)
            {
                return;
            }

            switch (cue.Kind)
            {
                case CueKind.Attack:
                case CueKind.Skill:
                    if (currentAttack != cue)
                    {
                        Preview(cue);
                    }

                    CaptureTargets(cue);
                    StartCoroutine(Attack(cue));
                    break;
                case CueKind.Move:
                    Movement(cue);
                    break;
                case CueKind.Portal:
                    StartCoroutine(Teleport(cue, session.Configuration.MoveSeconds));
                    break;
                case CueKind.Swap:
                    StartCoroutine(Swap(cue));
                    break;
                case CueKind.Revive:
                    StartCoroutine(Revive(cue));
                    break;
            }
        }

        public void Clear()
        {
            StopAllCoroutines();
            stateEffects?.Clear();
            currentAttack = null;
            currentFeedback = null;
            attackUnits.Clear();
            attackPositions.Clear();
            attackStructures.Clear();
            System.Array.Clear(attackBases, 0, attackBases.Length);
            foreach (LocalParticleEffect effect in GetComponentsInChildren<LocalParticleEffect>(true))
            {
                effect.Remove();
            }
        }

        private void Preview(BattleCue cue)
        {
            if (library == null || session.IsFastForwarding ||
                (cue.Kind != CueKind.Attack && cue.Kind != CueKind.Skill))
            {
                return;
            }

            if (currentFeedback != null)
            {
                currentFeedback.GetComponent<LocalParticleEffect>().Remove();
            }

            currentAttack = cue;
            currentFeedback = LocalActionFeedback.Attack(transform, map, session, cue);
        }

        internal LocalParticleEffect Spawn(GameObject prefab, Vector3 point, IEnumerable<GridCell> cells, float seconds = 1.2f)
        {
            if (session.IsFastForwarding && seconds >= 0)
            {
                return null;
            }

            return LocalParticleEffect.Spawn(prefab, transform, point, map, session, cells, seconds);
        }

        internal CharacterBattleEffects Character(int id)
        {
            if (id <= 0 || id >= GameDefinitions.FirstBaseId)
            {
                return null;
            }

            int slot = (id - 1) % GameDefinitions.CharactersPerTeam;
            return library.Characters[slot];
        }

        private IEnumerator Attack(BattleCue cue)
        {
            CharacterBattleEffects character = Character(cue.ActorId);
            bool skill = cue.Kind == CueKind.Skill;
            HashSet<GridCell> area = new HashSet<GridCell>(cue.VisibleCells ??
                BattleCombat.EffectArea(session.Rules, cue.Target, cue.Area));
            HashSet<GridCell> flight = new HashSet<GridCell>(session.View.Visible);
            flight.UnionWith(area);
            if (cue.SourceVisible)
            {
                flight.Add(cue.Source);
            }

            float duration = session.Configuration.ActionSeconds * 0.5f;
            Vector3 source = map.Position(cue.Source) + Vector3.up * 1.2f;
            Vector3 target = map.Position(cue.Target) + Vector3.up * 0.35f;
            LocalParticleEffect projectile = null;
            if (character != null && cue.SourceVisible && !cue.Persistent)
            {
                LocalActorView actor = actors.FindActor(cue.ActorId);
                if (actor != null && actor.gameObject.activeSelf)
                {
                    source = actor.transform.position + Vector3.up * 1.2f;
                }

                Spawn(skill ? character.SkillMuzzle : character.Muzzle, source, flight, 0.6f);
                projectile = Spawn(skill ? character.SkillProjectile : character.Projectile, source, flight, duration + 0.05f);
            }

            float started = Time.unscaledTime;
            while (!session.IsFastForwarding && Time.unscaledTime - started < duration)
            {
                float elapsed = Time.unscaledTime - started;
                if (projectile != null)
                {
                    float progress = Mathf.Clamp01(elapsed / Mathf.Max(0.001f, duration));
                    Vector3 point = Vector3.Lerp(source, target, progress);
                    if (skill && cue.ActorId > 0 &&
                        session.Rules.Characters[(cue.ActorId - 1) % GameDefinitions.CharactersPerTeam].SkillEffect == SkillEffect.BurningGround)
                    {
                        point.y += Mathf.Sin(progress * Mathf.PI) * 1.4f;
                    }

                    projectile.transform.position = point;
                    Vector3 direction = target - source;
                    if (direction.sqrMagnitude > 0.001f)
                    {
                        projectile.transform.rotation = Quaternion.LookRotation(direction);
                    }
                }

                yield return null;
            }

            if (projectile != null)
            {
                projectile.Remove();
            }
        }

        private void Impact(BattleCue cue, int visibleDamage)
        {
            if (library == null || session.IsFastForwarding)
            {
                return;
            }

            if (currentAttack == cue)
            {
                currentFeedback?.Impact(map, session, cue,
                    session.Configuration.ActionSeconds * 0.5f + session.Configuration.ResultHoldSeconds);
            }
            CharacterBattleEffects character = Character(cue.ActorId);
            bool skill = cue.Kind == CueKind.Skill;
            HashSet<GridCell> area = new HashSet<GridCell>(cue.VisibleCells ??
                BattleCombat.EffectArea(session.Rules, cue.Target, cue.Area));
            GameObject impact = cue.Persistent ? library.FirePulse : character == null
                ? library.GenericImpact : skill ? character.SkillImpact : character.Impact;
            if (area.Contains(cue.Target))
            {
                Spawn(impact, map.Position(cue.Target) + Vector3.up * 0.35f, area);
            }

            // The exact floor overlay replaces costly per-tile particle bursts.
        }

        private void Movement(BattleCue cue)
        {
            CharacterBattleEffects character = Character(cue.ActorId);
            LocalActorView actor = actors.FindActor(cue.ActorId);
            if (character == null || actor == null || !cue.SourceVisible || !actor.gameObject.activeSelf)
            {
                return;
            }

            HashSet<GridCell> cells = new HashSet<GridCell>(session.View.Visible) { cue.Source };
            if (cue.TargetVisible)
            {
                cells.Add(cue.Target);
            }

            LocalParticleEffect dust = Spawn(character.Movement, actor.transform.position + Vector3.up * 0.05f,
                cells, session.Configuration.MoveSeconds);
            dust?.Follow(actor.transform, Vector3.up * 0.05f);
        }

        private IEnumerator Teleport(BattleCue cue, float seconds)
        {
            if (cue.SourceVisible)
            {
                Spawn(library.TeleportDeparture, map.Position(cue.Source) + Vector3.up * 0.3f,
                    new[] { cue.Source }, seconds);
            }

            yield return Delay(seconds * 0.5f);
            if (cue.TargetVisible)
            {
                Spawn(library.TeleportArrival, map.Position(cue.Target) + Vector3.up * 0.3f,
                    new[] { cue.Target }, seconds * 0.5f + 0.3f);
            }
        }

        private IEnumerator Swap(BattleCue cue)
        {
            foreach (KeyValuePair<int, GridCell> position in cue.Positions)
            {
                BattleUnit unit = session.View.FindUnit(position.Key);
                if (unit != null)
                {
                    Spawn(library.TeleportDeparture, map.Position(unit.Cell) + Vector3.up * 0.3f,
                        new[] { unit.Cell });
                }
            }

            yield return Delay(session.Configuration.ActionSeconds * 0.5f);
            foreach (GridCell cell in cue.Positions.Values)
            {
                Spawn(library.TeleportArrival, map.Position(cell) + Vector3.up * 0.3f, new[] { cell });
            }
        }

        private IEnumerator Revive(BattleCue cue)
        {
            yield return Delay(session.Configuration.ActionSeconds);
            CharacterBattleEffects character = Character(cue.ActorId);
            if (character != null && cue.TargetVisible)
            {
                Spawn(character.Revive, map.Position(cue.Target), new[] { cue.Target }, 1.1f);
            }
        }

        private void Hit(BattleCue cue)
        {
            if (library == null || session.IsFastForwarding)
            {
                return;
            }

            if (currentAttack != cue)
            {
                CaptureTargets(cue);
            }

            foreach (KeyValuePair<int, int> damage in cue.UnitDamage)
            {
                if (damage.Value <= 0)
                {
                    continue;
                }

                bool known = attackUnits.TryGetValue(damage.Key, out BattleUnit unit);
                unit ??= session.View.FindUnit(damage.Key);
                if (unit == null || known && unit.Health <= 0)
                {
                    continue;
                }

                LocalActorView actor = actors.FindActor(unit.Id);
                Vector3 point = known ? attackPositions[unit.Id] :
                    actor != null && actor.gameObject.activeSelf ? actor.transform.position : map.Position(unit.Cell);
                Spawn(library.MetalHit, point + Vector3.up * 0.8f, new[] { unit.Cell }, 0.8f);
                actor?.FlashHit();
                LocalActionFeedback.Damage(transform, session, point,
                    known ? Mathf.Min(unit.Health, damage.Value) : damage.Value);
            }

            foreach (KeyValuePair<int, int> damage in cue.StructureDamage)
            {
                if (damage.Value <= 0)
                {
                    continue;
                }

                bool known = attackStructures.TryGetValue(damage.Key, out BattleStructure structure);
                if (!known)
                {
                    structure = session.View.Structures.Find(item => item.Id == damage.Key &&
                        (item.Owner == session.Player || session.View.Visible.Contains(item.Cell) || session.RevealAll));
                }

                if (structure != null)
                {
                    Spawn(library.MetalHit, map.Position(structure.Cell) + Vector3.up * 0.6f, new[] { structure.Cell }, 0.8f);
                    LocalActionFeedback.Damage(transform, session, map.Position(structure.Cell),
                        known ? Mathf.Min(structure.Health, damage.Value) : damage.Value);
                }
            }

            for (int owner = 0; owner < GameDefinitions.PlayerCount; owner++)
            {
                BattleBase home = attackBases[owner];
                bool known = home != null;
                if (!known && owner != session.Player && session.View.EnemyBaseVisible)
                {
                    home = session.View.EnemyBase;
                }

                if (cue.BaseDamage[owner] > 0 && home != null)
                {
                    Spawn(library.MetalHit, map.Position(home.Cell) + Vector3.up, new[] { home.Cell }, 0.8f);
                    LocalActionFeedback.Damage(transform, session, map.Position(home.Cell),
                        known ? Mathf.Min(home.Health, cue.BaseDamage[owner]) : cue.BaseDamage[owner]);
                }
            }
        }

        private void CaptureTargets(BattleCue cue)
        {
            currentAttack = cue;
            attackUnits.Clear();
            attackPositions.Clear();
            attackStructures.Clear();
            BattleView view = session.View;
            foreach (BattleUnit unit in view.Units)
            {
                attackUnits[unit.Id] = unit.Copy();
                LocalActorView actor = actors.FindActor(unit.Id);
                attackPositions[unit.Id] = actor != null && actor.gameObject.activeSelf
                    ? actor.transform.position : map.Position(unit.Cell);
            }

            foreach (BattleStructure structure in view.Structures)
            {
                if (structure.Owner == view.Player || view.Visible.Contains(structure.Cell) || session.RevealAll)
                {
                    attackStructures[structure.Id] = structure.Copy();
                }
            }

            attackBases[view.Player] = view.OwnBase?.Copy();
            attackBases[1 - view.Player] = view.EnemyBaseVisible || session.RevealAll ? view.EnemyBase?.Copy() : null;
        }

        private IEnumerator Delay(float seconds)
        {
            float until = Time.unscaledTime + seconds;
            while (!session.IsFastForwarding && Time.unscaledTime < until)
            {
                yield return null;
            }
        }

        private void OnDestroy()
        {
            if (session != null)
            {
                session.Events.HitRequested -= Hit;
                session.Events.ImpactRequested -= Impact;
                session.Events.ActionPreviewRequested -= Preview;
            }
        }
    }
}
