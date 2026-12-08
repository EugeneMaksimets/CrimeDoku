using System;
using Crimedoku.Domain.Room;
using NUnit.Framework;

namespace Crimedoku.Tests.Domain.Room
{
    [TestFixture]
    public class RoomInfoTests
    {
        [Test]
        public void Constructor_ValidData_StoresRoomIdAndNameKey()
        {
            // Act
            RoomInfo info = new RoomInfo(3, "room.kitchen");

            // Assert
            Assert.AreEqual(3, info.RoomId);
            Assert.AreEqual("room.kitchen", info.NameKey);
        }

        // 0 is GridCell.NoRoom: a cell without a room, it can not have a name.
        [TestCase(0)]
        [TestCase(-1)]
        public void Constructor_RoomIdNotPositive_ThrowsArgumentOutOfRangeException(int invalidRoomId)
        {
            // Act & Assert
            ArgumentOutOfRangeException exception = Assert.Throws<ArgumentOutOfRangeException>(
                () => new RoomInfo(invalidRoomId, "room.kitchen"));
            Assert.AreEqual("roomId", exception.ParamName);
        }

        // null, empty and only spaces: none of them is a real key.
        [TestCase(null)]
        [TestCase("")]
        [TestCase("  ")]
        public void Constructor_NameKeyIsNullOrWhiteSpace_ThrowsArgumentException(string invalidNameKey)
        {
            // Act & Assert
            // ParamName tells which argument was wrong. ArgumentException takes the message
            // first and the parameter name second, so it is easy to mix them up.
            ArgumentException exception = Assert.Throws<ArgumentException>(
                () => new RoomInfo(3, invalidNameKey));
            Assert.AreEqual("nameKey", exception.ParamName);
        }
    }
}
