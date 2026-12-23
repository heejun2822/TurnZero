using System.Collections.Generic;
using UnityEngine;

namespace TurnZero
{
    // Translates published replay/UI state into sound without reading hidden match entities.
    public sealed class BattleAudio : MonoBehaviour
    {
        private const int CountdownSeconds = 5;

        [SerializeField]
        private LocalSoundPlayer player;
        private BattleSession session;
        private LocalBattleMatch match;
        private LocalMessage message;
        private int selected;
        private int turn;
        private int viewer = -1;
        private int phase = -1;
        private bool finished;
        private bool warned;
        private int warningTurn = -1;
        private int countdownSecond = -1;
        private readonly Dictionary<int, int> health = new Dictionary<int, int>();
        private readonly Dictionary<int, bool> structures = new Dictionary<int, bool>();
        private readonly Dictionary<int, GridCell> items = new Dictionary<int, GridCell>();
        private readonly HashSet<GridCell> visible = new HashSet<GridCell>();
        private readonly HashSet<int> stealthStarted = new HashSet<int>();
        private readonly BattleSoundId[] moves = { BattleSoundId.VanguardMove, BattleSoundId.ShadeMove,
            BattleSoundId.PyreMove, BattleSoundId.BinderMove, BattleSoundId.DeadeyeMove };
        private readonly BattleSoundId[] attacks = { BattleSoundId.VanguardAttack, BattleSoundId.ShadeAttack,
            BattleSoundId.PyreAttack, BattleSoundId.BinderAttack, BattleSoundId.DeadeyeAttack };
        private readonly BattleSoundId[] skills = { BattleSoundId.VanguardSkill, BattleSoundId.ShadeSkill,
            BattleSoundId.PyreSkill, BattleSoundId.BinderSkill, BattleSoundId.DeadeyeSkill };

        public void Bind(BattleSession value)
        {
            Unbind();
            session = value;
            session.Events.Changed += Refresh;
            session.Events.CueRequested += Cue;
            session.Events.ImpactRequested += Impact;
            Refresh();
        }

        private void Refresh()
        {
            BattleView view = session.View;
            bool newMatch = match != session.Match;
            bool reset = newMatch || viewer != view.Player;
            if (reset)
            {
                player.StopAll();
                match = session.Match;
                viewer = view.Player;
                health.Clear();
                structures.Clear();
                items.Clear();
                visible.Clear();
                stealthStarted.Clear();
                message = session.CurrentMessage;
                selected = session.SelectedId;
                turn = newMatch ? 0 : view.Turn;
                phase = newMatch ? -1 : session.PlaybackPhase;
                finished = false;
                if (newMatch)
                {
                    warningTurn = -1;
                }
            }

            if (session.Running && session.IsFastForwarding)
            {
                player.StopAll();
                return;
            }

            if (view.Turn != turn)
            {
                turn = view.Turn;
                phase = -1;
                stealthStarted.Clear();
                if (view.Phase == BattlePhase.TurnStart || view.Phase == BattlePhase.Planning)
                {
                    player.Play(BattleSoundId.TurnStart);
                }
            }

            if (session.ShowingPhaseIntro && phase != session.PlaybackPhase)
            {
                phase = session.PlaybackPhase;
                player.Play(BattleSoundId.PhaseStart);
            }

            if (!session.Running && session.SelectedId > 0 && selected != session.SelectedId)
            {
                player.Play(BattleSoundId.Select);
            }

            selected = session.SelectedId;
            if (message != session.CurrentMessage)
            {
                message = session.CurrentMessage;
                Notice(message?.Key);
            }

            if (view.Phase == BattlePhase.Finished && !finished)
            {
                finished = true;
                bool won = view.Winner == (view.Player == 0 ? BattleWinner.PlayerOne : BattleWinner.PlayerTwo);
                player.Play(won ? BattleSoundId.Victory : view.Winner == BattleWinner.Draw ? BattleSoundId.Complete : BattleSoundId.Defeat);
            }

            Observe(view, reset);
        }

        private void Notice(string key)
        {
            if (key == null)
            {
                return;
            }

            if (key.StartsWith("message.error.") || key == "message.ap_insufficient" ||
                key == "message.not_observed" || key == "message.ready_turn")
            {
                player.Play(BattleSoundId.Error);
            }
            else if (key == "message.order_reserved" || key == "message.team_ready")
            {
                player.Play(BattleSoundId.Confirm);
            }
            else if (key == "message.order_cancel" || key == "message.target_cancel" || key == "message.unready")
            {
                player.Play(BattleSoundId.Cancel);
            }
            else if (key == "message.equipped")
            {
                player.Play(BattleSoundId.Craft);
            }
        }

        private void Observe(BattleView view, bool reset)
        {
            Dictionary<int, int> current = new Dictionary<int, int>();
            foreach (BattleUnit unit in view.Units)
            {
                ObserveHealth(unit.Id, unit.Health, unit.Cell, current, reset);
            }

            if (view.OwnBase.Placed)
            {
                ObserveHealth(GameDefinitions.FirstBaseId + view.Player, view.OwnBase.Health, view.OwnBase.Cell, current, reset);
            }

            if (view.EnemyBaseVisible && view.EnemyBase.Placed)
            {
                ObserveHealth(GameDefinitions.FirstBaseId + 1 - view.Player, view.EnemyBase.Health, view.EnemyBase.Cell, current, reset);
            }

            Dictionary<int, bool> observed = new Dictionary<int, bool>();
            foreach (BattleStructure structure in view.Structures)
            {
                if (structure.Owner != view.Player && !view.Visible.Contains(structure.Cell) && !session.RevealAll)
                {
                    continue;
                }

                ObserveHealth(structure.Id, structure.Health, structure.Cell, current, reset);
                observed[structure.Id] = structure.Completed;
                if (!reset && structures.TryGetValue(structure.Id, out bool complete) && !complete && structure.Completed)
                {
                    player.Play(BattleSoundId.Complete, Pan(structure.Cell));
                }
            }

            health.Clear();
            foreach (KeyValuePair<int, int> entry in current)
            {
                health.Add(entry.Key, entry.Value);
            }

            structures.Clear();
            foreach (KeyValuePair<int, bool> entry in observed)
            {
                structures.Add(entry.Key, entry.Value);
            }

            Dictionary<int, GridCell> ground = new Dictionary<int, GridCell>();
            foreach (GroundItem item in view.Items)
            {
                if (view.Visible.Contains(item.Cell))
                {
                    ground[item.Id] = item.Cell;
                }
            }

            foreach (KeyValuePair<int, GridCell> item in items)
            {
                if (!reset && !ground.ContainsKey(item.Key) && view.Visible.Contains(item.Value) && visible.Contains(item.Value))
                {
                    player.Play(BattleSoundId.Pickup, Pan(item.Value));
                }
            }

            items.Clear();
            foreach (KeyValuePair<int, GridCell> item in ground)
            {
                items.Add(item.Key, item.Value);
            }

            visible.Clear();
            visible.UnionWith(view.Visible);
        }

        private void ObserveHealth(int id, int value, GridCell cell, Dictionary<int, int> current, bool reset)
        {
            current[id] = value;
            if (!reset && health.TryGetValue(id, out int previous) && previous > 0 && value <= 0)
            {
                player.Play(BattleSoundId.Destroy, Pan(cell));
            }
        }

        private void Cue(BattleCue cue)
        {
            if (session.Running && session.IsFastForwarding)
            {
                return;
            }

            int slot = cue.ActorId > 0 && cue.ActorId < GameDefinitions.FirstBaseId
                ? (cue.ActorId - 1) % GameDefinitions.CharactersPerTeam : -1;
            if (cue.Kind == CueKind.Move && slot >= 0 && (cue.SourceVisible || cue.TargetVisible))
            {
                if (cue.SourceVisible && cue.Label == "STEALTH MOVE" && stealthStarted.Add(cue.ActorId))
                {
                    player.Play(skills[slot], Pan(cue.Source));
                }

                player.Play(moves[slot], Pan(cue.SourceVisible ? cue.Source : cue.Target));
            }
            else if ((cue.Kind == CueKind.Attack || cue.Kind == CueKind.Skill) && slot >= 0 && cue.SourceVisible && !cue.Persistent)
            {
                player.Play(cue.Kind == CueKind.Attack ? attacks[slot] : skills[slot], Pan(cue.Source));
            }
            else if (cue.Kind == CueKind.Revive && cue.TargetVisible)
            {
                player.Play(BattleSoundId.Revive, Pan(cue.Target));
            }
            else if (cue.Kind == CueKind.Structure && cue.VisibleCells != null && cue.VisibleCells.Count > 0)
            {
                player.Play(BattleSoundId.Deploy, Pan(cue.VisibleCells[0]));
            }
            else if ((cue.Kind == CueKind.Portal || cue.Kind == CueKind.Swap) && (cue.SourceVisible || cue.TargetVisible))
            {
                player.Play(cue.Kind == CueKind.Portal ? BattleSoundId.Portal : BattleSoundId.Swap,
                    Pan(cue.SourceVisible ? cue.Source : cue.Target));
            }
        }

        private void Impact(BattleCue cue, int damage)
        {
            if (session.Running && session.IsFastForwarding || cue.VisibleCells == null || cue.VisibleCells.Count == 0)
            {
                return;
            }

            player.Play(cue.Persistent ? BattleSoundId.FireImpact : BattleSoundId.Impact,
                Pan(cue.VisibleCells.Contains(cue.Target) ? cue.Target : cue.VisibleCells[0]));
        }

        private float Pan(GridCell cell)
        {
            return (cell.X / Mathf.Max(1f, session.Rules.Width - 1) - 0.5f) * 0.4f;
        }

        private void Update()
        {
            if (session == null)
            {
                return;
            }

            BattleView view = session.View;
            if (warningTurn != view.Turn)
            {
                warningTurn = view.Turn;
                warned = false;
                countdownSecond = -1;
            }

            int seconds = Mathf.CeilToInt((float)session.SecondsLeft);
            if (session.Paused || session.Running || view.Phase != BattlePhase.Planning || view.Ready || seconds <= 0)
            {
                return;
            }

            if (!warned && seconds <= GameDefinitions.PlanningWarningSeconds)
            {
                warned = true;
                if (seconds > CountdownSeconds)
                {
                    player.Play(BattleSoundId.Warning);
                }
            }

            if (seconds <= CountdownSeconds && countdownSecond != seconds)
            {
                countdownSecond = seconds;
                player.Play(BattleSoundId.Countdown);
            }
        }

        private void Unbind()
        {
            if (session != null)
            {
                session.Events.Changed -= Refresh;
                session.Events.CueRequested -= Cue;
                session.Events.ImpactRequested -= Impact;
            }

            session = null;
            match = null;
            if (player != null)
            {
                player.StopAll();
            }
        }

        private void OnDisable()
        {
            Unbind();
        }
    }
}
