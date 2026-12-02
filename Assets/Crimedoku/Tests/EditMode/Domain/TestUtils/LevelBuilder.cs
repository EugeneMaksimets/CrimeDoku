using Crimedoku.Domain.Grid;
using Crimedoku.Domain.Level;

namespace Crimedoku.Tests.Domain.TestUtils
{
    /// <summary>
    /// Paints room ids into a grid. Rooms are derived from the grid by LevelData,
    /// so the builder never creates RoomData itself.
    /// </summary>
    internal sealed class LevelBuilder
    {
        private readonly GridCell[,] _cells;

        public LevelBuilder(int width, int height)
        {
            _cells = new GridCell[width, height];
        }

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
