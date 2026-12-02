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
    }
}
