using System;
using System.Collections.Generic;
using UnityEngine;

namespace TurnZero
{
    internal static class MovementCameraFraming
    {
        internal static Bounds Select(
            IReadOnlyList<BattleCue> cues, BattleView initial, int vision, Func<GridCell, Vector3> position,
            Func<Bounds, bool> fits, Vector3 currentFocus)
        {
            Dictionary<GridCell, int> movers = new Dictionary<GridCell, int>();
            foreach (BattleCue cue in cues)
            {
                int actor = 1 << (cue.ActorId - 1);
                if (cue.SourceVisible)
                {
                    movers[cue.Source] = movers.GetValueOrDefault(cue.Source) | actor;
                }

                if (cue.TargetVisible)
                {
                    movers[cue.Target] = movers.GetValueOrDefault(cue.Target) | actor;
                }
            }

            List<GridCell> cells = new List<GridCell>(movers.Keys);
            Bounds all = new Bounds(position(cells[0]), Vector3.zero);
            foreach (GridCell cell in cells)
            {
                all.Encapsulate(position(cell));
            }

            if (fits(all))
            {
                return all;
            }

            int allies = ((1 << GameDefinitions.CharactersPerTeam) - 1) << (initial.Player * GameDefinitions.CharactersPerTeam);
            HashSet<GridCell> contacts = FindContacts(cells, movers, initial, allies, vision);
            GridCell[] nearby = cells.ToArray();
            Bounds best = all;
            int bestContact = -1;
            int bestAllies = -1;
            float bestDistance = float.PositiveInfinity;

            // Grow a candidate around every route tile so distant groups cannot pull the frame toward empty space.
            foreach (GridCell center in cells)
            {
                Array.Sort(nearby, (left, right) =>
                {
                    int distance = center.Distance(left).CompareTo(center.Distance(right));
                    if (distance != 0)
                    {
                        return distance;
                    }

                    return left.Y != right.Y ? left.Y.CompareTo(right.Y) : left.X.CompareTo(right.X);
                });

                Bounds group = new Bounds(position(center), Vector3.zero);
                int groupMovers = 0;
                int contact = 0;
                foreach (GridCell cell in nearby)
                {
                    Bounds expanded = group;
                    expanded.Encapsulate(position(cell));

                    if (cell != center && !fits(expanded))
                    {
                        continue;
                    }

                    group = expanded;
                    groupMovers |= movers[cell];
                    if (contacts.Contains(cell))
                    {
                        contact = 1;
                    }
                }

                int count = CountMovers(groupMovers & allies);
                float distanceToCamera = (group.center - currentFocus).sqrMagnitude;
                if (contact > bestContact ||
                    contact == bestContact && (count > bestAllies || count == bestAllies && distanceToCamera < bestDistance))
                {
                    best = group;
                    bestContact = contact;
                    bestAllies = count;
                    bestDistance = distanceToCamera;
                }
            }

            return best;
        }

        private static HashSet<GridCell> FindContacts(
            List<GridCell> cells, Dictionary<GridCell, int> movers, BattleView initial, int allies, int vision)
        {
            HashSet<GridCell> contacts = new HashSet<GridCell>();
            HashSet<GridCell> contestedItems = new HashSet<GridCell>();
            foreach (GroundItem item in initial.Items)
            {
                if (initial.Visible.Contains(item.Cell) &&
                    cells.Exists(cell => cell.Distance(item.Cell) <= 1 && (movers[cell] & allies) != 0) &&
                    cells.Exists(cell => cell.Distance(item.Cell) <= 1 && (movers[cell] & ~allies) != 0))
                {
                    contestedItems.Add(item.Cell);
                }
            }

            foreach (GridCell cell in cells)
            {
                if ((movers[cell] & allies) == 0)
                {
                    continue;
                }

                foreach (BattleUnit unit in initial.Units)
                {
                    if (unit.Owner != initial.Player && unit.Alive && cell.Distance(unit.Cell) <= vision)
                    {
                        contacts.Add(cell);
                        break;
                    }
                }

                foreach (GridCell item in contestedItems)
                {
                    if (cell.Distance(item) <= 1)
                    {
                        contacts.Add(cell);
                        break;
                    }
                }
            }

            return contacts;
        }

        private static int CountMovers(int actors)
        {
            int count = 0;
            while (actors != 0)
            {
                actors &= actors - 1;
                count++;
            }

            return count;
        }
    }
}
