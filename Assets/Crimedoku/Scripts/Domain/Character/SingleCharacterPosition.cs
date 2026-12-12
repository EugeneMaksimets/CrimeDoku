using System;
using Crimedoku.Domain.Grid;

namespace Crimedoku.Domain.Character
{
    /// <summary>
    /// A placement with only one character on the map: everybody else is "in the hand".
    /// It answers the question "what does a clue say if Anna stands here and nobody else
    /// is placed?". LevelValidator needs it for rule 18 (a starting character: its clues
    /// leave exactly one cell), and the solver will need it later.
    /// A clue about one more character ("in one room with Boris") gives Unknown with it,
    /// because Boris is in the hand.
    /// It does not know the level, so it does not check that the cell is inside the grid:
    /// clues already answer Violated for a cell outside the grid.
    /// </summary>
    public sealed class SingleCharacterPosition : ICharacterPositions
    {
        // The only character on the map.
        public int CharacterId { get; }

        // Its cell. Can be any cell, even outside the grid (see the summary).
        public GridPosition Position { get; }

        // A class, not a readonly struct: callers take it as ICharacterPositions,
        // and a struct would be boxed (copied into a new object) anyway.
        // Id 0 or less is a bug in the code: ids start from 1 (see CharacterData).
        public SingleCharacterPosition(int characterId, GridPosition position)
        {
            if (characterId <= 0)
                throw new ArgumentOutOfRangeException(nameof(characterId), "Character id must be positive");

            CharacterId = characterId;
            Position = position;
        }

        // Like the interface says, it never throws:
        // any other id, even an unknown one, is just "not on the map".
        public bool TryGetPosition(int characterId, out GridPosition position)
        {
            if (characterId == CharacterId)
            {
                position = Position;
                return true;
            }

            // An "out" parameter must get a value on every path.
            // default is (0, 0), a real cell, so callers must look at the returned bool.
            position = default;
            return false;
        }
    }
}
