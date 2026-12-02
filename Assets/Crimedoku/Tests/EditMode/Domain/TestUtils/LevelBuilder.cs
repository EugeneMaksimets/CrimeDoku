using Crimedoku.Domain.Grid;
using Crimedoku.Domain.Level;

namespace Crimedoku.Tests.Domain.TestUtils
{
    /// <summary>
    /// Helper for tests: makes a level in one short line instead of 20 lines of arrays.
    /// Example:
    ///     new LevelBuilder(5, 5).WithRoom(1, (0, 0), (0, 1)).Build();
    /// It only "paints" room ids into the grid. LevelData then creates the rooms
    /// from the grid, exactly like in the real game.
    /// </summary>
    internal sealed class LevelBuilder
    {
        // Starts empty: every cell is Normal and has no room (default GridCell).
        private readonly GridCell[,] _cells;

        public LevelBuilder(int width, int height)
        {
            _cells = new GridCell[width, height];
        }

        // Returns "this", so calls can be chained: .WithRoom(...).WithRoom(...).Build()
        public LevelBuilder WithRoom(int roomId, params (int x, int y)[] positions)
        {
            foreach ((int x, int y) in positions)
                _cells[x, y] = new GridCell(GridCellType.Normal, roomId);

            return this;
        }

        public LevelData Build()
        {
            return new LevelData(new GridData(_cells));
        }
    }
}
