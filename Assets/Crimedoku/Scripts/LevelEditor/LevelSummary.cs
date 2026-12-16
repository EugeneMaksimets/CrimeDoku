using System;
using Crimedoku.Infrastructure.Levels;

namespace Crimedoku.LevelEditor
{
    /// <summary>
    /// A short text about a level for the level editor: the size, the difficulty
    /// and how many rooms, objects, characters and clues it has.
    /// The level can be unfinished or wrong, so this class must never fail on strange data.
    /// </summary>
    public static class LevelSummary
    {
        public static string CreateText(LevelDto level)
        {
            if (level == null)
                throw new ArgumentNullException(nameof(level));

            // The width is the length of the first row, like in LevelMapper.
            // The file can have no rows, or "null" instead of a row.
            int height = level.Grid.Length;
            int width = height > 0 && level.Grid[0] != null ? level.Grid[0].Length : 0;

            return string.Join(
                "\n",
                $"Size: {width} x {height}",
                $"Difficulty: {level.Difficulty}",
                $"Rooms: {level.Rooms.Count}",
                $"Objects: {level.Objects.Count}",
                $"Characters: {level.Characters.Count}",
                $"Clues: {level.Clues.Count}");
        }
    }
}
