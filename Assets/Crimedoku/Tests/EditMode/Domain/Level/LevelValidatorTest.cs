using System;
using System.Linq;
using Crimedoku.Domain.Clues;
using Crimedoku.Domain.Grid;
using Crimedoku.Domain.Level;
using Crimedoku.Domain.MapObjects;
using Crimedoku.Domain.Room;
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
            // Room 2 (an L in the corner) is only for the solution: the victim (1) and
            // character 2 are alone there. Without it, 4 characters would stand in room 100.
            LevelData level = new LevelBuilder(5, 5)
                .WithRoom(1, (2, 2))
                .WithRoom(2, (0, 0), (1, 0), (1, 1))
                .WithBackgroundRoom(100)
                .WithSolution((1, 0, 0), (2, 1, 1), (3, 2, 2), (4, 3, 3), (5, 4, 4))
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
                .WithSolution((1, 0, 0), (2, 1, 2), (3, 2, 1), (4, 3, 3), (5, 4, 4))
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
                .WithSolution((1, 2, 1), (2, 1, 2), (3, 0, 0), (4, 3, 3), (5, 4, 4))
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
            // y=2:  4  4  4
            // y=1:  1  1  3
            // y=0:  1  2  2
            // Room 1 is an L, so the victim (1) and character 2 can be alone in it.
            LevelData level = new LevelBuilder(3, 3)
                .WithRoom(1, (0, 0), (0, 1), (1, 1))
                .WithRoom(2, (1, 0), (2, 0))
                .WithRoom(3, (2, 1))
                .WithRoom(4, (0, 2), (1, 2), (2, 2))
                .WithSolution((1, 0, 0), (2, 1, 1), (3, 2, 2))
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
            LevelData level = new LevelBuilder(3, 3)
                .WithBackgroundRoom(1)
                .WithBlockedCell(1, (0, 0))
                .WithRoom(2, (2, 2))
                .WithSolution((1, 1, 0), (2, 0, 1), (3, 2, 2))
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
                .WithSolution((1, 1, 1), (2, 0, 2), (3, 2, 0))
                .Build();

            // Act
            LevelValidationResult result = _validator.Validate(level);

            // Assert
            AssertValid(result);
        }

        [Test]
        public void Validate_RoomWithOneFreeCell_ReturnsValidResult()
        {
            // Arrange
            // Room 1 is column x=0: two cells are Blocked, (0, 2) is free.
            // One free cell is enough: a character can stand in this room.
            LevelData level = new LevelBuilder(3, 3)
                .WithRoom(1, (0, 0), (0, 1), (0, 2))
                .WithBlockedCell(1, (0, 0), (0, 1))
                .WithBackgroundRoom(100)
                .WithSolution((1, 1, 0), (2, 2, 1), (3, 0, 2))
                .Build();

            // Act
            LevelValidationResult result = _validator.Validate(level);

            // Assert
            AssertValid(result);
        }

        [Test]
        public void Validate_RoomWithFreeCellFirst_ReturnsValidResult()
        {
            // Arrange
            // Room 1 is column x=0: (0, 0) is free, (0, 1) and (0, 2) are Blocked.
            // The free cell is the FIRST cell of the room, the Blocked cells come after it.
            // The rule must not forget the free cell when it sees the Blocked cells.
            LevelData level = new LevelBuilder(3, 3)
                .WithRoom(1, (0, 0), (0, 1), (0, 2))
                .WithBlockedCell(1, (0, 1), (0, 2))
                .WithBackgroundRoom(100)
                .WithSolution((1, 1, 1), (2, 2, 2), (3, 0, 0))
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

        // ---------- Characters ----------

        [Test]
        public void Validate_CharacterCountEqualsGridSize_ReturnsValidResult()
        {
            // Arrange
            // 3 x 3 grid, 3 characters, 1 victim, different ids.
            LevelData level = CreateTwoRoomLevel(3)
                .WithCharacters(TestCharacters.CreateCast(3))
                .WithSolution((1, 1, 1), (2, 2, 2), (3, 0, 0))
                .Build();

            // Act
            LevelValidationResult result = _validator.Validate(level);

            // Assert
            AssertValid(result);
        }

        [Test]
        public void Validate_TooFewCharacters_ReturnsWrongCharacterCountError()
        {
            // Arrange
            LevelData level = CreateTwoRoomLevel(3)
                .WithCharacters(TestCharacters.CreateCast(2))
                .Build();

            // Act
            LevelValidationResult result = _validator.Validate(level);

            // Assert
            AssertSingleError(result, LevelValidationError.WrongCharacterCount(2, 3));
        }

        [Test]
        public void Validate_TooManyCharacters_ReturnsWrongCharacterCountError()
        {
            // Arrange
            LevelData level = CreateTwoRoomLevel(3)
                .WithCharacters(TestCharacters.CreateCast(4))
                .Build();

            // Act
            LevelValidationResult result = _validator.Validate(level);

            // Assert
            AssertSingleError(result, LevelValidationError.WrongCharacterCount(4, 3));
        }

        [Test]
        public void Validate_NoCharacters_ReturnsCountAndVictimErrors()
        {
            // Arrange
            LevelData level = CreateTwoRoomLevel(3)
                .WithCharacters()
                .Build();

            // Act
            LevelValidationResult result = _validator.Validate(level);

            // Assert
            Assert.AreEqual(2, result.Errors.Count, "Expected two errors, got:\n" + string.Join("\n", result.Errors));
            AssertHasError(result, LevelValidationError.WrongCharacterCount(0, 3));
            AssertHasError(result, LevelValidationError.WrongVictimCount(0));
        }

        [Test]
        public void Validate_NotSquareGrid_DoesNotCheckCharacterCount()
        {
            // Arrange
            // 4 x 3: N is not defined, so only GridNotSquare is reported,
            // even though 2 characters is wrong for both 3 and 4.
            LevelData level = new LevelBuilder(4, 3)
                .WithRoom(2, (0, 0))
                .WithBackgroundRoom(1)
                .WithCharacters(TestCharacters.CreateCast(2))
                .Build();

            // Act
            LevelValidationResult result = _validator.Validate(level);

            // Assert
            AssertSingleError(result, LevelValidationError.GridNotSquare(4, 3));
        }

        [Test]
        public void Validate_NoVictim_ReturnsWrongVictimCountError()
        {
            // Arrange
            // CreateMany makes only suspects.
            LevelData level = CreateTwoRoomLevel(3)
                .WithCharacters(TestCharacters.CreateMany(1, 2, 3))
                .Build();

            // Act
            LevelValidationResult result = _validator.Validate(level);

            // Assert
            AssertSingleError(result, LevelValidationError.WrongVictimCount(0));
        }

        [Test]
        public void Validate_TwoVictims_ReturnsWrongVictimCountError()
        {
            // Arrange
            LevelData level = CreateTwoRoomLevel(3)
                .WithCharacters(
                    TestCharacters.CreateVictim(1),
                    TestCharacters.CreateVictim(2),
                    TestCharacters.Create(3))
                .Build();

            // Act
            LevelValidationResult result = _validator.Validate(level);

            // Assert
            AssertSingleError(result, LevelValidationError.WrongVictimCount(2));
        }

        [Test]
        public void Validate_DuplicateCharacterId_ReturnsDuplicateError()
        {
            // Arrange
            LevelData level = CreateTwoRoomLevel(3)
                .WithCharacters(
                    TestCharacters.CreateVictim(1),
                    TestCharacters.Create(2),
                    TestCharacters.Create(2, "name.other"))
                .Build();

            // Act
            LevelValidationResult result = _validator.Validate(level);

            // Assert
            AssertSingleError(result, LevelValidationError.DuplicateCharacterId(2));
        }

        [Test]
        public void Validate_SameIdThreeTimes_ReturnsOneErrorForThisId()
        {
            // Arrange
            // Id 2 is used 3 times, but it is one problem, so one error.
            // Different names, so the test gets no errors about names.
            LevelData level = CreateTwoRoomLevel(4)
                .WithCharacters(
                    TestCharacters.CreateVictim(1),
                    TestCharacters.Create(2),
                    TestCharacters.Create(2, "name.other"),
                    TestCharacters.Create(2, "name.third"))
                .Build();

            // Act
            LevelValidationResult result = _validator.Validate(level);

            // Assert
            AssertSingleError(result, LevelValidationError.DuplicateCharacterId(2));
        }

        [Test]
        public void Validate_TwoDifferentDuplicateIds_ReturnsErrorForEachId()
        {
            // Arrange
            // The rule must not stop after the first repeated id.
            LevelData level = CreateTwoRoomLevel(4)
                .WithCharacters(
                    TestCharacters.CreateVictim(1),
                    TestCharacters.Create(1, "name.other"),
                    TestCharacters.Create(2),
                    TestCharacters.Create(2, "name.third"))
                .Build();

            // Act
            LevelValidationResult result = _validator.Validate(level);

            // Assert
            Assert.AreEqual(2, result.Errors.Count, "Expected two errors, got:\n" + string.Join("\n", result.Errors));
            AssertHasError(result, LevelValidationError.DuplicateCharacterId(1));
            AssertHasError(result, LevelValidationError.DuplicateCharacterId(2));
        }

        // ---------- Character names ----------
        // Names are given in the tests, so it is easy to see which ones repeat.

        [Test]
        public void Validate_UniqueCharacterNames_ReturnsValidResult()
        {
            // Arrange
            LevelData level = CreateSolvedLevel()
                .WithCharacters(
                    TestCharacters.CreateVictim(1, "name.anna"),
                    TestCharacters.Create(2, "name.boris"),
                    TestCharacters.Create(3, "name.clara"))
                .WithSolution(CorrectSolution)
                .Build();

            // Act
            LevelValidationResult result = _validator.Validate(level);

            // Assert
            AssertValid(result);
        }

        [Test]
        public void Validate_TwoCharactersWithSameName_ReturnsErrorForSecond()
        {
            // Arrange
            // The first Anna keeps her name, the second one must be renamed.
            LevelData level = CreateSolvedLevel()
                .WithCharacters(
                    TestCharacters.CreateVictim(1, "name.anna"),
                    TestCharacters.Create(2, "name.anna"),
                    TestCharacters.Create(3, "name.clara"))
                .WithSolution(CorrectSolution)
                .Build();

            // Act
            LevelValidationResult result = _validator.Validate(level);

            // Assert
            AssertSingleError(result, LevelValidationError.DuplicateCharacterName(2));
        }

        [Test]
        public void Validate_ThreeCharactersWithSameName_ReturnsErrorForEachRepeat()
        {
            // Arrange
            // One error for each character that repeats an earlier name:
            // the level designer sees every character to rename (2 and 3).
            LevelData level = CreateSolvedLevel()
                .WithCharacters(
                    TestCharacters.CreateVictim(1, "name.anna"),
                    TestCharacters.Create(2, "name.anna"),
                    TestCharacters.Create(3, "name.anna"))
                .WithSolution(CorrectSolution)
                .Build();

            // Act
            LevelValidationResult result = _validator.Validate(level);

            // Assert
            Assert.AreEqual(2, result.Errors.Count, "Expected two errors, got:\n" + string.Join("\n", result.Errors));
            AssertHasError(result, LevelValidationError.DuplicateCharacterName(2));
            AssertHasError(result, LevelValidationError.DuplicateCharacterName(3));
        }

        [Test]
        public void Validate_TwoPairsWithSameNames_ReturnsErrorForEachPair()
        {
            // Arrange
            // The rule must not stop after the first repeated name.
            LevelData level = TestLevels.CreateLShapeLevel(4)
                .WithCharacters(
                    TestCharacters.CreateVictim(1, "name.anna"),
                    TestCharacters.Create(2, "name.boris"),
                    TestCharacters.Create(3, "name.anna"),
                    TestCharacters.Create(4, "name.boris"))
                .Build();

            // Act
            LevelValidationResult result = _validator.Validate(level);

            // Assert
            Assert.AreEqual(2, result.Errors.Count, "Expected two errors, got:\n" + string.Join("\n", result.Errors));
            AssertHasError(result, LevelValidationError.DuplicateCharacterName(3));
            AssertHasError(result, LevelValidationError.DuplicateCharacterName(4));
        }

        [Test]
        public void Validate_NamesDifferOnlyInCase_ReturnsValidResult()
        {
            // Arrange
            // Name keys are technical ids, not the text the player reads,
            // so they are compared exactly: "name.anna" and "name.Anna" are different keys.
            LevelData level = CreateSolvedLevel()
                .WithCharacters(
                    TestCharacters.CreateVictim(1, "name.anna"),
                    TestCharacters.Create(2, "name.Anna"),
                    TestCharacters.Create(3, "name.clara"))
                .WithSolution(CorrectSolution)
                .Build();

            // Act
            LevelValidationResult result = _validator.Validate(level);

            // Assert
            AssertValid(result);
        }

        [Test]
        public void Validate_SameNameAndBlockingError_ReturnsBothErrors()
        {
            // Arrange
            // 4 characters on a 3 x 3 grid: WrongCharacterCount is a blocking error.
            // It stops only the solution rules. The name rule is not a solution rule,
            // so a repeated name must still be reported.
            LevelData level = CreateSolvedLevel()
                .WithCharacters(
                    TestCharacters.CreateVictim(1, "name.anna"),
                    TestCharacters.Create(2, "name.anna"),
                    TestCharacters.Create(3, "name.clara"),
                    TestCharacters.Create(4, "name.dora"))
                .Build();

            // Act
            LevelValidationResult result = _validator.Validate(level);

            // Assert
            Assert.AreEqual(2, result.Errors.Count, "Expected two errors, got:\n" + string.Join("\n", result.Errors));
            AssertHasError(result, LevelValidationError.WrongCharacterCount(4, 3));
            AssertHasError(result, LevelValidationError.DuplicateCharacterName(2));
        }

        [Test]
        public void Validate_SameNameAndSolutionError_ReturnsBothErrors()
        {
            // Arrange
            // DuplicateCharacterName is not a blocking error: the solution rules
            // do not read names. So a solution error must still be reported.
            // Character 3 has no cell in the solution.
            LevelData level = CreateSolvedLevel()
                .WithCharacters(
                    TestCharacters.CreateVictim(1, "name.anna"),
                    TestCharacters.Create(2, "name.anna"),
                    TestCharacters.Create(3, "name.clara"))
                .WithSolution((1, 1, 0), (2, 2, 1))
                .Build();

            // Act
            LevelValidationResult result = _validator.Validate(level);

            // Assert
            Assert.AreEqual(2, result.Errors.Count, "Expected two errors, got:\n" + string.Join("\n", result.Errors));
            AssertHasError(result, LevelValidationError.DuplicateCharacterName(2));
            AssertHasError(result, LevelValidationError.CharacterNotInSolution(3));
        }

        // ---------- Objects ----------

        [Test]
        public void Validate_ObjectInsideGrid_ReturnsValidResult()
        {
            // Arrange
            LevelData level = new LevelBuilder(3, 3)
                .WithRoom(1, (2, 2))
                .WithBackgroundRoom(100)
                .WithObject(1, TestObjectTypes.Sofa, (0, 0), (0, 1))
                .WithSolution((1, 0, 0), (2, 1, 1), (3, 2, 2))
                .Build();

            // Act
            LevelValidationResult result = _validator.Validate(level);

            // Assert
            AssertValid(result);
        }

        [Test]
        public void Validate_ObjectCellOutsideGrid_ReturnsObjectError()
        {
            // Arrange
            LevelData level = new LevelBuilder(3, 3)
                .WithRoom(1, (2, 2))
                .WithBackgroundRoom(100)
                .WithObject(1, TestObjectTypes.Sofa, (3, 0), (3, 1))
                .WithSolution((1, 0, 0), (2, 1, 1), (3, 2, 2))
                .Build();

            // Act
            LevelValidationResult result = _validator.Validate(level);

            // Assert
            AssertSingleError(result, LevelValidationError.ObjectOutsideGrid(1));
        }

        [Test]
        public void Validate_ObjectWithNegativeCell_ReturnsObjectError()
        {
            // Arrange
            LevelData level = new LevelBuilder(3, 3)
                .WithRoom(1, (2, 2))
                .WithBackgroundRoom(100)
                .WithObject(1, TestObjectTypes.Sofa, (0, -1))
                .WithSolution((1, 0, 0), (2, 1, 1), (3, 2, 2))
                .Build();

            // Act
            LevelValidationResult result = _validator.Validate(level);

            // Assert
            AssertSingleError(result, LevelValidationError.ObjectOutsideGrid(1));
        }

        [Test]
        public void Validate_ObjectWithManyCellsOutside_ReturnsOneError()
        {
            // Arrange
            LevelData level = new LevelBuilder(3, 3)
                .WithRoom(1, (2, 2))
                .WithBackgroundRoom(100)
                .WithObject(1, TestObjectTypes.Sofa, (3, 0), (4, 0))
                .WithSolution((1, 0, 0), (2, 1, 1), (3, 2, 2))
                .Build();

            // Act
            LevelValidationResult result = _validator.Validate(level);

            // Assert
            AssertSingleError(result, LevelValidationError.ObjectOutsideGrid(1));
        }

        // Rule 2: object ids are unique.
        // Every object here is a one-cell sofa on its own cell, so the objects do not
        // overlap, are connected and are in one room: only the id rule can find an error.
        // Ids are below 1000, so they never meet the tables from WithBlockedCell.

        [Test]
        public void Validate_ObjectsWithDifferentIds_ReturnsValidResult()
        {
            // Arrange
            LevelData level = new LevelBuilder(3, 3)
                .WithRoom(1, (2, 2))
                .WithBackgroundRoom(100)
                .WithObject(1, TestObjectTypes.Sofa, (0, 0))
                .WithObject(2, TestObjectTypes.Sofa, (1, 0))
                .WithSolution((1, 0, 0), (2, 1, 1), (3, 2, 2))
                .Build();

            // Act
            LevelValidationResult result = _validator.Validate(level);

            // Assert
            AssertValid(result);
        }

        [Test]
        public void Validate_TwoObjectsWithSameId_ReturnsDuplicateError()
        {
            // Arrange
            LevelData level = new LevelBuilder(3, 3)
                .WithRoom(1, (2, 2))
                .WithBackgroundRoom(100)
                .WithObject(1, TestObjectTypes.Sofa, (0, 0))
                .WithObject(1, TestObjectTypes.Sofa, (1, 0))
                .WithSolution((1, 0, 0), (2, 1, 1), (3, 2, 2))
                .Build();

            // Act
            LevelValidationResult result = _validator.Validate(level);

            // Assert
            AssertSingleError(result, LevelValidationError.DuplicateObjectId(1));
        }

        // The same id three times is still one problem, so one error, not two.
        [Test]
        public void Validate_ThreeObjectsWithSameId_ReturnsOneError()
        {
            // Arrange
            LevelData level = new LevelBuilder(3, 3)
                .WithRoom(1, (2, 2))
                .WithBackgroundRoom(100)
                .WithObject(1, TestObjectTypes.Sofa, (0, 0))
                .WithObject(1, TestObjectTypes.Sofa, (1, 0))
                .WithObject(1, TestObjectTypes.Sofa, (0, 1))
                .WithSolution((1, 0, 0), (2, 1, 1), (3, 2, 2))
                .Build();

            // Act
            LevelValidationResult result = _validator.Validate(level);

            // Assert
            AssertSingleError(result, LevelValidationError.DuplicateObjectId(1));
        }

        [Test]
        public void Validate_TwoDifferentDuplicateObjectIds_ReturnsErrorForEachId()
        {
            // Arrange
            LevelData level = new LevelBuilder(3, 3)
                .WithRoom(1, (2, 2))
                .WithBackgroundRoom(100)
                .WithObject(1, TestObjectTypes.Sofa, (0, 0))
                .WithObject(1, TestObjectTypes.Sofa, (1, 0))
                .WithObject(2, TestObjectTypes.Sofa, (0, 1))
                .WithObject(2, TestObjectTypes.Sofa, (1, 1))
                .WithSolution((1, 0, 0), (2, 1, 1), (3, 2, 2))
                .Build();

            // Act
            LevelValidationResult result = _validator.Validate(level);

            // Assert
            Assert.AreEqual(2, result.Errors.Count, "Expected 2 errors, got:\n" + string.Join("\n", result.Errors));
            AssertHasError(result, LevelValidationError.DuplicateObjectId(1));
            AssertHasError(result, LevelValidationError.DuplicateObjectId(2));
        }

        // The id rule does not touch the grid, so it also works for an object outside it.
        [Test]
        public void Validate_DuplicateIdOutsideGrid_ReturnsBothErrors()
        {
            // Arrange
            LevelData level = new LevelBuilder(3, 3)
                .WithRoom(1, (2, 2))
                .WithBackgroundRoom(100)
                .WithObject(1, TestObjectTypes.Sofa, (0, 0))
                .WithObject(1, TestObjectTypes.Sofa, (5, 5))
                .WithSolution((1, 0, 0), (2, 1, 1), (3, 2, 2))
                .Build();

            // Act
            LevelValidationResult result = _validator.Validate(level);

            // Assert
            Assert.AreEqual(2, result.Errors.Count, "Expected 2 errors, got:\n" + string.Join("\n", result.Errors));
            AssertHasError(result, LevelValidationError.ObjectOutsideGrid(1));
            AssertHasError(result, LevelValidationError.DuplicateObjectId(1));
        }

        // Rule 3: objects do not overlap.
        // All objects here are sofas with different ids, inside the grid and in one room,
        // so only the overlap rule can find an error.

        [Test]
        public void Validate_ObjectsOnNeighbourCells_ReturnsValidResult()
        {
            // Arrange
            LevelData level = new LevelBuilder(3, 3)
                .WithRoom(1, (2, 2))
                .WithBackgroundRoom(100)
                .WithObject(1, TestObjectTypes.Sofa, (0, 0), (1, 0))
                .WithObject(2, TestObjectTypes.Sofa, (0, 1), (1, 1))
                .WithSolution((1, 0, 0), (2, 1, 1), (3, 2, 2))
                .Build();

            // Act
            LevelValidationResult result = _validator.Validate(level);

            // Assert
            AssertValid(result);
        }

        [Test]
        public void Validate_ObjectOnCellOfAnotherObject_ReturnsOverlapError()
        {
            // Arrange
            // A big sofa on (0, 0) and (1, 0), a small sofa on (1, 0): they share one cell.
            LevelData level = new LevelBuilder(3, 3)
                .WithRoom(1, (2, 2))
                .WithBackgroundRoom(100)
                .WithObject(1, TestObjectTypes.Sofa, (0, 0), (1, 0))
                .WithObject(2, TestObjectTypes.Sofa, (1, 0))
                .Build();

            // Act
            LevelValidationResult result = _validator.Validate(level);

            // Assert
            AssertSingleError(result, LevelValidationError.ObjectsOverlap(new GridPosition(1, 0)));
        }

        // Three objects on one cell are still one problem on one cell, so one error.
        [Test]
        public void Validate_ThreeObjectsOnSameCell_ReturnsOneError()
        {
            // Arrange
            LevelData level = new LevelBuilder(3, 3)
                .WithRoom(1, (2, 2))
                .WithBackgroundRoom(100)
                .WithObject(1, TestObjectTypes.Sofa, (1, 1))
                .WithObject(2, TestObjectTypes.Sofa, (1, 1))
                .WithObject(3, TestObjectTypes.Sofa, (1, 1))
                .Build();

            // Act
            LevelValidationResult result = _validator.Validate(level);

            // Assert
            AssertSingleError(result, LevelValidationError.ObjectsOverlap(new GridPosition(1, 1)));
        }

        // One error for each shared cell, so a level editor can show every bad cell.
        [Test]
        public void Validate_ObjectsOverlapOnTwoCells_ReturnsErrorForEachCell()
        {
            // Arrange
            LevelData level = new LevelBuilder(3, 3)
                .WithRoom(1, (2, 2))
                .WithBackgroundRoom(100)
                .WithObject(1, TestObjectTypes.Sofa, (0, 0), (1, 0))
                .WithObject(2, TestObjectTypes.Sofa, (0, 0), (1, 0))
                .Build();

            // Act
            LevelValidationResult result = _validator.Validate(level);

            // Assert
            Assert.AreEqual(2, result.Errors.Count, "Expected 2 errors, got:\n" + string.Join("\n", result.Errors));
            AssertHasError(result, LevelValidationError.ObjectsOverlap(new GridPosition(0, 0)));
            AssertHasError(result, LevelValidationError.ObjectsOverlap(new GridPosition(1, 0)));
        }

        // The overlap rule does not use the grid, so it finds an overlap outside the grid too.
        [Test]
        public void Validate_ObjectsOverlapOutsideGrid_ReturnsAllErrors()
        {
            // Arrange
            LevelData level = new LevelBuilder(3, 3)
                .WithRoom(1, (2, 2))
                .WithBackgroundRoom(100)
                .WithObject(1, TestObjectTypes.Sofa, (5, 5))
                .WithObject(2, TestObjectTypes.Sofa, (5, 5))
                .Build();

            // Act
            LevelValidationResult result = _validator.Validate(level);

            // Assert
            Assert.AreEqual(3, result.Errors.Count, "Expected 3 errors, got:\n" + string.Join("\n", result.Errors));
            AssertHasError(result, LevelValidationError.ObjectOutsideGrid(1));
            AssertHasError(result, LevelValidationError.ObjectOutsideGrid(2));
            AssertHasError(result, LevelValidationError.ObjectsOverlap(new GridPosition(5, 5)));
        }

        // Rule 4: an object is in one room.
        // Room 1 is the bottom row, the rest is the background room 100.
        // Objects are sofas with different ids, so no other object rule finds an error.

        [Test]
        public void Validate_ObjectInOneRoom_ReturnsValidResult()
        {
            // Arrange
            // North is up, y=0 is the bottom row (South).
            // y=2:  .   .   .
            // y=1:  .   .   .
            // y=0:  S1  S1  1    <- the sofa is inside room 1.
            LevelData level = new LevelBuilder(3, 3)
                .WithRoom(1, (0, 0), (1, 0), (2, 0))
                .WithBackgroundRoom(100)
                .WithObject(1, TestObjectTypes.Sofa, (0, 0), (1, 0))
                .WithSolution((1, 1, 1), (2, 2, 2), (3, 0, 0))
                .Build();

            // Act
            LevelValidationResult result = _validator.Validate(level);

            // Assert
            AssertValid(result);
        }

        [Test]
        public void Validate_ObjectInTwoRooms_ReturnsObjectError()
        {
            // Arrange
            // North is up, y=0 is the bottom row (South).
            // y=2:  .   .   .
            // y=1:  .   .   S    <- this cell of the sofa is in the background room 100.
            // y=0:  1   1   S1   <- this cell of the sofa is in room 1.
            LevelData level = new LevelBuilder(3, 3)
                .WithRoom(1, (0, 0), (1, 0), (2, 0))
                .WithBackgroundRoom(100)
                .WithObject(1, TestObjectTypes.Sofa, (2, 0), (2, 1))
                .WithSolution((1, 1, 1), (2, 2, 2), (3, 0, 0))
                .Build();

            // Act
            LevelValidationResult result = _validator.Validate(level);

            // Assert
            AssertSingleError(result, LevelValidationError.ObjectInSeveralRooms(1));
        }

        // A cell without a room counts as one more "room": the sofa is half in room 1
        // and half on a cell with no room. CellHasNoRoom reports the cell itself.
        [Test]
        public void Validate_ObjectOnRoomAndOnCellWithoutRoom_ReturnsBothErrors()
        {
            // Arrange
            // North is up, y=0 is the bottom row (South).
            // y=2:  .   .   .
            // y=1:  S0  .   .    <- 0 = this cell has no room.
            // y=0:  S1  1   1
            LevelData level = new LevelBuilder(3, 3)
                .WithRoom(1, (0, 0), (1, 0), (2, 0))
                .WithRoom(GridCell.NoRoom, (0, 1))
                .WithBackgroundRoom(100)
                .WithObject(1, TestObjectTypes.Sofa, (0, 0), (0, 1))
                .Build();

            // Act
            LevelValidationResult result = _validator.Validate(level);

            // Assert
            Assert.AreEqual(2, result.Errors.Count, "Expected 2 errors, got:\n" + string.Join("\n", result.Errors));
            AssertHasError(result, LevelValidationError.CellHasNoRoom(new GridPosition(0, 1)));
            AssertHasError(result, LevelValidationError.ObjectInSeveralRooms(1));
        }

        // The room rule must skip an object outside the grid: Grid.GetCell would throw there.
        // The object gets only the ObjectOutsideGrid error, not a second one.
        [Test]
        public void Validate_ObjectPartlyOutsideGrid_ReturnsOnlyOutsideError()
        {
            // Arrange
            LevelData level = new LevelBuilder(3, 3)
                .WithRoom(1, (0, 0), (1, 0), (2, 0))
                .WithBackgroundRoom(100)
                .WithObject(1, TestObjectTypes.Sofa, (2, 0), (3, 0))
                .WithSolution((1, 1, 1), (2, 2, 2), (3, 0, 0))
                .Build();

            // Act
            LevelValidationResult result = _validator.Validate(level);

            // Assert
            AssertSingleError(result, LevelValidationError.ObjectOutsideGrid(1));
        }

        // Every object is checked: two bad objects give two errors.
        [Test]
        public void Validate_TwoObjectsInTwoRooms_ReturnsErrorForEachObject()
        {
            // Arrange
            LevelData level = new LevelBuilder(3, 3)
                .WithRoom(1, (0, 0), (1, 0), (2, 0))
                .WithBackgroundRoom(100)
                .WithObject(1, TestObjectTypes.Sofa, (0, 0), (0, 1))
                .WithObject(2, TestObjectTypes.Sofa, (2, 0), (2, 1))
                .WithSolution((1, 1, 1), (2, 2, 2), (3, 0, 0))
                .Build();

            // Act
            LevelValidationResult result = _validator.Validate(level);

            // Assert
            Assert.AreEqual(2, result.Errors.Count, "Expected 2 errors, got:\n" + string.Join("\n", result.Errors));
            AssertHasError(result, LevelValidationError.ObjectInSeveralRooms(1));
            AssertHasError(result, LevelValidationError.ObjectInSeveralRooms(2));
        }

        // Rule 5: an object is connected.
        // Room 1 is the cell (2, 2), the rest is the background room 100. All objects
        // are sofas in the background room, so no other object rule finds an error.

        [Test]
        public void Validate_ObjectFromOneCell_ReturnsValidResult()
        {
            // Arrange
            // One cell is always connected: there is nothing to split.
            LevelData level = new LevelBuilder(3, 3)
                .WithRoom(1, (2, 2))
                .WithBackgroundRoom(100)
                .WithObject(1, TestObjectTypes.Sofa, (0, 0))
                .WithSolution((1, 0, 0), (2, 1, 1), (3, 2, 2))
                .Build();

            // Act
            LevelValidationResult result = _validator.Validate(level);

            // Assert
            AssertValid(result);
        }

        [Test]
        public void Validate_ConnectedObject_ReturnsValidResult()
        {
            // Arrange
            LevelData level = new LevelBuilder(3, 3)
                .WithRoom(1, (2, 2))
                .WithBackgroundRoom(100)
                .WithObject(1, TestObjectTypes.Sofa, (0, 0), (1, 0))
                .WithSolution((1, 0, 0), (2, 1, 1), (3, 2, 2))
                .Build();

            // Act
            LevelValidationResult result = _validator.Validate(level);

            // Assert
            AssertValid(result);
        }

        [Test]
        public void Validate_ObjectShapedLikeL_ReturnsValidResult()
        {
            // Arrange
            // North is up, y=0 is the bottom row (South).
            // y=2:  .   .   1
            // y=1:  .   S   .
            // y=0:  S   S   .    <- the sofa turns a corner, but every cell touches the next one.
            LevelData level = new LevelBuilder(3, 3)
                .WithRoom(1, (2, 2))
                .WithBackgroundRoom(100)
                .WithObject(1, TestObjectTypes.Sofa, (0, 0), (1, 0), (1, 1))
                .WithSolution((1, 0, 0), (2, 1, 1), (3, 2, 2))
                .Build();

            // Act
            LevelValidationResult result = _validator.Validate(level);

            // Assert
            AssertValid(result);
        }

        [Test]
        public void Validate_ObjectWithDiagonalCells_ReturnsObjectError()
        {
            // Arrange
            // North is up, y=0 is the bottom row (South).
            // y=2:  .   .   1
            // y=1:  .   S   .
            // y=0:  S   .   .    <- the cells touch only at a corner: diagonal is not a neighbour.
            LevelData level = new LevelBuilder(3, 3)
                .WithRoom(1, (2, 2))
                .WithBackgroundRoom(100)
                .WithObject(1, TestObjectTypes.Sofa, (0, 0), (1, 1))
                .WithSolution((1, 0, 0), (2, 1, 1), (3, 2, 2))
                .Build();

            // Act
            LevelValidationResult result = _validator.Validate(level);

            // Assert
            AssertSingleError(result, LevelValidationError.ObjectDisconnected(1));
        }

        [Test]
        public void Validate_ObjectWithGap_ReturnsObjectError()
        {
            // Arrange
            // North is up, y=0 is the bottom row (South).
            // y=2:  .   .   1
            // y=1:  .   .   .
            // y=0:  S   .   S    <- an empty cell between the two parts.
            LevelData level = new LevelBuilder(3, 3)
                .WithRoom(1, (2, 2))
                .WithBackgroundRoom(100)
                .WithObject(1, TestObjectTypes.Sofa, (0, 0), (2, 0))
                .WithSolution((1, 0, 0), (2, 1, 1), (3, 2, 2))
                .Build();

            // Act
            LevelValidationResult result = _validator.Validate(level);

            // Assert
            AssertSingleError(result, LevelValidationError.ObjectDisconnected(1));
        }

        // The connected rule does not use the grid, so it checks an object outside the grid too.
        [Test]
        public void Validate_DisconnectedObjectOutsideGrid_ReturnsBothErrors()
        {
            // Arrange
            LevelData level = new LevelBuilder(3, 3)
                .WithRoom(1, (2, 2))
                .WithBackgroundRoom(100)
                .WithObject(1, TestObjectTypes.Sofa, (3, 0), (5, 0))
                .WithSolution((1, 0, 0), (2, 1, 1), (3, 2, 2))
                .Build();

            // Act
            LevelValidationResult result = _validator.Validate(level);

            // Assert
            Assert.AreEqual(2, result.Errors.Count, "Expected 2 errors, got:\n" + string.Join("\n", result.Errors));
            AssertHasError(result, LevelValidationError.ObjectOutsideGrid(1));
            AssertHasError(result, LevelValidationError.ObjectDisconnected(1));
        }

        // ---------- Room names ----------
        // Room 1 is the cell (2, 2), the rest is the background room 100.
        // Every test gives its own names with WithRoomInfos: without it, LevelBuilder
        // gives every room a correct name and no rule could find an error.

        [Test]
        public void Validate_EveryRoomHasName_ReturnsValidResult()
        {
            // Arrange
            LevelData level = new LevelBuilder(3, 3)
                .WithRoom(1, (2, 2))
                .WithBackgroundRoom(100)
                .WithRoomInfos(new RoomInfo(1, "room.kitchen"), new RoomInfo(100, "room.hall"))
                .WithSolution((1, 0, 0), (2, 1, 1), (3, 2, 2))
                .Build();

            // Act
            LevelValidationResult result = _validator.Validate(level);

            // Assert
            AssertValid(result);
        }

        [Test]
        public void Validate_RoomWithoutName_ReturnsRoomError()
        {
            // Arrange
            LevelData level = new LevelBuilder(3, 3)
                .WithRoom(1, (2, 2))
                .WithBackgroundRoom(100)
                .WithRoomInfos(new RoomInfo(100, "room.hall"))
                .WithSolution((1, 0, 0), (2, 1, 1), (3, 2, 2))
                .Build();

            // Act
            LevelValidationResult result = _validator.Validate(level);

            // Assert
            AssertSingleError(result, LevelValidationError.RoomHasNoName(1));
        }

        // WithRoomInfos() with no arguments: a level where no room has a name.
        [Test]
        public void Validate_LevelWithoutNames_ReturnsErrorForEachRoom()
        {
            // Arrange
            LevelData level = new LevelBuilder(3, 3)
                .WithRoom(1, (2, 2))
                .WithBackgroundRoom(100)
                .WithRoomInfos()
                .WithSolution((1, 0, 0), (2, 1, 1), (3, 2, 2))
                .Build();

            // Act
            LevelValidationResult result = _validator.Validate(level);

            // Assert
            Assert.AreEqual(2, result.Errors.Count, "Expected 2 errors, got:\n" + string.Join("\n", result.Errors));
            AssertHasError(result, LevelValidationError.RoomHasNoName(1));
            AssertHasError(result, LevelValidationError.RoomHasNoName(100));
        }

        // Room 7 is not in the grid: most likely a typo of the level designer.
        [Test]
        public void Validate_NameWithoutRoom_ReturnsInfoError()
        {
            // Arrange
            LevelData level = new LevelBuilder(3, 3)
                .WithRoom(1, (2, 2))
                .WithBackgroundRoom(100)
                .WithRoomInfos(new RoomInfo(1, "room.kitchen"), new RoomInfo(100, "room.hall"), new RoomInfo(7, "room.garden"))
                .WithSolution((1, 0, 0), (2, 1, 1), (3, 2, 2))
                .Build();

            // Act
            LevelValidationResult result = _validator.Validate(level);

            // Assert
            AssertSingleError(result, LevelValidationError.RoomInfoWithoutRoom(7));
        }

        // Two names for the missing room 7: one "without room" error (not two)
        // and one "duplicate" error.
        [Test]
        public void Validate_TwoNamesForMissingRoom_ReturnsOneErrorOfEachKind()
        {
            // Arrange
            LevelData level = new LevelBuilder(3, 3)
                .WithRoom(1, (2, 2))
                .WithBackgroundRoom(100)
                .WithRoomInfos(new RoomInfo(1, "room.kitchen"), new RoomInfo(100, "room.hall"), new RoomInfo(7, "room.garden"), new RoomInfo(7, "room.garden_2"))
                .WithSolution((1, 0, 0), (2, 1, 1), (3, 2, 2))
                .Build();

            // Act
            LevelValidationResult result = _validator.Validate(level);

            // Assert
            Assert.AreEqual(2, result.Errors.Count, "Expected 2 errors, got:\n" + string.Join("\n", result.Errors));
            AssertHasError(result, LevelValidationError.RoomInfoWithoutRoom(7));
            AssertHasError(result, LevelValidationError.DuplicateRoomInfo(7));
        }

        [Test]
        public void Validate_TwoNamesForOneRoom_ReturnsDuplicateError()
        {
            // Arrange
            LevelData level = new LevelBuilder(3, 3)
                .WithRoom(1, (2, 2))
                .WithBackgroundRoom(100)
                .WithRoomInfos(new RoomInfo(1, "room.kitchen"), new RoomInfo(1, "room.kitchen_2"), new RoomInfo(100, "room.hall"))
                .WithSolution((1, 0, 0), (2, 1, 1), (3, 2, 2))
                .Build();

            // Act
            LevelValidationResult result = _validator.Validate(level);

            // Assert
            AssertSingleError(result, LevelValidationError.DuplicateRoomInfo(1));
        }

        // The same id three times is still one problem, so one error.
        [Test]
        public void Validate_ThreeNamesForOneRoom_ReturnsOneError()
        {
            // Arrange
            LevelData level = new LevelBuilder(3, 3)
                .WithRoom(1, (2, 2))
                .WithBackgroundRoom(100)
                .WithRoomInfos(new RoomInfo(1, "room.kitchen"), new RoomInfo(1, "room.kitchen_2"), new RoomInfo(1, "room.kitchen_3"), new RoomInfo(100, "room.hall"))
                .WithSolution((1, 0, 0), (2, 1, 1), (3, 2, 2))
                .Build();

            // Act
            LevelValidationResult result = _validator.Validate(level);

            // Assert
            AssertSingleError(result, LevelValidationError.DuplicateRoomInfo(1));
        }

        // ---------- Solution: every character has a cell ----------
        // CreateSolvedLevel is a correct 3 x 3 level; CorrectSolution is its answer.
        // Tests remove a part of the answer or break the map, and check what happens.

        [Test]
        public void Validate_EveryCharacterHasCell_ReturnsValidResult()
        {
            // Arrange
            LevelData level = CreateSolvedLevel()
                .WithSolution(CorrectSolution)
                .Build();

            // Act
            LevelValidationResult result = _validator.Validate(level);

            // Assert
            AssertValid(result);
        }

        [Test]
        public void Validate_CharacterWithoutCell_ReturnsSolutionError()
        {
            // Arrange: character 3 has no cell. The victim (1) and character 2
            // are still alone in room 2, so no other solution rule can complain.
            LevelData level = CreateSolvedLevel()
                .WithSolution((1, 1, 0), (2, 2, 1))
                .Build();

            // Act
            LevelValidationResult result = _validator.Validate(level);

            // Assert
            AssertSingleError(result, LevelValidationError.CharacterNotInSolution(3));
        }

        // One error for each character, not one error for the whole solution:
        // the designer sees at once which characters are missing.
        [Test]
        public void Validate_EmptySolution_ReturnsErrorForEachCharacter()
        {
            // Arrange: no WithSolution, so the solution is empty.
            LevelData level = CreateSolvedLevel().Build();

            // Act
            LevelValidationResult result = _validator.Validate(level);

            // Assert
            Assert.AreEqual(4, result.Errors.Count, "Expected 4 errors, got:\n" + string.Join("\n", result.Errors));
            AssertHasError(result, LevelValidationError.CharacterNotInSolution(1));
            AssertHasError(result, LevelValidationError.CharacterNotInSolution(2));
            AssertHasError(result, LevelValidationError.CharacterNotInSolution(3));

            // Without solution cells LevelBuilder gives always-true default clues,
            // they leave every cell, so nobody is a starting character (rule 18).
            AssertHasError(result, LevelValidationError.NoStartingCharacter());
        }

        // A blocking error (a row without a free cell): a correct solution can not exist,
        // so solution errors would be only noise. Only the map error is reported.
        [Test]
        public void Validate_BlockingErrorAndEmptySolution_ReturnsNoSolutionErrors()
        {
            // Arrange: the same map as in Validate_RowWithoutFreeCell_ReturnsRowError.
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

        // A non-blocking error (rooms without names) does not change the answer,
        // so it must not hide the solution errors.
        [Test]
        public void Validate_NonBlockingErrorAndEmptySolution_ReturnsSolutionErrors()
        {
            // Arrange
            LevelData level = CreateSolvedLevel()
                .WithRoomInfos()
                .Build();

            // Act
            LevelValidationResult result = _validator.Validate(level);

            // Assert
            Assert.AreEqual(6, result.Errors.Count, "Expected 6 errors, got:\n" + string.Join("\n", result.Errors));
            AssertHasError(result, LevelValidationError.RoomHasNoName(1));
            AssertHasError(result, LevelValidationError.RoomHasNoName(2));
            AssertHasError(result, LevelValidationError.CharacterNotInSolution(1));
            AssertHasError(result, LevelValidationError.CharacterNotInSolution(2));
            AssertHasError(result, LevelValidationError.CharacterNotInSolution(3));

            // Empty solution: always-true default clues, no starting character (rule 18).
            AssertHasError(result, LevelValidationError.NoStartingCharacter());
        }

        // The other way round: a non-blocking error with a correct solution
        // gives only its own error, the solution rules add nothing.
        [Test]
        public void Validate_NonBlockingErrorAndCorrectSolution_ReturnsOnlyThatError()
        {
            // Arrange
            LevelData level = CreateSolvedLevel()
                .WithRoomInfos(new RoomInfo(2, "room.hall"))
                .WithSolution(CorrectSolution)
                .Build();

            // Act
            LevelValidationResult result = _validator.Validate(level);

            // Assert
            AssertSingleError(result, LevelValidationError.RoomHasNoName(1));
        }

        // ---------- Solution: only known characters ----------

        // A typo: the solution says 4 instead of 3. The designer gets both sides of it.
        // The cell (0, 2) is the same as in CorrectSolution, so the victim and
        // character 2 are still alone in room 2.
        [Test]
        public void Validate_TypoInSolutionId_ReturnsMissingAndUnknownErrors()
        {
            // Arrange
            LevelData level = CreateSolvedLevel()
                .WithSolution((1, 1, 0), (2, 2, 1), (4, 0, 2))
                .Build();

            // Act
            LevelValidationResult result = _validator.Validate(level);

            // Assert
            Assert.AreEqual(2, result.Errors.Count, "Expected 2 errors, got:\n" + string.Join("\n", result.Errors));
            AssertHasError(result, LevelValidationError.CharacterNotInSolution(3));
            AssertHasError(result, LevelValidationError.SolutionUnknownCharacter(4));
        }

        // Real character ids start from 1, so id 0 is never a known character.
        [Test]
        public void Validate_SolutionWithIdZero_ReturnsUnknownError()
        {
            // Arrange
            LevelData level = CreateSolvedLevel()
                .WithSolution((1, 1, 0), (2, 2, 1), (0, 0, 2))
                .Build();

            // Act
            LevelValidationResult result = _validator.Validate(level);

            // Assert
            Assert.AreEqual(2, result.Errors.Count, "Expected 2 errors, got:\n" + string.Join("\n", result.Errors));
            AssertHasError(result, LevelValidationError.CharacterNotInSolution(3));
            AssertHasError(result, LevelValidationError.SolutionUnknownCharacter(0));
        }

        // One error for each unknown id, not one error for the whole solution.
        // Character 2 stays with the victim, so the victim's room rule has nothing to report.
        [Test]
        public void Validate_TwoUnknownIds_ReturnsErrorForEachId()
        {
            // Arrange: 4 instead of 3, and an extra entry 5.
            LevelData level = CreateSolvedLevel()
                .WithSolution((1, 1, 0), (2, 2, 1), (4, 0, 2), (5, 2, 2))
                .Build();

            // Act
            LevelValidationResult result = _validator.Validate(level);

            // Assert
            Assert.AreEqual(3, result.Errors.Count, "Expected 3 errors, got:\n" + string.Join("\n", result.Errors));
            AssertHasError(result, LevelValidationError.CharacterNotInSolution(3));
            AssertHasError(result, LevelValidationError.SolutionUnknownCharacter(4));
            AssertHasError(result, LevelValidationError.SolutionUnknownCharacter(5));
        }

        // An extra entry on top of a correct solution gives only one error.
        // Character 99 stands on (2, 2): the same row as character 3, the same column
        // as character 2 and in the victim's room. So this test also checks the decision
        // "the other solution rules skip unknown characters": if a future rule
        // (rows, columns, victim's room) counts character 99, this test fails.
        [Test]
        public void Validate_ExtraUnknownEntry_ReturnsOnlyUnknownError()
        {
            // Arrange
            LevelData level = CreateSolvedLevel()
                .WithSolution((1, 1, 0), (2, 2, 1), (3, 0, 2), (99, 2, 2))
                .Build();

            // Act
            LevelValidationResult result = _validator.Validate(level);

            // Assert
            AssertSingleError(result, LevelValidationError.SolutionUnknownCharacter(99));
        }

        // ---------- Solution: inside the grid ----------
        // Most tests move only character 3 (room 1). The victim and character 2
        // stay alone in room 2, so the other solution rules have nothing to report.

        [Test]
        public void Validate_SolutionCellRightOfGrid_ReturnsOutsideError()
        {
            // Arrange
            LevelData level = CreateSolvedLevel()
                .WithSolution((1, 1, 0), (2, 2, 1), (3, 3, 2))
                .Build();

            // Act
            LevelValidationResult result = _validator.Validate(level);

            // Assert
            AssertSingleError(result, LevelValidationError.SolutionOutsideGrid(3, new GridPosition(3, 2)));
        }

        [Test]
        public void Validate_SolutionCellWithNegativeX_ReturnsOutsideError()
        {
            // Arrange
            LevelData level = CreateSolvedLevel()
                .WithSolution((1, 1, 0), (2, 2, 1), (3, -1, 2))
                .Build();

            // Act
            LevelValidationResult result = _validator.Validate(level);

            // Assert
            AssertSingleError(result, LevelValidationError.SolutionOutsideGrid(3, new GridPosition(-1, 2)));
        }

        // y = 3 is above the top row of a 3 x 3 grid (North).
        [Test]
        public void Validate_SolutionCellAboveGrid_ReturnsOutsideError()
        {
            // Arrange
            LevelData level = CreateSolvedLevel()
                .WithSolution((1, 1, 0), (2, 2, 1), (3, 0, 3))
                .Build();

            // Act
            LevelValidationResult result = _validator.Validate(level);

            // Assert
            AssertSingleError(result, LevelValidationError.SolutionOutsideGrid(3, new GridPosition(0, 3)));
        }

        // One error for each character outside the grid.
        // Character 2 leaves the victim's room too. Characters outside the grid are
        // skipped by the other rules, so the victim's room rule (step 3.6) may report
        // that the victim is alone - decide it there.
        [Test]
        public void Validate_TwoCharactersOutsideGrid_ReturnsErrorForEach()
        {
            // Arrange
            LevelData level = CreateSolvedLevel()
                .WithSolution((1, 1, 0), (2, 5, 1), (3, 3, 2))
                .Build();

            // Act
            LevelValidationResult result = _validator.Validate(level);

            // Assert
            AssertHasError(result, LevelValidationError.SolutionOutsideGrid(2, new GridPosition(5, 1)));
            AssertHasError(result, LevelValidationError.SolutionOutsideGrid(3, new GridPosition(3, 2)));
        }

        // An unknown character outside the grid is reported only once, as unknown.
        [Test]
        public void Validate_UnknownCharacterOutsideGrid_ReturnsOnlyUnknownError()
        {
            // Arrange
            LevelData level = CreateSolvedLevel()
                .WithSolution((1, 1, 0), (2, 2, 1), (3, 0, 2), (99, 5, 5))
                .Build();

            // Act
            LevelValidationResult result = _validator.Validate(level);

            // Assert
            AssertSingleError(result, LevelValidationError.SolutionUnknownCharacter(99));
        }

        // ---------- Solution: not on Blocked cells ----------
        // The tables stand under characters of CorrectSolution. After each table every row,
        // column and room still has a free cell, so no blocking error stops the solution rules.

        [Test]
        public void Validate_CharacterOnTable_ReturnsBlockedError()
        {
            // Arrange: a table under character 3.
            LevelData level = CreateSolvedLevel()
                .WithBlockedCell(1, (0, 2))
                .WithSolution(CorrectSolution)
                .Build();

            // Act
            LevelValidationResult result = _validator.Validate(level);

            // Assert
            AssertSingleError(result, LevelValidationError.SolutionOnBlockedCell(3, new GridPosition(0, 2)));
        }

        [Test]
        public void Validate_TwoCharactersOnTables_ReturnsErrorForEach()
        {
            // Arrange: tables under character 2 (room 2) and character 3 (room 1).
            LevelData level = CreateSolvedLevel()
                .WithBlockedCell(2, (2, 1))
                .WithBlockedCell(1, (0, 2))
                .WithSolution(CorrectSolution)
                .Build();

            // Act
            LevelValidationResult result = _validator.Validate(level);

            // Assert
            Assert.AreEqual(3, result.Errors.Count, "Expected 3 errors, got:\n" + string.Join("\n", result.Errors));
            AssertHasError(result, LevelValidationError.SolutionOnBlockedCell(2, new GridPosition(2, 1)));
            AssertHasError(result, LevelValidationError.SolutionOnBlockedCell(3, new GridPosition(0, 2)));

            // The default clues of LevelBuilder point at the solution cells, and both are
            // tables now. Nobody can stand there, so nobody is a starting character (rule 18).
            AssertHasError(result, LevelValidationError.NoStartingCharacter());
        }

        // A character can sit on a sofa: an object on the cell is not always an error.
        [Test]
        public void Validate_CharacterOnSofa_ReturnsValidResult()
        {
            // Arrange: a sofa under character 3.
            LevelData level = CreateSolvedLevel()
                .WithObject(1, TestObjectTypes.Sofa, (0, 2))
                .WithSolution(CorrectSolution)
                .Build();

            // Act
            LevelValidationResult result = _validator.Validate(level);

            // Assert
            AssertValid(result);
        }

        // A table and character 3 on the same cell outside the grid.
        // IsBlocked does not check the grid bounds, so the rule must skip this cell itself.
        // Each problem gives one error: the object is outside, the character is outside.
        [Test]
        public void Validate_CharacterOnTableOutsideGrid_ReturnsOnlyOutsideErrors()
        {
            // Arrange
            LevelData level = CreateSolvedLevel()
                .WithObject(50, TestObjectTypes.Table, (3, 2))
                .WithSolution((1, 1, 0), (2, 2, 1), (3, 3, 2))
                .Build();

            // Act
            LevelValidationResult result = _validator.Validate(level);

            // Assert
            Assert.AreEqual(2, result.Errors.Count, "Expected 2 errors, got:\n" + string.Join("\n", result.Errors));
            AssertHasError(result, LevelValidationError.ObjectOutsideGrid(50));
            AssertHasError(result, LevelValidationError.SolutionOutsideGrid(3, new GridPosition(3, 2)));
        }

        // An unknown character on a table is reported only once, as unknown.
        [Test]
        public void Validate_UnknownCharacterOnTable_ReturnsOnlyUnknownError()
        {
            // Arrange
            LevelData level = CreateSolvedLevel()
                .WithBlockedCell(2, (2, 2))
                .WithSolution((1, 1, 0), (2, 2, 1), (3, 0, 2), (99, 2, 2))
                .Build();

            // Act
            LevelValidationResult result = _validator.Validate(level);

            // Assert
            AssertSingleError(result, LevelValidationError.SolutionUnknownCharacter(99));
        }

        // ---------- Solution: one character per row and column ----------
        // In every test the victim (1) and character 2 stay alone in room 2,
        // so only the row and column rules can find a problem.

        [Test]
        public void Validate_TwoCharactersInOneRow_ReturnsRowError()
        {
            // Arrange: character 3 moves to row 1, where character 2 already is.
            LevelData level = CreateSolvedLevel()
                .WithSolution((1, 1, 0), (2, 2, 1), (3, 0, 1))
                .Build();

            // Act
            LevelValidationResult result = _validator.Validate(level);

            // Assert
            AssertSingleError(result, LevelValidationError.SolutionRowConflict(1));
        }

        [Test]
        public void Validate_TwoCharactersInOneColumn_ReturnsColumnError()
        {
            // Arrange: character 2 moves to column 1, where the victim already is.
            LevelData level = CreateSolvedLevel()
                .WithSolution((1, 1, 0), (2, 1, 1), (3, 0, 2))
                .Build();

            // Act
            LevelValidationResult result = _validator.Validate(level);

            // Assert
            AssertSingleError(result, LevelValidationError.SolutionColumnConflict(1));
        }

        // Two characters on one cell are in the same row AND the same column.
        // There is no separate rule for it (see the decision log): these two errors are enough.
        [Test]
        public void Validate_TwoCharactersOnOneCell_ReturnsRowAndColumnErrors()
        {
            // Arrange: character 2 stands on the cell of the victim.
            LevelData level = CreateSolvedLevel()
                .WithSolution((1, 1, 0), (2, 1, 0), (3, 0, 2))
                .Build();

            // Act
            LevelValidationResult result = _validator.Validate(level);

            // Assert
            Assert.AreEqual(2, result.Errors.Count, "Expected 2 errors, got:\n" + string.Join("\n", result.Errors));
            AssertHasError(result, LevelValidationError.SolutionRowConflict(0));
            AssertHasError(result, LevelValidationError.SolutionColumnConflict(1));
        }

        // Three characters in one row are still one problem, so one error.
        //     y=2   .  .  .
        //     y=1  [3][1][2]
        //     y=0   .  .  .
        [Test]
        public void Validate_ThreeCharactersInOneRow_ReturnsOneError()
        {
            // Arrange
            LevelData level = CreateSolvedLevel()
                .WithSolution((1, 1, 1), (2, 2, 1), (3, 0, 1))
                .Build();

            // Act
            LevelValidationResult result = _validator.Validate(level);

            // Assert
            AssertSingleError(result, LevelValidationError.SolutionRowConflict(1));
        }

        // The error must name the row, not the number of characters in it.
        // Three characters in row 0: with the bug "count instead of row" the error
        // would say row 3, and a 3 x 3 grid has no row 3 at all.
        [Test]
        public void Validate_RowConflict_ReturnsRowNumberNotCount()
        {
            // Arrange
            LevelData level = CreateSolvedLevel()
                .WithSolution((1, 1, 0), (2, 2, 0), (3, 0, 0))
                .Build();

            // Act
            LevelValidationResult result = _validator.Validate(level);

            // Assert
            AssertSingleError(result, LevelValidationError.SolutionRowConflict(0));
        }

        // Character 3 is outside the grid, but "in row 1" with character 2.
        // It is already reported as outside, so it is not counted in the row.
        [Test]
        public void Validate_CharacterOutsideGridInBusyRow_ReturnsOnlyOutsideError()
        {
            // Arrange
            LevelData level = CreateSolvedLevel()
                .WithSolution((1, 1, 0), (2, 2, 1), (3, 5, 1))
                .Build();

            // Act
            LevelValidationResult result = _validator.Validate(level);

            // Assert
            AssertSingleError(result, LevelValidationError.SolutionOutsideGrid(3, new GridPosition(5, 1)));
        }

        // A character on a table is still counted in its row: "on a table" and
        // "two in one row" are two different problems.
        [Test]
        public void Validate_CharacterOnTableInBusyRow_ReturnsBlockedAndRowErrors()
        {
            // Arrange: character 3 moves to (0, 1) and stands on a table there.
            LevelData level = CreateSolvedLevel()
                .WithBlockedCell(1, (0, 1))
                .WithSolution((1, 1, 0), (2, 2, 1), (3, 0, 1))
                .Build();

            // Act
            LevelValidationResult result = _validator.Validate(level);

            // Assert
            Assert.AreEqual(2, result.Errors.Count, "Expected 2 errors, got:\n" + string.Join("\n", result.Errors));
            AssertHasError(result, LevelValidationError.SolutionOnBlockedCell(3, new GridPosition(0, 1)));
            AssertHasError(result, LevelValidationError.SolutionRowConflict(1));
        }

        // ---------- Solution: the victim is alone with the killer ----------
        // On CreateSolvedLevel the victim can not be alone without a row or column conflict,
        // so the first two tests use their own small maps.

        // Three rooms, one for each column: every character is alone in its room.
        //     y=2  [3] .  .
        //     y=1   .  . [2]
        //     y=0   . [1] .
        //         r1  r2  r3
        [Test]
        public void Validate_VictimAloneInRoom_ReturnsVictimError()
        {
            // Arrange
            LevelData level = new LevelBuilder(3, 3)
                .WithRoom(1, (0, 0), (0, 1), (0, 2))
                .WithRoom(2, (1, 0), (1, 1), (1, 2))
                .WithRoom(3, (2, 0), (2, 1), (2, 2))
                .WithSolution(CorrectSolution)
                .Build();

            // Act
            LevelValidationResult result = _validator.Validate(level);

            // Assert
            AssertSingleError(result, LevelValidationError.VictimNotAloneWithKiller(2, 1));
        }

        // Room 1 is only the corner cell (0, 0), nobody stands there.
        // All three characters are in room 2, so the killer is not clear.
        [Test]
        public void Validate_ThreeCharactersInVictimRoom_ReturnsVictimError()
        {
            // Arrange
            LevelData level = new LevelBuilder(3, 3)
                .WithRoom(1, (0, 0))
                .WithBackgroundRoom(2)
                .WithSolution(CorrectSolution)
                .Build();

            // Act
            LevelValidationResult result = _validator.Validate(level);

            // Assert
            AssertSingleError(result, LevelValidationError.VictimNotAloneWithKiller(2, 3));
        }

        // The victim stands on a table, but is still in room 2 with character 2.
        // Only the table is a problem.
        [Test]
        public void Validate_VictimOnTableWithKiller_ReturnsOnlyBlockedError()
        {
            // Arrange
            LevelData level = CreateSolvedLevel()
                .WithBlockedCell(2, (1, 0))
                .WithSolution(CorrectSolution)
                .Build();

            // Act
            LevelValidationResult result = _validator.Validate(level);

            // Assert
            AssertSingleError(result, LevelValidationError.SolutionOnBlockedCell(1, new GridPosition(1, 0)));
        }

        // The victim is outside the grid: it has no room, so this rule has nothing to check.
        [Test]
        public void Validate_VictimOutsideGrid_ReturnsOnlyOutsideError()
        {
            // Arrange
            LevelData level = CreateSolvedLevel()
                .WithSolution((1, 5, 0), (2, 2, 1), (3, 0, 2))
                .Build();

            // Act
            LevelValidationResult result = _validator.Validate(level);

            // Assert
            AssertSingleError(result, LevelValidationError.SolutionOutsideGrid(1, new GridPosition(5, 0)));
        }

        [Test]
        public void Validate_VictimWithoutCell_ReturnsOnlyMissingError()
        {
            // Arrange
            LevelData level = CreateSolvedLevel()
                .WithSolution((2, 2, 1), (3, 0, 2))
                .Build();

            // Act
            LevelValidationResult result = _validator.Validate(level);

            // Assert
            AssertSingleError(result, LevelValidationError.CharacterNotInSolution(1));
        }

        // Character 2 is outside the grid, so on the grid the victim is alone in room 2.
        // Decision: the rule reports it too - it says what it sees on the grid,
        // and the designer sees that this error comes from the other one.
        [Test]
        public void Validate_KillerOutsideGrid_ReturnsOutsideAndVictimErrors()
        {
            // Arrange
            LevelData level = CreateSolvedLevel()
                .WithSolution((1, 1, 0), (2, 5, 1), (3, 0, 2))
                .Build();

            // Act
            LevelValidationResult result = _validator.Validate(level);

            // Assert
            Assert.AreEqual(2, result.Errors.Count, "Expected 2 errors, got:\n" + string.Join("\n", result.Errors));
            AssertHasError(result, LevelValidationError.SolutionOutsideGrid(2, new GridPosition(5, 1)));
            AssertHasError(result, LevelValidationError.VictimNotAloneWithKiller(2, 1));
        }

        // ---------- Clues: the victim is never the other character (rule 30) ----------
        // CreateSolvedLevel uses the default cast: character 1 is the victim, 2 and 3 are suspects.

        [Test]
        public void Validate_ClueAboutSuspect_ReturnsValidResult()
        {
            // Arrange
            // A NotSameRoomAsClue, so it is true for CorrectSolution (rule 19):
            // character 2 is in room 2, character 3 in room 1.
            LevelData level = CreateSolvedLevel()
                .WithSolution(CorrectSolution)
                .WithClue(new NotSameRoomAsClue(2, "clue.not_with_3", 3))
                .Build();

            // Act
            LevelValidationResult result = _validator.Validate(level);

            // Assert
            AssertValid(result);
        }

        [Test]
        public void Validate_ClueAboutVictim_ReturnsError()
        {
            // Arrange
            LevelData level = CreateSolvedLevel()
                .WithSolution(CorrectSolution)
                .WithClue(new SameRoomAsClue(2, "clue.with_victim", 1))
                .Build();

            // Act
            LevelValidationResult result = _validator.Validate(level);

            // Assert
            AssertSingleError(result, LevelValidationError.ClueAboutVictim(0));
        }

        [Test]
        public void Validate_ClueAboutVictimNotFirstInList_ReturnsItsIndex()
        {
            // Arrange
            // The bad clue is the third one: catches "the index is always 0" bugs.
            LevelData level = CreateSolvedLevel()
                .WithSolution(CorrectSolution)
                .WithClue(new InRoomClue(2, "clue.room", 2))
                .WithClue(new NotSameRoomAsClue(3, "clue.not_with_2", 2))
                .WithClue(new SameRoomAsClue(3, "clue.with_victim", 1))
                .Build();

            // Act
            LevelValidationResult result = _validator.Validate(level);

            // Assert
            AssertSingleError(result, LevelValidationError.ClueAboutVictim(2));
        }

        [Test]
        public void Validate_VictimNotFirstInCharacters_ReturnsError()
        {
            // Arrange
            // The victim is the second character in the list.
            // Catches a loop that looks only at the first character.
            LevelData level = CreateSolvedLevel()
                .WithCharacters(
                    TestCharacters.Create(2),
                    TestCharacters.CreateVictim(1),
                    TestCharacters.Create(3))
                .WithSolution(CorrectSolution)
                .WithClue(new SameRoomAsClue(2, "clue.with_victim", 1))
                .Build();

            // Act
            LevelValidationResult result = _validator.Validate(level);

            // Assert
            AssertSingleError(result, LevelValidationError.ClueAboutVictim(0));
        }

        [Test]
        public void Validate_TwoCluesAboutVictim_ReturnsErrorForEach()
        {
            // Arrange
            // The rule must not stop after the first bad clue.
            LevelData level = CreateSolvedLevel()
                .WithSolution(CorrectSolution)
                .WithClue(new SameRoomAsClue(2, "clue.with_victim", 1))
                .WithClue(new SameRoomAsClue(3, "clue.with_victim", 1))
                .Build();

            // Act
            LevelValidationResult result = _validator.Validate(level);

            // Assert
            Assert.AreEqual(2, result.Errors.Count, "Expected two errors, got:\n" + string.Join("\n", result.Errors));
            AssertHasError(result, LevelValidationError.ClueAboutVictim(0));
            AssertHasError(result, LevelValidationError.ClueAboutVictim(1));
        }

        [Test]
        public void Validate_CluesWithoutOtherCharacter_ReturnsValidResult()
        {
            // Arrange
            // These clues name no other character, so they can not point at the victim.
            LevelData level = CreateSolvedLevel()
                .WithSolution(CorrectSolution)
                .WithClue(new InRoomClue(2, "clue.room", 2))
                .WithClue(new AloneInRoomClue(3, "clue.alone"))
                .Build();

            // Act
            LevelValidationResult result = _validator.Validate(level);

            // Assert
            AssertValid(result);
        }

        [Test]
        public void Validate_ClueAboutUnknownCharacter_OnlyUnknownCharacterError()
        {
            // Arrange
            // Character 99 is not in the level. That is reported by ClueUnknownCharacter,
            // so the victim rule must stay quiet: one problem, one error.
            LevelData level = CreateSolvedLevel()
                .WithSolution(CorrectSolution)
                .WithClue(new SameRoomAsClue(2, "clue.with_nobody", 99))
                .Build();

            // Act
            LevelValidationResult result = _validator.Validate(level);

            // Assert
            AssertSingleError(result, LevelValidationError.ClueUnknownCharacter(0, 99));
        }

        [Test]
        public void Validate_ClueAboutVictimAndBlockingError_ReturnsBothErrors()
        {
            // Arrange
            // 4 characters on a 3 x 3 grid: WrongCharacterCount is a blocking error.
            // It stops only the solution rules, not the clue rules.
            LevelData level = CreateSolvedLevel()
                .WithCharacters(
                    TestCharacters.CreateVictim(1),
                    TestCharacters.Create(2),
                    TestCharacters.Create(3),
                    TestCharacters.Create(4))
                .WithClue(new SameRoomAsClue(2, "clue.with_victim", 1))
                .Build();

            // Act
            LevelValidationResult result = _validator.Validate(level);

            // Assert
            Assert.AreEqual(2, result.Errors.Count, "Expected two errors, got:\n" + string.Join("\n", result.Errors));
            AssertHasError(result, LevelValidationError.WrongCharacterCount(4, 3));
            AssertHasError(result, LevelValidationError.ClueAboutVictim(0));
        }

        [Test]
        public void Validate_ClueAboutVictimAndSolutionError_ReturnsBothErrors()
        {
            // Arrange
            // ClueAboutVictim is not a blocking error, so a solution error must still be reported.
            // Character 3 has no cell in the solution.
            LevelData level = CreateSolvedLevel()
                .WithSolution((1, 1, 0), (2, 2, 1))
                .WithClue(new SameRoomAsClue(2, "clue.with_victim", 1))
                .Build();

            // Act
            LevelValidationResult result = _validator.Validate(level);

            // Assert
            Assert.AreEqual(2, result.Errors.Count, "Expected two errors, got:\n" + string.Join("\n", result.Errors));
            AssertHasError(result, LevelValidationError.ClueAboutVictim(0));
            AssertHasError(result, LevelValidationError.CharacterNotInSolution(3));
        }

        [Test]
        public void Validate_DirectionClueAboutVictim_ReturnsError()
        {
            // Arrange
            // "South of the victim": DirectionFromCharacterClue has IOtherCharacterClue,
            // so rule 30 works for it without any change in the validator.
            LevelData level = CreateSolvedLevel()
                .WithSolution(CorrectSolution)
                .WithClue(new DirectionFromCharacterClue(2, "clue.south_of_victim", 1, Direction.South))
                .Build();

            // Act
            LevelValidationResult result = _validator.Validate(level);

            // Assert
            AssertSingleError(result, LevelValidationError.ClueAboutVictim(0));
        }

        [Test]
        public void Validate_NotSameRoomClueAboutVictim_ReturnsError()
        {
            // Arrange
            // "Not in one room with the victim": NotSameRoomAsClue has IOtherCharacterClue,
            // so rule 30 works for it without any change in the validator.
            LevelData level = CreateSolvedLevel()
                .WithSolution(CorrectSolution)
                .WithClue(new NotSameRoomAsClue(2, "clue.not_with_victim", 1))
                .Build();

            // Act
            LevelValidationResult result = _validator.Validate(level);

            // Assert
            AssertSingleError(result, LevelValidationError.ClueAboutVictim(0));
        }

        [Test]
        public void Validate_NotSameRoomClueAboutUnknownCharacter_ReturnsError()
        {
            // Arrange
            LevelData level = CreateSolvedLevel()
                .WithSolution(CorrectSolution)
                .WithClue(new NotSameRoomAsClue(2, "clue.not_with_nobody", 99))
                .Build();

            // Act
            LevelValidationResult result = _validator.Validate(level);

            // Assert
            AssertSingleError(result, LevelValidationError.ClueUnknownCharacter(0, 99));
        }

        [Test]
        public void Validate_DirectionClueAboutUnknownCharacter_ReturnsError()
        {
            // Arrange
            // The same interface gives the "unknown character" rule for free.
            LevelData level = CreateSolvedLevel()
                .WithSolution(CorrectSolution)
                .WithClue(new DirectionFromCharacterClue(2, "clue.south_of_nobody", 99, Direction.South))
                .Build();

            // Act
            LevelValidationResult result = _validator.Validate(level);

            // Assert
            AssertSingleError(result, LevelValidationError.ClueUnknownCharacter(0, 99));
        }

        // ---------- Clues: every named character is in the level ----------

        [Test]
        public void Validate_CluesAboutKnownCharacters_ReturnsValidResult()
        {
            // Arrange
            LevelData level = CreateSolvedLevel()
                .WithSolution(CorrectSolution)
                .WithClue(new InRoomClue(2, "clue.room", 2))
                .WithClue(new NotSameRoomAsClue(3, "clue.not_with_2", 2))
                .Build();

            // Act
            LevelValidationResult result = _validator.Validate(level);

            // Assert
            AssertValid(result);
        }

        [Test]
        public void Validate_UnknownOwner_ReturnsError()
        {
            // Arrange
            // A clue about character 99, but the level has only 1, 2 and 3.
            // Every clue has an owner, so this works for any clue type, not only IOtherCharacterClue.
            LevelData level = CreateSolvedLevel()
                .WithSolution(CorrectSolution)
                .WithClue(new InRoomClue(99, "clue.room", 2))
                .Build();

            // Act
            LevelValidationResult result = _validator.Validate(level);

            // Assert
            AssertSingleError(result, LevelValidationError.ClueUnknownCharacter(0, 99));
        }

        [Test]
        public void Validate_UnknownOwnerOfOtherCharacterClue_ReturnsError()
        {
            // Arrange
            // The other character (2) is fine, only the owner is unknown.
            LevelData level = CreateSolvedLevel()
                .WithSolution(CorrectSolution)
                .WithClue(new SameRoomAsClue(99, "clue.with_2", 2))
                .Build();

            // Act
            LevelValidationResult result = _validator.Validate(level);

            // Assert
            AssertSingleError(result, LevelValidationError.ClueUnknownCharacter(0, 99));
        }

        [Test]
        public void Validate_OwnerAndOtherCharacterUnknown_ReturnsTwoErrors()
        {
            // Arrange
            // One error per missing id: both have the same ClueIndex.
            LevelData level = CreateSolvedLevel()
                .WithSolution(CorrectSolution)
                .WithClue(new SameRoomAsClue(98, "clue.with_nobody", 99))
                .Build();

            // Act
            LevelValidationResult result = _validator.Validate(level);

            // Assert
            Assert.AreEqual(2, result.Errors.Count, "Expected two errors, got:\n" + string.Join("\n", result.Errors));
            AssertHasError(result, LevelValidationError.ClueUnknownCharacter(0, 98));
            AssertHasError(result, LevelValidationError.ClueUnknownCharacter(0, 99));
        }

        [Test]
        public void Validate_UnknownCharacterNotFirstClue_ReturnsItsIndex()
        {
            // Arrange
            // The bad clue is the third one: catches "the index is always 0" bugs.
            LevelData level = CreateSolvedLevel()
                .WithSolution(CorrectSolution)
                .WithClue(new InRoomClue(2, "clue.room", 2))
                .WithClue(new NotSameRoomAsClue(3, "clue.not_with_2", 2))
                .WithClue(new InRoomClue(99, "clue.room", 1))
                .Build();

            // Act
            LevelValidationResult result = _validator.Validate(level);

            // Assert
            AssertSingleError(result, LevelValidationError.ClueUnknownCharacter(2, 99));
        }

        [Test]
        public void Validate_UnknownCharacterAndBlockingError_ReturnsBothErrors()
        {
            // Arrange
            // 4 characters on a 3 x 3 grid: WrongCharacterCount is a blocking error.
            // It stops only the solution rules, not the clue rules.
            LevelData level = CreateSolvedLevel()
                .WithCharacters(
                    TestCharacters.CreateVictim(1),
                    TestCharacters.Create(2),
                    TestCharacters.Create(3),
                    TestCharacters.Create(4))
                .WithClue(new InRoomClue(99, "clue.room", 2))
                .Build();

            // Act
            LevelValidationResult result = _validator.Validate(level);

            // Assert
            Assert.AreEqual(2, result.Errors.Count, "Expected two errors, got:\n" + string.Join("\n", result.Errors));
            AssertHasError(result, LevelValidationError.WrongCharacterCount(4, 3));
            AssertHasError(result, LevelValidationError.ClueUnknownCharacter(0, 99));
        }

        // ---------- Clues: a named room is on the map ----------
        // CreateSolvedLevel has rooms 1 and 2.

        [Test]
        public void Validate_CluesAboutKnownRooms_ReturnsValidResult()
        {
            // Arrange
            LevelData level = CreateSolvedLevel()
                .WithSolution(CorrectSolution)
                .WithClue(new InRoomClue(2, "clue.room", 2))
                .WithClue(new NotInRoomClue(3, "clue.not_room", 2))
                .Build();

            // Act
            LevelValidationResult result = _validator.Validate(level);

            // Assert
            AssertValid(result);
        }

        [Test]
        public void Validate_InRoomClueUnknownRoom_ReturnsError()
        {
            // Arrange
            LevelData level = CreateSolvedLevel()
                .WithSolution(CorrectSolution)
                .WithClue(new InRoomClue(2, "clue.attic", 9))
                .Build();

            // Act
            LevelValidationResult result = _validator.Validate(level);

            // Assert
            AssertSingleError(result, LevelValidationError.ClueUnknownRoom(0, 9));
        }

        [Test]
        public void Validate_NotInRoomClueUnknownRoom_ReturnsError()
        {
            // Arrange
            // The second class with IRoomClue: the rule must work for it too.
            LevelData level = CreateSolvedLevel()
                .WithSolution(CorrectSolution)
                .WithClue(new NotInRoomClue(2, "clue.not_attic", 9))
                .Build();

            // Act
            LevelValidationResult result = _validator.Validate(level);

            // Assert
            AssertSingleError(result, LevelValidationError.ClueUnknownRoom(0, 9));
        }

        [Test]
        public void Validate_RoomCornerClueUnknownRoom_ReturnsError()
        {
            // Arrange
            LevelData level = CreateSolvedLevel()
                .WithSolution(CorrectSolution)
                .WithClue(new RoomCornerClue(2, "clue.attic_corner", 9))
                .Build();

            // Act
            LevelValidationResult result = _validator.Validate(level);

            // Assert
            AssertSingleError(result, LevelValidationError.ClueUnknownRoom(0, 9));
        }

        [Test]
        public void Validate_NotRoomCornerClueUnknownRoom_ReturnsError()
        {
            // Arrange
            LevelData level = CreateSolvedLevel()
                .WithSolution(CorrectSolution)
                .WithClue(new NotRoomCornerClue(2, "clue.not_attic_corner", 9))
                .Build();

            // Act
            LevelValidationResult result = _validator.Validate(level);

            // Assert
            AssertSingleError(result, LevelValidationError.ClueUnknownRoom(0, 9));
        }

        [Test]
        public void Validate_RoomClueWithoutRoom_ReturnsValidResult()
        {
            // Arrange
            // "In a corner of his room": RoomId is null, there is no room to check.
            // Both are true for CorrectSolution (rule 19): 3 at (0, 2) is in a corner of room 1,
            // 2 at (2, 1) has walls only in the East, so it is not in a corner.
            LevelData level = CreateSolvedLevel()
                .WithSolution(CorrectSolution)
                .WithClue(new RoomCornerClue(3, "clue.any_corner"))
                .WithClue(new NotRoomCornerClue(2, "clue.not_any_corner"))
                .Build();

            // Act
            LevelValidationResult result = _validator.Validate(level);

            // Assert
            AssertValid(result);
        }

        [Test]
        public void Validate_UnknownRoomNotFirstClue_ReturnsItsIndex()
        {
            // Arrange
            // The bad clue is the third one: catches "the index is always 0" bugs.
            LevelData level = CreateSolvedLevel()
                .WithSolution(CorrectSolution)
                .WithClue(new InRoomClue(2, "clue.room", 2))
                .WithClue(new AloneInRoomClue(3, "clue.alone"))
                .WithClue(new InRoomClue(3, "clue.attic", 9))
                .Build();

            // Act
            LevelValidationResult result = _validator.Validate(level);

            // Assert
            AssertSingleError(result, LevelValidationError.ClueUnknownRoom(2, 9));
        }

        [Test]
        public void Validate_TwoCluesWithUnknownRooms_ReturnsErrorForEach()
        {
            // Arrange
            LevelData level = CreateSolvedLevel()
                .WithSolution(CorrectSolution)
                .WithClue(new InRoomClue(2, "clue.attic", 9))
                .WithClue(new NotInRoomClue(3, "clue.not_cellar", 8))
                .Build();

            // Act
            LevelValidationResult result = _validator.Validate(level);

            // Assert
            Assert.AreEqual(2, result.Errors.Count, "Expected two errors, got:\n" + string.Join("\n", result.Errors));
            AssertHasError(result, LevelValidationError.ClueUnknownRoom(0, 9));
            AssertHasError(result, LevelValidationError.ClueUnknownRoom(1, 8));
        }

        [Test]
        public void Validate_RoomWithNameButNoCells_ReturnsClueUnknownRoom()
        {
            // Arrange
            // Room 9 has a name (RoomInfo), but no cells on the grid.
            // The player can not stand in it, so for the clue it does not exist.
            LevelData level = CreateSolvedLevel()
                .WithRoomInfos(
                    new RoomInfo(1, "room.1"),
                    new RoomInfo(2, "room.2"),
                    new RoomInfo(9, "room.attic"))
                .WithSolution(CorrectSolution)
                .WithClue(new InRoomClue(2, "clue.attic", 9))
                .Build();

            // Act
            LevelValidationResult result = _validator.Validate(level);

            // Assert
            Assert.AreEqual(2, result.Errors.Count, "Expected two errors, got:\n" + string.Join("\n", result.Errors));
            AssertHasError(result, LevelValidationError.RoomInfoWithoutRoom(9));
            AssertHasError(result, LevelValidationError.ClueUnknownRoom(0, 9));
        }

        [Test]
        public void Validate_UnknownRoomAndBlockingError_ReturnsBothErrors()
        {
            // Arrange
            // 4 characters on a 3 x 3 grid: WrongCharacterCount is a blocking error.
            // It stops only the solution rules, not the clue rules.
            LevelData level = CreateSolvedLevel()
                .WithCharacters(
                    TestCharacters.CreateVictim(1),
                    TestCharacters.Create(2),
                    TestCharacters.Create(3),
                    TestCharacters.Create(4))
                .WithClue(new InRoomClue(2, "clue.attic", 9))
                .Build();

            // Act
            LevelValidationResult result = _validator.Validate(level);

            // Assert
            Assert.AreEqual(2, result.Errors.Count, "Expected two errors, got:\n" + string.Join("\n", result.Errors));
            AssertHasError(result, LevelValidationError.WrongCharacterCount(4, 3));
            AssertHasError(result, LevelValidationError.ClueUnknownRoom(0, 9));
        }

        // ---------- Clues: a named object type is on the map ----------
        // CreateLevelWithSofa adds one sofa to CreateSolvedLevel. There is no table.

        [Test]
        public void Validate_CluesAboutTypeOnMap_ReturnsValidResult()
        {
            // Arrange
            // Both clues are true for this solution (rule 19): 2 is on the sofa,
            // 3 is in room 1, behind the wall from the sofa.
            LevelData level = CreateLevelWithSofa()
                .WithSolution(SolutionWithCharacter2OnSofa)
                .WithClue(new OnObjectClue(2, "clue.on_sofa", TestObjectTypes.Sofa.Id))
                .WithClue(new NotNextToObjectClue(3, "clue.not_near_sofa", TestObjectTypes.Sofa.Id))
                .Build();

            // Act
            LevelValidationResult result = _validator.Validate(level);

            // Assert
            AssertValid(result);
        }

        [Test]
        public void Validate_OnObjectClueUnknownType_ReturnsError()
        {
            // Arrange
            LevelData level = CreateLevelWithSofa()
                .WithSolution(CorrectSolution)
                .WithClue(new OnObjectClue(2, "clue.on_rug", TestObjectTypes.Rug.Id))
                .Build();

            // Act
            LevelValidationResult result = _validator.Validate(level);

            // Assert
            AssertSingleError(result, LevelValidationError.ClueUnknownObjectType(0));
        }

        [Test]
        public void Validate_NextToObjectClueUnknownType_ReturnsError()
        {
            // Arrange
            // The second class with IObjectTypeClue: the rule must work for it too.
            LevelData level = CreateLevelWithSofa()
                .WithSolution(CorrectSolution)
                .WithClue(new NextToObjectClue(2, "clue.near_table", TestObjectTypes.Table.Id))
                .Build();

            // Act
            LevelValidationResult result = _validator.Validate(level);

            // Assert
            AssertSingleError(result, LevelValidationError.ClueUnknownObjectType(0));
        }

        [Test]
        public void Validate_ObjectTypeClueOnMapWithoutObjects_ReturnsError()
        {
            // Arrange
            // CreateSolvedLevel has no objects at all.
            LevelData level = CreateSolvedLevel()
                .WithSolution(CorrectSolution)
                .WithClue(new OnObjectClue(2, "clue.on_sofa", TestObjectTypes.Sofa.Id))
                .Build();

            // Act
            LevelValidationResult result = _validator.Validate(level);

            // Assert
            AssertSingleError(result, LevelValidationError.ClueUnknownObjectType(0));
        }

        [Test]
        public void Validate_SameTypeIdButOtherTypeObject_ReturnsValidResult()
        {
            // Arrange
            // The map has a new MapObjectType with the same Id, not TestObjectTypes.Sofa.
            // Like a level loaded from a file. Guards "compare the Ids, not the type objects".
            LevelData level = CreateSolvedLevel()
                .WithObject(1, new MapObjectType(TestObjectTypes.Sofa.Id, true), (1, 2))
                .WithSolution(SolutionWithCharacter2OnSofa)
                .WithClue(new OnObjectClue(2, "clue.on_sofa", TestObjectTypes.Sofa.Id))
                .Build();

            // Act
            LevelValidationResult result = _validator.Validate(level);

            // Assert
            AssertValid(result);
        }

        [Test]
        public void Validate_UnknownObjectTypeNotFirstClue_ReturnsItsIndex()
        {
            // Arrange
            // The bad clue is the third one: catches "the index is always 0" bugs.
            LevelData level = CreateLevelWithSofa()
                .WithSolution(SolutionWithCharacter2OnSofa)
                .WithClue(new OnObjectClue(2, "clue.on_sofa", TestObjectTypes.Sofa.Id))
                .WithClue(new InRoomClue(3, "clue.room", 1))
                .WithClue(new NextToObjectClue(3, "clue.near_rug", TestObjectTypes.Rug.Id))
                .Build();

            // Act
            LevelValidationResult result = _validator.Validate(level);

            // Assert
            AssertSingleError(result, LevelValidationError.ClueUnknownObjectType(2));
        }

        [Test]
        public void Validate_TwoCluesWithUnknownTypes_ReturnsErrorForEach()
        {
            // Arrange
            LevelData level = CreateLevelWithSofa()
                .WithSolution(CorrectSolution)
                .WithClue(new OnObjectClue(2, "clue.on_rug", TestObjectTypes.Rug.Id))
                .WithClue(new NextToObjectClue(3, "clue.near_table", TestObjectTypes.Table.Id))
                .Build();

            // Act
            LevelValidationResult result = _validator.Validate(level);

            // Assert
            Assert.AreEqual(2, result.Errors.Count, "Expected two errors, got:\n" + string.Join("\n", result.Errors));
            AssertHasError(result, LevelValidationError.ClueUnknownObjectType(0));
            AssertHasError(result, LevelValidationError.ClueUnknownObjectType(1));
        }

        [Test]
        public void Validate_UnknownObjectTypeAndBlockingError_ReturnsBothErrors()
        {
            // Arrange
            // 4 characters on a 3 x 3 grid: WrongCharacterCount is a blocking error.
            // It stops only the solution rules, not the clue rules.
            LevelData level = CreateLevelWithSofa()
                .WithCharacters(
                    TestCharacters.CreateVictim(1),
                    TestCharacters.Create(2),
                    TestCharacters.Create(3),
                    TestCharacters.Create(4))
                .WithClue(new OnObjectClue(2, "clue.on_rug", TestObjectTypes.Rug.Id))
                .Build();

            // Act
            LevelValidationResult result = _validator.Validate(level);

            // Assert
            Assert.AreEqual(2, result.Errors.Count, "Expected two errors, got:\n" + string.Join("\n", result.Errors));
            AssertHasError(result, LevelValidationError.WrongCharacterCount(4, 3));
            AssertHasError(result, LevelValidationError.ClueUnknownObjectType(0));
        }

        // ---------- Clues: "on an object" only for types you can stand on ----------
        // CreateLevelWithSofaAndTable: a sofa (you can sit on it) and a table (Blocked).

        [Test]
        public void Validate_OnObjectClueAboutSofa_ReturnsValidResult()
        {
            // Arrange
            LevelData level = CreateLevelWithSofaAndTable()
                .WithSolution(SolutionWithCharacter2OnSofa)
                .WithClue(new OnObjectClue(2, "clue.on_sofa", TestObjectTypes.Sofa.Id))
                .Build();

            // Act
            LevelValidationResult result = _validator.Validate(level);

            // Assert
            AssertValid(result);
        }

        [Test]
        public void Validate_OnObjectClueAboutTable_ReturnsError()
        {
            // Arrange
            // "Sat on the table" can never be true.
            LevelData level = CreateLevelWithSofaAndTable()
                .WithSolution(CorrectSolution)
                .WithClue(new OnObjectClue(2, "clue.on_table", TestObjectTypes.Table.Id))
                .Build();

            // Act
            LevelValidationResult result = _validator.Validate(level);

            // Assert
            AssertSingleError(result, LevelValidationError.ClueOnBlockedObject(0));
        }

        [Test]
        public void Validate_NextToObjectClueAboutTable_ReturnsValidResult()
        {
            // Arrange
            // "Stood next to the table" is a normal clue: the rule is only for OnObjectClue.
            LevelData level = CreateLevelWithSofaAndTable()
                .WithSolution(CorrectSolution)
                .WithClue(new NextToObjectClue(2, "clue.near_table", TestObjectTypes.Table.Id))
                .Build();

            // Act
            LevelValidationResult result = _validator.Validate(level);

            // Assert
            AssertValid(result);
        }

        [Test]
        public void Validate_NotOnObjectClueAboutTable_ReturnsError()
        {
            // Arrange
            // "Did not sit on the table" is always true, so it is useless (decision 2026-12-12).
            LevelData level = CreateLevelWithSofaAndTable()
                .WithSolution(CorrectSolution)
                .WithClue(new NotOnObjectClue(2, "clue.not_on_table", TestObjectTypes.Table.Id))
                .Build();

            // Act
            LevelValidationResult result = _validator.Validate(level);

            // Assert
            AssertSingleError(result, LevelValidationError.ClueOnBlockedObject(0));
        }

        [Test]
        public void Validate_NotNextToObjectClueAboutTable_ReturnsValidResult()
        {
            // Arrange
            // "Did not stand next to the table" is a normal clue, like "next to the table".
            // About character 3: it is in room 1, far from the table, so the clue is true
            // (rule 19). Character 2 stands right below the table.
            LevelData level = CreateLevelWithSofaAndTable()
                .WithSolution(CorrectSolution)
                .WithClue(new NotNextToObjectClue(3, "clue.not_near_table", TestObjectTypes.Table.Id))
                .Build();

            // Act
            LevelValidationResult result = _validator.Validate(level);

            // Assert
            AssertValid(result);
        }

        [Test]
        public void Validate_NotOnObjectClueAboutSofa_ReturnsValidResult()
        {
            // Arrange
            // A sofa can be stood on: the rule must not report every NotOnObjectClue.
            LevelData level = CreateLevelWithSofaAndTable()
                .WithSolution(CorrectSolution)
                .WithClue(new NotOnObjectClue(2, "clue.not_on_sofa", TestObjectTypes.Sofa.Id))
                .Build();

            // Act
            LevelValidationResult result = _validator.Validate(level);

            // Assert
            AssertValid(result);
        }

        [TestCase("not_on")]
        [TestCase("not_near")]
        public void Validate_NegativeObjectClueAboutUnknownType_ReturnsOnlyUnknownTypeError(string kind)
        {
            // Arrange
            // No rug on the map. Both new classes are IObjectTypeClue, so the rule
            // ClueUnknownObjectType works for them without any change in the validator.
            Clue clue = kind == "not_on"
                ? new NotOnObjectClue(2, "clue.not_on_rug", TestObjectTypes.Rug.Id)
                : new NotNextToObjectClue(2, "clue.not_near_rug", TestObjectTypes.Rug.Id);
            LevelData level = CreateLevelWithSofaAndTable()
                .WithSolution(CorrectSolution)
                .WithClue(clue)
                .Build();

            // Act
            LevelValidationResult result = _validator.Validate(level);

            // Assert
            AssertSingleError(result, LevelValidationError.ClueUnknownObjectType(0));
        }

        [Test]
        public void Validate_OnObjectClueAboutUnknownType_ReturnsOnlyUnknownTypeError()
        {
            // Arrange
            // No rug on the map. ClueUnknownObjectType reports it, so this rule stays quiet:
            // one problem, one error.
            LevelData level = CreateLevelWithSofaAndTable()
                .WithSolution(CorrectSolution)
                .WithClue(new OnObjectClue(2, "clue.on_rug", TestObjectTypes.Rug.Id))
                .Build();

            // Act
            LevelValidationResult result = _validator.Validate(level);

            // Assert
            AssertSingleError(result, LevelValidationError.ClueUnknownObjectType(0));
        }

        [Test]
        public void Validate_OnTableClueNotFirst_ReturnsItsIndex()
        {
            // Arrange
            // The bad clue is the third one: catches "the index is always 0" bugs.
            // The first two clues are true for the solution (2 sits on the sofa,
            // the table is its East neighbour), so they give no ClueFalseForSolution.
            LevelData level = CreateLevelWithSofaAndTable()
                .WithSolution(SolutionWithCharacter2OnSofa)
                .WithClue(new OnObjectClue(2, "clue.on_sofa", TestObjectTypes.Sofa.Id))
                .WithClue(new NextToObjectClue(2, "clue.near_table", TestObjectTypes.Table.Id))
                .WithClue(new OnObjectClue(3, "clue.on_table", TestObjectTypes.Table.Id))
                .Build();

            // Act
            LevelValidationResult result = _validator.Validate(level);

            // Assert
            AssertSingleError(result, LevelValidationError.ClueOnBlockedObject(2));
        }

        [Test]
        public void Validate_TwoOnTableClues_ReturnsErrorForEach()
        {
            // Arrange
            LevelData level = CreateLevelWithSofaAndTable()
                .WithSolution(CorrectSolution)
                .WithClue(new OnObjectClue(2, "clue.on_table", TestObjectTypes.Table.Id))
                .WithClue(new OnObjectClue(3, "clue.on_table", TestObjectTypes.Table.Id))
                .Build();

            // Act
            LevelValidationResult result = _validator.Validate(level);

            // Assert
            Assert.AreEqual(2, result.Errors.Count, "Expected two errors, got:\n" + string.Join("\n", result.Errors));
            AssertHasError(result, LevelValidationError.ClueOnBlockedObject(0));
            AssertHasError(result, LevelValidationError.ClueOnBlockedObject(1));
        }

        [Test]
        public void Validate_OnTableClueAndBlockingError_ReturnsBothErrors()
        {
            // Arrange
            // 4 characters on a 3 x 3 grid: WrongCharacterCount is a blocking error.
            // It stops only the solution rules, not the clue rules.
            LevelData level = CreateLevelWithSofaAndTable()
                .WithCharacters(
                    TestCharacters.CreateVictim(1),
                    TestCharacters.Create(2),
                    TestCharacters.Create(3),
                    TestCharacters.Create(4))
                .WithClue(new OnObjectClue(2, "clue.on_table", TestObjectTypes.Table.Id))
                .Build();

            // Act
            LevelValidationResult result = _validator.Validate(level);

            // Assert
            Assert.AreEqual(2, result.Errors.Count, "Expected two errors, got:\n" + string.Join("\n", result.Errors));
            AssertHasError(result, LevelValidationError.WrongCharacterCount(4, 3));
            AssertHasError(result, LevelValidationError.ClueOnBlockedObject(0));
        }

        // ---------- Rule 19: every clue is true for the solution ----------
        // CorrectSolution: victim 1 at (1, 0) and 2 at (2, 1) in room 2, 3 at (0, 2) in room 1.

        [Test]
        public void Validate_CluesTrueForSolution_ReturnsValidResult()
        {
            // Arrange
            // Three different kinds of clues, all true: the rule asks each clue itself.
            LevelData level = CreateSolvedLevel()
                .WithSolution(CorrectSolution)
                .WithClue(new InRoomClue(2, "clue.room_2", 2))
                .WithClue(new NotSameRoomAsClue(3, "clue.not_with_2", 2))
                .WithClue(new MapCornerClue(3, "clue.map_corner"))
                .Build();

            // Act
            LevelValidationResult result = _validator.Validate(level);

            // Assert
            AssertValid(result);
        }

        [Test]
        public void Validate_FalseClueNotFirst_ReturnsItsIndex()
        {
            // Arrange
            // Character 3 is in room 1, not in room 2. The false clue is the third one:
            // catches "the index is always 0" bugs.
            LevelData level = CreateSolvedLevel()
                .WithSolution(CorrectSolution)
                .WithClue(new InRoomClue(2, "clue.room_2", 2))
                .WithClue(new MapCornerClue(3, "clue.map_corner"))
                .WithClue(new InRoomClue(3, "clue.room_2", 2))
                .Build();

            // Act
            LevelValidationResult result = _validator.Validate(level);

            // Assert
            AssertSingleError(result, LevelValidationError.ClueFalseForSolution(2));
        }

        [Test]
        public void Validate_TwoFalseClues_ReturnsErrorForEach()
        {
            // Arrange
            // We do not stop at the first false clue: the designer sees all of them.
            LevelData level = CreateSolvedLevel()
                .WithSolution(CorrectSolution)
                .WithClue(new InRoomClue(3, "clue.room_2", 2))
                .WithClue(new SameRoomAsClue(2, "clue.with_3", 3))
                .Build();

            // Act
            LevelValidationResult result = _validator.Validate(level);

            // Assert
            Assert.AreEqual(2, result.Errors.Count, "Expected two errors, got:\n" + string.Join("\n", result.Errors));
            AssertHasError(result, LevelValidationError.ClueFalseForSolution(0));
            AssertHasError(result, LevelValidationError.ClueFalseForSolution(1));
        }

        [Test]
        public void Validate_ClueWithUnknownRoom_ReturnsOnlyUnknownRoomError()
        {
            // Arrange
            // "In room 9" is always false, but the real reason is "no room 9".
            // One problem, one error: rule 19 skips a clue that already has an error.
            LevelData level = CreateSolvedLevel()
                .WithSolution(CorrectSolution)
                .WithClue(new InRoomClue(2, "clue.attic", 9))
                .Build();

            // Act
            LevelValidationResult result = _validator.Validate(level);

            // Assert
            AssertSingleError(result, LevelValidationError.ClueUnknownRoom(0, 9));
        }

        [Test]
        public void Validate_ClueWithUnknownObjectType_ReturnsOnlyUnknownTypeError()
        {
            // Arrange
            // No rug on the map: "on the rug" is always false. Only the real reason is reported.
            LevelData level = CreateLevelWithSofa()
                .WithSolution(CorrectSolution)
                .WithClue(new OnObjectClue(2, "clue.on_rug", TestObjectTypes.Rug.Id))
                .Build();

            // Act
            LevelValidationResult result = _validator.Validate(level);

            // Assert
            AssertSingleError(result, LevelValidationError.ClueUnknownObjectType(0));
        }

        [Test]
        public void Validate_OnTableClue_ReturnsOnlyBlockedObjectError()
        {
            // Arrange
            // "On the table" is always false: ClueOnBlockedObject already says why.
            LevelData level = CreateLevelWithSofaAndTable()
                .WithSolution(CorrectSolution)
                .WithClue(new OnObjectClue(2, "clue.on_table", TestObjectTypes.Table.Id))
                .Build();

            // Act
            LevelValidationResult result = _validator.Validate(level);

            // Assert
            AssertSingleError(result, LevelValidationError.ClueOnBlockedObject(0));
        }

        [Test]
        public void Validate_FalseClueAboutVictim_ReturnsOnlyClueAboutVictimError()
        {
            // Arrange
            // "3 in one room with the victim" is false too (3 is in room 1),
            // but rule 30 already reports this clue.
            LevelData level = CreateSolvedLevel()
                .WithSolution(CorrectSolution)
                .WithClue(new SameRoomAsClue(3, "clue.with_victim", 1))
                .Build();

            // Act
            LevelValidationResult result = _validator.Validate(level);

            // Assert
            AssertSingleError(result, LevelValidationError.ClueAboutVictim(0));
        }

        [Test]
        public void Validate_ClueOwnerNotInSolution_ReturnsOnlyCharacterNotInSolution()
        {
            // Arrange
            // Character 3 has no cell, so its clue answers Unknown, not Violated.
            // Unknown is not an error: CharacterNotInSolution already tells the reason.
            LevelData level = CreateSolvedLevel()
                .WithSolution((1, 1, 0), (2, 2, 1))
                .WithClue(new InRoomClue(3, "clue.room_2", 2))
                .Build();

            // Act
            LevelValidationResult result = _validator.Validate(level);

            // Assert
            AssertSingleError(result, LevelValidationError.CharacterNotInSolution(3));
        }

        [Test]
        public void Validate_FalseClueAndBlockingError_ReturnsOnlyBlockingError()
        {
            // Arrange
            // 4 characters on a 3 x 3 grid: WrongCharacterCount is a blocking error.
            // Rule 19 is a solution rule, so it does not run, and the false clue is not reported.
            LevelData level = CreateSolvedLevel()
                .WithCharacters(
                    TestCharacters.CreateVictim(1),
                    TestCharacters.Create(2),
                    TestCharacters.Create(3),
                    TestCharacters.Create(4))
                .WithSolution(CorrectSolution)
                .WithClue(new InRoomClue(3, "clue.room_2", 2))
                .Build();

            // Act
            LevelValidationResult result = _validator.Validate(level);

            // Assert
            AssertSingleError(result, LevelValidationError.WrongCharacterCount(4, 3));
        }

        // ---------- Rule 17 (first part): the victim owns no clue ----------
        // The default cast of LevelBuilder: character 1 is the victim.

        [Test]
        public void Validate_CluesOfSuspects_ReturnsValidResult()
        {
            // Arrange
            LevelData level = CreateSolvedLevel()
                .WithSolution(CorrectSolution)
                .WithClue(new InRoomClue(2, "clue.room_2", 2))
                .WithClue(new InRoomClue(3, "clue.room_1", 1))
                .Build();

            // Act
            LevelValidationResult result = _validator.Validate(level);

            // Assert
            AssertValid(result);
        }

        [Test]
        public void Validate_VictimClueNotFirst_ReturnsItsIndex()
        {
            // Arrange
            // The victim's clue is the second one: catches "the index is always 0" bugs.
            // The clue is true (the victim is in room 2), so only the owner is wrong.
            LevelData level = CreateSolvedLevel()
                .WithSolution(CorrectSolution)
                .WithClue(new InRoomClue(2, "clue.room_2", 2))
                .WithClue(new InRoomClue(1, "clue.victim_room_2", 2))
                .Build();

            // Act
            LevelValidationResult result = _validator.Validate(level);

            // Assert
            AssertSingleError(result, LevelValidationError.VictimHasClue(1));
        }

        [Test]
        public void Validate_TwoVictimClues_ReturnsErrorForEach()
        {
            // Arrange
            LevelData level = CreateSolvedLevel()
                .WithSolution(CorrectSolution)
                .WithClue(new InRoomClue(1, "clue.victim_room_2", 2))
                .WithClue(new MapEdgeClue(1, "clue.victim_edge"))
                .Build();

            // Act
            LevelValidationResult result = _validator.Validate(level);

            // Assert
            Assert.AreEqual(2, result.Errors.Count, "Expected two errors, got:\n" + string.Join("\n", result.Errors));
            AssertHasError(result, LevelValidationError.VictimHasClue(0));
            AssertHasError(result, LevelValidationError.VictimHasClue(1));
        }

        [Test]
        public void Validate_FalseVictimClue_ReturnsOnlyVictimHasClue()
        {
            // Arrange
            // The victim is in room 2, so "in room 1" is false too.
            // Rule 19 skips a clue that already has an error: one problem, one error.
            LevelData level = CreateSolvedLevel()
                .WithSolution(CorrectSolution)
                .WithClue(new InRoomClue(1, "clue.victim_room_1", 1))
                .Build();

            // Act
            LevelValidationResult result = _validator.Validate(level);

            // Assert
            AssertSingleError(result, LevelValidationError.VictimHasClue(0));
        }

        [Test]
        public void Validate_ClueOwnerUnknown_ReturnsOnlyUnknownCharacter()
        {
            // Arrange
            // Character 99 is not in the level, so it is not the victim.
            LevelData level = CreateSolvedLevel()
                .WithSolution(CorrectSolution)
                .WithClue(new InRoomClue(99, "clue.room_2", 2))
                .Build();

            // Act
            LevelValidationResult result = _validator.Validate(level);

            // Assert
            AssertSingleError(result, LevelValidationError.ClueUnknownCharacter(0, 99));
        }

        [Test]
        public void Validate_VictimClueAndBlockingError_ReturnsBothErrors()
        {
            // Arrange
            // 4 characters on a 3 x 3 grid: WrongCharacterCount is a blocking error.
            // It stops only the solution rules, not the clue rules.
            LevelData level = CreateSolvedLevel()
                .WithCharacters(
                    TestCharacters.CreateVictim(1),
                    TestCharacters.Create(2),
                    TestCharacters.Create(3),
                    TestCharacters.Create(4))
                .WithClue(new MapEdgeClue(1, "clue.victim_edge"))
                .Build();

            // Act
            LevelValidationResult result = _validator.Validate(level);

            // Assert
            Assert.AreEqual(2, result.Errors.Count, "Expected two errors, got:\n" + string.Join("\n", result.Errors));
            AssertHasError(result, LevelValidationError.WrongCharacterCount(4, 3));
            AssertHasError(result, LevelValidationError.VictimHasClue(0));
        }

        [Test]
        public void Validate_ClueOfEachOfTwoVictims_ReturnsErrorForEach()
        {
            // Arrange
            // A broken level with two victims (WrongVictimCount, a blocking error).
            // The rule must check every victim, not only the first one.
            LevelData level = CreateSolvedLevel()
                .WithCharacters(
                    TestCharacters.CreateVictim(1),
                    TestCharacters.CreateVictim(2),
                    TestCharacters.Create(3))
                .WithClue(new MapEdgeClue(1, "clue.victim_1_edge"))
                .WithClue(new MapEdgeClue(2, "clue.victim_2_edge"))
                .Build();

            // Act
            LevelValidationResult result = _validator.Validate(level);

            // Assert
            Assert.AreEqual(3, result.Errors.Count, "Expected three errors, got:\n" + string.Join("\n", result.Errors));
            AssertHasError(result, LevelValidationError.WrongVictimCount(2));
            AssertHasError(result, LevelValidationError.VictimHasClue(0));
            AssertHasError(result, LevelValidationError.VictimHasClue(1));
        }

        // ---------- Rules 17 and 29: every suspect owns 1 to 3 clues ----------
        // WithoutDefaultClues: LevelBuilder would add a clue for every suspect.
        // FakeClue is always Satisfied, so rule 19 stays quiet and only the count matters.
        // One clue in each test is a FakeAtCellClue on the solution cell: it makes
        // a starting character, so rule 18 stays quiet too.
        // The default cast: 1 is the victim, 2 and 3 are suspects.

        [Test]
        public void Validate_OneAndThreeCluesPerSuspect_ReturnsValidResult()
        {
            // Arrange
            // Both limits: 1 (the minimum) and 3 (the maximum) are allowed.
            LevelData level = CreateSolvedLevel()
                .WithSolution(CorrectSolution)
                .WithClue(new FakeAtCellClue(2, "clue.2a", new GridPosition(2, 1)))
                .WithClue(new FakeClue(3, "clue.3a"))
                .WithClue(new FakeClue(3, "clue.3b"))
                .WithClue(new FakeClue(3, "clue.3c"))
                .WithoutDefaultClues()
                .Build();

            // Act
            LevelValidationResult result = _validator.Validate(level);

            // Assert
            AssertValid(result);
        }

        [Test]
        public void Validate_SuspectWithoutClues_ReturnsError()
        {
            // Arrange
            // Character 3 has no clue: an empty card.
            LevelData level = CreateSolvedLevel()
                .WithSolution(CorrectSolution)
                .WithClue(new FakeAtCellClue(2, "clue.2a", new GridPosition(2, 1)))
                .WithoutDefaultClues()
                .Build();

            // Act
            LevelValidationResult result = _validator.Validate(level);

            // Assert
            AssertSingleError(result, LevelValidationError.SuspectClueCountOutOfRange(3, 0));
        }

        [Test]
        public void Validate_SuspectWithFourClues_ReturnsOneError()
        {
            // Arrange
            // Four clues are one problem, not one error per extra clue.
            LevelData level = CreateSolvedLevel()
                .WithSolution(CorrectSolution)
                .WithClue(new FakeClue(2, "clue.2a"))
                .WithClue(new FakeClue(2, "clue.2b"))
                .WithClue(new FakeClue(2, "clue.2c"))
                .WithClue(new FakeClue(2, "clue.2d"))
                .WithClue(new FakeAtCellClue(3, "clue.3a", new GridPosition(0, 2)))
                .WithoutDefaultClues()
                .Build();

            // Act
            LevelValidationResult result = _validator.Validate(level);

            // Assert
            AssertSingleError(result, LevelValidationError.SuspectClueCountOutOfRange(2, 4));
        }

        [Test]
        public void Validate_TwoSuspectsWithoutClues_ReturnsErrorForEach()
        {
            // Arrange
            // The rule must not stop at the first suspect.
            LevelData level = CreateSolvedLevel()
                .WithSolution(CorrectSolution)
                .WithoutDefaultClues()
                .Build();

            // Act
            LevelValidationResult result = _validator.Validate(level);

            // Assert
            Assert.AreEqual(3, result.Errors.Count, "Expected three errors, got:\n" + string.Join("\n", result.Errors));
            AssertHasError(result, LevelValidationError.SuspectClueCountOutOfRange(2, 0));
            AssertHasError(result, LevelValidationError.SuspectClueCountOutOfRange(3, 0));

            // Without any clues nobody is a starting character either (rule 18).
            AssertHasError(result, LevelValidationError.NoStartingCharacter());
        }

        [Test]
        public void Validate_VictimClue_IsNotCountedForSuspects()
        {
            // Arrange
            // The victim's clue is reported by its own rule. It is not counted for anybody:
            // suspect 2 has 3 clues, and with the victim's clue a wrong count would be 4.
            LevelData level = CreateSolvedLevel()
                .WithSolution(CorrectSolution)
                .WithClue(new FakeClue(1, "clue.victim"))
                .WithClue(new FakeClue(2, "clue.2a"))
                .WithClue(new FakeClue(2, "clue.2b"))
                .WithClue(new FakeClue(2, "clue.2c"))
                .WithClue(new FakeAtCellClue(3, "clue.3a", new GridPosition(0, 2)))
                .WithoutDefaultClues()
                .Build();

            // Act
            LevelValidationResult result = _validator.Validate(level);

            // Assert
            AssertSingleError(result, LevelValidationError.VictimHasClue(0));
        }

        [Test]
        public void Validate_SuspectWithoutCluesAndBlockingError_ReturnsBothErrors()
        {
            // Arrange
            // 4 characters on a 3 x 3 grid: WrongCharacterCount is a blocking error.
            // It stops only the solution rules, not the clue rules.
            LevelData level = CreateSolvedLevel()
                .WithCharacters(
                    TestCharacters.CreateVictim(1),
                    TestCharacters.Create(2),
                    TestCharacters.Create(3),
                    TestCharacters.Create(4))
                .WithClue(new FakeClue(2, "clue.2a"))
                .WithClue(new FakeClue(3, "clue.3a"))
                .WithoutDefaultClues()
                .Build();

            // Act
            LevelValidationResult result = _validator.Validate(level);

            // Assert
            Assert.AreEqual(2, result.Errors.Count, "Expected two errors, got:\n" + string.Join("\n", result.Errors));
            AssertHasError(result, LevelValidationError.WrongCharacterCount(4, 3));
            AssertHasError(result, LevelValidationError.SuspectClueCountOutOfRange(4, 0));
        }

        [Test]
        public void Validate_RepeatedSuspectId_ReturnsOnlyDuplicateIdError()
        {
            // Arrange
            // Two suspects with id 2 (a broken level): we can not say whose clue it is,
            // so the count rule skips them. DuplicateCharacterId already reports the problem.
            LevelData level = CreateSolvedLevel()
                .WithCharacters(
                    TestCharacters.CreateVictim(1),
                    TestCharacters.Create(2),
                    TestCharacters.Create(2, "name.other"))
                .WithoutDefaultClues()
                .Build();

            // Act
            LevelValidationResult result = _validator.Validate(level);

            // Assert
            AssertSingleError(result, LevelValidationError.DuplicateCharacterId(2));
        }

        // ---------- Rule 31: no repeated clues on one card ----------
        // All clues here are true for CorrectSolution: 2 is in room 2, 3 is in room 1.

        [Test]
        public void Validate_SameClueTwiceWithOtherText_ReturnsDuplicateClue()
        {
            // Arrange
            // The text keys differ, the fact is the same: the card would say it twice.
            // The error is on the later clue (index 1), the one to delete.
            LevelData level = CreateSolvedLevel()
                .WithSolution(CorrectSolution)
                .WithClue(new InRoomClue(2, "clue.room_2", 2))
                .WithClue(new InRoomClue(2, "clue.room_2_again", 2))
                .Build();

            // Act
            LevelValidationResult result = _validator.Validate(level);

            // Assert
            AssertSingleError(result, LevelValidationError.DuplicateClue(1));
        }

        [Test]
        public void Validate_SameClueThreeTimes_ReturnsErrorForEachRepeat()
        {
            // Arrange
            // One error for each repeat, not for each pair: 2 errors, not 3.
            LevelData level = CreateSolvedLevel()
                .WithSolution(CorrectSolution)
                .WithClue(new InRoomClue(2, "clue.a", 2))
                .WithClue(new InRoomClue(2, "clue.b", 2))
                .WithClue(new InRoomClue(2, "clue.c", 2))
                .Build();

            // Act
            LevelValidationResult result = _validator.Validate(level);

            // Assert
            Assert.AreEqual(2, result.Errors.Count, string.Join("\n", result.Errors));
            AssertHasError(result, LevelValidationError.DuplicateClue(1));
            AssertHasError(result, LevelValidationError.DuplicateClue(2));
        }

        [Test]
        public void Validate_RepeatAfterOtherClue_ReturnsErrorOnRepeat()
        {
            // Arrange
            // The repeat is not next to the first clue: the rule compares with every earlier clue.
            LevelData level = CreateSolvedLevel()
                .WithSolution(CorrectSolution)
                .WithClue(new InRoomClue(2, "clue.room_2", 2))
                .WithClue(new NotInRoomClue(2, "clue.not_room_1", 1))
                .WithClue(new InRoomClue(2, "clue.room_2_again", 2))
                .Build();

            // Act
            LevelValidationResult result = _validator.Validate(level);

            // Assert
            AssertSingleError(result, LevelValidationError.DuplicateClue(2));
        }

        [Test]
        public void Validate_SameClueOfTwoCharacters_ReturnsValidResult()
        {
            // Arrange
            // "2 is not in room 1" and "3 is not in room 2": the same class, other owners.
            // Also "not in room X" twice for one owner with other rooms is fine.
            LevelData level = CreateSolvedLevel()
                .WithSolution(CorrectSolution)
                .WithClue(new NotInRoomClue(2, "clue.2_not_room_1", 1))
                .WithClue(new NotInRoomClue(3, "clue.3_not_room_1", 2))
                .Build();

            // Act
            LevelValidationResult result = _validator.Validate(level);

            // Assert
            AssertValid(result);
        }

        [Test]
        public void Validate_SameDataOtherKind_ReturnsValidResult()
        {
            // Arrange
            // "In room 2" and "not in a corner of room 2" use the same room, but they are
            // other kinds of clue, so they are not a repeat.
            // Both are true: character 2 is on (2, 1), it has a wall only on the East
            // (the map edge), and a corner needs walls on two sides next to each other.
            LevelData level = CreateSolvedLevel()
                .WithSolution(CorrectSolution)
                .WithClue(new InRoomClue(2, "clue.room_2", 2))
                .WithClue(new NotRoomCornerClue(2, "clue.not_corner_2", 2))
                .Build();

            // Act
            LevelValidationResult result = _validator.Validate(level);

            // Assert
            AssertValid(result);
        }

        [Test]
        public void Validate_FalseClueTwice_ReturnsFalseOnlyForFirst()
        {
            // Arrange
            // "2 is in room 1" is false. The repeat already has DuplicateClue,
            // so rule 19 skips it: the false fact is reported once, on the first clue.
            LevelData level = CreateSolvedLevel()
                .WithSolution(CorrectSolution)
                .WithClue(new InRoomClue(2, "clue.room_1", 1))
                .WithClue(new InRoomClue(2, "clue.room_1_again", 1))
                .Build();

            // Act
            LevelValidationResult result = _validator.Validate(level);

            // Assert
            Assert.AreEqual(2, result.Errors.Count, string.Join("\n", result.Errors));
            AssertHasError(result, LevelValidationError.ClueFalseForSolution(0));
            AssertHasError(result, LevelValidationError.DuplicateClue(1));
        }

        [Test]
        public void Validate_DuplicateClueAndBlockingError_ReturnsBoth()
        {
            // Arrange
            // Rule 31 is a clue rule, not a solution rule: a blocking error does not hide it.
            // The grid is 3 x 4, so GridNotSquare blocks the solution rules.
            LevelData level = new LevelBuilder(3, 4)
                .WithRoom(1, (0, 0))
                .WithBackgroundRoom(2)
                .WithClue(new InRoomClue(2, "clue.room_2", 2))
                .WithClue(new InRoomClue(2, "clue.room_2_again", 2))
                .Build();

            // Act
            LevelValidationResult result = _validator.Validate(level);

            // Assert
            AssertHasError(result, LevelValidationError.GridNotSquare(3, 4));
            AssertHasError(result, LevelValidationError.DuplicateClue(1));
        }

        // ---------- Rule 18: the level has a starting character ----------
        // CreateSolvedLevel: room 1 is the column x = 0, room 2 is the rest.
        // Room 1 has two corners, (0, 0) and (0, 2); (0, 1) has walls only West and East.
        // Most tests put a table on (0, 0), so room 1 has one free corner: (0, 2),
        // the cell of character 3 in CorrectSolution.
        // WithoutDefaultClues: every clue is written in the test.
        // Character 2 always has "in room 2": true, but many cells, so not a starting one.

        [Test]
        public void Validate_CornerOfRoomFromTwoClues_ReturnsValidResult()
        {
            // Arrange
            // Variant B: "in room 1" alone leaves (0, 1) and (0, 2), "in a corner" alone
            // leaves corners of every room. Together they leave only (0, 2):
            // character 3 is the starting one, though it is not the first suspect.
            LevelData level = CreateSolvedLevel()
                .WithBlockedCell(1, (0, 0))
                .WithSolution(CorrectSolution)
                .WithClue(new InRoomClue(2, "clue.room_2", 2))
                .WithClue(new InRoomClue(3, "clue.room_1", 1))
                .WithClue(new RoomCornerClue(3, "clue.corner"))
                .WithoutDefaultClues()
                .Build();

            // Act
            LevelValidationResult result = _validator.Validate(level);

            // Assert
            AssertValid(result);
        }

        [Test]
        public void Validate_OnlyRoomClues_ReturnsNoStartingCharacter()
        {
            // Arrange
            // "In room 1" leaves two free cells, (0, 1) and (0, 2): not a starting character.
            LevelData level = CreateSolvedLevel()
                .WithBlockedCell(1, (0, 0))
                .WithSolution(CorrectSolution)
                .WithClue(new InRoomClue(2, "clue.room_2", 2))
                .WithClue(new InRoomClue(3, "clue.room_1", 1))
                .WithoutDefaultClues()
                .Build();

            // Act
            LevelValidationResult result = _validator.Validate(level);

            // Assert
            AssertSingleError(result, LevelValidationError.NoStartingCharacter());
        }

        [Test]
        public void Validate_SecondCornerFree_ReturnsNoStartingCharacter()
        {
            // Arrange
            // No table on (0, 0) here: room 1 has two free corners, so "in a corner of
            // room 1" leaves two cells. Together with the next test it shows
            // that Blocked cells are not counted.
            LevelData level = CreateSolvedLevel()
                .WithSolution(CorrectSolution)
                .WithClue(new InRoomClue(2, "clue.room_2", 2))
                .WithClue(new InRoomClue(3, "clue.room_1", 1))
                .WithClue(new RoomCornerClue(3, "clue.corner"))
                .WithoutDefaultClues()
                .Build();

            // Act
            LevelValidationResult result = _validator.Validate(level);

            // Assert
            AssertSingleError(result, LevelValidationError.NoStartingCharacter());
        }

        [Test]
        public void Validate_ClueAboutOtherCharacterOnCard_DoesNotRemoveCells()
        {
            // Arrange
            // "Not in one room with 2" says Unknown while 2 is in the hand, so it does
            // not remove (0, 2). Character 3 is still the starting one.
            LevelData level = CreateSolvedLevel()
                .WithBlockedCell(1, (0, 0))
                .WithSolution(CorrectSolution)
                .WithClue(new InRoomClue(2, "clue.room_2", 2))
                .WithClue(new InRoomClue(3, "clue.room_1", 1))
                .WithClue(new RoomCornerClue(3, "clue.corner"))
                .WithClue(new NotSameRoomAsClue(3, "clue.not_with_2", 2))
                .WithoutDefaultClues()
                .Build();

            // Act
            LevelValidationResult result = _validator.Validate(level);

            // Assert
            AssertValid(result);
        }

        [Test]
        public void Validate_ClueWithErrorOnCard_IsSkipped()
        {
            // Arrange
            // "In room 9" says Violated on every cell and would remove (0, 2) too.
            // It already has its own error, so rule 18 skips it: one problem, one error.
            LevelData level = CreateSolvedLevel()
                .WithBlockedCell(1, (0, 0))
                .WithSolution(CorrectSolution)
                .WithClue(new InRoomClue(2, "clue.room_2", 2))
                .WithClue(new InRoomClue(3, "clue.room_1", 1))
                .WithClue(new RoomCornerClue(3, "clue.corner"))
                .WithClue(new InRoomClue(3, "clue.attic", 9))
                .WithoutDefaultClues()
                .Build();

            // Act
            LevelValidationResult result = _validator.Validate(level);

            // Assert
            AssertSingleError(result, LevelValidationError.ClueUnknownRoom(3, 9));
        }

        [Test]
        public void Validate_NoStartingCharacterAndBlockingError_ReturnsOnlyBlockingError()
        {
            // Arrange
            // 4 characters on a 3 x 3 grid: WrongCharacterCount is a blocking error.
            // Rule 18 is a solution rule, so it does not run, though nobody is a starting one.
            LevelData level = CreateSolvedLevel()
                .WithCharacters(
                    TestCharacters.CreateVictim(1),
                    TestCharacters.Create(2),
                    TestCharacters.Create(3),
                    TestCharacters.Create(4))
                .WithClue(new InRoomClue(2, "clue.room_2", 2))
                .WithClue(new InRoomClue(3, "clue.room_1", 1))
                .WithClue(new InRoomClue(4, "clue.room_1", 1))
                .WithoutDefaultClues()
                .Build();

            // Act
            LevelValidationResult result = _validator.Validate(level);

            // Assert
            AssertSingleError(result, LevelValidationError.WrongCharacterCount(4, 3));
        }

        // ---------- Helpers ----------

        // The answer for CreateSolvedLevel: "character id, x, y".
        // Rows 0, 1, 2 and columns 1, 2, 0 are all different. Character 1 (the victim)
        // and character 2 are alone in room 2, character 3 is in room 1.
        // So this answer is correct for all solution rules, also for the future ones.
        private static readonly (int characterId, int x, int y)[] CorrectSolution =
        {
            (1, 1, 0),
            (2, 2, 1),
            (3, 0, 2)
        };

        // Another correct answer for CreateSolvedLevel, for tests with
        // CreateLevelWithSofa: character 2 sits on the sofa (1, 2).
        // The victim 1 and character 2 are alone in room 2, character 3 is in room 1.
        // Nobody stands on the table (2, 2) of CreateLevelWithSofaAndTable.
        //     y=2   .  [2] T
        //     y=1  [3]  .  .
        //     y=0   .   . [1]
        //          x=0 x=1 x=2
        private static readonly (int characterId, int x, int y)[] SolutionWithCharacter2OnSofa =
        {
            (1, 2, 0),
            (2, 1, 2),
            (3, 0, 1)
        };

        // A correct 3 x 3 map: room 1 is the column x = 0, room 2 is the rest.
        // The characters are the default cast: 1 (victim), 2 and 3.
        //     y=2  [3] .  .
        //     y=1   .  . [2]
        //     y=0   . [1] .
        //          x=0 x=1 x=2
        // No solution here: each test adds its own with WithSolution.
        private static LevelBuilder CreateSolvedLevel()
        {
            return new LevelBuilder(3, 3)
                .WithRoom(1, (0, 0), (0, 1), (0, 2))
                .WithBackgroundRoom(2);
        }

        // CreateSolvedLevel with one sofa on the free cell (1, 2) of room 2.
        // Nobody stands there in CorrectSolution, so the sofa breaks no other rule.
        private static LevelBuilder CreateLevelWithSofa()
        {
            return CreateSolvedLevel()
                .WithObject(1, TestObjectTypes.Sofa, (1, 2));
        }

        // CreateLevelWithSofa with a table (Blocked) on the free cell (2, 2).
        // Row 2 still has the free sofa cell, column 2 still has (2, 0),
        // so the table breaks no map rule, and nobody stands on it in CorrectSolution.
        private static LevelBuilder CreateLevelWithSofaAndTable()
        {
            return CreateLevelWithSofa()
                .WithObject(2, TestObjectTypes.Table, (2, 2));
        }

        // A correct map of size x size with 2 rooms, so a test about characters
        // gets only errors about characters.
        private static LevelBuilder CreateTwoRoomLevel(int size)
        {
            return new LevelBuilder(size, size)
                .WithRoom(2, (0, 0))
                .WithBackgroundRoom(1);
        }

        private static void AssertValid(LevelValidationResult result)
        {
            Assert.IsTrue(result.IsValid, "Expected no errors, got:\n" + string.Join("\n", result.Errors));
        }

        private static void AssertSingleError(LevelValidationResult result, LevelValidationError expected)
        {
            Assert.IsFalse(result.IsValid);
            Assert.AreEqual(1, result.Errors.Count, "Expected exactly one error, got:\n" + string.Join("\n", result.Errors));
            Assert.AreEqual(expected, result.Errors[0]);
        }

        private static void AssertHasError(LevelValidationResult result, LevelValidationError expected)
        {
            Assert.IsFalse(result.IsValid);
            Assert.IsTrue(
                result.Errors.Any(error => error.Equals(expected)),
                $"Expected an error '{expected}' but got:\n" + string.Join("\n", result.Errors));
        }
    }
}
