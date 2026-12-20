using System;
using System.Collections.Generic;
using System.Linq;
using Crimedoku.Domain.Grid;
using Crimedoku.Presentation.Grid;
using NUnit.Framework;
using UnityEngine;

namespace Crimedoku.Tests.Presentation.Grid
{
    [TestFixture]
    public class GridWallRunsLayoutTests
    {
        // Float numbers are not exact, so we compare them with a small allowed difference.
        private const float Tolerance = 0.0001f;

        // One cell has its center at (0, 0): a post on each corner, a run on each side.
        [Test]
        public void OneCell_FourPostsAndFourRuns()
        {
            // Arrange
            IReadOnlyList<GridWall> walls = CreateGrid(new[,] { { 1 } }).GetWalls();

            // Act
            IReadOnlyList<Vector2> posts = GridWallRunsLayout.CalculatePosts(walls);
            IReadOnlyList<GridWallRun> runs = GridWallRunsLayout.CalculateRuns(walls);

            // Assert
            AssertPoints(posts, new Vector2(-0.5f, -0.5f), new Vector2(0.5f, -0.5f), new Vector2(-0.5f, 0.5f), new Vector2(0.5f, 0.5f));
            Assert.AreEqual(4, runs.Count);
            Assert.IsTrue(runs.All(run => Mathf.Abs(run.Length - 1f) < Tolerance));
        }

        // One room of three cells in a row: no post in the middle of the long walls,
        // and each long wall is one run of length 3, not three pieces.
        [Test]
        public void OneRoomInRow_LongWallsAreOneRun()
        {
            // Arrange
            IReadOnlyList<GridWall> walls = CreateGrid(new[,] { { 1, 1, 1 } }).GetWalls();

            // Act
            IReadOnlyList<Vector2> posts = GridWallRunsLayout.CalculatePosts(walls);
            IReadOnlyList<GridWallRun> runs = GridWallRunsLayout.CalculateRuns(walls);

            // Assert
            Assert.AreEqual(4, posts.Count);
            Assert.AreEqual(4, runs.Count);
            AssertRun(runs, new Vector2(-0.5f, 0.5f), new Vector2(2.5f, 0.5f));   // North
            AssertRun(runs, new Vector2(-0.5f, -0.5f), new Vector2(2.5f, -0.5f)); // South
            AssertRun(runs, new Vector2(-0.5f, -0.5f), new Vector2(-0.5f, 0.5f)); // West
            AssertRun(runs, new Vector2(2.5f, -0.5f), new Vector2(2.5f, 0.5f));   // East
        }

        // Two rooms side by side: the wall between them meets the outer walls (a T),
        // so there is a post there and the outer walls are cut into two runs.
        [Test]
        public void TwoRooms_PostWhereWallsMeet()
        {
            // Arrange
            IReadOnlyList<GridWall> walls = CreateGrid(new[,]
            {
                { 1, 2, 2 },
                { 1, 2, 2 }
            }).GetWalls();

            // Act
            IReadOnlyList<Vector2> posts = GridWallRunsLayout.CalculatePosts(walls);
            IReadOnlyList<GridWallRun> runs = GridWallRunsLayout.CalculateRuns(walls);

            // Assert
            AssertPoints(
                posts,
                new Vector2(-0.5f, -0.5f), new Vector2(0.5f, -0.5f), new Vector2(2.5f, -0.5f),
                new Vector2(-0.5f, 1.5f), new Vector2(0.5f, 1.5f), new Vector2(2.5f, 1.5f));

            Assert.AreEqual(7, runs.Count);
            AssertRun(runs, new Vector2(0.5f, -0.5f), new Vector2(0.5f, 1.5f)); // between the rooms
            AssertRun(runs, new Vector2(0.5f, 1.5f), new Vector2(2.5f, 1.5f));  // North of room 2
        }

        // Four rooms meet in the middle: a cross needs a post too.
        [Test]
        public void FourRooms_PostOnCross()
        {
            // Arrange
            IReadOnlyList<GridWall> walls = CreateGrid(new[,]
            {
                { 1, 2 },
                { 3, 4 }
            }).GetWalls();

            // Act
            IReadOnlyList<Vector2> posts = GridWallRunsLayout.CalculatePosts(walls);

            // Assert
            Assert.AreEqual(9, posts.Count);
            Assert.IsTrue(posts.Any(post => Vector2.Distance(post, new Vector2(0.5f, 0.5f)) < Tolerance));
        }

        // An L-shaped room: the inner corner of the L is a post too.
        [Test]
        public void LShapedRoom_PostOnInnerCorner()
        {
            // Arrange: room 1 is the L, the North-East cell has no room.
            IReadOnlyList<GridWall> walls = CreateGrid(new[,]
            {
                { 1, 0 },
                { 1, 1 }
            }).GetWalls();

            // Act
            IReadOnlyList<Vector2> posts = GridWallRunsLayout.CalculatePosts(walls);

            // Assert
            Assert.IsTrue(posts.Any(post => Vector2.Distance(post, new Vector2(0.5f, 0.5f)) < Tolerance));
        }

        // Every run starts and ends on a post: the posts hide the joints of the runs.
        [Test]
        public void EveryRun_StartsAndEndsOnPost()
        {
            // Arrange
            IReadOnlyList<GridWall> walls = CreateGrid(new[,]
            {
                { 1, 1, 2, 2 },
                { 1, 3, 3, 2 },
                { 4, 4, 3, 2 }
            }).GetWalls();

            // Act
            IReadOnlyList<Vector2> posts = GridWallRunsLayout.CalculatePosts(walls);
            IReadOnlyList<GridWallRun> runs = GridWallRunsLayout.CalculateRuns(walls);

            // Assert
            foreach (GridWallRun run in runs)
            {
                Assert.IsTrue(posts.Any(post => Vector2.Distance(post, run.Start) < Tolerance), $"No post at {run.Start}.");
                Assert.IsTrue(posts.Any(post => Vector2.Distance(post, run.End) < Tolerance), $"No post at {run.End}.");
            }
        }

        // The runs cover every wall piece exactly once: the total length is the number of pieces.
        [Test]
        public void Runs_CoverEveryWallOnce()
        {
            // Arrange
            IReadOnlyList<GridWall> walls = CreateGrid(new[,]
            {
                { 1, 1, 2, 2 },
                { 1, 3, 3, 2 },
                { 4, 4, 3, 2 }
            }).GetWalls();

            // Act
            float length = GridWallRunsLayout.CalculateRuns(walls).Sum(run => run.Length);

            // Assert
            Assert.AreEqual(walls.Count, length, Tolerance);
        }

        [Test]
        public void Run_VerticalOrNot()
        {
            Assert.IsTrue(new GridWallRun(new Vector2(0.5f, -0.5f), new Vector2(0.5f, 1.5f)).IsVertical);
            Assert.IsFalse(new GridWallRun(new Vector2(-0.5f, 0.5f), new Vector2(2.5f, 0.5f)).IsVertical);
        }

        [Test]
        public void NoWalls_NothingToDraw()
        {
            GridWall[] walls = Array.Empty<GridWall>();

            Assert.AreEqual(0, GridWallRunsLayout.CalculatePosts(walls).Count);
            Assert.AreEqual(0, GridWallRunsLayout.CalculateRuns(walls).Count);
        }

        [Test]
        public void Null_Throws()
        {
            Assert.Throws<ArgumentNullException>(() => GridWallRunsLayout.CalculatePosts(null));
            Assert.Throws<ArgumentNullException>(() => GridWallRunsLayout.CalculateRuns(null));
        }

        // The rows of the array go from the North, like in a level file,
        // so the test map looks the same as the picture in the code. 0 is a cell without a room.
        private static GridData CreateGrid(int[,] rows)
        {
            int height = rows.GetLength(0);
            int width = rows.GetLength(1);
            GridCell[,] cells = new GridCell[width, height];

            for (int row = 0; row < height; row++)
            {
                for (int x = 0; x < width; x++)
                    cells[x, height - 1 - row] = new GridCell(rows[row, x]);
            }

            return new GridData(cells);
        }

        private static void AssertPoints(IReadOnlyList<Vector2> actual, params Vector2[] expected)
        {
            Assert.AreEqual(expected.Length, actual.Count);

            foreach (Vector2 point in expected)
                Assert.IsTrue(actual.Any(p => Vector2.Distance(p, point) < Tolerance), $"No point {point}.");
        }

        private static void AssertRun(IReadOnlyList<GridWallRun> runs, Vector2 start, Vector2 end)
        {
            bool found = runs.Any(run =>
                Vector2.Distance(run.Start, start) < Tolerance
                && Vector2.Distance(run.End, end) < Tolerance);

            Assert.IsTrue(found, $"There is no run from {start} to {end}.");
        }
    }
}
