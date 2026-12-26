using System;
using System.Collections.Generic;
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
    /// Furniture where nobody can stand gets a mark too: the player notes any cell,
    /// and a row or a column of marks stays whole, without holes at the tables.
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
        // 1. Outside the grid is first: CellMarks does not check the bounds,
        //    it would store a mark that nobody can see.
        // 2. Removing comes before the rules: a mark can always be removed.
        //    Else a mark under a character could never be removed.
        // 3. The rules (a character on the cell) are only for putting a new mark.
        //    They are in GetPutProblem, shared with SetMarked.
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

            MarkResult? problem = GetPutProblem(position);
            if (problem != null)
                return problem.Value;

            _marks.Mark(position);
            return MarkResult.Marked;
        }

        // A drag of the finger over several cells. The UI chooses the mode by the first cell:
        // it was empty -> the drag puts marks (marked = true), it was marked -> it removes them.
        // Cells where a mark can not be put (outside the grid, a character)
        // are skipped without an error: if the line just stopped at a character,
        // the player would not understand what happened.
        // Returns only the cells that really changed, in the order of the finger
        // (not sorted, unlike CellMarks.GetMarkedPositions: the UI can animate the marks
        // one by one along the line). Undo needs this list too: it must not touch
        // cells that were already marked before the drag.
        // A cell that the finger passes twice is in the list once:
        // the second Mark (or Unmark) returns false.
        public IReadOnlyList<GridPosition> SetMarked(IEnumerable<GridPosition> positions, bool marked)
        {
            if (positions == null)
                throw new ArgumentNullException(nameof(positions));

            List<GridPosition> changed = new List<GridPosition>();

            foreach (GridPosition position in positions)
            {
                if (marked)
                {
                    if (GetPutProblem(position) != null)
                        continue;

                    if (_marks.Mark(position))
                        changed.Add(position);
                }
                else
                {
                    // No rules here: a mark can always be removed, even under a character.
                    // Outside the grid is not checked either: MarkService never puts
                    // a mark there, so Unmark just returns false and nothing changes.
                    if (_marks.Unmark(position))
                        changed.Add(position);
                }
            }

            return changed;
        }

        // The rules for putting a new mark, shared by Toggle and SetMarked,
        // so the two can never disagree. Returns the problem, or null if a mark is allowed.
        // Removing a mark has no rules, so it is not here.
        // Furniture is not a problem: see the summary of the class.
        private MarkResult? GetPutProblem(GridPosition position)
        {
            if (!_level.Grid.IsInside(position))
                return MarkResult.OutsideGrid;

            if (_placementState.TryGetCharacterAt(position, out _))
                return MarkResult.OccupiedCell;

            return null;
        }
    }
}
