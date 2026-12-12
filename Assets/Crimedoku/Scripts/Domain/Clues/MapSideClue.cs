using System;
using Crimedoku.Domain.Character;
using Crimedoku.Domain.Grid;
using Crimedoku.Domain.Level;

namespace Crimedoku.Domain.Clues
{
    /// <summary>
    /// Clue "the character was in the outer column or row on one side of the map",
    /// for example "was in the westmost column" or "was in the top row".
    /// One class with a Direction, like DirectionFromCharacterClue (decision 2026-12-12).
    /// In a correct solution every outer column and row has exactly one character,
    /// so this clue also says "nobody else is there".
    /// The answer depends only on the cell of this character, so it is final.
    /// </summary>
    public sealed class MapSideClue : Clue
    {
        // The side of the map: West = the first column, North = the top row.
        public Direction Side { get; }

        public MapSideClue(int characterId, string textKey, Direction side) : base(characterId, textKey)
        {
            // A cast can turn any int into a Direction, for example (Direction)99 from a broken file.
            if (!Enum.IsDefined(typeof(Direction), side))
                throw new ArgumentOutOfRangeException(nameof(side), "Direction is not a valid direction");

            Side = side;
        }

        protected override bool HasSameData(Clue other)
        {
            return Side == ((MapSideClue)other).Side;
        }

        protected override ClueStatus EvaluateCore(LevelData level, ICharacterPositions positions)
        {
            // Not on the grid yet (in the hand, or not in the solution): we can not say.
            if (!positions.TryGetPosition(CharacterId, out GridPosition characterPosition))
                return ClueStatus.Unknown;

            // Only a broken Solution can have a cell outside the grid. Broken data never
            // makes a clue true, and IsOnSide throws outside the grid, so this check is first.
            // There is no "cell has no room" check on purpose: this clue is about
            // coordinates, not rooms.
            if (!level.Grid.IsInside(characterPosition))
                return ClueStatus.Violated;

            return level.Grid.IsOnSide(characterPosition, Side)
                ? ClueStatus.Satisfied
                : ClueStatus.Violated;
        }
    }
}
