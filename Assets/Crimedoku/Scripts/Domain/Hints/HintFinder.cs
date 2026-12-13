using System;
using System.Collections.Generic;
using System.Linq;
using Crimedoku.Domain.Character;
using Crimedoku.Domain.Clues;
using Crimedoku.Domain.Grid;
using Crimedoku.Domain.Level;
using Crimedoku.Domain.Solving;

namespace Crimedoku.Domain.Hints
{
    /// <summary>
    /// Finds the next useful hint for the current player placement
    /// It compares the placement with the reference LevelData.Solution, not with the rules:
    /// a character can stand where no clue is broken yet, but the solution still can not
    /// be finished from there. The comparison sees it at once. It is fair because the
    /// solution is unique: UniquenessSolver checks it when the level is loaded,
    /// so this class never calls the solver and answers at once.
    /// Crosses (CellMarks) are not read: they are only the player's notes,
    /// not part of the solution.
    /// A broken level (no cell in Solution for a character) gives no exception:
    /// such a character is skipped.
    /// </summary>
    public static class HintFinder
    {
        // Null arguments are bugs in the code, so we throw.
        public static Hint Find(LevelData level, ICharacterPositions positions)
        {
            if (level == null)
                throw new ArgumentNullException(nameof(level));

            if (positions == null)
                throw new ArgumentNullException(nameof(positions));

            // Priority 1: find the first misplaced character, in the order of
            // level.Characters. It goes before the hand: if Anna stands wrong and
            // we suggest a cell for somebody else, Anna may block that cell later.
            foreach (CharacterData character in level.Characters)
            {
                if (!positions.TryGetPosition(character.Id, out GridPosition currentPosition))
                    continue;

                // A malformed level may not contain a solution position
                // for this character. Skip it instead of throwing.
                if (!level.Solution.TryGetPosition(character.Id, out GridPosition correctPosition))
                    continue;

                if (!currentPosition.Equals(correctPosition))
                {
                    return Hint.WrongPlace(
                        character.Id,
                        currentPosition,
                        correctPosition);
                }
            }

            // Priority 2: find the starting suspect (exactly one candidate cell, rule 18
            // of LevelValidator) that is still in the hand. It is where a player
            // starts to think, so the hint follows the same path.
            // The same helper as in rule 18 and in the solver (CandidateCells).
            // All clues of the character are used: the level is already valid here,
            // so there are no clues with errors to skip.
            // Only suspects: the victim has no clues (rule 17).
            foreach (CharacterData character in level.Characters)
            {
                if (character.Role != CharacterRole.Suspect)
                    continue;

                // The starting character must still be in the hand.
                // Placed means placed correctly here: priority 1 found nobody wrong.
                if (positions.TryGetPosition(character.Id, out _))
                    continue;

                if (!level.Solution.TryGetPosition(character.Id, out GridPosition correctPosition))
                    continue;

                Clue[] characterClues = level.Clues
                    .Where(clue => clue.CharacterId == character.Id)
                    .ToArray();

                IReadOnlyList<GridPosition> candidates = CandidateCells.Find(
                    level,
                    character.Id,
                    characterClues);

                // In a valid level the only candidate is the solution cell
                // (rule 19: every clue is true for the solution).
                // We still return the solution cell: it is the reference answer.
                if (candidates.Count == 1)
                {
                    return Hint.PlaceFromHand(
                        character.Id,
                        correctPosition);
                }
            }

            // Priority 3: suggest the first remaining character in the hand,
            // the victim too: it also has its own cell in the solution.
            foreach (CharacterData character in level.Characters)
            {
                if (positions.TryGetPosition(character.Id, out _))
                    continue;

                if (!level.Solution.TryGetPosition(character.Id, out GridPosition correctPosition))
                    continue;

                return Hint.PlaceFromHand(
                    character.Id,
                    correctPosition);
            }

            // Everybody stands on the correct cell: nothing to tell.
            return Hint.None();
        }
    }
}
