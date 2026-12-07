using System;
using System.Collections.Generic;
using System.Linq;
using Crimedoku.Domain.Character;
using Crimedoku.Domain.Grid;
using Crimedoku.Domain.MapObjects;
using Crimedoku.Domain.Room;

namespace Crimedoku.Domain.Level
{
    /// <summary>
    /// A level: the grid, the rooms on it, the objects (furniture) and the characters who must stand on it.
    /// The grid is the only source of truth. A room is simply "all cells with
    /// the same RoomId", so LevelData builds the rooms from the grid itself.
    /// Because of this, the grid and the rooms can never disagree with each other.
    /// LevelData does not check game rules (for example, "N characters for an N x N grid") -
    /// that is the job of LevelValidator.
    /// </summary>
    public sealed class LevelData
    {
        // The same RoomData objects as in Rooms, but here we can find a room by id fast.
        private readonly Dictionary<int, RoomData> _roomsById;

        // The same MapObject objects as in Objects, but here we can find the object on a cell fast.
        private readonly Dictionary<GridPosition, MapObject> _objectsByPosition;

        public GridData Grid { get; }

        /// <summary>Rooms sorted by RoomId.</summary>
        public IReadOnlyList<RoomData> Rooms { get; }

        /// <summary>Characters in the same order as they were given.</summary>
        public IReadOnlyList<CharacterData> Characters { get; }

        /// <summary>Objects on the map (sofa, table...) in the same order as they were given.</summary>
        public IReadOnlyList<MapObject> Objects { get; }

        // A wrong number of characters, a wrong number of victims or a repeated id
        // is a mistake of the level designer, so LevelValidator reports it.
        // Bad objects (outside the grid, on top of each other...) are reported by LevelValidator too.
        // A null list or a null item is a bug in the code, so we throw here.
        public LevelData(GridData grid, IReadOnlyList<CharacterData> characters, IReadOnlyList<MapObject> objects)
        {
            if (grid == null)
                throw new ArgumentNullException(nameof(grid));

            if (characters == null)
                throw new ArgumentNullException(nameof(characters));

            if (characters.Any(character => character == null))
                throw new ArgumentException("Characters cannot contain null elements.", nameof(characters));

            if (objects == null)
                throw new ArgumentNullException(nameof(objects));

            if (objects.Any(mapObject => mapObject == null))
                throw new ArgumentException("Map objects cannot contain null elements.", nameof(objects));

            Grid = grid;

            // We copy the list, like GridData copies its cells: if the caller changes
            // their list later, our level must not change.
            Characters = Array.AsReadOnly(characters.ToArray());

            Objects = Array.AsReadOnly(objects.ToArray());
            _objectsByPosition = BuildObjectsByPosition(Objects);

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

        // "Try" pattern, like TryGetRoom: returns false and null if no object stands on the cell.
        // It does not check the grid bounds: outside the grid there is simply no object.
        public bool TryGetObjectAt(GridPosition position, out MapObject mapObject)
        {
            return _objectsByPosition.TryGetValue(position, out mapObject);
        }

        // A cell is Blocked if an object stands on it and nobody can stand on this type
        // of object (a table, not a sofa). Blocked is not stored anywhere - we calculate it
        // from the objects, so it can never disagree with them (one source of truth).
        // It does not check the grid bounds: the caller checks GridData.IsInside first.
        public bool IsBlocked(GridPosition position)
        {
            return TryGetObjectAt(position, out MapObject mapObject) && !mapObject.Type.CanStandOn;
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

        // Builds "cell -> object" from the list of objects.
        // Two objects on the same cell are a mistake of the level designer, LevelValidator
        // reports it. Here we do not throw: the first object in the list keeps the cell,
        // the next one is skipped on this cell. So a bad level can still be loaded and checked.
        private static Dictionary<GridPosition, MapObject> BuildObjectsByPosition(IReadOnlyList<MapObject> objects)
        {
            Dictionary<GridPosition, MapObject> objectsByPosition = new Dictionary<GridPosition, MapObject>();

            foreach (MapObject mapObject in objects)
            {
                foreach (GridPosition position in mapObject.Positions)
                {
                    // TryAdd does nothing (and does not throw) if the cell already has an object.
                    objectsByPosition.TryAdd(position, mapObject);
                }
            }

            return objectsByPosition;
        }
    }
}
