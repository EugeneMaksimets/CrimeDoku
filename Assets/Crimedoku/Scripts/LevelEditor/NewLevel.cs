using System;
using System.Collections.Generic;
using System.Linq;
using Crimedoku.Domain.Character;
using Crimedoku.Domain.Level;
using Crimedoku.Infrastructure.Levels;

namespace Crimedoku.LevelEditor
{
    /// <summary>
    /// Makes the first version of a new level: an empty map, two rooms and all characters.
    /// It is not a correct level yet. It is a place to start, so the author does not have to
    /// add the same things by hand every time.
    /// </summary>
    public static class NewLevel
    {
        private const string NamePrefix = "level_";

        // portraitIds: the portraits of the season of the new level (null = no season).
        // Every character gets its own portrait, in the order of the catalog.
        public static LevelDto Create(int size, IReadOnlyList<string> portraitIds = null)
        {
            if (size < LevelValidator.MinGridSize || size > LevelValidator.MaxGridSize)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(size),
                    size,
                    $"Size must be from {LevelValidator.MinGridSize} to {LevelValidator.MaxGridSize}.");
            }

            LevelDto level = new LevelDto
            {
                Version = LevelMapper.SupportedVersion,
                Difficulty = LevelDifficulty.Easy,
                Rooms = new List<RoomDto>(),
                Objects = new List<ObjectDto>(),
                Characters = new List<CharacterDto>(),
                Clues = new List<ClueDto>(),
                Solution = new List<SolutionCellDto>(),

                // All cells are in room 1, so the author paints only the other rooms.
                Grid = Enumerable.Range(0, size).Select(_ => Enumerable.Repeat(1, size).ToArray()).ToArray()
            };

            for (int id = 1; id <= LevelValidator.MinRoomCount; id++)
                level.Rooms.Add(new RoomDto { Id = id, NameKey = $"room.room_{id}" });

            // N characters for an N x N map: one victim, the others are suspects.
            for (int id = 1; id <= size; id++)
            {
                CharacterRole role = id == 1 ? CharacterRole.Victim : CharacterRole.Suspect;
                string portrait = CharacterPortraits.FindFree(level, portraitIds, id);
                level.Characters.Add(LevelCharacters.Create(id, role, portrait));
            }

            return level;
        }

        // "level_001", "level_002" -> "level_003". A missing number in the middle is not used again:
        // the file name is the id of the level, and an old level could have had it.
        public static string FindFreeName(IEnumerable<string> names)
        {
            int last = 0;

            foreach (string name in names)
            {
                if (name.StartsWith(NamePrefix, StringComparison.Ordinal)
                    && int.TryParse(name.Substring(NamePrefix.Length), out int number))
                    last = Math.Max(last, number);
            }

            return $"{NamePrefix}{last + 1:000}";
        }
    }
}
