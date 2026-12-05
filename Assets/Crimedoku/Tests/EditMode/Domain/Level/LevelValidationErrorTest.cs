using Crimedoku.Domain.Grid;
using Crimedoku.Domain.Level;
using NUnit.Framework;

namespace Crimedoku.Tests.Domain.Level
{
    [TestFixture]
    public class LevelValidationErrorTest
    {
        [Test]
        public void RowHasNoFreeCell_SetsCodeAndRow()
        {
            // Act
            LevelValidationError error = LevelValidationError.RowHasNoFreeCell(3);

            // Assert
            Assert.AreEqual(LevelErrorCode.RowHasNoFreeCell, error.Code);
            Assert.AreEqual(3, error.Row);
            Assert.IsNull(error.Column);
            Assert.IsNull(error.GridHeight);
            Assert.IsNull(error.GridWidth);
            Assert.IsNull(error.Position);
            Assert.IsNull(error.RoomId);
        }

        [Test]
        public void GridNotSquare_SetsCodeAndSize()
        {
            // Act
            // Width and height are different, so the test fails if the factory mixes them up.
            LevelValidationError error = LevelValidationError.GridNotSquare(4, 5);

            // Assert
            Assert.AreEqual(LevelErrorCode.GridNotSquare, error.Code);
            Assert.AreEqual(4, error.GridWidth);
            Assert.AreEqual(5, error.GridHeight);
            Assert.IsNull(error.Row);
            Assert.IsNull(error.Column);
            Assert.IsNull(error.Position);
            Assert.IsNull(error.RoomId);
        }

        [Test]
        public void GridSizeOutOfRange_SetsCodeAndSize()
        {
            // Act
            // Width and height are different, so the test fails if the factory mixes them up.
            LevelValidationError error = LevelValidationError.GridSizeOutOfRange(2, 13);

            // Assert
            Assert.AreEqual(LevelErrorCode.GridSizeOutOfRange, error.Code);
            Assert.AreEqual(2, error.GridWidth);
            Assert.AreEqual(13, error.GridHeight);
            Assert.IsNull(error.Row);
            Assert.IsNull(error.Column);
            Assert.IsNull(error.Position);
            Assert.IsNull(error.RoomId);
        }

        [Test]
        public void TooFewRooms_SetsCodeAndRoomCount()
        {
            // Act
            LevelValidationError error = LevelValidationError.TooFewRooms(1);

            // Assert
            Assert.AreEqual(LevelErrorCode.TooFewRooms, error.Code);
            Assert.AreEqual(1, error.RoomCount);
            Assert.IsNull(error.RoomId);
            Assert.IsNull(error.Row);
            Assert.IsNull(error.Column);
            Assert.IsNull(error.GridHeight);
            Assert.IsNull(error.GridWidth);
            Assert.IsNull(error.Position);
        }

        [Test]
        public void TooFewRooms_DifferentRoomCount_IsNotEqual()
        {
            // RoomCount is a new field. If Equals forgets it, these two errors look the same.
            Assert.AreNotEqual(LevelValidationError.TooFewRooms(0), LevelValidationError.TooFewRooms(1));
        }

        [Test]
        public void CellHasNoRoom_SetsCodeAndPosition()
        {
            // Act
            LevelValidationError error = LevelValidationError.CellHasNoRoom(new GridPosition(1, 2));

            // Assert
            Assert.AreEqual(LevelErrorCode.CellHasNoRoom, error.Code);
            Assert.AreEqual(new GridPosition(1, 2), error.Position);
            Assert.IsNull(error.Row);
            Assert.IsNull(error.Column);
            Assert.IsNull(error.GridHeight);
            Assert.IsNull(error.GridWidth);
            Assert.IsNull(error.RoomId);
        }

        [Test]
        public void ColumnHasNoFreeCell_SetsCodeAndColumn()
        {
            // Act
            LevelValidationError error = LevelValidationError.ColumnHasNoFreeCell(3);

            // Assert
            Assert.AreEqual(LevelErrorCode.ColumnHasNoFreeCell, error.Code);
            Assert.AreEqual(3, error.Column);
            Assert.IsNull(error.Row);
            Assert.IsNull(error.GridHeight);
            Assert.IsNull(error.GridWidth);
            Assert.IsNull(error.Position);
            Assert.IsNull(error.RoomId);
        }

        [Test]
        public void RoomDisconnected_SetsCodeAndRoomId()
        {
            // Act
            LevelValidationError error = LevelValidationError.RoomDisconnected(7);

            // Assert
            // This error has the same data as RoomHasNoFreeCell, only the code is different.
            Assert.AreEqual(LevelErrorCode.RoomDisconnected, error.Code);
            Assert.AreEqual(7, error.RoomId);
            Assert.IsNull(error.Row);
            Assert.IsNull(error.Column);
            Assert.IsNull(error.GridHeight);
            Assert.IsNull(error.GridWidth);
            Assert.IsNull(error.Position);
        }

        [Test]
        public void RoomHasNoFreeCell_SetsCodeAndRoomId()
        {
            // Act
            LevelValidationError error = LevelValidationError.RoomHasNoFreeCell(7);

            // Assert
            Assert.AreEqual(LevelErrorCode.RoomHasNoFreeCell, error.Code);
            Assert.AreEqual(7, error.RoomId);
            Assert.IsNull(error.Row);
            Assert.IsNull(error.Column);
            Assert.IsNull(error.GridHeight);
            Assert.IsNull(error.GridWidth);
            Assert.IsNull(error.Position);
        }

        [Test]
        public void ToString_RowHasNoFreeCell_ReturnsReadableText()
        {
            // Arrange
            LevelValidationError error = LevelValidationError.RowHasNoFreeCell(0);

            // Act
            string text = error.ToString();

            // Assert
            Assert.AreEqual("Row 0 has no free cell.", text);
        }

        [Test]
        public void ToString_GridNotSquare_ReturnsReadableText()
        {
            // Arrange
            LevelValidationError error = LevelValidationError.GridNotSquare(4, 5);

            // Act
            string text = error.ToString();

            // Assert
            Assert.AreEqual("Grid must be square, got 4x5.", text);
        }

        [Test]
        public void ToString_GridSizeOutOfRange_ReturnsReadableText()
        {
            // Arrange
            LevelValidationError error = LevelValidationError.GridSizeOutOfRange(2, 2);

            // Act
            string text = error.ToString();

            // Assert
            Assert.AreEqual("Grid size must be from 3x3 to 12x12, got 2x2.", text);
        }

        [Test]
        public void ToString_TooFewRooms_ReturnsReadableText()
        {
            // Arrange
            LevelValidationError error = LevelValidationError.TooFewRooms(1);

            // Act
            string text = error.ToString();

            // Assert
            Assert.AreEqual("Level must have at least 2 rooms, got 1.", text);
        }

        [Test]
        public void ToString_CellHasNoRoom_ReturnsReadableText()
        {
            // Arrange
            LevelValidationError error = LevelValidationError.CellHasNoRoom(new GridPosition(1, 2));

            // Act
            string text = error.ToString();

            // Assert
            Assert.AreEqual("Cell (1, 2) has no room.", text);
        }

        [Test]
        public void ToString_ColumnHasNoFreeCell_ReturnsReadableText()
        {
            // Arrange
            LevelValidationError error = LevelValidationError.ColumnHasNoFreeCell(0);

            // Act
            string text = error.ToString();

            // Assert
            Assert.AreEqual("Column 0 has no free cell.", text);
        }

        [Test]
        public void ToString_RoomDisconnected_ReturnsReadableText()
        {
            // Arrange
            LevelValidationError error = LevelValidationError.RoomDisconnected(3);

            // Act
            string text = error.ToString();

            // Assert
            Assert.AreEqual("Room 3 is disconnected.", text);
        }

        [Test]
        public void ToString_RoomHasNoFreeCell_ReturnsReadableText()
        {
            // Arrange
            LevelValidationError error = LevelValidationError.RoomHasNoFreeCell(3);

            // Act
            string text = error.ToString();

            // Assert
            Assert.AreEqual("Room 3 has no free cell.", text);
        }

        [Test]
        public void Equals_SameCodeAndData_ReturnsTrue()
        {
            // Arrange
            LevelValidationError first = LevelValidationError.RowHasNoFreeCell(2);
            LevelValidationError second = LevelValidationError.RowHasNoFreeCell(2);

            // Act & Assert
            Assert.IsTrue(first == second);
            Assert.IsTrue(first.Equals(second));
        }

        [Test]
        public void Equals_DifferentData_ReturnsFalse()
        {
            // Arrange
            LevelValidationError first = LevelValidationError.RowHasNoFreeCell(1);
            LevelValidationError second = LevelValidationError.RowHasNoFreeCell(2);

            // Act & Assert
            Assert.IsTrue(first != second);
            Assert.IsFalse(first.Equals(second));
        }

        [Test]
        public void Equals_DifferentCodeSameData_ReturnsFalse()
        {
            // Arrange
            // Both errors have RoomId = 3, only the code is different.
            // This test fails if Equals forgets to compare the code.
            LevelValidationError first = LevelValidationError.RoomDisconnected(3);
            LevelValidationError second = LevelValidationError.RoomHasNoFreeCell(3);

            // Act & Assert
            Assert.IsTrue(first != second);
            Assert.IsFalse(first.Equals(second));
        }

        [Test]
        public void Equals_Object_ComparesLikeTypedEquals()
        {
            // Arrange
            LevelValidationError error = LevelValidationError.RowHasNoFreeCell(2);
            object same = LevelValidationError.RowHasNoFreeCell(2);
            object otherType = "Row 2 has no free cell.";

            // Act & Assert
            Assert.IsTrue(error.Equals(same));
            Assert.IsFalse(error.Equals(otherType));
            Assert.IsFalse(error.Equals(null));
        }

        [Test]
        public void GetHashCode_EqualErrors_ReturnsSameValue()
        {
            // Arrange
            LevelValidationError first = LevelValidationError.RowHasNoFreeCell(2);
            LevelValidationError second = LevelValidationError.RowHasNoFreeCell(2);

            // Act & Assert
            Assert.AreEqual(first.GetHashCode(), second.GetHashCode());
        }
    }
}
