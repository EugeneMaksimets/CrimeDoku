using System;
using Crimedoku.Domain.Clues;
using Crimedoku.Domain.Grid;
using Crimedoku.Domain.Level;
using Crimedoku.Domain.Placement;
using Crimedoku.Tests.Domain.TestUtils;
using NUnit.Framework;

namespace Crimedoku.Tests.Domain.Clues
{
    /// <summary>
    /// Tests for NotSameRoomAsClue: "the character was NOT in the same room as another character".
    /// Most tests use the map below. Row y = 0 is at the bottom (south).
    ///
    ///     y=2   T L L
    ///     y=1   K L L
    ///     y=0   K L L
    ///          x=0 1 2
    ///
    /// K = kitchen (room 2), L = living room (room 1), T = a table (Blocked) in the kitchen.
    /// Characters come from LevelBuilder: ids 1, 2, 3, character 1 is the victim.
    /// The clue is "character 2 was not in the same room as character 3".
    /// A character missing from the solution is "in the hand".
    /// </summary>
    [TestFixture]
    public class NotSameRoomAsClueTests
    {
        private const int Kitchen = 2;
        private const int LivingRoom = 1;

        // ---------- Construction ----------

        [Test]
        public void Constructor_ValidValues_StoresAllValues()
        {
            // Act
            NotSameRoomAsClue clue = new NotSameRoomAsClue(2, "clue.not_with_boris", 3);

            // Assert
            Assert.AreEqual(2, clue.CharacterId);
            Assert.AreEqual("clue.not_with_boris", clue.TextKey);
            Assert.AreEqual(3, clue.OtherCharacterId);
        }

        [TestCase(0)]
        [TestCase(-1)]
        public void Constructor_ZeroOrNegativeOtherId_ThrowsArgumentOutOfRangeException(int otherCharacterId)
        {
            // Act
            var exception = Assert.Throws<ArgumentOutOfRangeException>(
                () => new NotSameRoomAsClue(2, "clue.not_with_boris", otherCharacterId));

            // Assert
            Assert.AreEqual("otherCharacterId", exception.ParamName);
        }

        [Test]
        public void Constructor_OtherIdIsCharacterItself_ThrowsArgumentException()
        {
            // "Not in one room with myself" is a bug in the code: we can see it without the level.
            // ArgumentException, not ArgumentOutOfRangeException: 2 is a normal id,
            // the problem is that it is the same as characterId.

            // Act
            var exception = Assert.Throws<ArgumentException>(
                () => new NotSameRoomAsClue(2, "clue.not_with_boris", 2));

            // Assert
            Assert.AreEqual("otherCharacterId", exception.ParamName);
        }

        // ---------- The hand ----------

        [Test]
        public void Evaluate_CharacterInHand_ReturnsUnknown()
        {
            // Arrange
            LevelData level = CreateLevel((3, 0, 0), (1, 1, 1));

            // Act
            ClueStatus status = CreateClue().Evaluate(level, level.Solution);

            // Assert
            Assert.AreEqual(ClueStatus.Unknown, status);
        }

        [Test]
        public void Evaluate_OtherCharacterInHand_ReturnsUnknown()
        {
            // Arrange
            // Character 2 is placed, character 3 can still come into the kitchen or not.
            LevelData level = CreateLevel((2, 0, 0), (1, 1, 1));

            // Act
            ClueStatus status = CreateClue().Evaluate(level, level.Solution);

            // Assert
            Assert.AreEqual(ClueStatus.Unknown, status);
        }

        [Test]
        public void Evaluate_BothInHand_ReturnsUnknown()
        {
            // Arrange
            LevelData level = CreateLevel((1, 1, 1));

            // Act
            ClueStatus status = CreateClue().Evaluate(level, level.Solution);

            // Assert
            Assert.AreEqual(ClueStatus.Unknown, status);
        }

        [Test]
        public void Evaluate_OtherCharacterNotInLevel_ReturnsUnknownAndDoesNotThrow()
        {
            // Arrange
            // Character 99 does not exist (a mistake of the level designer, LevelValidator reports it).
            LevelData level = CreateLevel((2, 0, 0), (1, 1, 1), (3, 2, 2));
            NotSameRoomAsClue clue = new NotSameRoomAsClue(2, "clue.not_with_nobody", 99);

            // Act
            ClueStatus status = clue.Evaluate(level, level.Solution);

            // Assert
            Assert.AreEqual(ClueStatus.Unknown, status);
        }

        // ---------- Both placed ----------

        [Test]
        public void Evaluate_SameRoom_ReturnsViolated()
        {
            // Arrange
            LevelData level = CreateLevel((2, 0, 0), (3, 0, 1), (1, 1, 1));

            // Act
            ClueStatus status = CreateClue().Evaluate(level, level.Solution);

            // Assert
            Assert.AreEqual(ClueStatus.Violated, status);
        }

        [Test]
        public void Evaluate_DifferentRoomsAndSomebodyInHand_ReturnsSatisfied()
        {
            // Arrange
            // Character 1 is in the hand, but it can not move characters 2 and 3: the answer is final.
            LevelData level = CreateLevel((2, 0, 0), (3, 1, 1));

            // Act
            ClueStatus status = CreateClue().Evaluate(level, level.Solution);

            // Assert
            Assert.AreEqual(ClueStatus.Satisfied, status);
        }

        [Test]
        public void Evaluate_NeighboursBehindWall_ReturnsSatisfied()
        {
            // Arrange
            // (0, 0) is in the kitchen, (1, 0) is in the living room: next to each other,
            // but not in one room. Catches "next to each other" bugs.
            LevelData level = CreateLevel((2, 0, 0), (3, 1, 0), (1, 2, 2));

            // Act
            ClueStatus status = CreateClue().Evaluate(level, level.Solution);

            // Assert
            Assert.AreEqual(ClueStatus.Satisfied, status);
        }

        [Test]
        public void Evaluate_ThirdPersonInSameRoom_ReturnsViolated()
        {
            // Arrange
            // The victim is in the kitchen too. The clue is only about 2 and 3, and they are in one room.
            LevelData level = CreateLevel((2, 0, 0), (3, 0, 1), (1, 0, 2));

            // Act
            ClueStatus status = CreateClue().Evaluate(level, level.Solution);

            // Assert
            Assert.AreEqual(ClueStatus.Violated, status);
        }

        [Test]
        public void Evaluate_OtherCharacterOnTableInSameRoom_ReturnsViolated()
        {
            // Arrange
            // Only a broken Solution can put a character on a table. The table is in the kitchen.
            LevelData level = CreateLevel((2, 0, 0), (3, 0, 2), (1, 1, 1));

            // Act
            ClueStatus status = CreateClue().Evaluate(level, level.Solution);

            // Assert
            Assert.AreEqual(ClueStatus.Violated, status);
        }

        // ---------- Broken data ----------

        [TestCase(5, 5)]
        [TestCase(-1, 0)]
        [TestCase(0, 3)]
        public void Evaluate_CharacterOutsideGrid_ReturnsViolatedAndDoesNotThrow(int x, int y)
        {
            // Arrange
            LevelData level = CreateLevel((2, x, y), (3, 0, 0), (1, 1, 1));

            // Act
            ClueStatus status = CreateClue().Evaluate(level, level.Solution);

            // Assert
            Assert.AreEqual(ClueStatus.Violated, status);
        }

        [TestCase(5, 5)]
        [TestCase(-1, 0)]
        [TestCase(0, 3)]
        public void Evaluate_OtherCharacterOutsideGrid_ReturnsViolatedAndDoesNotThrow(int x, int y)
        {
            // Arrange
            LevelData level = CreateLevel((2, 0, 0), (3, x, y), (1, 1, 1));

            // Act
            ClueStatus status = CreateClue().Evaluate(level, level.Solution);

            // Assert
            Assert.AreEqual(ClueStatus.Violated, status);
        }

        [Test]
        public void Evaluate_BothOnCellsWithoutRoom_ReturnsViolated()
        {
            // Arrange
            // No background room: every cell except the kitchen (0, 0) has no room (a broken level).
            // Both cells have RoomId 0. It is broken data, so the answer is Violated.
            LevelData level = new LevelBuilder(3, 3)
                .WithRoom(Kitchen, (0, 0))
                .WithSolution((2, 1, 1), (3, 2, 2), (1, 0, 0))
                .Build();

            // Act
            ClueStatus status = CreateClue().Evaluate(level, level.Solution);

            // Assert
            Assert.AreEqual(ClueStatus.Violated, status);
        }

        [TestCase(1, 1, 0, 0)]
        [TestCase(0, 0, 1, 1)]
        public void Evaluate_OneOnCellWithoutRoom_ReturnsViolated(int x2, int y2, int x3, int y3)
        {
            // Arrange
            // The most important broken-data test for this clue: (0, 0) is the kitchen,
            // (1, 1) has no room. 2 != 0, so without the HasRoom check
            // the answer would be Satisfied. Both orders: the check is for both characters.
            LevelData level = new LevelBuilder(3, 3)
                .WithRoom(Kitchen, (0, 0))
                .WithSolution((2, x2, y2), (3, x3, y3), (1, 2, 2))
                .Build();

            // Act
            ClueStatus status = CreateClue().Evaluate(level, level.Solution);

            // Assert
            Assert.AreEqual(ClueStatus.Violated, status);
        }

        // ---------- With PlacementState ----------

        // The solution is different on purpose: the clue must read the positions it gets.

        [Test]
        public void Evaluate_PlayerPutBothInSameRoom_ReturnsViolated()
        {
            // Arrange
            LevelData level = CreateLevel((2, 0, 0), (3, 1, 1), (1, 2, 2));
            PlacementState placement = new PlacementState(level);
            placement.Place(2, new GridPosition(1, 1));
            placement.Place(3, new GridPosition(2, 0));

            // Act
            ClueStatus status = CreateClue().Evaluate(level, placement);

            // Assert
            Assert.AreEqual(ClueStatus.Violated, status);
        }

        [Test]
        public void Evaluate_PlayerPutBothInDifferentRooms_ReturnsSatisfied()
        {
            // Arrange
            LevelData level = CreateLevel((2, 0, 0), (3, 0, 1), (1, 2, 2));
            PlacementState placement = new PlacementState(level);
            placement.Place(2, new GridPosition(0, 0));
            placement.Place(3, new GridPosition(2, 2));

            // Act
            ClueStatus status = CreateClue().Evaluate(level, placement);

            // Assert
            Assert.AreEqual(ClueStatus.Satisfied, status);
        }

        // ---------- Helpers ----------

        // The clue of these tests: character 2 was not in the same room as character 3.
        private static NotSameRoomAsClue CreateClue()
        {
            return new NotSameRoomAsClue(2, "clue.not_with_boris", 3);
        }

        // The map from the summary at the top.
        private static LevelData CreateLevel(params (int characterId, int x, int y)[] solution)
        {
            return new LevelBuilder(3, 3)
                .WithRoom(Kitchen, (0, 0), (0, 1))
                .WithBlockedCell(Kitchen, (0, 2))
                .WithBackgroundRoom(LivingRoom)
                .WithSolution(solution)
                .Build();
        }
    }
}
