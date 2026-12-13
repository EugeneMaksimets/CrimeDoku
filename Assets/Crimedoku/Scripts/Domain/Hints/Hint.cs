using System;
using Crimedoku.Domain.Grid;

namespace Crimedoku.Domain.Hints
{
    /// <summary>
    /// A hint for the player. It contains ids and positions only;
    /// the presentation layer decides how to display and highlight them.
    /// </summary>
    public sealed class Hint
    {
        public HintKind Kind { get; }
        public int CharacterId { get; }
        public GridPosition CorrectPosition { get; }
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

        public static Hint None()
        {
            return new Hint(HintKind.None, 0, default, null);
        }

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
