using System;
using Crimedoku.Domain.Character;
using Crimedoku.Domain.Clues;
using Crimedoku.Domain.Grid;
using Crimedoku.Domain.Level;
using Crimedoku.Tests.Domain.TestUtils;
using NUnit.Framework;

namespace Crimedoku.Tests.Domain.Character
{
    /// <summary>
    /// Tests for SingleCharacterPosition: only one character on the map, all others in the hand.
    /// The last tests use real clues on this map (row y = 0 is at the bottom):
    ///
    ///     y=2   K L L
    ///     y=1   K L L
    ///     y=0   K L L
    ///         x=0 1 2
    ///
    /// K = kitchen (room 2), L = living room (room 1).
    /// </summary>
    [TestFixture]
    public class SingleCharacterPositionTests
    {
        private const int Kitchen = 2;
        private const int LivingRoom = 1;

        // ---------- Construction ----------

        [Test]
        public void Constructor_ValidValues_StoresAllValues()
        {
            // Act
            SingleCharacterPosition positions = new SingleCharacterPosition(2, new GridPosition(1, 2));

            // Assert
            Assert.AreEqual(2, positions.CharacterId);
            Assert.AreEqual(new GridPosition(1, 2), positions.Position);
        }

        [TestCase(0)]
        [TestCase(-1)]
        public void Constructor_IdNotPositive_ThrowsArgumentOutOfRangeException(int characterId)
        {
            // Act
            var exception = Assert.Throws<ArgumentOutOfRangeException>(
                () => new SingleCharacterPosition(characterId, new GridPosition(0, 0)));

            // Assert
            Assert.AreEqual("characterId", exception.ParamName);
        }

        [Test]
        public void Constructor_PositionOutsideAnyGrid_IsKept()
        {
            // Act
            // The class does not know the level, so it can not check the grid.
            SingleCharacterPosition positions = new SingleCharacterPosition(2, new GridPosition(-5, 99));

            // Assert
            Assert.IsTrue(positions.TryGetPosition(2, out GridPosition position));
            Assert.AreEqual(new GridPosition(-5, 99), position);
        }

        // ---------- TryGetPosition ----------

        [Test]
        public void TryGetPosition_OwnId_ReturnsTrueAndPosition()
        {
            // Arrange
            SingleCharacterPosition positions = new SingleCharacterPosition(2, new GridPosition(1, 2));

            // Act
            bool found = positions.TryGetPosition(2, out GridPosition position);

            // Assert
            Assert.IsTrue(found);
            Assert.AreEqual(new GridPosition(1, 2), position);
        }

        [TestCase(1)]
        [TestCase(3)]
        public void TryGetPosition_OtherId_ReturnsFalse(int otherId)
        {
            // Arrange
            SingleCharacterPosition positions = new SingleCharacterPosition(2, new GridPosition(1, 2));

            // Act
            bool found = positions.TryGetPosition(otherId, out _);

            // Assert
            Assert.IsFalse(found);
        }

        [TestCase(0)]
        [TestCase(-1)]
        [TestCase(99)]
        public void TryGetPosition_UnknownOrBadId_ReturnsFalseAndDoesNotThrow(int otherId)
        {
            // Arrange
            // ICharacterPositions: "it never throws, even for an unknown id".
            SingleCharacterPosition positions = new SingleCharacterPosition(2, new GridPosition(1, 2));

            // Act
            bool found = positions.TryGetPosition(otherId, out _);

            // Assert
            Assert.IsFalse(found);
        }

        // ---------- With real clues ----------

        [TestCase(0, 0, ClueStatus.Satisfied)]
        [TestCase(0, 2, ClueStatus.Satisfied)]
        [TestCase(1, 1, ClueStatus.Violated)]
        public void InRoomClue_OnlyOwnerPlaced_AnswersForItsCell(int x, int y, ClueStatus expected)
        {
            // Arrange
            // "Character 2 was in the kitchen" checked on one cell at a time,
            // the way rule 18 will check every cell of the map.
            LevelData level = CreateLevel();
            InRoomClue clue = new InRoomClue(2, "clue.kitchen", Kitchen);

            // Act
            ClueStatus status = clue.Evaluate(level, new SingleCharacterPosition(2, new GridPosition(x, y)));

            // Assert
            Assert.AreEqual(expected, status);
        }

        [Test]
        public void SameRoomAsClue_OtherCharacterInHand_ReturnsUnknown()
        {
            // Arrange
            // Character 3 is not placed, so "in one room with 3" can not be answered yet.
            // Rule 18 relies on this: Unknown does not remove a cell.
            LevelData level = CreateLevel();
            SameRoomAsClue clue = new SameRoomAsClue(2, "clue.with_3", 3);

            // Act
            ClueStatus status = clue.Evaluate(level, new SingleCharacterPosition(2, new GridPosition(0, 0)));

            // Assert
            Assert.AreEqual(ClueStatus.Unknown, status);
        }

        [Test]
        public void Clue_AboutOtherCharacter_ReturnsUnknown()
        {
            // Arrange
            // The placed character is 3, the clue is about 2: for this clue 2 is in the hand.
            LevelData level = CreateLevel();
            InRoomClue clue = new InRoomClue(2, "clue.kitchen", Kitchen);

            // Act
            ClueStatus status = clue.Evaluate(level, new SingleCharacterPosition(3, new GridPosition(0, 0)));

            // Assert
            Assert.AreEqual(ClueStatus.Unknown, status);
        }

        // The map from the summary at the top.
        private static LevelData CreateLevel()
        {
            return new LevelBuilder(3, 3)
                .WithRoom(Kitchen, (0, 0), (0, 1), (0, 2))
                .WithBackgroundRoom(LivingRoom)
                .Build();
        }
    }
}
