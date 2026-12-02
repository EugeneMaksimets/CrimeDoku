using System;
using System.Collections.Generic;
using System.Linq;
using Crimedoku.Domain.Grid;
using Crimedoku.Domain.Room;

namespace Crimedoku.Domain.Level
{
    public sealed class LevelValidator
    {
        private static readonly (int dx, int dy)[] Directions = { (0, 1), (0, -1), (1, 0), (-1, 0) };
        public LevelValidationResult Validate(LevelData level)
        {
            if (level == null)
                throw new ArgumentNullException(nameof(level));

            List<string> errors = new List<string>();

            ValidateConnectivity(level, errors);

            return new LevelValidationResult(errors);
        }

        private static void ValidateConnectivity(LevelData level, List<string> errors)
        {
            foreach (RoomData room in level.Rooms)
            {
                if (!IsRoomConnected(room))
                    errors.Add($"Room {room.RoomId} is disconnected.");
            }
        }

        private static bool IsRoomConnected(RoomData room)
        {
            GridPosition startPosition = room.Positions.First();
            HashSet<GridPosition> visited = new HashSet<GridPosition>();
            visited.Add(startPosition);

            Queue<GridPosition> queue = new Queue<GridPosition>();
            queue.Enqueue(startPosition);
            while (queue.Count > 0)
            {
                GridPosition current = queue.Dequeue();
                foreach (var (dx, dy) in Directions)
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
