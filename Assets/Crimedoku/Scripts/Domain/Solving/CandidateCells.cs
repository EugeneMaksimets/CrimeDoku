using System;
using System.Collections.Generic;
using Crimedoku.Domain.Character;
using Crimedoku.Domain.Clues;
using Crimedoku.Domain.Grid;
using Crimedoku.Domain.Level;

namespace Crimedoku.Domain.Solving
{
    /// <summary>
    /// Finds the cells where a character can stand if we read only its own clues.
    /// The character stands alone on the map: everybody else is in the hand
    /// (see SingleCharacterPosition).
    /// Two users: LevelValidator rule 18 (a starting character has exactly one cell)
    /// and the uniqueness solver (it tries only these cells, and starts with
    /// the character that has the fewest of them).
    /// </summary>
    public static class CandidateCells
    {
        // The caller gives the clues, we do not search them in level.Clues:
        // the validator gives only clues without errors, the solver gives all clues
        // of the character. Clues of other characters are not filtered out here,
        // so pass only the clues of this character.
        // The order of the result is fixed: x in the outer loop, y in the inner one,
        // so tests can check the exact list and the solver works the same every time.
        // An unknown characterId does not throw: the clues just answer for it.
        // A null level or null clues is a bug in the code, so we throw.
        public static IReadOnlyList<GridPosition> Find(LevelData level, int characterId, IReadOnlyList<Clue> clues)
        {
            if (level == null)
                throw new ArgumentNullException(nameof(level));

            if (clues == null)
                throw new ArgumentNullException(nameof(clues));

            List<GridPosition> possiblePositions = new List<GridPosition>();

            for (int x = 0; x < level.Grid.Width; x++)
            {
                for (int y = 0; y < level.Grid.Height; y++)
                {
                    GridPosition position = new GridPosition(x, y);

                    // Blocked cells are skipped: nobody can stand there.
                    if (level.IsBlocked(position))
                        continue;

                    ICharacterPositions characterPositions =
                        new SingleCharacterPosition(characterId, position);

                    if (AreCluesPossible(level, characterPositions, clues))
                        possiblePositions.Add(position);
                }
            }

            return possiblePositions;
        }

        // A cell is possible if no clue says Violated there.
        // Unknown does not remove a cell: "in one room with Boris" says nothing
        // while Boris is in the hand. The solver checks it later, when Boris is placed.
        // One Violated clue is enough to remove the cell.
        private static bool AreCluesPossible(LevelData level, ICharacterPositions positions, IReadOnlyList<Clue> clues)
        {
            foreach (Clue clue in clues)
            {
                if (clue.Evaluate(level, positions) == ClueStatus.Violated)
                    return false;
            }

            return true;
        }
    }
}
