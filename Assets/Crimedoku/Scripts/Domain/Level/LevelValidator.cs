using System;
using System.Collections.Generic;
using System.Linq;
using Crimedoku.Domain.Grid;
using Crimedoku.Domain.Room;

namespace Crimedoku.Domain.Level
{
    public sealed class LevelValidator
    {
        private static readonly (int dx, int dy)[] Directions = { (0,1), (0,-1), (1,0), (-1,0) };
        public LevelValidationResult Validate(LevelData level)
        {
            if (level == null)
                throw new ArgumentNullException(nameof(level));

            List<string> errors = new List<string>();
            HashSet<int> duplicateRoomIds = new HashSet<int>();
            
            Dictionary<int, RoomData> roomsById = ValidateRooms(level, duplicateRoomIds, errors);

            ValidateGridCells(level, roomsById, duplicateRoomIds, errors);
        
            return new LevelValidationResult(errors);
        }

        private void ValidateGridCells(LevelData level, Dictionary<int, RoomData> roomsById, HashSet<int> duplicateRoomIds, List<string> errors)
        {
            for (int x = 0; x < level.Grid.Width; x++)
            {
                for (int y = 0; y < level.Grid.Height; y++)
                {
                    GridPosition position = new GridPosition(x, y);
                    GridCell cell = level.Grid.GetCell(position);

                    if (!cell.HasRoom)
                        continue;

                    if (duplicateRoomIds.Contains(cell.RoomId))
                        continue;

                    if (!roomsById.TryGetValue(cell.RoomId, out RoomData room))
                    {
                        errors.Add($"GridCell at {position} references non-existent RoomId: {cell.RoomId}");
                        continue;
                    }

                    if (!room.Contains(position))
                        errors.Add($"GridCell at {position} is not contained in RoomData: {cell.RoomId}");
                }
            }
        }

        private Dictionary<int, RoomData> ValidateRooms(LevelData level, HashSet<int> duplicateRoomIds, List<string> errors)
        {
            Dictionary<int, RoomData> roomsById = new Dictionary<int, RoomData>();
            HashSet<GridPosition> occupiedPositions = new HashSet<GridPosition>();

            foreach(RoomData room in level.Rooms)
            {
                bool hasOutOfBoundsPosition = false;
                if(room == null)
                {
                    errors.Add("Room is null");
                    continue;
                }

                if (!roomsById.TryAdd(room.RoomId, room))
                    {
                        errors.Add($"Duplicate room ID: {room.RoomId}");
                        duplicateRoomIds.Add(room.RoomId);
                    }

                foreach(GridPosition position in room.Positions)
                {
                    if(!level.Grid.IsInside(position))
                    {
                        errors.Add($"Room {room.RoomId}: position {position} out of bounds GridData");
                        hasOutOfBoundsPosition = true;
                        continue;
                    }

                    if(!occupiedPositions.Add(position))
                        errors.Add($"Room {room.RoomId}: position {position} is already occupied.");

                    GridCell cell = level.Grid.GetCell(position);
                    if (cell.RoomId != room.RoomId)
                    {
                        errors.Add(
                            $"Room {room.RoomId}: position {position} has mismatched RoomId. " +
                            $"Expected: {room.RoomId}, actual: {cell.RoomId}.");
                    }
                }

                if(!hasOutOfBoundsPosition && !IsRoomConnected(room))
                    errors.Add($"Room {room.RoomId} is disconnected.");
            }
            return roomsById;
        }

        private bool IsRoomConnected(RoomData room)
        {
            GridPosition startPosition = room.Positions.First();
            HashSet<GridPosition> visited = new HashSet<GridPosition>();
            visited.Add(startPosition);

            Queue<GridPosition> queue = new Queue<GridPosition>();
            queue.Enqueue(startPosition);
            while(queue.Count > 0)
            {
                GridPosition current = queue.Dequeue();
                foreach (var(dx, dy) in Directions)
                {
                    GridPosition next = new GridPosition(current.X + dx, current.Y + dy);
                    if (room.Contains(next) && visited.Add(next))
                        queue.Enqueue(next);
                }
            }

            return visited.Count == room.Positions.Count;
        }
    }
}