using System;

namespace TurnZero
{
    public static class BattleTerrain
    {
        public static bool TryFindWall(GameRules rules, GridCell from, GridCell to, out GridCell wall)
        {
            if (rules.Walls == null || rules.Walls.Length == 0)
            {
                wall = default;
                return false;
            }

            int dx = Math.Abs(to.X - from.X);
            int dy = Math.Abs(to.Y - from.Y);
            int stepX = Math.Sign(to.X - from.X);
            int stepY = Math.Sign(to.Y - from.Y);
            int crossedX = 0;
            int crossedY = 0;
            GridCell cell = from;

            while (cell != to)
            {
                // Compare boundary crossing times by cross multiplication so corner ties are exact.
                long nextX = (2L * crossedX + 1) * dy;
                long nextY = (2L * crossedY + 1) * dx;

                if (nextX == nextY)
                {
                    GridCell horizontal = new GridCell(cell.X + stepX, cell.Y);
                    GridCell vertical = new GridCell(cell.X, cell.Y + stepY);
                    if (rules.TerrainAt(horizontal) == TerrainKind.Wall && rules.TerrainAt(vertical) == TerrainKind.Wall)
                    {
                        wall = horizontal;
                        return true;
                    }
                }

                if (nextX <= nextY)
                {
                    cell.X += stepX;
                    crossedX++;
                }

                if (nextY <= nextX)
                {
                    cell.Y += stepY;
                    crossedY++;
                }

                if (rules.TerrainAt(cell) == TerrainKind.Wall)
                {
                    wall = cell;
                    return true;
                }
            }

            wall = default;
            return false;
        }
    }
}
