using System;
using System.Linq;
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
        public void Validate_NoRooms_ReturnsValidResult()
        {
            // Arrange
            LevelData level = new LevelBuilder(3, 3).Build();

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

        // ---------- Invalid levels ----------

        [Test]
        public void Validate_NullLevel_ThrowsArgumentNullException()
        {
            // Act & Assert
            Assert.Throws<ArgumentNullException>(() => _validator.Validate(null));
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
            AssertSingleError(result, "Room 1 is disconnected.");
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
