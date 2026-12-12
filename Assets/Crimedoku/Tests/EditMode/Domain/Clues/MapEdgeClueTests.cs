using Crimedoku.Domain.Clues;
using Crimedoku.Domain.Grid;
using Crimedoku.Domain.Level;
using Crimedoku.Domain.Placement;
using Crimedoku.Tests.Domain.TestUtils;
using NUnit.Framework;

namespace Crimedoku.Tests.Domain.Clues
{
    /// <summary>
    /// Tests for MapEdgeClue: "the character was at the edge of the map".
    /// Most tests use a 4 x 4 map with one room. Row y = 0 is at the bottom (south),
    /// x = 0 is the west column.
    ///
    ///     y=3   C E E C
    ///     y=2   E . . E
    ///     y=1   E . . E
    ///     y=0   C E E C
    ///          x=0 1 2 3
    ///
    /// C = a corner, E = an edge cell that is not a corner, . = inside, not at the edge.
    /// 4 x 4, not 3 x 3: so there are inner cells that touch no edge at all.
    /// Characters come from LevelBuilder: ids 1..4. The clue is about character 2.
    /// </summary>
    [TestFixture]
    public class MapEdgeClueTests
    {
        private const int Room = 1;

        [Test]
        public void Constructor_ValidValues_StoresAllValues()
        {
            // Act
            MapEdgeClue clue = new MapEdgeClue(2, "clue.map_edge");

            // Assert
            Assert.AreEqual(2, clue.CharacterId);
            Assert.AreEqual("clue.map_edge", clue.TextKey);
        }

        [Test]
        public void Evaluate_CharacterInHand_ReturnsUnknown()
        {
            // Arrange
            LevelData level = CreateLevel((1, 0, 0));

            // Act
            ClueStatus status = CreateClue().Evaluate(level, level.Solution);

            // Assert
            Assert.AreEqual(ClueStatus.Unknown, status);
        }

        // The four corners: a corner is on two edges, so it is at the edge too.
        [TestCase(0, 0)]
        [TestCase(3, 0)]
        [TestCase(0, 3)]
        [TestCase(3, 3)]
        public void Evaluate_InCorner_ReturnsSatisfied(int x, int y)
        {
            // Arrange
            LevelData level = CreateLevel((2, x, y));

            // Act
            ClueStatus status = CreateClue().Evaluate(level, level.Solution);

            // Assert
            Assert.AreEqual(ClueStatus.Satisfied, status);
        }

        // One edge cell (not a corner) on each side.
        [TestCase(1, 0)]
        [TestCase(2, 3)]
        [TestCase(0, 2)]
        [TestCase(3, 1)]
        public void Evaluate_OnEdgeNotCorner_ReturnsSatisfied(int x, int y)
        {
            // Arrange
            // Each side must count, not only the first one in Directions.All.
            LevelData level = CreateLevel((2, x, y));

            // Act
            ClueStatus status = CreateClue().Evaluate(level, level.Solution);

            // Assert
            Assert.AreEqual(ClueStatus.Satisfied, status);
        }

        // The four inner cells: no edge at all.
        [TestCase(1, 1)]
        [TestCase(2, 1)]
        [TestCase(1, 2)]
        [TestCase(2, 2)]
        public void Evaluate_Inside_ReturnsViolated(int x, int y)
        {
            // Arrange
            LevelData level = CreateLevel((2, x, y));

            // Act
            ClueStatus status = CreateClue().Evaluate(level, level.Solution);

            // Assert
            Assert.AreEqual(ClueStatus.Violated, status);
        }

        [Test]
        public void Evaluate_OtherCharacterInCorner_ReturnsViolated()
        {
            // Arrange
            // Character 3 is in a corner, but the clue is about character 2 inside.
            // Catches "is anybody there?" bugs.
            LevelData level = CreateLevel((2, 1, 1), (3, 0, 0));

            // Act
            ClueStatus status = CreateClue().Evaluate(level, level.Solution);

            // Assert
            Assert.AreEqual(ClueStatus.Violated, status);
        }

        [TestCase(5, 5)]
        [TestCase(-1, 0)]
        [TestCase(0, 4)]
        public void Evaluate_CharacterOutsideGrid_ReturnsViolatedAndDoesNotThrow(int x, int y)
        {
            // Arrange
            // Only a broken Solution can have such a cell. Broken data never makes a clue true.
            LevelData level = CreateLevel((2, x, y));

            // Act
            ClueStatus status = CreateClue().Evaluate(level, level.Solution);

            // Assert
            Assert.AreEqual(ClueStatus.Violated, status);
        }

        [Test]
        public void Evaluate_CellWithoutRoom_AnswerByCoordinates()
        {
            // Arrange
            // A broken level: no room on any cell. The clue is about coordinates,
            // so it answers normally and does not throw.
            LevelData level = new LevelBuilder(4, 4)
                .WithSolution((2, 0, 0))
                .Build();

            // Act
            ClueStatus status = CreateClue().Evaluate(level, level.Solution);

            // Assert
            Assert.AreEqual(ClueStatus.Satisfied, status);
        }

        [Test]
        public void Evaluate_GridNotSquare_UsesWidthAndHeight()
        {
            // Arrange
            // 3 wide, 5 high (a level error, but the clue must still answer right):
            // the top row is y = 4, not y = 2.
            LevelData level = new LevelBuilder(3, 5)
                .WithBackgroundRoom(Room)
                .WithSolution((2, 2, 4))
                .Build();

            // Act
            ClueStatus status = CreateClue().Evaluate(level, level.Solution);

            // Assert
            Assert.AreEqual(ClueStatus.Satisfied, status);
        }

        // The solution is different on purpose: the clue must read the positions it gets.

        [Test]
        public void Evaluate_PlayerPutCharacterInCorner_ReturnsSatisfied()
        {
            // Arrange
            LevelData level = CreateLevel((2, 1, 1));
            PlacementState placement = new PlacementState(level);
            placement.Place(2, new GridPosition(3, 3));

            // Act
            ClueStatus status = CreateClue().Evaluate(level, placement);

            // Assert
            Assert.AreEqual(ClueStatus.Satisfied, status);
        }

        [Test]
        public void Evaluate_PlayerPutCharacterInside_ReturnsViolated()
        {
            // Arrange
            LevelData level = CreateLevel((2, 0, 0));
            PlacementState placement = new PlacementState(level);
            placement.Place(2, new GridPosition(2, 2));

            // Act
            ClueStatus status = CreateClue().Evaluate(level, placement);

            // Assert
            Assert.AreEqual(ClueStatus.Violated, status);
        }

        // The clue of these tests is about character 2.
        private static MapEdgeClue CreateClue()
        {
            return new MapEdgeClue(2, "clue.map_edge");
        }

        // A 4 x 4 map with one room (see the summary at the top).
        private static LevelData CreateLevel(params (int characterId, int x, int y)[] solution)
        {
            return new LevelBuilder(4, 4)
                .WithBackgroundRoom(Room)
                .WithSolution(solution)
                .Build();
        }
    }
}
