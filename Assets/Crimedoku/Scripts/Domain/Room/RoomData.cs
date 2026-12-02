using System;
using System.Collections.Generic;
using Crimedoku.Domain.Grid;

namespace Crimedoku.Domain.Room
{
    public sealed class RoomData
    {
        private readonly HashSet<GridPosition> _positions;
        public IReadOnlyCollection<GridPosition> Positions => _positions;
        public int RoomId { get; }

        public RoomData(int id, IEnumerable<GridPosition> positions)
        {
            if(id <= 0)
                throw new ArgumentOutOfRangeException(nameof(id));

            if(positions == null)
                throw new ArgumentNullException(nameof(positions));

            var roomPositions = new HashSet<GridPosition>(positions);
            if (roomPositions.Count == 0)
                throw new ArgumentException(
                    "Room must contain at least one position.",
                    nameof(positions));

            RoomId = id;
            _positions = roomPositions;
            
        }

        public bool Contains(GridPosition position)
        {
            return _positions.Contains(position);
        }
    }
}
