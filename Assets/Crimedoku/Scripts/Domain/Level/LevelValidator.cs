using System.Collections.Generic;
using System;
using Crimedoku.Domain.Room;
using Crimedoku.Domain.Grid;

namespace Crimedoku.Domain.Level
{
    public sealed class LevelValidator
    {
        public LevelValidationResult Validate(LevelData level)
        {
            if (level == null)
                throw new ArgumentNullException(nameof(level));

            List<string> errors = new List<string>();
            Dictionary<int, RoomData> roomsById = new Dictionary<int, RoomData>();
            HashSet<GridPosition> occupiedPositions = new HashSet<GridPosition>();
            foreach(RoomData room in level.Rooms)
            {
                if(room == null)
                {
                    errors.Add("Room is null");
                    continue;
                }

                if(!roomsById.TryAdd(room.RoomId, room))
                    errors.Add($"Duplicate room ID: {room.RoomId}");

                foreach(GridPosition position in room.GetPositions())
                {
                    if(!level.Grid.IsInside(position))
                    {
                        errors.Add($"Room {room.RoomId}: position {position} out of bounds GridData");
                        continue;
                    }

                    if(!occupiedPositions.Add(position))
                        errors.Add($"Room {room.RoomId}: position {position} is already occupied.");
                }
            }

            for (int x = 0; x < level.Grid.Width; x++)
            {
                for (int y = 0; y < level.Grid.Height; y++)
                {
                    GridPosition position = new GridPosition(x, y);
                    GridCell cell = level.Grid.GetCell(position);

                    if (!cell.HasRoom)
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
            
            return new LevelValidationResult(errors);
        }

        // private bool IsRoomConnected(RoomData room)
        // {
        //     HashSet<GridPosition> setPosition = new HashSet<GridPosition>(room.GetPositions());
        //     Queue<GridPosition> queuePosition = new Queue<GridPosition>(room.GetPositions());
        //     if(setPosition.Count == 1)
        //     {
        //         return true;
        //     }
        // }
    }
}