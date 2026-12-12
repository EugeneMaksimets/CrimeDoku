using System;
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
    /// The tests use the real way of the game: a level from LevelBuilder,
    /// a PlacementState made from it, and characters placed with Place.
    /// Tests about rows, columns and clues use levels without a victim (see CreateLevel),
    /// so the victim's rule does not add violations there.
    /// Tests about the victim's room use the default characters of LevelBuilder:
    /// character 1 is the victim.
    /// </summary>
    [TestFixture]
    public class SolutionCheckerTests
    {
        private const int Kitchen = 2;
        private const int LivingRoom = 1;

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
            LevelData level = new LevelBuilder(4, 4)
                .WithBackgroundRoom(1)
                .WithCharacters(TestCharacters.CreateMany(1, 2, 3, 4))
                .Build();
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
                .WithCharacters(TestCharacters.CreateMany(1, 2, 3))
                .WithSolution((1, 0, 0), (2, 1, 0), (3, 2, 2))
                .Build();

            // Act
            SolutionCheckResult result = SolutionChecker.Check(level, level.Solution);

            // Assert
            Assert.AreEqual(1, result.Violations.Count);
            Assert.AreEqual(SolutionViolationCode.RowConflict, result.Violations[0].Code);
            CollectionAssert.AreEqual(new[] { 1, 2 }, result.Violations[0].CharacterIds);
        }

        // ---------- Clues ----------
        // Most clue tests use FakeClue: it returns the status it was given,
        // so the tests check only SolutionChecker, not the rules of real clues.

        [Test]
        public void Check_Clues_StatusesInOrderOfClues()
        {
            // Arrange
            LevelData level = new LevelBuilder(3, 3)
                .WithBackgroundRoom(1)
                .WithClue(new FakeClue(1, "clue.a", ClueStatus.Satisfied))
                .WithClue(new FakeClue(2, "clue.b", ClueStatus.Unknown))
                .WithClue(new FakeClue(3, "clue.c", ClueStatus.Violated))
                .Build();
            PlacementState state = new PlacementState(level);

            // Act
            SolutionCheckResult result = SolutionChecker.Check(level, state);

            // Assert
            CollectionAssert.AreEqual(
                new[] { ClueStatus.Satisfied, ClueStatus.Unknown, ClueStatus.Violated },
                result.ClueStatuses);
        }

        [Test]
        public void Check_NoClues_NoStatuses()
        {
            // Arrange
            // WithoutDefaultClues: LevelBuilder adds an always-true clue for every
            // suspect, and here we need a level with no clues at all.
            LevelData level = new LevelBuilder(3, 3)
                .WithBackgroundRoom(1)
                .WithCharacters(TestCharacters.CreateMany(1, 2, 3))
                .WithoutDefaultClues()
                .Build();
            PlacementState state = new PlacementState(level);

            // Act
            SolutionCheckResult result = SolutionChecker.Check(level, state);

            // Assert
            Assert.AreEqual(0, result.ClueStatuses.Count);
        }

        [Test]
        public void Check_ViolatedClue_ReturnsClueViolated()
        {
            // Arrange
            LevelData level = new LevelBuilder(3, 3)
                .WithBackgroundRoom(1)
                .WithClue(new FakeClue(2, "clue.a", ClueStatus.Violated))
                .Build();
            PlacementState state = new PlacementState(level);

            // Act
            SolutionCheckResult result = SolutionChecker.Check(level, state);

            // Assert
            Assert.AreEqual(1, result.Violations.Count);
            SolutionViolation violation = result.Violations[0];
            Assert.AreEqual(SolutionViolationCode.ClueViolated, violation.Code);
            Assert.AreEqual(0, violation.ClueIndex);
            CollectionAssert.AreEqual(new[] { 2 }, violation.CharacterIds);
        }

        [Test]
        public void Check_SecondClueViolated_ViolationHasIndexOne()
        {
            // Arrange
            // Catches "the index is always 0" and "the index starts from 1".
            LevelData level = new LevelBuilder(3, 3)
                .WithBackgroundRoom(1)
                .WithClue(new FakeClue(1, "clue.a", ClueStatus.Satisfied))
                .WithClue(new FakeClue(3, "clue.b", ClueStatus.Violated))
                .Build();
            PlacementState state = new PlacementState(level);

            // Act
            SolutionCheckResult result = SolutionChecker.Check(level, state);

            // Assert
            Assert.AreEqual(1, result.Violations.Count);
            Assert.AreEqual(1, result.Violations[0].ClueIndex);
            CollectionAssert.AreEqual(new[] { 3 }, result.Violations[0].CharacterIds);
        }

        [Test]
        public void Check_SatisfiedAndUnknownClues_NoViolations()
        {
            // Arrange
            // Unknown is not a violation: the character may still be in the hand.
            LevelData level = new LevelBuilder(3, 3)
                .WithBackgroundRoom(1)
                .WithClue(new FakeClue(1, "clue.a", ClueStatus.Satisfied))
                .WithClue(new FakeClue(2, "clue.b", ClueStatus.Unknown))
                .Build();
            PlacementState state = new PlacementState(level);

            // Act
            SolutionCheckResult result = SolutionChecker.Check(level, state);

            // Assert
            Assert.AreEqual(0, result.Violations.Count);
        }

        [Test]
        public void Check_TwoViolatedClues_EvaluatesAllAndReturnsBoth()
        {
            // Arrange
            // The result is always full: the checker does not stop at the first false clue.
            FakeClue first = new FakeClue(1, "clue.a", ClueStatus.Violated);
            FakeClue second = new FakeClue(2, "clue.b", ClueStatus.Violated);
            LevelData level = new LevelBuilder(3, 3)
                .WithBackgroundRoom(1)
                .WithClue(first)
                .WithClue(second)
                .Build();
            PlacementState state = new PlacementState(level);

            // Act
            SolutionCheckResult result = SolutionChecker.Check(level, state);

            // Assert
            Assert.IsTrue(first.WasEvaluated);
            Assert.IsTrue(second.WasEvaluated);
            Assert.AreEqual(2, result.Violations.Count);
            Assert.AreEqual(0, result.Violations[0].ClueIndex);
            Assert.AreEqual(1, result.Violations[1].ClueIndex);
        }

        [Test]
        public void Check_RowConflictAndViolatedClue_RowComesFirst()
        {
            // Arrange
            // y = 0  1 2 .
            LevelData level = new LevelBuilder(3, 3)
                .WithBackgroundRoom(1)
                .WithClue(new FakeClue(3, "clue.a", ClueStatus.Violated))
                .Build();
            PlacementState state = new PlacementState(level);
            state.Place(1, new GridPosition(0, 0));
            state.Place(2, new GridPosition(1, 0));

            // Act
            SolutionCheckResult result = SolutionChecker.Check(level, state);

            // Assert
            Assert.AreEqual(2, result.Violations.Count);
            Assert.AreEqual(SolutionViolationCode.RowConflict, result.Violations[0].Code);
            Assert.AreEqual(SolutionViolationCode.ClueViolated, result.Violations[1].Code);
        }

        // ---------- Clues: a real clue ----------
        // These tests use a real InRoomClue, so they check that the checker gives
        // the real positions to the clue. Map (y = 0 at the bottom):
        //     y=2   K L L
        //     y=1   K L L
        //     y=0   K L L
        //          x=0 1 2
        // K = kitchen (room 2), L = living room (room 1).

        [Test]
        public void Check_InRoomClueCharacterInOtherRoom_ReturnsViolated()
        {
            // Arrange
            // Character 2 must be in the kitchen, but stands in the living room.
            LevelData level = CreateKitchenLevel();
            PlacementState state = new PlacementState(level);
            state.Place(2, new GridPosition(1, 1));

            // Act
            SolutionCheckResult result = SolutionChecker.Check(level, state);

            // Assert
            Assert.AreEqual(ClueStatus.Violated, result.ClueStatuses[0]);
            Assert.AreEqual(1, result.Violations.Count);
            Assert.AreEqual(SolutionViolationCode.ClueViolated, result.Violations[0].Code);
            CollectionAssert.AreEqual(new[] { 2 }, result.Violations[0].CharacterIds);
        }

        [Test]
        public void Check_InRoomClueCharacterInThatRoom_ReturnsSatisfied()
        {
            // Arrange
            LevelData level = CreateKitchenLevel();
            PlacementState state = new PlacementState(level);
            state.Place(2, new GridPosition(0, 1));

            // Act
            SolutionCheckResult result = SolutionChecker.Check(level, state);

            // Assert
            Assert.AreEqual(ClueStatus.Satisfied, result.ClueStatuses[0]);
            Assert.AreEqual(0, result.Violations.Count);
        }

        [Test]
        public void Check_InRoomClueCharacterInHand_ReturnsUnknown()
        {
            // Arrange
            LevelData level = CreateKitchenLevel();
            PlacementState state = new PlacementState(level);

            // Act
            SolutionCheckResult result = SolutionChecker.Check(level, state);

            // Assert
            Assert.AreEqual(ClueStatus.Unknown, result.ClueStatuses[0]);
            Assert.AreEqual(0, result.Violations.Count);
        }

        // ---------- Victim's room ----------
        // These tests use a 4x4 map (y = 0 at the bottom):
        //     y=3   K K L L
        //     y=2   K K L L
        //     y=1   K K L L
        //     y=0   K K L L
        //          x=0 1 2 3
        // K = kitchen (room 2), L = living room (room 1).
        // Characters 1..4, character 1 is the victim (the default of LevelBuilder).
        // Some placements also have row or column conflicts, so the tests look for
        // the victim's violation by its code, not by its index.

        [Test]
        public void Check_NobodyPlaced_VictimRoomUnknown()
        {
            // Arrange
            LevelData level = CreateVictimLevel();
            PlacementState state = new PlacementState(level);

            // Act
            SolutionCheckResult result = SolutionChecker.Check(level, state);

            // Assert
            Assert.AreEqual(ClueStatus.Unknown, result.VictimRoomStatus);
        }

        [Test]
        public void Check_VictimInHand_VictimRoomUnknown()
        {
            // Arrange
            // Three others in the kitchen, but without the victim the rule says nothing.
            LevelData level = CreateVictimLevel();
            PlacementState state = new PlacementState(level);
            state.Place(2, new GridPosition(0, 0));
            state.Place(3, new GridPosition(1, 1));
            state.Place(4, new GridPosition(0, 2));

            // Act
            SolutionCheckResult result = SolutionChecker.Check(level, state);

            // Assert
            Assert.AreEqual(ClueStatus.Unknown, result.VictimRoomStatus);
            Assert.IsNull(FindViolation(result, SolutionViolationCode.TooManyInVictimRoom));
        }

        [Test]
        public void Check_VictimWithOneOtherSomebodyInHand_VictimRoomUnknown()
        {
            // Arrange
            // Two in the kitchen is right now, but 3 and 4 can still come.
            LevelData level = CreateVictimLevel();
            PlacementState state = new PlacementState(level);
            state.Place(1, new GridPosition(0, 0));
            state.Place(2, new GridPosition(1, 1));

            // Act
            SolutionCheckResult result = SolutionChecker.Check(level, state);

            // Assert
            Assert.AreEqual(ClueStatus.Unknown, result.VictimRoomStatus);
        }

        [Test]
        public void Check_VictimWithOneOtherEverybodyPlaced_VictimRoomSatisfied()
        {
            // Arrange
            // y=3   . . . 4
            // y=2   . . 3 .
            // y=1   . 2 . .
            // y=0   1 . . .
            LevelData level = CreateVictimLevel();
            PlacementState state = new PlacementState(level);
            state.Place(1, new GridPosition(0, 0));
            state.Place(2, new GridPosition(1, 1));
            state.Place(3, new GridPosition(2, 2));
            state.Place(4, new GridPosition(3, 3));

            // Act
            SolutionCheckResult result = SolutionChecker.Check(level, state);

            // Assert
            Assert.AreEqual(ClueStatus.Satisfied, result.VictimRoomStatus);
            Assert.AreEqual(0, result.Violations.Count);
        }

        [Test]
        public void Check_ThreeInVictimRoom_ReturnsTooManyInVictimRoom()
        {
            // Arrange
            // Character 4 is still in the hand, but "too many" is final at once:
            // characters only come from the hand, nobody leaves the room.
            LevelData level = CreateVictimLevel();
            PlacementState state = new PlacementState(level);
            state.Place(1, new GridPosition(0, 0));
            state.Place(2, new GridPosition(1, 1));
            state.Place(3, new GridPosition(0, 2));

            // Act
            SolutionCheckResult result = SolutionChecker.Check(level, state);

            // Assert
            Assert.AreEqual(ClueStatus.Violated, result.VictimRoomStatus);
            SolutionViolation violation = FindViolation(result, SolutionViolationCode.TooManyInVictimRoom);
            Assert.IsNotNull(violation);
            Assert.AreEqual(Kitchen, violation.RoomId);
            CollectionAssert.AreEqual(new[] { 1, 2, 3 }, violation.CharacterIds);
        }

        [Test]
        public void Check_VictimAloneEverybodyPlaced_ReturnsVictimAlone()
        {
            // Arrange
            // Nobody can come to the kitchen anymore.
            LevelData level = CreateVictimLevel();
            PlacementState state = new PlacementState(level);
            state.Place(1, new GridPosition(0, 0));
            state.Place(2, new GridPosition(2, 1));
            state.Place(3, new GridPosition(3, 2));
            state.Place(4, new GridPosition(2, 3));

            // Act
            SolutionCheckResult result = SolutionChecker.Check(level, state);

            // Assert
            Assert.AreEqual(ClueStatus.Violated, result.VictimRoomStatus);
            SolutionViolation violation = FindViolation(result, SolutionViolationCode.VictimAlone);
            Assert.IsNotNull(violation);
            Assert.AreEqual(Kitchen, violation.RoomId);
            CollectionAssert.AreEqual(new[] { 1 }, violation.CharacterIds);
        }

        [Test]
        public void Check_VictimAloneSomebodyInHand_VictimRoomUnknown()
        {
            // Arrange
            // Character 4 is in the hand and can still come to the kitchen.
            LevelData level = CreateVictimLevel();
            PlacementState state = new PlacementState(level);
            state.Place(1, new GridPosition(0, 0));
            state.Place(2, new GridPosition(2, 1));
            state.Place(3, new GridPosition(3, 2));

            // Act
            SolutionCheckResult result = SolutionChecker.Check(level, state);

            // Assert
            Assert.AreEqual(ClueStatus.Unknown, result.VictimRoomStatus);
            Assert.IsNull(FindViolation(result, SolutionViolationCode.VictimAlone));
        }

        [Test]
        public void Check_CharacterOnBlockedCellInVictimRoom_IsCounted()
        {
            // Arrange
            // A table at (1, 2) in the kitchen. PlacementState does not check Blocked
            // (PlacementService does), so we can put character 3 on it here.
            // It still stands in the kitchen, like LevelValidator counts it.
            LevelData level = new LevelBuilder(4, 4)
                .WithRoom(Kitchen, (0, 0), (0, 1), (0, 2), (0, 3), (1, 0), (1, 1), (1, 3))
                .WithBlockedCell(Kitchen, (1, 2))
                .WithBackgroundRoom(LivingRoom)
                .Build();
            PlacementState state = new PlacementState(level);
            state.Place(1, new GridPosition(0, 0));
            state.Place(2, new GridPosition(1, 1));
            state.Place(3, new GridPosition(1, 2));

            // Act
            SolutionCheckResult result = SolutionChecker.Check(level, state);

            // Assert
            Assert.AreEqual(ClueStatus.Violated, result.VictimRoomStatus);
            Assert.IsNotNull(FindViolation(result, SolutionViolationCode.TooManyInVictimRoom));
        }

        [Test]
        public void Check_LevelWithoutVictim_VictimRoomUnknown()
        {
            // Arrange
            // A level mistake (LevelValidator reports it), so the checker must not throw.
            LevelData level = new LevelBuilder(4, 4)
                .WithBackgroundRoom(LivingRoom)
                .WithCharacters(TestCharacters.CreateMany(1, 2, 3, 4))
                .Build();
            PlacementState state = new PlacementState(level);
            state.Place(1, new GridPosition(0, 0));
            state.Place(2, new GridPosition(1, 1));
            state.Place(3, new GridPosition(2, 2));
            state.Place(4, new GridPosition(3, 3));

            // Act
            SolutionCheckResult result = SolutionChecker.Check(level, state);

            // Assert
            Assert.AreEqual(ClueStatus.Unknown, result.VictimRoomStatus);
            Assert.AreEqual(0, result.Violations.Count);
        }

        [Test]
        public void Check_VictimOnCellWithoutRoom_VictimRoomViolatedAndDoesNotThrow()
        {
            // Arrange
            // A broken level: (0, 0) has no room, and the victim stands there.
            // The victim is in no room, so it can not be "alone with the killer in a room".
            // Broken data never makes a rule true, and the checker must not throw.
            // Character 2 stands on another cell without a room: "both in no room"
            // must not look like "the same room" (0 == 0).
            LevelData level = new LevelBuilder(4, 4)
                .WithRoom(GridCell.NoRoom, (0, 0), (1, 1))
                .WithBackgroundRoom(LivingRoom)
                .Build();
            PlacementState state = new PlacementState(level);
            state.Place(1, new GridPosition(0, 0));
            state.Place(2, new GridPosition(1, 1));
            state.Place(3, new GridPosition(2, 2));
            state.Place(4, new GridPosition(3, 3));

            // Act
            SolutionCheckResult result = SolutionChecker.Check(level, state);

            // Assert
            Assert.AreEqual(ClueStatus.Violated, result.VictimRoomStatus);
            Assert.IsFalse(result.IsSolved);
        }

        [Test]
        public void Check_ViolatedClueAndTooManyInVictimRoom_ClueComesFirst()
        {
            // Arrange
            LevelData level = new LevelBuilder(4, 4)
                .WithRoom(Kitchen, (0, 0), (0, 1), (0, 2), (0, 3), (1, 0), (1, 1), (1, 2), (1, 3))
                .WithBackgroundRoom(LivingRoom)
                .WithClue(new FakeClue(4, "clue.a", ClueStatus.Violated))
                .Build();
            PlacementState state = new PlacementState(level);
            state.Place(1, new GridPosition(0, 0));
            state.Place(2, new GridPosition(1, 1));
            state.Place(3, new GridPosition(0, 2));

            // Act
            SolutionCheckResult result = SolutionChecker.Check(level, state);

            // Assert
            // The victim's room is the last rule, so its violation is the last one.
            int last = result.Violations.Count - 1;
            Assert.AreEqual(SolutionViolationCode.TooManyInVictimRoom, result.Violations[last].Code);
            Assert.AreEqual(SolutionViolationCode.ClueViolated, result.Violations[last - 1].Code);
        }

        // ---------- IsSolved ----------
        // The rule itself is tested in SolutionCheckResultTests.
        // These tests check that SolutionChecker gives the right data to the result.

        [Test]
        public void Check_CorrectFullPlacement_IsSolved()
        {
            // Arrange
            // The 4x4 victim map. Victim 1 and character 2 in the kitchen,
            // 3 and 4 in the living room, every row and column has one character.
            // y=3   . . . 4
            // y=2   . . 3 .
            // y=1   . 2 . .
            // y=0   1 . . .
            LevelData level = CreateVictimLevel();
            PlacementState state = CreateCorrectPlacement(level);

            // Act
            SolutionCheckResult result = SolutionChecker.Check(level, state);

            // Assert
            Assert.IsTrue(result.AllCharactersPlaced);
            Assert.IsTrue(result.IsSolved);
        }

        [Test]
        public void Check_OneCharacterInHand_NotSolved()
        {
            // Arrange
            LevelData level = CreateVictimLevel();
            PlacementState state = CreateCorrectPlacement(level);
            state.ReturnToHand(4);

            // Act
            SolutionCheckResult result = SolutionChecker.Check(level, state);

            // Assert
            Assert.IsFalse(result.AllCharactersPlaced);
            Assert.IsFalse(result.IsSolved);
        }

        [Test]
        public void Check_CharacterOutsideGrid_NotAllPlaced()
        {
            // Arrange
            // Outside the grid is not "on the grid", so it can not count as placed.
            LevelData level = CreateVictimLevel();
            PlacementState state = CreateCorrectPlacement(level);
            state.Place(4, new GridPosition(9, 9));

            // Act
            SolutionCheckResult result = SolutionChecker.Check(level, state);

            // Assert
            Assert.IsFalse(result.AllCharactersPlaced);
            Assert.IsFalse(result.IsSolved);
        }

        [Test]
        public void Check_CorrectFullPlacementWithUnknownClue_NotSolved()
        {
            // Arrange
            // Everybody is placed and nothing is broken, but one clue still says Unknown
            // (a bug in the clue). The safe answer is "not solved".
            LevelData level = new LevelBuilder(4, 4)
                .WithRoom(Kitchen, (0, 0), (0, 1), (0, 2), (0, 3), (1, 0), (1, 1), (1, 2), (1, 3))
                .WithBackgroundRoom(LivingRoom)
                .WithClue(new FakeClue(2, "clue.a", ClueStatus.Satisfied))
                .WithClue(new FakeClue(3, "clue.b", ClueStatus.Unknown))
                .Build();
            PlacementState state = CreateCorrectPlacement(level);

            // Act
            SolutionCheckResult result = SolutionChecker.Check(level, state);

            // Assert
            Assert.AreEqual(0, result.Violations.Count);
            Assert.IsFalse(result.IsSolved);
        }

        [Test]
        public void Check_FullPlacementWithoutVictim_NotSolved()
        {
            // Arrange
            // A level without a victim (a level mistake): no violations,
            // but the victim's rule is Unknown, so the level must not count as solved.
            LevelData level = new LevelBuilder(4, 4)
                .WithBackgroundRoom(LivingRoom)
                .WithCharacters(TestCharacters.CreateMany(1, 2, 3, 4))
                .Build();
            PlacementState state = CreateCorrectPlacement(level);

            // Act
            SolutionCheckResult result = SolutionChecker.Check(level, state);

            // Assert
            Assert.AreEqual(0, result.Violations.Count);
            Assert.IsFalse(result.IsSolved);
        }

        // ---------- Helpers ----------
        // A 3x3 level with one room and characters 1, 2, 3, all suspects.
        // No victim on purpose: with one room, everybody placed is in the victim's room,
        // and the victim's rule would add violations to tests about rows and columns.
        private static LevelData CreateLevel()
        {
            return new LevelBuilder(3, 3)
                .WithBackgroundRoom(1)
                .WithCharacters(TestCharacters.CreateMany(1, 2, 3))
                .Build();
        }

        // The 4x4 map from the "Victim's room" comment: the kitchen is x = 0 and x = 1.
        private static LevelData CreateVictimLevel()
        {
            return new LevelBuilder(4, 4)
                .WithRoom(Kitchen, (0, 0), (0, 1), (0, 2), (0, 3), (1, 0), (1, 1), (1, 2), (1, 3))
                .WithBackgroundRoom(LivingRoom)
                .Build();
        }

        // The correct placement for the 4x4 victim map (see Check_CorrectFullPlacement_IsSolved).
        private static PlacementState CreateCorrectPlacement(LevelData level)
        {
            PlacementState state = new PlacementState(level);
            state.Place(1, new GridPosition(0, 0));
            state.Place(2, new GridPosition(1, 1));
            state.Place(3, new GridPosition(2, 2));
            state.Place(4, new GridPosition(3, 3));
            return state;
        }

        // The first violation with this code, or null if there is none.
        private static SolutionViolation FindViolation(SolutionCheckResult result, SolutionViolationCode code)
        {
            foreach (SolutionViolation violation in result.Violations)
            {
                if (violation.Code == code)
                    return violation;
            }

            return null;
        }

        // The 3x3 kitchen map from the "a real clue" comment, with one clue:
        // "character 2 was in the kitchen".
        private static LevelData CreateKitchenLevel()
        {
            return new LevelBuilder(3, 3)
                .WithRoom(Kitchen, (0, 0), (0, 1), (0, 2))
                .WithBackgroundRoom(LivingRoom)
                .WithClue(new InRoomClue(2, "clue.kitchen", Kitchen))
                .Build();
        }
    }
}
