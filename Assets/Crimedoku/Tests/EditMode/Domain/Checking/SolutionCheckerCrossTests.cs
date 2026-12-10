using System.Linq;
using Crimedoku.Domain.Checking;
using Crimedoku.Domain.Clues;
using Crimedoku.Domain.Grid;
using Crimedoku.Domain.Level;
using Crimedoku.Domain.Placement;
using Crimedoku.Tests.Domain.TestUtils;
using NUnit.Framework;

namespace Crimedoku.Tests.Domain.Checking
{
    /// <summary>
    /// Cross tests: LevelValidator and SolutionChecker must agree.
    /// Rows, columns and the victim's room are checked in two places:
    /// LevelValidator checks the designer's solution, SolutionChecker checks the player.
    /// If they disagree, the validator can accept a level where a player who places
    /// everybody exactly like the solution does not win.
    /// SolutionChecker takes ICharacterPositions, so it can check level.Solution too.
    /// Most tests use TestLevels.CreateLShapeLevel(4):
    ///     y=3   1   1   1  [4]
    ///     y=2   1   1  [3]  1
    ///     y=1  [2]  1   1   1
    ///     y=0   2  [1]  1   1
    ///          x=0 x=1 x=2 x=3
    /// Room 2 is the L at the bottom left, room 1 is the rest. Character 1 is the victim.
    /// </summary>
    [TestFixture]
    public class SolutionCheckerCrossTests
    {
        private const int LShapeRoom = 2;
        private const int BigRoom = 1;

        private LevelValidator _validator;

        [SetUp]
        public void SetUp()
        {
            _validator = new LevelValidator();
        }

        // ---------- A correct level: both say "all good" ----------

        // Every allowed size: the rules use the size (array of rows and columns),
        // so a mistake can show up only on a big or a small grid.
        [Test]
        public void CorrectLevel_ValidatorAndCheckerAgree(
            [Range(LevelValidator.MinGridSize, LevelValidator.MaxGridSize)] int size)
        {
            // Arrange
            LevelData level = TestLevels.CreateLShapeLevel(size).Build();

            // Act
            LevelValidationResult validation = _validator.Validate(level);
            SolutionCheckResult check = SolutionChecker.Check(level, level.Solution);

            // Assert
            // First: the level is really correct, else the test proves nothing.
            Assert.IsTrue(validation.IsValid, "Expected no errors, got:\n" + string.Join("\n", validation.Errors));
            Assert.AreEqual(0, check.Violations.Count);
            Assert.IsTrue(check.IsSolved);
        }

        // ---------- The player places the answer and wins ----------

        // Different from the test above: here the answer goes through PlacementService,
        // like real moves of the player. So the physical rules (Blocked, outside the grid)
        // are checked too: a solution on a cell where nobody can stand would never win.
        [Test]
        public void PlayerPlacesSolution_ThroughPlacementService_Wins()
        {
            // Arrange
            LevelData level = CreateLevelWithClues();
            PlacementState state = new PlacementState(level);
            PlacementService service = new PlacementService(level, state);

            // Act
            foreach (int characterId in level.Solution.CharacterIds)
            {
                level.Solution.TryGetPosition(characterId, out GridPosition position);
                PlaceResult placeResult = service.Place(characterId, position);

                Assert.AreEqual(PlaceResult.Placed, placeResult, $"Character {characterId} could not be placed");
            }

            SolutionCheckResult check = SolutionChecker.Check(level, state);

            // Assert
            Assert.IsTrue(check.IsSolved);
        }

        // ---------- A broken solution: both see the same problem ----------

        [Test]
        public void TwoInOneRow_ValidatorAndCheckerSeeSameRow()
        {
            // Arrange
            // Character 4 moves from (3, 3) to (3, 2): row 2 now has 3 and 4.
            // Column 3 becomes empty, that is not an error for "one per column".
            LevelData level = TestLevels.CreateLShapeLevel(4)
                .WithSolution((1, 1, 0), (2, 0, 1), (3, 2, 2), (4, 3, 2))
                .Build();

            // Act
            LevelValidationResult validation = _validator.Validate(level);
            SolutionCheckResult check = SolutionChecker.Check(level, level.Solution);

            // Assert
            Assert.IsTrue(HasError(validation, LevelValidationError.SolutionRowConflict(2)));

            SolutionViolation violation = FindViolation(check, SolutionViolationCode.RowConflict);
            Assert.IsNotNull(violation);
            Assert.AreEqual(2, violation.Row);
            CollectionAssert.AreEqual(new[] { 3, 4 }, violation.CharacterIds);
            Assert.IsFalse(check.IsSolved);
        }

        [Test]
        public void TwoInOneColumn_ValidatorAndCheckerSeeSameColumn()
        {
            // Arrange
            // Character 4 moves from (3, 3) to (2, 3): column 2 now has 3 and 4.
            LevelData level = TestLevels.CreateLShapeLevel(4)
                .WithSolution((1, 1, 0), (2, 0, 1), (3, 2, 2), (4, 2, 3))
                .Build();

            // Act
            LevelValidationResult validation = _validator.Validate(level);
            SolutionCheckResult check = SolutionChecker.Check(level, level.Solution);

            // Assert
            Assert.IsTrue(HasError(validation, LevelValidationError.SolutionColumnConflict(2)));

            SolutionViolation violation = FindViolation(check, SolutionViolationCode.ColumnConflict);
            Assert.IsNotNull(violation);
            Assert.AreEqual(2, violation.Column);
            CollectionAssert.AreEqual(new[] { 3, 4 }, violation.CharacterIds);
            Assert.IsFalse(check.IsSolved);
        }

        [Test]
        public void ThreeInVictimRoom_ValidatorAndCheckerSeeSameRoom()
        {
            // Arrange
            // Character 3 moves to (0, 0), into the L room with the victim and character 2.
            // This also makes row 0 and column 0 conflicts, both sides report them too.
            LevelData level = TestLevels.CreateLShapeLevel(4)
                .WithSolution((1, 1, 0), (2, 0, 1), (3, 0, 0), (4, 3, 3))
                .Build();

            // Act
            LevelValidationResult validation = _validator.Validate(level);
            SolutionCheckResult check = SolutionChecker.Check(level, level.Solution);

            // Assert
            Assert.IsTrue(HasError(validation, LevelValidationError.VictimNotAloneWithKiller(LShapeRoom, 3)));

            SolutionViolation violation = FindViolation(check, SolutionViolationCode.TooManyInVictimRoom);
            Assert.IsNotNull(violation);
            Assert.AreEqual(LShapeRoom, violation.RoomId);
            CollectionAssert.AreEqual(new[] { 1, 2, 3 }, violation.CharacterIds);
            Assert.IsFalse(check.IsSolved);
        }

        // ---------- With real clues ----------

        // LevelValidator does not check clues yet (rules 17-19 are in stage 3),
        // so here there is nothing to compare with. It is the full story:
        // a correct level + clues that are true for the solution -> the solution wins.
        [Test]
        public void CorrectLevelWithTrueClues_SolutionWins()
        {
            // Arrange
            LevelData level = CreateLevelWithClues();

            // Act
            LevelValidationResult validation = _validator.Validate(level);
            SolutionCheckResult check = SolutionChecker.Check(level, level.Solution);

            // Assert
            Assert.IsTrue(validation.IsValid, "Expected no errors, got:\n" + string.Join("\n", validation.Errors));
            Assert.IsTrue(check.ClueStatuses.All(status => status == ClueStatus.Satisfied));
            Assert.IsTrue(check.IsSolved);
        }

        // ---------- Helpers ----------

        // The 4x4 L level with a sofa under character 4 and three clues
        // that are true for the solution. The victim (1) has no clue, like in the game.
        private static LevelData CreateLevelWithClues()
        {
            return TestLevels.CreateLShapeLevel(4)
                .WithObject(1, TestObjectTypes.Sofa, (3, 3))
                .WithClue(new InRoomClue(2, "clue.l_room", LShapeRoom))
                .WithClue(new InRoomClue(3, "clue.big_room", BigRoom))
                .WithClue(new OnObjectClue(4, "clue.sofa", TestObjectTypes.Sofa.Id))
                .Build();
        }

        private static bool HasError(LevelValidationResult result, LevelValidationError expected)
        {
            return result.Errors.Any(error => error.Equals(expected));
        }

        // The first violation with this code, or null if there is none.
        private static SolutionViolation FindViolation(SolutionCheckResult result, SolutionViolationCode code)
        {
            return result.Violations.FirstOrDefault(violation => violation.Code == code);
        }
    }
}
