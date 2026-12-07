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
        public void ElementsOfNewArray_HaveNoRoom()
        {
            // Arrange & Act
            GridCell[,] cells = new GridCell[2, 2];

            // Assert
            foreach (GridCell cell in cells)
                Assert.IsFalse(cell.HasRoom);
        }

        [Test]
        public void Create_WithRoomId_HasRoom()
        {
            // Act
            GridCell cell = new GridCell(3);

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
                () => new GridCell(roomId));
            Assert.AreEqual("roomId", exception.ParamName);
        }

        [TestCase(GridCell.NoRoom)]
        [TestCase(1)]
        [TestCase(int.MaxValue)]
        public void Create_NonNegativeRoomId_DoesNotThrow(int roomId)
        {
            // Act & Assert
            Assert.DoesNotThrow(() => new GridCell(roomId));
        }

        [Test]
        public void Create_NoRoomExplicitly_HasNoRoom()
        {
            // Act
            GridCell cell = new GridCell(GridCell.NoRoom);

            // Assert
            Assert.AreEqual(GridCell.NoRoom, cell.RoomId);
            Assert.IsFalse(cell.HasRoom);
        }
    }
}
