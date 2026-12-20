using System;
using System.Collections.Generic;
using Crimedoku.Domain.Grid;
using UnityEngine;

namespace Crimedoku.Presentation.Lighting
{
    /// <summary>
    /// Calculates one warm lamp for every room of the map.
    /// The light is strongest in the middle of a room and gets weaker to its walls,
    /// so every room is a little pool of light and the player sees the rooms at once.
    /// The lamp stands at the average point of the cells of the room, not in the center
    /// of its rectangle: in an L-shaped room the center of the rectangle can be outside the room.
    /// The radius reaches the farthest corner of the room, so no part of it stays dark.
    /// </summary>
    public static class RoomLightLayout
    {
        // From the center of a cell to its side.
        private const float HalfCell = 0.5f;

        /// <summary>
        /// One lamp for each room, in the order of the room ids.
        /// Cells without a room get no lamp: they are not in a correct level.
        /// </summary>
        public static IReadOnlyList<RoomLight> Calculate(GridData grid)
        {
            if (grid == null)
                throw new ArgumentNullException(nameof(grid));

            // Sorted: the same level always gives the lamps in the same order.
            SortedDictionary<int, List<GridPosition>> cellsByRoom = new SortedDictionary<int, List<GridPosition>>();

            for (int x = 0; x < grid.Width; x++)
            {
                for (int y = 0; y < grid.Height; y++)
                {
                    GridPosition position = new GridPosition(x, y);
                    GridCell cell = grid.GetCell(position);

                    if (!cell.HasRoom)
                        continue;

                    if (!cellsByRoom.TryGetValue(cell.RoomId, out List<GridPosition> cells))
                    {
                        cells = new List<GridPosition>();
                        cellsByRoom.Add(cell.RoomId, cells);
                    }

                    cells.Add(position);
                }
            }

            List<RoomLight> lights = new List<RoomLight>();

            foreach (KeyValuePair<int, List<GridPosition>> room in cellsByRoom)
            {
                Vector2 center = GetAveragePoint(room.Value);
                lights.Add(new RoomLight(room.Key, center, GetRadius(room.Value, center)));
            }

            return lights;
        }

        private static Vector2 GetAveragePoint(List<GridPosition> cells)
        {
            Vector2 sum = Vector2.zero;

            foreach (GridPosition cell in cells)
                sum += new Vector2(cell.X, cell.Y);

            return sum / cells.Count;
        }

        // The distance to the far corner of the farthest cell.
        private static float GetRadius(List<GridPosition> cells, Vector2 center)
        {
            float radius = 0f;

            foreach (GridPosition cell in cells)
            {
                Vector2 farCorner = new Vector2(
                    Mathf.Abs(cell.X - center.x) + HalfCell,
                    Mathf.Abs(cell.Y - center.y) + HalfCell);

                radius = Mathf.Max(radius, farCorner.magnitude);
            }

            return radius;
        }
    }
}
