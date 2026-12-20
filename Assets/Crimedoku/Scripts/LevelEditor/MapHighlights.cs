using System;
using System.Collections.Generic;
using Crimedoku.Domain.Grid;

namespace Crimedoku.LevelEditor
{
    /// <summary>
    /// Which cells of the editor map have a frame. It is made again after every change,
    /// and the map asks it for every cell. No Unity here, so it is easy to test.
    /// If a cell is in both lists, OtherSolution wins: it shows a real problem of the level.
    /// </summary>
    public sealed class MapHighlights
    {
        public static readonly MapHighlights None =
            new MapHighlights(Array.Empty<GridPosition>(), Array.Empty<GridPosition>());

        private readonly HashSet<GridPosition> _possibleCells;
        private readonly HashSet<GridPosition> _otherSolutionCells;

        public MapHighlights(IEnumerable<GridPosition> possibleCells, IEnumerable<GridPosition> otherSolutionCells)
        {
            if (possibleCells == null)
                throw new ArgumentNullException(nameof(possibleCells));

            if (otherSolutionCells == null)
                throw new ArgumentNullException(nameof(otherSolutionCells));

            _possibleCells = new HashSet<GridPosition>(possibleCells);
            _otherSolutionCells = new HashSet<GridPosition>(otherSolutionCells);
        }

        public CellHighlight Get(int x, int y)
        {
            GridPosition position = new GridPosition(x, y);

            if (_otherSolutionCells.Contains(position))
                return CellHighlight.OtherSolution;

            return _possibleCells.Contains(position) ? CellHighlight.PossibleCell : CellHighlight.None;
        }
    }
}
