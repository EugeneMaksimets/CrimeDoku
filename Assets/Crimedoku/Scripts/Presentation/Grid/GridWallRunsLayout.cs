using System;
using System.Collections.Generic;
using Crimedoku.Domain.Grid;
using UnityEngine;

namespace Crimedoku.Presentation.Grid
{
    /// <summary>
    /// Turns the one-cell wall pieces of GridData.GetWalls into what we draw:
    /// posts and long straight runs between them.
    /// A post stands on every corner where a wall turns, where walls meet (T or cross)
    /// or where a wall ends. Where a wall only goes straight on, there is no post.
    /// One long run, not many one-cell pieces: the wall picture repeats along the whole run
    /// without a break in its marble veins on every cell.
    /// Both ends of every run are posts, and the posts hide the joints of the runs.
    /// </summary>
    public static class GridWallRunsLayout
    {
        // A corner (i, j) is the point (i - 0.5, j - 0.5): the South-West corner of the cell (i, j).
        private const float HalfCell = 0.5f;

        public static IReadOnlyList<Vector2> CalculatePosts(IReadOnlyList<GridWall> walls)
        {
            WallEdges edges = new WallEdges(walls);
            List<Vector2> posts = new List<Vector2>();

            foreach ((int, int) corner in edges.Corners)
            {
                if (edges.IsPost(corner))
                    posts.Add(ToPoint(corner));
            }

            return posts;
        }

        public static IReadOnlyList<GridWallRun> CalculateRuns(IReadOnlyList<GridWall> walls)
        {
            WallEdges edges = new WallEdges(walls);
            List<GridWallRun> runs = new List<GridWallRun>();

            // A run starts at a post and goes East (or North) until the next post.
            // Between them every corner is "straight on", so the wall never breaks there.
            foreach ((int x, int y) start in edges.Horizontal)
            {
                if (!edges.IsPost(start))
                    continue;

                (int, int) end = (start.x + 1, start.y);

                while (!edges.IsPost(end))
                    end = (end.Item1 + 1, end.Item2);

                runs.Add(new GridWallRun(ToPoint(start), ToPoint(end)));
            }

            foreach ((int x, int y) start in edges.Vertical)
            {
                if (!edges.IsPost(start))
                    continue;

                (int, int) end = (start.x, start.y + 1);

                while (!edges.IsPost(end))
                    end = (end.Item1, end.Item2 + 1);

                runs.Add(new GridWallRun(ToPoint(start), ToPoint(end)));
            }

            return runs;
        }

        private static Vector2 ToPoint((int x, int y) corner)
        {
            return new Vector2(corner.x - HalfCell, corner.y - HalfCell);
        }

        /// <summary>
        /// The walls as edges between corners. A horizontal edge (i, j) goes from the corner (i, j)
        /// to (i + 1, j), a vertical edge (i, j) goes from the corner (i, j) to (i, j + 1).
        /// </summary>
        private sealed class WallEdges
        {
            public HashSet<(int, int)> Horizontal { get; } = new HashSet<(int, int)>();
            public HashSet<(int, int)> Vertical { get; } = new HashSet<(int, int)>();
            public HashSet<(int, int)> Corners { get; } = new HashSet<(int, int)>();

            public WallEdges(IReadOnlyList<GridWall> walls)
            {
                if (walls == null)
                    throw new ArgumentNullException(nameof(walls));

                foreach (GridWall wall in walls)
                    Add(wall);
            }

            // A post is needed everywhere except in the middle of a straight wall:
            // exactly one wall from the West and one to the East, or from the South and to the North.
            public bool IsPost((int x, int y) corner)
            {
                bool west = Horizontal.Contains((corner.x - 1, corner.y));
                bool east = Horizontal.Contains(corner);
                bool south = Vertical.Contains((corner.x, corner.y - 1));
                bool north = Vertical.Contains(corner);

                bool straightAlongX = west && east && !south && !north;
                bool straightAlongY = south && north && !west && !east;

                return (west || east || south || north) && !straightAlongX && !straightAlongY;
            }

            private void Add(GridWall wall)
            {
                int x = wall.Position.X;
                int y = wall.Position.Y;

                switch (wall.Side)
                {
                    case Direction.North:
                        AddHorizontal(x, y + 1);
                        break;

                    case Direction.South:
                        AddHorizontal(x, y);
                        break;

                    case Direction.East:
                        AddVertical(x + 1, y);
                        break;

                    case Direction.West:
                        AddVertical(x, y);
                        break;

                    default:
                        throw new ArgumentOutOfRangeException(nameof(wall), "Invalid side of the wall");
                }
            }

            private void AddHorizontal(int x, int y)
            {
                Horizontal.Add((x, y));
                Corners.Add((x, y));
                Corners.Add((x + 1, y));
            }

            private void AddVertical(int x, int y)
            {
                Vertical.Add((x, y));
                Corners.Add((x, y));
                Corners.Add((x, y + 1));
            }
        }
    }
}
