using System;
using Crimedoku.Domain.Grid;
using NUnit.Framework;

namespace Crimedoku.Tests.Domain.Grid
{
    [TestFixture]
    public class GridCellTests
    {
        [Test]
        public void Default_HasNoRoom()
        {
            // Arrange & Act
            GridCell cell = default;

            // Assert
            Assert.AreEqual(GridCell.NoRoom, cell.RoomId);
            Assert.IsFalse(cell.HasRoom);
        }

        [Test]
        public void Default_IsNormalType()
        {
            // Arrange & Act
            GridCell cell = default;

            // Assert
            Assert.AreEqual(GridCellType.Normal, cell.Type);
        }

        [Test]
        public void ElementsOfNewArray_HaveNoRoom()
        {
            // Arrange & Act
            GridCell[,] cells = new GridCell[2, 2];

            // Assert
            foreach (GridCell cell in cells)
                Assert.IsFalse(cell.HasRoom);
        }

        [Test]
        public void Create_WithoutRoomId_HasNoRoom()
        {
            // Act
            GridCell cell = new GridCell(GridCellType.Blocked);

            // Assert
            Assert.AreEqual(GridCellType.Blocked, cell.Type);
            Assert.IsFalse(cell.HasRoom);
        }

        [Test]
        public void Create_WithRoomId_HasRoom()
        {
            // Act
            GridCell cell = new GridCell(GridCellType.Normal, 3);

            // Assert
            Assert.AreEqual(3, cell.RoomId);
            Assert.IsTrue(cell.HasRoom);
        }

        [TestCase(-1)]
        [TestCase(int.MinValue)]
        public void Create_NegativeRoomId_ThrowsArgumentOutOfRangeException(int roomId)
        {
            // Act & Assert
            ArgumentOutOfRangeException exception = Assert.Throws<ArgumentOutOfRangeException>(
                () => new GridCell(GridCellType.Normal, roomId));
            Assert.AreEqual("roomId", exception.ParamName);
        }

        [Test]
        public void Create_NegativeRoomIdOnBlockedCell_ThrowsArgumentOutOfRangeException()
        {
            // Act & Assert
            Assert.Throws<ArgumentOutOfRangeException>(
                () => new GridCell(GridCellType.Blocked, -1));
        }

        [TestCase(GridCell.NoRoom)]
        [TestCase(1)]
        [TestCase(int.MaxValue)]
        public void Create_NonNegativeRoomId_DoesNotThrow(int roomId)
        {
            // Act & Assert
            Assert.DoesNotThrow(() => new GridCell(GridCellType.Normal, roomId));
        }

        [Test]
        public void Create_NoRoomExplicitly_HasNoRoom()
        {
            // Act
            GridCell cell = new GridCell(GridCellType.Normal, GridCell.NoRoom);

            // Assert
            Assert.AreEqual(GridCell.NoRoom, cell.RoomId);
            Assert.IsFalse(cell.HasRoom);
        }
    }
}
