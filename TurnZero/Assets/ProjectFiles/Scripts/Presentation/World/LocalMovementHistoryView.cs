using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace TurnZero
{
    internal sealed class LocalMovementHistoryView
    {
        private readonly Transform parent;
        private readonly LocalFieldMap map;
        private readonly Material material;
        private readonly MaterialPropertyBlock properties = new MaterialPropertyBlock();
        private readonly List<LineRenderer> lines = new List<LineRenderer>();
        private readonly List<GridCell> path = new List<GridCell>();
        private int used;
        private LocalBattleMatch match;
        private int player = -1;
        private int revision = -1;
        private int selected = -1;

        internal LocalMovementHistoryView(Transform parent, LocalFieldMap map, Material material)
        {
            this.parent = parent;
            this.map = map;
            this.material = material;
        }

        internal void Render(BattleSession session, BattleView view)
        {
            if (session.Running || view.Phase != BattlePhase.Planning || session.SelectedId <= 0)
            {
                foreach (LineRenderer line in lines)
                {
                    line.gameObject.SetActive(false);
                }

                selected = -1;
                return;
            }

            if (match == session.Match && player == session.Player &&
                revision == session.MovementRevision && selected == session.SelectedId)
            {
                return;
            }

            match = session.Match;
            player = session.Player;
            revision = session.MovementRevision;
            selected = session.SelectedId;
            Rebuild(session.MovementHistory());
            Color color = LocalFieldIndicatorStyle.MovementHistory((selected - 1) / GameDefinitions.CharactersPerTeam == player);
            for (int i = 0; i < used; i++)
            {
                LocalFieldIndicatorStyle.Apply(lines[i], properties, color,
                    lines[i].loop ? FieldIndicatorKind.Stroke : FieldIndicatorKind.Track);
                lines[i].widthMultiplier = lines[i].loop ? 0.08f : map.Spacing * 0.17f;
            }
        }

        private void Rebuild(IReadOnlyList<BattleMovementTrace> history)
        {
            used = 0;
            path.Clear();
            BattleMovementTrace? lastMove = null;
            foreach (BattleMovementTrace trace in history)
            {
                if (trace.ActorId != selected)
                {
                    continue;
                }

                lastMove = trace;
                if (!trace.IsPortal && trace.Source.HasValue && trace.Target.HasValue)
                {
                    if (path.Count > 0 && path[path.Count - 1] != trace.Source.Value)
                    {
                        FlushPath();
                    }

                    if (path.Count == 0)
                    {
                        path.Add(trace.Source.Value);
                    }

                    path.Add(trace.Target.Value);
                }
                else
                {
                    FlushPath();
                    float size = trace.IsPortal ? map.Spacing * 0.19f : map.Spacing * 0.11f;
                    if (trace.Source.HasValue)
                    {
                        Mark(trace.Source.Value, size);
                    }

                    if (trace.Target.HasValue)
                    {
                        Mark(trace.Target.Value, size);
                    }
                }
            }

            FlushPath();
            if (lastMove.HasValue && !lastMove.Value.IsPortal && lastMove.Value.Target.HasValue)
            {
                Mark(lastMove.Value.Target.Value, map.Spacing * 0.17f);
            }

            for (int i = used; i < lines.Count; i++)
            {
                lines[i].gameObject.SetActive(false);
            }
        }

        private void FlushPath()
        {
            if (path.Count < 2)
            {
                path.Clear();
                return;
            }

            LineRenderer route = Line(path.Count);
            float length = 0;
            for (int i = 0; i < path.Count; i++)
            {
                route.SetPosition(i, Point(path[i]));
                if (i > 0)
                {
                    length += Vector3.Distance(route.GetPosition(i - 1), route.GetPosition(i));
                }
            }

            LocalFieldIndicatorStyle.Track(route, length, map.Spacing);
            path.Clear();
        }

        private Vector3 Point(GridCell cell)
        {
            return map.Position(cell) + Vector3.up * 0.12f;
        }

        private void Mark(GridCell cell, float radius)
        {
            LineRenderer marker = Line(4);
            marker.loop = true;
            Vector3 center = Point(cell);
            marker.SetPosition(0, center + Vector3.forward * radius);
            marker.SetPosition(1, center + Vector3.right * radius);
            marker.SetPosition(2, center + Vector3.back * radius);
            marker.SetPosition(3, center + Vector3.left * radius);
        }

        private LineRenderer Line(int points)
        {
            int index = used++;
            if (index == lines.Count)
            {
                GameObject child = new GameObject("Actual movement", typeof(LineRenderer));
                child.transform.SetParent(parent, false);
                child.transform.localRotation = Quaternion.Euler(90, 0, 0);
                LineRenderer created = child.GetComponent<LineRenderer>();
                created.useWorldSpace = true;
                created.alignment = LineAlignment.TransformZ;
                created.shadowCastingMode = ShadowCastingMode.Off;
                created.receiveShadows = false;
                created.sharedMaterial = material;
                created.widthCurve = AnimationCurve.Constant(0, 1, 1);
                lines.Add(created);
            }

            LineRenderer line = lines[index];
            line.loop = false;
            line.positionCount = points;
            line.gameObject.SetActive(true);
            return line;
        }
    }
}
