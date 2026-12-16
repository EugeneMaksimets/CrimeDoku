using System;
using System.Linq;
using Crimedoku.Infrastructure.Levels;

namespace Crimedoku.LevelEditor
{
    /// <summary>
    /// Changes the size of the map. The cell (0, 0) in the South-West corner stays in its place:
    /// rows are added and removed in the North, columns in the East. So no object
    /// and no character has to move.
    /// </summary>
    public static class LevelResizer
    {
        // New cells have no room: they are grey, and the author sees what to paint.
        // What is outside the new map is removed. It can not be seen any more,
        // so the author could not delete it. Undo brings it back.
        // Characters are not removed, they only lose the cell: their number is for the author.
        public static void Resize(LevelDto level, int size)
        {
            if (level == null)
                throw new ArgumentNullException(nameof(level));

            if (size < 1)
                throw new ArgumentOutOfRangeException(nameof(size), size, "Size must be positive.");

            // It reads the old grid. Short rows are not a problem: LevelMap returns NoRoom there.
            LevelMap oldMap = new LevelMap(level);
            int[][] grid = new int[size][];

            for (int row = 0; row < size; row++)
            {
                // The first row is the North (the biggest y).
                int y = size - 1 - row;
                grid[row] = new int[size];

                for (int x = 0; x < size; x++)
                    grid[row][x] = oldMap.GetRoomId(x, y);
            }

            level.Grid = grid;

            foreach (ObjectDto mapObject in level.Objects)
            {
                if (mapObject?.Cells != null)
                    mapObject.Cells = mapObject.Cells.Where(cell => LevelCells.IsInside(cell, size, size)).ToArray();
            }

            level.Objects.RemoveAll(item => item?.Cells == null || item.Cells.Length == 0);
            level.Solution.RemoveAll(item => item == null || !LevelCells.IsInside(item.Cell, size, size));
        }
    }
}
