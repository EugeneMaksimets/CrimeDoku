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
    public class GridLinesLayoutTests
    {
        // A 2 x 2 room: one line between each pair of neighbours (2 vertical, 2 horizontal).
        [Test]
        public void CalculateLines_OneRoom2x2_LineBetweenEveryTwoNeighbours()
        {
            // Arrange
            GridData grid = CreateGrid(new[,]
            {
                { 1, 1 },
                { 1, 1 }
            });

            // Act
            IReadOnlyList<GridLine> lines = GridLinesLayout.CalculateLines(grid);

            // Assert
            Assert.AreEqual(4, lines.Count);
            AssertHasLine(lines, new Vector2(0.5f, 0f), false);
            AssertHasLine(lines, new Vector2(0.5f, 1f), false);
            AssertHasLine(lines, new Vector2(0f, 0.5f), true);
            AssertHasLine(lines, new Vector2(1f, 0.5f), true);
        }

        // The outer side of the map has a wall, not a line.
        [Test]
        public void CalculateLines_OneCell_NoLines()
        {
            CollectionAssert.IsEmpty(GridLinesLayout.CalculateLines(CreateGrid(new[,] { { 1 } })));
        }

        // Between two rooms there is a wall, so no line.
        [Test]
        public void CalculateLines_TwoRooms_NoLineBetweenThem()
        {
            // Arrange
            GridData grid = CreateGrid(new[,] { { 1, 2 } });

            // Act
            IReadOnlyList<GridLine> lines = GridLinesLayout.CalculateLines(grid);

            // Assert
            CollectionAssert.IsEmpty(lines);
        }

        [Test]
        public void CalculateLines_CellsWithoutRoom_NoLineBetweenThem()
        {
            CollectionAssert.IsEmpty(GridLinesLayout.CalculateLines(CreateGrid(new[,] { { 0, 0 } })));
        }

        // A 3 x 1 row: lines are 1 cell long, so the row has two lines, one per inner side.
        [Test]
        public void CalculateLines_Row_OneLinePerInnerSide()
        {
            // Act
            IReadOnlyList<GridLine> lines = GridLinesLayout.CalculateLines(CreateGrid(new[,] { { 1, 1, 1 } }));

            // Assert
            Assert.AreEqual(2, lines.Count);
            Assert.IsTrue(lines.All(line => !line.IsHorizontal));
        }

        // The view colors a line by the floor of its room.
        [Test]
        public void CalculateLines_TwoRooms_EachLineKnowsItsRoom()
        {
            // Arrange
            GridData grid = CreateGrid(new[,]
            {
                { 1, 1, 2, 2 }
            });

            // Act
            IReadOnlyList<GridLine> lines = GridLinesLayout.CalculateLines(grid);

            // Assert
            Assert.AreEqual(1, lines.Single(line => line.Center == new Vector2(0.5f, 0f)).RoomId);
            Assert.AreEqual(2, lines.Single(line => line.Center == new Vector2(2.5f, 0f)).RoomId);
        }

        // A 3 x 3 room has 4 inner corners.
        [Test]
        public void CalculateDots_Room3x3_DotOnEveryInnerCorner()
        {
            // Arrange
            GridData grid = CreateGrid(new[,]
            {
                { 1, 1, 1 },
                { 1, 1, 1 },
                { 1, 1, 1 }
            });

            // Act
            IReadOnlyList<Vector2> dots = GridLinesLayout.CalculateDots(grid);

            // Assert
            CollectionAssert.AreEquivalent(
                new[] { new Vector2(0.5f, 0.5f), new Vector2(1.5f, 0.5f), new Vector2(0.5f, 1.5f), new Vector2(1.5f, 1.5f) },
                dots);
        }

        // Room 2 takes one of the four cells around the corner, so a wall goes through it.
        [Test]
        public void CalculateDots_CornerTouchesAnotherRoom_NoDot()
        {
            // Arrange
            GridData grid = CreateGrid(new[,]
            {
                { 1, 2 },
                { 1, 1 }
            });

            // Act
            IReadOnlyList<Vector2> dots = GridLinesLayout.CalculateDots(grid);

            // Assert
            CollectionAssert.IsEmpty(dots);
        }

        [Test]
        public void CalculateLines_Null_Throws()
        {
            Assert.Throws<ArgumentNullException>(() => GridLinesLayout.CalculateLines(null));
        }

        [Test]
        public void CalculateDots_Null_Throws()
        {
            Assert.Throws<ArgumentNullException>(() => GridLinesLayout.CalculateDots(null));
        }

        private static void AssertHasLine(IReadOnlyList<GridLine> lines, Vector2 center, bool isHorizontal)
        {
            bool found = lines.Any(line => line.Center == center && line.IsHorizontal == isHorizontal);
            Assert.IsTrue(found, $"There is no line at {center} (horizontal: {isHorizontal}).");
        }

        // The rows of the array go from the North, like in a level file,
        // so the test map looks the same as the picture in the code.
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
    }
}
