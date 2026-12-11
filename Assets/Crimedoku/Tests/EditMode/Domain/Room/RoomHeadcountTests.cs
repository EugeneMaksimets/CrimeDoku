using System;
using Crimedoku.Domain.Grid;
using Crimedoku.Domain.Level;
using Crimedoku.Domain.Placement;
using Crimedoku.Domain.Room;
using Crimedoku.Tests.Domain.TestUtils;
using NUnit.Framework;

namespace Crimedoku.Tests.Domain.Room
{
    /// <summary>
    /// Tests for RoomHeadcount: who stands in a room, and is anybody still in the hand.
    /// Most tests use the map below. Row y = 0 is at the bottom (south).
    ///
    ///     y=2   T L L
    ///     y=1   K L L
    ///     y=0   K L L
    ///          x=0 1 2
    ///
    /// K = kitchen (room 2), L = living room (room 1), T = a table (Blocked) in the kitchen.
    /// Characters come from LevelBuilder: ids 1, 2, 3, character 1 is the victim.
    /// </summary>
    [TestFixture]
    public class RoomHeadcountTests
    {
        private const int Kitchen = 2;
        private const int LivingRoom = 1;

        // ---------- Who is in the room ----------

        [Test]
        public void Take_NobodyInRoom_ReturnsEmptyList()
        {
            // Arrange
            // Everybody is in the living room. (1, 0) is next to the kitchen, behind the wall.
            LevelData level = CreateLevel((1, 1, 0), (2, 1, 1), (3, 2, 2));

            // Act
            RoomHeadcount headcount = RoomHeadcount.Take(level, level.Solution, Kitchen);

            // Assert
            Assert.IsEmpty(headcount.CharacterIds);
            Assert.IsFalse(headcount.AnyoneInHand);
        }

        [Test]
        public void Take_TwoInRoom_ReturnsBothInOrderOfLevelCharacters()
        {
            // Arrange
            // The solution lists character 3 first, but the result follows level.Characters.
            LevelData level = CreateLevel((3, 0, 1), (1, 0, 0), (2, 1, 1));

            // Act
            RoomHeadcount headcount = RoomHeadcount.Take(level, level.Solution, Kitchen);

            // Assert
            CollectionAssert.AreEqual(new[] { 1, 3 }, headcount.CharacterIds);
        }

        [Test]
        public void Take_VictimInRoom_IsCounted()
        {
            // Arrange
            // Character 1 is the victim. The player sees the victim as a person in the room.
            LevelData level = CreateLevel((1, 0, 0), (2, 1, 1), (3, 2, 2));

            // Act
            RoomHeadcount headcount = RoomHeadcount.Take(level, level.Solution, Kitchen);

            // Assert
            CollectionAssert.AreEqual(new[] { 1 }, headcount.CharacterIds);
        }

        [Test]
        public void Take_CharacterOnTableInRoom_IsCounted()
        {
            // Arrange
            // Only a broken Solution can put a character on a table.
            // The table belongs to the kitchen, so the character is in the kitchen.
            LevelData level = CreateLevel((2, 0, 2), (1, 1, 1), (3, 2, 0));

            // Act
            RoomHeadcount headcount = RoomHeadcount.Take(level, level.Solution, Kitchen);

            // Assert
            CollectionAssert.AreEqual(new[] { 2 }, headcount.CharacterIds);
        }

        [Test]
        public void Take_RoomNotInLevel_ReturnsEmptyList()
        {
            // Arrange
            LevelData level = CreateLevel((1, 0, 0), (2, 1, 1), (3, 2, 2));

            // Act
            RoomHeadcount headcount = RoomHeadcount.Take(level, level.Solution, 99);

            // Assert
            Assert.IsEmpty(headcount.CharacterIds);
        }

        // ---------- The hand ----------

        [Test]
        public void Take_LastCharacterInHand_AnyoneInHandIsTrue()
        {
            // Arrange
            // Character 3 (the last one in level.Characters) is not in the solution.
            LevelData level = CreateLevel((1, 1, 1), (2, 2, 2));

            // Act
            RoomHeadcount headcount = RoomHeadcount.Take(level, level.Solution, Kitchen);

            // Assert
            Assert.IsTrue(headcount.AnyoneInHand);
        }

        [Test]
        public void Take_FirstCharacterInHand_AnyoneInHandIsTrue()
        {
            // Arrange
            // Character 1 (the first one) is in the hand, the others are placed after it.
            // Catches a bug where a later placed character sets the flag back to false.
            LevelData level = CreateLevel((2, 1, 1), (3, 2, 2));

            // Act
            RoomHeadcount headcount = RoomHeadcount.Take(level, level.Solution, Kitchen);

            // Assert
            Assert.IsTrue(headcount.AnyoneInHand);
        }

        [Test]
        public void Take_CharacterInHand_IsNotCountedInRoom()
        {
            // Arrange
            // Character 1 is in the hand. TryGetPosition gives the default position (0, 0)
            // for it, and (0, 0) is in the kitchen. The hand is not a cell of the map,
            // so character 1 must not be in the list.
            LevelData level = CreateLevel((2, 1, 1), (3, 2, 2));

            // Act
            RoomHeadcount headcount = RoomHeadcount.Take(level, level.Solution, Kitchen);

            // Assert
            Assert.IsEmpty(headcount.CharacterIds);
        }

        [TestCase(5, 5)]
        [TestCase(-1, 0)]
        [TestCase(0, 3)]
        public void Take_CharacterOutsideGrid_NotInRoomAndNotInHand(int x, int y)
        {
            // Arrange
            // Only a Solution can have such a cell: a mistake of the level designer.
            // The character is placed (so not in the hand), but it is in no room.
            LevelData level = CreateLevel((1, x, y), (2, 1, 1), (3, 2, 2));

            // Act
            RoomHeadcount headcount = RoomHeadcount.Take(level, level.Solution, Kitchen);

            // Assert
            Assert.IsEmpty(headcount.CharacterIds);
            Assert.IsFalse(headcount.AnyoneInHand);
        }

        // ---------- With PlacementState ----------

        [Test]
        public void Take_PlayerPlacedOneInRoom_ReturnsItAndAnyoneInHand()
        {
            // Arrange
            // The solution is different on purpose: the result must come from the placement.
            LevelData level = CreateLevel((1, 0, 0), (2, 1, 1), (3, 2, 2));
            PlacementState placement = new PlacementState(level);
            placement.Place(2, new GridPosition(0, 1));
            placement.Place(3, new GridPosition(2, 2));

            // Act
            RoomHeadcount headcount = RoomHeadcount.Take(level, placement, Kitchen);

            // Assert
            CollectionAssert.AreEqual(new[] { 2 }, headcount.CharacterIds);
            Assert.IsTrue(headcount.AnyoneInHand);
        }

        [Test]
        public void Take_EverybodyInHand_ReturnsEmptyListAndAnyoneInHand()
        {
            // Arrange
            LevelData level = CreateLevel((1, 0, 0), (2, 1, 1), (3, 2, 2));
            PlacementState placement = new PlacementState(level);

            // Act
            RoomHeadcount headcount = RoomHeadcount.Take(level, placement, Kitchen);

            // Assert
            Assert.IsEmpty(headcount.CharacterIds);
            Assert.IsTrue(headcount.AnyoneInHand);
        }

        // ---------- Arguments ----------

        [Test]
        public void Take_NullLevel_ThrowsArgumentNullException()
        {
            // Arrange
            LevelData level = CreateLevel((1, 0, 0));

            // Act
            var exception = Assert.Throws<ArgumentNullException>(
                () => RoomHeadcount.Take(null, level.Solution, Kitchen));

            // Assert
            Assert.AreEqual("level", exception.ParamName);
        }

        [Test]
        public void Take_NullPositions_ThrowsArgumentNullException()
        {
            // Arrange
            LevelData level = CreateLevel((1, 0, 0));

            // Act
            var exception = Assert.Throws<ArgumentNullException>(
                () => RoomHeadcount.Take(level, null, Kitchen));

            // Assert
            Assert.AreEqual("positions", exception.ParamName);
        }

        [TestCase(0)]
        [TestCase(-1)]
        public void Take_ZeroOrNegativeRoomId_ThrowsArgumentOutOfRangeException(int roomId)
        {
            // Arrange
            // 0 is GridCell.NoRoom: asking "who is in no room?" is a bug in the code.
            LevelData level = CreateLevel((1, 0, 0));

            // Act
            var exception = Assert.Throws<ArgumentOutOfRangeException>(
                () => RoomHeadcount.Take(level, level.Solution, roomId));

            // Assert
            Assert.AreEqual("roomId", exception.ParamName);
        }

        [Test]
        public void Take_CharacterOnCellWithoutRoom_IsNotCounted()
        {
            // Arrange
            // No background room: every cell except the kitchen (0, 0) has no room (a broken level).
            LevelData level = new LevelBuilder(3, 3)
                .WithRoom(Kitchen, (0, 0))
                .WithSolution((1, 1, 1), (2, 2, 2), (3, 0, 0))
                .Build();

            // Act
            RoomHeadcount headcount = RoomHeadcount.Take(level, level.Solution, Kitchen);

            // Assert
            CollectionAssert.AreEqual(new[] { 3 }, headcount.CharacterIds);
        }

        [Test]
        public void CharacterIds_CanNotBeChangedFromOutside()
        {
            // Arrange
            LevelData level = CreateLevel((1, 0, 0), (2, 1, 1), (3, 2, 2));

            // Act
            RoomHeadcount headcount = RoomHeadcount.Take(level, level.Solution, Kitchen);

            // Assert
            // A plain List could be cast back and changed. A read-only wrapper can not.
            Assert.IsNotInstanceOf<System.Collections.Generic.List<int>>(headcount.CharacterIds);
        }

        // ---------- Helpers ----------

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
