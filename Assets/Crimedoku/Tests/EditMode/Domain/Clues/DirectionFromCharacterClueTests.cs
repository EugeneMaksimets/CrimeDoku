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
    /// Tests for DirectionFromCharacterClue: "the character was south of Anna" and so on.
    /// Most tests use the map below. Row y = 0 is at the bottom (south), x grows to the east.
    ///
    ///     y=3   A A B B
    ///     y=2   A A B B
    ///     y=1   A A B B
    ///     y=0   A A B B
    ///          x=0 1 2 3
    ///
    /// A = room 1, B = room 2. The wall between them shows that rooms do not matter.
    /// Characters come from LevelBuilder: ids 1, 2, 3, 4, character 1 is the victim.
    /// The clue is "character 2 is [direction] of character 3".
    /// A character missing from the solution is "in the hand".
    /// </summary>
    [TestFixture]
    public class DirectionFromCharacterClueTests
    {
        private const int RoomA = 1;
        private const int RoomB = 2;

        // ---------- Construction ----------

        [Test]
        public void Constructor_ValidValues_StoresAllValues()
        {
            // Act
            DirectionFromCharacterClue clue = new DirectionFromCharacterClue(2, "clue.south_of_anna", 3, Direction.South);

            // Assert
            Assert.AreEqual(2, clue.CharacterId);
            Assert.AreEqual("clue.south_of_anna", clue.TextKey);
            Assert.AreEqual(3, clue.OtherCharacterId);
            Assert.AreEqual(Direction.South, clue.Direction);
        }

        [TestCase(0)]
        [TestCase(-1)]
        public void Constructor_ZeroOrNegativeOtherId_ThrowsArgumentOutOfRangeException(int otherCharacterId)
        {
            // Act
            var exception = Assert.Throws<ArgumentOutOfRangeException>(
                () => new DirectionFromCharacterClue(2, "clue.south", otherCharacterId, Direction.South));

            // Assert
            Assert.AreEqual("otherCharacterId", exception.ParamName);
        }

        [Test]
        public void Constructor_OtherIdIsCharacterItself_ThrowsArgumentException()
        {
            // Act
            var exception = Assert.Throws<ArgumentException>(
                () => new DirectionFromCharacterClue(2, "clue.south", 2, Direction.South));

            // Assert
            Assert.AreEqual("otherCharacterId", exception.ParamName);
        }

        [Test]
        public void Constructor_UnknownDirection_ThrowsArgumentOutOfRangeException()
        {
            // A cast lets any int become a Direction, for example from a broken level file.

            // Act
            var exception = Assert.Throws<ArgumentOutOfRangeException>(
                () => new DirectionFromCharacterClue(2, "clue.south", 3, (Direction)99));

            // Assert
            Assert.AreEqual("direction", exception.ParamName);
        }

        // ---------- The hand ----------

        [Test]
        public void Evaluate_CharacterInHand_ReturnsUnknown()
        {
            // Arrange
            LevelData level = CreateLevel((3, 1, 1));

            // Act
            ClueStatus status = CreateClue(Direction.South).Evaluate(level, level.Solution);

            // Assert
            Assert.AreEqual(ClueStatus.Unknown, status);
        }

        [Test]
        public void Evaluate_OtherCharacterInHand_ReturnsUnknown()
        {
            // Arrange
            LevelData level = CreateLevel((2, 1, 0));

            // Act
            ClueStatus status = CreateClue(Direction.South).Evaluate(level, level.Solution);

            // Assert
            Assert.AreEqual(ClueStatus.Unknown, status);
        }

        [Test]
        public void Evaluate_BothInHand_ReturnsUnknown()
        {
            // Arrange
            LevelData level = CreateLevel((1, 0, 0));

            // Act
            ClueStatus status = CreateClue(Direction.South).Evaluate(level, level.Solution);

            // Assert
            Assert.AreEqual(ClueStatus.Unknown, status);
        }

        // ---------- Directions ----------

        // Character 3 is always at (1, 1). Character 2 is one step to the given side.
        [TestCase(Direction.North, 1, 2)]
        [TestCase(Direction.South, 1, 0)]
        [TestCase(Direction.East, 2, 1)]
        [TestCase(Direction.West, 0, 1)]
        public void Evaluate_CharacterOnGivenSide_ReturnsSatisfied(Direction direction, int x, int y)
        {
            // Arrange
            LevelData level = CreateLevel((2, x, y), (3, 1, 1));

            // Act
            ClueStatus status = CreateClue(direction).Evaluate(level, level.Solution);

            // Assert
            Assert.AreEqual(ClueStatus.Satisfied, status);
        }

        // Character 3 is always at (1, 1). Character 2 is on the opposite side.
        [TestCase(Direction.North, 1, 0)]
        [TestCase(Direction.South, 1, 2)]
        [TestCase(Direction.East, 0, 1)]
        [TestCase(Direction.West, 2, 1)]
        public void Evaluate_CharacterOnOppositeSide_ReturnsViolated(Direction direction, int x, int y)
        {
            // Arrange
            LevelData level = CreateLevel((2, x, y), (3, 1, 1));

            // Act
            ClueStatus status = CreateClue(direction).Evaluate(level, level.Solution);

            // Assert
            Assert.AreEqual(ClueStatus.Violated, status);
        }

        // Character 3 is at (1, 1). Character 2 is in the same row (for North / South)
        // or the same column (for East / West). "Strictly north" is not true then.
        // In a correct solution this never happens, but the player can place it.
        [TestCase(Direction.North, 3, 1)]
        [TestCase(Direction.South, 3, 1)]
        [TestCase(Direction.East, 1, 3)]
        [TestCase(Direction.West, 1, 3)]
        public void Evaluate_SameRowOrColumn_ReturnsViolated(Direction direction, int x, int y)
        {
            // Arrange
            LevelData level = CreateLevel((2, x, y), (3, 1, 1));

            // Act
            ClueStatus status = CreateClue(direction).Evaluate(level, level.Solution);

            // Assert
            Assert.AreEqual(ClueStatus.Violated, status);
        }

        [Test]
        public void Evaluate_FarAway_ReturnsSatisfied()
        {
            // Arrange
            // "South of" means any row below, not only the next one (Game Concept).
            LevelData level = CreateLevel((2, 1, 0), (3, 1, 3));

            // Act
            ClueStatus status = CreateClue(Direction.South).Evaluate(level, level.Solution);

            // Assert
            Assert.AreEqual(ClueStatus.Satisfied, status);
        }

        [Test]
        public void Evaluate_OtherAxisDoesNotMatter_ReturnsSatisfied()
        {
            // Arrange
            // Character 2 at (3, 0) is far to the east, but "south of" looks only at Y.
            LevelData level = CreateLevel((2, 3, 0), (3, 0, 3));

            // Act
            ClueStatus status = CreateClue(Direction.South).Evaluate(level, level.Solution);

            // Assert
            Assert.AreEqual(ClueStatus.Satisfied, status);
        }

        [Test]
        public void Evaluate_DifferentRooms_DoNotMatter()
        {
            // Arrange
            // Character 2 is in room B, character 3 in room A. Only the coordinates matter.
            LevelData level = CreateLevel((2, 3, 1), (3, 0, 1));

            // Act
            ClueStatus status = CreateClue(Direction.East).Evaluate(level, level.Solution);

            // Assert
            Assert.AreEqual(ClueStatus.Satisfied, status);
        }

        [Test]
        public void Evaluate_TrueAndSomebodyInHand_ReturnsSatisfied()
        {
            // Arrange
            // Characters 1 and 4 are in the hand, but they can not move 2 and 3: the answer is final.
            LevelData level = CreateLevel((2, 1, 0), (3, 1, 1));

            // Act
            ClueStatus status = CreateClue(Direction.South).Evaluate(level, level.Solution);

            // Assert
            Assert.AreEqual(ClueStatus.Satisfied, status);
        }

        // ---------- Broken data ----------

        [TestCase(5, 5)]
        [TestCase(-1, 0)]
        [TestCase(0, 4)]
        public void Evaluate_CharacterOutsideGrid_ReturnsViolatedAndDoesNotThrow(int x, int y)
        {
            // Arrange
            // (-1, 0) is to the west of (1, 1), but broken data never makes a clue true.
            LevelData level = CreateLevel((2, x, y), (3, 1, 1));

            // Act
            ClueStatus status = CreateClue(Direction.West).Evaluate(level, level.Solution);

            // Assert
            Assert.AreEqual(ClueStatus.Violated, status);
        }

        [TestCase(5, 5)]
        [TestCase(-1, 0)]
        [TestCase(0, 4)]
        public void Evaluate_OtherCharacterOutsideGrid_ReturnsViolatedAndDoesNotThrow(int x, int y)
        {
            // Arrange
            LevelData level = CreateLevel((2, 1, 1), (3, x, y));

            // Act
            ClueStatus status = CreateClue(Direction.South).Evaluate(level, level.Solution);

            // Assert
            Assert.AreEqual(ClueStatus.Violated, status);
        }

        [Test]
        public void Evaluate_CellsWithoutRoom_AnswerByCoordinates()
        {
            // Arrange
            // A broken level: only (0, 0) has a room. The clue is about coordinates,
            // not about rooms, so it answers normally and does not throw.
            LevelData level = new LevelBuilder(4, 4)
                .WithRoom(RoomA, (0, 0))
                .WithSolution((2, 1, 0), (3, 1, 3))
                .Build();

            // Act
            ClueStatus status = CreateClue(Direction.South).Evaluate(level, level.Solution);

            // Assert
            Assert.AreEqual(ClueStatus.Satisfied, status);
        }

        // ---------- With PlacementState ----------

        // The solution is different on purpose: the clue must read the positions it gets.

        [Test]
        public void Evaluate_PlayerPutCharacterOnGivenSide_ReturnsSatisfied()
        {
            // Arrange
            LevelData level = CreateLevel((2, 1, 3), (3, 1, 0));
            PlacementState placement = new PlacementState(level);
            placement.Place(2, new GridPosition(2, 0));
            placement.Place(3, new GridPosition(0, 2));

            // Act
            ClueStatus status = CreateClue(Direction.South).Evaluate(level, placement);

            // Assert
            Assert.AreEqual(ClueStatus.Satisfied, status);
        }

        [Test]
        public void Evaluate_PlayerPutCharacterOnOppositeSide_ReturnsViolated()
        {
            // Arrange
            LevelData level = CreateLevel((2, 1, 0), (3, 1, 3));
            PlacementState placement = new PlacementState(level);
            placement.Place(2, new GridPosition(2, 3));
            placement.Place(3, new GridPosition(0, 1));

            // Act
            ClueStatus status = CreateClue(Direction.South).Evaluate(level, placement);

            // Assert
            Assert.AreEqual(ClueStatus.Violated, status);
        }

        // ---------- Helpers ----------

        // The clue of these tests: character 2 is [direction] of character 3.
        private static DirectionFromCharacterClue CreateClue(Direction direction)
        {
            return new DirectionFromCharacterClue(2, "clue.direction", 3, direction);
        }

        // The map from the summary at the top.
        private static LevelData CreateLevel(params (int characterId, int x, int y)[] solution)
        {
            return new LevelBuilder(4, 4)
                .WithRoom(RoomA, (0, 0), (0, 1), (0, 2), (0, 3), (1, 0), (1, 1), (1, 2), (1, 3))
                .WithBackgroundRoom(RoomB)
                .WithSolution(solution)
                .Build();
        }
    }
}
