using System;
using Crimedoku.Domain.Grid;

namespace Crimedoku.Presentation.Grid
{
    /// <summary>
    /// Calculates where one piece of a wall is drawn and how big it is.
    /// It does not use Unity objects, only numbers, so we can test it without a scene.
    /// </summary>
    public static class GridWallLayout
    {
        // The wall is on the side of the cell, and the side is half a cell from the center.
        private const float HalfCell = 0.5f;

        public static GridWallLayoutResult Calculate(GridWall wall, float thickness)
        {
            if (thickness <= 0f)
                throw new ArgumentOutOfRangeException(nameof(thickness));

            float x = wall.Position.X;
            float y = wall.Position.Y;

            // Where two walls meet, there is a small square (thickness x thickness)
            // that no wall of length 1 covers, and the floor is seen through it.
            // So each piece is longer by half of the thickness at each end.
            // Pieces on one line now cover each other a little, but they have the same color.
            float length = 1f + thickness;

            // North and South walls lie along the X axis: long in width, thin in height.
            // East and West walls stand along the Y axis: thin in width, long in height.
            switch (wall.Side)
            {
                case Direction.North:
                    return new GridWallLayoutResult(x, y + HalfCell, length, thickness);

                case Direction.South:
                    return new GridWallLayoutResult(x, y - HalfCell, length, thickness);

                case Direction.East:
                    return new GridWallLayoutResult(x + HalfCell, y, thickness, length);

                case Direction.West:
                    return new GridWallLayoutResult(x - HalfCell, y, thickness, length);

                default:
                    throw new ArgumentOutOfRangeException(nameof(wall), "Invalid side of the wall");
            }
        }
    }
}
