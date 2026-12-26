using System.Linq;
using Crimedoku.Infrastructure.Levels;
using Crimedoku.LevelEditor;
using Crimedoku.Tests.Infrastructure;
using NUnit.Framework;

namespace Crimedoku.Tests.LevelEditor
{
    /// <summary>
    /// Tests for LevelRooms: add and remove a room.
    /// </summary>
    [TestFixture]
    public class LevelRoomsTests
    {
        private LevelDto _level;

        [SetUp]
        public void SetUp()
        {
            _level = LevelJson.Read(TestLevelJson.Valid);
        }

        [Test]
        public void Add_TwoRooms_NewRoomHasNextId()
        {
            // Act
            int id = LevelRooms.Add(_level);

            // Assert
            Assert.AreEqual(3, id);
            Assert.AreEqual(3, _level.Rooms.Last().Id);
            Assert.AreEqual("room.room_3", _level.Rooms.Last().NameKey);
        }

        // Room 7 has cells but no name. The new room must not become its name.
        [Test]
        public void Add_GridHasRoomWithoutName_DoesNotTakeItsId()
        {
            _level.Grid[0][0] = 7;
            Assert.AreEqual(8, LevelRooms.Add(_level));
        }

        [Test]
        public void Remove_Room_ClearsItsCellsAndClues()
        {
            // Act
            LevelRooms.Remove(_level, 2);

            // Assert
            CollectionAssert.AreEqual(new[] { 1 }, _level.Rooms.Select(room => room.Id));
            CollectionAssert.AreEqual(
                new[] { new[] { 1, 1, 1 }, new[] { 0, 1, 1 }, new[] { 0, 0, 1 } },
                _level.Grid);
            Assert.IsFalse(_level.Clues.Any(clue => clue.RoomId == 2));
            Assert.AreEqual(5, _level.Clues.Count);
        }

        [Test]
        public void AddAndRemove_LevelWithNulls_DoNotThrow()
        {
            // Arrange
            _level.Rooms.Add(null);
            _level.Clues.Add(null);
            _level.Grid[0] = null;

            // Act & Assert
            Assert.DoesNotThrow(() => LevelRooms.Remove(_level, LevelRooms.Add(_level)));
        }
    }
}
