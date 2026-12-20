using System.Collections.Generic;
using System.Linq;
using Crimedoku.Domain.Character;
using Crimedoku.Domain.Grid;

namespace Crimedoku.Domain.Level
{
    // Part of LevelValidator. Character rules: how many characters, one victim, unique ids, names and portraits.
    // The order of all rules is in Validate (LevelValidator.cs).
    public sealed partial class LevelValidator
    {
        // Rule: an N x N grid has exactly N characters,
        // because one character stands in each row and in each column.
        // If the grid is not square, N is not defined (width or height?).
        // GridNotSquare already reports the problem, so we skip this rule:
        // a second error would only confuse the level designer.
        private static void ValidateCharacterCount(LevelData level, List<LevelValidationError> errors)
        {
            GridData grid = level.Grid;
            if (grid.Width != grid.Height)
                return;

            int expectedCount = grid.Width;
            if (level.Characters.Count != expectedCount)
                errors.Add(LevelValidationError.WrongCharacterCount(level.Characters.Count, expectedCount));
        }

        // Rule: exactly one character is the victim.
        // No victim - there is no murder. Two victims - "alone with the victim" has no meaning.
        private static void ValidateVictimCount(LevelData level, List<LevelValidationError> errors)
        {
            int victimCount = level.Characters.Count(character => character.Role == CharacterRole.Victim);
            if (victimCount != RequiredVictimCount)
                errors.Add(LevelValidationError.WrongVictimCount(victimCount));
        }

        // Rule: every character has its own id.
        // Placement finds characters by id, so two characters with one id can not both be placed.
        // One error for each repeated id, even if the id is used 3 times.
        private static void ValidateCharacterIdsAreUnique(LevelData level, List<LevelValidationError> errors)
        {
            HashSet<int> seenIds = new HashSet<int>();
            HashSet<int> reportedIds = new HashSet<int>();

            foreach (CharacterData character in level.Characters)
            {
                // seenIds.Add returns false if the id was already there - so it is a repeat.
                // reportedIds.Add returns false if we already reported this id.
                if (!seenIds.Add(character.Id) && reportedIds.Add(character.Id))
                    errors.Add(LevelValidationError.DuplicateCharacterId(character.Id));
            }
        }

        // Rule: two characters can not have the same name key.
        // Clues name other characters ("next to Anna"). With two Annas the player
        // can not know which one the clue means.
        // One error for each character whose name was already used by an earlier character,
        // with the id of that later character: the level designer sees exactly
        // whom to rename (three Annas -> two errors). The first one keeps the name.
        // Keys are compared exactly (case matters): they are technical ids,
        // not the text the player reads.
        // Not a blocking error: the solution rules do not read names.
        private static void ValidateCharacterNamesAreUnique(LevelData level, List<LevelValidationError> errors)
        {
            HashSet<string> seenNames = new HashSet<string>();

            foreach (CharacterData character in level.Characters)
            {
                if (!seenNames.Add(character.NameKey))
                    errors.Add(LevelValidationError.DuplicateCharacterName(character.Id));
            }
        }

        // Rule: two characters can not have the same portrait.
        // On the map the player sees only the round portraits of the characters, not their
        // names, so two people with one face can not be told apart.
        // The same way as names: one error for each later character with a used portrait,
        // ids are compared exactly, and it is not a blocking error.
        private static void ValidateCharacterPortraitsAreUnique(LevelData level, List<LevelValidationError> errors)
        {
            HashSet<string> seenPortraits = new HashSet<string>();

            foreach (CharacterData character in level.Characters)
            {
                if (!seenPortraits.Add(character.PortraitId))
                    errors.Add(LevelValidationError.DuplicateCharacterPortrait(character.Id));
            }
        }
    }
}
