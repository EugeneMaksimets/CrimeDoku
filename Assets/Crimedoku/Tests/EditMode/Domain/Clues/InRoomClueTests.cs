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
    /// Tests for InRoomClue: "the character was in room X".
    /// Most tests use the map below. Row y = 0 is at the bottom (south).
    ///
    ///     y=2   K L L
    ///     y=1   K L L
    ///     y=0   K L L
    ///          x=0 1 2
    ///
    /// K = kitchen (room 2), L = living room (room 1).
    /// The positions come from level.Solution (it is an ICharacterPositions),
    /// and a few tests use PlacementState instead.
    /// </summary>
    [TestFixture]
    public class InRoomClueTests
    {
        private const int Kitchen = 2;
        private const int LivingRoom = 1;

        // ---------- Construction ----------

        [Test]
        public void Constructor_ValidValues_StoresAllValues()
        {
            // Act
            InRoomClue clue = new InRoomClue(3, "clue.kitchen", Kitchen);

            // Assert
            // CharacterId and TextKey too: checks that they reach base(...) in the right order.
            Assert.AreEqual(3, clue.CharacterId);
            Assert.AreEqual("clue.kitchen", clue.TextKey);
            Assert.AreEqual(Kitchen, clue.RoomId);
        }

        [TestCase(0)]
        [TestCase(-1)]
        public void Constructor_ZeroOrNegativeRoomId_ThrowsArgumentOutOfRangeException(int roomId)
        {
            // Act
            var exception = Assert.Throws<ArgumentOutOfRangeException>(
                () => new InRoomClue(1, "clue.kitchen", roomId));

            // Assert
            Assert.AreEqual("roomId", exception.ParamName);
        }

        [Test]
        public void Constructor_ZeroCharacterId_ThrowsFromBaseClass()
        {
            // The checks of Clue still work for a child class.

            // Act
            var exception = Assert.Throws<ArgumentOutOfRangeException>(
                () => new InRoomClue(0, "clue.kitchen", Kitchen));

            // Assert
            Assert.AreEqual("characterId", exception.ParamName);
        }

        // ---------- Evaluate with Solution ----------

        [Test]
        public void Evaluate_CharacterNotInSolution_ReturnsUnknown()
        {
            // Arrange
            // Only character 2 is in the solution, the clue is about character 1.
            LevelData level = CreateLevel((2, 0, 0));
            InRoomClue clue = new InRoomClue(1, "clue.kitchen", Kitchen);

            // Act
            ClueStatus status = clue.Evaluate(level, level.Solution);

            // Assert
            Assert.AreEqual(ClueStatus.Unknown, status);
        }

        [Test]
        public void Evaluate_CharacterInRoom_ReturnsSatisfied()
        {
            // Arrange
            LevelData level = CreateLevel((1, 0, 1));
            InRoomClue clue = new InRoomClue(1, "clue.kitchen", Kitchen);

            // Act
            ClueStatus status = clue.Evaluate(level, level.Solution);

            // Assert
            Assert.AreEqual(ClueStatus.Satisfied, status);
        }

        [Test]
        public void Evaluate_CharacterInOtherRoom_ReturnsViolated()
        {
            // Arrange
            LevelData level = CreateLevel((1, 2, 1));
            InRoomClue clue = new InRoomClue(1, "clue.kitchen", Kitchen);

            // Act
            ClueStatus status = clue.Evaluate(level, level.Solution);

            // Assert
            Assert.AreEqual(ClueStatus.Violated, status);
        }

        [Test]
        public void Evaluate_OtherCharacterInRoom_ReturnsViolated()
        {
            // Arrange
            // Character 2 is in the kitchen, but the clue is about character 1,
            // who is in the living room. Catches "is anybody in the room?" bugs.
            LevelData level = CreateLevel((1, 2, 0), (2, 0, 0));
            InRoomClue clue = new InRoomClue(1, "clue.kitchen", Kitchen);

            // Act
            ClueStatus status = clue.Evaluate(level, level.Solution);

            // Assert
            Assert.AreEqual(ClueStatus.Violated, status);
        }

        [Test]
        public void Evaluate_CharacterOnBlockedCellInRoom_ReturnsSatisfied()
        {
            // Arrange
            // T = a table (Blocked) in the kitchen, character 1 stands on it.
            //     y=2   T L L
            //     y=1   K L L
            //     y=0   K L L
            LevelData level = new LevelBuilder(3, 3)
                .WithRoom(Kitchen, (0, 0), (0, 1))
                .WithBlockedCell(Kitchen, (0, 2))
                .WithBackgroundRoom(LivingRoom)
                .WithSolution((1, 0, 2))
                .Build();
            InRoomClue clue = new InRoomClue(1, "clue.kitchen", Kitchen);

            // Act
            ClueStatus status = clue.Evaluate(level, level.Solution);

            // Assert
            // A table belongs to its room. "On a table" is reported by other rules.
            Assert.AreEqual(ClueStatus.Satisfied, status);
        }

        [TestCase(5, 5)]
        [TestCase(-1, 0)]
        [TestCase(0, 3)]
        public void Evaluate_CharacterOutsideGrid_ReturnsViolatedAndDoesNotThrow(int x, int y)
        {
            // Arrange
            // Only a Solution can have such a cell: a mistake of the level designer.
            LevelData level = CreateLevel((1, x, y));
            InRoomClue clue = new InRoomClue(1, "clue.kitchen", Kitchen);

            // Act
            ClueStatus status = clue.Evaluate(level, level.Solution);

            // Assert
            Assert.AreEqual(ClueStatus.Violated, status);
        }

        [Test]
        public void Evaluate_CharacterOnCellWithoutRoom_ReturnsViolated()
        {
            // Arrange
            // No background room: every cell except (0, 0) has no room (a broken level).
            LevelData level = new LevelBuilder(3, 3)
                .WithRoom(Kitchen, (0, 0))
                .WithSolution((1, 1, 1))
                .Build();
            InRoomClue clue = new InRoomClue(1, "clue.kitchen", Kitchen);

            // Act
            ClueStatus status = clue.Evaluate(level, level.Solution);

            // Assert
            Assert.AreEqual(ClueStatus.Violated, status);
        }

        [Test]
        public void Evaluate_RoomNotInLevel_ReturnsViolated()
        {
            // Arrange
            // Room 99 does not exist (a mistake of the level designer).
            LevelData level = CreateLevel((1, 0, 0));
            InRoomClue clue = new InRoomClue(1, "clue.attic", 99);

            // Act
            ClueStatus status = clue.Evaluate(level, level.Solution);

            // Assert
            Assert.AreEqual(ClueStatus.Violated, status);
        }

        // ---------- Evaluate with PlacementState ----------

        // In these tests the solution and the player's placement are different on purpose.
        // The clue must read the positions it gets, not level.Solution.

        [Test]
        public void Evaluate_PlayerPutCharacterInOtherRoom_ReturnsViolated()
        {
            // Arrange
            // The solution has character 1 in the kitchen, the player put it in the living room.
            LevelData level = CreateLevel((1, 0, 0));
            PlacementState placement = TestCharacters.CreateState(1, 2, 3);
            placement.Place(1, new GridPosition(2, 2));
            InRoomClue clue = new InRoomClue(1, "clue.kitchen", Kitchen);

            // Act
            ClueStatus status = clue.Evaluate(level, placement);

            // Assert
            Assert.AreEqual(ClueStatus.Violated, status);
        }

        [Test]
        public void Evaluate_PlayerPutCharacterInRoom_ReturnsSatisfied()
        {
            // Arrange
            // The solution has character 1 in the living room, the player put it in the kitchen.
            LevelData level = CreateLevel((1, 2, 2));
            PlacementState placement = TestCharacters.CreateState(1, 2, 3);
            placement.Place(1, new GridPosition(0, 1));
            InRoomClue clue = new InRoomClue(1, "clue.kitchen", Kitchen);

            // Act
            ClueStatus status = clue.Evaluate(level, placement);

            // Assert
            Assert.AreEqual(ClueStatus.Satisfied, status);
        }

        [Test]
        public void Evaluate_CharacterInHand_ReturnsUnknown()
        {
            // Arrange
            // The solution has character 1 in the kitchen, but the player has not placed it yet.
            LevelData level = CreateLevel((1, 0, 0));
            PlacementState placement = TestCharacters.CreateState(1, 2, 3);
            InRoomClue clue = new InRoomClue(1, "clue.kitchen", Kitchen);

            // Act
            ClueStatus status = clue.Evaluate(level, placement);

            // Assert
            Assert.AreEqual(ClueStatus.Unknown, status);
        }

        // ---------- Helpers ----------

        // The map from the summary at the top: kitchen = column x = 0, the rest is the living room.
        private static LevelData CreateLevel(params (int characterId, int x, int y)[] solution)
        {
            return new LevelBuilder(3, 3)
                .WithRoom(Kitchen, (0, 0), (0, 1), (0, 2))
                .WithBackgroundRoom(LivingRoom)
                .WithSolution(solution)
                .Build();
        }
    }
}
