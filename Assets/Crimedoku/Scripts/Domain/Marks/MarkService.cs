using System;
using Crimedoku.Domain.Grid;
using Crimedoku.Domain.Level;
using Crimedoku.Domain.Placement;

namespace Crimedoku.Domain.Marks
{
    /// <summary>
    /// Rules for the player's marks. It works on top of CellMarks:
    /// CellMarks only stores the marks, the service decides if a mark is allowed,
    /// like PlacementService works on top of PlacementState.
    /// Marks are notes, they forbid nothing. Placing a character does not change them:
    /// a mark can stay under a character, the UI just does not draw it there.
    /// A wrong tap is a normal game situation, so it returns a MarkResult
    /// instead of throwing. Exceptions are only for bugs in the code (null).
    /// </summary>
    public sealed class MarkService
    {
        private readonly LevelData _level;
        private readonly PlacementState _placementState;
        private readonly CellMarks _marks;

        // The service gets the states from outside and does not create them.
        // So tests can check CellMarks directly, and later undo can use the same states.
        public MarkService(LevelData level, PlacementState placementState, CellMarks cellMarks)
        {
            if (level == null)
                throw new ArgumentNullException(nameof(level), "Level must not be null");

            if (placementState == null)
                throw new ArgumentNullException(nameof(placementState), "Placement state must not be null");

            if (cellMarks == null)
                throw new ArgumentNullException(nameof(cellMarks), "Cell marks must not be null");

            _level = level;
            _placementState = placementState;
            _marks = cellMarks;
        }

        // A tap on a cell: puts a mark, or removes it if it is already there.
        // The order of the checks is important:
        // 1. Outside the grid is first: IsBlocked does not check the bounds,
        //    it would just say "not blocked".
        // 2. Removing comes before the rules: a mark can always be removed.
        //    Else a mark under a character could never be removed.
        // 3. The rules (furniture, a character) are only for putting a new mark.
        // A wrong tap changes nothing.
        public MarkResult Toggle(GridPosition position)
        {
            if (!_level.Grid.IsInside(position))
                return MarkResult.OutsideGrid;

            if (_marks.IsMarked(position))
            {
                _marks.Unmark(position);
                return MarkResult.Unmarked;
            }

            if (_level.IsBlocked(position))
                return MarkResult.BlockedCell;

            if (_placementState.TryGetCharacterAt(position, out _))
                return MarkResult.OccupiedCell;

            _marks.Mark(position);
            return MarkResult.Marked;
        }
    }
}
