using Crimedoku.Domain.Level;
using Crimedoku.Domain.Room;
using Crimedoku.Tests.Domain.TestUtils;
using NUnit.Framework;

namespace Crimedoku.Tests.Domain.Level
{
    // Tests for LevelValidator.RoomNameRules.cs. Helpers are in LevelValidatorTest.cs.
    public partial class LevelValidatorTest
    {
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
    }
}
