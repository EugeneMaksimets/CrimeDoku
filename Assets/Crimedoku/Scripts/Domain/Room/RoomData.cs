using System;
using System.Collections.Generic;
using System.Linq;
using Crimedoku.Domain.Grid;

namespace Crimedoku.Domain.Room
{
    /// <summary>
    /// A room: an id and all cells that belong to it.
    /// Normally you do not create rooms yourself - LevelData creates them from the grid.
    /// </summary>
    public sealed class RoomData
    {
        // We keep the same positions twice, for two different jobs:
        // - HashSet: Contains() is very fast, it does not check every item.
        // - read-only list: safe to give to other code. Nobody can add or remove
        //   items, and nobody can cast it back to our HashSet and change it.
        private readonly HashSet<GridPosition> _positions;
        private readonly IReadOnlyList<GridPosition> _positionsReadOnly;

        // The order of positions is not defined. Do not rely on it.
        public IReadOnlyList<GridPosition> Positions => _positionsReadOnly;

        // Always 1 or more, because 0 means "no room" (see GridCell.NoRoom).
        public int RoomId { get; }

        public RoomData(int id, IEnumerable<GridPosition> positions)
        {
            if (id <= 0)
                throw new ArgumentOutOfRangeException(nameof(id));

            if (positions == null)
                throw new ArgumentNullException(nameof(positions));

            // HashSet removes duplicate positions automatically.
            var roomPositions = new HashSet<GridPosition>(positions);
            if (roomPositions.Count == 0)
                throw new ArgumentException(
                    "Room must contain at least one position.",
                    nameof(positions));

            RoomId = id;
            _positions = roomPositions;

            // Copy from the HashSet (not from the input), so duplicates are already removed.
            _positionsReadOnly = Array.AsReadOnly(_positions.ToArray());

        }

        public bool Contains(GridPosition position)
        {
            return _positions.Contains(position);
        }
    }
}
