using System;
using System.Collections.Generic;
using System.Linq;
using Crimedoku.Domain.Grid;

namespace Crimedoku.Domain.Level
{
    public sealed class Solution
    {
        private readonly IReadOnlyDictionary<int, GridPosition> _positionById;
        public IReadOnlyList<int> CharacterIds { get; }
        public Solution(IReadOnlyDictionary<int, GridPosition> positionById)
        {
            if (positionById == null)
                throw new ArgumentNullException(nameof(positionById));

            _positionById = new Dictionary<int, GridPosition>(positionById);

            int[] ids = _positionById.Keys.ToArray();
            Array.Sort(ids);
            CharacterIds = Array.AsReadOnly(ids);
        }

        public bool TryGetPosition(int characterId, out GridPosition position)
        {
            return _positionById.TryGetValue(characterId, out position);
        }
    }
}
