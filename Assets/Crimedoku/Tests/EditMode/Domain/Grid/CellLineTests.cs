using System;
using System.Collections.Generic;
using Crimedoku.Domain.Grid;
using NUnit.Framework;

namespace Crimedoku.Tests.Domain.Grid
{
    /// <summary>
    /// Tests for CellLine: the cells between two cells, for a drag of marks.
    /// The order of the cells is checked too: it is the order of the finger,
    /// and later the marks will appear in it one by one.
    /// </summary>
    [TestFixture]
    public class CellLineTests
    {
        [Test]
        public void Between_SameCell_ReturnsEmpty()
        {
            CollectionAssert.IsEmpty(CellLine.Between(Cell(2, 2), Cell(2, 2)));
        }

        [Test]
        public void Between_NeighbourCell_ReturnsOnlyIt()
        {
            CollectionAssert.AreEqual(new[] { Cell(3, 2) }, CellLine.Between(Cell(2, 2), Cell(3, 2)));
        }

        [Test]
        public void Between_Row_ReturnsCellsInOrder()
        {
            CollectionAssert.AreEqual(
                new[] { Cell(1, 0), Cell(2, 0), Cell(3, 0) },
                CellLine.Between(Cell(0, 0), Cell(3, 0)));
        }

        // Not sorted: the finger goes to the west, so the marks go to the west too.
        [Test]
        public void Between_RowBackwards_ReturnsCellsInOrderOfFinger()
        {
            CollectionAssert.AreEqual(
                new[] { Cell(2, 0), Cell(1, 0), Cell(0, 0) },
                CellLine.Between(Cell(3, 0), Cell(0, 0)));
        }

        [Test]
        public void Between_Column_ReturnsCellsInOrder()
        {
            CollectionAssert.AreEqual(
                new[] { Cell(1, 3), Cell(1, 2), Cell(1, 1) },
                CellLine.Between(Cell(1, 4), Cell(1, 1)));
        }

        [Test]
        public void Between_Diagonal_StepsByDiagonal()
        {
            CollectionAssert.AreEqual(
                new[] { Cell(1, 1), Cell(2, 2) },
                CellLine.Between(Cell(0, 0), Cell(2, 2)));
        }

        // x grows by 0.2 at every step: 0.2 and 0.4 are 0, 0.6 and 0.8 are 1.
        [Test]
        public void Between_SteepLine_ShortSideMovesInTheMiddle()
        {
            CollectionAssert.AreEqual(
                new[] { Cell(0, 1), Cell(0, 2), Cell(1, 3), Cell(1, 4), Cell(1, 5) },
                CellLine.Between(Cell(0, 0), Cell(1, 5)));
        }

        // Half way (0.5 and -0.5) goes away from zero, to the east and to the west the same way.
        // The default Math.Round gives 0 for 0.5 (to the even number), that would surprise.
        [TestCase(1)]
        [TestCase(-1)]
        public void Between_HalfWay_RoundsAwayFromZero(int toX)
        {
            CollectionAssert.AreEqual(
                new[] { Cell(toX, 1), Cell(toX, 2) },
                CellLine.Between(Cell(0, 0), Cell(toX, 2)));
        }

        // Any line: as many cells as steps, "to" is the last, and every cell touches
        // the one before it (a side or a corner), so a fast finger leaves no holes.
        [TestCase(0, 0, 5, 2)]
        [TestCase(4, 1, 0, 4)]
        [TestCase(0, 0, -3, 7)]
        [TestCase(11, 11, 0, 0)]
        [TestCase(2, 9, 3, 0)]
        public void Between_AnyLine_HasNoGaps(int fromX, int fromY, int toX, int toY)
        {
            // Arrange
            GridPosition from = Cell(fromX, fromY);
            GridPosition to = Cell(toX, toY);
            int steps = Math.Max(Math.Abs(toX - fromX), Math.Abs(toY - fromY));

            // Act
            IReadOnlyList<GridPosition> cells = CellLine.Between(from, to);

            // Assert
            Assert.AreEqual(steps, cells.Count);
            Assert.AreEqual(to, cells[cells.Count - 1]);

            GridPosition previous = from;

            foreach (GridPosition cell in cells)
            {
                Assert.LessOrEqual(Math.Abs(cell.X - previous.X), 1, $"A hole between {previous} and {cell}.");
                Assert.LessOrEqual(Math.Abs(cell.Y - previous.Y), 1, $"A hole between {previous} and {cell}.");
                Assert.AreNotEqual(previous, cell, $"The cell {cell} is twice in a row.");
                previous = cell;
            }
        }

        // CellLine does not know the grid: the finger can leave the house and come back.
        [Test]
        public void Between_OutsideGrid_StillWorks()
        {
            CollectionAssert.AreEqual(
                new[] { Cell(0, 0), Cell(1, 0) },
                CellLine.Between(Cell(-1, 0), Cell(1, 0)));
        }

        private static GridPosition Cell(int x, int y)
        {
            return new GridPosition(x, y);
        }
    }
}
