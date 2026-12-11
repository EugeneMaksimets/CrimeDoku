using Crimedoku.Domain.Clues;
using Crimedoku.Domain.Grid;
using Crimedoku.Domain.Level;
using Crimedoku.Domain.Placement;
using Crimedoku.Tests.Domain.TestUtils;
using NUnit.Framework;

namespace Crimedoku.Tests.Domain.Clues
{
    /// <summary>
    /// Tests for AloneInRoomClue: "the character was alone in the room".
    /// Most tests use the map below. Row y = 0 is at the bottom (south).
    ///
    ///     y=2   T L L
    ///     y=1   K L L
    ///     y=0   K L L
    ///          x=0 1 2
    ///
    /// K = kitchen (room 2), L = living room (room 1), T = a table (Blocked) in the kitchen.
    /// Characters come from LevelBuilder: ids 1, 2, 3, character 1 is the victim.
    /// The clue is about character 2 (a suspect).
    /// A character missing from the solution is "in the hand".
    /// </summary>
    [TestFixture]
    public class AloneInRoomClueTests
    {
        private const int Kitchen = 2;
        private const int LivingRoom = 1;

        // ---------- Construction ----------

        [Test]
        public void Constructor_ValidValues_StoresAllValues()
        {
            // Act
            AloneInRoomClue clue = new AloneInRoomClue(3, "clue.alone");

            // Assert
            Assert.AreEqual(3, clue.CharacterId);
            Assert.AreEqual("clue.alone", clue.TextKey);
        }

        // ---------- Evaluate with Solution ----------

        [Test]
        public void Evaluate_CharacterNotInSolution_ReturnsUnknown()
        {
            // Arrange
            LevelData level = CreateLevel((1, 1, 1), (3, 2, 2));

            // Act
            ClueStatus status = CreateClue().Evaluate(level, level.Solution);

            // Assert
            Assert.AreEqual(ClueStatus.Unknown, status);
        }

        [Test]
        public void Evaluate_AloneAndEverybodyPlaced_ReturnsSatisfied()
        {
            // Arrange
            LevelData level = CreateLevel((2, 0, 0), (1, 1, 1), (3, 2, 2));

            // Act
            ClueStatus status = CreateClue().Evaluate(level, level.Solution);

            // Assert
            Assert.AreEqual(ClueStatus.Satisfied, status);
        }

        [Test]
        public void Evaluate_AloneButSomebodyInHand_ReturnsUnknown()
        {
            // Arrange
            // Character 3 is in the hand: it can still come into the kitchen.
            LevelData level = CreateLevel((2, 0, 0), (1, 1, 1));

            // Act
            ClueStatus status = CreateClue().Evaluate(level, level.Solution);

            // Assert
            Assert.AreEqual(ClueStatus.Unknown, status);
        }

        [Test]
        public void Evaluate_SomebodyElseInRoomAndEverybodyPlaced_ReturnsViolated()
        {
            // Arrange
            LevelData level = CreateLevel((2, 0, 0), (3, 0, 1), (1, 1, 1));

            // Act
            ClueStatus status = CreateClue().Evaluate(level, level.Solution);

            // Assert
            Assert.AreEqual(ClueStatus.Violated, status);
        }

        [Test]
        public void Evaluate_SomebodyElseInRoomAndSomebodyInHand_ReturnsViolated()
        {
            // Arrange
            // Character 1 is in the hand, but character 3 is already in the kitchen.
            // Nobody can leave a room, so the answer is final now: the order of checks matters.
            LevelData level = CreateLevel((2, 0, 0), (3, 0, 1));

            // Act
            ClueStatus status = CreateClue().Evaluate(level, level.Solution);

            // Assert
            Assert.AreEqual(ClueStatus.Violated, status);
        }

        [Test]
        public void Evaluate_VictimInRoom_ReturnsViolated()
        {
            // Arrange
            // Character 1 is the victim. Alone with the victim is not alone.
            LevelData level = CreateLevel((2, 0, 0), (1, 0, 1), (3, 2, 2));

            // Act
            ClueStatus status = CreateClue().Evaluate(level, level.Solution);

            // Assert
            Assert.AreEqual(ClueStatus.Violated, status);
        }

        [Test]
        public void Evaluate_SomebodyBehindWall_ReturnsSatisfied()
        {
            // Arrange
            // Character 3 at (1, 0) is next to character 2, but in the living room.
            LevelData level = CreateLevel((2, 0, 0), (3, 1, 0), (1, 2, 2));

            // Act
            ClueStatus status = CreateClue().Evaluate(level, level.Solution);

            // Assert
            Assert.AreEqual(ClueStatus.Satisfied, status);
        }

        [Test]
        public void Evaluate_AloneOnTable_ReturnsSatisfied()
        {
            // Arrange
            // Only a broken Solution can put a character on a table. The table is in
            // the kitchen, so the character is alone in the kitchen.
            LevelData level = CreateLevel((2, 0, 2), (1, 1, 1), (3, 2, 0));

            // Act
            ClueStatus status = CreateClue().Evaluate(level, level.Solution);

            // Assert
            Assert.AreEqual(ClueStatus.Satisfied, status);
        }

        [TestCase(5, 5)]
        [TestCase(-1, 0)]
        [TestCase(0, 3)]
        public void Evaluate_CharacterOutsideGrid_ReturnsViolatedAndDoesNotThrow(int x, int y)
        {
            // Arrange
            // Only a Solution can have such a cell: a mistake of the level designer.
            LevelData level = CreateLevel((2, x, y), (1, 1, 1), (3, 2, 2));

            // Act
            ClueStatus status = CreateClue().Evaluate(level, level.Solution);

            // Assert
            Assert.AreEqual(ClueStatus.Violated, status);
        }

        [Test]
        public void Evaluate_CharacterOnCellWithoutRoom_ReturnsViolatedAndDoesNotThrow()
        {
            // Arrange
            // No background room: every cell except the kitchen (0, 0) has no room (a broken level).
            // Alone on such a cell, but broken data never makes a clue true.
            LevelData level = new LevelBuilder(3, 3)
                .WithRoom(Kitchen, (0, 0))
                .WithSolution((2, 1, 1), (1, 0, 0), (3, 2, 2))
                .Build();

            // Act
            ClueStatus status = CreateClue().Evaluate(level, level.Solution);

            // Assert
            Assert.AreEqual(ClueStatus.Violated, status);
        }

        [Test]
        public void Evaluate_OtherCharacterOutsideGrid_ReturnsSatisfied()
        {
            // Arrange
            // Character 3 is outside the grid: placed (not in the hand), but in no room.
            // So character 2 is alone, and nobody is left to come.
            LevelData level = CreateLevel((2, 0, 0), (3, 5, 5), (1, 1, 1));

            // Act
            ClueStatus status = CreateClue().Evaluate(level, level.Solution);

            // Assert
            Assert.AreEqual(ClueStatus.Satisfied, status);
        }

        // ---------- Evaluate with PlacementState ----------

        // The solution is different on purpose: the clue must read the positions it gets.

        [Test]
        public void Evaluate_PlayerPutSecondCharacterInRoom_ReturnsViolated()
        {
            // Arrange
            // Character 1 is still in the hand, but character 3 is already in the kitchen.
            LevelData level = CreateLevel((2, 0, 0), (1, 1, 1), (3, 2, 2));
            PlacementState placement = new PlacementState(level);
            placement.Place(2, new GridPosition(0, 0));
            placement.Place(3, new GridPosition(0, 1));

            // Act
            ClueStatus status = CreateClue().Evaluate(level, placement);

            // Assert
            Assert.AreEqual(ClueStatus.Violated, status);
        }

        [Test]
        public void Evaluate_PlayerPutOnlyThisCharacter_ReturnsUnknown()
        {
            // Arrange
            // The others are in the hand and can still come into the kitchen.
            LevelData level = CreateLevel((2, 0, 0), (1, 1, 1), (3, 2, 2));
            PlacementState placement = new PlacementState(level);
            placement.Place(2, new GridPosition(0, 0));

            // Act
            ClueStatus status = CreateClue().Evaluate(level, placement);

            // Assert
            Assert.AreEqual(ClueStatus.Unknown, status);
        }

        [Test]
        public void Evaluate_PlayerPlacedEverybodyAndCharacterAlone_ReturnsSatisfied()
        {
            // Arrange
            LevelData level = CreateLevel((2, 0, 0), (1, 1, 1), (3, 2, 2));
            PlacementState placement = new PlacementState(level);
            placement.Place(2, new GridPosition(0, 1));
            placement.Place(1, new GridPosition(1, 0));
            placement.Place(3, new GridPosition(2, 2));

            // Act
            ClueStatus status = CreateClue().Evaluate(level, placement);

            // Assert
            Assert.AreEqual(ClueStatus.Satisfied, status);
        }

        // ---------- Helpers ----------

        // The clue of these tests: character 2 was alone.
        private static AloneInRoomClue CreateClue()
        {
            return new AloneInRoomClue(2, "clue.alone");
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
