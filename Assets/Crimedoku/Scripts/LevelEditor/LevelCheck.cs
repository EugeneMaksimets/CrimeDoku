using System;
using System.Collections.Generic;
using System.Linq;
using Crimedoku.Domain.Clues;
using Crimedoku.Domain.Grid;
using Crimedoku.Domain.Level;
using Crimedoku.Domain.MapObjects;
using Crimedoku.Domain.Solving;
using Crimedoku.Infrastructure.Levels;

namespace Crimedoku.LevelEditor
{
    /// <summary>
    /// Checks a level with the same code as the game (LevelMapper and LevelValidator) and
    /// gives the problems as texts. It is fast, so the editor does it after every change.
    /// "Is there only one solution" is not here: the solver can work for a long time.
    /// </summary>
    public sealed class LevelCheck
    {
        // null = the level is so unfinished that the game could not even read it
        // (for example, an empty name). Then Problems has one text: the first mistake.
        public LevelData Level { get; }

        public IReadOnlyList<string> Problems { get; }

        public bool IsValid => Level != null && Problems.Count == 0;

        private LevelCheck(LevelData level, IReadOnlyList<string> problems)
        {
            Level = level;
            Problems = problems;
        }

        public static LevelCheck Run(LevelDto level, IReadOnlyDictionary<string, MapObjectType> objectTypes)
        {
            if (level == null)
                throw new ArgumentNullException(nameof(level));

            if (objectTypes == null)
                throw new ArgumentNullException(nameof(objectTypes));

            LevelData levelData;

            try
            {
                levelData = new LevelMapper().ToLevelData(level, objectTypes);
            }
            catch (LevelFormatException exception)
            {
                return new LevelCheck(null, new[] { exception.Message });
            }

            List<string> problems = new LevelValidator().Validate(levelData).Errors
                .Select(error => Describe(level, error))
                .ToList();

            return new LevelCheck(levelData, problems);
        }

        // In how many cells the suspect can stand if we read only its own clues.
        // 1 = a starting character: the player begins with it, and a level needs at least one.
        // null = we do not know, because the level can not be read.
        public int? CountPossibleCells(int characterId)
        {
            return Level != null ? FindPossibleCells(characterId).Count : (int?)null;
        }

        // The same cells as a list: the editor map puts a frame on them.
        // Empty if the level can not be read.
        public IReadOnlyList<GridPosition> FindPossibleCells(int characterId)
        {
            if (Level == null)
                return Array.Empty<GridPosition>();

            List<Clue> clues = Level.Clues.Where(clue => clue.CharacterId == characterId).ToList();

            return CandidateCells.Find(Level, characterId, clues);
        }

        // The validator knows only numbers. We add names, so the author finds the place faster.
        private static string Describe(LevelDto level, LevelValidationError error)
        {
            string text = error.ToString();

            if (error.ClueIndex.HasValue)
            {
                ClueDto clue = level.Clues[error.ClueIndex.Value];
                return $"{text} ({LevelNames.OfCharacter(level, clue.CharacterId)}: {clue.Type})";
            }

            if (error.CharacterId.HasValue)
                return $"{text} ({LevelNames.OfCharacter(level, error.CharacterId.Value)})";

            if (error.RoomId.HasValue)
                return $"{text} ({LevelNames.OfRoom(level, error.RoomId.Value)})";

            return text;
        }
    }
}
