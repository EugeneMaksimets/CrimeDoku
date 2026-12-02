
using NUnit.Framework;
using System.Collections.Generic;
using System;
using Crimedoku.Domain.Room;
using Crimedoku.Domain.Grid;
using Crimedoku.Domain.Level;

namespace Crimedoku.Tests.Domain.Level
{
    [TestFixture]
    public class LevelDataTest
    {
        [Test]
        public void CreateLevel_ValidData_ReturnsCorrectGrid()
        {
            // Arrange
            int id = 1;

            HashSet<GridPosition> positions = new HashSet<GridPosition>
            {
                new GridPosition(0, 0),
                new GridPosition(0, 1),
                new GridPosition(0, 2)
            };

            GridCell[,] gridCell = new GridCell[,]
            {
                {
                    new GridCell(GridCellType.Normal, 1),
                    new GridCell(GridCellType.Normal, 1),
                    new GridCell(GridCellType.Normal, 1)
                }
            };

            GridData data = new GridData(gridCell);
            RoomData room = new RoomData(id, positions);
            List<RoomData> rooms = new List<RoomData> { room };

            // Act
            LevelData level = new LevelData(data, rooms);

            // Assert
            Assert.AreSame(data, level.Grid);
        }

        [Test]
        public void CreateLevel_ValidRooms_ReturnsCorrectRooms()
        {
            // Arrange
            int id = 1;

            HashSet<GridPosition> positions = new HashSet<GridPosition>
            {
                new GridPosition(0, 0),
                new GridPosition(0, 1),
                new GridPosition(0, 2)
            };

            GridCell[,] gridCell = new GridCell[,]
            {
                {
                    new GridCell(GridCellType.Normal, 1),
                    new GridCell(GridCellType.Normal, 1),
                    new GridCell(GridCellType.Normal, 1)
                }
            };

            GridData data = new GridData(gridCell);
            RoomData room = new RoomData(id, positions);
            List<RoomData> rooms = new List<RoomData> { room };

            // Act
            LevelData level = new LevelData(data, rooms);

            // Assert
            Assert.AreSame(room, level.Rooms[0]);
        }

        [Test]
        public void CreateLevel_SourceCollectionModified_InternalRoomsRemainUnchanged()
        {
            // Arrange
            int id = 1;

            HashSet<GridPosition> positions = new HashSet<GridPosition>
            {
                new GridPosition(0, 0),
                new GridPosition(0, 1),
                new GridPosition(0, 2)
            };

            GridCell[,] gridCell = new GridCell[,]
            {
                {
                    new GridCell(GridCellType.Normal, 1),
                    new GridCell(GridCellType.Normal, 1),
                    new GridCell(GridCellType.Normal, 1)
                }
            };

            GridData data = new GridData(gridCell);
            RoomData room = new RoomData(id, positions);
            List<RoomData> rooms = new List<RoomData> { room };
            LevelData level = new LevelData(data, rooms);

            // Act
            rooms.Add(new RoomData(2, new HashSet<GridPosition> { new GridPosition(1, 1) }));

            // Assert
            Assert.AreEqual(1, level.Rooms.Count);
        }

        [Test]
        public void CreateLevel_RoomsModified_OriginalCollectionRemainsUnchanged()
        {
            // Arrange
            int id = 1;

            HashSet<GridPosition> positions = new HashSet<GridPosition>
            {
                new GridPosition(0, 0),
                new GridPosition(0, 1),
                new GridPosition(0, 2)
            };

            GridCell[,] gridCell = new GridCell[,]
            {
                {
                    new GridCell(GridCellType.Normal, 1),
                    new GridCell(GridCellType.Normal, 1),
                    new GridCell(GridCellType.Normal, 1)
                }
            };

            GridData data = new GridData(gridCell);
            RoomData room = new RoomData(id, positions);
            List<RoomData> rooms = new List<RoomData> { room };
            LevelData level = new LevelData(data, rooms);
            IList<RoomData> roomsList = (IList<RoomData>)level.Rooms;

            // Act
            RoomData newRoom = new RoomData(2, new HashSet<GridPosition> {new GridPosition(1, 1)});

            // Assert
            Assert.Throws<NotSupportedException>(
                () => roomsList.Add(newRoom));
            Assert.AreEqual(1, rooms.Count);
        }

        [Test]
        public void CreateLevel_NullGrid_ThrowsArgumentNullException()
        {
            // Arrange
            int id = 1;
            HashSet<GridPosition> positions = new HashSet<GridPosition>
            {
                new GridPosition(0, 0),
                new GridPosition(0, 1),
                new GridPosition(0, 2)
            };

            GridData data = null;
            RoomData room = new RoomData(id, positions);
            List<RoomData> rooms = new List<RoomData>
            {
                room
            };

            // Act && Assert
            Assert.Throws<ArgumentNullException>(
                () => new LevelData(data, rooms)
            );
        }

        [Test]
        public void CreateLevel_NullRooms_ThrowsArgumentNullException()
        {
            // Arrange
            List<RoomData> rooms = null;
            GridCell[,] gridCell = new GridCell[,]
            {
                {
                    new GridCell(GridCellType.Normal, 1),
                    new GridCell(GridCellType.Normal, 1),
                    new GridCell(GridCellType.Normal, 1)
                }
            };
            GridData data = new GridData(gridCell);

            // Act && Assert
            Assert.Throws<ArgumentNullException>(
                () => new LevelData(data, rooms)
            );
        }

        [Test]
        public void CreateLevel_EmptyRooms_CreatesLevelSuccessfully()
        {
            // Arrange
            List<RoomData> rooms = new List<RoomData>();
            GridCell[,] gridCell = new GridCell[,]
            {
                {
                    new GridCell(GridCellType.Normal, 1),
                    new GridCell(GridCellType.Normal, 1),
                    new GridCell(GridCellType.Normal, 1)
                }
            };
            GridData data = new GridData(gridCell);

            // Act
            LevelData level = new LevelData(data, rooms);

            // Assert
            Assert.AreEqual(0, level.Rooms.Count);
        }
    }
}