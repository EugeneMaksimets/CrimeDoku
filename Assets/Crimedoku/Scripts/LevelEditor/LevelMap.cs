using System;
using Crimedoku.Infrastructure.Levels;

namespace Crimedoku.LevelEditor
{
    /// <summary>
    /// The map of a level: the size, which room, object and character are in the cell (x, y),
    /// and a way to change the room of a cell. It uses the coordinates of the domain: y = 0 is the South.
    /// The level can be unfinished or wrong (short rows, objects outside the grid...),
    /// so this class must never fail on strange data: such a cell is just empty.
    /// </summary>
    public sealed class LevelMap
    {
        // What GetRoomId returns for a cell without a room. Room ids start from 1.
        public const int NoRoom = 0;

        private readonly LevelDto _level;

        // Rooms and objects are always read from the level, but the size is counted only once.
        // If the grid gets another size, make a new LevelMap.
        public int Width { get; }
        public int Height { get; }

        public LevelMap(LevelDto level)
        {
            if (level == null)
                throw new ArgumentNullException(nameof(level));

            _level = level;

            Height = level.Grid != null ? level.Grid.Length : 0;
            Width = GetLongestRowLength(level.Grid);
        }

        public int GetRoomId(int x, int y)
        {
            if (!HasCell(x, y))
                return NoRoom;

            int roomId = _level.Grid[GetRow(y)][x];

            // A negative id is a mistake in the file, so there is no such room.
            return roomId > 0 ? roomId : NoRoom;
        }

        // null = no object in this cell. If two objects share the cell (it is a mistake
        // in the level), it returns the first one.
        public string GetObjectTypeId(int x, int y)
        {
            if (!HasCell(x, y) || _level.Objects == null)
                return null;

            for (int i = 0; i < _level.Objects.Count; i++)
            {
                ObjectDto mapObject = _level.Objects[i];

                if (mapObject?.Cells == null || string.IsNullOrWhiteSpace(mapObject.Type))
                    continue;

                for (int j = 0; j < mapObject.Cells.Length; j++)
                {
                    if (LevelCells.IsAt(mapObject.Cells[j], x, y))
                        return mapObject.Type;
                }
            }

            return null;
        }

        // Who stands in this cell in the solution, for example "3 boris". null = nobody.
        public string GetCharacterName(int x, int y)
        {
            if (!HasCell(x, y))
                return null;

            int? characterId = LevelCharacters.FindAt(_level, x, y);

            return characterId.HasValue ? LevelNames.OfCharacter(_level, characterId.Value) : null;
        }

        // Returns true if the cell was really changed, so the window knows what to draw again.
        // A cell that is not in the file is not added: the size of the map is another tool.
        public bool SetRoomId(int x, int y, int roomId)
        {
            // Here the id comes from our code and not from the file, so a wrong one is a bug.
            if (roomId <= NoRoom)
                throw new ArgumentOutOfRangeException(nameof(roomId), roomId, "Room id must be positive.");

            if (!HasCell(x, y))
                return false;

            int[] cells = _level.Grid[GetRow(y)];

            if (cells[x] == roomId)
                return false;

            cells[x] = roomId;

            return true;
        }

        // Not only "inside Width x Height": a short row has no cells on the right.
        private bool HasCell(int x, int y)
        {
            if (x < 0 || x >= Width || y < 0 || y >= Height)
                return false;

            int[] cells = _level.Grid[GetRow(y)];

            return cells != null && x < cells.Length;
        }

        // The first row of the file is the North (the biggest y), so the rows go the other way.
        // The only place in the level editor that knows about it.
        private int GetRow(int y)
        {
            return Height - 1 - y;
        }

        // In a correct level all rows have the same length. In a wrong one we take the longest,
        // so the map shows every cell that the file has.
        private static int GetLongestRowLength(int[][] grid)
        {
            if (grid == null)
                return 0;

            int longest = 0;

            for (int row = 0; row < grid.Length; row++)
            {
                if (grid[row] != null)
                    longest = Math.Max(longest, grid[row].Length);
            }

            return longest;
        }
    }
}
