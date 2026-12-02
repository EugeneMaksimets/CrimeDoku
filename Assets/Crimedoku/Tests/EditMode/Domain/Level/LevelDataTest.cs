using System;
using System.Collections.Generic;
using System.Linq;
using Crimedoku.Domain.Grid;
using Crimedoku.Domain.Level;
using Crimedoku.Domain.Room;
using NUnit.Framework;

namespace Crimedoku.Tests.Domain.Level
{
    [TestFixture]
    public class LevelDataTest
    {
        // ---------- Construction ----------

        [Test]
        public void Create_NullGrid_ThrowsArgumentNullException()
        {
            // Act & Assert
            Assert.Throws<ArgumentNullException>(() => new LevelData(null));
        }

        [Test]
        public void Create_ValidGrid_KeepsGridReference()
        {
            // Arrange
            GridData grid = CreateGrid(new[,] { { 1 } });

            // Act
            LevelData level = new LevelData(grid);

            // Assert
            Assert.AreSame(grid, level.Grid);
        }

        // ---------- Rooms are derived from the grid ----------

        [Test]
        public void Create_GridWithoutRooms_HasNoRooms()
        {
            // Arrange
            GridData grid = CreateGrid(new[,]
            {
                { 0, 0 },
                { 0, 0 }
            });

            // Act
            LevelData level = new LevelData(grid);

            // Assert
            Assert.AreEqual(0, level.Rooms.Count);
        }

        [Test]
        public void Create_GridWithRooms_BuildsOneRoomPerId()
        {
            // Arrange
            // First index is X: cells (0,0), (0,1) -> room 1; (1,0) -> room 2; (1,1) -> no room
            GridData grid = CreateGrid(new[,]
            {
                { 1, 1 },
                { 2, 0 }
            });

            // Act
            LevelData level = new LevelData(grid);

            // Assert
            Assert.AreEqual(2, level.Rooms.Count);
        }

        [Test]
        public void Create_GridWithRooms_RoomContainsExactlyItsCells()
        {
            // Arrange
            GridData grid = CreateGrid(new[,]
            {
                { 1, 1 },
                { 2, 0 }
            });

            // Act
            LevelData level = new LevelData(grid);

            // Assert
            RoomData roomOne = level.Rooms.Single(room => room.RoomId == 1);
            CollectionAssert.AreEquivalent(
                new[] { new GridPosition(0, 0), new GridPosition(0, 1) },
                roomOne.Positions);

            RoomData roomTwo = level.Rooms.Single(room => room.RoomId == 2);
            CollectionAssert.AreEquivalent(
                new[] { new GridPosition(1, 0) },
                roomTwo.Positions);
        }

        [Test]
        public void Create_CellsWithoutRoom_AreNotInAnyRoom()
        {
            // Arrange
            GridData grid = CreateGrid(new[,]
            {
                { 1, 0 },
                { 0, 0 }
            });

            // Act
            LevelData level = new LevelData(grid);

            // Assert
            Assert.AreEqual(1, level.Rooms.Count);
            Assert.AreEqual(1, level.Rooms[0].Positions.Count);
        }

        [Test]
        public void Create_DisconnectedCellsWithSameId_FormOneRoom()
        {
            // Arrange
            // Connectivity is a game rule checked by LevelValidator, not by LevelData.
            GridData grid = CreateGrid(new[,]
            {
                { 1, 0, 1 },
                { 0, 0, 0 },
                { 0, 0, 0 }
            });

            // Act
            LevelData level = new LevelData(grid);

            // Assert
            Assert.AreEqual(1, level.Rooms.Count);
            Assert.AreEqual(2, level.Rooms[0].Positions.Count);
        }

        [Test]
        public void Create_RoomsAreSortedById()
        {
            // Arrange
            // Room 3 is met first when scanning the grid, room 1 last.
            GridData grid = CreateGrid(new[,]
            {
                { 3, 2 },
                { 2, 1 }
            });

            // Act
            LevelData level = new LevelData(grid);

            // Assert
            CollectionAssert.AreEqual(
                new[] { 1, 2, 3 },
                level.Rooms.Select(room => room.RoomId).ToArray());
        }

        [Test]
        public void Create_SourceCellsModified_RoomsRemainUnchanged()
        {
            // Arrange
            GridCell[,] cells = new GridCell[2, 2];
            cells[0, 0] = new GridCell(GridCellType.Normal, 1);
            LevelData level = new LevelData(new GridData(cells));

            // Act
            cells[0, 1] = new GridCell(GridCellType.Normal, 2);

            // Assert
            Assert.AreEqual(1, level.Rooms.Count);
        }

        // ---------- Immutability ----------

        [Test]
        public void Rooms_AddViaIList_ThrowsNotSupportedException()
        {
            // Arrange
            LevelData level = new LevelData(CreateGrid(new[,] { { 1 } }));
            IList<RoomData> rooms = (IList<RoomData>)level.Rooms;
            RoomData extraRoom = new RoomData(2, new[] { new GridPosition(0, 0) });

            // Act & Assert
            Assert.Throws<NotSupportedException>(() => rooms.Add(extraRoom));
            Assert.AreEqual(1, level.Rooms.Count);
        }

        // ---------- TryGetRoom ----------

        [Test]
        public void TryGetRoom_ExistingId_ReturnsTrueAndRoom()
        {
            // Arrange
            LevelData level = new LevelData(CreateGrid(new[,]
            {
                { 1, 2 },
                { 0, 0 }
            }));

            // Act
            bool found = level.TryGetRoom(2, out RoomData room);

            // Assert
            Assert.IsTrue(found);
            Assert.IsNotNull(room);
            Assert.AreEqual(2, room.RoomId);
            Assert.IsTrue(room.Contains(new GridPosition(0, 1)));
        }

        [Test]
        public void TryGetRoom_ReturnsSameInstanceAsRooms()
        {
            // Arrange
            LevelData level = new LevelData(CreateGrid(new[,] { { 1 } }));

            // Act
            level.TryGetRoom(1, out RoomData room);

            // Assert
            Assert.AreSame(level.Rooms[0], room);
        }

        [Test]
        public void TryGetRoom_MissingId_ReturnsFalseAndNull()
        {
            // Arrange
            LevelData level = new LevelData(CreateGrid(new[,] { { 1 } }));

            // Act
            bool found = level.TryGetRoom(5, out RoomData room);

            // Assert
            Assert.IsFalse(found);
            Assert.IsNull(room);
        }

        [Test]
        public void TryGetRoom_NoRoomId_ReturnsFalse()
        {
            // Arrange
            LevelData level = new LevelData(CreateGrid(new[,]
            {
                { 0, 1 },
                { 0, 0 }
            }));

            // Act
            bool found = level.TryGetRoom(GridCell.NoRoom, out RoomData room);

            // Assert
            Assert.IsFalse(found);
            Assert.IsNull(room);
        }

        // ---------- Helpers ----------

        /// <summary>
        /// Creates a grid from room ids. First index is X, second is Y. 0 means no room.
        /// </summary>
        private static GridData CreateGrid(int[,] roomIds)
        {
            GridCell[,] cells = new GridCell[roomIds.GetLength(0), roomIds.GetLength(1)];
            for (int x = 0; x < roomIds.GetLength(0); x++)
            {
                for (int y = 0; y < roomIds.GetLength(1); y++)
                    cells[x, y] = new GridCell(GridCellType.Normal, roomIds[x, y]);
            }

            return new GridData(cells);
        }
    }
}
