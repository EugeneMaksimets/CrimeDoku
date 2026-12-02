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
                .WithRoom(1, (0, 0), (0, 1), (1, 1), (2, 1), (2, 0))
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
            LevelData level = new LevelBuilder(3, 2)
                .WithRoom(1, (0, 0), (0, 1))
                .WithRoom(2, (1, 0), (2, 0))
                .WithRoom(3, (1, 1), (2, 1))
                .Build();

            // Act
            LevelValidationResult result = _validator.Validate(level);

            // Assert
            AssertValid(result);
        }

        [Test]
        public void Validate_NoRooms_ReturnsValidResult()
        {
            // Arrange
            LevelData level = new LevelBuilder(3, 3).Build();

            // Act
            LevelValidationResult result = _validator.Validate(level);

            // Assert
            AssertValid(result);
        }

        // ---------- Invalid levels: exactly one violation each ----------

        [Test]
        public void Validate_NullLevel_ThrowsArgumentNullException()
        {
            // Act & Assert
            Assert.Throws<ArgumentNullException>(() => _validator.Validate(null));
        }

        [Test]
        public void Validate_NullRoom_ReturnsNullRoomError()
        {
            // Arrange
            LevelData level = new LevelBuilder(5, 5)
                .WithRoom(1, (0, 0))
                .WithNullRoom()
                .Build();

            // Act
            LevelValidationResult result = _validator.Validate(level);

            // Assert
            AssertSingleError(result, "Room is null");
        }

        [Test]
        public void Validate_DuplicateRoomId_ReturnsDuplicateIdError()
        {
            // Arrange
            LevelData level = new LevelBuilder(5, 5)
                .WithRoom(1, (0, 0))
                .WithRoom(1, (2, 0))
                .Build();

            // Act
            LevelValidationResult result = _validator.Validate(level);

            // Assert
            // Cells of a duplicated id must not produce a cascading "not contained" error.
            AssertSingleError(result, "Duplicate room ID: 1");
        }

        [Test]
        public void Validate_DuplicateRoomWithPositionOutsideGrid_ReportsBothErrors()
        {
            // Arrange
            LevelData level = new LevelBuilder(5, 5)
                .WithRoom(1, (0, 0))
                .WithRoom(1, (5, 0))
                .Build();

            // Act
            LevelValidationResult result = _validator.Validate(level);

            // Assert
            // The duplicate room's positions must still be validated.
            AssertHasError(result, "Duplicate room ID: 1");
            AssertHasError(result, "Room 1: position (5, 0) out of bounds");
        }

        [Test]
        public void Validate_DuplicateRoomOverlappingFirstRoom_ReportsAlreadyOccupied()
        {
            // Arrange
            LevelData level = new LevelBuilder(5, 5)
                .WithRoom(1, (0, 0), (1, 0))
                .WithRoom(1, (1, 0), (2, 0))
                .Build();

            // Act
            LevelValidationResult result = _validator.Validate(level);

            // Assert
            AssertHasError(result, "Duplicate room ID: 1");
            AssertHasError(result, "position (1, 0) is already occupied");
        }

        [Test]
        public void Validate_DisconnectedRoomAfterRoomOutsideGrid_ReportsDisconnected()
        {
            // Arrange
            LevelData level = new LevelBuilder(5, 5)
                .WithRoom(1, (5, 0))
                .WithRoom(2, (0, 0), (2, 2))
                .Build();

            // Act
            LevelValidationResult result = _validator.Validate(level);

            // Assert
            // An out-of-bounds position in room 1 must not skip the connectivity check of room 2.
            AssertHasError(result, "Room 1: position (5, 0) out of bounds");
            AssertHasError(result, "Room 2 is disconnected");
        }

        [Test]
        public void Validate_RoomPositionOutsideGrid_ReturnsOutOfBoundsError()
        {
            // Arrange
            LevelData level = new LevelBuilder(5, 5)
                .WithRoom(1, (0, 0))
                .WithRoom(2, (5, 0))
                .Build();

            // Act
            LevelValidationResult result = _validator.Validate(level);

            // Assert
            AssertSingleError(result, "out of bounds");
        }

        [Test]
        public void Validate_OverlappingRooms_ReturnsAlreadyOccupiedError()
        {
            // Arrange
            LevelData level = new LevelBuilder(5, 5)
                .WithRoom(1, (0, 0), (1, 0))
                .WithRoom(2, (1, 0), (1, 1))
                .Build();

            // Act
            LevelValidationResult result = _validator.Validate(level);

            // Assert
            // Room 1 also gets "mismatched RoomId" for (1,0) (cascade), so only presence is checked.
            AssertHasError(result, "Room 2: position (1, 0) is already occupied");
        }

        [Test]
        public void Validate_RoomPositionWithMismatchedCellRoomId_ReturnsMismatchError()
        {
            // Arrange
            LevelData level = new LevelBuilder(5, 5)
                .WithRoom(1, (0, 0), (0, 1))
                .WithCell(0, 1, GridCell.NoRoom)
                .Build();

            // Act
            LevelValidationResult result = _validator.Validate(level);

            // Assert
            AssertSingleError(result, "mismatched RoomId");
        }

        [Test]
        public void Validate_GridCellReferencesNonexistentRoom_ReturnsNonexistentRoomError()
        {
            // Arrange
            LevelData level = new LevelBuilder(5, 5)
                .WithRoom(1, (0, 0))
                .WithCell(2, 2, 5)
                .Build();

            // Act
            LevelValidationResult result = _validator.Validate(level);

            // Assert
            AssertSingleError(result, "references non-existent RoomId: 5");
        }

        [Test]
        public void Validate_GridCellPositionNotInRoom_ReturnsNotContainedError()
        {
            // Arrange
            LevelData level = new LevelBuilder(5, 5)
                .WithRoom(1, (0, 0))
                .WithCell(2, 2, 1)
                .Build();

            // Act
            LevelValidationResult result = _validator.Validate(level);

            // Assert
            AssertSingleError(result, "is not contained in RoomData");
        }

        [Test]
        public void Validate_DisconnectedRoom_ReturnsDisconnectedError()
        {
            // Arrange
            LevelData level = new LevelBuilder(5, 5)
                .WithRoom(1, (0, 0), (4, 4))
                .Build();

            // Act
            LevelValidationResult result = _validator.Validate(level);

            // Assert
            AssertSingleError(result, "Room 1 is disconnected");
        }

        [Test]
        public void Validate_RoomConnectedOnlyDiagonally_ReturnsDisconnectedError()
        {
            // Arrange
            LevelData level = new LevelBuilder(5, 5)
                .WithRoom(1, (0, 0), (1, 1))
                .Build();

            // Act
            LevelValidationResult result = _validator.Validate(level);

            // Assert
            AssertSingleError(result, "Room 1 is disconnected");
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
