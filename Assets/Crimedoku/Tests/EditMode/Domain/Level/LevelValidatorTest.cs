using System;
using System.Linq;
using Crimedoku.Domain.Grid;
using Crimedoku.Domain.Level;
using Crimedoku.Tests.Domain.TestUtils;
using NUnit.Framework;

namespace Crimedoku.Tests.Domain.Level
{
    [TestFixture]
    public class LevelValidatorTest
    {
        private LevelValidator _validator;

        [SetUp]
        public void SetUp()
        {
            _validator = new LevelValidator();
        }

        // ---------- Valid levels ----------

        [Test]
        public void Validate_SingleCellRoom_ReturnsValidResult()
        {
            // Arrange
            LevelData level = new LevelBuilder(5, 5)
                .WithRoom(1, (2, 2))
                .WithBackgroundRoom(100)
                .Build();

            // Act
            LevelValidationResult result = _validator.Validate(level);

            // Assert
            AssertValid(result);
        }

        [Test]
        public void Validate_LShapedRoom_ReturnsValidResult()
        {
            // Arrange
            LevelData level = new LevelBuilder(5, 5)
                .WithRoom(1, (0, 0), (0, 1), (0, 2), (1, 2))
                .WithBackgroundRoom(100)
                .Build();

            // Act
            LevelValidationResult result = _validator.Validate(level);

            // Assert
            AssertValid(result);
        }

        [Test]
        public void Validate_UShapedRoom_ReturnsValidResult()
        {
            // Arrange
            LevelData level = new LevelBuilder(5, 5)
                .WithRoom(1, (0, 1), (0, 2), (1, 2), (2, 2), (2, 1))
                .WithBackgroundRoom(100)
                .Build();

            // Act
            LevelValidationResult result = _validator.Validate(level);

            // Assert
            AssertValid(result);
        }

        [Test]
        public void Validate_SeveralRoomsCoveringGrid_ReturnsValidResult()
        {
            // Arrange
            LevelData level = new LevelBuilder(3, 3)
                .WithRoom(1, (0, 0), (0, 1))
                .WithRoom(2, (1, 0), (2, 0))
                .WithRoom(3, (1, 1), (2, 1))
                .WithRoom(4, (0, 2), (1, 2), (2, 2))
                .Build();

            // Act
            LevelValidationResult result = _validator.Validate(level);

            // Assert
            AssertValid(result);
        }

        [Test]
        public void Validate_OneByOneGrid_ReturnsValidResult()
        {
            // Arrange
            LevelData level = new LevelBuilder(1, 1)
                .WithRoom(1, (0, 0))
                .Build();

            // Act
            LevelValidationResult result = _validator.Validate(level);

            // Assert
            AssertValid(result);
        }

        [Test]
        public void Validate_BlockedCellInsideRoom_ReturnsValidResult()
        {
            // Arrange
            LevelData level = new LevelBuilder(2, 2)
                .WithRoom(1, (0, 0), (0, 1), (1, 0), (1, 1))
                .WithBlockedCell(1, (0, 0))
                .Build();

            // Act
            LevelValidationResult result = _validator.Validate(level);

            // Assert
            AssertValid(result);
        }

        [Test]
        public void Validate_RowWithOneFreeCell_ReturnsValidResult()
        {
            // Arrange
            LevelData level = new LevelBuilder(3, 3)
                .WithRoom(1, (0, 0), (0, 1), (0, 2), (1, 0), (1, 1), (1, 2))
                .WithBlockedCell(1, (0, 0), (0, 1), (1, 0))
                .WithBackgroundRoom(100)
                .Build();

            // Act
            LevelValidationResult result = _validator.Validate(level);

            // Assert
            AssertValid(result);
        }

        // ---------- Invalid levels ----------

        [Test]
        public void Validate_RowWithoutFreeCell_ReturnsRowError()
        {
            // Arrange
            LevelData level = new LevelBuilder(3, 3)
                .WithRoom(1, (0, 0), (0, 1), (0, 2), (1, 0), (1, 1), (1, 2))
                .WithBlockedCell(1, (0, 0), (1, 0), (2, 0))
                .WithBackgroundRoom(100)
                .Build();

            // Act
            LevelValidationResult result = _validator.Validate(level);

            // Assert
            AssertSingleError(result, "Row 0 has no free cell.");
        }

        [Test]
        public void Validate_ColumnWithoutFreeCell_ReturnsColumnError()
        {
            // Arrange
            LevelData level = new LevelBuilder(3, 3)
                .WithRoom(1, (0, 0), (0, 1), (0, 2), (1, 0), (1, 1), (1, 2))
                .WithBlockedCell(1, (0, 0), (0, 1), (0, 2))
                .WithBackgroundRoom(100)
                .Build();

            // Act
            LevelValidationResult result = _validator.Validate(level);

            // Assert
            AssertSingleError(result, "Column 0 has no free cell.");
        }

        [Test]
        public void Validate_RowAndColumnWithoutFreeCell_ReturnsErrorForEach()
        {
            // Arrange
            LevelData level = new LevelBuilder(3, 3)
                .WithRoom(1, (0, 0), (0, 1), (0, 2), (1, 0), (1, 1), (1, 2))
                .WithBlockedCell(1, (0, 0), (1, 0), (2, 0), (0, 1), (0, 2))
                .WithBackgroundRoom(100)
                .Build();

            // Act
            LevelValidationResult result = _validator.Validate(level);

            // Assert
            Assert.AreEqual(2, result.Errors.Count, "Expected 2 errors, got:\n" + string.Join("\n", result.Errors));
            AssertHasError(result, "Row 0 has no free cell.");
            AssertHasError(result, "Column 0 has no free cell.");
        }

        [Test]
        public void Validate_RowWithFreeCellFirst_ReturnsValidResult()
        {
            // Arrange
            // y=0:  .  B  B   <- the only free cell is the FIRST one in the row.
            // The rule must not forget it when it sees the Blocked cells after it.
            LevelData level = new LevelBuilder(3, 3)
                .WithBlockedCell(1, (1, 0), (2, 0))
                .WithBackgroundRoom(1)
                .Build();

            // Act
            LevelValidationResult result = _validator.Validate(level);

            // Assert
            AssertValid(result);
        }

        [Test]
        public void Validate_TwoRowsWithoutFreeCell_ReturnsErrorForEachRow()
        {
            // Arrange
            // y=0:  B  B  B
            // y=1:  B  B  B
            // y=2:  .  .  .
            // The rule must not stop after the first bad row.
            LevelData level = new LevelBuilder(3, 3)
                .WithBlockedCell(1, (0, 0), (1, 0), (2, 0), (0, 1), (1, 1), (2, 1))
                .WithBackgroundRoom(1)
                .Build();

            // Act
            LevelValidationResult result = _validator.Validate(level);

            // Assert
            Assert.AreEqual(2, result.Errors.Count, "Expected 2 errors, got:\n" + string.Join("\n", result.Errors));
            AssertHasError(result, "Row 0 has no free cell.");
            AssertHasError(result, "Row 1 has no free cell.");
        }

        [Test]
        public void Validate_NullLevel_ThrowsArgumentNullException()
        {
            // Act & Assert
            Assert.Throws<ArgumentNullException>(() => _validator.Validate(null));
        }

        [Test]
        public void Validate_GridWithoutRooms_ReturnsErrorForEachCell()
        {
            // Arrange
            LevelData level = new LevelBuilder(3, 3).Build();

            // Act
            LevelValidationResult result = _validator.Validate(level);

            // Assert
            // 3 x 3 grid = 9 empty cells = 9 errors, one for each cell.
            Assert.AreEqual(9, result.Errors.Count, "Expected 9 errors, got:\n" + string.Join("\n", result.Errors));
            Assert.IsTrue(
                result.Errors.All(error => error.Contains("has no room.")),
                "Every error must be about an empty cell, got:\n" + string.Join("\n", result.Errors));
            AssertHasError(result, "Cell (0, 0) has no room.");
            AssertHasError(result, "Cell (2, 2) has no room.");
        }

        [Test]
        public void Validate_OneEmptyCell_ReturnsErrorWithItsPosition()
        {
            // Arrange
            LevelData level = new LevelBuilder(2, 2)
                .WithRoom(1, (0, 0), (0, 1), (1, 0))
                .Build();

            // Act
            LevelValidationResult result = _validator.Validate(level);

            // Assert
            AssertSingleError(result, "Cell (1, 1) has no room.");
        }

        [Test]
        public void Validate_SeveralEmptyCells_ReturnsErrorForEachCell()
        {
            // Arrange
            LevelData level = new LevelBuilder(3, 3)
                .WithRoom(1, (0, 0), (0, 1), (0, 2), (1, 0), (1, 1), (1, 2))
                .Build();

            // Act
            LevelValidationResult result = _validator.Validate(level);

            // Assert
            Assert.AreEqual(3, result.Errors.Count, "Expected three errors, got:\n" + string.Join("\n", result.Errors));
            AssertHasError(result, "Cell (2, 0) has no room.");
            AssertHasError(result, "Cell (2, 1) has no room.");
            AssertHasError(result, "Cell (2, 2) has no room.");
        }

        [Test]
        public void Validate_BlockedCellWithoutRoom_ReturnsErrorWithItsPosition()
        {
            // Arrange
            // The background room is used on purpose: it must NOT fill the Blocked cell,
            // because the test set this cell by itself.
            LevelData level = new LevelBuilder(3, 3)
                .WithRoom(1, (0, 0), (0, 1))
                .WithBlockedCell(GridCell.NoRoom, (1, 1))
                .WithBackgroundRoom(100)
                .Build();

            // Act
            LevelValidationResult result = _validator.Validate(level);

            // Assert
            AssertSingleError(result, "Cell (1, 1) has no room.");
        }

        [Test]
        public void Validate_DisconnectedRoom_ReturnsDisconnectedError()
        {
            // Arrange
            LevelData level = new LevelBuilder(5, 5)
                .WithRoom(1, (0, 0), (4, 4))
                .WithBackgroundRoom(100)
                .Build();

            // Act
            LevelValidationResult result = _validator.Validate(level);

            // Assert
            AssertSingleError(result, "Room 1 is disconnected.");
        }

        [Test]
        public void Validate_RoomConnectedOnlyDiagonally_ReturnsDisconnectedError()
        {
            // Arrange
            LevelData level = new LevelBuilder(5, 5)
                .WithRoom(1, (0, 0), (1, 1))
                .WithBackgroundRoom(100)
                .Build();

            // Act
            LevelValidationResult result = _validator.Validate(level);

            // Assert
            AssertSingleError(result, "Room 1 is disconnected.");
        }

        [Test]
        public void Validate_TwoDisconnectedRooms_ReturnsErrorForEachRoom()
        {
            // Arrange
            LevelData level = new LevelBuilder(5, 5)
                .WithRoom(1, (0, 0), (0, 2))
                .WithRoom(2, (4, 0), (4, 4))
                .WithRoom(3, (2, 2))
                .WithBackgroundRoom(100)
                .Build();

            // Act
            LevelValidationResult result = _validator.Validate(level);

            // Assert
            Assert.AreEqual(2, result.Errors.Count, "Expected two errors, got:\n" + string.Join("\n", result.Errors));
            AssertHasError(result, "Room 1 is disconnected.");
            AssertHasError(result, "Room 2 is disconnected.");
        }

        [Test]
        public void Validate_GridWiderThanTall_ReturnsNotSquareError()
        {
            // Arrange
            LevelData level = new LevelBuilder(3, 2)
                .WithRoom(1, (0, 0))
                .WithBackgroundRoom(100)
                .Build();

            // Act
            LevelValidationResult result = _validator.Validate(level);

            // Assert
            AssertSingleError(result, "Grid must be square, got 3x2");
        }

        [Test]
        public void Validate_GridTallerThanWide_ReturnsNotSquareError()
        {
            // Arrange
            LevelData level = new LevelBuilder(2, 3)
                .WithRoom(1, (0, 0))
                .WithBackgroundRoom(100)
                .Build();

            // Act
            LevelValidationResult result = _validator.Validate(level);

            // Assert
            AssertSingleError(result, "Grid must be square, got 2x3");
        }

        [Test]
        public void Validate_NotSquareGridAndDisconnectedRoom_ReturnsBothErrors()
        {
            // Arrange
            LevelData level = new LevelBuilder(10, 9)
                .WithRoom(1, (0, 0), (3, 2))
                .WithBackgroundRoom(100)
                .Build();

            // Act
            LevelValidationResult result = _validator.Validate(level);

            // Assert
            Assert.AreEqual(2, result.Errors.Count, "Expected two errors, got:\n" + string.Join("\n", result.Errors));
            AssertHasError(result, "Grid must be square, got 10x9");
            AssertHasError(result, "Room 1 is disconnected.");
        }

        // ---------- Helpers ----------

        private static void AssertValid(LevelValidationResult result)
        {
            Assert.IsTrue(result.IsValid, "Expected no errors, got:\n" + string.Join("\n", result.Errors));
        }

        private static void AssertSingleError(LevelValidationResult result, string expectedFragment)
        {
            Assert.IsFalse(result.IsValid);
            Assert.AreEqual(1, result.Errors.Count, "Expected exactly one error, got:\n" + string.Join("\n", result.Errors));
            StringAssert.Contains(expectedFragment, result.Errors[0]);
        }

        private static void AssertHasError(LevelValidationResult result, string expectedFragment)
        {
            Assert.IsFalse(result.IsValid);
            Assert.IsTrue(
                result.Errors.Any(error => error.Contains(expectedFragment)),
                $"Expected an error containing \"{expectedFragment}\", got:\n" + string.Join("\n", result.Errors));
        }
    }
}
