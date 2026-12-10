using System;
using Crimedoku.Domain.Checking;
using Crimedoku.Domain.Grid;
using Crimedoku.Domain.Level;
using Crimedoku.Domain.Placement;
using Crimedoku.Tests.Domain.TestUtils;
using NUnit.Framework;

namespace Crimedoku.Tests.Domain.Checking
{
    /// <summary>
    /// The tests use the real way of the game: a level from LevelBuilder,
    /// a PlacementState made from it, and characters placed with Place.
    /// The default 3x3 level has characters 1, 2 and 3 (see LevelBuilder).
    /// </summary>
    [TestFixture]
    public class SolutionCheckerTests
    {
        // ---------- Wrong arguments ----------
        [Test]
        public void Check_NullLevel_ThrowsArgumentNullException()
        {
            // Arrange
            LevelData level = CreateLevel();
            PlacementState state = new PlacementState(level);

            // Act & Assert
            Assert.Throws<ArgumentNullException>(
                () => SolutionChecker.Check(null, state));
        }

        [Test]
        public void Check_NullPositions_ThrowsArgumentNullException()
        {
            // Arrange
            LevelData level = CreateLevel();

            // Act & Assert
            Assert.Throws<ArgumentNullException>(
                () => SolutionChecker.Check(level, null));
        }

        // ---------- No conflicts ----------
        [Test]
        public void Check_NobodyPlaced_NoViolations()
        {
            // Arrange
            LevelData level = CreateLevel();
            PlacementState state = new PlacementState(level);

            // Act
            SolutionCheckResult result = SolutionChecker.Check(level, state);

            // Assert
            Assert.AreEqual(0, result.Violations.Count);
        }

        [Test]
        public void Check_DifferentRowsAndColumns_NoViolations()
        {
            // Arrange
            // Diagonal: every row and every column has one character.
            // y = 2  . . 3
            // y = 1  . 2 .
            // y = 0  1 . .
            LevelData level = CreateLevel();
            PlacementState state = new PlacementState(level);
            state.Place(1, new GridPosition(0, 0));
            state.Place(2, new GridPosition(1, 1));
            state.Place(3, new GridPosition(2, 2));

            // Act
            SolutionCheckResult result = SolutionChecker.Check(level, state);

            // Assert
            Assert.AreEqual(0, result.Violations.Count);
        }

        // ---------- Rows ----------
        [Test]
        public void Check_TwoInOneRow_ReturnsRowConflict()
        {
            // Arrange
            // y = 1  1 . 2
            LevelData level = CreateLevel();
            PlacementState state = new PlacementState(level);
            state.Place(1, new GridPosition(0, 1));
            state.Place(2, new GridPosition(2, 1));

            // Act
            SolutionCheckResult result = SolutionChecker.Check(level, state);

            // Assert
            Assert.AreEqual(1, result.Violations.Count);
            SolutionViolation violation = result.Violations[0];
            Assert.AreEqual(SolutionViolationCode.RowConflict, violation.Code);
            Assert.AreEqual(1, violation.Row);
            CollectionAssert.AreEqual(new[] { 1, 2 }, violation.CharacterIds);
        }

        [Test]
        public void Check_ThreeInOneRow_ReturnsOneViolationWithThreeIds()
        {
            // Arrange
            // y = 0  1 2 3
            LevelData level = CreateLevel();
            PlacementState state = new PlacementState(level);
            state.Place(1, new GridPosition(0, 0));
            state.Place(2, new GridPosition(1, 0));
            state.Place(3, new GridPosition(2, 0));

            // Act
            SolutionCheckResult result = SolutionChecker.Check(level, state);

            // Assert
            Assert.AreEqual(1, result.Violations.Count);
            Assert.AreEqual(SolutionViolationCode.RowConflict, result.Violations[0].Code);
            CollectionAssert.AreEqual(new[] { 1, 2, 3 }, result.Violations[0].CharacterIds);
        }

        [Test]
        public void Check_ConflictsInTwoRows_ReturnsThemInRowOrder()
        {
            // Arrange
            // 4x4 level, characters 1..4.
            // y = 2  3 4 . .
            // y = 0  . . 1 2
            LevelData level = new LevelBuilder(4, 4).WithBackgroundRoom(1).Build();
            PlacementState state = new PlacementState(level);
            state.Place(3, new GridPosition(0, 2));
            state.Place(4, new GridPosition(1, 2));
            state.Place(1, new GridPosition(2, 0));
            state.Place(2, new GridPosition(3, 0));

            // Act
            SolutionCheckResult result = SolutionChecker.Check(level, state);

            // Assert
            Assert.AreEqual(2, result.Violations.Count);
            Assert.AreEqual(0, result.Violations[0].Row);
            Assert.AreEqual(2, result.Violations[1].Row);
        }

        // ---------- Columns ----------
        [Test]
        public void Check_TwoInOneColumn_ReturnsColumnConflict()
        {
            // Arrange
            // y = 2  . . 3
            // y = 0  . . 1
            LevelData level = CreateLevel();
            PlacementState state = new PlacementState(level);
            state.Place(1, new GridPosition(2, 0));
            state.Place(3, new GridPosition(2, 2));

            // Act
            SolutionCheckResult result = SolutionChecker.Check(level, state);

            // Assert
            Assert.AreEqual(1, result.Violations.Count);
            SolutionViolation violation = result.Violations[0];
            Assert.AreEqual(SolutionViolationCode.ColumnConflict, violation.Code);
            Assert.AreEqual(2, violation.Column);
            CollectionAssert.AreEqual(new[] { 1, 3 }, violation.CharacterIds);
        }

        // ---------- Rows and columns together ----------
        [Test]
        public void Check_RowAndColumnConflict_ReturnsRowFirstThenColumn()
        {
            // Arrange
            // y = 2  3 . .
            // y = 0  1 . 2
            LevelData level = CreateLevel();
            PlacementState state = new PlacementState(level);
            state.Place(1, new GridPosition(0, 0));
            state.Place(2, new GridPosition(2, 0));
            state.Place(3, new GridPosition(0, 2));

            // Act
            SolutionCheckResult result = SolutionChecker.Check(level, state);

            // Assert
            Assert.AreEqual(2, result.Violations.Count);

            Assert.AreEqual(SolutionViolationCode.RowConflict, result.Violations[0].Code);
            Assert.AreEqual(0, result.Violations[0].Row);
            CollectionAssert.AreEqual(new[] { 1, 2 }, result.Violations[0].CharacterIds);

            Assert.AreEqual(SolutionViolationCode.ColumnConflict, result.Violations[1].Code);
            Assert.AreEqual(0, result.Violations[1].Column);
            CollectionAssert.AreEqual(new[] { 1, 3 }, result.Violations[1].CharacterIds);
        }

        // ---------- Who is counted ----------
        [Test]
        public void Check_CharacterOutsideGrid_IsSkipped()
        {
            // Arrange
            // PlacementState does not check the grid borders (PlacementService does),
            // so we can put a character outside the grid here.
            // Character 2 is "in row 0" but outside the grid: it must not be counted.
            LevelData level = CreateLevel();
            PlacementState state = new PlacementState(level);
            state.Place(1, new GridPosition(0, 0));
            state.Place(2, new GridPosition(5, 0));

            // Act
            SolutionCheckResult result = SolutionChecker.Check(level, state);

            // Assert
            Assert.AreEqual(0, result.Violations.Count);
        }

        [Test]
        public void Check_WorksWithSolution_NotOnlyPlacementState()
        {
            // Arrange
            // Check takes ICharacterPositions, so the solution of the level works too.
            LevelData level = new LevelBuilder(3, 3)
                .WithBackgroundRoom(1)
                .WithSolution((1, 0, 0), (2, 1, 0), (3, 2, 2))
                .Build();

            // Act
            SolutionCheckResult result = SolutionChecker.Check(level, level.Solution);

            // Assert
            Assert.AreEqual(1, result.Violations.Count);
            Assert.AreEqual(SolutionViolationCode.RowConflict, result.Violations[0].Code);
            CollectionAssert.AreEqual(new[] { 1, 2 }, result.Violations[0].CharacterIds);
        }

        // ---------- Clue statuses ----------
        [Test]
        public void Check_LevelWithClues_HasOneStatusForEachClue()
        {
            // Arrange
            LevelData level = new LevelBuilder(3, 3)
                .WithBackgroundRoom(1)
                .WithClue(new FakeClue(2, "clue.a"))
                .WithClue(new FakeClue(3, "clue.b"))
                .Build();
            PlacementState state = new PlacementState(level);

            // Act
            SolutionCheckResult result = SolutionChecker.Check(level, state);

            // Assert
            Assert.AreEqual(level.Clues.Count, result.ClueStatuses.Count);
        }

        // ---------- Helpers ----------
        // A valid 3x3 level with one room and the default characters 1, 2, 3.
        private static LevelData CreateLevel()
        {
            return new LevelBuilder(3, 3).WithBackgroundRoom(1).Build();
        }
    }
}
