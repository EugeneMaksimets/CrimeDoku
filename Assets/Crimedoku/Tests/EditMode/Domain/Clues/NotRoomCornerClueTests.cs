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
    /// Tests for NotRoomCornerClue: "the character did not stand in a corner of a room".
    /// Most tests use the map below. Row y = 0 is at the bottom (south).
    ///
    ///     y=2   K K H H
    ///     y=1   K K K H
    ///     y=0   K K K K
    ///         x=0 1 2 3
    ///
    /// K = kitchen (room 1, an L shape), H = hall (room 2).
    /// Kitchen corners: (0, 0), (3, 0), (0, 2), (1, 2), (2, 1).
    /// Kitchen cells that are not corners: (1, 0), (2, 0), (0, 1), (1, 1).
    /// Every hall cell is a corner. All the corner rules are tested in GridDataTests,
    /// here we check how the clue uses them.
    /// Characters come from LevelBuilder: ids 1..4. The clue is about character 2.
    /// </summary>
    [TestFixture]
    public class NotRoomCornerClueTests
    {
        private const int Kitchen = 1;
        private const int Hall = 2;

        // ---------- Construction ----------

        [Test]
        public void Constructor_WithRoom_StoresAllValues()
        {
            // Act
            NotRoomCornerClue clue = new NotRoomCornerClue(2, "clue.not_room_corner", Hall);

            // Assert
            Assert.AreEqual(2, clue.CharacterId);
            Assert.AreEqual("clue.not_room_corner", clue.TextKey);
            Assert.AreEqual(Hall, clue.RoomId);
        }

        [Test]
        public void Constructor_WithoutRoom_RoomIdIsNull()
        {
            // Act
            NotRoomCornerClue clue = new NotRoomCornerClue(2, "clue.not_room_corner");

            // Assert
            Assert.IsNull(clue.RoomId);
        }

        [TestCase(0)]
        [TestCase(-1)]
        public void Constructor_RoomIdNotPositive_ThrowsArgumentOutOfRangeException(int roomId)
        {
            // Act && Assert
            // 0 is GridCell.NoRoom. "Any room" is null, not 0.
            Assert.Throws<ArgumentOutOfRangeException>(() =>
            {
                new NotRoomCornerClue(2, "clue.not_room_corner", roomId);
            });
        }

        [Test]
        public void Constructor_ImplementsIRoomClue()
        {
            // Act
            IRoomClue clue = new NotRoomCornerClue(2, "clue.not_room_corner", Hall);

            // Assert
            // LevelValidator reads the room through IRoomClue.
            Assert.AreEqual(Hall, clue.RoomId);
        }

        // ---------- Without a room: "in a corner of his room" ----------

        [Test]
        public void Evaluate_CharacterInHand_ReturnsUnknown()
        {
            // Arrange
            LevelData level = CreateLevel((1, 0, 0));

            // Act
            ClueStatus status = new NotRoomCornerClue(2, "clue.not_room_corner").Evaluate(level, level.Solution);

            // Assert
            Assert.AreEqual(ClueStatus.Unknown, status);
        }

        // (0, 0): map corner. (1, 2): map edge + hall. (2, 1): only the hall, no map edge.
        // (3, 2): a corner of the hall, so any room really means any room.
        [TestCase(0, 0)]
        [TestCase(1, 2)]
        [TestCase(2, 1)]
        [TestCase(3, 2)]
        public void Evaluate_AnyRoomInCorner_ReturnsViolated(int x, int y)
        {
            // Arrange
            LevelData level = CreateLevel((2, x, y));

            // Act
            ClueStatus status = new NotRoomCornerClue(2, "clue.not_room_corner").Evaluate(level, level.Solution);

            // Assert
            Assert.AreEqual(ClueStatus.Violated, status);
        }

        // (1, 1): no walls. (1, 0): one wall. (0, 1): one wall.
        [TestCase(1, 1)]
        [TestCase(1, 0)]
        [TestCase(0, 1)]
        public void Evaluate_AnyRoomNotInCorner_ReturnsSatisfied(int x, int y)
        {
            // Arrange
            LevelData level = CreateLevel((2, x, y));

            // Act
            ClueStatus status = new NotRoomCornerClue(2, "clue.not_room_corner").Evaluate(level, level.Solution);

            // Assert
            Assert.AreEqual(ClueStatus.Satisfied, status);
        }

        // ---------- With a room: "in a corner of the kitchen" ----------

        [Test]
        public void Evaluate_InCornerOfNamedRoom_ReturnsViolated()
        {
            // Arrange
            LevelData level = CreateLevel((2, 2, 1));

            // Act
            ClueStatus status = new NotRoomCornerClue(2, "clue.not_room_corner", Kitchen).Evaluate(level, level.Solution);

            // Assert
            Assert.AreEqual(ClueStatus.Violated, status);
        }

        [Test]
        public void Evaluate_InNamedRoomNotInCorner_ReturnsSatisfied()
        {
            // Arrange
            LevelData level = CreateLevel((2, 1, 1));

            // Act
            ClueStatus status = new NotRoomCornerClue(2, "clue.not_room_corner", Kitchen).Evaluate(level, level.Solution);

            // Assert
            Assert.AreEqual(ClueStatus.Satisfied, status);
        }

        [Test]
        public void Evaluate_InCornerOfOtherRoom_ReturnsSatisfied()
        {
            // Arrange
            // (3, 2) is a corner, but of the hall, not of the kitchen.
            // "Was not in a corner of the kitchen" is true for a man in the hall.
            LevelData level = CreateLevel((2, 3, 2));

            // Act
            ClueStatus status = new NotRoomCornerClue(2, "clue.not_room_corner", Kitchen).Evaluate(level, level.Solution);

            // Assert
            Assert.AreEqual(ClueStatus.Satisfied, status);
        }

        [Test]
        public void Evaluate_NotInCornerOfOtherRoom_ReturnsSatisfied()
        {
            // Arrange
            // The clue names the hall, he is in the kitchen and not in a corner.
            LevelData level = CreateLevel((2, 1, 1));

            // Act
            ClueStatus status = new NotRoomCornerClue(2, "clue.not_room_corner", Hall).Evaluate(level, level.Solution);

            // Assert
            Assert.AreEqual(ClueStatus.Satisfied, status);
        }

        // ---------- Other cases ----------

        [Test]
        public void Evaluate_OtherCharacterInCorner_UsesOwnCell()
        {
            // Arrange
            // Character 3 is in a corner, character 2 (the clue) is not.
            // Catches "is anybody there?" bugs.
            LevelData level = CreateLevel((2, 1, 1), (3, 0, 0));

            // Act
            ClueStatus status = new NotRoomCornerClue(2, "clue.not_room_corner").Evaluate(level, level.Solution);

            // Assert
            Assert.AreEqual(ClueStatus.Satisfied, status);
        }

        [Test]
        public void Evaluate_TableNextToCharacter_IsNotWall()
        {
            // Arrange
            // (1, 0) has the map edge in the South and a table in the North at (1, 1).
            // A table is a part of the room, so this is still not a corner.
            LevelData level = new LevelBuilder(4, 3)
                .WithRoom(Hall, (3, 1), (2, 2), (3, 2))
                .WithBlockedCell(Kitchen, (1, 1))
                .WithBackgroundRoom(Kitchen)
                .WithSolution((2, 1, 0))
                .Build();

            // Act
            ClueStatus status = new NotRoomCornerClue(2, "clue.not_room_corner").Evaluate(level, level.Solution);

            // Assert
            Assert.AreEqual(ClueStatus.Satisfied, status);
        }

        [TestCase(5, 5)]
        [TestCase(-1, 0)]
        [TestCase(0, 3)]
        public void Evaluate_CharacterOutsideGrid_ReturnsViolatedAndDoesNotThrow(int x, int y)
        {
            // Arrange
            // Only a broken Solution can have such a cell. Broken data never makes a clue true.
            LevelData level = CreateLevel((2, x, y));

            // Act
            ClueStatus status = new NotRoomCornerClue(2, "clue.not_room_corner").Evaluate(level, level.Solution);

            // Assert
            Assert.AreEqual(ClueStatus.Violated, status);
        }

        [Test]
        public void Evaluate_CellWithoutRoom_ReturnsViolatedAndDoesNotThrow()
        {
            // Arrange
            // A broken level: no room on any cell. IsRoomCorner would throw here,
            // so the clue must check the room first.
            LevelData level = new LevelBuilder(4, 3)
                .WithSolution((2, 0, 0))
                .Build();

            // Act
            ClueStatus status = new NotRoomCornerClue(2, "clue.not_room_corner").Evaluate(level, level.Solution);

            // Assert
            Assert.AreEqual(ClueStatus.Violated, status);
        }

        // ---------- PlacementState ----------
        // The solution is different on purpose: the clue must read the positions it gets.

        [Test]
        public void Evaluate_PlayerPutCharacterInCorner_ReturnsViolated()
        {
            // Arrange
            LevelData level = CreateLevel((2, 1, 1));
            PlacementState placement = new PlacementState(level);
            placement.Place(2, new GridPosition(2, 1));

            // Act
            ClueStatus status = new NotRoomCornerClue(2, "clue.not_room_corner").Evaluate(level, placement);

            // Assert
            Assert.AreEqual(ClueStatus.Violated, status);
        }

        [Test]
        public void Evaluate_PlayerPutCharacterNotInCorner_ReturnsSatisfied()
        {
            // Arrange
            LevelData level = CreateLevel((2, 2, 1));
            PlacementState placement = new PlacementState(level);
            placement.Place(2, new GridPosition(1, 1));

            // Act
            ClueStatus status = new NotRoomCornerClue(2, "clue.not_room_corner").Evaluate(level, placement);

            // Assert
            Assert.AreEqual(ClueStatus.Satisfied, status);
        }

        // The map from the summary at the top.
        private static LevelData CreateLevel(params (int characterId, int x, int y)[] solution)
        {
            return new LevelBuilder(4, 3)
                .WithRoom(Hall, (3, 1), (2, 2), (3, 2))
                .WithBackgroundRoom(Kitchen)
                .WithSolution(solution)
                .Build();
        }
    }
}
