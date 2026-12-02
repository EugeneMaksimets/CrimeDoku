
using System;
using System.Collections.Generic;
using System.Linq;
using Crimedoku.Domain.Grid;
using Crimedoku.Domain.Room;

namespace Crimedoku.Domain.Level
{
    public sealed class LevelData
    {
        public GridData Grid { get; }
        public IReadOnlyList<RoomData> Rooms { get; }

        public LevelData(GridData grid, IEnumerable<RoomData> rooms)
        {
            if (grid == null)
                throw new ArgumentNullException(nameof(grid));

            if (rooms == null)
                throw new ArgumentNullException(nameof(rooms));

            Grid = grid;
            Rooms = Array.AsReadOnly(rooms.ToArray());
        }
    }
}
