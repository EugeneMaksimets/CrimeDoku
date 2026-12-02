using System.Collections.Generic;
using System.Linq;
using Crimedoku.Domain.Grid;
using Crimedoku.Domain.Level;
using Crimedoku.Domain.Room;

namespace Crimedoku.Tests.Domain.TestUtils
{
    /// <summary>
    /// Builds a consistent level by default: every room position is also
    /// written into the grid with the room's id. Methods like WithCell
    /// break that consistency on purpose, one violation per test.
    /// </summary>
    internal sealed class LevelBuilder
    {
        private readonly GridCell[,] _cells;
        private readonly List<RoomData> _rooms = new List<RoomData>();

        public LevelBuilder(int width, int height)
        {
            _cells = new GridCell[width, height];
        }

        public LevelBuilder WithRoom(int roomId, params (int x, int y)[] positions)
        {
            foreach ((int x, int y) in positions)
            {
                if (IsInside(x, y))
                    _cells[x, y] = new GridCell(GridCellType.Normal, roomId);
            }

            _rooms.Add(new RoomData(roomId, positions.Select(p => new GridPosition(p.x, p.y))));
            return this;
        }

        public LevelBuilder WithCell(int x, int y, int roomId)
        {
            _cells[x, y] = new GridCell(GridCellType.Normal, roomId);
            return this;
        }

        public LevelBuilder WithNullRoom()
        {
            _rooms.Add(null);
            return this;
        }

        public LevelData Build()
        {
            return new LevelData(new GridData(_cells), _rooms);
        }

        private bool IsInside(int x, int y)
        {
            return x >= 0 && x < _cells.GetLength(0) && y >= 0 && y < _cells.GetLength(1);
        }
    }
}
