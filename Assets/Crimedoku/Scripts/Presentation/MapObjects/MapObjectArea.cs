using System;
using System.Collections.Generic;
using System.Linq;
using Crimedoku.Domain.Grid;

namespace Crimedoku.Presentation.MapObjects
{
    /// <summary>
    /// The rectangle that an object takes on the map: its size in cells and its center.
    /// A cell (x, y) has its center at the point (x, y) (1 cell = 1 unit),
    /// so a 2 x 1 sofa on (1, 2) and (2, 2) has its center at (1.5, 2).
    /// The picture has its pivot in the center, so it is put exactly there.
    /// LevelValidator allows only rectangles, so the rectangle is the whole object.
    /// </summary>
    public readonly struct MapObjectArea
    {
        public int Width { get; }
        public int Height { get; }
        public float CenterX { get; }
        public float CenterY { get; }

        private MapObjectArea(int width, int height, float centerX, float centerY)
        {
            Width = width;
            Height = height;
            CenterX = centerX;
            CenterY = centerY;
        }

        public static MapObjectArea Of(IReadOnlyList<GridPosition> positions)
        {
            if (positions == null)
                throw new ArgumentNullException(nameof(positions));

            if (positions.Count == 0)
                throw new ArgumentException("An object has at least one cell.", nameof(positions));

            int minX = positions.Min(position => position.X);
            int maxX = positions.Max(position => position.X);
            int minY = positions.Min(position => position.Y);
            int maxY = positions.Max(position => position.Y);

            return new MapObjectArea(
                maxX - minX + 1,
                maxY - minY + 1,
                (minX + maxX) * 0.5f,
                (minY + maxY) * 0.5f);
        }
    }
}
