using System.Collections.Generic;
using UnityEngine;

namespace TurnZero
{
    public sealed class LocalPathView : MonoBehaviour
    {
        [SerializeField]
        private LocalFieldMap map;
        [SerializeField]
        private LineRenderer pathLine;

        private BattleSession session;
        private LocalMovementHistoryView movement;
        private readonly List<GridCell> points = new List<GridCell>();
        private MaterialPropertyBlock properties;

        public void Bind(BattleSession value)
        {
            session = value;
            properties ??= new MaterialPropertyBlock();
            pathLine.sharedMaterial = session.Configuration.FieldIndicators;
            pathLine.widthCurve = AnimationCurve.Constant(0, 1, 1);
            movement ??= new LocalMovementHistoryView(transform.parent, map, pathLine.sharedMaterial);
        }

        public void Render(BattleView view)
        {
            movement.Render(session, view);
            points.Clear();
            BattleUnit selected = view.FindUnit(session.SelectedId);

            if (!session.Running && view.Phase == BattlePhase.Planning &&
                selected != null && selected.Alive && selected.Owner == view.Player)
            {
                points.Add(selected.Cell);
                BattleOrder order = view.FindOrder(selected.Id);

                if (session.PathPreview.Count > 0)
                {
                    points.AddRange(session.PathPreview);
                }
                else if (session.Armed &&
                    session.HoverCell.HasValue &&
                    (session.Action == BattleAction.Move ||
                    session.Action == BattleAction.Skill &&
                    session.Rules.Characters[selected.Slot].SkillEffect == SkillEffect.StealthMove))
                {
                    points.AddRange(session.Match.Path(selected.Id, session.HoverCell.Value, session.Action == BattleAction.Skill));
                }
                else if (order != null && order.Path.Count > 0)
                {
                    points.AddRange(order.Path);
                }
            }

            pathLine.gameObject.SetActive(points.Count > 1);

            if (points.Count > 1)
            {
                pathLine.positionCount = points.Count;
                float length = 0;
                for (int i = 0; i < points.Count; i++)
                {
                    pathLine.SetPosition(i, map.Position(points[i]) + Vector3.up * 0.18f);
                    if (i > 0)
                    {
                        length += Vector3.Distance(pathLine.GetPosition(i - 1), pathLine.GetPosition(i));
                    }
                }

                bool editing = session.Armed && (session.Action == BattleAction.Move ||
                    session.Action == BattleAction.Skill && session.Rules.Characters[selected.Slot].SkillEffect == SkillEffect.StealthMove);
                LocalFieldIndicatorStyle.Track(pathLine, length, map.Spacing);
                pathLine.widthMultiplier = map.Spacing * 0.28f;
                LocalFieldIndicatorStyle.Apply(pathLine, properties,
                    editing ? LocalFieldIndicatorStyle.Range : LocalFieldIndicatorStyle.Reserved, FieldIndicatorKind.Track);
            }
        }
    }
}
