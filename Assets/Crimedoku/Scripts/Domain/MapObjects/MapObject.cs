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

        // Which picture of its type the object has, for example "garden_bench" for a bench.
        // Only the picture uses it: the rules and the clues read only Type
        // ("sat on a bench" is true for every look of a bench).
        // null means "no look is set": the game then takes the first look of the type
        // that fits the size of the object, so old levels still work.
        // Domain does not know the pictures, so it does not check that this look exists:
        // a test checks it for all levels of the game.
        public string LookId { get; }

        // The same positions as in Positions, but Contains() on a HashSet is very fast.
        private readonly HashSet<GridPosition> _positions;

        public MapObject(int id, MapObjectType type, IEnumerable<GridPosition> positions, string lookId = null)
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

            // null is allowed (no look), but "" or "  " is a mistake in the file,
            // like an empty floor id of a room. Turned into null, it would be lost silently.
            if (lookId != null && string.IsNullOrWhiteSpace(lookId))
                throw new ArgumentException("Look id cannot be empty, use null for no look", nameof(lookId));

            Id = id;
            Type = type;
            LookId = lookId;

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
