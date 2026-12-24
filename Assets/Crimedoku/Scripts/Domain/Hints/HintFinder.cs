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
    /// Finds the next useful hint for the current player placement.
    /// It compares the placement with the reference LevelData.Solution, not with the rules:
    /// a character can stand where no clue is broken yet, but the solution still can not
    /// be finished from there. The comparison sees it at once. It is fair because the
    /// solution is unique: UniquenessSolver checks it when the level is loaded,
    /// so this class never calls the solver and answers at once.
    /// The victim is always the last hint: where the victim lies is the answer to
    /// the whole case, so a hint may tell it only when every suspect already stands right.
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

            // Priority 1: the first misplaced suspect, in the order of level.Characters.
            // It goes before the hand: if Anna stands wrong and we suggest a cell
            // for somebody else, Anna may block that cell later.
            if (TryFindWrongPlace(level, positions, CharacterRole.Suspect, out Hint hint))
                return hint;

            // Priority 2: the starting suspect that is still in the hand.
            if (TryFindStartingSuspect(level, positions, out hint))
                return hint;

            // Priority 3: the first suspect that is still in the hand.
            if (TryFindInHand(level, positions, CharacterRole.Suspect, out hint))
                return hint;

            // Priority 4: the victim, only now: every suspect stands right.
            // A victim on a wrong cell first, like the suspects.
            if (TryFindWrongPlace(level, positions, CharacterRole.Victim, out hint))
                return hint;

            if (TryFindInHand(level, positions, CharacterRole.Victim, out hint))
                return hint;

            // Everybody stands on the correct cell: nothing to tell.
            return Hint.None();
        }

        private static bool TryFindWrongPlace(
            LevelData level,
            ICharacterPositions positions,
            CharacterRole role,
            out Hint hint)
        {
            foreach (CharacterData character in level.Characters)
            {
                if (character.Role != role)
                    continue;

                if (!positions.TryGetPosition(character.Id, out GridPosition currentPosition))
                    continue;

                // A malformed level may not contain a solution position
                // for this character. Skip it instead of throwing.
                if (!level.Solution.TryGetPosition(character.Id, out GridPosition correctPosition))
                    continue;

                if (!currentPosition.Equals(correctPosition))
                {
                    hint = Hint.WrongPlace(character.Id, currentPosition, correctPosition);
                    return true;
                }
            }

            hint = null;
            return false;
        }

        // The starting suspect has exactly one candidate cell (rule 18 of LevelValidator).
        // It is where a player starts to think, so the hint follows the same path.
        // The same helper as in rule 18 and in the solver (CandidateCells).
        // All clues of the character are used: the level is already valid here,
        // so there are no clues with errors to skip.
        // Only suspects: the victim has no clues (rule 17).
        private static bool TryFindStartingSuspect(LevelData level, ICharacterPositions positions, out Hint hint)
        {
            foreach (CharacterData character in level.Characters)
            {
                if (character.Role != CharacterRole.Suspect)
                    continue;

                // The starting suspect must still be in the hand.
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
                    hint = Hint.PlaceFromHand(character.Id, correctPosition);
                    return true;
                }
            }

            hint = null;
            return false;
        }

        private static bool TryFindInHand(
            LevelData level,
            ICharacterPositions positions,
            CharacterRole role,
            out Hint hint)
        {
            foreach (CharacterData character in level.Characters)
            {
                if (character.Role != role)
                    continue;

                if (positions.TryGetPosition(character.Id, out _))
                    continue;

                if (!level.Solution.TryGetPosition(character.Id, out GridPosition correctPosition))
                    continue;

                hint = Hint.PlaceFromHand(character.Id, correctPosition);
                return true;
            }

            hint = null;
            return false;
        }
    }
}
