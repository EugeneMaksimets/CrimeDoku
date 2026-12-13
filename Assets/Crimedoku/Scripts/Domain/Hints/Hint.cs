using System;
using Crimedoku.Domain.Grid;

namespace Crimedoku.Domain.Hints
{
    /// <summary>
    /// A hint for the player. It contains ids and positions only;
    /// the presentation layer decides how to display and highlight them
    /// ("Anna stands wrong" + the cell where she must stand).
    /// Made only by the factory methods below, so a hint can never be half-filled:
    /// every kind fills exactly its own fields (like SolutionViolation).
    /// A class, not a struct: callers check Kind first, and a default struct
    /// would be a "None" hint that nobody created on purpose.
    /// </summary>
    public sealed class Hint
    {
        public HintKind Kind { get; }

        // The character the hint is about. 0 for None (ids start from 1).
        public int CharacterId { get; }

        // Where the character must stand (from LevelData.Solution).
        // For None it is default (0, 0), a real cell, so look at Kind first.
        public GridPosition CorrectPosition { get; }

        // Where the character stands now. Only for WrongPlace, so the UI can
        // highlight both cells. null for PlaceFromHand (it is in the hand) and None.
        public GridPosition? CurrentPosition { get; }

        private Hint(
            HintKind kind,
            int characterId,
            GridPosition correctPosition,
            GridPosition? currentPosition)
        {
            Kind = kind;
            CharacterId = characterId;
            CorrectPosition = correctPosition;
            CurrentPosition = currentPosition;
        }

        // Nothing to tell: everybody stands on the correct cell
        // (or the level has no solution to compare with).
        public static Hint None()
        {
            return new Hint(HintKind.None, 0, default, null);
        }

        // "This character stands wrong, its place is there".
        // Id 0 or less and equal cells are bugs in HintFinder, so we throw:
        // a character on its correct cell is not a "wrong place".
        public static Hint WrongPlace(
            int characterId,
            GridPosition currentPosition,
            GridPosition correctPosition)
        {
            if (characterId <= 0)
                throw new ArgumentOutOfRangeException(nameof(characterId));

            if (currentPosition.Equals(correctPosition))
                throw new ArgumentException(
                    "Current and correct positions must be different.",
                    nameof(currentPosition));

            return new Hint(
                HintKind.WrongPlace,
                characterId,
                correctPosition,
                currentPosition);
        }

        // "Put this character from the hand on this cell".
        public static Hint PlaceFromHand(int characterId, GridPosition correctPosition)
        {
            if (characterId <= 0)
                throw new ArgumentOutOfRangeException(nameof(characterId));

            return new Hint(
                HintKind.PlaceFromHand,
                characterId,
                correctPosition,
                null);
        }
    }
}
