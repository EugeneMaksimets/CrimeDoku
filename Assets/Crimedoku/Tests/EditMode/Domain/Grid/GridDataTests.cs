using NUnit.Framework;
using Crimedoku.Domain.Grid;
using System;

namespace Crimedoku.Tests.Domain.Grid
{
    [TestFixture]
    public class GridDataTests
    {
        [Test]
        public void CreateGrid_ValidCells_ReturnsCorrectDimensions()
        {
            // Arrange
            GridCell[,] cells = new GridCell[3, 4];

            // Act
            GridData data = new GridData(cells);

            // Assert
            Assert.AreEqual(3, data.Width);
            Assert.AreEqual(4, data.Height);
        }

        [Test]
        public void CreateGrid_NullCells_ThrowsArgumentNullException()
        {
            // Arrange
            GridCell[,] cells;

            // Act
            cells = null;

            // Assert
            Assert.Throws<ArgumentNullException>(() =>
            {
                new GridData(cells);
            });
        }

        [Test]
        public void CreateGrid_EmptyWidth_ThrowsArgumentException()
        {
            // Arrange
            GridCell[,] cells = new GridCell[0, 4];

            // Assert && Act
            Assert.Throws<ArgumentException>(() =>
            {
                new GridData(cells);
            });
        }

        [Test]
        public void CreateGrid_EmptyHeight_ThrowsArgumentException()
        {
            // Arrange
            GridCell[,] cells = new GridCell[3, 0];

            // Assert && Act
            Assert.Throws<ArgumentException>(() =>
            {
                new GridData(cells);
            });
        }

        [Test]
        public void IsInside_ValidPosition_ReturnsTrue()
        {
            // Arrange
            GridCell[,] cells = new GridCell[5, 5];
            GridData data = new GridData(cells);

            GridPosition position = new GridPosition(2, 3);

            // Act
            bool result = data.IsInside(position);

            // Assert
            Assert.IsTrue(result);
        }


        [Test]
        public void IsInside_NegativePosition_ReturnsFalse()
        {
            // Arrange
            GridCell[,] cells = new GridCell[5, 5];
            GridData data = new GridData(cells);

            GridPosition positionOne = new GridPosition(-1, 0);
            GridPosition positionTwo = new GridPosition(0, -1);

            // Act
            bool resultOne = data.IsInside(positionOne);
            bool resultTwo = data.IsInside(positionTwo);

            // Assert
            Assert.IsFalse(resultOne);
            Assert.IsFalse(resultTwo);
        }

        [Test]
        public void IsInside_PositionOutsideBounds_ReturnsFalse()
        {
            // Arrange
            GridCell[,] cells = new GridCell[5, 5];
            GridData data = new GridData(cells);

            GridPosition positionOne = new GridPosition(5, 0);
            GridPosition positionTwo = new GridPosition(0, 5);
            GridPosition positionThree = new GridPosition(5, 5);

            // Act
            bool resultOne = data.IsInside(positionOne);
            bool resultTwo = data.IsInside(positionTwo);
            bool resultThree = data.IsInside(positionThree);

            // Assert
            Assert.IsFalse(resultOne);
            Assert.IsFalse(resultTwo);
            Assert.IsFalse(resultThree);
        }

        [Test]
        public void GetCell_ValidPosition_ReturnsCorrectCell()
        {
            // Arrange
            GridCell[,] cells = new GridCell[3, 3];
            GridCell cell = new GridCell(GridCellType.Blocked, 2);
            cells[1, 2] = cell;
            GridData data = new GridData(cells);
            GridPosition position = new GridPosition(1, 2);

            // Act
            GridCell result = data.GetCell(position);

            // Assert
            Assert.AreEqual(cell.Type, result.Type);
            Assert.AreEqual(cell.RoomId, result.RoomId);
        }
        
        [Test]
        public void CreateGrid_SourceArrayModified_InternalDataRemainsUnchanged()
        {
            // Arrange
            GridCell[,] cells = new GridCell[2, 2];

            GridCell cellNormal = new GridCell(GridCellType.Normal, 1);
            cells[0, 0] = cellNormal;

            GridData data = new GridData(cells);

            // Act
            GridCell cellBlocked = new GridCell(GridCellType.Blocked, 2);
            cells[0, 0] = cellBlocked;

            GridPosition position = new GridPosition(0, 0);
            GridCell result = data.GetCell(position);

            // Assert
            Assert.AreEqual(GridCellType.Normal, result.Type);
            Assert.AreEqual(1, result.RoomId);
        }

        [Test]
        public void GetCell_InvalidPosition_ThrowsArgumentOutOfRangeException()
        {
             // Arrange
            GridCell[,] cells = new GridCell[5, 5];
            GridData data = new GridData(cells);
            GridPosition position = new GridPosition(5, 0);

            // Act && Assert
            Assert.Throws<ArgumentOutOfRangeException>(() =>
            {
                data.GetCell(position);
            });
        }

    }
}
