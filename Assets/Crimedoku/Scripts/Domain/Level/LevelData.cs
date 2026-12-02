using System;
using System.Collections.Generic;
using System.Linq;
using Crimedoku.Domain.Grid;
using Crimedoku.Domain.Room;

namespace Crimedoku.Domain.Level
{
    public sealed class LevelData
    {
        private readonly Dictionary<int, RoomData> _roomsById;

        public GridData Grid { get; }

        /// <summary>Rooms sorted by RoomId.</summary>
        public IReadOnlyList<RoomData> Rooms { get; }

        public LevelData(GridData grid)
        {
            if (grid == null)
                throw new ArgumentNullException(nameof(grid));

            Grid = grid;

            RoomData[] rooms = BuildRooms(grid);
            Rooms = Array.AsReadOnly(rooms);
            _roomsById = rooms.ToDictionary(room => room.RoomId);
        }

        public bool TryGetRoom(int roomId, out RoomData room)
        {
            return _roomsById.TryGetValue(roomId, out room);
        }

        private static RoomData[] BuildRooms(GridData grid)
        {
            Dictionary<int, List<GridPosition>> positionsByRoomId = new Dictionary<int, List<GridPosition>>();

            for (int x = 0; x < grid.Width; x++)
            {
                for (int y = 0; y < grid.Height; y++)
                {
                    GridPosition position = new GridPosition(x, y);
                    GridCell cell = grid.GetCell(position);

                    if (!cell.HasRoom)
                        continue;

                    if (!positionsByRoomId.TryGetValue(cell.RoomId, out List<GridPosition> positions))
                    {
                        positions = new List<GridPosition>();
                        positionsByRoomId.Add(cell.RoomId, positions);
                    }

                    positions.Add(position);
                }
            }

            return positionsByRoomId
                .OrderBy(pair => pair.Key)
                .Select(pair => new RoomData(pair.Key, pair.Value))
                .ToArray();
        }
    }
}
