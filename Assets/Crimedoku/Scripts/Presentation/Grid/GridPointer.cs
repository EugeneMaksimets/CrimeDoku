using Crimedoku.Domain.Grid;
using UnityEngine;

namespace Crimedoku.Presentation
{
    /// <summary>
    /// Finds the cell under a point of the world, for example under a tap.
    /// The center of the cell (2, 3) is the point (2, 3), so the cell goes from 1.5 to 2.5
    /// and from 2.5 to 3.5.
    /// It does not check the borders of the house: a point outside gives a cell outside,
    /// and the game rules decide what to do with it.
    /// </summary>
    public static class GridPointer
    {
        // From the center of a cell to its edge.
        private const float HalfCell = 0.5f;

        public static GridPosition ToGridPosition(Vector2 worldPosition)
        {
            // Floor, not a cast to int: (int)-0.7f is 0, so a tap to the left of the house
            // would get into the first cell. Not RoundToInt: it rounds 0.5 to 0, but 1.5 to 2.
            int x = Mathf.FloorToInt(worldPosition.x + HalfCell);
            int y = Mathf.FloorToInt(worldPosition.y + HalfCell);

            return new GridPosition(x, y);
        }
    }
}
