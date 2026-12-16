using System;
using System.Linq;
using Crimedoku.Domain.Level;
using Crimedoku.Tests.Domain.TestUtils;
using NUnit.Framework;

namespace Crimedoku.Tests.Domain.Level
{
    [TestFixture]
    public partial class LevelValidatorTest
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

        // ---------- Validate itself ----------

        [Test]
        public void Validate_NullLevel_ThrowsArgumentNullException()
        {
            // Act & Assert
            Assert.Throws<ArgumentNullException>(() => _validator.Validate(null));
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
