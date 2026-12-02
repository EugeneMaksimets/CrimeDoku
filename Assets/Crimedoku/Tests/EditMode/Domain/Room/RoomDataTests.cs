using NUnit.Framework;
using Crimedoku.Domain.Room;
using System.Collections.Generic;
using Crimedoku.Domain.Grid;
using System;
using System.Linq;

namespace Crimedoku.Tests.Domain.Room
{
    [TestFixture]
    public class RoomDataTests
    {
        [Test]
        public void CreateRoom_ValidData_ReturnsCorrectRoomId()
        {
            // Arrange
            HashSet<GridPosition> positions = new HashSet<GridPosition>
            {
                new GridPosition(0, 1),
                new GridPosition(0, 2),
                new GridPosition(0, 3)
            };

            int id = 1;

            // Act
            RoomData room = new RoomData(id, positions);

            // Assert
            Assert.AreEqual(id, room.RoomId);
        }

        [Test]
        public void CreateRoom_NegativeId_ThrowsArgumentOutOfRangeException()
        {
            // Arrange
            HashSet<GridPosition> positions = new HashSet<GridPosition>
            {
                new GridPosition(0, 1),
                new GridPosition(0, 2),
                new GridPosition(0, 3)
            };

            // Act
            int id = -1;

            // Assert
            Assert.Throws<ArgumentOutOfRangeException>(
                () => new RoomData(id, positions));
        }

        [Test]
        public void CreateRoom_ZeroId_ThrowsArgumentOutOfRangeException()
        {
            // Arrange
            HashSet<GridPosition> positions = new HashSet<GridPosition>
            {
                new GridPosition(0, 1)
            };

            // Act & Assert
            // 0 is reserved for GridCell.NoRoom
            Assert.Throws<ArgumentOutOfRangeException>(
                () => new RoomData(GridCell.NoRoom, positions));
        }

        [Test]
        public void CreateRoom_NullPositions_ThrowsArgumentNullException()
        {
            // Arrange
            HashSet<GridPosition> positions = null;
            int id = 1;

            // Act && Assert
            Assert.Throws<ArgumentNullException>(
                () => new RoomData(id, positions));
        }

        [Test]
        public void CreateRoom_EmptyPositions_ThrowsArgumentException()
        {
            // Arrange
            int id = 1;

            // Act && Assert
            Assert.Throws<ArgumentException>(
                () => new RoomData(id, new HashSet<GridPosition>()));
        }

        [Test]
        public void Contains_ExistingPosition_ReturnsTrue()
        {
            // Arrange
            HashSet<GridPosition> positions = new HashSet<GridPosition>
            {
                new GridPosition(0, 1),
                new GridPosition(0, 2),
                new GridPosition(0, 3)
            };

            int id = 1;

            GridPosition position = new GridPosition(0, 2);

            // Act
            RoomData room = new RoomData(id, positions);

            // Assert
            Assert.IsTrue(room.Contains(position));
        }

        [Test]
        public void Contains_NonExistingPosition_ReturnsFalse()
        {
            // Arrange
            HashSet<GridPosition> positions = new HashSet<GridPosition>
            {
                new GridPosition(0, 1),
                new GridPosition(0, 2),
                new GridPosition(0, 3)
            };

            int id = 1;

            GridPosition position = new GridPosition(1, 2);

            // Act
            RoomData room = new RoomData(id, positions);

            // Assert
            Assert.IsFalse(room.Contains(position));
        }

        [Test]
        public void CreateRoom_SourceCollectionModified_InternalPositionsRemainUnchanged()
        {
            // Arrange
            HashSet<GridPosition> positions = new HashSet<GridPosition>
            {
                new GridPosition(0, 1),
                new GridPosition(0, 2),
                new GridPosition(0, 3)
            };

            int id = 1;

            RoomData room = new RoomData(id, positions);

            GridPosition position = new GridPosition(1, 2);

            // Act
            positions.Add(position);

            // Assert
            Assert.IsFalse(room.Contains(position));
        }

        [Test]
        public void Positions_ValidRoom_ReturnsAllPositions()
        {
            // Arrange
            int id = 1;
            List<GridPosition> positions = new List<GridPosition>
            {
                new GridPosition(0, 1),
                new GridPosition(0, 2),
                new GridPosition(0, 3)
            };
            RoomData room = new RoomData(id, positions);

            // Act
            List<GridPosition> result = room.Positions.ToList();

            // Assert
            Assert.AreEqual(3, result.Count);
            Assert.Contains(positions[0], result);
            Assert.Contains(positions[1], result);
            Assert.Contains(positions[2], result);
        }

        [Test]
        public void Positions_DuplicateInput_StoredOnce()
        {
            // Arrange
            List<GridPosition> positions = new List<GridPosition>
            {
                new GridPosition(0, 0),
                new GridPosition(0, 0),
                new GridPosition(0, 1)
            };

            // Act
            RoomData room = new RoomData(1, positions);

            // Assert
            Assert.AreEqual(2, room.Positions.Count);
        }

        [Test]
        public void Positions_CastToHashSet_ReturnsNull()
        {
            // Arrange
            RoomData room = new RoomData(1, new[] { new GridPosition(0, 0), new GridPosition(0, 1) });

            // Act
            HashSet<GridPosition> internalSet = room.Positions as HashSet<GridPosition>;

            // Assert
            Assert.IsNull(internalSet, "Positions must not expose the internal HashSet.");
        }

        [Test]
        public void Positions_AddViaIList_ThrowsNotSupportedException()
        {
            // Arrange
            RoomData room = new RoomData(1, new[] { new GridPosition(0, 0) });
            IList<GridPosition> positions = (IList<GridPosition>)room.Positions;

            // Act & Assert
            Assert.Throws<NotSupportedException>(
                () => positions.Add(new GridPosition(9, 9)));
            Assert.IsFalse(room.Contains(new GridPosition(9, 9)));
        }

        [Test]
        public void Positions_SourceCollectionModified_PositionsRemainUnchanged()
        {
            // Arrange
            List<GridPosition> source = new List<GridPosition> { new GridPosition(0, 0) };
            RoomData room = new RoomData(1, source);

            // Act
            source.Add(new GridPosition(0, 1));

            // Assert
            Assert.AreEqual(1, room.Positions.Count);
        }
    }
}
