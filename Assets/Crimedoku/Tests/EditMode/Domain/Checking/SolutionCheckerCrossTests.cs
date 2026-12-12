using System.Collections.Generic;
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

        // The full story: a correct level + clues that are true for the solution
        // -> the validator is quiet and the solution wins.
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

        // ---------- Every kind of clue: rule 19 and SolutionChecker agree ----------
        // Each case adds one clue (index 4) to CreateAllKindsLevel. A true clue: both
        // say "all good". A false clue: the validator says ClueFalseForSolution(4),
        // the checker says ClueViolated for clue 4. Both read Clue.Evaluate, but on
        // different paths (rule 19 skips clues with errors, the checker counts statuses),
        // so a mistake in one path shows up here.

        private const int AddedClueIndex = 4;

        // Each pair: the same kind of clue, once true and once false for the solution.
        // The comments say why, see the map of CreateAllKindsLevel.
        private static IEnumerable<TestCaseData> TrueClues()
        {
            yield return Case("InRoom", new InRoomClue(4, "t", BigRoom));
            yield return Case("NotInRoom", new NotInRoomClue(3, "t", LShapeRoom));
            yield return Case("OnObject", new OnObjectClue(3, "t", TestObjectTypes.Rug.Id));
            yield return Case("NotOnObject", new NotOnObjectClue(2, "t", TestObjectTypes.Sofa.Id));
            // 4 on (3, 3) has the rug cell (2, 3) on the West.
            yield return Case("NextToObject", new NextToObjectClue(4, "t", TestObjectTypes.Rug.Id));
            // The table (4, 3) is East of 4, but behind the wall of room 3.
            yield return Case("NotNextToObject", new NotNextToObjectClue(4, "t", TestObjectTypes.Table.Id));
            yield return Case("AloneInRoom", new AloneInRoomClue(5, "t"));
            yield return Case("NotAloneInRoom", new NotAloneInRoomClue(3, "t"));
            yield return Case("SameRoomAs", new SameRoomAsClue(3, "t", 4));
            yield return Case("NotSameRoomAs", new NotSameRoomAsClue(2, "t", 3));
            yield return Case("DirectionFromCharacter", new DirectionFromCharacterClue(4, "t", 3, Direction.North));
            yield return Case("MapSide", new MapSideClue(5, "t", Direction.North));
            yield return Case("MapCorner", new MapCornerClue(5, "t"));
            yield return Case("MapEdge", new MapEdgeClue(2, "t"));
            // (0, 1) in the L: walls on the North, East and West.
            yield return Case("RoomCorner", new RoomCornerClue(2, "t"));
            // (2, 2) has room 1 on all four sides.
            yield return Case("NotRoomCorner", new NotRoomCornerClue(3, "t"));
        }

        private static IEnumerable<TestCaseData> FalseClues()
        {
            yield return Case("InRoom", new InRoomClue(4, "f", LShapeRoom));
            yield return Case("NotInRoom", new NotInRoomClue(3, "f", BigRoom));
            yield return Case("OnObject", new OnObjectClue(2, "f", TestObjectTypes.Rug.Id));
            yield return Case("NotOnObject", new NotOnObjectClue(4, "f", TestObjectTypes.Sofa.Id));
            // 3 stands on the rug: its own object does not count as "next to".
            yield return Case("NextToObject", new NextToObjectClue(3, "f", TestObjectTypes.Rug.Id));
            // 5 on (4, 4) has the table (4, 3) on the South, in the same room 3.
            yield return Case("NotNextToObject", new NotNextToObjectClue(5, "f", TestObjectTypes.Table.Id));
            yield return Case("AloneInRoom", new AloneInRoomClue(3, "f"));
            yield return Case("NotAloneInRoom", new NotAloneInRoomClue(5, "f"));
            yield return Case("SameRoomAs", new SameRoomAsClue(3, "f", 5));
            yield return Case("NotSameRoomAs", new NotSameRoomAsClue(4, "f", 3));
            yield return Case("DirectionFromCharacter", new DirectionFromCharacterClue(4, "f", 3, Direction.South));
            yield return Case("MapSide", new MapSideClue(3, "f", Direction.North));
            yield return Case("MapCorner", new MapCornerClue(3, "f"));
            yield return Case("MapEdge", new MapEdgeClue(4, "f"));
            yield return Case("RoomCorner", new RoomCornerClue(3, "f"));
            yield return Case("NotRoomCorner", new NotRoomCornerClue(2, "f"));
        }

        [TestCaseSource(nameof(TrueClues))]
        public void TrueClueOfEveryKind_ValidatorAndCheckerAgree(Clue clue)
        {
            // Arrange
            LevelData level = CreateAllKindsLevel(clue);

            // Act
            LevelValidationResult validation = _validator.Validate(level);
            SolutionCheckResult check = SolutionChecker.Check(level, level.Solution);

            // Assert
            Assert.IsTrue(validation.IsValid, "Expected no errors, got:\n" + string.Join("\n", validation.Errors));
            Assert.AreEqual(ClueStatus.Satisfied, check.ClueStatuses[AddedClueIndex]);
            Assert.IsTrue(check.IsSolved);
        }

        [TestCaseSource(nameof(FalseClues))]
        public void FalseClueOfEveryKind_ValidatorAndCheckerSeeSameClue(Clue clue)
        {
            // Arrange
            LevelData level = CreateAllKindsLevel(clue);

            // Act
            LevelValidationResult validation = _validator.Validate(level);
            SolutionCheckResult check = SolutionChecker.Check(level, level.Solution);

            // Assert
            // Exactly one error: the other clues and the map are correct.
            Assert.AreEqual(1, validation.Errors.Count, string.Join("\n", validation.Errors));
            Assert.AreEqual(LevelValidationError.ClueFalseForSolution(AddedClueIndex), validation.Errors[0]);

            Assert.AreEqual(ClueStatus.Violated, check.ClueStatuses[AddedClueIndex]);
            SolutionViolation violation = FindViolation(check, SolutionViolationCode.ClueViolated);
            Assert.IsNotNull(violation);
            Assert.AreEqual(AddedClueIndex, violation.ClueIndex);
            Assert.IsFalse(check.IsSolved);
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

        // A 5 x 5 level where every kind of clue can be true for one suspect
        // and false for another. CreateLShapeLevel(5) plus room 3 in the North-East,
        // a sofa, a rug of two cells and a table (T):
        //     y=4   1   1   1   1  [5]3
        //     y=3   1   1   R   S4  T3
        //     y=2   1   1  [3]R 1   1
        //     y=1  [2]  1   1   1   1
        //     y=0   2  [1]  1   1   1
        //          x=0 x=1 x=2 x=3 x=4
        // Room 2 (the L): the victim 1 and 2. Room 1: 3 (on the rug) and 4 (on the sofa).
        // Room 3: 5 alone, the table (4, 3) is South of it.
        // Base clues 0-3, one per suspect, all true. 4 (the only sofa cell) and 5
        // (the only free cell of room 3) are starting characters, so rule 18 is quiet.
        // The added clue is number 4. Each suspect then has 2 clues, inside the limit.
        private static LevelData CreateAllKindsLevel(Clue addedClue)
        {
            return TestLevels.CreateLShapeLevel(5)
                .WithRoom(3, (4, 4))
                .WithBlockedCell(3, (4, 3))
                .WithObject(1, TestObjectTypes.Sofa, (3, 3))
                .WithObject(2, TestObjectTypes.Rug, (2, 2), (2, 3))
                .WithClue(new InRoomClue(2, "clue.l_room", LShapeRoom))
                .WithClue(new InRoomClue(3, "clue.big_room", BigRoom))
                .WithClue(new OnObjectClue(4, "clue.sofa", TestObjectTypes.Sofa.Id))
                .WithClue(new InRoomClue(5, "clue.room_3", 3))
                .WithClue(addedClue)
                .Build();
        }

        // SetName: Clue has no readable ToString. "{m}" is the test method name.
        private static TestCaseData Case(string name, Clue clue)
        {
            return new TestCaseData(clue).SetName("{m}(" + name + ")");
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
