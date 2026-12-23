using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace TurnZero
{
    public sealed class BattleSession : MonoBehaviour
    {
        public BattleEvents Events { get; } = new BattleEvents();
        public BattleConfiguration Configuration { get; private set; }
        public LocalBattleMatch Match { get; private set; }
        public GameRules Rules => Match.Rules;
        public LocalBattleMode Mode { get; private set; }
        public bool IsBotMatch => Mode == LocalBattleMode.HumanVsBot;
        public BattleBotPlan BotPlan => bot?.LastPlan;
        public int BotPlanningCount => bot?.PlanningCount ?? 0;
        public int PlaybackPhase => replay?.Phase ?? -1;
        public bool ShowingPhaseIntro => replay?.PhaseStarting ?? false;
        public bool IsFastForwarding => replay?.FastForward ?? false;
        public int MovementRevision => replay.MovementRevision;

        public BattleView View
        {
            get
            {
                if (cachedView == null ||
                    viewMatchRevision != Match.Revision ||
                    viewPlaybackRevision != replay.Revision ||
                    cachedView.Player != Player ||
                    viewRevealAll != RevealAll)
                {
                    cachedView = display == null
                        ? Match.View(Player, clock, RevealAll)
                        : BattleVisibility.View(display, Rules, Player, clock, RevealAll);
                    viewMatchRevision = Match.Revision;
                    viewPlaybackRevision = replay.Revision;
                    viewRevealAll = RevealAll;
                }

                cachedView.SecondsLeft = SecondsLeft;

                return cachedView;
            }
        }

        public double SecondsLeft => Math.Max(0, (display == null ? Match.Deadline : display.Deadline) - clock);

        public int Player { get; private set; }
        public int SelectedId { get; private set; }
        public BattleAction Action { get; private set; } = BattleAction.Move;
        public bool Armed { get; private set; }
        public bool Paused { get; private set; }
        public bool RevealAll { get; private set; }
        public bool ShowHelp { get; private set; }
        public bool Running { get; private set; }
        public string Message => currentMessage?.ToString();
        public LocalMessage CurrentMessage => currentMessage;
        private LocalMessage currentMessage;
        public GridCell? HoverCell { get; private set; }
        public GridCell? PortalEntrance { get; private set; }
        public int MapIndex => setup.MapIndex;
        public FieldDefinition Field => Configuration.Fields[MapIndex];
        public int[][] EquipmentDecks => setup.EquipmentDecks;

        private LocalMatchSetup setup;
        public List<LocalMessage> History { get; } = new List<LocalMessage>();
        public List<GridCell> PathPreview { get; } = new List<GridCell>();

        private BattlePlayback replay;
        private BattleBotController bot;
        private BattleView cachedView;
        private int viewMatchRevision;
        private int viewPlaybackRevision;
        private bool viewRevealAll;

        private MatchState display => replay?.Display;

        private double clock;
        private Coroutine playback;

        public IReadOnlyList<BattleMovementTrace> MovementHistory()
        {
            return replay.MovementHistory(Player);
        }

        public bool IsActorActing(int id)
        {
            return Running && replay.IsActorActive(id);
        }

        public bool TryGetMovement(int id, out BattleMovementSegment segment)
        {
            return replay.TryGetMovement(id, out segment);
        }

        public int PhaseHealthLost(int id)
        {
            return replay.PhaseHealthLost(id);
        }

        public bool CanAffordAction(BattleAction action)
        {
            BattleUnit unit = Selected;
            if (unit == null || unit.Owner != Player)
            {
                return false;
            }

            BattleView view = View;
            BattleOrder reserved = view.FindOrder(unit.Id);
            int refund = reserved == null ? 0 : BattleCommands.Cost(Rules, unit, reserved.Action, view.Turn);
            int available = view.AP - view.ReservedAP + refund;
            return BattleCommands.Cost(Rules, unit, action, view.Turn) <= available;
        }

        private bool CheckActionAP(BattleAction action)
        {
            if (CanAffordAction(action))
            {
                return true;
            }

            Armed = false;
            PortalEntrance = null;
            HoverCell = null;
            PathPreview.Clear();
            Action = View.FindOrder(SelectedId)?.Action ?? BattleAction.Wait;
            currentMessage = new LocalMessage("message.ap_insufficient");
            Events.Refresh();
            return false;
        }

        public BattleUnit Selected
        {
            get
            {
                BattleView view = View;

                return view.FindUnit(SelectedId) ?? view.FindKnownEnemy(SelectedId)?.Unit;
            }
        }

        public bool CanUseCamera
        {
            get
            {
                return !Running &&
                    (Match.Phase == BattlePhase.Planning ||
                    Match.Phase == BattlePhase.BasePlacement ||
                    Match.Phase == BattlePhase.UnitPlacement);
            }
        }

        public void Initialize(BattleConfiguration configuration, LocalMatchSetup selection = null)
        {
            Configuration = configuration;
            setup = selection == null
                ? new LocalMatchSetup { Mode = configuration.DefaultMode }
                : selection.Copy();

            if (!setup.Validate(configuration.CreateRules(), configuration.Fields.Length, out string error))
            {
                throw new ArgumentException(error, nameof(selection));
            }

            Mode = setup.Mode;
            replay = new BattlePlayback(configuration, Events);

            if (Match != null)
            {
                Restart();

                return;
            }

            Events.CharacterRequested += Select;
            Events.ActionRequested += SelectAction;
            Events.TargetCancelRequested += CancelTarget;
            Events.SelectionClearRequested += ClearSelection;
            Events.TileRequested += Tile;
            Events.PathRequested += SetPath;
            Events.PathPreviewRequested += PreviewPath;
            Events.HoverRequested += Hover;
            Events.ReadyRequested += Ready;
            Events.SwitchRequested += Switch;
            Events.ResolveRequested += Resolve;
            Events.RestartRequested += Restart;
            Events.LobbyRequested += ReturnToLobby;
            Events.AutoDeployRequested += AutoDeploy;
            Events.PauseRequested += TogglePause;
            Events.RevealRequested += ToggleReveal;
            Events.CraftRequested += Craft;
            Events.HelpRequested += Help;
            Restart();
        }

        private void Update()
        {
            if (Match == null)
            {
                return;
            }

            if (!(Paused && Match.Phase == BattlePhase.Planning))
            {
                clock += Time.unscaledDeltaTime;
            }

            if (Match.Tick(clock))
            {
                currentMessage = new LocalMessage("message.planning_intro");
                if (IsBotMatch)
                {
                    bot.Prepare(clock);
                    currentMessage = new LocalMessage("message.bot_ready");
                }

                Events.Refresh();
            }

            if (Match.ShouldResolve(clock))
            {
                Resolve();
            }
        }

        public void Restart()
        {
            if (playback != null)
            {
                StopCoroutine(playback);
            }

            replay.Reset();
            playback = null;

            Match = new LocalBattleMatch(Configuration.CreateRules(MapIndex));
            bot = IsBotMatch ? new BattleBotController(Match, 1) : null;
            cachedView = null;
            Player = 0;
            SelectedId = 0;
            Action = BattleAction.Move;

            Armed = false;
            Running = false;
            Paused = false;
            RevealAll = false;
            ShowHelp = false;

            clock = 0;
            PortalEntrance = null;
            HoverCell = null;
            History.Clear();

            PathPreview.Clear();
            ApplyDecks();
            Match.BeginPlacement();
            currentMessage = new LocalMessage("message.deploy_intro");

            if (setup.QuickDeploy)
            {
                AutoDeploy();
            }

            Events.Refresh();
        }

        private void ReturnToLobby()
        {
            if (!LocalSceneFlow.ReturnToLobby(out string error))
            {
                currentMessage = LocalErrorText.From(error);
                Events.Refresh();
            }
        }

        private void AutoDeploy()
        {
            if (Running ||
                Match.Phase == BattlePhase.Planning ||
                Match.Phase == BattlePhase.TurnStart ||
                Match.Phase == BattlePhase.Finished)
            {
                return;
            }

            if (Match.Phase == BattlePhase.Setup && !ApplyDecks())
            {
                return;
            }

            string error;
            bool deployed = IsBotMatch
                ? Match.AutoDeploy(0, clock, out error) && bot.Deploy(clock, out error)
                : Match.AutoDeploy(clock, out error);

            if (!deployed)
            {
                Player = Match.PlacementPlayer;
                currentMessage = LocalErrorText.From(error);
                Events.Refresh();
                return;
            }

            Player = 0;
            SelectedId = 1;
            currentMessage = new LocalMessage("message.auto_deployed");
            Events.Refresh();
        }

        private void Select(int id, bool focus)
        {
            if (Running ||
                Match.Phase == BattlePhase.Setup ||
                Match.Phase == BattlePhase.BasePlacement ||
                Match.Phase == BattlePhase.UnitPlacement)
            {
                return;
            }

            BattleView view = View;
            BattleUnit unit = view.FindUnit(id) ?? view.FindKnownEnemy(id)?.Unit;

            if (id < 1 || id > GameDefinitions.PlayerCount * GameDefinitions.CharactersPerTeam ||
                unit == null && (id - 1) / GameDefinitions.CharactersPerTeam == Player)
            {
                currentMessage = new LocalMessage("message.not_observed");
                Events.Refresh();

                return;
            }

            SelectedId = id;
            Armed = false;
            PortalEntrance = null;
            HoverCell = null;
            PathPreview.Clear();

            BattleOrder reserved = view.FindOrder(id);
            Action = unit != null && !unit.Alive ? BattleAction.Revive : reserved?.Action ?? BattleAction.Wait;

            if (focus && unit != null && (unit.Owner == Player || unit.Alive))
            {
                Events.Focus(unit.Owner == Player && !unit.Alive ? view.OwnBase.Cell : unit.Cell);
            }

            currentMessage = unit != null && unit.Owner == Player
                ? new LocalMessage("message.select_help")
                : new LocalMessage("message.enemy_info");
            Events.Refresh();
        }

        private void CancelTarget()
        {
            if (!Armed)
            {
                return;
            }

            Armed = false;
            PortalEntrance = null;
            HoverCell = null;
            PathPreview.Clear();
            Action = View.FindOrder(SelectedId)?.Action ?? BattleAction.Wait;
            currentMessage = new LocalMessage("message.target_cancel");
            Events.Refresh();
        }

        private void ClearSelection()
        {
            if (Running)
            {
                return;
            }

            SelectedId = 0;
            Armed = false;
            PortalEntrance = null;
            HoverCell = null;
            PathPreview.Clear();
            Events.Refresh();
        }

        private bool ApplyDecks()
        {
            for (int player = 0; player < GameDefinitions.PlayerCount; player++)
            {
                if (!Match.SetEquipmentDeck(player, EquipmentDecks[player].Where(i => i >= 0).ToArray()))
                {
                    currentMessage = new LocalMessage("message.invalid_deck");
                    Events.Refresh();

                    return false;
                }
            }

            return true;
        }

        private void SelectAction(BattleAction action)
        {
            if (Running || Match.Phase != BattlePhase.Planning || View.Ready || Selected?.Owner != Player)
            {
                return;
            }

            if (action == BattleAction.Wait)
            {
                Submit(new BattleOrder
                {
                    UnitId = SelectedId,
                    Action = BattleAction.Wait
                });
                Armed = false;
                Action = BattleAction.Wait;
                PortalEntrance = null;
                HoverCell = null;
                PathPreview.Clear();
                Events.Refresh();

                return;
            }

            if (action == BattleAction.Equipment && Selected.Alive && Selected.Equipment < 0)
            {
                CancelTarget();
                Action = BattleAction.Equipment;
                Events.OpenCraftMenu();
                Events.Refresh();
                return;
            }

            if (!Selected.Alive && action != BattleAction.Revive)
            {
                action = BattleAction.Revive;
            }

            if ((int)action < GameDefinitions.CooldownActionCount && Selected.ReadyOn[(int)action] > Match.Turn)
            {
                currentMessage = new LocalMessage("message.ready_turn", Selected.ReadyOn[(int)action]);
                Events.Refresh();

                return;
            }

            bool rootBlocked = Selected.Rooted(Match.Turn) &&
                (action == BattleAction.Move ||
                action == BattleAction.Skill &&
                Rules.Characters[Selected.Slot].SkillEffect == SkillEffect.StealthMove ||
                action == BattleAction.Equipment &&
                Selected.Equipment >= 0 &&
                Rules.Equipment[Selected.Equipment].Effect == EquipmentEffect.Swap);

            if (rootBlocked)
            {
                currentMessage = new LocalMessage("message.root_action");
                Events.Refresh();

                return;
            }

            if (!CheckActionAP(action))
            {
                return;
            }

            Action = action;
            Armed = true;
            PortalEntrance = null;
            HoverCell = null;

            currentMessage = action == BattleAction.Equipment &&
                Selected.Equipment >= 0 &&
                Rules.Equipment[Selected.Equipment].Effect == EquipmentEffect.Portal
                ? new LocalMessage("message.target_portal")
                : new LocalMessage("message.target_tile");
            Events.Refresh();
        }

        private void Tile(GridCell cell, bool quickMove)
        {
            if (Running || !Rules.Contains(cell))
            {
                return;
            }

            if (Match.Phase == BattlePhase.BasePlacement || Match.Phase == BattlePhase.UnitPlacement)
            {
                if (IsBotMatch && Match.PlacementPlayer != 0)
                {
                    return;
                }

                if (!Match.Place(Player, cell, clock, out string error))
                {
                    currentMessage = LocalErrorText.From(error);
                }
                else
                {
                    if (IsBotMatch && Match.PlacementPlayer == 1 &&
                        (Match.Phase == BattlePhase.BasePlacement || Match.Phase == BattlePhase.UnitPlacement))
                    {
                        if (!bot.Deploy(clock, out string botError))
                        {
                            currentMessage = LocalErrorText.From(botError);
                            Events.Refresh();
                            return;
                        }
                    }

                    if (Match.Phase == BattlePhase.BasePlacement || Match.Phase == BattlePhase.UnitPlacement)
                    {
                        Player = Match.PlacementPlayer;
                    }
                    else
                    {
                        Player = 0;
                        SelectedId = 1;
                    }

                    currentMessage = Match.Phase == BattlePhase.BasePlacement
                        ? new LocalMessage("message.deploy_base", Player + 1)
                        : Match.Phase == BattlePhase.UnitPlacement
                        ? new LocalMessage("message.deploy_character", Player + 1, new LocalMessage("content.character." + Rules.Characters[View.PlacementSlot].Id))
                        : new LocalMessage("message.deployment_complete");
                }

                Events.Refresh();

                return;
            }

            if (Match.Phase != BattlePhase.Planning)
            {
                return;
            }

            if (quickMove)
            {
                if (Selected == null || Selected.Owner != Player || !Selected.Alive)
                {
                    currentMessage = new LocalMessage("message.select_living");
                    Events.Refresh();

                    return;
                }

                SelectAction(BattleAction.Move);
                if (!Armed || Action != BattleAction.Move)
                {
                    return;
                }
            }

            if (!Armed)
            {
                BattleUnit next = View.FindNextUnitAt(cell, SelectedId);

                if (next != null)
                {
                    Select(next.Id, false);
                }
                else
                {
                    ClearSelection();
                }

                return;
            }

            if (Selected == null || Selected.Owner != Player)
            {
                return;
            }

            if (!CheckActionAP(Action))
            {
                return;
            }

            BattleOrder order = new BattleOrder
            {
                UnitId = SelectedId,
                Action = Action,
                Target = cell
            };

            if (Action == BattleAction.Move ||
                Action == BattleAction.Skill &&
                Rules.Characters[Selected.Slot].SkillEffect == SkillEffect.StealthMove)
            {
                order.Path = Match.Path(SelectedId, cell, Action == BattleAction.Skill);
            }

            if (Action == BattleAction.Equipment && Selected.Equipment >= 0)
            {
                EquipmentSpec equipment = Rules.Equipment[Selected.Equipment];

                if (equipment.Effect == EquipmentEffect.Portal)
                {
                    if (!PortalEntrance.HasValue)
                    {
                        if (!View.Explored.Contains(cell) ||
                            Selected.Cell.Distance(cell) > equipment.Action.Range ||
                            cell == View.OwnBase.Cell)
                        {
                            currentMessage = new LocalMessage("message.portal_entrance");
                            Events.Refresh();

                            return;
                        }

                        PortalEntrance = cell;
                        currentMessage = new LocalMessage("message.portal_exit");
                        Events.Refresh();

                        return;
                    }

                    order.Target = PortalEntrance.Value;
                    order.Exit = cell;
                }

                if (equipment.Effect == EquipmentEffect.Swap)
                {
                    order.TargetUnit = View.Units.FirstOrDefault(u => u.Owner == Player && u.Id != SelectedId && u.Alive && u.Cell == cell)?.Id ?? 0;
                }
            }

            if (Submit(order))
            {
                PortalEntrance = null;
            }
        }

        private void SetPath(List<GridCell> path)
        {
            if (Running || Selected == null || Selected.Owner != Player || path == null || path.Count == 0)
            {
                return;
            }

            BattleAction action = Armed && Action == BattleAction.Skill && Rules.Characters[Selected.Slot].SkillEffect == SkillEffect.StealthMove
                ? BattleAction.Skill
                : BattleAction.Move;

            if (!CheckActionAP(action))
            {
                return;
            }

            Action = action;
            Armed = true;
            Submit(new BattleOrder
            {
                UnitId = SelectedId,
                Action = action,
                Target = path[path.Count - 1],
                Path = path
            });
        }

        private void PreviewPath(List<GridCell> path)
        {
            if (path.Count > 0)
            {
                BattleAction action = Armed && Action == BattleAction.Skill && Selected != null &&
                    Rules.Characters[Selected.Slot].SkillEffect == SkillEffect.StealthMove
                    ? BattleAction.Skill : BattleAction.Move;
                if (!CheckActionAP(action))
                {
                    return;
                }
            }

            bool unchanged = PathPreview.Count == path.Count;

            for (int i = 0; unchanged && i < path.Count; i++)
            {
                unchanged = PathPreview[i] == path[i];
            }

            if (unchanged)
            {
                return;
            }

            PathPreview.Clear();
            PathPreview.AddRange(path);
            Events.Refresh();
        }

        private bool Submit(BattleOrder order)
        {
            if (IsBotMatch && Player != 0)
            {
                return false;
            }

            bool accepted = Match.Queue(Player, View.Turn, order, out string error, clock);

            if (accepted)
            {
                Armed = false;
                PortalEntrance = null;
                HoverCell = null;
                PathPreview.Clear();
            }

            currentMessage = accepted
                ? order.Action == BattleAction.Wait
                ? new LocalMessage("message.order_cancel")
                : new LocalMessage("message.order_reserved", new LocalMessage("ui.action." + order.Action.ToString().ToLowerInvariant()))
                : LocalErrorText.From(error);

            Events.Refresh();

            return accepted;
        }

        private void Hover(GridCell cell)
        {
            if (HoverCell == cell)
            {
                return;
            }

            HoverCell = cell;

            if (Armed)
            {
                Events.Refresh();
            }
        }

        private void Ready()
        {
            if (IsBotMatch && Player != 0 || !Match.Ready(Player, clock))
            {
                return;
            }

            Armed = false;
            currentMessage = View.Ready
                ? new LocalMessage("message.team_ready")
                : new LocalMessage("message.unready");

            Events.Refresh();

            if (Match.BothReady)
            {
                Resolve();
            }
        }

        private void Switch()
        {
            if (IsBotMatch || Running ||
                Match.Phase == BattlePhase.BasePlacement ||
                Match.Phase == BattlePhase.UnitPlacement ||
                Match.Phase == BattlePhase.Setup)
            {
                return;
            }

            Player = 1 - Player;
            SelectedId = Player * GameDefinitions.CharactersPerTeam + 1;
            Armed = false;
            PortalEntrance = null;
            HoverCell = null;

            currentMessage = new LocalMessage("message.perspective", Player + 1);
            Events.Refresh();
        }

        private void TogglePause()
        {
            if (Running)
            {
                return;
            }

            Paused = !Paused;
            currentMessage = Paused ? new LocalMessage("message.paused") : new LocalMessage("message.resumed");
            Events.Refresh();
        }

        private void ToggleReveal()
        {
            RevealAll = !RevealAll;
            currentMessage = RevealAll ? new LocalMessage("message.debug_on") : new LocalMessage("message.debug_off");
            Events.Refresh();
        }

        private void Help()
        {
            ShowHelp = !ShowHelp;
            Events.Refresh();
        }

        private void Craft(int index, bool replace)
        {
            if (IsBotMatch && Player != 0)
            {
                return;
            }

            if (!EquipmentDecks[Player].Contains(index))
            {
                currentMessage = new LocalMessage("message.not_in_deck");
                Events.Refresh();

                return;
            }

            currentMessage = Match.Craft(Player, SelectedId, index, replace, out string error, clock)
                ? new LocalMessage("message.equipped", new LocalMessage("content.equipment." + Rules.Equipment[index].Id))
                : LocalErrorText.From(error);
            Events.Refresh();
        }

        private void Resolve()
        {
            if (Running)
            {
                replay.FastForward = true;
                currentMessage = new LocalMessage("message.fast_forward");
                Events.Refresh();

                return;
            }

            BattleTimeline timeline = Match.Resolve();

            if (timeline == null)
            {
                return;
            }

            Running = true;
            replay.FastForward = false;
            Armed = false;
            PortalEntrance = null;
            PathPreview.Clear();

            playback = StartCoroutine(Playback(timeline));
        }

        private IEnumerator Playback(BattleTimeline timeline)
        {
            yield return replay.Play(
                timeline,
                Rules,
                Player,
                RevealAll,
                message =>
                {
                    currentMessage = message;
                    History.Add(new LocalMessage("message.log", Match.Turn, message));

                    if (History.Count > 32)
                    {
                        History.RemoveAt(0);
                    }
                });

            Match.CompleteResolution(clock);
            Running = false;
            playback = null;

            currentMessage = Match.Phase == BattlePhase.Finished
                ? new LocalMessage("message.match_complete")
                : new LocalMessage("message.resolution_complete");
            Events.Refresh();
        }

        private void OnDestroy()
        {
            if (playback != null)
            {
                StopCoroutine(playback);
            }

            Events.CharacterRequested -= Select;
            Events.ActionRequested -= SelectAction;
            Events.TargetCancelRequested -= CancelTarget;
            Events.SelectionClearRequested -= ClearSelection;
            Events.TileRequested -= Tile;
            Events.PathRequested -= SetPath;
            Events.PathPreviewRequested -= PreviewPath;
            Events.HoverRequested -= Hover;
            Events.ReadyRequested -= Ready;
            Events.SwitchRequested -= Switch;
            Events.ResolveRequested -= Resolve;
            Events.RestartRequested -= Restart;
            Events.LobbyRequested -= ReturnToLobby;
            Events.AutoDeployRequested -= AutoDeploy;
            Events.PauseRequested -= TogglePause;
            Events.RevealRequested -= ToggleReveal;
            Events.CraftRequested -= Craft;
            Events.HelpRequested -= Help;
            bot = null;
        }
    }
}
