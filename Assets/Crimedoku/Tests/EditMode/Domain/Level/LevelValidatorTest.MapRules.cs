using System.Linq;
using Crimedoku.Domain.Grid;
using Crimedoku.Domain.Level;
using Crimedoku.Tests.Domain.TestUtils;
using NUnit.Framework;

namespace Crimedoku.Tests.Domain.Level
{
    // Tests for LevelValidator.MapRules.cs. Helpers are in LevelValidatorTest.cs.
    public partial class LevelValidatorTest
    {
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
            AssertSingleError(result, LevelValidationError.RowHasNoFreeCell(0));
        }

        [Test]
        public void Validate_RowFullOfSofas_ReturnsValidResult()
        {
            // Arrange
            // North is up, y=0 is the bottom row (South).
            // y=2:  .   .   .
            // y=1:  .   .   .
            // y=0:  S1  S1  S1   <- one sofa on the whole row, room 1. "." = background room.
            // A sofa is an object, but a character can sit on it, so the row is still free.
            LevelData level = new LevelBuilder(3, 3)
                .WithRoom(1, (0, 0), (1, 0), (2, 0))
                .WithObject(1, TestObjectTypes.Sofa, (0, 0), (1, 0), (2, 0))
                .WithBackgroundRoom(100)
                .WithSolution((1, 1, 1), (2, 2, 2), (3, 0, 0))
                .Build();

            // Act
            LevelValidationResult result = _validator.Validate(level);

            // Assert
            AssertValid(result);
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
            AssertSingleError(result, LevelValidationError.ColumnHasNoFreeCell(0));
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
            AssertHasError(result, LevelValidationError.RowHasNoFreeCell(0));
            AssertHasError(result, LevelValidationError.ColumnHasNoFreeCell(0));
        }

        [Test]
        public void Validate_RowWithFreeCellFirst_ReturnsValidResult()
        {
            // Arrange
            // y=0:  .  B  B   <- the bottom row (South). The only free cell is the FIRST one in the row.
            // The rule must not forget it when it sees the Blocked cells after it.
            LevelData level = new LevelBuilder(3, 3)
                .WithBlockedCell(1, (1, 0), (2, 0))
                .WithRoom(2, (2, 2))
                .WithBackgroundRoom(1)
                .WithSolution((1, 0, 0), (2, 1, 1), (3, 2, 2))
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
            // North is up, y=0 is the bottom row (South).
            // y=2:  .  .  .
            // y=1:  B  B  B
            // y=0:  B  B  B
            // The rule must not stop after the first bad row.
            LevelData level = new LevelBuilder(3, 3)
                .WithBlockedCell(1, (0, 0), (1, 0), (2, 0), (0, 1), (1, 1), (2, 1))
                .WithRoom(2, (2, 2))
                .WithBackgroundRoom(1)
                .Build();

            // Act
            LevelValidationResult result = _validator.Validate(level);

            // Assert
            Assert.AreEqual(2, result.Errors.Count, "Expected 2 errors, got:\n" + string.Join("\n", result.Errors));
            AssertHasError(result, LevelValidationError.RowHasNoFreeCell(0));
            AssertHasError(result, LevelValidationError.RowHasNoFreeCell(1));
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
            // Plus 1 error for the whole level: it has 0 rooms.
            Assert.AreEqual(10, result.Errors.Count, "Expected 10 errors, got:\n" + string.Join("\n", result.Errors));
            Assert.AreEqual(
                9,
                result.Errors.Count(error => error.Code == LevelErrorCode.CellHasNoRoom),
                "Expected 9 empty cell errors, got:\n" + string.Join("\n", result.Errors));
            AssertHasError(result, LevelValidationError.CellHasNoRoom(new GridPosition(0, 0)));
            AssertHasError(result, LevelValidationError.CellHasNoRoom(new GridPosition(2, 2)));
            AssertHasError(result, LevelValidationError.TooFewRooms(0));
        }

        [Test]
        public void Validate_OneEmptyCell_ReturnsErrorWithItsPosition()
        {
            // Arrange
            LevelData level = new LevelBuilder(3, 3)
                .WithRoom(1,
                    (0, 0), (0, 1), (0, 2),
                    (1, 0), (1, 1), (1, 2),
                    (2, 0))
                .WithRoom(2, (2, 1))
                .Build();

            // Act
            LevelValidationResult result = _validator.Validate(level);

            // Assert
            AssertSingleError(result, LevelValidationError.CellHasNoRoom(new GridPosition(2, 2)));
        }

        [Test]
        public void Validate_SeveralEmptyCells_ReturnsErrorForEachCell()
        {
            // Arrange
            LevelData level = new LevelBuilder(3, 3)
                .WithRoom(1, (0, 0), (0, 1), (0, 2))
                .WithRoom(2, (1, 0), (1, 1), (1, 2))
                .Build();

            // Act
            LevelValidationResult result = _validator.Validate(level);

            // Assert
            Assert.AreEqual(3, result.Errors.Count, "Expected three errors, got:\n" + string.Join("\n", result.Errors));
            AssertHasError(result, LevelValidationError.CellHasNoRoom(new GridPosition(2, 0)));
            AssertHasError(result, LevelValidationError.CellHasNoRoom(new GridPosition(2, 1)));
            AssertHasError(result, LevelValidationError.CellHasNoRoom(new GridPosition(2, 2)));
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
            AssertSingleError(result, LevelValidationError.CellHasNoRoom(new GridPosition(1, 1)));
        }

        [Test]
        public void Validate_DisconnectedRoom_ReturnsDisconnectedError()
        {
            // Arrange
            LevelData level = new LevelBuilder(5, 5)
                .WithRoom(1, (0, 0), (4, 4))
                .WithBackgroundRoom(100)
                .WithSolution((1, 0, 0), (2, 4, 4), (3, 1, 1), (4, 2, 2), (5, 3, 3))
                .Build();

            // Act
            LevelValidationResult result = _validator.Validate(level);

            // Assert
            AssertSingleError(result, LevelValidationError.RoomDisconnected(1));
        }

        [Test]
        public void Validate_RoomConnectedOnlyDiagonally_ReturnsDisconnectedError()
        {
            // Arrange
            LevelData level = new LevelBuilder(5, 5)
                .WithRoom(1, (0, 0), (1, 1))
                .WithBackgroundRoom(100)
                .WithSolution((1, 0, 0), (2, 1, 1), (3, 2, 2), (4, 3, 3), (5, 4, 4))
                .Build();

            // Act
            LevelValidationResult result = _validator.Validate(level);

            // Assert
            AssertSingleError(result, LevelValidationError.RoomDisconnected(1));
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
                .WithSolution((1, 1, 1), (2, 3, 3), (3, 0, 0), (4, 2, 2), (5, 4, 4))
                .Build();

            // Act
            LevelValidationResult result = _validator.Validate(level);

            // Assert
            Assert.AreEqual(2, result.Errors.Count, "Expected two errors, got:\n" + string.Join("\n", result.Errors));
            AssertHasError(result, LevelValidationError.RoomDisconnected(1));
            AssertHasError(result, LevelValidationError.RoomDisconnected(2));
        }

        [Test]
        public void Validate_EveryCellInRoomIsBlocked_ReturnsErrorForRoom()
        {
            // Arrange
            // North is up, y=0 is the bottom row (South).
            // y=3:  1  1  1  1
            // y=2:  1  B  B  1   <- room 2 is the 2x2 square in the middle, all Blocked.
            // y=1:  3  B  B  1
            // y=0:  3  3  1  1   <- room 3 is only for the solution: the victim and
            //                       character 2 are alone in it.
            // Every row and column still has a free cell, so only the new rule finds an error.
            LevelData level = new LevelBuilder(4, 4)
                .WithRoom(1,
                    (0, 2), (0, 3),
                    (1, 3),
                    (2, 0), (2, 3),
                    (3, 0), (3, 1), (3, 2), (3, 3))
                .WithRoom(2,
                    (1, 1), (1, 2),
                    (2, 1), (2, 2))
                .WithBlockedCell(2,
                    (1, 1), (1, 2),
                    (2, 1), (2, 2))
                .WithRoom(3, (0, 0), (1, 0), (0, 1))
                .WithSolution((1, 1, 0), (2, 0, 1), (3, 3, 2), (4, 2, 3))
                .Build();

            // Act
            LevelValidationResult result = _validator.Validate(level);

            // Assert
            AssertSingleError(result, LevelValidationError.RoomHasNoFreeCell(2));
        }

        [Test]
        public void Validate_EveryCellInRoomsIsBlocked_ReturnErrorForEachRoom()
        {
            // Arrange
            // North is up, y=0 is the bottom row (South).
            // y=3:  3  3  .  .
            // y=2:  3  B2 B2 .
            // y=1:  B1 B2 B2 .
            // y=0:  B1 .  .  .
            // B1 / B2 = Blocked cell of room 1 / room 2, "." = background room.
            // Room 3 is only for the solution: the victim and character 2 are alone in it.
            // The rule must not stop after the first bad room.
            LevelData level = new LevelBuilder(4, 4)
                .WithRoom(1, (0, 0), (0, 1))
                .WithBlockedCell(1, (0, 0), (0, 1))
                .WithRoom(2,
                    (1, 1), (1, 2),
                    (2, 1), (2, 2))
                .WithBlockedCell(2,
                    (1, 1), (1, 2),
                    (2, 1), (2, 2))
                .WithRoom(3, (0, 2), (0, 3), (1, 3))
                .WithBackgroundRoom(100)
                .WithSolution((1, 0, 2), (2, 1, 3), (3, 2, 0), (4, 3, 1))
                .Build();

            // Act
            LevelValidationResult result = _validator.Validate(level);

            // Assert
            Assert.AreEqual(2, result.Errors.Count, "Expected two errors, got:\n" + string.Join("\n", result.Errors));
            AssertHasError(result, LevelValidationError.RoomHasNoFreeCell(1));
            AssertHasError(result, LevelValidationError.RoomHasNoFreeCell(2));
        }

        [Test]
        public void Validate_GridWiderThanTall_ReturnsNotSquareError()
        {
            // Arrange
            LevelData level = new LevelBuilder(4, 3)
                .WithRoom(1, (0, 0))
                .WithBackgroundRoom(100)
                .Build();

            // Act
            LevelValidationResult result = _validator.Validate(level);

            // Assert
            AssertSingleError(result, LevelValidationError.GridNotSquare(4, 3));
        }

        [Test]
        public void Validate_GridTallerThanWide_ReturnsNotSquareError()
        {
            // Arrange
            LevelData level = new LevelBuilder(3, 4)
                .WithRoom(1, (0, 0))
                .WithBackgroundRoom(100)
                .Build();

            // Act
            LevelValidationResult result = _validator.Validate(level);

            // Assert
            AssertSingleError(result, LevelValidationError.GridNotSquare(3, 4));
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
            AssertHasError(result, LevelValidationError.GridNotSquare(10, 9));
            AssertHasError(result, LevelValidationError.RoomDisconnected(1));
        }

        // ---------- Grid size ----------

        // The edges of the range (3 and 12) are the most important cases:
        // a mistake like "<" instead of "<=" shows up only there.
        [TestCase(LevelValidator.MinGridSize)]
        [TestCase(5)]
        [TestCase(LevelValidator.MaxGridSize)]
        public void Validate_GridSizeInRange_ReturnsValidResult(int size)
        {
            // Arrange
            LevelData level = TestLevels.CreateLShapeLevel(size).Build();

            // Act
            LevelValidationResult result = _validator.Validate(level);

            // Assert
            AssertValid(result);
        }

        [TestCase(LevelValidator.MinGridSize - 1)]
        [TestCase(LevelValidator.MaxGridSize + 1)]
        public void Validate_GridSizeOutOfRange_ReturnsSizeError(int size)
        {
            // Arrange
            LevelData level = TestLevels.CreateLShapeLevel(size).Build();

            // Act
            LevelValidationResult result = _validator.Validate(level);

            // Assert
            AssertSingleError(result, LevelValidationError.GridSizeOutOfRange(size, size));
        }

        [Test]
        public void Validate_GridTooSmallOnOneSide_ReturnsSizeAndNotSquareErrors()
        {
            // Arrange
            // Width is fine, but height 2 is too small. Both sides must be checked.
            LevelData level = new LevelBuilder(5, 2)
                .WithRoom(2, (0, 0))
                .WithBackgroundRoom(1)
                .Build();

            // Act
            LevelValidationResult result = _validator.Validate(level);

            // Assert
            Assert.AreEqual(2, result.Errors.Count, "Expected two errors, got:\n" + string.Join("\n", result.Errors));
            AssertHasError(result, LevelValidationError.GridNotSquare(5, 2));
            AssertHasError(result, LevelValidationError.GridSizeOutOfRange(5, 2));
        }

        // ---------- Room count ----------

        [Test]
        public void Validate_TwoRooms_ReturnsValidResult()
        {
            // Arrange
            // Exactly MinRoomCount rooms: the edge of the rule.
            LevelData level = new LevelBuilder(3, 3)
                .WithRoom(1, (0, 0))
                .WithBackgroundRoom(2)
                .WithSolution((1, 1, 1), (2, 2, 2), (3, 0, 0))
                .Build();

            // Act
            LevelValidationResult result = _validator.Validate(level);

            // Assert
            AssertValid(result);
        }

        [Test]
        public void Validate_OneRoom_ReturnsTooFewRoomsError()
        {
            // Arrange
            // The whole grid is one room: everybody stands together, so there is no killer.
            LevelData level = new LevelBuilder(3, 3)
                .WithBackgroundRoom(1)
                .Build();

            // Act
            LevelValidationResult result = _validator.Validate(level);

            // Assert
            AssertSingleError(result, LevelValidationError.TooFewRooms(1));
        }

        [Test]
        public void Validate_RoomOnlyWithBlockedCells_StillCountsAsRoom()
        {
            // Arrange
            // Room 2 is one Blocked cell. It is still a room, so the level has 2 rooms
            // and must NOT get TooFewRooms.
            // We do not check "only one error": all 3 characters must stand in room 1,
            // so the solution can never be fully correct on this map. The test is only
            // about counting rooms.
            LevelData level = new LevelBuilder(3, 3)
                .WithBlockedCell(2, (1, 1))
                .WithBackgroundRoom(1)
                .WithSolution((1, 0, 0), (2, 2, 1), (3, 1, 2))
                .Build();

            // Act
            LevelValidationResult result = _validator.Validate(level);

            // Assert
            AssertHasError(result, LevelValidationError.RoomHasNoFreeCell(2));
            Assert.IsFalse(
                result.Errors.Any(error => error.Code == LevelErrorCode.TooFewRooms),
                "Expected no TooFewRooms error, got:\n" + string.Join("\n", result.Errors));
        }
    }
}
