using System;
using System.Collections.Generic;
using Crimedoku.Domain.Grid;
using Crimedoku.Domain.MapObjects;
using UnityEngine;

namespace Crimedoku.Presentation.Grid
{
    /// <summary>
    /// Where the north walls of the rooms show their height, and where the wall decorations hang.
    /// We look at the map from above and a little from the South, so of every wall
    /// above a room we see its front: a strip of wallpaper and wood under the top of the wall.
    /// The strip lies on the top row of the room. The walls on the other sides show no front.
    /// One strip goes along one room: where the room below changes, a new strip begins,
    /// so the wood panels of every room start at its own corner.
    /// The decorations hang by a fixed rule, not by chance: a level always looks the same.
    /// It does not use Unity objects, only numbers, so we can test it without a scene.
    /// </summary>
    public static class NorthWallLayout
    {
        // From the center of a cell to its side.
        private const float HalfCell = 0.5f;

        // The strips from the North to the South, from the West to the East.
        public static IReadOnlyList<GridWallRun> CalculateFaces(GridData grid)
        {
            List<GridWallRun> faces = new List<GridWallRun>();

            foreach (IReadOnlyList<GridPosition> cells in FindFaceCells(grid))
            {
                GridPosition first = cells[0];
                GridPosition last = cells[cells.Count - 1];
                float y = first.Y + HalfCell;

                faces.Add(new GridWallRun(
                    new Vector2(first.X - HalfCell, y),
                    new Vector2(last.X + HalfCell, y)));
            }

            return faces;
        }

        // The cells under a decoration, in the same order as the faces. The view takes
        // the decorations one after another in this order, so neighbours are different.
        // Every second cell of a strip, from the second one: a wall full of pictures looks busy.
        // A strip of one cell gets one too, or a narrow room would always stay empty.
        // No decoration above an object: the cell is already busy, and a tall object
        // (a wardrobe) would hide it anyway.
        public static IReadOnlyList<GridPosition> CalculateDecorCells(GridData grid, IReadOnlyList<MapObject> objects)
        {
            if (objects == null)
                throw new ArgumentNullException(nameof(objects));

            List<GridPosition> decorCells = new List<GridPosition>();

            foreach (IReadOnlyList<GridPosition> cells in FindFaceCells(grid))
            {
                for (int i = 0; i < cells.Count; i++)
                {
                    bool hangsHere = cells.Count == 1 || i % 2 == 1;

                    if (hangsHere && !HasObject(objects, cells[i]))
                        decorCells.Add(cells[i]);
                }
            }

            return decorCells;
        }

        // The cells of every strip, in order. A cell has a strip when it belongs to a room
        // and has a wall on its North side (the edge of the map or another room).
        private static List<IReadOnlyList<GridPosition>> FindFaceCells(GridData grid)
        {
            if (grid == null)
                throw new ArgumentNullException(nameof(grid));

            List<IReadOnlyList<GridPosition>> strips = new List<IReadOnlyList<GridPosition>>();

            for (int y = grid.Height - 1; y >= 0; y--)
            {
                List<GridPosition> strip = null;

                for (int x = 0; x < grid.Width; x++)
                {
                    GridPosition position = new GridPosition(x, y);
                    GridCell cell = grid.GetCell(position);

                    if (!cell.HasRoom || !grid.HasWall(position, Direction.North))
                    {
                        strip = null;
                        continue;
                    }

                    // A wall on the West side means another room (or the edge of the map):
                    // a new strip begins.
                    if (strip == null || grid.HasWall(position, Direction.West))
                    {
                        strip = new List<GridPosition>();
                        strips.Add(strip);
                    }

                    strip.Add(position);
                }
            }

            return strips;
        }

        private static bool HasObject(IReadOnlyList<MapObject> objects, GridPosition position)
        {
            foreach (MapObject mapObject in objects)
            {
                if (mapObject.Contains(position))
                    return true;
            }

            return false;
        }
    }
}
