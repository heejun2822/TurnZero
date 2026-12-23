using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace TurnZero
{
    public sealed class BattlePlayback
    {
        private readonly BattleConfiguration configuration;
        private readonly BattleEvents events;
        private readonly HashSet<int> activeActors = new HashSet<int>();
        private readonly Dictionary<int, int> phaseHealthLoss = new Dictionary<int, int>();
        private readonly Dictionary<int, BattleMovementSegment> movements = new Dictionary<int, BattleMovementSegment>();
        private readonly List<BattleMovementTrace>[] movementHistory = { new List<BattleMovementTrace>(), new List<BattleMovementTrace>() };

        public MatchState Display { get; private set; }
        public int Revision { get; private set; }
        public int MovementRevision { get; private set; }
        public bool FastForward { get; set; }
        public int Phase { get; private set; } = -1;
        public bool PhaseStarting { get; private set; }

        public BattlePlayback(BattleConfiguration configuration, BattleEvents events)
        {
            this.configuration = configuration;
            this.events = events;
        }

        public void Reset()
        {
            Display = null;
            FastForward = false;
            Phase = -1;
            PhaseStarting = false;
            activeActors.Clear();
            phaseHealthLoss.Clear();
            movements.Clear();
            ClearMovementHistory();
            Revision++;
        }

        public IReadOnlyList<BattleMovementTrace> MovementHistory(int player)
        {
            return movementHistory[player];
        }

        public bool IsActorActive(int id)
        {
            return !FastForward && activeActors.Contains(id);
        }

        public bool TryGetMovement(int id, out BattleMovementSegment segment)
        {
            return movements.TryGetValue(id, out segment);
        }

        public int PhaseHealthLost(int id)
        {
            return phaseHealthLoss.TryGetValue(id, out int damage) ? damage : 0;
        }

        public static string PhaseTitle(int phase)
        {
            return PhaseMessage(phase).ToString();
        }

        private static LocalMessage PhaseMessage(int phase)
        {
            if (phase >= GameDefinitions.RevivePhase && phase <= GameDefinitions.LastActionPhase)
            {
                return new LocalMessage("message.phase", phase);
            }

            return new LocalMessage(phase == GameDefinitions.TurnWrapPhase ? "ui.turn_wrap" : "ui.resolving");
        }

        public IEnumerator Play(BattleTimeline timeline, GameRules rules, int player, bool revealAll, Action<LocalMessage> announce)
        {
            int movementStep = 0;
            bool movementFramed = false;
            float movementEndsAt = 0;
            bool movementClockRunning = false;
            ClearMovementHistory();

            phaseHealthLoss.Clear();

            for (int index = 0; index < timeline.Steps.Count; index++)
            {
                activeActors.Clear();
                ResolutionStep step = timeline.Steps[index];
                Display = step.ReplayStart();
                BattleCue[] cues = step.VisibleCues(rules, player, revealAll).ToArray();

                if (Phase != step.Phase && cues.Length > 0)
                {
                    Phase = step.Phase;
                    PhaseStarting = true;
                    movementStep = 0;
                    movementFramed = false;
                    announce(PhaseMessage(Phase));
                    Refresh();
                    yield return Delay(configuration.PhaseIntroSeconds);
                    PhaseStarting = false;
                }

                Refresh();

                if (step.SimultaneousMovement)
                {
                    if (cues.Length > 0)
                    {
                        foreach (BattleCue cue in cues)
                        {
                            ActivateActor(cue);
                        }

                        Refresh();
                        movementStep++;
                        announce(new LocalMessage("message.movement", PhaseMessage(Phase), movementStep, cues.Length));
                        if (!FastForward && !movementFramed)
                        {
                            movementFramed = FrameMovement(timeline, index, rules, player, revealAll, cues);
                            if (movementFramed)
                            {
                                yield return Delay(configuration.ActionLeadSeconds);
                            }
                        }

                        float startedAt = movementClockRunning ? movementEndsAt : Time.unscaledTime;
                        PrepareMovement(timeline, index, rules, player, revealAll, cues, startedAt);
                        movementEndsAt = startedAt + configuration.MoveSeconds;
                        movementClockRunning = true;
                        foreach (BattleCue cue in cues)
                        {
                            RecordHealthLoss(cue);
                            events.Cue(cue);
                        }

                        yield return DelayUntil(movementEndsAt);
                    }
                    else
                    {
                        movements.Clear();
                        movementClockRunning = false;
                    }
                }
                else
                {
                    movementFramed = false;
                    movements.Clear();
                    movementClockRunning = false;
                    foreach (BattleCue cue in cues)
                    {
                        activeActors.Clear();
                        ActivateActor(cue);
                        string actor = cue.ActorId > 0
                            ? $"P{cue.Owner + 1} #{(cue.ActorId - 1) % GameDefinitions.CharactersPerTeam + 1}"
                            : $"P{cue.Owner + 1}";
                        announce(new LocalMessage("message.action", actor, LocalContentText.Cue(rules, cue)));

                        if (cue.Kind == CueKind.Reward)
                        {
                            step.ApplyCue(Display, cue, rules);
                            Refresh();
                            events.Cue(cue);
                            yield return Delay(configuration.ResultHoldSeconds);
                            continue;
                        }

                        if (!FastForward)
                        {
                            events.PreviewAction(cue);
                            events.FocusAction(cue);
                        }

                        Refresh();
                        yield return Delay(configuration.ActionLeadSeconds);
                        events.Cue(cue);

                        bool attack = cue.Kind == CueKind.Attack || cue.Kind == CueKind.Skill;
                        yield return Delay(attack ? configuration.ActionSeconds * 0.5f : configuration.ActionSeconds);
                        int damage = VisibleDamage(Display, cue);
                        RecordHealthLoss(cue);
                        step.ApplyCue(Display, cue, rules);

                        if (attack)
                        {
                            announce(new LocalMessage(damage > 0 ? "message.hit" : "message.miss", actor, LocalContentText.Cue(rules, cue), damage));
                            Refresh();
                            events.Impact(cue, damage);

                            if (damage > 0)
                            {
                                events.Hit(cue);
                            }

                            yield return Delay(configuration.ActionSeconds * 0.5f);
                        }
                        else
                        {
                            Refresh();
                        }

                        yield return Delay(configuration.ResultHoldSeconds);
                    }

                    activeActors.Clear();
                }

                Display = step.After.Copy();
                Display.Phase = BattlePhase.Resolving;
                Display.Winner = BattleWinner.None;
                if (step.SimultaneousMovement)
                {
                    for (int viewer = 0; viewer < movementHistory.Length; viewer++)
                    {
                        IEnumerable<BattleCue> observed = viewer == player && !revealAll
                            ? cues : step.VisibleCues(rules, viewer, false);
                        foreach (BattleCue cue in observed)
                        {
                            movementHistory[viewer].Add(new BattleMovementTrace(cue));
                        }
                    }

                    MovementRevision++;
                }
                Refresh();

                if (Phase == step.Phase &&
                    (index == timeline.Steps.Count - 1 || timeline.Steps[index + 1].Phase != Phase))
                {
                    announce(new LocalMessage("message.phase_complete", PhaseMessage(Phase)));
                    Refresh();
                    yield return Delay(configuration.ResultHoldSeconds);
                    phaseHealthLoss.Clear();
                    Refresh();
                    movementClockRunning = false;
                    movements.Clear();
                }
            }

            activeActors.Clear();
            movements.Clear();
            Display = null;
            phaseHealthLoss.Clear();
            Phase = -1;
            PhaseStarting = false;
            Revision++;
        }

        private void ActivateActor(BattleCue cue)
        {
            bool arriving = cue.TargetVisible &&
                (cue.Kind == CueKind.Move || cue.Kind == CueKind.Portal || cue.Kind == CueKind.Revive);
            if (!cue.Persistent && cue.Kind != CueKind.Reward && cue.ActorId > 0 &&
                cue.ActorId < GameDefinitions.FirstBaseId && (cue.SourceVisible || arriving))
            {
                activeActors.Add(cue.ActorId);
            }
        }

        private void PrepareMovement(
            BattleTimeline timeline, int index, GameRules rules, int player, bool revealAll,
            BattleCue[] cues, float startedAt)
        {
            ResolutionStep step = timeline.Steps[index];
            BattleCue[] previous = index > 0 && timeline.Steps[index - 1].Phase == step.Phase &&
                timeline.Steps[index - 1].SimultaneousMovement
                ? timeline.Steps[index - 1].VisibleCues(rules, player, revealAll).ToArray() : Array.Empty<BattleCue>();
            BattleCue[] next = index + 1 < timeline.Steps.Count && timeline.Steps[index + 1].Phase == step.Phase &&
                timeline.Steps[index + 1].SimultaneousMovement
                ? timeline.Steps[index + 1].VisibleCues(rules, player, revealAll).ToArray() : Array.Empty<BattleCue>();
            HashSet<GridCell> visible = BattleVisibility.Vision(step.Before, rules, player);
            movements.Clear();
            foreach (BattleCue cue in cues)
            {
                if (cue.Kind != CueKind.Move)
                {
                    continue;
                }

                BattleCue before = Array.Find(previous, candidate => Connects(candidate, cue));
                BattleCue after = Array.Find(next, candidate => Connects(cue, candidate));
                GridCell direction = default;
                if (after != null && after.TargetVisible &&
                    (cue.Owner == player || revealAll || visible.Contains(after.Target)))
                {
                    direction = new GridCell(after.Target.X - after.Source.X, after.Target.Y - after.Source.Y);
                }

                movements[cue.ActorId] = new BattleMovementSegment(startedAt, configuration.MoveSeconds,
                    before == null, after != null, direction);
            }
        }

        private static bool Connects(BattleCue before, BattleCue after)
        {
            return before.Kind == CueKind.Move && after.Kind == CueKind.Move &&
                before.ActorId == after.ActorId && before.TargetVisible && after.SourceVisible &&
                before.Target == after.Source;
        }

        private bool FrameMovement(BattleTimeline timeline, int index, GameRules rules, int player, bool revealAll, BattleCue[] first)
        {
            BattleView initial = BattleVisibility.View(Display, rules, player, 0, revealAll);
            List<BattleCue> framing = new List<BattleCue>();

            for (int i = index; i < timeline.Steps.Count; i++)
            {
                ResolutionStep step = timeline.Steps[i];
                if (step.Phase != Phase || !step.SimultaneousMovement)
                {
                    break;
                }

                IEnumerable<BattleCue> cues = i == index ? first : step.VisibleCues(rules, player, revealAll);
                foreach (BattleCue cue in cues)
                {
                    if (cue.Owner == player || revealAll)
                    {
                        framing.Add(cue);
                    }
                    else if (initial.FindUnit(cue.ActorId) != null)
                    {
                        bool source = cue.SourceVisible && initial.Visible.Contains(cue.Source);
                        bool target = cue.TargetVisible && initial.Visible.Contains(cue.Target);
                        if (source || target)
                        {
                            framing.Add(new BattleCue
                            {
                                ActorId = cue.ActorId,
                                Owner = cue.Owner,
                                SourceVisible = source,
                                TargetVisible = target,
                                Source = source ? cue.Source : default,
                                Target = target ? cue.Target : default
                            });
                        }
                    }
                }
            }

            if (framing.Count == 0)
            {
                return false;
            }

            events.Movement(framing, initial);
            return true;
        }

        private void ClearMovementHistory()
        {
            foreach (List<BattleMovementTrace> history in movementHistory)
            {
                history.Clear();
            }

            MovementRevision++;
        }

        private void RecordHealthLoss(BattleCue cue)
        {
            // Cues have already been filtered for the current viewer.
            foreach (KeyValuePair<int, int> hit in cue.UnitDamage)
            {
                BattleUnit unit = Display.Units.Find(value => value.Id == hit.Key);
                AddHealthLoss(hit.Key, unit?.Health ?? 0, hit.Value);
            }

            for (int owner = 0; owner < GameDefinitions.PlayerCount; owner++)
            {
                AddHealthLoss(GameDefinitions.FirstBaseId + owner, Display.Bases[owner].Health, cue.BaseDamage[owner]);
            }
        }

        private void AddHealthLoss(int id, int health, int damage)
        {
            int lost = Math.Min(Math.Max(0, health), Math.Max(0, damage));
            if (lost > 0)
            {
                phaseHealthLoss[id] = PhaseHealthLost(id) + lost;
            }
        }

        private static int VisibleDamage(MatchState display, BattleCue cue)
        {
            int damage = 0;

            foreach (KeyValuePair<int, int> hit in cue.UnitDamage)
            {
                BattleUnit target = display.Units.Find(unit => unit.Id == hit.Key);
                damage += Math.Min(Math.Max(0, target?.Health ?? 0), Math.Max(0, hit.Value));
            }

            foreach (KeyValuePair<int, int> hit in cue.StructureDamage)
            {
                BattleStructure target = display.Structures.Find(structure => structure.Id == hit.Key);
                damage += Math.Min(Math.Max(0, target?.Health ?? 0), Math.Max(0, hit.Value));
            }

            for (int owner = 0; owner < GameDefinitions.PlayerCount; owner++)
            {
                damage += Math.Min(Math.Max(0, display.Bases[owner].Health), Math.Max(0, cue.BaseDamage[owner]));
            }

            return damage;
        }

        private void Refresh()
        {
            Revision++;
            events.Refresh();
        }

        private IEnumerator Delay(float seconds)
        {
            float until = Time.unscaledTime + seconds;

            while (!FastForward && Time.unscaledTime < until)
            {
                yield return null;
            }

            yield return null;
        }

        private IEnumerator DelayUntil(float until)
        {
            while (!FastForward && Time.unscaledTime < until)
            {
                yield return null;
            }
        }
    }
}
