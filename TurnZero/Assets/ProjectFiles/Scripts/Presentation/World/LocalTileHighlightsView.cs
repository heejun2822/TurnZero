using System.Collections.Generic;
using UnityEngine;

namespace TurnZero
{
    public sealed class LocalTileHighlightsView : MonoBehaviour
    {
        [SerializeField]
        private LocalFieldMap map;

        private BattleSession session;
        private LocalBattleMatch renderedMatch;
        private LocalTileView[] tiles;
        private LocalFieldFogView fog;
        private readonly HashSet<GridCell> reservedTargets = new HashSet<GridCell>();
        private readonly HashSet<GridCell> swapTargets = new HashSet<GridCell>();
        private readonly HashSet<GridCell> attackPreview = new HashSet<GridCell>();

        public void Bind(BattleSession value)
        {
            session = value;
            tiles = map.Tiles;
            fog = map.GetComponent<LocalFieldFogView>();
            if (fog == null)
            {
                fog = map.gameObject.AddComponent<LocalFieldFogView>();
            }
        }

        public void Render(BattleView view)
        {
            GameRules rules = session.Rules;
            FieldDefinition field = session.Field;
            FieldAppearance appearance = field.Appearance;
            if (renderedMatch != session.Match)
            {
                renderedMatch = session.Match;
                tiles = map.ApplyTerrain(field);
            }

            fog.Render(view, map, rules.Width, rules.Height);

            map.SetBackdrop(appearance?.Backdrop);

            BattleUnit selected = view.FindUnit(session.SelectedId);
            bool planning = view.Phase == BattlePhase.Planning && !view.Ready && selected != null && selected.Owner == view.Player;
            ActionSpec spec = selected == null
                ? null
                : session.Action == BattleAction.Move
                ? rules.Characters[selected.Slot].Move
                : session.Action == BattleAction.Attack
                ? rules.Characters[selected.Slot].Attack
                : session.Action == BattleAction.Skill
                ? rules.Characters[selected.Slot].Skill
                : session.Action == BattleAction.Equipment && selected.Equipment >= 0
                ? rules.Equipment[selected.Equipment].Action
                : null;
            bool moving = selected != null &&
                (session.Action == BattleAction.Move ||
                session.Action == BattleAction.Skill &&
                rules.Characters[selected.Slot].SkillEffect == SkillEffect.StealthMove);
            bool drawingPath = planning && !session.Running && selected.Alive && session.PathPreview.Count > 0;
            GridCell? targetCell = drawingPath ? session.PathPreview[session.PathPreview.Count - 1] : session.HoverCell;
            HashSet<GridCell> reachable = planning && session.Armed && moving
                ? session.Match.Reachable(selected.Id, session.Action == BattleAction.Skill)
                : null;
            bool swapping = selected != null && session.Action == BattleAction.Equipment &&
                selected.Equipment >= 0 && rules.Equipment[selected.Equipment].Effect == EquipmentEffect.Swap;
            bool attacking = planning && session.Armed && !moving && spec != null &&
                (session.Action == BattleAction.Attack || session.Action == BattleAction.Skill);

            reservedTargets.Clear();
            swapTargets.Clear();
            attackPreview.Clear();

            if (attacking && session.HoverCell.HasValue &&
                BattleCombat.CanTarget(rules, selected.Cell, session.HoverCell.Value, spec.Range))
            {
                attackPreview.UnionWith(BattleCombat.EffectArea(rules, session.HoverCell.Value, spec.Area));
            }

            foreach (BattleOrder order in view.Orders)
            {
                if (order.Action != BattleAction.Wait)
                {
                    reservedTargets.Add(order.Target);
                    BattleUnit owner = view.FindUnit(order.UnitId);
                    if (order.Action == BattleAction.Equipment && owner != null && owner.Equipment >= 0 &&
                        rules.Equipment[owner.Equipment].Effect == EquipmentEffect.Portal)
                    {
                        reservedTargets.Add(order.Exit);
                    }
                }
            }

            BattleOrder selectedOrder = selected == null ? null : view.FindOrder(selected.Id);
            bool showReservation = view.Phase == BattlePhase.Planning && selected != null && selected.Owner == view.Player &&
                !session.Armed && !drawingPath && selectedOrder != null &&
                selectedOrder.Action != BattleAction.Move && selectedOrder.Action != BattleAction.Wait &&
                selectedOrder.Action != BattleAction.Revive;
            if (showReservation)
            {
                ActionSpec reservedSpec = BattleCommands.Spec(rules, selected, selectedOrder.Action);
                if (reservedSpec != null)
                {
                    bool damageArea = selectedOrder.Action == BattleAction.Attack || selectedOrder.Action == BattleAction.Skill;
                    bool beaconArea = selectedOrder.Action == BattleAction.Equipment && selected.Equipment >= 0 &&
                        rules.Equipment[selected.Equipment].Effect == EquipmentEffect.Beacon;
                    attackPreview.UnionWith(damageArea
                        ? BattleCombat.EffectArea(rules, selectedOrder.Target, reservedSpec.Area)
                        : BattleVisibility.Area(rules, selectedOrder.Target, beaconArea ? reservedSpec.Area : 0));
                }
            }

            if (planning && session.Armed && swapping)
            {
                foreach (BattleUnit unit in view.Units)
                {
                    if (unit.Owner == view.Player && unit.Alive && unit.Id != selected.Id)
                    {
                        swapTargets.Add(unit.Cell);
                    }
                }
            }

            foreach (LocalTileView tile in tiles)
            {
                GridCell cell = tile.Cell;
                TerrainKind terrain = rules.TerrainAt(cell);
                Color? highlight = null;
                FieldIndicatorKind indicator = FieldIndicatorKind.Range;
                bool targeted = false;

                bool deploy = rules.Home(view.Player, cell) &&
                    terrain == TerrainKind.Ground &&
                    (!view.OwnBase.Placed || cell != view.OwnBase.Cell) &&
                    (view.Phase == BattlePhase.BasePlacement ||
                    view.Phase == BattlePhase.UnitPlacement &&
                    BattleVisibility.WithinBaseVision(rules, view.OwnBase.Cell, cell));

                if (deploy)
                {
                    highlight = LocalFieldIndicatorStyle.Placement;
                    indicator = FieldIndicatorKind.Placement;
                }

                if (planning && session.Armed)
                {
                    bool range = spec != null && selected.Cell.Distance(cell) <= spec.Range;

                    if (moving)
                    {
                        range = reachable.Contains(cell);
                    }
                    else if (attacking)
                    {
                        range = BattleCombat.CanTarget(rules, selected.Cell, cell, spec.Range);
                    }

                    if (session.Action == BattleAction.Revive)
                    {
                        range = rules.Home(view.Player, cell) &&
                            terrain == TerrainKind.Ground &&
                            BattleVisibility.WithinBaseVision(rules, view.OwnBase.Cell, cell) &&
                            cell != view.OwnBase.Cell;
                    }

                    if (session.PortalEntrance.HasValue)
                    {
                        range = session.PortalEntrance.Value.Distance(cell) <= rules.Equipment[selected.Equipment].ExitRange &&
                            view.Explored.Contains(cell);
                    }

                    if (swapping)
                    {
                        range = swapTargets.Contains(cell);
                    }
                    else if (session.Action == BattleAction.Equipment &&
                        (terrain != TerrainKind.Ground ||
                        cell == view.OwnBase.Cell || view.EnemyBase != null && cell == view.EnemyBase.Cell))
                    {
                        range = false;
                    }

                    if (range)
                    {
                        bool placing = session.Action == BattleAction.Revive || session.Action == BattleAction.Equipment;
                        highlight = placing ? LocalFieldIndicatorStyle.Placement : LocalFieldIndicatorStyle.Range;
                        indicator = placing ? FieldIndicatorKind.Placement : FieldIndicatorKind.Range;
                        targeted = targetCell == cell;
                    }

                    int previewRadius = spec == null ? 0 : spec.Area;

                    if (session.Action == BattleAction.Equipment &&
                        selected.Equipment >= 0 &&
                        rules.Equipment[selected.Equipment].Effect == EquipmentEffect.Beacon)
                    {
                        previewRadius = spec.Area;
                    }

                    if (!moving && (attacking ? attackPreview.Contains(cell) : session.HoverCell.HasValue &&
                        spec != null &&
                        session.Action != BattleAction.Move &&
                        cell.Distance(session.HoverCell.Value) <= previewRadius &&
                        selected.Cell.Distance(session.HoverCell.Value) <= spec.Range))
                    {
                        highlight = LocalFieldIndicatorStyle.Effect;
                        indicator = FieldIndicatorKind.Effect;
                        targeted = targetCell == cell;
                    }
                }

                if (showReservation && attackPreview.Contains(cell))
                {
                    highlight = LocalFieldIndicatorStyle.Effect;
                    indicator = FieldIndicatorKind.Effect;
                    targeted = selectedOrder.Target == cell;
                }

                if (drawingPath && targetCell == cell)
                {
                    highlight = LocalFieldIndicatorStyle.Range;
                    indicator = FieldIndicatorKind.Range;
                    targeted = true;
                }

                bool reserved = reservedTargets.Contains(cell);
                bool selectedTile = selected != null && selected.Alive && selected.Cell == cell;
                if (!highlight.HasValue && reserved)
                {
                    highlight = LocalFieldIndicatorStyle.Reserved;
                    indicator = FieldIndicatorKind.Reserved;
                }

                if (!highlight.HasValue && selectedTile)
                {
                    highlight = selected.Owner == view.Player ? LocalFieldIndicatorStyle.Selected : LocalUiPalette.Enemy;
                    indicator = FieldIndicatorKind.Selected;
                }

                int owner = cell.Y < rules.HomeHeight ? 0 : cell.Y >= rules.HomeHeight + rules.NeutralHeight ? 1 : -1;
                Color ground = owner < 0
                    ? Color.Lerp(new Color(0.28f, 0.25f, 0.20f), field.Ground, 0.35f)
                    : field.TileColor(cell.X, owner == 1 ? rules.Height - 1 - cell.Y : cell.Y);
                if (appearance != null && appearance.ContinuousGround)
                {
                    ground = field.Ground;
                }

                Mesh deck = owner < 0 && appearance?.NeutralDeck != null ? appearance.NeutralDeck : appearance?.Deck;
                GameObject terrainModel = terrain == TerrainKind.Wall
                    ? appearance?.Wall
                    : terrain == TerrainKind.LowObstacle ? appearance?.LowObstacle : null;
                tile.Render(ground, view.Sight(cell), highlight, terrain, deck, terrainModel, appearance?.DeckMaterial,
                    indicator, selectedTile, reserved, targeted, fog.Mask, fog.OriginSize, appearance?.ContinuousGround ?? false);
            }

        }
    }
}
