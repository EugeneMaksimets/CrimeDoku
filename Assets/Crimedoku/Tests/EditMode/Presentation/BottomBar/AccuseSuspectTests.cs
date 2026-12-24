using System;
using Crimedoku.Domain.Grid;
using Crimedoku.Domain.Level;
using Crimedoku.Domain.Placement;
using Crimedoku.Presentation.BottomBar;
using Crimedoku.Tests.Domain.TestUtils;
using NUnit.Framework;

namespace Crimedoku.Tests.Presentation.BottomBar
{
    /// <summary>
    /// Tests for AccuseSuspect: the killer's id from PuzzleResolver becomes a name.
    /// All cases of "who is the killer" are tested in PuzzleResolverTests,
    /// here we test only what AccuseSuspect adds: the name, and false when there is no killer.
    /// The map is 4x4 (y = 0 at the bottom):
    ///     y=3   K K L L
    ///     y=2   K K L L
    ///     y=1   K K L L
    ///     y=0   K K L L
    ///          x=0 1 2 3
    /// K = kitchen (room 2), L = living room (room 1).
    /// Character 1 is the victim, character 2 is Boris.
    /// </summary>
    [TestFixture]
    public class AccuseSuspectTests
    {
        private const int Kitchen = 2;
        private const int LivingRoom = 1;

        // ---------- A suspect is found ----------

        [Test]
        public void TryGetName_VictimWithOneOther_ReturnsTrueAndName()
        {
            // Arrange
            // y=3   . . . 4
            // y=2   . . 3 .
            // y=1   . 2 . .
            // y=0   1 . . .
            // Victim 1 and Boris are alone in the kitchen.
            LevelData level = CreateKitchenLevel();
            PlacementState state = new PlacementState(level);
            state.Place(1, new GridPosition(0, 0));
            state.Place(2, new GridPosition(1, 1));
            state.Place(3, new GridPosition(2, 2));
            state.Place(4, new GridPosition(3, 3));

            // Act
            bool found = AccuseSuspect.TryGetName(level, state, out string name);

            // Assert
            Assert.IsTrue(found);
            Assert.AreEqual("Boris", name);
        }

        // The real check of the game: the solution of a correct level offers a suspect.
        [Test]
        public void TryGetName_SolutionOfCorrectLevel_ReturnsTrue()
        {
            // Arrange
            LevelData level = TestLevels.CreateLShapeLevel(LevelValidator.MinGridSize).Build();

            // Act
            bool found = AccuseSuspect.TryGetName(level, level.Solution, out string name);

            // Assert
            Assert.IsTrue(found);
            Assert.IsNotEmpty(name);
        }

        // ---------- No suspect: the button is grey ----------

        [Test]
        public void TryGetName_NobodyPlaced_ReturnsFalseAndNull()
        {
            // Arrange
            LevelData level = CreateKitchenLevel();
            PlacementState state = new PlacementState(level);

            // Act
            bool found = AccuseSuspect.TryGetName(level, state, out string name);

            // Assert
            Assert.IsFalse(found);
            Assert.IsNull(name);
        }

        [Test]
        public void TryGetName_ThreeInVictimRoom_ReturnsFalseAndNull()
        {
            // Arrange
            // y=3   . . . 4
            // y=2   3 . . .
            // y=1   . 2 . .
            // y=0   1 . . .
            // Victim 1, Boris and 3 are in the kitchen: nobody is alone with the victim.
            LevelData level = CreateKitchenLevel();
            PlacementState state = new PlacementState(level);
            state.Place(1, new GridPosition(0, 0));
            state.Place(2, new GridPosition(1, 1));
            state.Place(3, new GridPosition(0, 2));
            state.Place(4, new GridPosition(3, 3));

            // Act
            bool found = AccuseSuspect.TryGetName(level, state, out string name);

            // Assert
            Assert.IsFalse(found);
            Assert.IsNull(name);
        }

        // ---------- Wrong arguments ----------

        [Test]
        public void TryGetName_NullLevel_ThrowsArgumentNullException()
        {
            // Arrange
            LevelData level = CreateKitchenLevel();
            PlacementState state = new PlacementState(level);

            // Act & Assert
            Assert.Throws<ArgumentNullException>(() => AccuseSuspect.TryGetName(null, state, out _));
        }

        [Test]
        public void TryGetName_NullPositions_ThrowsArgumentNullException()
        {
            // Arrange
            LevelData level = CreateKitchenLevel();

            // Act & Assert
            Assert.Throws<ArgumentNullException>(() => AccuseSuspect.TryGetName(level, null, out _));
        }

        // ---------- Helpers ----------

        // The 4x4 map from the summary: the kitchen is the two left columns.
        private static LevelData CreateKitchenLevel()
        {
            return new LevelBuilder(4, 4)
                .WithRoom(Kitchen, (0, 0), (0, 1), (0, 2), (0, 3), (1, 0), (1, 1), (1, 2), (1, 3))
                .WithBackgroundRoom(LivingRoom)
                .WithCharacters(
                    TestCharacters.CreateVictim(1),
                    TestCharacters.Create(2, "name.boris"),
                    TestCharacters.Create(3),
                    TestCharacters.Create(4))
                .Build();
        }
    }
}
