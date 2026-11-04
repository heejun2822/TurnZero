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

        public MatchState Display { get; private set; }
        public int Revision { get; private set; }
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
            Revision++;
        }

        public static string PhaseTitle(int phase)
        {
            if (phase >= GameDefinitions.RevivePhase && phase <= GameDefinitions.LastActionPhase)
            {
                return $"PHASE {phase}";
            }

            return phase == GameDefinitions.TurnWrapPhase ? "TURN WRAP" : "RESOLVING";
        }

        public IEnumerator Play(BattleTimeline timeline, GameRules rules, int player, bool revealAll, Action<string> announce)
        {
            bool visibleAction = false;
            int movementStep = 0;

            for (int index = 0; index < timeline.Steps.Count; index++)
            {
                ResolutionStep step = timeline.Steps[index];
                Display = step.ReplayStart();

                if (Phase != step.Phase)
                {
                    Phase = step.Phase;
                    PhaseStarting = true;
                    visibleAction = false;
                    movementStep = 0;
                    announce(PhaseTitle(Phase));
                    Refresh();
                    yield return Delay(configuration.PhaseIntroSeconds);
                    PhaseStarting = false;
                }

                Refresh();
                BattleCue[] cues = step.VisibleCues(rules, player, revealAll).ToArray();
                visibleAction |= cues.Length > 0;

                if (step.SimultaneousMovement)
                {
                    if (cues.Length > 0)
                    {
                        movementStep++;
                        announce($"{PhaseTitle(Phase)} / STEP {movementStep} / {cues.Length} MOVING");
                        events.Movement();

                        foreach (BattleCue cue in cues)
                        {
                            events.Cue(cue);
                        }

                        yield return Delay(configuration.MoveSeconds);
                    }
                }
                else
                {
                    foreach (BattleCue cue in cues)
                    {
                        string actor = cue.ActorId > 0
                            ? $"P{cue.Owner + 1} #{(cue.ActorId - 1) % GameDefinitions.CharactersPerTeam + 1}"
                            : $"P{cue.Owner + 1}";
                        announce($"{actor} / {cue.Label}");

                        if (cue.Kind == CueKind.Reward)
                        {
                            step.ApplyCue(Display, cue, rules);
                            Refresh();
                            events.Cue(cue);
                            yield return Delay(configuration.ResultHoldSeconds);
                            continue;
                        }

                        events.Focus(cue.Target);
                        Refresh();
                        yield return Delay(configuration.ActionLeadSeconds);
                        events.Cue(cue);

                        bool attack = cue.Kind == CueKind.Attack || cue.Kind == CueKind.Skill;
                        yield return Delay(attack ? configuration.ActionSeconds * 0.5f : configuration.ActionSeconds);
                        int damage = VisibleDamage(Display, cue);
                        step.ApplyCue(Display, cue, rules);

                        if (attack)
                        {
                            announce($"{actor} / {cue.Label} / " + (damage > 0 ? $"HIT / {damage} DAMAGE" : "NO VISIBLE HIT"));
                            Refresh();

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
                }

                Display = step.After.Copy();
                Display.Phase = BattlePhase.Resolving;
                Display.Winner = BattleWinner.None;
                Refresh();

                if (step.SimultaneousMovement && cues.Length > 0 && index + 1 < timeline.Steps.Count &&
                    timeline.Steps[index + 1].Phase == Phase && timeline.Steps[index + 1].SimultaneousMovement &&
                    timeline.Steps[index + 1].VisibleCues(rules, player, revealAll).Any())
                {
                    yield return Delay(configuration.MoveStepGapSeconds);
                }

                if (index == timeline.Steps.Count - 1 || timeline.Steps[index + 1].Phase != Phase)
                {
                    announce($"{PhaseTitle(Phase)} / " + (visibleAction ? "COMPLETE" : "NO VISIBLE ACTIONS"));
                    Refresh();
                    yield return Delay(configuration.ResultHoldSeconds);
                }
            }

            Display = null;
            Phase = -1;
            PhaseStarting = false;
            Revision++;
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
            float elapsed = 0;

            while (!FastForward && elapsed < seconds)
            {
                elapsed += Time.unscaledDeltaTime;
                yield return null;
            }

            yield return null;
        }
    }
}
