using System;
using System.Collections.Generic;
using System.Linq;
using Crimedoku.Domain.Grid;

namespace Crimedoku.Domain.MapObjects
{
    /// <summary>
    /// One concrete object on the map, for example "the sofa in the kitchen".
    /// It can take one cell or more (a sofa can be 2 cells long).
    /// The object does not check game rules (inside the grid, in one room, connected,
    /// not on top of another object). A bad object is a mistake of the level designer,
    /// so LevelValidator reports it. Here we throw only for bugs in the code.
    /// </summary>
    public sealed class MapObject
    {
        // Real ids start from 1. We keep 0 free, like GridCell.NoRoom,
        // so later 0 can mean "no object here".
        // Two objects of the same type (two rugs in one room) have different ids.
        public int Id { get; }

        public MapObjectType Type { get; }

        // The order of positions is not defined. Do not rely on it.
        public IReadOnlyList<GridPosition> Positions { get; }

        // The same positions as in Positions, but Contains() on a HashSet is very fast.
        private readonly HashSet<GridPosition> _positions;

        public MapObject(int id, MapObjectType type, IEnumerable<GridPosition> positions)
        {
            if (id <= 0)
                throw new ArgumentOutOfRangeException(nameof(id));

            if (type == null)
                throw new ArgumentNullException(nameof(type));

            if (positions == null)
                throw new ArgumentNullException(nameof(positions));

            // HashSet removes duplicate positions automatically.
            var objectPositions = new HashSet<GridPosition>(positions);

            // An object without cells can not be drawn or used in a clue: this is a bug.
            if (objectPositions.Count == 0)
                throw new ArgumentException(
                    "Map object must contain at least one position.",
                    nameof(positions));

            Id = id;
            Type = type;

            _positions = objectPositions;

            // Copy from the HashSet (not from the input), so duplicates are already removed.
            Positions = Array.AsReadOnly(_positions.ToArray());
        }

        public bool Contains(GridPosition position)
        {
            return _positions.Contains(position);
        }
    }
}
