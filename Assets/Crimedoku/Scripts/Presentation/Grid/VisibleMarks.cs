using System;
using System.Collections.Generic;
using Crimedoku.Domain.Grid;
using Crimedoku.Domain.Marks;
using Crimedoku.Domain.Placement;

namespace Crimedoku.Presentation.Grid
{
    /// <summary>
    /// Which marks the player sees on the map. A mark under a character stays in CellMarks
    /// (it comes back when the character leaves), but it is not drawn: the token covers the cell.
    /// It does not use Unity objects, so it is tested without a scene, and CellMarksView
    /// only draws what it gets.
    /// </summary>
    public static class VisibleMarks
    {
        // In the order of CellMarks.GetMarkedPositions (by row, then by column).
        public static IReadOnlyList<GridPosition> Find(CellMarks marks, PlacementState placement)
        {
            if (marks == null)
                throw new ArgumentNullException(nameof(marks));

            if (placement == null)
                throw new ArgumentNullException(nameof(placement));

            IReadOnlyList<GridPosition> markedPositions = marks.GetMarkedPositions();
            List<GridPosition> visiblePositions = new List<GridPosition>(markedPositions.Count);

            foreach (GridPosition position in markedPositions)
            {
                if (placement.TryGetCharacterAt(position, out _))
                    continue;

                visiblePositions.Add(position);
            }

            return visiblePositions;
        }
    }
}
