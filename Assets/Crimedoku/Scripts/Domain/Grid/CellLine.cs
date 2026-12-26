using System;
using System.Collections.Generic;

namespace Crimedoku.Domain.Grid
{
    /// <summary>
    /// The cells on a straight line between two cells. A finger moves fast, and between
    /// two of its events it can jump over a cell: the line fills these holes,
    /// so a drag of marks has no gaps.
    /// It does not know the grid: the finger can leave the house and come back,
    /// so the cells can be outside, and the caller skips them.
    /// </summary>
    public static class CellLine
    {
        // From "from" to "to", in the order of the finger: without "from" (it was handled
        // by the call before), with "to". The same cell gives an empty list.
        // Every step moves one cell along the longer side, so there are no holes.
        // On a diagonal a step goes by the diagonal: (0, 0) -> (1, 1). The finger has really
        // crossed a corner of a side neighbour, but it gets no mark: the line stays thin.
        public static IReadOnlyList<GridPosition> Between(GridPosition from, GridPosition to)
        {
            if (from == to)
                return Array.Empty<GridPosition>();

            int dx = to.X - from.X;
            int dy = to.Y - from.Y;
            int steps = Math.Max(Math.Abs(dx), Math.Abs(dy));

            List<GridPosition> cells = new List<GridPosition>(steps);

            for (int i = 1; i <= steps; i++)
            {
                // The part of the way: a double, else 1 / 5 would be 0.
                double t = (double)i / steps;

                int x = from.X + (int)Math.Round(dx * t, MidpointRounding.AwayFromZero);
                int y = from.Y + (int)Math.Round(dy * t, MidpointRounding.AwayFromZero);

                cells.Add(new GridPosition(x, y));
            }

            return cells;
        }
    }
}
