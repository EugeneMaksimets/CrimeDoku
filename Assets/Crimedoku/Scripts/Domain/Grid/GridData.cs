using System;

namespace Crimedoku.Domain.Grid
{
    public sealed class GridData
    {
        private readonly GridCell[,] _cells;
        public int Width { get; }
        public int Height { get; }

        public GridData(GridCell[,] cells)
        {
            if (cells == null)
                throw new ArgumentNullException(nameof(cells));

            Width = cells.GetLength(0);
            Height = cells.GetLength(1);

            if (Width == 0 || Height == 0)
                throw new ArgumentException(
                    "Grid dimensions must be greater than zero.",
                    nameof(cells));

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

        public GridCell GetCell(GridPosition position)
        {
            return IsInside(position) 
                ? _cells[position.X, position.Y] 
                : throw new ArgumentOutOfRangeException(nameof(position));
        }
    }
}