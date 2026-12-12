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
    /// Tests for MapSideClue: "the character was in the outer column or row on one side".
    /// Most tests use a 3 x 3 map with one room. Row y = 0 is at the bottom (south),
    /// x = 0 is the west column.
    ///
    ///     y=2   . N .
    ///     y=1   W . E
    ///     y=0   . S .
    ///          x=0 1 2
    ///
    /// N, S, E, W = a cell in the middle of that side. The cell (1, 1) is on no side.
    /// Characters come from LevelBuilder: ids 1, 2, 3. The clue is about character 2.
    /// </summary>
    [TestFixture]
    public class MapSideClueTests
    {
        private const int Room = 1;

        // ---------- Construction ----------

        [Test]
        public void Constructor_ValidValues_StoresAllValues()
        {
            // Act
            MapSideClue clue = new MapSideClue(2, "clue.west_column", Direction.West);

            // Assert
            Assert.AreEqual(2, clue.CharacterId);
            Assert.AreEqual("clue.west_column", clue.TextKey);
            Assert.AreEqual(Direction.West, clue.Side);
        }

        [Test]
        public void Constructor_UnknownSide_ThrowsArgumentOutOfRangeException()
        {
            // Act
            var exception = Assert.Throws<ArgumentOutOfRangeException>(
                () => new MapSideClue(2, "clue.side", (Direction)99));

            // Assert
            Assert.AreEqual("side", exception.ParamName);
        }

        // ---------- Evaluate with Solution ----------

        [Test]
        public void Evaluate_CharacterInHand_ReturnsUnknown()
        {
            // Arrange
            LevelData level = CreateLevel((1, 1, 1));

            // Act
            ClueStatus status = CreateClue(Direction.West).Evaluate(level, level.Solution);

            // Assert
            Assert.AreEqual(ClueStatus.Unknown, status);
        }

        [TestCase(Direction.North, 1, 2)]
        [TestCase(Direction.South, 1, 0)]
        [TestCase(Direction.East, 2, 1)]
        [TestCase(Direction.West, 0, 1)]
        public void Evaluate_OnThatSide_ReturnsSatisfied(Direction side, int x, int y)
        {
            // Arrange
            LevelData level = CreateLevel((2, x, y));

            // Act
            ClueStatus status = CreateClue(side).Evaluate(level, level.Solution);

            // Assert
            Assert.AreEqual(ClueStatus.Satisfied, status);
        }

        [TestCase(Direction.North, 1, 0)]
        [TestCase(Direction.South, 1, 2)]
        [TestCase(Direction.East, 0, 1)]
        [TestCase(Direction.West, 2, 1)]
        public void Evaluate_OnOppositeSide_ReturnsViolated(Direction side, int x, int y)
        {
            // Arrange
            LevelData level = CreateLevel((2, x, y));

            // Act
            ClueStatus status = CreateClue(side).Evaluate(level, level.Solution);

            // Assert
            Assert.AreEqual(ClueStatus.Violated, status);
        }

        [TestCase(Direction.North)]
        [TestCase(Direction.South)]
        [TestCase(Direction.East)]
        [TestCase(Direction.West)]
        public void Evaluate_InCenter_ReturnsViolated(Direction side)
        {
            // Arrange
            LevelData level = CreateLevel((2, 1, 1));

            // Act
            ClueStatus status = CreateClue(side).Evaluate(level, level.Solution);

            // Assert
            Assert.AreEqual(ClueStatus.Violated, status);
        }

        [Test]
        public void Evaluate_OtherCharacterOnThatSide_ReturnsViolated()
        {
            // Arrange
            // Character 3 is in the west column, but the clue is about character 2 in the center.
            // Catches "is anybody in the west column?" bugs.
            LevelData level = CreateLevel((2, 1, 1), (3, 0, 1));

            // Act
            ClueStatus status = CreateClue(Direction.West).Evaluate(level, level.Solution);

            // Assert
            Assert.AreEqual(ClueStatus.Violated, status);
        }

        [TestCase(5, 5)]
        [TestCase(-1, 0)]
        [TestCase(0, 3)]
        public void Evaluate_CharacterOutsideGrid_ReturnsViolatedAndDoesNotThrow(int x, int y)
        {
            // Arrange
            // (-1, 0) looks "very west", but broken data never makes a clue true.
            LevelData level = CreateLevel((2, x, y));

            // Act
            ClueStatus status = CreateClue(Direction.West).Evaluate(level, level.Solution);

            // Assert
            Assert.AreEqual(ClueStatus.Violated, status);
        }

        [Test]
        public void Evaluate_CellWithoutRoom_AnswerByCoordinates()
        {
            // Arrange
            // A broken level: no room on any cell. The clue is about coordinates,
            // so it answers normally and does not throw.
            LevelData level = new LevelBuilder(3, 3)
                .WithSolution((2, 0, 1))
                .Build();

            // Act
            ClueStatus status = CreateClue(Direction.West).Evaluate(level, level.Solution);

            // Assert
            Assert.AreEqual(ClueStatus.Satisfied, status);
        }

        [Test]
        public void Evaluate_GridNotSquare_UsesItsHeight()
        {
            // Arrange
            // 3 wide, 5 high (a level error, but the clue must still answer right):
            // the top row is y = 4, not y = 2.
            LevelData level = new LevelBuilder(3, 5)
                .WithBackgroundRoom(Room)
                .WithSolution((2, 1, 4))
                .Build();

            // Act
            ClueStatus status = CreateClue(Direction.North).Evaluate(level, level.Solution);

            // Assert
            Assert.AreEqual(ClueStatus.Satisfied, status);
        }

        // ---------- Evaluate with PlacementState ----------

        // The solution is different on purpose: the clue must read the positions it gets.

        [Test]
        public void Evaluate_PlayerPutCharacterOnThatSide_ReturnsSatisfied()
        {
            // Arrange
            LevelData level = CreateLevel((2, 1, 1));
            PlacementState placement = new PlacementState(level);
            placement.Place(2, new GridPosition(0, 2));

            // Act
            ClueStatus status = CreateClue(Direction.West).Evaluate(level, placement);

            // Assert
            Assert.AreEqual(ClueStatus.Satisfied, status);
        }

        [Test]
        public void Evaluate_PlayerPutCharacterInCenter_ReturnsViolated()
        {
            // Arrange
            LevelData level = CreateLevel((2, 0, 1));
            PlacementState placement = new PlacementState(level);
            placement.Place(2, new GridPosition(1, 1));

            // Act
            ClueStatus status = CreateClue(Direction.West).Evaluate(level, placement);

            // Assert
            Assert.AreEqual(ClueStatus.Violated, status);
        }

        // ---------- Helpers ----------

        // The clue of these tests: character 2 was on the given side of the map.
        private static MapSideClue CreateClue(Direction side)
        {
            return new MapSideClue(2, "clue.side", side);
        }

        // A 3 x 3 map with one room (see the summary at the top).
        private static LevelData CreateLevel(params (int characterId, int x, int y)[] solution)
        {
            return new LevelBuilder(3, 3)
                .WithBackgroundRoom(Room)
                .WithSolution(solution)
                .Build();
        }
    }
}
