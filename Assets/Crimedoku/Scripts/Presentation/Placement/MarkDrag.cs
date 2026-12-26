using System;
using System.Collections.Generic;
using Crimedoku.Domain.Grid;
using Crimedoku.Domain.Level;
using Crimedoku.Domain.Moves;

namespace Crimedoku.Presentation.Placement
{
    /// <summary>
    /// Remembers one drag of marks (crosses) over the map, from its start to its end.
    /// The first cell sets the mode: it was empty -> the drag puts marks, it had a mark ->
    /// the drag removes them. The mode does not change in the middle of the drag.
    /// The marks change at once under the finger, and one Undo takes back the whole drag:
    /// PlacementController opens a move group at the start and closes it at the end.
    /// MarksChanged gives the changed cells in the order of the finger, so later
    /// the marks can appear with an animation one by one.
    /// It knows nothing about the finger and the screen, so we can test it without them.
    /// </summary>
    public sealed class MarkDrag
    {
        private readonly LevelData _level;
        private readonly PlayerMoves _moves;
        private readonly PlacementController _placementController;

        // The last cell under the finger, null: there is no drag now.
        // The line to the next cell starts here.
        private GridPosition? _lastCell;

        // True: the drag puts marks, false: it removes them.
        private bool _marked;

        // Only when some cells really changed: a finger inside one cell
        // or over characters does not make the marks be drawn again.
        public event Action<IReadOnlyList<GridPosition>> MarksChanged;

        public MarkDrag(LevelData level, PlayerMoves moves, PlacementController placementController)
        {
            if (level == null)
                throw new ArgumentNullException(nameof(level));

            if (moves == null)
                throw new ArgumentNullException(nameof(moves));

            if (placementController == null)
                throw new ArgumentNullException(nameof(placementController));

            _level = level;
            _moves = moves;
            _placementController = placementController;
        }

        public bool IsDragging => _lastCell.HasValue;

        // False when a drag is already going on, or the finger is outside the house:
        // a swipe over the empty edge of the screen is not a mark.
        // A start on furniture is fine: furniture gets marks like the floor.
        public bool TryStart(GridPosition cell)
        {
            if (IsDragging)
                return false;

            if (!_level.Grid.IsInside(cell))
                return false;

            // Before the first cell changes: after it the cell would say the other mode.
            _marked = !_moves.Marks.IsMarked(cell);
            _lastCell = cell;
            _placementController.BeginMarkDrag();

            Apply(new[] { cell });
            return true;
        }

        // Not an error without a drag: the finger can send a move after the end.
        // The cells between the last one and this one are marked too, so a fast finger leaves no holes.
        // Cells outside the house are not skipped here: SetMarked skips them.
        public void MoveTo(GridPosition cell)
        {
            if (!IsDragging)
                return;

            // The finger moves inside one cell almost every frame.
            if (cell == _lastCell.Value)
                return;

            IReadOnlyList<GridPosition> line = CellLine.Between(_lastCell.Value, cell);
            _lastCell = cell;

            Apply(line);
        }

        // The drag ends before the move, like in DragController: whoever listens
        // to BoardChanged sees that nobody drags now.
        public void Finish()
        {
            if (!IsDragging)
                return;

            _lastCell = null;
            _placementController.EndMarkDrag();
        }

        private void Apply(IEnumerable<GridPosition> cells)
        {
            IReadOnlyList<GridPosition> changed = _placementController.MarkAlongDrag(cells, _marked);

            if (changed.Count > 0)
                MarksChanged?.Invoke(changed);
        }
    }
}
