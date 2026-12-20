using System;
using System.Collections.Generic;
using Crimedoku.Domain.Grid;
using UnityEngine;

namespace Crimedoku.Presentation.Grid
{
    /// <summary>
    /// Calculates where the cell grid is drawn over the floor: thin lines between cells
    /// and small dots where the lines cross.
    /// The grid is drawn by code and not in the floor pictures, so every floor shows
    /// the cells in the same way, and a floor picture can be a simple texture.
    /// Lines and dots are only inside a room: between two rooms there is a wall,
    /// and a line under a wall is not seen anyway.
    /// </summary>
    public static class GridLinesLayout
    {
        // From the center of a cell to its side.
        private const float HalfCell = 0.5f;

        /// <summary>
        /// A line on every side that two cells of the same room share.
        /// </summary>
        public static IReadOnlyList<GridLine> CalculateLines(GridData grid)
        {
            if (grid == null)
                throw new ArgumentNullException(nameof(grid));

            List<GridLine> lines = new List<GridLine>();

            for (int x = 0; x < grid.Width; x++)
            {
                for (int y = 0; y < grid.Height; y++)
                {
                    // Only the East and the North side of each cell:
                    // the West and the South side are the East and the North side of a neighbour.
                    int roomId = grid.GetCell(new GridPosition(x, y)).RoomId;

                    if (IsSameRoom(grid, x, y, x + 1, y))
                        lines.Add(new GridLine(new Vector2(x + HalfCell, y), false, roomId));

                    if (IsSameRoom(grid, x, y, x, y + 1))
                        lines.Add(new GridLine(new Vector2(x, y + HalfCell), true, roomId));
                }
            }

            return lines;
        }

        /// <summary>
        /// A dot on every corner where four cells of the same room meet.
        /// Where a corner touches another room, a wall goes through it and hides the dot.
        /// </summary>
        public static IReadOnlyList<Vector2> CalculateDots(GridData grid)
        {
            if (grid == null)
                throw new ArgumentNullException(nameof(grid));

            List<Vector2> dots = new List<Vector2>();

            // The corner to the North-East of the cell (x, y).
            for (int x = 0; x < grid.Width - 1; x++)
            {
                for (int y = 0; y < grid.Height - 1; y++)
                {
                    bool fourCellsOfOneRoom =
                        IsSameRoom(grid, x, y, x + 1, y)
                        && IsSameRoom(grid, x, y, x, y + 1)
                        && IsSameRoom(grid, x, y, x + 1, y + 1);

                    if (fourCellsOfOneRoom)
                        dots.Add(new Vector2(x + HalfCell, y + HalfCell));
                }
            }

            return dots;
        }

        // False if a cell is outside of the map or has no room: such cells are not drawn as a room.
        private static bool IsSameRoom(GridData grid, int x, int y, int otherX, int otherY)
        {
            GridPosition position = new GridPosition(x, y);
            GridPosition other = new GridPosition(otherX, otherY);

            if (!grid.IsInside(position) || !grid.IsInside(other))
                return false;

            GridCell cell = grid.GetCell(position);

            return cell.HasRoom && cell.RoomId == grid.GetCell(other).RoomId;
        }
    }
}
