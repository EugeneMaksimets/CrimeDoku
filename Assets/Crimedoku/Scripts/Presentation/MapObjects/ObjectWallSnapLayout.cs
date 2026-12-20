using System;
using Crimedoku.Domain.Grid;
using UnityEngine;

namespace Crimedoku.Presentation.MapObjects
{
    /// <summary>
    /// How far a one-cell object is moved from the center of its cell to stand against a wall.
    /// In a real room a wardrobe or a plant stands against the wall, not in the middle
    /// of the floor tile. This is only a picture: the object still takes its cell in the rules.
    /// The object goes to the inner edge of the wall (the wall covers half of its thickness
    /// on each side of the cell border). In a corner it goes to both walls.
    /// With walls on two opposite sides (a narrow corridor) it stays in the middle on that axis.
    /// It does not use Unity objects, only numbers, so we can test it without a scene.
    /// </summary>
    public static class ObjectWallSnapLayout
    {
        // From the center of a cell to its side.
        private const float HalfCell = 0.5f;

        /// <summary>
        /// content: the drawn part of the picture around the center of the cell
        /// (ObjectShadowLayout.GetContentRect). wallThickness: the same as the walls on the screen.
        /// gap: a small empty space left between the object and the wall.
        /// </summary>
        public static Vector2 Calculate(GridData grid, GridPosition position, Rect content, float wallThickness, float gap)
        {
            if (grid == null)
                throw new ArgumentNullException(nameof(grid));

            if (wallThickness <= 0f || wallThickness >= 1f)
                throw new ArgumentOutOfRangeException(nameof(wallThickness), "The wall must be thinner than a cell.");

            if (gap < 0f)
                throw new ArgumentOutOfRangeException(nameof(gap), "The gap can not be negative.");

            // How far from the center of the cell the object can go before it touches a wall.
            float limit = HalfCell - wallThickness / 2f - gap;

            float x = CalculateAxis(
                grid.HasWall(position, Direction.West),
                grid.HasWall(position, Direction.East),
                content.xMin,
                content.xMax,
                limit);

            float y = CalculateAxis(
                grid.HasWall(position, Direction.South),
                grid.HasWall(position, Direction.North),
                content.yMin,
                content.yMax,
                limit);

            return new Vector2(x, y);
        }

        // low and high: walls on the West and the East side (or the South and the North side).
        private static float CalculateAxis(bool lowWall, bool highWall, float contentMin, float contentMax, float limit)
        {
            // No wall, or walls on both sides: the middle is the best place.
            if (lowWall == highWall)
                return 0f;

            // Only towards the wall, never away from it: an object that already
            // goes under the wall is not moved into the room.
            if (highWall)
                return Mathf.Max(0f, limit - contentMax);

            return Mathf.Min(0f, -limit - contentMin);
        }
    }
}
