namespace Crimedoku.LevelEditor
{
    /// <summary>
    /// Works with one cell from a level file: the array [x, y].
    /// </summary>
    public static class LevelCells
    {
        // The file can have [1], [1, 2, 3] or null by mistake: such a cell is nowhere on the map.
        public static bool IsAt(int[] cell, int x, int y)
        {
            return IsCorrect(cell) && cell[0] == x && cell[1] == y;
        }

        // In the same row or in the same column. The cell itself is in both.
        public static bool IsInSameLine(int[] cell, int x, int y)
        {
            return IsCorrect(cell) && (cell[0] == x || cell[1] == y);
        }

        public static bool IsInside(int[] cell, int width, int height)
        {
            return IsCorrect(cell)
                && cell[0] >= 0 && cell[0] < width
                && cell[1] >= 0 && cell[1] < height;
        }

        private static bool IsCorrect(int[] cell)
        {
            return cell != null && cell.Length == 2;
        }
    }
}
