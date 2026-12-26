using System;
using System.Linq;
using Crimedoku.Infrastructure.Levels;

namespace Crimedoku.LevelEditor
{
    /// <summary>
    /// Adds and removes rooms of a level. The cells of a room are painted with RoomBrush.
    /// </summary>
    public static class LevelRooms
    {
        // Returns the id of the new room. It has no cells yet.
        public static int Add(LevelDto level)
        {
            if (level == null)
                throw new ArgumentNullException(nameof(level));

            // The grid can have a room that is not in the list (a mistake in the file).
            // The new room must not take its cells by accident, so we look in the grid too.
            int id = level.Rooms.Where(room => room != null).Select(room => room.Id)
                .Concat(level.Grid.Where(row => row != null).SelectMany(row => row))
                .Append(0)
                .Max() + 1;

            level.Rooms.Add(new RoomDto { Id = id, NameKey = $"room.room_{id}" });

            return id;
        }

        // Removes the room and everything that can not live without it: its cells become cells
        // without a room (the author must paint them again), and the clues about it go away.
        public static void Remove(LevelDto level, int roomId)
        {
            if (level == null)
                throw new ArgumentNullException(nameof(level));

            level.Rooms.RemoveAll(room => room != null && room.Id == roomId);
            level.Clues.RemoveAll(clue => clue != null && clue.RoomId == roomId);

            foreach (int[] row in level.Grid)
            {
                if (row == null)
                    continue;

                for (int x = 0; x < row.Length; x++)
                {
                    if (row[x] == roomId)
                        row[x] = LevelMap.NoRoom;
                }
            }
        }
    }
}
