using System;

namespace Crimedoku.Domain.Grid
{
    /// <summary>
    /// The map of a level: a rectangle of cells, used as cells[x, y].
    /// This is the only place where we store which cell belongs to which room.
    /// After creation the grid can not be changed.
    /// </summary>
    public sealed class GridData
    {
        private readonly GridCell[,] _cells;
        public int Width { get; }
        public int Height { get; }

        public GridData(GridCell[,] cells)
        {
            if (cells == null)
                throw new ArgumentNullException(nameof(cells));

            // First array index is X (column), second is Y (row).
            Width = cells.GetLength(0);
            Height = cells.GetLength(1);

            if (Width == 0 || Height == 0)
                throw new ArgumentException(
                    "Grid dimensions must be greater than zero.",
                    nameof(cells));

            // We copy the array. If we kept the caller's array, the caller could
            // change it later and our "unchangeable" grid would change too.
            _cells = new GridCell[Width, Height];
            Array.Copy(cells, _cells, cells.Length);

        }

        public bool IsInside(GridPosition position)
        {
            return position.X >= 0 &&
            position.X < Width &&
            position.Y >= 0 &&
            position.Y < Height;
        }

        // Throws an exception for a position outside the grid.
        // Call IsInside first if the position can be outside.
        public GridCell GetCell(GridPosition position)
        {
            return IsInside(position)
                ? _cells[position.X, position.Y]
                : throw new ArgumentOutOfRangeException(nameof(position));
        }
    }
}
