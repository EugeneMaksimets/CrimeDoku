using System.Collections.Generic;
using System.Linq;
using Crimedoku.Domain.Character;
using Crimedoku.Domain.Clues;
using Crimedoku.Domain.Grid;
using Crimedoku.Domain.Solving;

namespace Crimedoku.Domain.Level
{
    // Part of LevelValidator. Solution rules: they read level.Solution, so Validate calls them
    // only when there is no blocking error (see IsReadyForSolutionCheck).
    // The order of all rules is in Validate (LevelValidator.cs).
    public sealed partial class LevelValidator
    {
        // Rule: every character has a cell in the solution.
        // The answer must place all N characters, one in each row and column.
        // One error for each character without a cell, so the designer sees all of them.
        private static void ValidateEveryCharacterHasCell(LevelData level, List<LevelValidationError> errors)
        {
            foreach (CharacterData character in level.Characters)
            {
                if (!level.Solution.TryGetPosition(character.Id, out _))
                    errors.Add(LevelValidationError.CharacterNotInSolution(character.Id));
            }
        }

        // Rule: every character in the solution is a character of the level.
        // Most likely a typo of the level designer: the solution has character 4,
        // but the level has 1, 2 and 3. Together with CharacterNotInSolution(3)
        // the designer sees at once where the typo is.
        // The other solution rules skip such characters: they are already reported.
        private static void ValidateSolutionHasOnlyKnownCharacters(LevelData level, List<LevelValidationError> errors)
        {
            // LevelData can not find a character by id, so we make a set of ids.
            // Ids are unique here: DuplicateCharacterId is a blocking error.
            HashSet<int> characterIds = new HashSet<int>(level.Characters.Select(character => character.Id));

            // We go through the solution, not through the characters: the question is
            // "is this solution entry a real character?". The ids are sorted,
            // so the errors always come in the same order.
            foreach (int characterId in level.Solution.CharacterIds)
            {
                if (!characterIds.Contains(characterId))
                    errors.Add(LevelValidationError.SolutionUnknownCharacter(characterId));
            }
        }

        // Rule: every character of the solution stands inside the grid.
        // This is the first rule about cells. The next ones (Blocked, rows and columns,
        // the victim's room) skip cells outside the grid: they are already reported here,
        // and Grid.GetCell throws outside the grid. Like the object rules after ObjectOutsideGrid.
        private static void ValidateSolutionInsideGrid(LevelData level, List<LevelValidationError> errors)
        {
            // We go through the characters, not through the solution, so unknown
            // characters are skipped by themselves (they are already reported
            // as SolutionUnknownCharacter).
            // GetSolutionCellsOnGrid is not used here: this rule needs exactly
            // the cells that it skips.
            foreach (CharacterData character in level.Characters)
            {
                // No cell: already reported as CharacterNotInSolution.
                if (!level.Solution.TryGetPosition(character.Id, out GridPosition position))
                    continue;

                if (!level.Grid.IsInside(position))
                    errors.Add(LevelValidationError.SolutionOutsideGrid(character.Id, position));
            }
        }

        // Rule: no character of the solution stands on a Blocked cell (a table, a wardrobe...).
        // The player can not put a character there, so such a level can never be solved.
        // A sofa is fine: IsBlocked is false for objects you can stand on.
        private static void ValidateSolutionOnFreeCells(LevelData level, List<LevelValidationError> errors)
        {
            // Only cells inside the grid: IsBlocked does not check the grid bounds,
            // so a table outside the grid on the same cell would give a second, confusing error.
            foreach ((CharacterData character, GridPosition position) in GetSolutionCellsOnGrid(level))
            {
                if (level.IsBlocked(position))
                    errors.Add(LevelValidationError.SolutionOnBlockedCell(character.Id, position));
            }
        }

        // Rule: in the solution no row has more than one character.
        // We check "not more than one", not "exactly one": with N characters on an N x N grid
        // it is the same. An empty row means somebody has no cell or stands outside
        // the grid, and that is already reported by other rules.
        // One error for each bad row, not for each extra character: three characters
        // in one row are still one problem.
        // A character on a Blocked cell is counted: it still stands in a real row,
        // and "two in one row" is a different problem from "on a table".
        private static void ValidateSolutionOneCharacterPerRow(LevelData level, List<LevelValidationError> errors)
        {
            // All counted cells are inside the grid, so the row is always
            // from 0 to Height - 1 and can be the index in the array.
            int[] characterCountByRow = new int[level.Grid.Height];

            foreach ((CharacterData _, GridPosition position) in GetSolutionCellsOnGrid(level))
                characterCountByRow[position.Y]++;

            // Going through the array gives the errors in the order of rows: 0, 1, 2...
            for (int row = 0; row < characterCountByRow.Length; row++)
            {
                if (characterCountByRow[row] > 1)
                    errors.Add(LevelValidationError.SolutionRowConflict(row));
            }
        }

        // Rule: in the solution no column has more than one character.
        // The same as ValidateSolutionOneCharacterPerRow, but with X instead of Y.
        private static void ValidateSolutionOneCharacterPerColumn(LevelData level, List<LevelValidationError> errors)
        {
            int[] characterCountByColumn = new int[level.Grid.Width];

            foreach ((CharacterData _, GridPosition position) in GetSolutionCellsOnGrid(level))
                characterCountByColumn[position.X]++;

            for (int column = 0; column < characterCountByColumn.Length; column++)
            {
                if (characterCountByColumn[column] > 1)
                    errors.Add(LevelValidationError.SolutionColumnConflict(column));
            }
        }

        // Rule: in the solution the victim is alone with the killer:
        // the victim's room has exactly VictimRoomCharacterCount characters.
        // Only characters on the grid are counted (see GetSolutionCellsOnGrid).
        // A character on a table is counted: it still stands in this room.
        // If another character is outside the grid, the victim can be alone on the grid -
        // then we report it too: the rule says what it sees on the grid,
        // and the designer sees that one error comes from the other.
        private static void ValidateVictimAloneWithKiller(LevelData level, List<LevelValidationError> errors)
        {
            List<(CharacterData character, GridPosition position)> solutionCells =
                GetSolutionCellsOnGrid(level);

            // There is exactly one victim here: WrongVictimCount is a blocking error.
            CharacterData victim = null;
            GridPosition victimPosition = default;

            foreach ((CharacterData character, GridPosition position) in solutionCells)
            {
                if (character.Role != CharacterRole.Victim)
                    continue;

                victim = character;
                victimPosition = position;
                break;
            }

            // The victim is not in the list: no cell or outside the grid.
            // That is already reported, and the victim has no room to check.
            if (victim == null)
                return;

            // Every cell has a room here: CellHasNoRoom is a blocking error.
            GridCell victimCell = level.Grid.GetCell(victimPosition);
            int victimRoomId = victimCell.RoomId;

            // The victim is counted too, so a correct room gives 2, not 1.
            int characterCountInRoom = 0;

            foreach ((CharacterData _, GridPosition position) in solutionCells)
            {
                GridCell cell = level.Grid.GetCell(position);

                if (cell.RoomId == victimRoomId)
                    characterCountInRoom++;
            }

            if (characterCountInRoom != VictimRoomCharacterCount)
                errors.Add(LevelValidationError.VictimNotAloneWithKiller(victimRoomId, characterCountInRoom));
        }

        // Rule 19: every clue is true for the solution of the level designer.
        // A false clue means the level has no correct answer: the player places everybody
        // honestly, and the clue is still red.
        // It is a solution rule: it reads level.Solution, so it runs only without
        // blocking errors (with a broken map or two victims the answers are only noise).
        // Only Violated is an error. Unknown on the full solution means the owner or
        // the other character has no cell or is not in the level, and other rules
        // already report that (CharacterNotInSolution, ClueUnknownCharacter).
        // One problem, one error: a clue that already has an error is skipped.
        // For example, "in room 9" with no room 9 is always false, but ClueUnknownRoom
        // already tells the designer the real reason.
        private static void ValidateCluesTrueForSolution(LevelData level, List<LevelValidationError> errors)
        {
            // "for", not "foreach": we need the index for the error.
            for (int clueIndex = 0; clueIndex < level.Clues.Count; clueIndex++)
            {
                if (HasClueError(clueIndex, errors))
                    continue;

                Clue clue = level.Clues[clueIndex];

                // Each clue knows its own rule, so a new kind of clue needs no change here.
                ClueStatus status = clue.Evaluate(level, level.Solution);

                if (status == ClueStatus.Violated)
                    errors.Add(LevelValidationError.ClueFalseForSolution(clueIndex));
            }
        }

        // Rule 18: the level has a starting character, so the player knows where to begin.
        // A suspect is a starting one if its clues, read alone, leave exactly one cell
        // (decision 2026-12-12, variant B: the whole card, not one clue - "in a corner
        // of the kitchen" is two clues that give one cell only together).
        // One error for the whole level, not one per suspect: most suspects are
        // not starting ones, and that is normal.
        // It is a solution rule: the solution is not read, but with a broken map
        // (no rooms, not square) the answer would be only noise.
        // Clues that already have an error are skipped, like in rule 19:
        // "in room 9" with no room 9 says Violated everywhere and would remove every cell.
        private static void ValidateStartingCharacter(LevelData level, List<LevelValidationError> errors)
        {
            foreach (CharacterData character in level.Characters)
            {
                // The victim has no clues (rule 17), so it can not be the starting one.
                if (character.Role != CharacterRole.Suspect)
                    continue;

                // The clues of this character without errors, found once and not on every cell.
                // We go by index, because errors know a clue only by its index.
                List<Clue> characterClues = new List<Clue>();
                for (int clueIndex = 0; clueIndex < level.Clues.Count; clueIndex++)
                {
                    Clue clue = level.Clues[clueIndex];
                    if (clue.CharacterId == character.Id && !HasClueError(clueIndex, errors))
                        characterClues.Add(clue);
                }

                // One starting character is enough.
                // The cells are found by the same helper as in the solver
                // (it reads the clues with this character alone on the map).
                if (CandidateCells.Find(level, character.Id, characterClues).Count == 1)
                    return;
            }

            errors.Add(LevelValidationError.NoStartingCharacter());
        }

        // True if some rule already reported a problem with this clue.
        // Errors that are not about clues have ClueIndex null, and "null == 3" is false,
        // so they never match.
        private static bool HasClueError(int clueIndex, List<LevelValidationError> errors)
        {
            foreach (LevelValidationError error in errors)
            {
                if (error.ClueIndex == clueIndex)
                    return true;
            }

            return false;
        }

        // The characters of the solution that really stand on the grid, with their cells.
        // Most solution rules need exactly this list, so the "who do we skip" logic
        // lives in one place, and all these rules skip the same characters:
        // - unknown characters: we go through level.Characters, so they are not in the loop
        //   (already reported as SolutionUnknownCharacter);
        // - characters without a cell (already reported as CharacterNotInSolution);
        // - characters outside the grid (already reported as SolutionOutsideGrid).
        //   Grid.GetCell throws outside the grid, so the rules can use any cell from this list.
        // The order is the order of level.Characters.
        private static List<(CharacterData character, GridPosition position)> GetSolutionCellsOnGrid(LevelData level)
        {
            List<(CharacterData character, GridPosition position)> cells = new List<(CharacterData character, GridPosition position)>();

            foreach (CharacterData character in level.Characters)
            {
                if (!level.Solution.TryGetPosition(character.Id, out GridPosition position))
                    continue;

                if (!level.Grid.IsInside(position))
                    continue;

                cells.Add((character, position));
            }

            return cells;
        }
    }
}
