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
    /// Most tests use a 4x4 map (y = 0 at the bottom):
    ///     y=3   K K L L
    ///     y=2   K K L L
    ///     y=1   K K L L
    ///     y=0   K K L L
    ///          x=0 1 2 3
    /// K = kitchen (room 2), L = living room (room 1).
    /// Characters 1..4, character 1 is the victim (the default of LevelBuilder).
    /// The player's moves go through PlacementState, like in the real game.
    /// </summary>
    [TestFixture]
    public class PuzzleResolverTests
    {
        private const int Kitchen = 2;
        private const int LivingRoom = 1;

        // ---------- Wrong arguments ----------

        [Test]
        public void TryGetKiller_NullLevel_ThrowsArgumentNullException()
        {
            // Arrange
            LevelData level = CreateKitchenLevel();
            PlacementState state = new PlacementState(level);

            // Act & Assert
            Assert.Throws<ArgumentNullException>(
                () => PuzzleResolver.TryGetKiller(null, state, out _));
        }

        [Test]
        public void TryGetKiller_NullPositions_ThrowsArgumentNullException()
        {
            // Arrange
            LevelData level = CreateKitchenLevel();

            // Act & Assert
            Assert.Throws<ArgumentNullException>(
                () => PuzzleResolver.TryGetKiller(level, null, out _));
        }

        // ---------- The killer is found ----------

        [Test]
        public void TryGetKiller_VictimWithOneOtherEverybodyPlaced_ReturnsTrueAndKiller()
        {
            // Arrange
            // y=3   . . . 4
            // y=2   . . 3 .
            // y=1   . 2 . .
            // y=0   1 . . .
            // Victim 1 and character 2 are alone in the kitchen.
            LevelData level = CreateKitchenLevel();
            PlacementState state = new PlacementState(level);
            state.Place(1, new GridPosition(0, 0));
            state.Place(2, new GridPosition(1, 1));
            state.Place(3, new GridPosition(2, 2));
            state.Place(4, new GridPosition(3, 3));

            // Act
            bool found = PuzzleResolver.TryGetKiller(level, state, out int killerId);

            // Assert
            Assert.IsTrue(found);
            Assert.AreEqual(2, killerId);
        }

        [Test]
        public void TryGetKiller_KillerBeforeVictimInCharacters_ReturnsKiller()
        {
            // Arrange
            // The victim is character 3, and the killer 1 comes before it in the list.
            // The killer is "the other one in the room", not "the first one in the room".
            LevelData level = new LevelBuilder(4, 4)
                .WithRoom(Kitchen, (0, 0), (0, 1), (0, 2), (0, 3), (1, 0), (1, 1), (1, 2), (1, 3))
                .WithBackgroundRoom(LivingRoom)
                .WithCharacters(
                    TestCharacters.Create(1),
                    TestCharacters.Create(2),
                    TestCharacters.CreateVictim(3),
                    TestCharacters.Create(4))
                .Build();
            PlacementState state = new PlacementState(level);
            state.Place(1, new GridPosition(0, 0));
            state.Place(2, new GridPosition(2, 2));
            state.Place(3, new GridPosition(1, 1));
            state.Place(4, new GridPosition(3, 3));

            // Act
            bool found = PuzzleResolver.TryGetKiller(level, state, out int killerId);

            // Assert
            Assert.IsTrue(found);
            Assert.AreEqual(1, killerId);
        }

        [Test]
        public void TryGetKiller_RowConflictButVictimWithOneOther_ReturnsTrue()
        {
            // Arrange
            // y=3   . . . 4
            // y=2   . . 3 .
            // y=1   . . . .
            // y=0   1 2 . .
            // 1 and 2 are in the same row: the answer is wrong, but the resolver
            // does not check rows. It only says who the button offers;
            // SolutionChecker says later that the accusation is wrong.
            LevelData level = CreateKitchenLevel();
            PlacementState state = new PlacementState(level);
            state.Place(1, new GridPosition(0, 0));
            state.Place(2, new GridPosition(1, 0));
            state.Place(3, new GridPosition(2, 2));
            state.Place(4, new GridPosition(3, 3));

            // Act
            bool found = PuzzleResolver.TryGetKiller(level, state, out int killerId);

            // Assert
            Assert.IsTrue(found);
            Assert.AreEqual(2, killerId);
        }

        // ---------- No killer: the button is not active ----------

        [Test]
        public void TryGetKiller_NobodyPlaced_ReturnsFalse()
        {
            // Arrange
            LevelData level = CreateKitchenLevel();
            PlacementState state = new PlacementState(level);

            // Act
            bool found = PuzzleResolver.TryGetKiller(level, state, out _);

            // Assert
            Assert.IsFalse(found);
        }

        [Test]
        public void TryGetKiller_VictimWithOneOtherSomebodyInHand_ReturnsFalse()
        {
            // Arrange
            // Two in the kitchen is right now, but 4 is in the hand and can still come.
            LevelData level = CreateKitchenLevel();
            PlacementState state = new PlacementState(level);
            state.Place(1, new GridPosition(0, 0));
            state.Place(2, new GridPosition(1, 1));
            state.Place(3, new GridPosition(2, 2));

            // Act
            bool found = PuzzleResolver.TryGetKiller(level, state, out _);

            // Assert
            Assert.IsFalse(found);
        }

        [Test]
        public void TryGetKiller_VictimInHand_ReturnsFalse()
        {
            // Arrange
            LevelData level = CreateKitchenLevel();
            PlacementState state = new PlacementState(level);
            state.Place(2, new GridPosition(1, 1));
            state.Place(3, new GridPosition(2, 2));
            state.Place(4, new GridPosition(3, 3));

            // Act
            bool found = PuzzleResolver.TryGetKiller(level, state, out _);

            // Assert
            Assert.IsFalse(found);
        }

        [Test]
        public void TryGetKiller_VictimAloneEverybodyPlaced_ReturnsFalse()
        {
            // Arrange
            // y=3   . . . 4
            // y=2   . . 3 .
            // y=1   . . 2 .
            // y=0   1 . . .
            // Victim 1 is alone in the kitchen.
            LevelData level = CreateKitchenLevel();
            PlacementState state = new PlacementState(level);
            state.Place(1, new GridPosition(0, 0));
            state.Place(2, new GridPosition(2, 1));
            state.Place(3, new GridPosition(2, 2));
            state.Place(4, new GridPosition(3, 3));

            // Act
            bool found = PuzzleResolver.TryGetKiller(level, state, out _);

            // Assert
            Assert.IsFalse(found);
        }

        [Test]
        public void TryGetKiller_ThreeInVictimRoomEverybodyPlaced_ReturnsFalse()
        {
            // Arrange
            // y=3   . . . 4
            // y=2   3 . . .
            // y=1   . 2 . .
            // y=0   1 . . .
            // Victim 1, characters 2 and 3 in the kitchen: nobody is alone with the victim.
            LevelData level = CreateKitchenLevel();
            PlacementState state = new PlacementState(level);
            state.Place(1, new GridPosition(0, 0));
            state.Place(2, new GridPosition(1, 1));
            state.Place(3, new GridPosition(0, 2));
            state.Place(4, new GridPosition(3, 3));

            // Act
            bool found = PuzzleResolver.TryGetKiller(level, state, out _);

            // Assert
            Assert.IsFalse(found);
        }

        // ---------- A broken level: false, not an exception ----------

        [Test]
        public void TryGetKiller_LevelWithoutVictim_ReturnsFalse()
        {
            // Arrange
            // A level mistake (LevelValidator reports it), so the resolver must not throw.
            LevelData level = new LevelBuilder(4, 4)
                .WithRoom(Kitchen, (0, 0), (0, 1), (0, 2), (0, 3), (1, 0), (1, 1), (1, 2), (1, 3))
                .WithBackgroundRoom(LivingRoom)
                .WithCharacters(TestCharacters.CreateMany(1, 2, 3, 4))
                .Build();
            PlacementState state = new PlacementState(level);
            state.Place(1, new GridPosition(0, 0));
            state.Place(2, new GridPosition(1, 1));
            state.Place(3, new GridPosition(2, 2));
            state.Place(4, new GridPosition(3, 3));

            // Act
            bool found = PuzzleResolver.TryGetKiller(level, state, out _);

            // Assert
            Assert.IsFalse(found);
        }

        [Test]
        public void TryGetKiller_VictimOnCellWithoutRoom_ReturnsFalseAndDoesNotThrow()
        {
            // Arrange
            // A broken level: (0, 0) and (1, 1) have no room, victim 1 and character 2
            // stand there. "Both in no room" must not look like "the same room" (0 == 0).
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
            bool found = PuzzleResolver.TryGetKiller(level, state, out _);

            // Assert
            Assert.IsFalse(found);
        }

        [Test]
        public void TryGetKiller_VictimOutsideGridInSolution_ReturnsFalseAndDoesNotThrow()
        {
            // Arrange
            // Only a broken Solution can have a cell outside the grid
            // (PlacementService does not allow it). LevelValidator reports it.
            LevelData level = TestLevels.CreateLShapeLevel(4)
                .WithSolution((1, 9, 9), (2, 0, 1), (3, 2, 2), (4, 3, 3))
                .Build();

            // Act
            bool found = PuzzleResolver.TryGetKiller(level, level.Solution, out _);

            // Assert
            Assert.IsFalse(found);
        }

        // ---------- Cross test with a correct level ----------

        // Every allowed size: in a correct solution the victim is alone with the killer,
        // so the resolver must always find the killer. In CreateLShapeLevel
        // victim 1 and character 2 are alone in the L room.
        [Test]
        public void TryGetKiller_SolutionOfCorrectLevel_FindsKiller(
            [Range(LevelValidator.MinGridSize, LevelValidator.MaxGridSize)] int size)
        {
            // Arrange
            LevelData level = TestLevels.CreateLShapeLevel(size).Build();

            // First: the level is really correct, else the test proves nothing.
            LevelValidationResult validation = new LevelValidator().Validate(level);
            Assert.IsTrue(validation.IsValid, "Expected no errors, got:\n" + string.Join("\n", validation.Errors));

            // Act
            bool found = PuzzleResolver.TryGetKiller(level, level.Solution, out int killerId);

            // Assert
            Assert.IsTrue(found);
            Assert.AreEqual(2, killerId);
        }

        // ---------- Helpers ----------

        // The 4x4 map from the summary: the kitchen is the two left columns.
        private static LevelData CreateKitchenLevel()
        {
            return new LevelBuilder(4, 4)
                .WithRoom(Kitchen, (0, 0), (0, 1), (0, 2), (0, 3), (1, 0), (1, 1), (1, 2), (1, 3))
                .WithBackgroundRoom(LivingRoom)
                .Build();
        }
    }
}
