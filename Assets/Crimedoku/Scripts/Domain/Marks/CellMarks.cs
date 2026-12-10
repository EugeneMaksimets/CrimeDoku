using System.Collections.Generic;
using System.Linq;
using Crimedoku.Domain.Grid;

namespace Crimedoku.Domain.Marks
{
    /// <summary>
    /// The player's marks (crosses) on cells: notes like "nobody can stand here".
    /// Marks forbid nothing: PlacementService and SolutionChecker do not read them.
    /// This class only stores the marks. The rules (grid border, a table,
    /// a character on the cell) are in MarkService, like PlacementState stores
    /// the characters and PlacementService checks the moves.
    /// </summary>
    public sealed class CellMarks
    {
        // A set, not a list: a cell has one mark or none, never two,
        // and "is this cell marked?" is fast without going through all marks.
        private readonly HashSet<GridPosition> _markedPositions = new HashSet<GridPosition>();

        public int Count => _markedPositions.Count;

        public bool IsMarked(GridPosition position) => _markedPositions.Contains(position);

        // Returns true if the cell was not marked before, false if nothing changed.
        // Drag and undo need it: undo must remember only the cells that really changed,
        // or it would also remove marks that were there before the drag.
        public bool Mark(GridPosition position) => _markedPositions.Add(position);

        // Returns true if the cell was marked before, false if nothing changed (see Mark).
        public bool Unmark(GridPosition position) => _markedPositions.Remove(position);

        // A new list each time, so changing it does not change the marks.
        // Sorted by row, then by column: a set has no order, but the UI, the tests
        // and saving must always get the same order.
        public IReadOnlyList<GridPosition> GetMarkedPositions()
        {
            return _markedPositions
                .OrderBy(position => position.Y)
                .ThenBy(position => position.X)
                .ToList();
        }

        // For "Start again": the player's notes go away together with the placement.
        public void ClearAll() => _markedPositions.Clear();
    }
}
