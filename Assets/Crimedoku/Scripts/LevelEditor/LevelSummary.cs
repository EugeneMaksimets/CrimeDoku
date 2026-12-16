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

            // LevelMap counts the size, so the text and the drawn map always agree.
            LevelMap map = new LevelMap(level);

            return string.Join(
                "\n",
                $"Size: {map.Width} x {map.Height}",
                $"Difficulty: {level.Difficulty}",
                $"Rooms: {level.Rooms.Count}",
                $"Objects: {level.Objects.Count}",
                $"Characters: {level.Characters.Count}",
                $"Clues: {level.Clues.Count}");
        }
    }
}
