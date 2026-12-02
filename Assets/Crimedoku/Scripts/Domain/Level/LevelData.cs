using System;
using System.Collections.Generic;
using System.Linq;
using Crimedoku.Domain.Grid;
using Crimedoku.Domain.Room;

namespace Crimedoku.Domain.Level
{
    /// <summary>
    /// A level map: the grid and the rooms on it.
    /// The grid is the only source of truth. A room is simply "all cells with
    /// the same RoomId", so LevelData builds the rooms from the grid itself.
    /// Because of this, the grid and the rooms can never disagree with each other.
    /// </summary>
    public sealed class LevelData
    {
        // The same RoomData objects as in Rooms, but here we can find a room by id fast.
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

        // "Try" pattern: if the room exists, returns true and puts it into "room".
        // If not, returns false and "room" is null. It never throws an exception.
        // Usage: if (level.TryGetRoom(id, out RoomData room)) { ... }
        public bool TryGetRoom(int roomId, out RoomData room)
        {
            return _roomsById.TryGetValue(roomId, out room);
        }

        // Goes through every cell once and groups cell positions by RoomId.
        // Example: cells with RoomId 1, 1, 2 -> room 1 with two cells, room 2 with one cell.
        // It does NOT check game rules (for example, that a room is connected) -
        // that is the job of LevelValidator.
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

                    // Take the list for this room, or create it if this is the first cell of the room.
                    if (!positionsByRoomId.TryGetValue(cell.RoomId, out List<GridPosition> positions))
                    {
                        positions = new List<GridPosition>();
                        positionsByRoomId.Add(cell.RoomId, positions);
                    }

                    positions.Add(position);
                }
            }

            // Dictionary does not keep any order, so we sort rooms by id.
            // Then Rooms is always in the same order: good for tests, UI and saves.
            return positionsByRoomId
                .OrderBy(pair => pair.Key)
                .Select(pair => new RoomData(pair.Key, pair.Value))
                .ToArray();
        }
    }
}
