using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace TurnZero
{
    internal sealed class LocalMovementHistoryView
    {
        private static readonly int BaseColor = Shader.PropertyToID("_BaseColor");
        private static readonly int ColorProperty = Shader.PropertyToID("_Color");
        private readonly Transform parent;
        private readonly LocalFieldMap map;
        private readonly Material material;
        private readonly MaterialPropertyBlock properties = new MaterialPropertyBlock();
        private readonly List<LineRenderer> lines = new List<LineRenderer>();
        private readonly List<int> owners = new List<int>();
        private readonly Dictionary<int, BattleMovementTrace> lastMoves = new Dictionary<int, BattleMovementTrace>();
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

        internal void Render(BattleSession session)
        {
            if (match != session.Match || player != session.Player || revision != session.MovementRevision)
            {
                match = session.Match;
                player = session.Player;
                revision = session.MovementRevision;
                Rebuild(session.MovementHistory());
                selected = -1;
            }

            if (selected == session.SelectedId)
            {
                return;
            }

            selected = session.SelectedId;
            for (int i = 0; i < owners.Count; i++)
            {
                int id = owners[i];
                bool highlighted = selected == id;
                bool ally = (id - 1) / GameDefinitions.CharactersPerTeam == player;
                Color team = LocalBattleWorld.Team(ally ? 0 : 1);
                Color color = highlighted ? team : Color.Lerp(team, new Color(0.18f, 0.22f, 0.26f), 0.48f);
                properties.SetColor(BaseColor, color);
                properties.SetColor(ColorProperty, color);
                lines[i].SetPropertyBlock(properties);
                lines[i].widthMultiplier = highlighted ? 0.085f : 0.05f;
            }
        }

        private void Rebuild(IReadOnlyList<BattleMovementTrace> history)
        {
            owners.Clear();
            lastMoves.Clear();
            foreach (BattleMovementTrace trace in history)
            {
                lastMoves[trace.ActorId] = trace;
                if (!trace.IsPortal && trace.Source.HasValue && trace.Target.HasValue)
                {
                    LineRenderer segment = Line(trace.ActorId, 2);
                    segment.SetPosition(0, Point(trace.Source.Value, trace.ActorId));
                    segment.SetPosition(1, Point(trace.Target.Value, trace.ActorId));
                }
                else
                {
                    float size = trace.IsPortal ? 0.29f : 0.14f;
                    if (trace.Source.HasValue)
                    {
                        Mark(trace.Source.Value, trace.ActorId, size);
                    }

                    if (trace.Target.HasValue)
                    {
                        Mark(trace.Target.Value, trace.ActorId, size);
                    }
                }
            }

            foreach (BattleMovementTrace trace in lastMoves.Values)
            {
                if (!trace.IsPortal && trace.Target.HasValue)
                {
                    Mark(trace.Target.Value, trace.ActorId, 0.24f);
                }
            }

            for (int i = owners.Count; i < lines.Count; i++)
            {
                lines[i].gameObject.SetActive(false);
            }
        }

        private Vector3 Point(GridCell cell, int actor)
        {
            int slot = (actor - 1) % GameDefinitions.CharactersPerTeam;
            float offset = (slot - (GameDefinitions.CharactersPerTeam - 1) * 0.5f) * 0.12f;
            return map.Position(cell) + new Vector3(offset, 0.12f, offset);
        }

        private void Mark(GridCell cell, int actor, float radius)
        {
            LineRenderer marker = Line(actor, 4);
            marker.loop = true;
            Vector3 center = Point(cell, actor);
            marker.SetPosition(0, center + Vector3.forward * radius);
            marker.SetPosition(1, center + Vector3.right * radius);
            marker.SetPosition(2, center + Vector3.back * radius);
            marker.SetPosition(3, center + Vector3.left * radius);
        }

        private LineRenderer Line(int actor, int points)
        {
            int index = owners.Count;
            owners.Add(actor);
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
