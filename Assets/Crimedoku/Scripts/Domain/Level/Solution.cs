using System;
using System.Collections.Generic;
using System.Linq;
using Crimedoku.Domain.Character;
using Crimedoku.Domain.Grid;

namespace Crimedoku.Domain.Level
{
    /// <summary>
    /// The correct answer of a level, made by the level designer: the cell of every character.
    /// It is not PlacementState. PlacementState is what the player has placed right now:
    /// it changes with every move and has a "hand" of characters that are not placed yet.
    /// Solution never changes and is part of the level data. LevelValidator checks it,
    /// and later clues are made from it (a clue must be true for the solution).
    /// </summary>
    public sealed class Solution : ICharacterPositions
    {
        // Our own copy of the input. The key is the character id, so one character
        // can never have two cells: the type of the data does not allow it.
        private readonly IReadOnlyDictionary<int, GridPosition> _positionById;

        /// <summary>Ids of all characters in the solution, sorted by id.</summary>
        // A dictionary does not keep any order, so we sort the ids.
        // Then LevelValidator always reports errors in the same order:
        // good for tests and for the level editor. Like LevelData.Rooms.
        public IReadOnlyList<int> CharacterIds { get; }

        // The constructor does not check the ids or the cells: an unknown character,
        // id 0, a cell outside the grid or on a table are mistakes of the level designer,
        // so LevelValidator reports them. Solution does not know the grid or the characters.
        // An empty solution is allowed for the same reason.
        // A null dictionary is a bug in the code, so we throw here.
        public Solution(IReadOnlyDictionary<int, GridPosition> positionById)
        {
            if (positionById == null)
                throw new ArgumentNullException(nameof(positionById));

            // We copy the dictionary, like LevelData copies its lists: if the caller
            // changes their dictionary later, our solution must not change.
            _positionById = new Dictionary<int, GridPosition>(positionById);

            int[] ids = _positionById.Keys.ToArray();
            Array.Sort(ids);

            // AsReadOnly, not the array itself: nobody can cast it back
            // to an array or a list and change it.
            CharacterIds = Array.AsReadOnly(ids);
        }

        // "Try" pattern, like LevelData.TryGetRoom: returns false if the character
        // has no cell in the solution. It never throws an exception.
        public bool TryGetPosition(int characterId, out GridPosition position)
        {
            return _positionById.TryGetValue(characterId, out position);
        }
    }
}
