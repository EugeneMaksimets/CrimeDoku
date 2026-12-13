using System;
using System.Collections.Generic;
using Crimedoku.Domain.Character;
using Crimedoku.Domain.Grid;
using Crimedoku.Domain.Level;

namespace Crimedoku.Domain.Solving
{
    /// <summary>
    /// A light placement for the uniqueness solver: it tries many placements,
    /// so it needs a fast "place" and "remove" and nothing else.
    /// It is not PlacementState. PlacementState is the player's board: it has a hand,
    /// checks Blocked cells and returns a result for every move.
    /// SearchPositions has no game rules. The solver checks the cells itself
    /// (Blocked cell, a cell without a room) before it calls Place.
    /// It only keeps one rule that it needs for its own data: one character in a row
    /// and one in a column. Then a busy cell is impossible too.
    /// A wrong call (place twice, remove a character that is not placed) is a bug
    /// in the solver, so it throws an exception.
    /// </summary>
    public sealed class SearchPositions : ICharacterPositions
    {
        // Cell of every placed character. A character without a key is not placed yet.
        // A dictionary, not an array by index: simple first, faster later only after
        // we measure the solver time (see Architecture, "Решатель единственности").
        private readonly Dictionary<int, GridPosition> _positions = new Dictionary<int, GridPosition>();

        // _occupiedRows[y] is true when somebody stands in row y.
        // Two arrays make "is this row free?" one step, without a loop over characters.
        private readonly bool[] _occupiedRows;
        private readonly bool[] _occupiedColumns;

        /// <summary>Size of the square grid: rows and columns are 0 .. GridSize - 1.</summary>
        public int GridSize { get; }

        /// <summary>How many characters stand on the map now.</summary>
        // The solver uses it to see that everybody is placed.
        public int PlacedCount => _positions.Count;

        // A size of 0 or less is a bug in the code: LevelValidator does not let
        // such a level go to the solver.
        public SearchPositions(int gridSize)
        {
            if (gridSize <= 0)
                throw new ArgumentOutOfRangeException(nameof(gridSize), "Grid size must be positive");

            GridSize = gridSize;
            _occupiedRows = new bool[gridSize];
            _occupiedColumns = new bool[gridSize];
        }

        // Like the interface says, it never throws:
        // an unknown or not placed character is just "not on the map".
        public bool TryGetPosition(int characterId, out GridPosition position)
        {
            return _positions.TryGetValue(characterId, out position);
        }

        public bool IsRowFree(int y)
        {
            ThrowIfOutside(y, nameof(y));
            return !_occupiedRows[y];
        }

        public bool IsColumnFree(int x)
        {
            ThrowIfOutside(x, nameof(x));
            return !_occupiedColumns[x];
        }

        public void Place(int characterId, GridPosition position)
        {
            // Id 0 or less is a bug: ids start from 1 (see CharacterData).
            if (characterId <= 0)
                throw new ArgumentOutOfRangeException(nameof(characterId), "Character id must be positive");

            ThrowIfOutside(position.X, nameof(position));
            ThrowIfOutside(position.Y, nameof(position));

            if (_positions.ContainsKey(characterId))
                throw new InvalidOperationException($"Character {characterId} is already placed");

            // We must throw here, not just "allow" it: with two characters in one row,
            // Remove of one of them would mark the row as free, and the data would be wrong.
            if (_occupiedRows[position.Y])
                throw new InvalidOperationException($"Row {position.Y} is not free");

            if (_occupiedColumns[position.X])
                throw new InvalidOperationException($"Column {position.X} is not free");

            _positions.Add(characterId, position);
            _occupiedRows[position.Y] = true;
            _occupiedColumns[position.X] = true;
        }

        public void Remove(int characterId)
        {
            if (!_positions.TryGetValue(characterId, out GridPosition position))
                throw new InvalidOperationException($"Character {characterId} is not placed");

            _positions.Remove(characterId);
            // Safe: Place never lets two characters share a row or a column,
            // so nobody else stands in this row and this column.
            _occupiedRows[position.Y] = false;
            _occupiedColumns[position.X] = false;
        }

        // A snapshot: Solution copies the dictionary, so later Place and Remove
        // do not change a solution that the solver has already found.
        public Solution CreateSolution()
        {
            return new Solution(_positions);
        }

        private void ThrowIfOutside(int index, string paramName)
        {
            if (index < 0 || index >= GridSize)
                throw new ArgumentOutOfRangeException(paramName, $"Index {index} is outside the grid of size {GridSize}");
        }
    }
}
