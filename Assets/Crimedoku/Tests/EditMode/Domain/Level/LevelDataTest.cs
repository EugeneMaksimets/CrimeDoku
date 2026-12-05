using System;
using System.Collections.Generic;
using System.Linq;
using Crimedoku.Domain.Character;
using Crimedoku.Domain.Grid;
using Crimedoku.Domain.Level;
using Crimedoku.Domain.Room;
using Crimedoku.Tests.Domain.TestUtils;
using NUnit.Framework;

namespace Crimedoku.Tests.Domain.Level
{
    [TestFixture]
    public class LevelDataTest
    {
        // Tests about rooms do not care about characters. LevelData does not check
        // their number (LevelValidator does), so one character is enough.
        private static readonly CharacterData[] AnyCharacters = TestCharacters.CreateMany(1);

        // ---------- Construction ----------

        [Test]
        public void Create_NullGrid_ThrowsArgumentNullException()
        {
            // Act & Assert
            Assert.Throws<ArgumentNullException>(() => new LevelData(null, AnyCharacters));
        }

        [Test]
        public void Create_ValidGrid_KeepsGridReference()
        {
            // Arrange
            GridData grid = CreateGrid(new[,] { { 1 } });

            // Act
            LevelData level = CreateLevel(grid);

            // Assert
            Assert.AreSame(grid, level.Grid);
        }

        // ---------- Characters ----------

        [Test]
        public void Create_NullCharacters_ThrowsArgumentNullException()
        {
            // Arrange
            GridData grid = CreateGrid(new[,] { { 1 } });

            // Act & Assert
            Assert.Throws<ArgumentNullException>(() => new LevelData(grid, null));
        }

        [Test]
        public void Create_CharactersWithNull_ThrowsArgumentException()
        {
            // Arrange
            GridData grid = CreateGrid(new[,] { { 1 } });
            CharacterData[] characters = { TestCharacters.Create(1), null };

            // Act & Assert
            Assert.Throws<ArgumentException>(() => new LevelData(grid, characters));
        }

        [Test]
        public void Create_EmptyCharacters_DoesNotThrow()
        {
            // Arrange
            // An empty list is a mistake of the level designer, not a bug.
            // LevelValidator reports it, so LevelData must accept it.
            GridData grid = CreateGrid(new[,] { { 1 } });

            // Act
            LevelData level = new LevelData(grid, new CharacterData[0]);

            // Assert
            Assert.AreEqual(0, level.Characters.Count);
        }

        [Test]
        public void Create_Characters_KeepsThemInSameOrder()
        {
            // Arrange
            GridData grid = CreateGrid(new[,] { { 1 } });
            CharacterData[] characters = TestCharacters.CreateMany(3, 1, 2);

            // Act
            LevelData level = new LevelData(grid, characters);

            // Assert
            CollectionAssert.AreEqual(characters, level.Characters);
        }

        [Test]
        public void Create_SourceCharactersModified_LevelCharactersRemainUnchanged()
        {
            // Arrange
            GridData grid = CreateGrid(new[,] { { 1 } });
            CharacterData[] characters = TestCharacters.CreateMany(1, 2);
            LevelData level = new LevelData(grid, characters);

            // Act
            characters[0] = TestCharacters.Create(99);

            // Assert
            Assert.AreEqual(1, level.Characters[0].Id);
        }

        [Test]
        public void Characters_AddViaIList_ThrowsNotSupportedException()
        {
            // Arrange
            LevelData level = CreateLevel(CreateGrid(new[,] { { 1 } }));
            IList<CharacterData> characters = (IList<CharacterData>)level.Characters;

            // Act & Assert
            Assert.Throws<NotSupportedException>(() => characters.Add(TestCharacters.Create(2)));
            Assert.AreEqual(1, level.Characters.Count);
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
            LevelData level = CreateLevel(grid);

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
            LevelData level = CreateLevel(grid);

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
            LevelData level = CreateLevel(grid);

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
            LevelData level = CreateLevel(grid);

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
            LevelData level = CreateLevel(grid);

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
            LevelData level = CreateLevel(grid);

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
            LevelData level = CreateLevel(new GridData(cells));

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
            LevelData level = CreateLevel(CreateGrid(new[,] { { 1 } }));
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
            LevelData level = CreateLevel(CreateGrid(new[,]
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
            LevelData level = CreateLevel(CreateGrid(new[,] { { 1 } }));

            // Act
            level.TryGetRoom(1, out RoomData room);

            // Assert
            Assert.AreSame(level.Rooms[0], room);
        }

        [Test]
        public void TryGetRoom_MissingId_ReturnsFalseAndNull()
        {
            // Arrange
            LevelData level = CreateLevel(CreateGrid(new[,] { { 1 } }));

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
            LevelData level = CreateLevel(CreateGrid(new[,]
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

        private static LevelData CreateLevel(GridData grid)
        {
            return new LevelData(grid, AnyCharacters);
        }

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
